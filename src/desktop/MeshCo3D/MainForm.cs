using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace MeshCo3D;

internal class MainForm : Form
{
	private class HotkeyFilter : IMessageFilter
	{
		private readonly MainForm _f;

		public HotkeyFilter(MainForm f)
		{
			_f = f;
		}

		public bool PreFilterMessage(ref Message m)
		{
			if (m.Msg != 256)
			{
				return false;
			}
			if ((Keys)m.WParam.ToInt32() == Keys.F11)
			{
				_f.ToggleFullscreen();
				return true;
			}
			if ((Control.ModifierKeys & Keys.Control) != Keys.Control)
			{
				return false;
			}
			switch ((Keys)m.WParam.ToInt32())
			{
			case Keys.E:
				Log.W("atalho: Ctrl+E");
				_f.ExportScene(((Control.ModifierKeys & Keys.Shift) == Keys.Shift) ? "obj" : "glb");
				return true;
			case Keys.B:
				_f.TogglePanel();
				return true;
			default:
				return false;
			}
		}
	}



	private const string AppVersion = "1.3.8";

	private readonly List<TabCtx> _tabs = new List<TabCtx>();

	private readonly Dictionary<string, Transfer> _xfer = new Dictionary<string, Transfer>();

	private readonly JavaScriptSerializer _js = new JavaScriptSerializer();

	private int _active = -1;

	private bool _settingsOpen;

	private int _seq;

	private AppSettings _settings;

	private Task<CoreWebView2Environment> _envTask;

	private string _injectJs = "";

	private string _runtimeMonitorJs = "";

	private string _cursorInjectJs = "";

	private Panel _footer;

	private Label _brandFooter;

	private Label _fullscreenHint;

	private Timer _fullscreenHintTimer;

	private int _fullscreenHintPhase;

	private int _fullscreenHintHold;

	private int _fullscreenHintY;

	private bool _isFullscreen;

	private Rectangle _fullscreenRestoreBounds;

	private Size _fullscreenRestoreClientSize;

	private Point _fullscreenRestoreLocation;

	private FormWindowState _fullscreenRestoreState;

	private bool _sideReady;

	private Panel _top;

	private Panel _macTitleBar;

	private Timer _panelAnimation;

	private bool _panelExpanded;

	private int _panelTargetHeight = 0;


	private FlowLayoutPanel _tabStrip;

	private Panel _browserHost;

	private Panel _side;

	private WebView2 _sideView;

	private TextBox _address;

	private Button _btnBack;

	private Button _btnForward;

	private Button _btnReload;

	private Button _btnHome;

	private Button _btnSettings;
	private Button _btnCollapse;

	private Timer _collapseRgbTimer;

	private Button _btnNewTab;

	private Label _status;

	private static readonly string[] HarvestTextures = new string[17]
	{
		"usd", "usda", "usdc", "png", "jpg", "jpeg", "webp", "avif", "gif", "bmp",
		"ktx", "ktx2", "basis", "dds", "tga", "hdr", "exr"
	};

	internal static readonly string[] ViewerExts = new string[8] { ".glb", ".gltf", ".obj", ".fbx", ".stl", ".ply", ".dae", ".3ds" };

	private readonly Dictionary<string, string> _rigThumbs = new Dictionary<string, string>();

	private static readonly string[] ModelFormats = new string[8] { "glb", "gltf", "fbx", "obj", "stl", "ply", "dae", "3ds" };

	private Dictionary<string, List<RigBone>> _rigCache = new Dictionary<string, List<RigBone>>();

	private TabCtx Active
	{
		get
		{
			if (_active < 0 || _active >= _tabs.Count)
			{
				return null;
			}
			return _tabs[_active];
		}
	}

	private static string RigCacheFile => Path.Combine(Paths.DataDir, "rigs.json");

	public MainForm(string startUrl)
	{
		_js.MaxJsonLength = int.MaxValue;
		Paths.EnsureData();
		MeshCursorAssets.Load(Paths.In("assets/cursor.png"), Paths.In("assets/handcursor.png"));
		Cursor = MeshCursorAssets.Arrow ?? Cursors.Arrow;
		Log.Info("app.mainform", "Construindo janela principal; versão=" + AppVersion + "; início=" + Log.SafeUrl(startUrl ?? "(vazio)"));
		FormClosing += (object sender, FormClosingEventArgs e) =>
		{
			Log.Info("app.lifecycle", "Fechamento solicitado; abas=" + _tabs.Count);
		};
		FormClosed += (object sender, FormClosedEventArgs e) =>
		{
			Log.Info("app.lifecycle", "Janela principal fechada; motivo=" + e.CloseReason);
		};
		_settings = AppSettings.Load();
		LoadRigCache();
		LoadInject();
		if (!string.IsNullOrEmpty(startUrl) && startUrl.IndexOf("://", StringComparison.Ordinal) < 0)
		{
			try
			{
				if (File.Exists(startUrl))
				{
					startUrl = Path.GetFullPath(startUrl);
				}
			}
			catch (Exception ex)
			{
				Log.W("início: não consegui resolver o caminho " + startUrl + " (" + ex.Message + ")");
			}
		}
		Log.W("=== start === url=" + ((startUrl == null) ? "(vazia)" : startUrl));
		Text = "MeshCo3D \u00A9 Corporation Models";
		FormBorderStyle = FormBorderStyle.None;
		MaximizeBox = true;
		MinimizeBox = true;
		BackColor = Color.FromArgb(7, 23, 35);
		Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
		int minimumWidth = Math.Min(900, workingArea.Width);
		int minimumHeight = Math.Min(560, workingArea.Height);
		int initialWidth = Math.Max(minimumWidth, Math.Min(1360, workingArea.Width - 64));
		int initialHeight = Math.Max(minimumHeight, Math.Min(860, workingArea.Height - 64));
		MinimumSize = new Size(minimumWidth, minimumHeight);
		ClientSize = new Size(initialWidth, initialHeight);
		StartPosition = FormStartPosition.Manual;
		Location = new Point(
			workingArea.Left + ((workingArea.Width - initialWidth) / 2),
			workingArea.Top + ((workingArea.Height - initialHeight) / 2));
		WindowState = FormWindowState.Normal;
		TopMost = false;
		KeyPreview = true;
		Application.AddMessageFilter(new HotkeyFilter(this));
		string text = Paths.In("assets/icon.ico");
		try
		{
			if (File.Exists(text))
			{
				Icon = new Icon(text);
			}
		}
		catch (Exception)
		{
		}
		BuildUi();
		MeshCursorAssets.Apply(this);
		Log.Info("webview.environment", "Criando ambiente WebView2; perfil persistente configurado");
		_envTask = CoreWebView2Environment.CreateAsync(null, Paths.ProfileDir);
		bool flag = IsModelFile(startUrl);
		TabCtx tabCtx = CreateTab(flag ? Paths.UriOf(Paths.In("native/ui/viewer.html")) : (string.IsNullOrEmpty(startUrl) ? HomeUri() : NormalizeInput(startUrl)), first: true);
		if (flag && tabCtx != null)
		{
			tabCtx.Kind = "viewer";
			tabCtx.Title = "visualizador 3D";
			tabCtx.TabButton.Text = "\ud83d\udc41 visualizador";
			LoadViewerFile(tabCtx, startUrl);
		}
		InitSidePanel();
		Shield.Watch(this);
		Log.Info("window.startup", "Janela inicial em modo normal; WorkingArea=" + workingArea + "; bounds iniciais=" + Bounds + "; taskbar preservada.");
	}

	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);
		ApplyNativeWindowFinish();
		if (_isFullscreen)
		{
			BeginInvoke((MethodInvoker)delegate
			{
				if (IsDisposed || !_isFullscreen)
				{
					return;
				}
				WindowState = FormWindowState.Normal;
				TopMost = true;
				Rectangle screenBounds = Screen.FromControl(this).Bounds;
				SetBounds(screenBounds.X, screenBounds.Y, screenBounds.Width, screenBounds.Height, BoundsSpecified.All);
				LayoutContentHost();
				BringFullscreenHintToFront();
				ShowFullscreenHint();
				Log.Info("window.fullscreen", "Tela cheia aplicada apÃ³s exibiÃ§Ã£o; bounds=" + screenBounds);
			});
		}
	}

	private void LoadInject()
	{
		StringBuilder stringBuilder = new StringBuilder();
		try
		{
			stringBuilder.AppendLine(File.ReadAllText(Paths.In("native/inject/shim.js")));
		}
		catch (Exception)
		{
		}
		try
		{
			stringBuilder.AppendLine(File.ReadAllText(Paths.In("src/content/hook.js")));
		}
		catch (Exception ex)
		{
			Log.Exception("inject.content-hook", ex, "Falha ao carregar hook de conteúdo");
		}
		try
		{
			_runtimeMonitorJs = File.ReadAllText(Paths.In("native/inject/runtime-monitor.js"));
			Log.Info("telemetry.javascript", "Monitor de erros JavaScript carregado; " + _runtimeMonitorJs.Length + " caracteres");
		}
		catch (Exception ex)
		{
			_runtimeMonitorJs = "";
			Log.Exception("telemetry.javascript", ex, "Monitor JavaScript indisponível");
		}
		_cursorInjectJs = BuildCursorInjection();
		if (!string.IsNullOrEmpty(_cursorInjectJs))
		{
			stringBuilder.AppendLine(_cursorInjectJs);
		}
		_injectJs = stringBuilder.ToString();
		Log.Info("inject", "Scripts de captura carregados; " + _injectJs.Length + " caracteres");
	}

		private string BuildCursorInjection()
	{
		try
		{
			string arrow = Convert.ToBase64String(File.ReadAllBytes(Paths.In("assets/cursor.png")));
			string hand = Convert.ToBase64String(File.ReadAllBytes(Paths.In("assets/handcursor.png")));
			StringBuilder script = new StringBuilder();
			script.Append("(function(){try{if(window.__meshco3dCursorInstalled)return;var css='*{cursor:url(data:image/png;base64,");
			script.Append(arrow);
			script.Append(") 2 2,auto!important;}a,a *,button,button *,[role=button],[role=menuitem],summary,label,select,input[type=button],input[type=submit],.app,.app *,a.app,a.app *,.more-toggle,.shortcut-toggle{cursor:url(data:image/png;base64,");
			script.Append(hand);
			script.Append(") 18 3,pointer!important;}input[type=text],input[type=search],textarea{cursor:text!important;}';");
			script.Append("function apply(){try{var root=document.documentElement;if(!root)return false;var target=document.head||root;var s=document.getElementById('__meshco3d_cursor_style');if(!s){s=document.createElement('style');s.id='__meshco3d_cursor_style';s.textContent=css;target.appendChild(s);}else{if(s.textContent!==css)s.textContent=css;if(!s.parentNode)target.appendChild(s);}window.__meshco3dCursorInstalled=true;return true;}catch(e){return false;}}");
			script.Append("if(!apply()&&!window.__meshco3dCursorObserver){var obs=new MutationObserver(function(){if(apply()){obs.disconnect();window.__meshco3dCursorObserver=null;}});window.__meshco3dCursorObserver=obs;obs.observe(document,{childList:true,subtree:true});}");
			script.Append("}catch(e){}})();");
			Log.Info("cursor.webview", "InjeÃ§Ã£o CSS de cursor 32-bit idempotente preparada para todas as pÃ¡ginas.");
			return script.ToString();
		}
		catch (Exception ex)
		{
			Log.Exception("cursor.webview", ex, "InjeÃ§Ã£o de cursores personalizados indisponÃ­vel");
			return "";
		}
	}

	private static string HomeUri()
	{
		string path = Paths.In("home.html");
		if (File.Exists(path))
		{
			return Paths.UriOf(path);
		}
		return "https://www.bing.com";
	}

	private static string NormalizeInput(string raw)
	{
		string text = (raw ?? "").Trim();
		if (text.Length == 0)
		{
			return "about:blank";
		}
		if (text.IndexOf("://", StringComparison.Ordinal) >= 0)
		{
			return text;
		}
		if (text.StartsWith("about:", StringComparison.OrdinalIgnoreCase))
		{
			return text;
		}
		if (File.Exists(text))
		{
			return Paths.UriOf(text);
		}
		if (text.IndexOf(' ') >= 0 || text.IndexOf('.') < 0)
		{
			return "https://www.bing.com/search?q=" + Uri.EscapeDataString(text);
		}
		return "https://" + text;
	}

	private Panel MakeStrip(int height)
	{
		Panel panel = new Panel();
		panel.Dock = DockStyle.Top;
		panel.Height = height;
		panel.BackColor = Color.FromArgb(10, 35, 48);
		panel.Padding = new Padding(6, 6, 6, 6);
		return panel;
	}

	private Button ToolButton(string glyph, string tip, EventHandler onClick)
	{
		Button button = new Button();
		button.Text = glyph;
		button.Width = 32;
		button.Dock = DockStyle.Left;
		button.FlatStyle = FlatStyle.Flat;
		button.FlatAppearance.BorderSize = 0;
		button.BackColor = Color.Transparent;
		button.ForeColor = Color.FromArgb(190, 232, 237);
		button.FlatAppearance.MouseOverBackColor = Color.FromArgb(18, 64, 80);
		button.FlatAppearance.MouseDownBackColor = Color.FromArgb(27, 119, 134);
		button.Font = new Font("Segoe UI", 11f);
		button.TabStop = false;
		button.Cursor = MeshCursorAssets.Hand ?? Cursors.Hand;
		ToolTip toolTip = new ToolTip();
		toolTip.SetToolTip(button, tip);
		button.Click += onClick;
		return button;
	}

	private void BuildUi()
	{
		_top = MakeStrip(46);
		_btnBack = ToolButton("◀", "Voltar (Alt+←)", (object param0, EventArgs param1) =>
		{
			NavigateBack();
		});
		_btnForward = ToolButton("▶", "Avançar (Alt+→)", (object param0, EventArgs param1) =>
		{
			NavigateForward();
		});
		_btnReload = ToolButton("⟳", "Recarregar (F5)", (object param0, EventArgs param1) =>
		{
			ReloadPage();
		});
		_btnHome = ToolButton("⌂", "Página inicial", (object param0, EventArgs param1) =>
		{
			GoHome();
		});
		Panel panel = new Panel();
		panel.Dock = DockStyle.Right;
		panel.Width = 76;
		panel.BackColor = Color.Transparent;
		_btnSettings = ToolButton("⚙", "Configurações", (object param0, EventArgs param1) =>
		{
			ShowSettings();
		});
		_btnSettings.Dock = DockStyle.None;
		_btnSettings.Size = new Size(32, 32);
		_btnSettings.Location = new Point(42, 6);
		panel.Controls.Add(_btnSettings);
		_btnCollapse = ToolButton("\u2193", "Abrir ou recolher painel de capturas", (object param0, EventArgs param1) =>
		{
			TogglePanel();
		});
		_btnCollapse.Dock = DockStyle.None;
		_btnCollapse.Size = new Size(34, 34);
		_btnCollapse.Location = new Point(5, 5);
		_btnCollapse.TextAlign = ContentAlignment.MiddleCenter;
		_btnCollapse.Font = new Font("Segoe UI Symbol", 14f, FontStyle.Bold);
		_btnCollapse.BackColor = Color.FromArgb(13, 48, 62);
		_btnCollapse.FlatAppearance.BorderSize = 1;
		_btnCollapse.FlatAppearance.BorderColor = Color.FromArgb(55, 116, 132);
		_btnCollapse.FlatAppearance.MouseOverBackColor = Color.FromArgb(18, 64, 80);
		_btnCollapse.FlatAppearance.MouseDownBackColor = Color.FromArgb(27, 119, 134);
		using (GraphicsPath circlePath = new GraphicsPath())
		{
			circlePath.AddEllipse(0, 0, 34, 34);
			_btnCollapse.Region = new Region(circlePath);
		}
		_btnCollapse.AccessibleName = "Abrir painel de capturas";
_collapseRgbTimer = new Timer();
		_collapseRgbTimer.Interval = 55;
		int rgbPhase = 0;
		int glowAlpha = 24;
		panel.Paint += (object sender, PaintEventArgs e) =>
		{
			if (_btnCollapse == null || _btnCollapse.IsDisposed) return;
			GraphicsState glowState = e.Graphics.Save();
			e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
			Rectangle glowBounds = _btnCollapse.Bounds;
			glowBounds.Inflate(2, 2);
			using (Pen outerGlow = new Pen(Color.FromArgb(Math.Max(1, glowAlpha / 4), 55, 205, 255), 7f))
			using (Pen middleGlow = new Pen(Color.FromArgb(Math.Max(1, glowAlpha / 2), 70, 220, 255), 4f))
			using (Pen innerGlow = new Pen(Color.FromArgb(glowAlpha, 105, 235, 255), 2f))
			{
				Rectangle outerBounds = glowBounds;
				outerBounds.Inflate(4, 4);
				Rectangle middleBounds = glowBounds;
				middleBounds.Inflate(2, 2);
				e.Graphics.DrawEllipse(outerGlow, outerBounds);
				e.Graphics.DrawEllipse(middleGlow, middleBounds);
				e.Graphics.DrawEllipse(innerGlow, glowBounds);
			}
			e.Graphics.Restore(glowState);
		};
		_collapseRgbTimer.Tick += (object sender, EventArgs e) =>
		{
			rgbPhase = (rgbPhase + 5) % 360;
			glowAlpha = 18 + (int)(18 * (0.5 + 0.5 * Math.Sin(rgbPhase * Math.PI / 90.0)));
			panel.Invalidate();
			double angle = rgbPhase * Math.PI / 180.0;
			int red = (int)(127.5 + 127.5 * Math.Sin(angle));
			int green = (int)(127.5 + 127.5 * Math.Sin(angle + 2.09439510239));
			int blue = (int)(127.5 + 127.5 * Math.Sin(angle + 4.18879020479));
			Color rgb = Color.FromArgb(red, green, blue);
			_btnCollapse.ForeColor = rgb;
};
		_collapseRgbTimer.Start();
		FormClosed += (object sender, FormClosedEventArgs e) =>
		{
			if (_collapseRgbTimer != null)
			{
				_collapseRgbTimer.Stop();
				_collapseRgbTimer.Dispose();
				_collapseRgbTimer = null;
			}
		};
		panel.Controls.Add(_btnCollapse);
		Panel panel2 = new Panel();
		panel2.Dock = DockStyle.Fill;
		panel2.Padding = new Padding(6, 5, 6, 5);
		panel2.BackColor = Color.Transparent;
		_address = new TextBox();
		_address.Dock = DockStyle.Fill;
		_address.BorderStyle = BorderStyle.FixedSingle;
		_address.BackColor = Color.FromArgb(6, 22, 32);
		_address.ForeColor = Color.FromArgb(231, 251, 255);
		_address.Font = new Font("Segoe UI", 10f);
		_address.KeyDown += AddressKeyDown;
		panel2.Controls.Add(_address);
		_top.Controls.Add(panel2);
		_top.Controls.Add(panel);
		_top.Controls.Add(_btnHome);
		_top.Controls.Add(_btnReload);
		_top.Controls.Add(_btnForward);
		_top.Controls.Add(_btnBack);
		_tabStrip = new FlowLayoutPanel();
		_tabStrip.Dock = DockStyle.Top;
		_tabStrip.Height = 34;
		_tabStrip.WrapContents = false;
		_tabStrip.AutoScroll = true;
		_tabStrip.BackColor = Color.FromArgb(6, 20, 30);
		_tabStrip.Padding = new Padding(4, 4, 4, 4);
		_btnNewTab = ToolButton("＋", "Nova aba (Ctrl+T)", (object param0, EventArgs param1) =>
		{
			CreateTab(null, first: false);
		});
		_btnNewTab.Dock = DockStyle.None;
		_btnNewTab.Width = 30;
		_btnNewTab.Height = 26;
		_btnNewTab.Margin = new Padding(4, 0, 0, 0);
		_tabStrip.Controls.Add(_btnNewTab);
		_browserHost = new Panel();
		_browserHost.Dock = DockStyle.None;
		_browserHost.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
		_browserHost.BackColor = Color.FromArgb(6, 20, 30);
		_side = new Panel();
		_side.Dock = DockStyle.None;
	_side.Anchor = AnchorStyles.Top | AnchorStyles.Right;
	_side.Width = 350;
	_side.Height = 0;
		_side.Visible = false;
		_side.BackColor = Color.FromArgb(7, 23, 35);
		_footer = new Panel();
		_footer.Dock = DockStyle.Bottom;
		_footer.Height = 22;
		_footer.BackColor = Color.FromArgb(9, 29, 41);
		_brandFooter = new Label();
		_brandFooter.Dock = DockStyle.Fill;
		_brandFooter.AutoSize = false;
		_brandFooter.Text = "MeshCo3D \u2022 Corporation \u2022 Version 0.1";
		_brandFooter.ForeColor = Color.FromArgb(133, 205, 213);
		_brandFooter.TextAlign = ContentAlignment.MiddleCenter;
		_brandFooter.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
		_brandFooter.BackColor = Color.Transparent;
		_status = new Label();
		_status.SetBounds(0, 0, 370, 22);
		_status.Anchor = AnchorStyles.Left | AnchorStyles.Top;
		_status.BackColor = Color.Transparent;
		_status.ForeColor = Color.FromArgb(129, 178, 190);
		_status.TextAlign = ContentAlignment.MiddleLeft;
		_status.Padding = new Padding(10, 0, 6, 0);
		_status.Font = new Font("Segoe UI", 8.5f);
		_status.Text = "pronto";
		_footer.Controls.Add(_brandFooter);
		_footer.Controls.Add(_status);
		_macTitleBar = MacChrome.Build(this, Text, allowMaximize: true);
		Controls.Add(_browserHost);
		Controls.Add(_side);
		Controls.Add(_top);
		Controls.Add(_tabStrip);
		Controls.Add(_footer);
		Controls.Add(_macTitleBar);
		_fullscreenHint = new Label();
		_fullscreenHint.Size = new Size(480, 44);
		_fullscreenHint.Text = "Pressione F11 para Abrir/Fechar o modo Tela Cheia.";
		_fullscreenHint.TextAlign = ContentAlignment.MiddleCenter;
		_fullscreenHint.ForeColor = Color.FromArgb(223, 255, 255);
		_fullscreenHint.BackColor = Color.FromArgb(238, 9, 31, 44);
		_fullscreenHint.BorderStyle = BorderStyle.FixedSingle;
		_fullscreenHint.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
		_fullscreenHint.Visible = false;
		_fullscreenHint.Anchor = AnchorStyles.Top;
		_fullscreenHintTimer = new Timer();
		_fullscreenHintTimer.Interval = 16;
		_fullscreenHintTimer.Tick += FullscreenHintTick;
		Controls.Add(_fullscreenHint);
		Controls.SetChildIndex(_fullscreenHint, 0);
		Controls.SetChildIndex(_macTitleBar, 4);
		Controls.SetChildIndex(_tabStrip, 3);
		Controls.SetChildIndex(_top, 2);
		Controls.SetChildIndex(_footer, 5);
		Controls.SetChildIndex(_side, 6);
		Controls.SetChildIndex(_browserHost, 7);
		Resize += (object sender, EventArgs args) =>
		{
			LayoutContentHost();
			BringFullscreenHintToFront();
		};
		LayoutContentHost();
		BringFullscreenHintToFront();
		KeyDown += MainKeyDown;
	}

	private void LayoutContentHost()
	{
		if (_browserHost == null || _side == null || _top == null || _tabStrip == null || _macTitleBar == null)
		{
			return;
		}
		int contentTop = _macTitleBar.Height + _tabStrip.Height + _top.Height;
		int footerHeight = _footer == null ? 0 : _footer.Height;
		int contentHeight = Math.Max(0, ClientSize.Height - contentTop - footerHeight);
		int sideWidth = _side.Visible ? Math.Min(350, ClientSize.Width) : 0;
		int hostWidth = Math.Max(0, ClientSize.Width - sideWidth);

		_browserHost.SetBounds(0, contentTop, hostWidth, contentHeight);

		int sideHeight = 0;
		if (_side.Visible)
		{
			if (_panelExpanded)
			{
				_panelTargetHeight = contentHeight;
				sideHeight = _panelAnimation == null
					? contentHeight
					: Math.Min(Math.Max(0, _side.Height), contentHeight);
			}
			else
			{
				sideHeight = Math.Min(Math.Max(0, _side.Height), contentHeight);
			}
		}
		_side.SetBounds(hostWidth, contentTop, sideWidth, sideHeight);
	}	private void BringFullscreenHintToFront()
	{
		if (_fullscreenHint != null && _fullscreenHint.Visible)
		{
			_fullscreenHint.BringToFront();
		}
	}
	private async void InitSidePanel()
	{
		try
		{
			Log.Trace("webview.side", "Aguardando ambiente WebView2");
			CoreWebView2Environment env = await _envTask;
			_sideView = new WebView2();
			_sideView.CoreWebView2InitializationCompleted += (object s, CoreWebView2InitializationCompletedEventArgs e) =>
			{
				if (e.IsSuccess)
				{
					Log.Info("webview.side", "Inicialização do painel concluída");
				}
				else
				{
					Log.Exception("webview.side", e.InitializationException, "Falha na inicialização do WebView2 do painel");
				}
			};
			_sideView.Dock = DockStyle.Fill;
			_sideView.DefaultBackgroundColor = Color.FromArgb(7, 23, 35);
			_side.Controls.Add(_sideView);
			MeshCursorAssets.Apply(_sideView);
			await _sideView.EnsureCoreWebView2Async(env);
			CoreWebView2 core = _sideView.CoreWebView2;
			if (!string.IsNullOrEmpty(_cursorInjectJs))
			{
				await core.AddScriptToExecuteOnDocumentCreatedAsync(_cursorInjectJs);
			}
			core.Settings.AreDevToolsEnabled = false;
			core.Settings.IsStatusBarEnabled = false;
			core.Settings.AreHostObjectsAllowed = false;
			core.WebMessageReceived += SideMessage;
			if (!string.IsNullOrEmpty(_cursorInjectJs))
			{
				core.DOMContentLoaded += async (object sender, CoreWebView2DOMContentLoadedEventArgs args) =>
				{
					try { await core.ExecuteScriptAsync(_cursorInjectJs); }
					catch (Exception ex) { Log.Exception("cursor.webview.side", ex, "Falha ao reaplicar cursores no painel lateral"); }
				};
			}
			core.ProcessFailed += (object s, CoreWebView2ProcessFailedEventArgs e) =>
			{
				Log.Error("webview.side.process", "Processo WebView2 falhou; tipo=" + e.ProcessFailedKind + "; razão=" + e.Reason + "; exitCode=" + e.ExitCode + "; processo=" + e.ProcessDescription);
			};
			core.NewWindowRequested += (object s, CoreWebView2NewWindowRequestedEventArgs e) =>
			{
				Log.Info("webview.side.popup", "Nova janela solicitada; uri=" + Log.SafeUrl(e.Uri));
				e.Handled = true;
				CreateTab(e.Uri, first: false);
			};
			if (!string.IsNullOrEmpty(_runtimeMonitorJs))
			{
				await core.AddScriptToExecuteOnDocumentCreatedAsync(_runtimeMonitorJs);
			}
			_sideReady = true;
			Log.Info("webview.side", "Painel pronto; iniciando navegação local");
			core.Navigate(Paths.UriOf(Paths.In("native/ui/panel.html")));
		}
		catch (Exception ex)
		{
			Log.Exception("webview.side", ex, "Falha ao iniciar o painel WebView2");
			SetStatus("painel indisponível: " + ex.Message);
		}
	}

	private TabCtx CreateTab(string url, bool first)
	{
		TabCtx tab = new TabCtx();
		tab.Assets = new Dictionary<string, CaptureAsset>();
		Panel panel = new Panel();
		panel.Width = 194;
		panel.Height = 26;
		panel.Margin = new Padding(0, 0, 4, 0);
		panel.BackColor = Color.Transparent;
		Button button = new Button();
		button.Text = "✕";
		button.Dock = DockStyle.Right;
		button.Width = 26;
		button.FlatStyle = FlatStyle.Flat;
		button.FlatAppearance.BorderSize = 0;
		button.BackColor = Color.Transparent;
		button.ForeColor = Color.FromArgb(129, 178, 190);
		button.FlatAppearance.MouseOverBackColor = Color.FromArgb(69, 45, 42);
		button.FlatAppearance.MouseDownBackColor = Color.FromArgb(105, 63, 48);
		button.TabStop = false;
		button.Cursor = MeshCursorAssets.Hand ?? Cursors.Hand;
		button.Enabled = !first;
		button.Click += (object param0, EventArgs param1) =>
		{
			CloseTab(tab);
		};
		Button button2 = new Button();
		button2.Text = "nova aba";
		button2.Dock = DockStyle.Fill;
		button2.FlatStyle = FlatStyle.Flat;
		button2.FlatAppearance.BorderSize = 0;
		button2.TextAlign = ContentAlignment.MiddleLeft;
		button2.BackColor = Color.Transparent;
		button2.ForeColor = Color.FromArgb(190, 232, 237);
		button2.FlatAppearance.MouseOverBackColor = Color.FromArgb(18, 64, 80);
		button2.FlatAppearance.MouseDownBackColor = Color.FromArgb(27, 119, 134);
		button2.Font = new Font("Segoe UI", 9f);
		button2.TabStop = false;
		button2.Cursor = MeshCursorAssets.Hand ?? Cursors.Hand;
		button2.Click += (object param0, EventArgs param1) =>
		{
			ActivateTab(tab);
		};
		MouseEventHandler closeWithMiddle = (object sender, MouseEventArgs e) =>
		{
			if (e.Button == MouseButtons.Middle && _tabs.IndexOf(tab) > 0)
			{
				CloseTab(tab);
			}
		};
		panel.MouseDown += closeWithMiddle;
		button2.MouseDown += closeWithMiddle;
		button.MouseDown += closeWithMiddle;
		panel.Controls.Add(button2);
		panel.Controls.Add(button);
		tab.TabItem = panel;
		tab.TabButton = button2;
		_tabStrip.Controls.Add(panel);
		_tabStrip.Controls.SetChildIndex(panel, _tabStrip.Controls.Count - 1);
		_tabStrip.Controls.SetChildIndex(_btnNewTab, _tabStrip.Controls.Count - 1);
		WebView2 webView = new WebView2();
		webView.Dock = DockStyle.Fill;
		webView.Visible = false;
		webView.DefaultBackgroundColor = Color.FromArgb(6, 20, 30);
		tab.View = webView;
		_browserHost.Controls.Add(webView);
		MeshCursorAssets.Apply(panel);
		MeshCursorAssets.Apply(webView);
		_tabs.Add(tab);
		Log.Info("tab.create", "Aba criada; índice=" + _tabs.IndexOf(tab) + "; primeira=" + first + "; total=" + _tabs.Count + "; destino=" + Log.SafeUrl(url));
		ActivateTab(tab);
		InitTab(tab, url);
		return tab;
	}

	private async void InitTab(TabCtx tab, string url)
	{
		try
		{
			Log.Trace("webview.tab", "Aba " + _tabs.IndexOf(tab) + " aguardando ambiente WebView2");
			tab.View.CoreWebView2InitializationCompleted += (object s, CoreWebView2InitializationCompletedEventArgs e) =>
			{
				if (e.IsSuccess)
				{
					Log.Info("webview.tab", "Inicialização concluída; aba=" + _tabs.IndexOf(tab));
				}
				else
				{
					Log.Exception("webview.tab", e.InitializationException, "Falha na inicialização do WebView2; aba=" + _tabs.IndexOf(tab));
				}
			};
			CoreWebView2Environment env = await _envTask;
			await tab.View.EnsureCoreWebView2Async(env);
			CoreWebView2 core = tab.View.CoreWebView2;
			core.Settings.IsStatusBarEnabled = false;
			core.Settings.AreDevToolsEnabled = true;
			core.Settings.AreDefaultContextMenusEnabled = true;
			core.Settings.IsZoomControlEnabled = true;
			core.Settings.AreDefaultScriptDialogsEnabled = true;
			Log.Info("webview.tab", "Core pronto; aba=" + _tabs.IndexOf(tab) + "; engine=" + core.Environment.BrowserVersionString + "; viewer=" + tab.IsViewer);
			if (!string.IsNullOrEmpty(_runtimeMonitorJs))
			{
				await core.AddScriptToExecuteOnDocumentCreatedAsync(_runtimeMonitorJs);
			}
			if (!string.IsNullOrEmpty(_cursorInjectJs))
			{
				await core.AddScriptToExecuteOnDocumentCreatedAsync(_cursorInjectJs);
			}
			if (!tab.IsViewer && !string.IsNullOrEmpty(_injectJs))
			{
				await core.AddScriptToExecuteOnDocumentCreatedAsync(_injectJs);
			}
			if (_settings.adblock && !tab.IsViewer)
			{
				AdBlock.Attach(core);
				string cosmetic = AdBlock.CosmeticScript();
				if (!string.IsNullOrEmpty(cosmetic))
				{
					await core.AddScriptToExecuteOnDocumentCreatedAsync(cosmetic);
				}
			}
			core.WebMessageReceived += (object s, CoreWebView2WebMessageReceivedEventArgs e) =>
			{
				HandlePageMessage(tab, e.WebMessageAsJson);
			};
			core.NavigationStarting += (object s, CoreWebView2NavigationStartingEventArgs e) =>
			{
				Log.Info("navigation.start", "aba=" + _tabs.IndexOf(tab) + "; id=" + e.NavigationId + "; user=" + e.IsUserInitiated + "; redirect=" + e.IsRedirected + "; uri=" + Log.SafeUrl(e.Uri));
			};
			core.DOMContentLoaded += (object s, CoreWebView2DOMContentLoadedEventArgs e) =>
			{
				Log.Trace("navigation.dom", "DOM carregado; aba=" + _tabs.IndexOf(tab) + "; id=" + e.NavigationId);
			};
			core.WebResourceResponseReceived += (object s, CoreWebView2WebResourceResponseReceivedEventArgs e) =>
			{
				try
				{
					int status = e.Response == null ? 0 : (int)e.Response.StatusCode;
					if (status >= 400)
					{
						Log.Warn("network.http", "HTTP " + status + "; método=" + e.Request.Method + "; uri=" + Log.SafeUrl(e.Request.Uri)
							+ "; motivo=" + Log.SafeValue(e.Response.ReasonPhrase) + "; aba=" + _tabs.IndexOf(tab));
					}
				}
				catch (Exception ex)
				{
					Log.Exception("network.http", ex, "Falha ao registrar resposta HTTP");
				}
			};
			core.PermissionRequested += (object s, CoreWebView2PermissionRequestedEventArgs e) =>
			{
				Log.Info("webview.permission", "Solicitação de permissão; aba=" + _tabs.IndexOf(tab)
					+ "; tipo=" + e.PermissionKind + "; estado=" + e.State + "; origem=" + Log.SafeUrl(e.Uri));
			};
			core.ProcessFailed += (object s, CoreWebView2ProcessFailedEventArgs e) =>
			{
				Log.Error("webview.process", "Processo WebView2 falhou; aba=" + _tabs.IndexOf(tab) + "; tipo=" + e.ProcessFailedKind + "; razão=" + e.Reason + "; exitCode=" + e.ExitCode + "; processo=" + e.ProcessDescription);
			};
			HookAccelerators(tab);
			core.DownloadStarting += (object s, CoreWebView2DownloadStartingEventArgs e) =>
			{
				HandleDownload(tab, e);
			};
			core.NewWindowRequested += (object s, CoreWebView2NewWindowRequestedEventArgs e) =>
			{
				Log.Info("navigation.popup", "Popup redirecionado para nova aba; origem=" + _tabs.IndexOf(tab) + "; uri=" + Log.SafeUrl(e.Uri));
				e.Handled = true;
				CreateTab(e.Uri, first: false);
			};
			core.SourceChanged += (object param0, CoreWebView2SourceChangedEventArgs param1) =>
			{
				tab.Url = core.Source;
				if (tab == Active)
				{
					UpdateAddress();
					UpdateWindowTitle();
				}
			};
			core.DocumentTitleChanged += (object param0, object param1) =>
			{
				string text = core.DocumentTitle;
				if (string.IsNullOrEmpty(text))
				{
					text = HostOf(core.Source);
				}
				tab.Title = ((text.Length > 34) ? (text.Substring(0, 34) + "…") : text);
				tab.TabButton.Text = tab.Title;
				if (tab == Active)
				{
					UpdateWindowTitle();
				}
			};
			core.NavigationCompleted += async (object s, CoreWebView2NavigationCompletedEventArgs e) =>
			{
				string navigationResult = string.Concat("aba=", _tabs.IndexOf(tab), "; id=", e.NavigationId, "; ok=", e.IsSuccess, "; status=", e.WebErrorStatus, "; uri=", Log.SafeUrl(core.Source));
				if (e.IsSuccess)
				{
					Log.Info("navigation.complete", navigationResult);
				}
				else
				{
					Log.Warn("navigation.complete", navigationResult);
				}
				tab.Ready = true;
				if (!tab.IsViewer)
				{
					SendConfig(tab);
					ScheduleScan(tab);
					if (_settings.harvest)
					{
						SetStatus("modo jogo ligado · listando os assets desta página");
					}
				}
				SendHomeStats(tab);
				UpdateNavButtons();
				if (!string.IsNullOrEmpty(_cursorInjectJs))
				{
					try
					{
						await core.ExecuteScriptAsync(_cursorInjectJs);
						string cursorProbe = await core.ExecuteScriptAsync("(function(){var d=document.body?getComputedStyle(document.body).cursor:'';var a=document.querySelector('a.app')||document.querySelector('a,button');var h=a?getComputedStyle(a).cursor:'';return 'arrow='+(d.indexOf('data:image/png;base64,')>=0)+';hand='+(h.indexOf('data:image/png;base64,')>=0);})()");
						Log.Info("cursor.webview.verify", "Aba=" + _tabs.IndexOf(tab) + "; " + cursorProbe);
					}
					catch (Exception ex)
					{
						Log.Exception("cursor.webview.verify", ex, "Falha ao verificar cursores apÃ³s navegaÃ§Ã£o");
					}
				}
			};
			tab.Ready = true;
			if (string.IsNullOrEmpty(url))
			{
				url = HomeUri();
			}
			core.Navigate(url);
		}
		catch (Exception ex)
		{
			Log.W("ERRO aba: " + ex);
			SetStatus("não foi possível abrir a aba: " + ex.Message);
			MessageBox.Show("Não foi possível iniciar a engine do navegador.\n\n" + ex.Message + "\n\nSe o erro falar em WebView2, instale o 'Microsoft Edge WebView2 Runtime'.", "MeshCo3D", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		}
	}

	private void ActivateTab(TabCtx tab)
	{
		int num = _tabs.IndexOf(tab);
		if (num >= 0)
		{
			_active = num;
			SetPanelExpanded(num > 0);
			Log.Trace("tab.activate", "Aba ativa=" + num + "; título=" + Log.SafeValue(tab.Title ?? ""));
			for (int i = 0; i < _tabs.Count; i++)
			{
				TabCtx tabCtx = _tabs[i];
				bool flag = i == num;
				tabCtx.View.Visible = flag;
				tabCtx.TabItem.BackColor = (flag ? Color.FromArgb(14, 57, 73) : Color.Transparent);
				tabCtx.TabButton.ForeColor = (flag ? Color.White : Color.FromArgb(133, 186, 196));
			}
			UpdateAddress();
			UpdateWindowTitle();
			UpdateNavButtons();
			PushAssets();
			PushScene();
		}
	}

	private void CloseTab(TabCtx tab)
	{
		int num = _tabs.IndexOf(tab);
		if (num < 0)
		{
			return;
		}
		if (num == 0)
		{
			SetStatus("A aba principal do MeshCo3D nÃ£o pode ser fechada.");
			return;
		}
		Log.Info("tab.close", "Fechando aba=" + num + "; título=" + Log.SafeValue(tab.Title ?? "") + "; url=" + Log.SafeUrl(tab.Url));
		_tabs.RemoveAt(num);
		try
		{
			_tabStrip.Controls.Remove(tab.TabItem);
		}
		catch (Exception)
		{
		}
		try
		{
			_browserHost.Controls.Remove(tab.View);
			tab.View.Dispose();
		}
		catch (Exception)
		{
		}
		if (tab.SceneTimer != null)
		{
			tab.SceneTimer.Dispose();
		}
		if (_tabs.Count == 0)
		{
			CreateTab(null, first: false);
			return;
		}
		if (num <= _active)
		{
			_active = Math.Min(_active, _tabs.Count - 1);
		}
		ActivateTab(_tabs[Math.Max(0, _active)]);
	}

	private void UpdateAddress()
	{
		TabCtx active = Active;
		if (active == null)
		{
			return;
		}
		if (active.IsViewer)
		{
			if (!_address.Focused)
			{
				_address.Text = "visualizador://" + (active.ViewerName ?? "");
			}
			return;
		}
		string text = active.Url ?? "";
		if (text.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
		{
			text = "meshco3d://inicio";
		}
		if (!_address.Focused)
		{
			_address.Text = text;
		}
	}

	private void UpdateWindowTitle()
	{
		Text = "MeshCo3D \u00A9 Corporation Models";
	}

	private void UpdateNavButtons()
	{
		TabCtx active = Active;
		bool flag = active != null && active.Ready && active.View.CoreWebView2 != null;
		_btnBack.Enabled = flag && active.View.CoreWebView2.CanGoBack;
		_btnForward.Enabled = flag && active.View.CoreWebView2.CanGoForward;
	}

	private void AddressKeyDown(object sender, KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Return)
		{
			e.SuppressKeyPress = true;
			NavigateTo(_address.Text);
		}
	}

	private void NavigateTo(string input)
	{
		TabCtx active = Active;
		if (active != null && active.View.CoreWebView2 != null)
		{
			string uri = NormalizeInput(input);
			Log.Info("navigation.request", "Navegação solicitada; aba=" + _active + "; uri=" + Log.SafeUrl(uri));
			active.View.CoreWebView2.Navigate(uri);
			_browserHost.Focus();
		}
	}

	private void NavigateBack()
	{
		TabCtx active = Active;
		if (active != null && active.View.CoreWebView2 != null && active.View.CoreWebView2.CanGoBack)
		{
			Log.Trace("navigation.back", "Voltar; aba=" + _active);
			active.View.CoreWebView2.GoBack();
		}
	}

	private void NavigateForward()
	{
		TabCtx active = Active;
		if (active != null && active.View.CoreWebView2 != null && active.View.CoreWebView2.CanGoForward)
		{
			Log.Trace("navigation.forward", "Avançar; aba=" + _active);
			active.View.CoreWebView2.GoForward();
		}
	}

	private void ReloadPage()
	{
		TabCtx active = Active;
		if (active != null && active.View.CoreWebView2 != null)
		{
			Log.Info("navigation.reload", "Recarregar; aba=" + _active + "; url=" + Log.SafeUrl(active.Url));
			active.View.CoreWebView2.Reload();
		}
	}

	private void GoHome()
	{
		TabCtx active = Active;
		if (active != null && active.View.CoreWebView2 != null)
		{
			Log.Info("navigation.home", "Página inicial; aba=" + _active);
			active.View.CoreWebView2.Navigate(HomeUri());
		}
	}

	private void HookAccelerators(TabCtx tab)
	{
		try
		{
			object obj = null;
			PropertyInfo property = tab.View.GetType().GetProperty("CoreWebView2Controller", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (property != null)
			{
				obj = property.GetValue(tab.View, null);
			}
			if (obj == null)
			{
				FieldInfo field = tab.View.GetType().GetField("_coreWebView2Controller", BindingFlags.Instance | BindingFlags.NonPublic);
				if (field != null)
				{
					obj = field.GetValue(tab.View);
				}
			}
			if (obj == null)
			{
				Log.W("atalhos: controlador não encontrado");
				return;
			}
			EventInfo eventInfo = obj.GetType().GetEvent("AcceleratorKeyPressed");
			if (eventInfo == null)
			{
				Log.W("atalhos: evento indisponível");
				return;
			}
			MethodInfo method = GetType().GetMethod("OnAcceleratorKey", BindingFlags.Instance | BindingFlags.NonPublic);
			Delegate handler = Delegate.CreateDelegate(eventInfo.EventHandlerType, this, method);
			eventInfo.AddEventHandler(obj, handler);
			Log.W("atalhos: Ctrl+E / Ctrl+B ligados");
		}
		catch (Exception ex)
		{
			Log.W("atalhos: " + ex.Message);
		}
	}

	private void OnAcceleratorKey(object sender, CoreWebView2AcceleratorKeyPressedEventArgs e)
	{
		if (e.KeyEventKind != CoreWebView2KeyEventKind.KeyDown && e.KeyEventKind != CoreWebView2KeyEventKind.SystemKeyDown)
		{
			return;
		}
		if ((Keys)e.VirtualKey == Keys.F11)
		{
			e.Handled = true;
			ToggleFullscreen();
			return;
		}
		if ((Control.ModifierKeys & Keys.Control) != Keys.Control)
		{
			return;
		}
		switch ((Keys)e.VirtualKey)
		{
		case Keys.E:
			e.Handled = true;
			ExportScene(((Control.ModifierKeys & Keys.Shift) == Keys.Shift) ? "obj" : "glb");
			break;
		case Keys.B:
			e.Handled = true;
			TogglePanel();
			break;
		case Keys.L:
			e.Handled = true;
			_address.Focus();
			_address.SelectAll();
			break;
		case Keys.T:
			e.Handled = true;
			CreateTab(null, first: false);
			break;
		case Keys.W:
			e.Handled = true;
			if (Active != null)
			{
				CloseTab(Active);
			}
			break;
		case Keys.F:
			if ((Control.ModifierKeys & Keys.Shift) == Keys.Shift)
			{
				e.Handled = true;
				Log.W("atalho: Ctrl+Shift+F (FBX do visualizador)");
				if (Active != null && Active.IsViewer)
				{
					ExportViewerFbx(Active, _settings.fbxTriangles, zip: false);
				}
				else
				{
					SetStatus("abra um modelo no visualizador para exportar o FBX");
				}
			}
			break;
		}
	}

		private void TogglePanel()
	{
		SetPanelExpanded(!_panelExpanded);
	}

	private void SetPanelExpanded(bool expanded)
	{
		if (_side == null || _panelExpanded == expanded)
		{
			return;
		}

		_panelExpanded = expanded;
		_panelTargetHeight = expanded ? Math.Max(0, ClientSize.Height) : 0;

		if (_panelAnimation != null)
		{
			_panelAnimation.Stop();
			_panelAnimation.Dispose();
			_panelAnimation = null;
		}

		if (expanded)
		{
			_side.Visible = true;
		}

		// O timer e criado antes do layout para preservar a altura atual no inicio da animacao.
		_panelAnimation = new Timer();
		_panelAnimation.Interval = 15;
		LayoutContentHost();

		if (_sideView != null && _sideView.CoreWebView2 != null)
		{
			string script = expanded
				? "document.body.classList.remove('paper-closing');document.body.classList.add('paper-opening');"
				: "document.body.classList.remove('paper-opening');document.body.classList.add('paper-closing');";
			try { _sideView.CoreWebView2.ExecuteScriptAsync(script); } catch (Exception) { }
		}

		if (_btnCollapse != null)
		{
			_btnCollapse.Text = expanded ? "\u2191" : "\u2193";
			_btnCollapse.AccessibleName = expanded ? "Recolher painel de capturas" : "Abrir painel de capturas";
			_btnCollapse.Invalidate();
		}

		_panelAnimation.Tick += (object sender, EventArgs args) =>
		{
			int delta = _panelTargetHeight - _side.Height;
			if (Math.Abs(delta) <= 2)
			{
				_side.Height = _panelTargetHeight;
				_panelAnimation.Stop();
				_panelAnimation.Dispose();
				_panelAnimation = null;

				if (!_panelExpanded)
				{
					_side.Visible = false;
				}
				LayoutContentHost();

				if (_panelExpanded)
				{
					PushAssets();
				}
				if (_sideView != null && _sideView.CoreWebView2 != null)
				{
					try { _sideView.CoreWebView2.ExecuteScriptAsync("document.body.classList.remove('paper-opening','paper-closing');"); } catch (Exception) { }
				}
				return;
			}

			int step = Math.Max(8, Math.Abs(delta) / 4);
			_side.Height += Math.Sign(delta) * step;
			LayoutContentHost();
		};
		_panelAnimation.Start();
	}	[DllImport("gdi32.dll", SetLastError = true)]
	private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int ellipseWidth, int ellipseHeight);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern int SetWindowRgn(IntPtr hwnd, IntPtr region, bool redraw);

	[DllImport("gdi32.dll", SetLastError = true)]
	private static extern bool DeleteObject(IntPtr handle);



	private void ApplyNativeWindowFinish()
	{
		if (!IsHandleCreated)
		{
			return;
		}
		bool rounded = !_isFullscreen && WindowState == FormWindowState.Normal;
		if (rounded && Width > 0 && Height > 0)
		{
			IntPtr region = CreateRoundRectRgn(0, 0, Width + 1, Height + 1, 26, 26);
			if (region != IntPtr.Zero)
			{
				if (SetWindowRgn(Handle, region, true) == 0)
				{
					DeleteObject(region);
					Log.Trace("window.chrome", "Nao foi possivel aplicar a regiao arredondada; janela sem contorno extra.");
				}
			}
		}
		else
		{
			SetWindowRgn(Handle, IntPtr.Zero, true);
		}
	}

	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
		if (IsHandleCreated)
		{
			ApplyNativeWindowFinish();
		}
	}

	private void ToggleFullscreen()
	{
		if (_isFullscreen)
		{
			LeaveFullscreen();
		}
		else
		{
			EnterFullscreen(showHint: true);
		}
	}

	private void EnterFullscreen(bool showHint)
	{
		if (!_isFullscreen)
		{
			_fullscreenRestoreState = WindowState;
			_fullscreenRestoreBounds = RestoreBounds.IsEmpty ? Bounds : RestoreBounds;
			_fullscreenRestoreClientSize = ClientSize;
			_fullscreenRestoreLocation = Location;
			_isFullscreen = true;
			TopMost = true;
			WindowState = FormWindowState.Normal;
			Rectangle screenBounds = Screen.FromControl(this).Bounds;
			Bounds = screenBounds;
			ApplyNativeWindowFinish();
			LayoutContentHost();
			BringFullscreenHintToFront();
			Log.Info("window.fullscreen", "Tela cheia ativada; bounds=" + screenBounds);
		}
		if (showHint)
		{
			ShowFullscreenHint();
		}
	}

	private void LeaveFullscreen()
	{
		if (!_isFullscreen)
		{
			return;
		}
		_isFullscreen = false;
		StopFullscreenHint();
		TopMost = false;
		if (_fullscreenRestoreState == FormWindowState.Maximized)
		{
			WindowState = FormWindowState.Maximized;
		}
		else
		{
			WindowState = FormWindowState.Normal;
			if (!_fullscreenRestoreBounds.IsEmpty)
			{
				ClientSize = _fullscreenRestoreClientSize;
				Location = _fullscreenRestoreLocation;
			}
		}
		LayoutContentHost();
		ApplyNativeWindowFinish();
		BringFullscreenHintToFront();
		Log.Info("window.fullscreen", "Tela cheia encerrada; estado restaurado=" + _fullscreenRestoreState);
	}

	private void ShowFullscreenHint()
	{
		if (_fullscreenHint == null || _fullscreenHintTimer == null)
		{
			return;
		}
		_fullscreenHintPhase = 0;
		_fullscreenHintHold = 0;
		_fullscreenHintY = -54;
		_fullscreenHint.Left = Math.Max(0, (ClientSize.Width - _fullscreenHint.Width) / 2);
		_fullscreenHint.Top = _fullscreenHintY;
		_fullscreenHint.Visible = true;
		_fullscreenHint.BringToFront();
		_fullscreenHintTimer.Start();
	}

	private void StopFullscreenHint()
	{
		if (_fullscreenHintTimer != null)
		{
			_fullscreenHintTimer.Stop();
		}
		if (_fullscreenHint != null)
		{
			_fullscreenHint.Visible = false;
		}
	}

	private void FullscreenHintTick(object sender, EventArgs e)
	{
		if (_fullscreenHint == null)
		{
			StopFullscreenHint();
			return;
		}
		_fullscreenHint.Left = Math.Max(0, (ClientSize.Width - _fullscreenHint.Width) / 2);
		switch (_fullscreenHintPhase)
		{
		case 0:
			_fullscreenHintY += 12;
			if (_fullscreenHintY >= 16) _fullscreenHintPhase = 1;
			break;
		case 1:
			_fullscreenHintY += 4;
			if (_fullscreenHintY >= 28) _fullscreenHintPhase = 2;
			break;
		case 2:
			_fullscreenHintY -= 5;
			if (_fullscreenHintY <= 16)
			{
				_fullscreenHintY = 16;
				_fullscreenHintPhase = 3;
			}
			break;
		case 3:
			_fullscreenHintHold++;
			if (_fullscreenHintHold >= 95) _fullscreenHintPhase = 4;
			break;
		default:
			_fullscreenHintY -= 10;
			if (_fullscreenHintY < -58)
			{
				StopFullscreenHint();
				return;
			}
			break;
		}
		_fullscreenHint.Top = _fullscreenHintY;
	}
	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams cp = base.CreateParams;
			cp.Style |= 0x00020000 | 0x00010000;
			return cp;
		}
	}

	protected override void WndProc(ref Message m)
	{
		if (m.Msg == 0x0084 && WindowState != FormWindowState.Maximized)
		{
			base.WndProc(ref m);
			if (m.Result == (IntPtr)1)
			{
				Point p = PointToClient(Cursor.Position);
				int edge = 8;
				bool left = p.X < edge;
				bool right = p.X >= Width - edge;
				bool top = p.Y < edge;
				bool bottom = p.Y >= Height - edge;
				if (top && left) m.Result = (IntPtr)13;
				else if (top && right) m.Result = (IntPtr)14;
				else if (bottom && left) m.Result = (IntPtr)16;
				else if (bottom && right) m.Result = (IntPtr)17;
				else if (left) m.Result = (IntPtr)10;
				else if (right) m.Result = (IntPtr)11;
				else if (top) m.Result = (IntPtr)12;
				else if (bottom) m.Result = (IntPtr)15;
			}
			return;
		}
		base.WndProc(ref m);
	}

	private void MainKeyDown(object sender, KeyEventArgs e)
	{
		if (e.KeyCode == Keys.F11)
		{
			ToggleFullscreen();
			e.SuppressKeyPress = true;
		}
		else if (e.Control && e.KeyCode == Keys.T)
		{
			CreateTab(null, first: false);
			e.SuppressKeyPress = true;
		}
		else if (e.Control && e.KeyCode == Keys.W)
		{
			if (Active != null)
			{
				CloseTab(Active);
			}
			e.SuppressKeyPress = true;
		}
		else if (e.Control && e.KeyCode == Keys.L)
		{
			_address.Focus();
			_address.SelectAll();
			e.SuppressKeyPress = true;
		}
		else if (e.Control && e.KeyCode == Keys.B)
		{
			TogglePanel();
			e.SuppressKeyPress = true;
		}
		else if (e.Control && e.KeyCode == Keys.E)
		{
			ExportScene(e.Shift ? "obj" : "glb");
			e.SuppressKeyPress = true;
		}
		else if (e.KeyCode == Keys.F5)
		{
			ReloadPage();
			e.SuppressKeyPress = true;
		}
		else if (e.Alt && e.KeyCode == Keys.Left)
		{
			NavigateBack();
			e.SuppressKeyPress = true;
		}
		else if (e.Alt && e.KeyCode == Keys.Right)
		{
			NavigateForward();
			e.SuppressKeyPress = true;
		}
		else if (e.Control && (e.KeyCode == Keys.Oemplus || e.KeyCode == Keys.Add))
		{
			ZoomBy(0.1);
			e.SuppressKeyPress = true;
		}
		else if (e.Control && e.KeyCode == Keys.OemMinus)
		{
			ZoomBy(-0.1);
			e.SuppressKeyPress = true;
		}
		else if (e.Control && e.KeyCode == Keys.D0)
		{
			ZoomBy(0.0);
			e.SuppressKeyPress = true;
		}
		else if (e.Control && e.KeyCode == Keys.O)
		{
			OpenFileDialogForModel();
			e.SuppressKeyPress = true;
		}
	}

	private void ZoomBy(double delta)
	{
		TabCtx active = Active;
		if (active != null && active.View.CoreWebView2 != null)
		{
			double num = ((delta == 0.0) ? 1.0 : (active.View.ZoomFactor + delta));
			if (num < 0.25)
			{
				num = 0.25;
			}
			if (num > 4.0)
			{
				num = 4.0;
			}
			active.View.ZoomFactor = num;
			SetStatus("zoom " + (int)Math.Round(num * 100.0) + "%");
		}
	}

	private void RevealFile(string file)
	{
		try
		{
			Process.Start("explorer.exe", "/select,\"" + file + "\"");
		}
		catch (Exception)
		{
		}
	}

	private void SetStatus(string text)
	{
		if (_status != null)
		{
			_status.Text = text;
		}
		PushPanel(new Dictionary<string, object>
		{
			{ "type", "toast" },
			{ "text", text }
		});
	}

	private void HandleDownload(TabCtx tab, CoreWebView2DownloadStartingEventArgs e)
	{
		try
		{
			CoreWebView2DownloadOperation op = e.DownloadOperation;
			string text = op.Uri ?? "";
			string text2 = HostOf(text);
			if (string.IsNullOrEmpty(text2) && tab != null)
			{
				text2 = HostOf(tab.Url);
			}
			string text3 = _settings.DownloadDir(text2);
			Directory.CreateDirectory(text3);
			string text4 = FileNameFromUrl(text);
			string text5 = "";
			try
			{
				text5 = Path.GetFileName(e.ResultFilePath);
			}
			catch (Exception)
			{
			}
			if (!string.IsNullOrEmpty(text5) && text5.IndexOf('.') > 0)
			{
				text4 = text5;
			}
			if (string.IsNullOrEmpty(text4))
			{
				text4 = "arquivo-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".bin";
			}
			string full = UniquePath(text3, text4);
			e.ResultFilePath = full;
			Log.W("download iniciado: " + text + " -> " + full);
			SetStatus("baixando: " + full);
			op.StateChanged += (object param0, object param1) =>
			{
				try
				{
					if (op.State == CoreWebView2DownloadState.Completed)
					{
						OnDownloadDone(tab, op, full);
					}
					else if (op.State == CoreWebView2DownloadState.Interrupted)
					{
						Log.W("download interrompido: " + op.InterruptReason);
						SetStatus("download interrompido: " + op.InterruptReason);
					}
				}
				catch (Exception ex3)
				{
					Log.W("ERRO download: " + ex3.Message);
				}
			};
		}
		catch (Exception ex2)
		{
			SetStatus("download falhou: " + ex2.Message);
		}
	}

	private void OnDownloadDone(TabCtx tab, CoreWebView2DownloadOperation op, string path)
	{
		try
		{
			if (!File.Exists(path))
			{
				Log.W("download sem arquivo: " + path);
				return;
			}
			byte[] array = File.ReadAllBytes(path);
			string text = Sniff.Identify(array);
			Log.W("download pronto: " + path + " (" + array.Length + " B, " + (string.IsNullOrEmpty(text) ? "?" : text) + ")");
			if (string.IsNullOrEmpty(text) || text == "-")
			{
				SetStatus("baixado: " + path);
				return;
			}
			string text2 = Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
			if (text2 != text)
			{
				string text3 = Path.ChangeExtension(path, text);
				try
				{
					if (File.Exists(text3))
					{
						text3 = UniquePath(Path.GetDirectoryName(text3), Path.GetFileName(text3));
					}
					File.Move(path, text3);
					path = text3;
				}
				catch (Exception ex)
				{
					Log.W("não renomeei: " + ex.Message);
				}
			}
			long num = (long)_settings.maxFileMB * 1024L * 1024;
			if (!_settings.FormatOn(text) || array.Length > num)
			{
				SetStatus("baixado: " + path);
				return;
			}
			CaptureAsset captureAsset = new CaptureAsset();
			captureAsset.key = "file:" + path;
			captureAsset.url = op.Uri ?? "";
			captureAsset.mime = "";
			captureAsset.format = text;
			captureAsset.size = array.Length;
			captureAsset.bytes = array;
			captureAsset.ts = DateTime.Now;
			captureAsset.name = Path.GetFileName(path);
			tab.Assets[captureAsset.key] = captureAsset;
			SetStatus("baixado: " + captureAsset.name + " (" + SizeText(captureAsset.size) + ")");
			if (_settings.openFolderAfterSave)
			{
				RevealFile(path);
			}
			if (tab == Active)
			{
				AnnounceDownload(captureAsset.key);
			}
			RefreshHome();
			if (_settings.autoFbx)
			{
				FbxAuto(captureAsset);
			}
		}
		catch (Exception ex2)
		{
			Log.W("ERRO pos-download: " + ex2.Message);
		}
	}

	private void AnnounceDownload(string key)
	{
		try
		{
			bool flag = _side != null && !_panelExpanded;
			if (flag)
			{
				SetPanelExpanded(true);
			}
			PushAssets();
			Dictionary<string, object> dictionary = new Dictionary<string, object>();
			dictionary["type"] = "flash";
			dictionary["key"] = key ?? "";
			PushPanel(dictionary);
			Log.W("painel: anuncio de download " + (key ?? "") + (flag ? " (painel estava fechado, abri)" : ""));
		}
		catch (Exception ex)
		{
			Log.W("ERRO anuncio: " + ex.Message);
		}
	}

	private void HandleRuntimeLog(TabCtx tab, Dictionary<string, object> message)
	{
		string eventName = Log.SafeValue(Str(message, "event"));
		string errorName = Log.SafeValue(Str(message, "name"));
		string origin = Log.SafeUrl(Str(message, "origin"));
		string detail = "contexto=" + ((tab == null) ? "painel" : "aba=" + _tabs.IndexOf(tab))
			+ "; evento=" + eventName
			+ "; tipo=" + errorName
			+ "; origem=" + origin
			+ "; linha=" + Int(message, "line")
			+ "; coluna=" + Int(message, "column")
			+ "; mensagem=" + Log.SafeValue(Str(message, "message"));
		if (eventName == "runtime.ready")
		{
			Log.Trace("javascript.runtime", detail);
		}
		else
		{
			Log.Error("javascript.runtime", detail);
		}
	}

	private void HandlePageMessage(TabCtx tab, string json)
	{
		Dictionary<string, object> dictionary = ParseMessage(json);
		if (dictionary == null)
		{
			return;
		}
		string text = Str(dictionary, "type");
		if (text == "runtime-log")
		{
			HandleRuntimeLog(tab, dictionary);
			return;
		}
		if (text.Length > 0)
		{
			if (text.IndexOf("chunk", StringComparison.OrdinalIgnoreCase) < 0)
			{
				Log.Trace("bridge.page", "aba=" + _tabs.IndexOf(tab) + "; tipo=" + Log.SafeValue(text) + "; bytesJson=" + Encoding.UTF8.GetByteCount(json ?? ""));
			}
			switch (text)
			{
			case "home-req":
				SendHomeStats(tab);
				return;
			case "open-external":
				Shell.OpenUrl(Str(dictionary, "url"));
				return;
			case "copy-text":
				try
				{
					Clipboard.SetText(Str(dictionary, "text"));
					SetStatus("mensagem copiada");
					return;
				}
				catch (Exception)
				{
					SetStatus("não foi possível copiar a mensagem");
					return;
				}
			case "viewer-ready":
				tab.ViewerReady = true;
				Log.W("viewer: ready");
				SendViewerPayload(tab);
				PushAnims(tab);
				return;
			case "anim-load":
				SendAnimFile(tab, Str(dictionary, "name"));
				return;
			case "anim-import":
			{
				string text6 = AnimFolder();
				if (text6 == null)
				{
					SetStatus("pasta aNIMACOES MIXAMO não encontrada ao lado do app");
					return;
				}
				try
				{
					Process.Start("explorer.exe", "\"" + text6 + "\"");
				}
				catch (Exception ex3)
				{
					Log.W("anim pasta: " + ex3.Message);
				}
				PushAnims(tab);
				SetStatus("animações: " + text6);
				return;
			}
			case "viewer-info":
			{
				int num = Int(dictionary, "meshes");
				int num2 = Int(dictionary, "triangles");
				int num3 = Int(dictionary, "skinned");
				int num4 = Int(dictionary, "bones");
				Log.W("viewer: " + num + " malha(s), " + num2 + " triângulos, " + Int(dictionary, "vertices") + " vértices" + ((num3 > 0) ? (" · já tem esqueleto (" + num4 + " ossos, " + num3 + " malha(s) com skin)") : " · sem skin"));
				SetStatus("visualizador: " + num + " malha(s), " + num2 + " triângulos" + ((num3 > 0) ? " · com esqueleto" : ""));
				if (_settings.skeleton)
				{
					AutoRig(tab);
				}
				return;
			}
			case "rig-source-skeleton":
				ApplyViewerSkeleton(tab, dictionary);
				return;
			case "rig-source-begin":
			{
				int expected = Int(dictionary, "bytes");
				if (expected < 20 || expected > 128 * 1024 * 1024)
				{
					AbortRigSource(tab, "tamanho da geometria descomprimida inválido");
					return;
				}
				tab.RigSourceStream?.Dispose();
				tab.RigSourceStream = new MemoryStream(Math.Min(expected, 16 * 1024 * 1024));
				tab.RigSourceExpectedBytes = expected;
				Log.W("rig: recebendo GLB descomprimido (" + expected + " B)");
				return;
			}
			case "rig-source-chunk":
			{
				if (tab.RigSourceStream == null || tab.RigSourceExpectedBytes <= 0)
				{
					return;
				}
				try
				{
					byte[] chunk = Convert.FromBase64String(Str(dictionary, "data"));
					if (tab.RigSourceStream.Length + chunk.Length > tab.RigSourceExpectedBytes)
					{
						AbortRigSource(tab, "os blocos da geometria excederam o tamanho anunciado");
						return;
					}
					tab.RigSourceStream.Write(chunk, 0, chunk.Length);
				}
				catch (Exception ex)
				{
					AbortRigSource(tab, "falha ao receber a geometria: " + ex.Message);
				}
				return;
			}
			case "rig-source-end":
			{
				if (tab.RigSourceStream == null)
				{
					AbortRigSource(tab, "a transferência da geometria terminou sem início");
					return;
				}
				byte[] decoded = tab.RigSourceStream.ToArray();
				int expected = tab.RigSourceExpectedBytes;
				tab.RigSourceStream.Dispose();
				tab.RigSourceStream = null;
				tab.RigSourceExpectedBytes = 0;
				if (decoded.Length != expected)
				{
					AbortRigSource(tab, "geometria incompleta (" + decoded.Length + "/" + expected + " B)");
					return;
				}
				tab.RigSourceBytes = decoded;
				tab.RigSourcePending = false;
				Log.W("rig: GLB sem Meshopt recebido (" + decoded.Length + " B)");
				string action = tab.RigSourceAction ?? "auto";
				tab.RigSourceAction = "auto";
				if (action == "humanoid") ForceHumanoid(tab);
				else if (action == "show") ShowRig(tab);
				else AutoRig(tab);
				return;
			}
			case "rig-source-error":
				AbortRigSource(tab, Str(dictionary, "text"));
				return;
			case "rig-source-warning":
				Log.W("rig: " + Str(dictionary, "text"));
				return;
			case "viewer-fail":
			{
				string text8 = Str(dictionary, "text");
				Log.W("viewer falhou: " + text8);
				SetStatus(string.IsNullOrEmpty(text8) ? "visualizador falhou" : text8);
				return;
			}
			case "viewer-rig":
				if (tab.RigSourceBytes == null || tab.RigSourceBytes.Length == 0) RequestRigSource(tab, "show");
				else ShowRig(tab);
				return;
			case "rig-done":
				Log.W("rig: visualizador desenhou " + Str(dictionary, "bones") + " osso(s)");
				return;
			case "rig-edit":
				SaveRigEdit(tab, dictionary);
				return;
			case "rig-humanoid":
				ForceHumanoid(tab);
				return;
			case "rig-reset":
			{
				string text7 = CacheKeyOf(tab);
				if (!string.IsNullOrEmpty(text7) && _rigCache.Remove(text7))
				{
					SaveRigCache();
					Log.W("rig: desenho salvo descartado do cache · " + Short(text7, 40));
				}
				tab.Rig = null;
				tab.RigEdited = false;
				AutoRig(tab);
				return;
			}
			case "viewer-fbx":
			{
				string text9 = Str(dictionary, "anim");
				ExportViewerFbx(tab, Int(dictionary, "tris"), Bool(dictionary, "zip", fallback: false) && string.IsNullOrEmpty(text9), text9);
				return;
			}
			case "viewer-save":
			{
				if (tab.ViewerBytes == null || tab.ViewerBytes.Length == 0)
				{
					SetStatus("esse modelo veio da web: use o download do painel ou o Ctrl+S do site");
					return;
				}
				string text2 = (tab.ViewerFormat ?? "").Trim().TrimStart('.').ToLowerInvariant();
				if (string.IsNullOrEmpty(text2))
				{
					text2 = "glb";
				}
				string text3 = Str(dictionary, "format").Trim().TrimStart('.').ToLowerInvariant();
				if (string.IsNullOrEmpty(text3) || text3 == "original")
				{
					text3 = text2;
				}
				bool flag = text2 == "glb" || text2 == "gltf";
				string info = null;
				byte[] bytes;
				try
				{
					if (text3 == "glb" && flag)
					{
						bytes = GlbForDownload(tab, out info);
					}
					else if (text3 == "fbx" && flag)
					{
						int maxTriangles = (dictionary.ContainsKey("tris") ? Int(dictionary, "tris") : _settings.fbxTriangles);
						bytes = Program.FbxFromGlbStatic(RigGeometryBytesOf(tab), Path.GetFileNameWithoutExtension(string.IsNullOrEmpty(tab.ViewerName) ? "modelo" : tab.ViewerName), out info, RigDrawnOnly(tab), maxTriangles, LoadAnim(Str(dictionary, "anim")));
					}
					else
					{
						switch (text3)
						{
						case "obj":
						case "stl":
						case "ply":
						{
							if (!flag)
							{
								break;
							}
							G3 g = GltfRead.Load(RigGeometryBytesOf(tab));
							string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(string.IsNullOrEmpty(tab.ViewerName) ? "modelo" : tab.ViewerName);
							if (text3 == "obj")
							{
								bytes = MeshOut.Obj(g, fileNameWithoutExtension);
							}
							else
							{
								bytes = ((!(text3 == "stl")) ? MeshOut.Ply(g, fileNameWithoutExtension) : MeshOut.Stl(g, fileNameWithoutExtension));
							}
							info = g.Triangles + " triângulos (só geometria)";
							goto end_IL_04e3;
						}
						}
						bytes = tab.ViewerBytes;
						text3 = text2;
						info = "arquivo original";
					}
					end_IL_04e3:;
				}
				catch (Exception ex)
				{
					Log.W("download " + text3 + " falhou: " + ex.Message);
					SetStatus("download " + text3 + ": " + ex.Message);
					return;
				}
				string host = HostOf(tab.ViewerUrl ?? tab.Url);
				string text4 = _settings.DownloadDir(host);
				try
				{
					Directory.CreateDirectory(text4);
				}
				catch (Exception)
				{
				}
				string suggestedName = NextAssetName(text4, text3) + "." + text3;
				string text5 = ChooseSavePath(suggestedName, text3, host);
				if (string.IsNullOrEmpty(text5))
				{
					SetStatus("download cancelado");
					return;
				}
				File.WriteAllBytes(text5, bytes);
				Log.W("visualizador: baixado " + text5 + " (" + text3 + ") · " + info);
				SetStatus("salvo: " + text5 + ((info == null) ? "" : (" · " + info)));
				if (_settings.openFolderAfterSave)
				{
					RevealFile(text5);
				}
				RefreshHome();
				return;
			}
			}
		}
		string text10 = Str(dictionary, "t");
		if (text10 != "bytes.chunk" && text10 != "reply.chunk")
		{
			Log.W("page: " + text10 + ((text10 == "notice") ? (" " + Str(dictionary, "message")) : ""));
		}
		switch (text10)
		{
		case "bytes.begin":
		{
			Transfer transfer3 = new Transfer();
			transfer3.kind = "bytes";
			transfer3.url = Str(dictionary, "url");
			transfer3.mime = Str(dictionary, "mime");
			transfer3.format = Str(dictionary, "format");
			_xfer[Str(dictionary, "id")] = transfer3;
			break;
		}
		case "bytes.chunk":
		case "reply.chunk":
		{
			if (_xfer.TryGetValue(Str(dictionary, "id"), out var value2))
			{
				AppendChunk(value2, Str(dictionary, "data"));
			}
			break;
		}
		case "bytes.end":
		{
			if (_xfer.TryGetValue(Str(dictionary, "id"), out var value3))
			{
				_xfer.Remove(Str(dictionary, "id"));
				StoreCaptured(tab, value3);
			}
			break;
		}
		case "reply.begin":
		{
			Transfer transfer2 = new Transfer();
			transfer2.kind = "reply";
			transfer2.rid = Str(dictionary, "rid");
			transfer2.ok = Bool(dictionary, "ok", fallback: true);
			transfer2.error = Str(dictionary, "error");
			transfer2.name = Str(dictionary, "name");
			transfer2.meshes = Int(dictionary, "meshes");
			transfer2.triangles = Int(dictionary, "triangles");
			transfer2.info = Obj(dictionary, "info");
			transfer2.format = tab.ExportFormat;
			_xfer[Str(dictionary, "id")] = transfer2;
			break;
		}
		case "reply.end":
		{
			if (_xfer.TryGetValue(Str(dictionary, "id"), out var value))
			{
				_xfer.Remove(Str(dictionary, "id"));
				HandleReply(tab, value);
			}
			break;
		}
		case "reply.meta":
		{
			Transfer transfer = new Transfer();
			transfer.kind = "reply";
			transfer.rid = Str(dictionary, "rid");
			transfer.ok = Bool(dictionary, "ok", fallback: true);
			transfer.error = Str(dictionary, "error");
			transfer.name = Str(dictionary, "name");
			transfer.meshes = Int(dictionary, "meshes");
			transfer.triangles = Int(dictionary, "triangles");
			transfer.info = Obj(dictionary, "info");
			HandleReply(tab, transfer);
			break;
		}
		case "notice":
			SetStatus(Str(dictionary, "message"));
			break;
		}
	}

	private static void AppendChunk(Transfer x, string base64)
	{
		if (string.IsNullOrEmpty(base64))
		{
			return;
		}
		try
		{
			byte[] array = Convert.FromBase64String(base64);
			x.data.Write(array, 0, array.Length);
		}
		catch (Exception)
		{
		}
	}

	private void StoreCaptured(TabCtx tab, Transfer x)
	{
		byte[] array = x.data.ToArray();
		if (array.Length == 0)
		{
			return;
		}
		string text = (x.format ?? "").ToLowerInvariant();
		string text2 = x.url ?? "";
		string text3 = Sniff.Identify(array);
		if (text3 == "-")
		{
			if (!_settings.harvest || !IsHarvestAsset(text))
			{
				Log.W("ignorado (não é modelo): " + text2);
				return;
			}
			text3 = text;
		}
		if (!string.IsNullOrEmpty(text3) && text3 != text)
		{
			Log.W("formato por conteúdo: " + ((text.Length == 0) ? "?" : text) + " -> " + text3 + " url=" + text2);
			text = text3;
		}
		if (string.IsNullOrEmpty(text3) && Sniff.IsTextual(text))
		{
			Log.W("ignorado (conteúdo não confere com " + text + ", " + array.Length + " B): " + text2);
			return;
		}
		if (text.Length == 0)
		{
			Log.W("formato não identificado, ignorado: " + text2);
			return;
		}
		bool flag = _settings.harvest && IsHarvestAsset(text);
		if ((!_settings.FormatOn(text) && !flag) || (_settings.minFileKB > 0 && array.Length < (long)_settings.minFileKB * 1024L))
		{
			return;
		}
		string key = "mem:" + ((text2.Length > 0) ? text2 : ("anon-" + DateTime.Now.Ticks));
		CaptureAsset captureAsset = new CaptureAsset();
		captureAsset.key = key;
		captureAsset.url = text2;
		captureAsset.mime = x.mime ?? "";
		captureAsset.format = text;
		captureAsset.size = array.Length;
		captureAsset.bytes = array;
		captureAsset.ts = DateTime.Now;
		captureAsset.name = NameFor(text2, text);
		string text4 = Path.GetExtension(captureAsset.name).TrimStart('.').ToLowerInvariant();
		if (text4 != text)
		{
			string text5 = Path.GetFileNameWithoutExtension(captureAsset.name);
			if (string.IsNullOrEmpty(text5))
			{
				text5 = "modelo";
			}
			captureAsset.name = text5 + "." + text;
		}
		tab.Assets[key] = captureAsset;
		Log.W("capturado " + captureAsset.name + " (" + captureAsset.size + " B, " + text + ") url=" + text2);
		PushAssets();
		if (_settings.autoDownload)
		{
			WriteAsset(captureAsset, silent: true);
		}
		else if (!flag)
		{
			SetStatus("capturado: " + captureAsset.name + " (" + SizeText(captureAsset.size) + ")");
		}
		else
		{
			SetStatus("modo jogo: " + tab.Assets.Count + " asset(s) na lista");
		}
		if (_settings.autoFbx)
		{
			FbxAuto(captureAsset);
		}
	}

	private static bool IsHarvestAsset(string format)
	{
		string value = (format ?? "").Trim().TrimStart('.').ToLowerInvariant();
		if (Array.IndexOf(AppSettings.AllFormats, value) < 0)
		{
			return Array.IndexOf(HarvestTextures, value) >= 0;
		}
		return true;
	}

	private void HandleReply(TabCtx tab, Transfer x)
	{
		if (x.rid != null && x.rid.StartsWith("exp", StringComparison.Ordinal))
		{
			if (!x.ok)
			{
				Log.W("exportar: falhou " + x.error);
				SetStatus("exportar: " + (string.IsNullOrEmpty(x.error) ? "nada para exportar" : x.error));
				return;
			}
			byte[] bytes = x.data.ToArray();
			string text = (string.IsNullOrEmpty(x.format) ? tab.ExportFormat : x.format);
			string text2 = (string.IsNullOrEmpty(x.name) ? ("cena-" + DateTime.Now.ToString("yyyyMMdd-HHmmss")) : x.name);
			string text3 = text2 + "." + text;
			string text4;
			if (_settings.askSaveLocation)
			{
				text4 = ChooseSavePath(text3, text, HostOf(tab.Url));
				if (string.IsNullOrEmpty(text4))
				{
					SetStatus("exportação cancelada");
					return;
				}
			}
			else
			{
				string text5 = _settings.DownloadDir(HostOf(tab.Url));
				Directory.CreateDirectory(text5);
				text4 = UniquePath(text5, text3);
			}
			File.WriteAllBytes(text4, bytes);
			SetStatus("exportado: " + text4 + " · " + x.meshes + " malha(s), " + x.triangles + " triângulos");
			if (_settings.openFolderAfterSave)
			{
				RevealFile(text4);
			}
			RefreshHome();
		}
		else if (x.info == null)
		{
			Log.W("resposta sem info rid=" + x.rid + " ok=" + x.ok + " err=" + x.error);
		}
		else if (x.info != null)
		{
			tab.Scene = x.info;
			Log.W("cena: " + Int(x.info, "meshes") + " malha(s), " + Int(x.info, "triangles") + " tris, three=" + Str(x.info, "hasThreeGlobal") + ", canvas=" + Str(x.info, "hasCanvas"));
			PushScene();
		}
	}

	private void SendHomeStats(TabCtx tab)
	{
		if (tab == null || tab.IsViewer || tab.View == null || tab.View.CoreWebView2 == null)
		{
			return;
		}
		string text = tab.View.CoreWebView2.Source ?? "";
		if (text.IndexOf("home.html", StringComparison.OrdinalIgnoreCase) < 0)
		{
			return;
		}
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		int num = 0;
		int num2 = 0;
		long num3 = 0L;
		try
		{
			string path = _settings.DownloadDir("");
			if (Directory.Exists(path))
			{
				string[] directories = Directory.GetDirectories(path);
				for (int i = 0; i < directories.Length; i++)
				{
					string key = Path.GetFileName(directories[i]).ToLowerInvariant();
					int num4 = 0;
					try
					{
						string[] files = Directory.GetFiles(directories[i]);
						num4 = files.Length;
						for (int j = 0; j < files.Length; j++)
						{
							try
							{
								FileInfo fileInfo = new FileInfo(files[j]);
								num3 += fileInfo.Length;
								if (fileInfo.LastWriteTime.Date == DateTime.Today)
								{
									num2++;
								}
							}
							catch (Exception)
							{
							}
						}
					}
					catch (Exception)
					{
					}
					if (num4 > 0)
					{
						dictionary[key] = num4;
						num += num4;
					}
				}
			}
		}
		catch (Exception ex3)
		{
			Log.W("ERRO home-stats: " + ex3.Message);
		}
		Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
		dictionary2["type"] = "home-stats";
		dictionary2["counts"] = dictionary;
		dictionary2["total"] = num;
		dictionary2["bytes"] = num3;
		dictionary2["today"] = num2;
		PostToTab(tab, dictionary2);
		StringBuilder stringBuilder = new StringBuilder();
		foreach (string key2 in dictionary.Keys)
		{
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append(", ");
			}
			stringBuilder.Append(key2).Append('=').Append(dictionary[key2]);
			if (stringBuilder.Length > 200)
			{
				break;
			}
		}
		Log.W("home: estatísticas enviadas (" + dictionary.Count + " site(s), " + num + " arquivo(s), " + num2 + " hoje, " + SizeText(num3) + ")" + ((stringBuilder.Length > 0) ? (" " + stringBuilder) : ""));
	}

	private void RefreshHome()
	{
		for (int i = 0; i < _tabs.Count; i++)
		{
			SendHomeStats(_tabs[i]);
		}
	}

	private void SendConfig(TabCtx tab)
	{
		if (tab.View.CoreWebView2 != null)
		{
			Dictionary<string, object> dictionary = new Dictionary<string, object>();
			dictionary["maxCapture"] = _settings.maxFileMB * 1024 * 1024;
			dictionary["harvest"] = _settings.harvest;
			Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
			dictionary2["dir"] = "ext";
			dictionary2["cmd"] = "config";
			dictionary2["config"] = dictionary;
			SendToPage(tab, dictionary2);
		}
	}

	private void SendConfigAll()
	{
		for (int i = 0; i < _tabs.Count; i++)
		{
			TabCtx tabCtx = _tabs[i];
			if (!tabCtx.IsViewer)
			{
				SendConfig(tabCtx);
			}
		}
	}

	private void ScheduleScan(TabCtx tab)
	{
		if (tab.SceneTimer != null)
		{
			tab.SceneTimer.Dispose();
		}
		Timer timer = new Timer();
		timer.Interval = 3000;
		timer.Tick += (object param0, EventArgs param1) =>
		{
			timer.Stop();
			timer.Dispose();
			RequestScene(tab);
		};
		tab.SceneTimer = timer;
		timer.Start();
	}

	private void RequestScene(TabCtx tab)
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["dir"] = "ext";
		dictionary["cmd"] = "scene-info";
		dictionary["id"] = "scan" + ++_seq;
		SendToPage(tab, dictionary);
	}

	private void ExportScene(string format)
	{
		TabCtx active = Active;
		if (active == null || active.View.CoreWebView2 == null)
		{
			SetStatus("nenhuma aba ativa");
			return;
		}
		active.ExportFormat = ((format == "obj") ? "obj" : "glb");
		Log.W("exportar: pedido " + active.ExportFormat + " url=" + active.Url);
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["dir"] = "ext";
		dictionary["cmd"] = "export";
		dictionary["id"] = "exp" + ++_seq;
		dictionary["format"] = active.ExportFormat;
		SendToPage(active, dictionary);
		SetStatus("exportando a cena como ." + active.ExportFormat + "…");
	}

	private static void SendToPage(TabCtx tab, Dictionary<string, object> msg)
	{
		if (tab.View.CoreWebView2 == null)
		{
			return;
		}
		JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
		javaScriptSerializer.MaxJsonLength = int.MaxValue;
		try
		{
			tab.View.CoreWebView2.PostWebMessageAsJson(javaScriptSerializer.Serialize(msg));
		}
		catch (Exception)
		{
		}
	}

	private static bool IsModelFile(string path)
	{
		if (string.IsNullOrEmpty(path) || path.IndexOf("://", StringComparison.Ordinal) >= 0)
		{
			return false;
		}
		try
		{
			if (!File.Exists(path))
			{
				return false;
			}
			return Array.IndexOf(ViewerExts, Path.GetExtension(path).ToLowerInvariant()) >= 0;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private TabCtx NewViewerTab()
	{
		TabCtx tabCtx = CreateTab(Paths.UriOf(Paths.In("native/ui/viewer.html")), first: false);
		if (tabCtx == null)
		{
			return null;
		}
		tabCtx.Kind = "viewer";
		tabCtx.Title = "visualizador 3D";
		tabCtx.TabButton.Text = "\ud83d\udc41 visualizador";
		return tabCtx;
	}

	private void LoadViewerFile(TabCtx tab, string path)
	{
		if (tab == null)
		{
			return;
		}
		ResetRigSource(tab);
		try
		{
			FileInfo fileInfo = new FileInfo(path);
			long num = (long)_settings.maxFileMB * 1024L * 1024;
			if (fileInfo.Length > num)
			{
				SetStatus("grande demais para o visualizador (" + SizeText(fileInfo.Length) + ")");
				return;
			}
			tab.ViewerName = fileInfo.Name;
			tab.ViewerFormat = fileInfo.Extension.TrimStart('.').ToLowerInvariant();
			tab.ViewerUrl = "";
			tab.ViewerBytes = File.ReadAllBytes(path);
			tab.TabButton.Text = "\ud83d\udc41 " + Short(fileInfo.Name, 20);
			Log.W("visualizador: arquivo " + fileInfo.FullName + " (" + fileInfo.Length + " B)");
			SetStatus("carregando " + fileInfo.Name + "…");
		}
		catch (Exception ex)
		{
			SetStatus("não foi possível abrir: " + ex.Message);
		}
	}

	private void OpenViewerAsset(CaptureAsset a)
	{
		if (a == null)
		{
			SetStatus("arquivo não está mais na memória");
			return;
		}
		TabCtx tabCtx = NewViewerTab();
		if (tabCtx != null)
		{
			ResetRigSource(tabCtx);
			tabCtx.ViewerName = a.name;
			tabCtx.ViewerFormat = (a.format ?? "").ToLowerInvariant();
			tabCtx.ViewerUrl = a.url ?? "";
			tabCtx.ViewerBytes = a.bytes;
			tabCtx.TabButton.Text = "\ud83d\udc41 " + Short(a.name, 20);
			Log.W("visualizador: captura " + a.name + " (" + a.size + " B)");
		}
	}

	private void OpenViewerUrl(string url)
	{
		if (!string.IsNullOrEmpty(url))
		{
			TabCtx tabCtx = NewViewerTab();
			if (tabCtx != null)
			{
				ResetRigSource(tabCtx);
				string text = FileNameFromUrl(url);
				string text2 = Path.GetExtension(text ?? "").TrimStart('.').ToLowerInvariant();
				tabCtx.ViewerName = (string.IsNullOrEmpty(text) ? "modelo" : text);
				tabCtx.ViewerFormat = (string.IsNullOrEmpty(text2) ? "glb" : text2);
				tabCtx.ViewerUrl = url;
				tabCtx.ViewerBytes = null;
				tabCtx.TabButton.Text = "\ud83d\udc41 " + Short(tabCtx.ViewerName, 20);
				SetStatus("carregando modelo da web…");
			}
		}
	}

	private void OpenFileDialogForModel()
	{
		using OpenFileDialog openFileDialog = new OpenFileDialog();
		openFileDialog.Title = "Abrir modelo 3D no visualizador";
		openFileDialog.Filter = "Modelos 3D|*.glb;*.gltf;*.obj;*.fbx;*.stl;*.ply;*.dae;*.3ds|Todos os arquivos|*.*";
		openFileDialog.CheckFileExists = true;
		if (openFileDialog.ShowDialog(this) == DialogResult.OK)
		{
			TabCtx tab = NewViewerTab();
			LoadViewerFile(tab, openFileDialog.FileName);
		}
	}

	private void SendViewerPayload(TabCtx tab)
	{
		if (tab == null || !tab.IsViewer || !tab.ViewerReady || tab.ViewerSent || tab.View == null || tab.View.CoreWebView2 == null)
		{
			return;
		}
		tab.ViewerSent = true;
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["type"] = "viewer-open";
		dictionary["name"] = tab.ViewerName;
		dictionary["format"] = tab.ViewerFormat;
		dictionary["url"] = tab.ViewerUrl ?? "";
		dictionary["size"] = ((tab.ViewerBytes != null) ? tab.ViewerBytes.Length : 0);
		PostToTab(tab, dictionary);
		if (tab.ViewerBytes != null)
		{
			for (int i = 0; i < tab.ViewerBytes.Length; i += 294912)
			{
				int length = Math.Min(294912, tab.ViewerBytes.Length - i);
				Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
				dictionary2["type"] = "viewer-chunk";
				dictionary2["data"] = Convert.ToBase64String(tab.ViewerBytes, i, length);
				PostToTab(tab, dictionary2);
			}
		}
		Dictionary<string, object> dictionary3 = new Dictionary<string, object>();
		dictionary3["type"] = "viewer-end";
		PostToTab(tab, dictionary3);
		Log.W("visualizador: enviados " + ((tab.ViewerBytes != null) ? tab.ViewerBytes.Length : 0) + " B");
	}

	private void PostToTab(TabCtx tab, Dictionary<string, object> msg)
	{
		if (tab == null || tab.View == null || tab.View.CoreWebView2 == null)
		{
			return;
		}
		try
		{
			tab.View.CoreWebView2.PostWebMessageAsJson(_js.Serialize(msg));
		}
		catch (Exception ex)
		{
			Log.W("ERRO post aba: " + ex.Message);
		}
	}

	internal static string AnimFolder()
	{
		try
		{
			string text = Path.Combine(Paths.AppDir, "aNIMACOES MIXAMO");
			if (Directory.Exists(text))
			{
				return text;
			}
			text = Path.Combine(Environment.CurrentDirectory, "aNIMACOES MIXAMO");
			if (Directory.Exists(text))
			{
				return text;
			}
		}
		catch (Exception)
		{
		}
		return null;
	}

	private static List<Dictionary<string, object>> AnimList()
	{
		List<Dictionary<string, object>> list = new List<Dictionary<string, object>>();
		string text = AnimFolder();
		if (text == null)
		{
			return list;
		}
		try
		{
			string[] files = Directory.GetFiles(text, "*.fbx");
			Array.Sort(files, StringComparer.OrdinalIgnoreCase);
			for (int i = 0; i < files.Length; i++)
			{
				Dictionary<string, object> dictionary = new Dictionary<string, object>();
				dictionary["name"] = Path.GetFileNameWithoutExtension(files[i]);
				dictionary["size"] = new FileInfo(files[i]).Length;
				list.Add(dictionary);
			}
		}
		catch (Exception ex)
		{
			Log.W("anims: " + ex.Message);
		}
		return list;
	}

	private void PushAnims(TabCtx tab)
	{
		List<Dictionary<string, object>> list = AnimList();
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["type"] = "anims";
		dictionary["items"] = list;
		PostToTab(tab, dictionary);
		Log.W("anims: " + list.Count + " animação(ões) em " + (AnimFolder() ?? "(sem pasta)"));
	}

	private MixAnim LoadAnim(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return null;
		}
		string text = AnimFolder();
		if (text == null)
		{
			Log.W("anim: pasta aNIMACOES MIXAMO não encontrada");
			return null;
		}
		try
		{
			string text2 = Path.Combine(text, name + ".fbx");
			if (!File.Exists(text2))
			{
				text2 = null;
				string[] files = Directory.GetFiles(text, "*.fbx");
				for (int i = 0; i < files.Length; i++)
				{
					if (string.Equals(Path.GetFileNameWithoutExtension(files[i]), name, StringComparison.OrdinalIgnoreCase))
					{
						text2 = files[i];
						break;
					}
				}
				if (text2 == null)
				{
					Log.W("anim: não achei " + name);
					return null;
				}
			}
			MixAnim mixAnim = FbxAnim.Read(File.ReadAllBytes(text2), Path.GetFileNameWithoutExtension(text2));
			Log.W("anim: " + mixAnim.Name + " · " + mixAnim.Bones.Count + " osso(s) · " + mixAnim.Duration.ToString("0.00") + " s");
			return (mixAnim.Bones.Count > 0) ? mixAnim : null;
		}
		catch (Exception ex)
		{
			Log.W("anim falhou (" + name + "): " + ex.Message);
			return null;
		}
	}

	private void SendAnimFile(TabCtx tab, string name)
	{
		string text = AnimFolder();
		if (text == null || string.IsNullOrEmpty(name))
		{
			return;
		}
		try
		{
			string path = Path.Combine(text, name + ".fbx");
			if (!File.Exists(path))
			{
				SetStatus("não achei a animação " + name);
				return;
			}
			byte[] array = File.ReadAllBytes(path);
			Dictionary<string, object> dictionary = new Dictionary<string, object>();
			dictionary["type"] = "anim-open";
			dictionary["name"] = Path.GetFileNameWithoutExtension(path);
			dictionary["size"] = array.Length;
			PostToTab(tab, dictionary);
			for (int i = 0; i < array.Length; i += 294912)
			{
				int length = Math.Min(294912, array.Length - i);
				Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
				dictionary2["type"] = "anim-chunk";
				dictionary2["data"] = Convert.ToBase64String(array, i, length);
				PostToTab(tab, dictionary2);
			}
			Dictionary<string, object> dictionary3 = new Dictionary<string, object>();
			dictionary3["type"] = "anim-end";
			PostToTab(tab, dictionary3);
			Log.W("anim: enviados " + array.Length + " B de " + Path.GetFileName(path));
		}
		catch (Exception ex)
		{
			Log.W("anim envio falhou: " + ex.Message);
		}
	}

	private static string Short(string s, int max)
	{
		s = s ?? "";
		if (s.Length > max)
		{
			return s.Substring(0, max) + "…";
		}
		return s;
	}

	private void SideMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
	{
		Dictionary<string, object> dictionary = ParseMessage(e.WebMessageAsJson);
		if (dictionary == null)
		{
			return;
		}
		if (Str(dictionary, "type") == "runtime-log")
		{
			HandleRuntimeLog(null, dictionary);
			return;
		}
		string text = Str(dictionary, "cmd");
		Log.W("panel: " + text);
		switch (text)
		{
		case "hello":
			PushAssets();
			PushScene();
			break;
		case "download":
			WriteKey(Str(dictionary, "key"));
			break;
		case "download-all":
		{
			object obj = (dictionary.ContainsKey("keys") ? dictionary["keys"] : null);
			object[] array = obj as object[];
			ArrayList arrayList = obj as ArrayList;
			int num = array?.Length ?? arrayList?.Count ?? 0;
			for (int i = 0; i < num; i++)
			{
				WriteKey(Convert.ToString((array != null) ? array[i] : arrayList[i]), saveAs: false);
			}
			break;
		}
		case "convert":
			ConvertKey(Str(dictionary, "key"));
			break;
		case "fbx":
			FbxFromAsset(FindAsset(Str(dictionary, "key")), null, _settings.fbxTriangles, zip: false);
			break;
		case "copy":
			try
			{
				Clipboard.SetText(Str(dictionary, "text"));
				SetStatus("link copiado");
				break;
			}
			catch (Exception)
			{
				SetStatus("não foi possível copiar");
				break;
			}
		case "export":
			ExportScene(Str(dictionary, "format"));
			break;
		case "scan":
		{
			TabCtx active = Active;
			if (active != null)
			{
				RequestScene(active);
			}
			break;
		}
		case "clear":
			Active?.Assets.Clear();
			PushAssets();
			SetStatus("\u00C1rea de captura limpa.");
			break;
		case "open-folder":
			try
			{
				string text3 = _settings.DownloadDir("");
				Directory.CreateDirectory(text3);
				Process.Start("explorer.exe", "\"" + text3 + "\"");
				break;
			}
			catch (Exception)
			{
				break;
			}
		case "settings":
			ShowSettings();
			break;
		case "hide-panel":
			SetPanelExpanded(false);
			break;
		case "preview":
			OpenViewerAsset(FindAsset(Str(dictionary, "key")));
			break;
		case "rig-thumb":
			PushRigThumb(Str(dictionary, "key"));
			break;
		case "rig-visible":
			_settings.skeleton = Bool(dictionary, "on", fallback: true);
			_settings.Save();
			Log.W("painel: Visualiza\u00E7\u00E3o de esqueleto = " + (_settings.skeleton ? "ativada" : "desativada"));
			SetStatus(_settings.skeleton ? "Visualiza\u00E7\u00E3o de esqueletos ativada." : "Visualiza\u00E7\u00E3o de esqueleto desativada.");
			break;
		case "preview-url":
			OpenViewerUrl(Str(dictionary, "url"));
			break;
		case "open-file":
			OpenFileDialogForModel();
			break;
		case "open-url":
		{
			string text2 = Str(dictionary, "url");
			if (!string.IsNullOrEmpty(text2))
			{
				CreateTab(text2, first: false);
			}
			break;
		}
		}
	}

	private void PushRigThumb(string key)
	{
		CaptureAsset captureAsset = FindAsset(key);
		if (captureAsset == null || captureAsset.bytes == null || captureAsset.bytes.Length == 0)
		{
			return;
		}
		string text = (captureAsset.format ?? "").ToLowerInvariant();
		if (text != "glb" && text != "gltf")
		{
			return;
		}
		if (!_rigThumbs.TryGetValue(key, out var value))
		{
			try
			{
				Program.RigData rigData = Program.RigOf(captureAsset.bytes);
				value = RigThumbSvg(rigData);
				_rigThumbs[key] = value;
				Log.W("painel: holograma do esqueleto gerado (" + rigData.Bones.Count + " ossos) · " + Short(captureAsset.name, 24));
			}
			catch (Exception ex)
			{
				Log.W("holograma falhou: " + ex.Message);
				return;
			}
		}
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["type"] = "rig-thumb";
		dictionary["key"] = key;
		dictionary["svg"] = value;
		PushPanel(dictionary);
	}

	private static string RigThumbSvg(Program.RigData d)
	{
		float num = float.MaxValue;
		float num2 = float.MinValue;
		float num3 = float.MaxValue;
		float num4 = float.MinValue;
		for (int i = 0; i < d.Bones.Count; i++)
		{
			RigBone rigBone = d.Bones[i];
			if (rigBone.X < num)
			{
				num = rigBone.X;
			}
			if (rigBone.X > num2)
			{
				num2 = rigBone.X;
			}
			if (rigBone.Y < num3)
			{
				num3 = rigBone.Y;
			}
			if (rigBone.Y > num4)
			{
				num4 = rigBone.Y;
			}
		}
		float num5 = Math.Max(num2 - num, 0.001f);
		float num6 = Math.Max(num4 - num3, 0.001f);
		float num7 = Math.Min(84f / num5, 84f / num6);
		float num8 = 8f + (84f - num5 * num7) * 0.5f;
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("<svg viewBox='0 0 100 100' preserveAspectRatio='xMidYMid meet'>");
		for (int j = 0; j < d.Bones.Count; j++)
		{
			RigBone rigBone2 = d.Bones[j];
			if (rigBone2.Parent >= 0 && rigBone2.Parent < d.Bones.Count)
			{
				RigBone rigBone3 = d.Bones[rigBone2.Parent];
				stringBuilder.Append("<line x1='").Append(Svg(num8 + (rigBone3.X - num) * num7)).Append("' y1='")
					.Append(Svg(92f - (rigBone3.Y - num3) * num7))
					.Append("' x2='")
					.Append(Svg(num8 + (rigBone2.X - num) * num7))
					.Append("' y2='")
					.Append(Svg(92f - (rigBone2.Y - num3) * num7))
					.Append("' stroke='#22d3ee' stroke-width='3.2' stroke-linecap='round' opacity='0.9'/>");
			}
		}
		for (int k = 0; k < d.Bones.Count; k++)
		{
			RigBone rigBone4 = d.Bones[k];
			stringBuilder.Append("<circle cx='").Append(Svg(num8 + (rigBone4.X - num) * num7)).Append("' cy='")
				.Append(Svg(92f - (rigBone4.Y - num3) * num7))
				.Append("' r='2.8' fill='#a5f3fc'/>");
		}
		stringBuilder.Append("</svg>");
		return stringBuilder.ToString();
	}

	private static string Svg(float v)
	{
		return v.ToString("0.0", CultureInfo.InvariantCulture);
	}

	private void PushPanel(Dictionary<string, object> msg)
	{
		if (!_sideReady || _sideView == null || _sideView.CoreWebView2 == null)
		{
			return;
		}
		try
		{
			_sideView.CoreWebView2.PostWebMessageAsJson(_js.Serialize(msg));
		}
		catch (Exception)
		{
		}
	}

	private static bool IsModelFormat(string format)
	{
		return Array.IndexOf(ModelFormats, (format ?? "").ToLowerInvariant()) >= 0;
	}

	private void PushAssets()
	{
		TabCtx active = Active;
		List<object> list = new List<object>();
		long num = 0L;
		if (active != null)
		{
			List<CaptureAsset> list2 = new List<CaptureAsset>();
			foreach (KeyValuePair<string, CaptureAsset> asset in active.Assets)
			{
				list2.Add(asset.Value);
			}
			list2.Sort((CaptureAsset x, CaptureAsset y) =>
			{
				int num3 = ((!IsModelFormat(x.format)) ? 1 : 0);
				int num4 = ((!IsModelFormat(y.format)) ? 1 : 0);
				return (num3 != num4) ? (num3 - num4) : y.ts.CompareTo(x.ts);
			});
			for (int num2 = 0; num2 < list2.Count; num2++)
			{
				CaptureAsset captureAsset = list2[num2];
				num += captureAsset.size;
				Dictionary<string, object> dictionary = new Dictionary<string, object>();
				dictionary["key"] = captureAsset.key;
				dictionary["url"] = captureAsset.url;
				dictionary["name"] = captureAsset.name;
				dictionary["format"] = captureAsset.format;
				dictionary["mime"] = captureAsset.mime;
				dictionary["size"] = captureAsset.size;
				dictionary["inMemory"] = true;
				list.Add(dictionary);
			}
		}
		Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
		dictionary2["type"] = "assets";
		dictionary2["items"] = list;
		dictionary2["totalBytes"] = num;
		PushPanel(dictionary2);
	}

	private void PushScene()
	{
		TabCtx active = Active;
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["type"] = "scene";
		dictionary["info"] = active?.Scene;
		PushPanel(dictionary);
	}

	private CaptureAsset FindAsset(string key)
	{
		TabCtx active = Active;
		if (active == null || string.IsNullOrEmpty(key))
		{
			return null;
		}
		if (!active.Assets.TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}

	private void WriteKey(string key)
	{
		WriteKey(key, saveAs: true);
	}

	private void WriteKey(string key, bool saveAs)
	{
		CaptureAsset captureAsset = FindAsset(key);
		if (captureAsset == null)
		{
			SetStatus("arquivo não está mais na memória");
		}
		else
		{
			WriteAsset(captureAsset, silent: false, saveAs);
		}
	}

	private void WriteAsset(CaptureAsset a, bool silent)
	{
		WriteAsset(a, silent, saveAs: false);
	}

	private void WriteAsset(CaptureAsset a, bool silent, bool saveAs)
	{
		try
		{
			string text;
			if (saveAs && _settings.askSaveLocation)
			{
				text = ChooseSavePath(a.name, a.format, HostOf(a.url));
				if (string.IsNullOrEmpty(text))
				{
					SetStatus("salvamento cancelado");
					return;
				}
			}
			else
			{
				string text2 = _settings.DownloadDir(HostOf(a.url));
				Directory.CreateDirectory(text2);
				text = UniquePath(text2, a.name);
			}
			byte[] array = a.bytes;
			string info = null;
			if (_settings.skeleton && array != null && string.Equals(a.format, "glb", StringComparison.OrdinalIgnoreCase))
			{
				if (GlbSkin.HasSkin(a.bytes))
				{
					Log.W("download já vinha com esqueleto, mantido como está · " + Short(a.name, 26));
				}
				else
				{
					try
					{
						array = GlbSkin.Apply(a.bytes, out info);
						Log.W("download com esqueleto aplicado: " + info + " (geometria + skin; materiais não são copiados) · " + Short(a.name, 26));
					}
					catch (Exception ex)
					{
						Log.W("esqueleto no download falhou: " + ex.Message);
					}
				}
			}
			File.WriteAllBytes(text, array);
			Log.W("salvo " + text + ((info != null) ? " (com esqueleto)" : ""));
			string text3 = ((info != null) ? " (com esqueleto aplicado)" : "");
			if (!silent)
			{
				SetStatus("salvo: " + text + text3);
			}
			else
			{
				SetStatus("auto-salvo: " + text + text3);
			}
			if (_settings.openFolderAfterSave)
			{
				RevealFile(text);
			}
			RefreshHome();
		}
		catch (Exception ex2)
		{
			SetStatus("erro ao salvar: " + ex2.Message);
		}
	}

	private static string NextAssetName(string dir, string format)
	{
		int i = 1;
		try
		{
			for (; i < 10000; i++)
			{
				if (!File.Exists(Path.Combine(dir, "Download Asset " + i + "." + format)))
				{
					break;
				}
			}
		}
		catch (Exception)
		{
		}
		return "Download Asset " + i;
	}

	private string ChooseSavePath(string suggestedName, string format, string host)
	{
		try
		{
			string text = (format ?? "").Trim().TrimStart('.').ToLowerInvariant();
			if (string.IsNullOrEmpty(text))
			{
				text = "bin";
			}
			string text2 = Sanitize(suggestedName);
			if (string.IsNullOrEmpty(text2))
			{
				text2 = "modelo." + text;
			}
			string text3 = Path.GetExtension(text2).TrimStart('.').ToLowerInvariant();
			if (text3 != text)
			{
				string text4 = Path.GetFileNameWithoutExtension(text2);
				if (string.IsNullOrEmpty(text4))
				{
					text4 = "modelo";
				}
				text2 = text4 + "." + text;
			}
			using SaveFileDialog saveFileDialog = new SaveFileDialog();
			saveFileDialog.Title = "Salvar asset";
			saveFileDialog.FileName = text2;
			saveFileDialog.DefaultExt = text;
			saveFileDialog.AddExtension = true;
			saveFileDialog.OverwritePrompt = true;
			string text5 = ((text == "zip") ? "Pacote" : "Modelo 3D");
			saveFileDialog.Filter = text5 + " (*." + text + ")|*." + text + "|Todos os arquivos (*.*)|*.*";
			string text6 = _settings.DownloadDir(host);
			try
			{
				Directory.CreateDirectory(text6);
				saveFileDialog.InitialDirectory = text6;
			}
			catch (Exception)
			{
			}
			if (saveFileDialog.ShowDialog(this) != DialogResult.OK)
			{
				return null;
			}
			return saveFileDialog.FileName;
		}
		catch (Exception ex2)
		{
			Log.W("ERRO salvar-como: " + ex2.Message);
			return null;
		}
	}

	private static string CacheKeyOf(TabCtx tab)
	{
		if (tab == null)
		{
			return "";
		}
		string text = tab.ViewerUrl;
		if (string.IsNullOrEmpty(text))
		{
			text = tab.Url;
		}
		return text ?? "";
	}

	private void LoadRigCache()
	{
		_rigCache = new Dictionary<string, List<RigBone>>();
		try
		{
			if (!File.Exists(RigCacheFile))
			{
				return;
			}
			JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
			javaScriptSerializer.MaxJsonLength = int.MaxValue;
			if (!(javaScriptSerializer.DeserializeObject(File.ReadAllText(RigCacheFile)) is Dictionary<string, object> dictionary))
			{
				return;
			}
			foreach (KeyValuePair<string, object> item in dictionary)
			{
				if (!(item.Value is object[] array))
				{
					continue;
				}
				List<RigBone> list = new List<RigBone>();
				for (int i = 0; i < array.Length; i++)
				{
					Dictionary<string, object> dictionary2 = GltfRead.AsDict(array[i]);
					if (dictionary2 != null)
					{
						RigBone rigBone = new RigBone();
						rigBone.Name = GltfRead.ToS(GltfRead.Get(dictionary2, "Name"));
						rigBone.Parent = GltfRead.ToI(GltfRead.Get(dictionary2, "Parent"), -1);
						rigBone.X = GltfRead.ToF(GltfRead.Get(dictionary2, "X"));
						rigBone.Y = GltfRead.ToF(GltfRead.Get(dictionary2, "Y"));
						rigBone.Z = GltfRead.ToF(GltfRead.Get(dictionary2, "Z"));
						list.Add(rigBone);
					}
				}
				if (list.Count > 0)
				{
					_rigCache[item.Key] = list;
				}
			}
			Log.W("cache de rigs: " + _rigCache.Count + " esqueleto(s) desenhado(s)");
		}
		catch (Exception ex)
		{
			Log.W("cache de rigs não carregou: " + ex.Message);
		}
	}

	private void SaveRigCache()
	{
		try
		{
			JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
			javaScriptSerializer.MaxJsonLength = int.MaxValue;
			File.WriteAllText(RigCacheFile, javaScriptSerializer.Serialize(_rigCache));
		}
		catch (Exception ex)
		{
			Log.W("cache de rigs não salvou: " + ex.Message);
		}
	}

	private List<RigBone> DrawnRigOf(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return null;
		}
		if (!_rigCache.TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}

	private static List<RigBone> CloneBones(List<RigBone> src)
	{
		List<RigBone> list = new List<RigBone>();
		for (int i = 0; i < src.Count; i++)
		{
			RigBone rigBone = new RigBone();
			rigBone.Name = src[i].Name;
			rigBone.Parent = src[i].Parent;
			rigBone.X = src[i].X;
			rigBone.Y = src[i].Y;
			rigBone.Z = src[i].Z;
			list.Add(rigBone);
		}
		return list;
	}

	private byte[] GlbForDownload(TabCtx tab, out string info)
	{
		byte[] source = RigGeometryBytesOf(tab);
		if (source == null || source.Length == 0)
		{
			throw new Exception("geometria do modelo indisponível para exportar o esqueleto");
		}
		List<RigBone> list = DrawnRigOf(CacheKeyOf(tab));
		if (list != null && list.Count > 0)
		{
			return GlbSkin.Apply(source, CloneBones(list), out info);
		}
		if (GlbSkin.HasSkin(source))
		{
			info = "arquivo convertido para GLB sem compressão, com o esqueleto existente";
			return source;
		}
		return GlbSkin.Apply(source, out info);
	}

	private List<RigBone> RigDrawnOnly(TabCtx tab)
	{
		List<RigBone> list = DrawnRigOf(CacheKeyOf(tab));
		if (list == null || list.Count <= 0)
		{
			return null;
		}
		return CloneBones(list);
	}

	private List<RigBone> RigForDownload(TabCtx tab)
	{
		List<RigBone> list = DrawnRigOf(CacheKeyOf(tab));
		if (list != null && list.Count > 0)
		{
			return CloneBones(list);
		}
		if (tab.Rig != null && tab.Rig.Count > 0)
		{
			return tab.Rig;
		}
		return null;
	}


	private void ApplyViewerSkeleton(TabCtx tab, Dictionary<string, object> message)
	{
		object[] entries = GltfRead.Arr(message, "bones");
		if (tab == null || entries == null || entries.Length < 3 || entries.Length > 512)
		{
			Log.W("rig: hierarquia existente recusada (contagem inválida)");
			return;
		}

		List<RigBone> bones = new List<RigBone>(entries.Length);
		HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
		for (int i = 0; i < entries.Length; i++)
		{
			Dictionary<string, object> entry = GltfRead.AsDict(entries[i]);
			if (entry == null)
			{
				Log.W("rig: hierarquia existente recusada (osso inválido no índice " + i + ")");
				return;
			}

			RigBone bone = new RigBone();
			string name = GltfRead.ToS(GltfRead.Get(entry, "name"));
			if (string.IsNullOrWhiteSpace(name)) name = "Bone_" + (i + 1);
			string unique = name;
			int suffix = 2;
			while (!names.Add(unique)) unique = name + "_" + suffix++;
			bone.Name = unique;
			bone.Parent = GltfRead.ToI(GltfRead.Get(entry, "parent"), -1);
			bone.X = GltfRead.ToF(GltfRead.Get(entry, "x"));
			bone.Y = GltfRead.ToF(GltfRead.Get(entry, "y"));
			bone.Z = GltfRead.ToF(GltfRead.Get(entry, "z"));
			if (bone.Parent < -1 || bone.Parent >= entries.Length || bone.Parent == i ||
				float.IsNaN(bone.X) || float.IsNaN(bone.Y) || float.IsNaN(bone.Z) ||
				float.IsInfinity(bone.X) || float.IsInfinity(bone.Y) || float.IsInfinity(bone.Z))
			{
				Log.W("rig: hierarquia existente recusada (transformação/pai inválido no índice " + i + ")");
				return;
			}
			bones.Add(bone);
		}

		// Remove cycles from malformed source hierarchies without discarding the other bones.
		for (int i = 0; i < bones.Count; i++)
		{
			HashSet<int> visited = new HashSet<int>();
			int cursor = i;
			while (cursor >= 0)
			{
				if (!visited.Add(cursor))
				{
					bones[i].Parent = -1;
					break;
				}
				cursor = bones[cursor].Parent;
			}
		}

		tab.RigSourceBones = CloneBones(bones);
		tab.Rig = CloneBones(tab.RigSourceBones);
		tab.RigOffX = 0f;
		tab.RigOffY = 0f;
		tab.RigOffZ = 0f;
		tab.RigEdited = false;
		tab.RigArmsOut = false;
		tab.RigKind = "glTF existente";
		tab.RigShape = "hierarquia original do modelo (" + bones.Count + " ossos)";
		List<Dictionary<string, object>> wire = RigWire(tab);
		SendRig(tab, wire, "esqueleto existente do modelo: " + wire.Count + " ossos · hierarquia original preservada");
		Log.W("rig: usando esqueleto original do glTF (" + wire.Count + " ossos)");
	}

	private static byte[] RigGeometryBytesOf(TabCtx tab)
	{
		if (tab == null) return null;
		return (tab.RigSourceBytes != null && tab.RigSourceBytes.Length > 0) ? tab.RigSourceBytes : tab.ViewerBytes;
	}

	private static void ResetRigSource(TabCtx tab)
	{
		if (tab == null) return;
		tab.RigSourceStream?.Dispose();
		tab.RigSourceStream = null;
		tab.RigSourceExpectedBytes = 0;
		tab.RigSourceBytes = null;
		tab.RigSourceBones = null;
		tab.RigSourcePending = false;
		tab.RigSourceAction = "auto";
		tab.Rig = null;
		tab.RigEdited = false;
		tab.RigArmsOut = false;
		tab.RigKind = "";
		tab.RigShape = "";
		tab.RigOffX = 0f;
		tab.RigOffY = 0f;
		tab.RigOffZ = 0f;
	}

	private void RequestRigSource(TabCtx tab, string action)
	{
		if (tab == null || !tab.IsViewer || tab.View == null || tab.View.CoreWebView2 == null)
		{
			SetStatus("visualizador indisponível para preparar a geometria");
			return;
		}
		tab.RigSourceAction = string.IsNullOrEmpty(action) ? "auto" : action;
		if (tab.RigSourceBytes != null && tab.RigSourceBytes.Length > 0)
		{
			string readyAction = tab.RigSourceAction;
			tab.RigSourceAction = "auto";
			if (readyAction == "humanoid") ForceHumanoid(tab);
			else if (readyAction == "show") ShowRig(tab);
			else AutoRig(tab);
			return;
		}
		if (tab.RigSourcePending) return;
		tab.RigSourcePending = true;
		tab.RigSourceExpectedBytes = 0;
		tab.RigSourceStream?.Dispose();
		tab.RigSourceStream = null;
		PostToTab(tab, new Dictionary<string, object> { { "type", "rig-source-request" } });
		Log.W("rig: solicitando geometria decodificada ao visualizador Three.js");
		SetStatus("preparando geometria descomprimida para o Auto-Rig…");
	}

	private void AbortRigSource(TabCtx tab, string reason)
	{
		if (tab != null)
		{
			tab.RigSourcePending = false;
			tab.RigSourceExpectedBytes = 0;
			tab.RigSourceStream?.Dispose();
			tab.RigSourceStream = null;
		}
		string message = string.IsNullOrWhiteSpace(reason) ? "não foi possível decodificar a geometria do modelo" : reason;
		Log.W("ERRO rig-source: " + message);
		if (tab != null) SendRig(tab, null, "Não foi possível preparar a geometria: " + message);
		SetStatus("Auto-Rig interrompido: " + message);
	}

	private bool EnsureRig(TabCtx tab, out string note)
	{
		note = "";
		byte[] source = RigGeometryBytesOf(tab);
		bool hasSourceBones = tab.RigSourceBones != null && tab.RigSourceBones.Count >= 3;
		if ((source == null || source.Length == 0) && !hasSourceBones)
		{
			note = "aguardando a geometria descomprimida do visualizador";
			return false;
		}
		string text = (tab.ViewerFormat ?? "").Trim().TrimStart('.').ToLowerInvariant();
		if ((text != "glb" && text != "gltf") && (tab.RigSourceBytes == null || tab.RigSourceBytes.Length == 0) && !hasSourceBones)
		{
			note = "o esqueleto requer a geometria GLB preparada pelo visualizador";
			return false;
		}
		if (tab.Rig != null && tab.Rig.Count > 0)
		{
			return true;
		}
		if (hasSourceBones)
		{
			tab.Rig = CloneBones(tab.RigSourceBones);
			tab.RigOffX = 0f;
			tab.RigOffY = 0f;
			tab.RigOffZ = 0f;
			tab.RigEdited = false;
			tab.RigArmsOut = false;
			tab.RigKind = "glTF existente";
			tab.RigShape = "hierarquia original do modelo (" + tab.Rig.Count + " ossos)";
			return true;
		}
		try
		{
			Program.RigData rigData = Program.RigOf(source);
			tab.Rig = rigData.Bones;
			tab.RigOffX = rigData.OffX;
			tab.RigOffY = rigData.OffY;
			tab.RigOffZ = rigData.OffZ;
			tab.RigEdited = false;
			tab.RigArmsOut = rigData.ArmsOut;
			tab.RigKind = rigData.Kind;
			tab.RigShape = rigData.Shape;
			if (tab.Rig == null || tab.Rig.Count < 3)
			{
				note = "a análise geométrica retornou apenas " + ((tab.Rig == null) ? 0 : tab.Rig.Count) + " osso(s): " + rigData.Shape;
				tab.Rig = null;
				Log.W("ERRO rig: rig insuficiente; " + note);
				return false;
			}
			return true;
		}
		catch (Exception ex)
		{
			note = "não deu para criar o esqueleto: " + ex.Message;
			return false;
		}
	}

	private List<Dictionary<string, object>> RigWire(TabCtx tab)
	{
		List<Dictionary<string, object>> list = new List<Dictionary<string, object>>();
		if (tab.Rig == null)
		{
			return list;
		}
		for (int i = 0; i < tab.Rig.Count; i++)
		{
			RigBone rigBone = tab.Rig[i];
			Dictionary<string, object> dictionary = new Dictionary<string, object>();
			dictionary["name"] = rigBone.Name;
			dictionary["parent"] = rigBone.Parent;
			dictionary["x"] = rigBone.X + tab.RigOffX;
			dictionary["y"] = rigBone.Y + tab.RigOffY;
			dictionary["z"] = rigBone.Z + tab.RigOffZ;
			list.Add(dictionary);
		}
		return list;
	}

	private void ShowRig(TabCtx tab)
	{
		if (!EnsureRig(tab, out var note))
		{
			SendRig(tab, null, note);
			return;
		}
		List<Dictionary<string, object>> list = RigWire(tab);
		SendRig(tab, list, "esqueleto (" + tab.RigKind + "): " + list.Count + " osso(s)" + (tab.RigEdited ? " (ajustado)" : "") + " · " + tab.RigShape);
		Log.W("rig: " + list.Count + " osso(s) [" + tab.RigKind + "]" + (tab.RigEdited ? " (ajustado à mão)" : "") + " · " + tab.RigShape);
	}

	private void ForceHumanoid(TabCtx tab)
	{
		if (tab == null)
		{
			SetStatus("abra um modelo no visualizador para montar o esqueleto humanoide");
			return;
		}
		byte[] source = RigGeometryBytesOf(tab);
		if (source == null || source.Length == 0)
		{
			RequestRigSource(tab, "humanoid");
			return;
		}
		try
		{
			List<RigBone> rig = Program.HumanoidRig(source, out var ox, out var oy, out var oz, out var detail);
			tab.Rig = rig;
			tab.RigOffX = ox;
			tab.RigOffY = oy;
			tab.RigOffZ = oz;
			tab.RigEdited = false;
			tab.RigArmsOut = true;
			tab.RigKind = "humanoide";
			tab.RigShape = detail;
			List<Dictionary<string, object>> list = RigWire(tab);
			SendRig(tab, list, "T-pose forçada: " + list.Count + " ossos · arraste as juntas para encaixar");
			Log.W("rig: humanoide forçado (T-pose) com " + list.Count + " ossos");
		}
		catch (Exception ex)
		{
			SetStatus("T-pose falhou: " + ex.Message);
			Log.W("rig humanoide falhou: " + ex.Message);
		}
	}

	private void AutoRig(TabCtx tab)
	{
		if (tab == null) return;
		bool hasSourceBones = tab.RigSourceBones != null && tab.RigSourceBones.Count >= 3;
		if ((tab.RigSourceBytes == null || tab.RigSourceBytes.Length == 0) && !hasSourceBones)
		{
			RequestRigSource(tab, "auto");
			return;
		}
		List<RigBone> list = DrawnRigOf(CacheKeyOf(tab));
		string note;
		byte[] source = RigGeometryBytesOf(tab);
		if (list != null && list.Count > 0 && source != null && Program.MeshOffsets(source, out var ox, out var oy, out var oz))
		{
			tab.Rig = CloneBones(list);
			tab.RigOffX = ox;
			tab.RigOffY = oy;
			tab.RigOffZ = oz;
			tab.RigEdited = true;
			tab.RigArmsOut = false;
			tab.RigKind = "desenhado";
			tab.RigShape = "esqueleto desenhado à mão (cache)";
			List<Dictionary<string, object>> list2 = RigWire(tab);
			SendRig(tab, list2, "esqueleto desenhado (cache): " + list2.Count + " osso(s) · use 'rig automático' para recalcular");
			Log.W("rig: esqueleto desenhado do cache (" + list2.Count + " osso(s))");
		}
		else if (EnsureRig(tab, out note))
		{
			List<Dictionary<string, object>> list3 = RigWire(tab);
			string note2 = "esqueleto " + tab.RigKind + ": " + list3.Count + " osso(s)" + (tab.RigArmsOut ? " (T-pose)" : "") + "; arraste as juntas para ajustar";
			SendRig(tab, list3, note2);
			Log.W("rig: esqueleto " + tab.RigKind + " criado automaticamente (" + list3.Count + " osso(s)) · " + tab.RigShape);
		}
		else
		{
			SendRig(tab, null, note);
			SetStatus(note);
		}
	}

	private void SaveRigEdit(TabCtx tab, Dictionary<string, object> d)
	{
		object[] array = GltfRead.Arr(d, "bones");
		if (array == null || array.Length == 0)
		{
			return;
		}
		if (tab.RigOffX == 0f && tab.RigOffY == 0f && tab.RigOffZ == 0f && RigGeometryBytesOf(tab) != null && RigGeometryBytesOf(tab).Length > 0 && Program.MeshOffsets(RigGeometryBytesOf(tab), out var ox, out var oy, out var oz))
		{
			tab.RigOffX = ox;
			tab.RigOffY = oy;
			tab.RigOffZ = oz;
		}
		List<RigBone> list = new List<RigBone>();
		for (int i = 0; i < array.Length; i++)
		{
			Dictionary<string, object> dictionary = GltfRead.AsDict(array[i]);
			if (dictionary != null)
			{
				RigBone rigBone = new RigBone();
				rigBone.Name = GltfRead.ToS(GltfRead.Get(dictionary, "name"));
				rigBone.Parent = GltfRead.ToI(GltfRead.Get(dictionary, "parent"), -1);
				rigBone.X = GltfRead.ToF(GltfRead.Get(dictionary, "x")) - tab.RigOffX;
				rigBone.Y = GltfRead.ToF(GltfRead.Get(dictionary, "y")) - tab.RigOffY;
				rigBone.Z = GltfRead.ToF(GltfRead.Get(dictionary, "z")) - tab.RigOffZ;
				list.Add(rigBone);
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		tab.Rig = list;
		tab.RigEdited = true;
		if (Bool(d, "drawn", fallback: false))
		{
			string text = CacheKeyOf(tab);
			if (!string.IsNullOrEmpty(text))
			{
				_rigCache[text] = CloneBones(list);
				SaveRigCache();
				tab.RigKind = "desenhado";
			}
			Log.W("rig: esqueleto desenhado à mão com " + list.Count + " osso(s) · guardado no cache (vai para o download)");
			SetStatus("esqueleto desenhado · " + list.Count + " osso(s) · já vai no próximo download");
		}
		else
		{
			Log.W("rig: " + list.Count + " ossos ajustados à mão (vão para o FBX)");
			SetStatus("esqueleto ajustado · " + list.Count + " ossos · salve o FBX para gravar");
		}
	}

	private void SendRig(TabCtx tab, List<Dictionary<string, object>> bones, string note)
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["type"] = "rig";
		if (bones != null)
		{
			dictionary["bones"] = bones;
		}
		if (!string.IsNullOrEmpty(note))
		{
			dictionary["note"] = note;
		}
		PostToTab(tab, dictionary);
	}

	private void ExportViewerFbx(TabCtx tab, int maxTriangles, bool zip)
	{
		ExportViewerFbx(tab, maxTriangles, zip, null);
	}

	private void ExportViewerFbx(TabCtx tab, int maxTriangles, bool zip, string animName)
	{
		Log.W("fbx: exportar do visualizador (rig " + ((tab != null && tab.RigEdited) ? "ajustado" : "automático") + ", " + ((maxTriangles > 0) ? (maxTriangles + " tris") : "malha original") + (zip ? ", zip" : "") + ")");
		byte[] source = RigGeometryBytesOf(tab);
		if (tab == null || source == null || source.Length == 0)
		{
			SetStatus("aguarde o Auto-Rig preparar a geometria do modelo antes de exportar");
			return;
		}
		CaptureAsset captureAsset = new CaptureAsset();
		captureAsset.name = (string.IsNullOrEmpty(tab.ViewerName) ? ("modelo." + tab.ViewerFormat) : tab.ViewerName);
		captureAsset.format = "glb";
		captureAsset.url = tab.ViewerUrl ?? "";
		captureAsset.bytes = source;
		captureAsset.originalBytes = tab.ViewerBytes;
		captureAsset.size = source.Length;
		FbxFromAsset(captureAsset, tab.Rig, maxTriangles, zip, LoadAnim(animName));
	}

	private void FbxFromAsset(CaptureAsset a, List<RigBone> custom, int maxTriangles, bool zip)
	{
		FbxFromAsset(a, custom, maxTriangles, zip, null);
	}

	private void FbxFromAsset(CaptureAsset a, List<RigBone> custom, int maxTriangles, bool zip, MixAnim anim)
	{
		if (a == null)
		{
			SetStatus("arquivo não está mais na memória");
			return;
		}
		string text = (a.format ?? "").ToLowerInvariant();
		if (text != "glb" && text != "gltf")
		{
			SetStatus("o conversor FBX aceita glb e gltf");
			return;
		}
		try
		{
			string text2 = Path.GetFileNameWithoutExtension(a.name);
			if (string.IsNullOrEmpty(text2))
			{
				text2 = "modelo";
			}
			byte[] array = Program.FbxFromGlbStatic(a.bytes, text2, out var info, custom, maxTriangles, anim);
			string text3 = "fbx";
			byte[] array2 = array;
			if (zip)
			{
				text3 = "zip";
				List<string> list = new List<string>();
				list.Add(text2 + ".fbx");
				list.Add(text2 + "." + text);
				array2 = ZipOut.Build(list, new List<byte[]> { array, a.originalBytes ?? a.bytes });
				info += " + modelo original";
			}
			object obj = info;
			info = string.Concat(obj, " · ", Math.Max(1, array2.Length / 1024), " KB");
			string host = HostOf(a.url);
			string text4 = text2 + "." + text3;
			string text5;
			if (_settings.askSaveLocation)
			{
				text5 = ChooseSavePath(text4, text3, host);
				if (string.IsNullOrEmpty(text5))
				{
					SetStatus("conversão cancelada");
					return;
				}
			}
			else
			{
				string text6 = _settings.DownloadDir(host);
				Directory.CreateDirectory(text6);
				text5 = UniquePath(text6, text4);
			}
			File.WriteAllBytes(text5, array2);
			Log.W("fbx: " + info + " -> " + text5);
			SetStatus("FBX com esqueleto: " + text5 + " · " + info);
			if (_settings.openFolderAfterSave)
			{
				RevealFile(text5);
			}
			RefreshHome();
		}
		catch (Exception ex)
		{
			Log.W("fbx falhou: " + ex.Message);
			SetStatus("conversão FBX falhou: " + ex.Message);
		}
	}

	private void FbxAuto(CaptureAsset a)
	{
		if (a == null || a.bytes == null)
		{
			return;
		}
		string text = (a.format ?? "").ToLowerInvariant();
		if (text != "glb" && text != "gltf")
		{
			return;
		}
		try
		{
			byte[] bytes = Program.FbxFromGlbStatic(a.bytes, Path.GetFileNameWithoutExtension(a.name), out var info, null, _settings.fbxTriangles);
			string text2 = _settings.DownloadDir(HostOf(a.url));
			Directory.CreateDirectory(text2);
			string text3 = UniquePath(text2, Path.GetFileNameWithoutExtension(a.name) + ".fbx");
			File.WriteAllBytes(text3, bytes);
			Log.W("fbx (auto): " + info + " -> " + text3);
			SetStatus("FBX automático: " + Path.GetFileName(text3) + " · " + info);
			RefreshHome();
		}
		catch (Exception ex)
		{
			Log.W("fbx auto falhou: " + ex.Message);
		}
	}

	private void ConvertKey(string key)
	{
		CaptureAsset captureAsset = FindAsset(key);
		if (captureAsset == null)
		{
			SetStatus("arquivo não está mais na memória");
			return;
		}
		if (captureAsset.format != "glb")
		{
			SetStatus("conversão só para GLB");
			return;
		}
		try
		{
			string contents = Glb.ToGltfJson(captureAsset.bytes);
			string text = Path.GetFileNameWithoutExtension(captureAsset.name) + ".gltf";
			string text2;
			if (_settings.askSaveLocation)
			{
				text2 = ChooseSavePath(text, "gltf", HostOf(captureAsset.url));
				if (string.IsNullOrEmpty(text2))
				{
					SetStatus("salvamento cancelado");
					return;
				}
			}
			else
			{
				string text3 = _settings.DownloadDir(HostOf(captureAsset.url));
				Directory.CreateDirectory(text3);
				text2 = UniquePath(text3, text);
			}
			File.WriteAllText(text2, contents, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			SetStatus("glTF gerado: " + text2);
			if (_settings.openFolderAfterSave)
			{
				RevealFile(text2);
			}
			RefreshHome();
		}
		catch (Exception ex)
		{
			SetStatus("conversão falhou: " + ex.Message);
		}
	}

	private async void ShowSettings()
	{
		if (_settingsOpen || IsDisposed)
		{
			return;
		}
		_settingsOpen = true;
		TabCtx backdropTab = (_active >= 0 && _active < _tabs.Count) ? _tabs[_active] : null;
		bool backdropApplied = false;
		const string enableBlur = "(function(){var id='meshco3d-settings-backdrop';if(document.getElementById(id))return;var veil=document.createElement('div');veil.id=id;veil.setAttribute('aria-hidden','true');veil.style.cssText='position:fixed;inset:0;z-index:2147483647;pointer-events:none;background:rgba(3,14,24,.34);backdrop-filter:blur(8px) saturate(.82);-webkit-backdrop-filter:blur(8px) saturate(.82);';(document.documentElement||document.body).appendChild(veil);})()";
		const string disableBlur = "(function(){var veil=document.getElementById('meshco3d-settings-backdrop');if(veil)veil.remove();})()";
		try
		{
			try
			{
				if (backdropTab != null && backdropTab.View != null && backdropTab.View.CoreWebView2 != null)
				{
					await backdropTab.View.CoreWebView2.ExecuteScriptAsync(enableBlur);
					backdropApplied = true;
					Log.Info("settings.backdrop", "Desfoque temporário aplicado à página atrás de Settings.");
				}
			}
			catch (Exception ex)
			{
				Log.Exception("settings.backdrop", ex, "Não foi possível aplicar o desfoque; abrindo Settings normalmente.");
			}

			using SettingsForm settingsForm = new SettingsForm(_settings);
			bool ownerTopMost = TopMost;
			settingsForm.TopMost = ownerTopMost;
			settingsForm.ShowInTaskbar = false;
			settingsForm.Shown += (object sender, EventArgs e) =>
			{
				try
				{
					settingsForm.BeginInvoke((MethodInvoker)delegate
					{
						if (settingsForm.IsDisposed || !settingsForm.IsHandleCreated)
						{
							return;
						}
						settingsForm.TopMost = ownerTopMost;
						settingsForm.Activate();
						settingsForm.BringToFront();
						Log.Info("settings.focus", "Settings ativada; ownerTopMost=" + ownerTopMost + "; ownerFullscreen=" + _isFullscreen);
					});
				}
				catch (Exception ex)
				{
					Log.Exception("settings.focus", ex, "Falha ao trazer Settings para frente.");
				}
			};
			Log.Info("settings.open", "Abrindo Settings; ownerTopMost=" + ownerTopMost + "; ownerFullscreen=" + _isFullscreen);
			if (settingsForm.ShowDialog(this) == DialogResult.OK)
			{
				_settings = settingsForm.Settings;
				_settings.Normalize();
				_settings.Save();
				SendConfigAll();
				SetStatus("configurações salvas");
			}
		}
		catch (Exception ex)
		{
			Log.Exception("settings.open", ex, "Falha ao abrir a janela de configurações.");
			MessageBox.Show(this, "Não foi possível abrir as configurações.\n\n" + ex.Message,
				"MeshCo3D", MessageBoxButtons.OK, MessageBoxIcon.Warning);
		}
		finally
		{
			if (backdropApplied)
			{
				try
				{
					if (backdropTab != null && backdropTab.View != null && backdropTab.View.CoreWebView2 != null)
					{
						await backdropTab.View.CoreWebView2.ExecuteScriptAsync(disableBlur);
						Log.Info("settings.backdrop", "Desfoque temporário removido da página.");
					}
				}
				catch (Exception ex)
				{
					Log.Exception("settings.backdrop", ex, "Falha ao remover o desfoque temporário.");
				}
			}
			if (!IsDisposed && Visible)
			{
				if (_isFullscreen)
				{
					TopMost = true;
				}
				Activate();
				BringToFront();
				Log.Info("settings.focus", "Janela principal retomou o foco após fechar Settings.");
			}
			_settingsOpen = false;
		}
	}

	private Dictionary<string, object> ParseMessage(string json)
	{
		if (string.IsNullOrEmpty(json))
		{
			return null;
		}
		try
		{
			object obj = _js.DeserializeObject(json);
			if (obj is string input)
			{
				obj = _js.DeserializeObject(input);
			}
			return obj as Dictionary<string, object>;
		}
		catch (Exception ex)
		{
			Log.W("ERRO parse: " + ex.Message);
			return null;
		}
	}

	private static string Str(Dictionary<string, object> d, string key)
	{
		if (d == null || !d.TryGetValue(key, out var value) || value == null)
		{
			return "";
		}
		return Convert.ToString(value);
	}

	private static int Int(Dictionary<string, object> d, string key)
	{
		if (d == null || !d.TryGetValue(key, out var value) || value == null)
		{
			return 0;
		}
		try
		{
			return Convert.ToInt32(value);
		}
		catch (Exception)
		{
			return 0;
		}
	}

	private static bool Bool(Dictionary<string, object> d, string key, bool fallback)
	{
		if (d == null || !d.TryGetValue(key, out var value) || value == null)
		{
			return fallback;
		}
		try
		{
			return Convert.ToBoolean(value);
		}
		catch (Exception)
		{
			return fallback;
		}
	}

	private static Dictionary<string, object> Obj(Dictionary<string, object> d, string key)
	{
		if (d == null || !d.TryGetValue(key, out var value))
		{
			return null;
		}
		return value as Dictionary<string, object>;
	}

	private static string HostOf(string url)
	{
		try
		{
			Uri uri = new Uri(url);
			string text = uri.Host;
			if (text.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
			{
				text = text.Substring(4);
			}
			return Sanitize(text);
		}
		catch (Exception)
		{
			return "local";
		}
	}

	private static string FileNameFromUrl(string url)
	{
		try
		{
			Uri uri = new Uri(url);
			string name = Uri.UnescapeDataString(Path.GetFileName(uri.AbsolutePath));
			return Sanitize(name);
		}
		catch (Exception)
		{
			return "";
		}
	}

	private static string Sanitize(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return "";
		}
		char[] invalidFileNameChars = Path.GetInvalidFileNameChars();
		StringBuilder stringBuilder = new StringBuilder(name.Length);
		foreach (char c in name)
		{
			stringBuilder.Append((Array.IndexOf(invalidFileNameChars, c) >= 0) ? '_' : c);
		}
		string text = stringBuilder.ToString().Trim();
		if (text.Length > 120)
		{
			text = text.Substring(0, 120);
		}
		return text;
	}

	private static string NameFor(string url, string format)
	{
		string text = FileNameFromUrl(url);
		if (string.IsNullOrEmpty(text) || text == "_")
		{
			string text2 = HostOf(url);
			text = text2 + "_" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
		}
		string text3 = Path.GetExtension(text).TrimStart('.').ToLowerInvariant();
		if (text3 != format)
		{
			string text4 = Path.GetFileNameWithoutExtension(text);
			if (string.IsNullOrEmpty(text4))
			{
				text4 = "modelo";
			}
			text = text4 + "." + format;
		}
		return text;
	}

	private static string UniquePath(string dir, string name)
	{
		string text = Sanitize(name);
		if (string.IsNullOrEmpty(text))
		{
			text = "arquivo";
		}
		string text2 = Path.Combine(dir, text);
		if (!File.Exists(text2))
		{
			return text2;
		}
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(text);
		string extension = Path.GetExtension(text);
		for (int i = 2; i < 1000; i++)
		{
			string text3 = Path.Combine(dir, fileNameWithoutExtension + "-" + i + extension);
			if (!File.Exists(text3))
			{
				return text3;
			}
		}
		return text2;
	}

	private static string SizeText(long bytes)
	{
		if (bytes < 1024)
		{
			return bytes + " B";
		}
		if (bytes < 1048576)
		{
			return ((double)bytes / 1024.0).ToString("0.0") + " KB";
		}
		return ((double)bytes / 1048576.0).ToString("0.0") + " MB";
	}
}
