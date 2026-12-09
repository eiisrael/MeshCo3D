using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
namespace MeshCo3D;

internal class SettingsForm : Form
{
	public AppSettings Settings;

	private TextBox _root;
	private TextBox _folder;
	private readonly List<CheckBox> _formats = new List<CheckBox>();
	private CheckBox _auto;
	private CheckBox _askSave;
	private CheckBox _autoFbx;
	private CheckBox _openFolder;
	private CheckBox _adblock;
	private CheckBox _harvest;
	private NumericUpDown _maxFile;
	private NumericUpDown _minFile;
	private ComboBox _fbxTris;

	private static readonly int[] FbxTriangles = new int[5] { 0, 120000, 60000, 20000, 8000 };
	private static readonly string[] FbxTriangleLabels = new string[5]
	{
		"original (mais pesado)",
		"120.000 triângulos",
		"60.000 triângulos",
		"20.000 triângulos (Mixamo)",
		"8.000 triângulos (bem leve)"
	};

	private static readonly Color Surface = Color.FromArgb(7, 25, 37);
	private static readonly Color CardSurface = Color.FromArgb(12, 36, 50);
	private static readonly Color CardBorder = Color.FromArgb(35, 79, 94);
	private static readonly Color Accent = Color.FromArgb(59, 211, 221);
	private static readonly Color AccentSoft = Color.FromArgb(37, 132, 145);
	private static readonly Color TextMain = Color.FromArgb(231, 249, 251);
	private static readonly Color TextMuted = Color.FromArgb(143, 183, 193);
	private static readonly Color FieldSurface = Color.FromArgb(5, 22, 33);
	private static readonly Color ToggleOff = Color.FromArgb(7, 27, 39);
	private static readonly Color ToggleOn = Color.FromArgb(16, 68, 79);

	private Label MakeLabel(Control parent, string text, int x, int y, int width, int height,
		float size, FontStyle style, Color color)
	{
		Label label = new Label();
		label.AutoSize = false;
		label.Text = text ?? "";
		label.SetBounds(x, y, width, height);
		label.Font = new Font("Segoe UI", size, style, GraphicsUnit.Point);
		label.ForeColor = color;
		label.BackColor = Color.Transparent;
		label.TextAlign = ContentAlignment.MiddleLeft;
		label.UseMnemonic = false;
		label.AutoEllipsis = true;
		parent.Controls.Add(label);
		return label;
	}

	private static void ApplyRoundedShape(Control control, int radius)
	{
		Action apply = delegate
		{
			if (control.IsDisposed || control.Width < 2 || control.Height < 2)
			{
				return;
			}
			int diameter = Math.Max(2, Math.Min(radius * 2, Math.Min(control.Width, control.Height)));
			using (System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath())
			{
				Rectangle bounds = new Rectangle(0, 0, control.Width, control.Height);
				path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180f, 90f);
				path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270f, 90f);
				path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0f, 90f);
				path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90f, 90f);
				path.CloseFigure();
				Region previous = control.Region;
				control.Region = new Region(path);
				if (previous != null)
				{
					previous.Dispose();
				}
			}
		};
		control.Resize += (object sender, EventArgs e) => apply();
		apply();
	}

	private Panel MakeCard(Panel parent, int x, int y, int width, int height, string title, string description)
	{
		Panel card = new Panel();
		card.SetBounds(x, y, width, height);
		card.BackColor = CardSurface;
		card.Paint += (object sender, PaintEventArgs e) =>
		{
			e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
			using (SolidBrush fill = new SolidBrush(CardSurface))
			using (Pen border = new Pen(CardBorder, 1f))
			using (SolidBrush accent = new SolidBrush(Accent))
			{
				e.Graphics.FillRectangle(fill, 0, 0, card.Width, card.Height);
				e.Graphics.DrawRectangle(border, 0, 0, card.Width - 1, card.Height - 1);
				e.Graphics.FillRectangle(accent, 0, 13, 3, Math.Max(22, card.Height - 26));
			}
		};
		parent.Controls.Add(card);
		MakeLabel(card, title, 16, 8, width - 32, 23, 10.2f, FontStyle.Bold, TextMain);
		MakeLabel(card, description, 16, 31, width - 32, 19, 8.0f, FontStyle.Regular, TextMuted);
		return card;
	}

	private TextBox MakeTextBox(Control parent, string text, int x, int y, int width)
	{
		TextBox box = new TextBox();
		box.SetBounds(x, y, width, 30);
		box.Text = text ?? "";
		box.BackColor = FieldSurface;
		box.ForeColor = TextMain;
		box.BorderStyle = BorderStyle.FixedSingle;
		box.Font = new Font("Segoe UI", 9.2f, FontStyle.Regular);
		box.Margin = new Padding(0);
		box.Cursor = Cursors.IBeam;
		parent.Controls.Add(box);
		return box;
	}

	private NumericUpDown MakeNumber(Control parent, int x, int y, int width, int min, int max, int value)
	{
		NumericUpDown number = new NumericUpDown();
		number.SetBounds(x, y, width, 29);
		number.Minimum = min;
		number.Maximum = max;
		number.Value = Math.Min(Math.Max(value, min), max);
		number.BackColor = FieldSurface;
		number.ForeColor = TextMain;
		number.BorderStyle = BorderStyle.FixedSingle;
		number.Font = new Font("Segoe UI", 9.2f, FontStyle.Regular);
		number.ThousandsSeparator = true;
		parent.Controls.Add(number);
		return number;
	}

	private CheckBox MakeCheck(Control parent, string text, int x, int y, int width, int height, bool isChecked)
	{
		CheckBox check = new CheckBox();
		check.SetBounds(x, y, width, height);
		check.Tag = text;
		check.AccessibleName = text;
		check.AccessibleDescription = "Alternar " + text;
		check.Appearance = Appearance.Button;
		check.AutoSize = false;
		check.AutoEllipsis = true;
		check.TextAlign = ContentAlignment.MiddleLeft;
		check.Padding = new Padding(9, 0, 5, 0);
		check.Checked = isChecked;
		check.ForeColor = TextMain;
		check.BackColor = ToggleOff;
		check.FlatStyle = FlatStyle.Flat;
		check.FlatAppearance.BorderSize = 1;
		check.FlatAppearance.BorderColor = CardBorder;
		check.FlatAppearance.CheckedBackColor = ToggleOn;
		check.FlatAppearance.MouseOverBackColor = Color.FromArgb(22, 59, 73);
		check.FlatAppearance.MouseDownBackColor = Color.FromArgb(24, 91, 103);
		check.Font = new Font("Segoe UI", 8.8f, FontStyle.Regular);
		check.Cursor = MeshCursorAssets.Hand ?? Cursors.Hand;
		check.UseVisualStyleBackColor = false;

		Action refresh = () =>
		{
			string label = Convert.ToString(check.Tag) ?? "";
			check.Text = (check.Checked ? "\u2713  " : "\u25CB  ") + label;
			check.BackColor = check.Checked ? ToggleOn : ToggleOff;
			check.ForeColor = check.Checked ? TextMain : TextMuted;
			check.FlatAppearance.BorderColor = check.Checked ? AccentSoft : CardBorder;
		};
		check.CheckedChanged += (object sender, EventArgs e) => refresh();
		refresh();
		parent.Controls.Add(check);
		ApplyRoundedShape(check, 8);
		return check;
	}

	private Button MakeButton(string text, int x, int y, int width, int height, bool primary)
	{
		Button button = new Button();
		button.Text = text;
		button.SetBounds(x, y, width, height);
		button.FlatStyle = FlatStyle.Flat;
		button.FlatAppearance.BorderSize = 1;
		button.FlatAppearance.BorderColor = primary ? Color.FromArgb(91, 224, 229) : CardBorder;
		button.FlatAppearance.MouseOverBackColor = primary
			? Color.FromArgb(91, 222, 226)
			: Color.FromArgb(22, 66, 82);
		button.FlatAppearance.MouseDownBackColor = Color.FromArgb(36, 139, 153);
		button.BackColor = primary ? Accent : Color.FromArgb(14, 48, 64);
		button.ForeColor = primary ? Color.FromArgb(4, 31, 40) : TextMain;
		button.Font = new Font("Segoe UI", 9.2f, FontStyle.Bold);
		button.Cursor = MeshCursorAssets.Hand ?? Cursors.Hand;
		button.UseVisualStyleBackColor = false;
		ApplyRoundedShape(button, 9);
		return button;
	}

	public SettingsForm(AppSettings current)
	{
		Settings = current;
		Text = "Configura\u00E7\u00F5es - MeshCo3D";
		try
		{
			Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		}
		catch (Exception)
		{
		}

		AutoScaleMode = AutoScaleMode.None;
		BackColor = Surface;
		ForeColor = TextMain;
		Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
		FormBorderStyle = FormBorderStyle.None;
		ControlBox = false;
		MaximizeBox = false;
		MinimizeBox = false;
		ShowInTaskbar = true;
		StartPosition = FormStartPosition.CenterParent;
		DoubleBuffered = true;

		Rectangle working = Screen.FromControl(this).WorkingArea;
		int formWidth = Math.Min(1040, Math.Max(920, working.Width - 64));
		int formHeight = Math.Min(830, Math.Max(740, working.Height - 48));
		formWidth = Math.Min(formWidth, working.Width - 16);
		formHeight = Math.Min(formHeight, working.Height - 16);
		ClientSize = new Size(formWidth, formHeight);

		MakeLabel(this, "PREFER\u00CANCIAS DO APLICATIVO", 30, 43, 650, 18,
			8.1f, FontStyle.Bold, Accent);
		MakeLabel(this, "Configura\u00E7\u00F5es", 28, 61, 540, 35,
			20f, FontStyle.Bold, TextMain);
		MakeLabel(this, "Downloads, formatos e ferramentas em um painel compacto.",
			30, 97, formWidth - 60, 20, 9.0f, FontStyle.Regular, TextMuted);

		int footerTop = formHeight - 70;
		Panel scroll = new Panel();
		scroll.SetBounds(24, 128, formWidth - 48, footerTop - 140);
		scroll.AutoScroll = true;
		scroll.BackColor = Surface;
		scroll.HorizontalScroll.Enabled = false;
		scroll.HorizontalScroll.Visible = false;
		Controls.Add(scroll);

		int contentWidth = formWidth - 48;
		int gap = 16;
		int colWidth = (contentWidth - gap) / 2;
		int y = 0;

		Panel storage = MakeCard(scroll, 0, y, contentWidth, 126, "Armazenamento",
			"Escolha o destino dos downloads e, opcionalmente, uma subpasta.");
		int baseWidth = Math.Min(520, contentWidth - 420);
		int browseX = 16 + baseWidth + 8;
		int folderX = browseX + 128;
		int folderWidth = Math.Max(130, contentWidth - folderX - 16);
		MakeLabel(storage, "Pasta base (vazio = pasta do aplicativo)", 16, 56, baseWidth, 18,
			8.2f, FontStyle.Bold, TextMuted);
		MakeLabel(storage, "Subpasta", folderX, 56, folderWidth, 18,
			8.2f, FontStyle.Bold, TextMuted);
		_root = MakeTextBox(storage, current.downloadRoot, 16, 77, baseWidth);
		Button browse = MakeButton("Escolher pasta", browseX, 76, 120, 32, false);
		browse.Click += (object sender, EventArgs e) =>
		{
			using (FolderBrowserDialog dialog = new FolderBrowserDialog())
			{
				dialog.Description = "Pasta base das capturas e downloads";
				if (Directory.Exists(_root.Text))
				{
					dialog.SelectedPath = _root.Text;
				}
				if (dialog.ShowDialog(this) == DialogResult.OK)
				{
					_root.Text = dialog.SelectedPath;
				}
			}
		};
		storage.Controls.Add(browse);
		_folder = MakeTextBox(storage, current.folder, folderX, 77, folderWidth);
		y += 140;

		Panel formats = MakeCard(scroll, 0, y, colWidth, 154, "Formatos de captura",
			"Selecione os formatos que devem ser reconhecidos.");
		int formatCell = (colWidth - 42) / 3;
		for (int i = 0; i < AppSettings.AllFormats.Length; i++)
		{
			string format = AppSettings.AllFormats[i];
			CheckBox check = MakeCheck(formats, format.ToUpperInvariant(),
				16 + (i % 3) * (formatCell + 5), 61 + (i / 3) * 29,
				formatCell, 26, current.FormatOn(format));
			_formats.Add(check);
		}

		Panel capture = MakeCard(scroll, colWidth + gap, y, colWidth, 154, "Ao capturar e salvar",
			"Escolha como o aplicativo deve agir ao encontrar um modelo.");
		_auto = MakeCheck(capture, "Baixar automaticamente ao capturar", 16, 60, colWidth - 32, 27, current.autoDownload);
		_askSave = MakeCheck(capture, "Perguntar local e nome ao salvar", 16, 89, colWidth - 32, 27, current.askSaveLocation);
		_openFolder = MakeCheck(capture, "Abrir a pasta depois de salvar",
			16, 118, colWidth - 32, 27, current.openFolderAfterSave);
		y += 168;

		Panel fbx = MakeCard(scroll, 0, y, colWidth, 142, "Exporta\u00E7\u00E3o FBX",
			"Automatize a gera\u00E7\u00E3o de FBX com esqueleto, inclusive para Mixamo.");
		_autoFbx = MakeCheck(fbx, "Gerar FBX com esqueleto", 16, 61, colWidth - 32, 27, current.autoFbx);
		MakeLabel(fbx, "Qualidade", 16, 101, 82, 22, 8.2f, FontStyle.Bold, TextMuted);
		_fbxTris = new ComboBox();
		_fbxTris.SetBounds(102, 96, colWidth - 118, 30);
		_fbxTris.DropDownStyle = ComboBoxStyle.DropDownList;
		_fbxTris.FlatStyle = FlatStyle.Flat;
		_fbxTris.BackColor = FieldSurface;
		_fbxTris.ForeColor = TextMain;
		_fbxTris.Font = new Font("Segoe UI", 8.2f, FontStyle.Regular);
		_fbxTris.Items.AddRange(FbxTriangleLabels);
		int selected = Array.IndexOf(FbxTriangles, current.fbxTriangles);
		_fbxTris.SelectedIndex = selected >= 0 ? selected : 0;
		fbx.Controls.Add(_fbxTris);

		Panel limits = MakeCard(scroll, colWidth + gap, y, colWidth, 142, "Limites dos arquivos",
			"Defina o tamanho m\u00EDnimo e o limite m\u00E1ximo por arquivo.");
		MakeLabel(limits, "Ignorar abaixo de", 16, 63, 130, 22,
			8.0f, FontStyle.Bold, TextMuted);
		_minFile = MakeNumber(limits, 148, 60, 86, 0, 102400, current.minFileKB);
		MakeLabel(limits, "KB", 240, 63, 28, 22, 8.1f, FontStyle.Bold, TextMuted);
		MakeLabel(limits, "M\u00E1ximo por arquivo", 16, 101, 130, 22,
			8.0f, FontStyle.Bold, TextMuted);
		_maxFile = MakeNumber(limits, 148, 98, 86, 8, 1024, current.maxFileMB);
		MakeLabel(limits, "MB", 240, 101, 26, 22, 8.1f, FontStyle.Bold, TextMuted);
		y += 156;

		Panel privacy = MakeCard(scroll, 0, y, colWidth, 148, "Privacidade e ferramentas",
			"Recursos extras para deixar a navega\u00E7\u00E3o mais limpa e explorar assets.");
		_adblock = MakeCheck(privacy, "Bloquear an\u00FAncios e rastreadores (estilo Brave)",
			16, 59, colWidth - 32, 26, current.adblock);
		_harvest = MakeCheck(privacy, "Modo jogo: listar e baixar todos os assets da p\u00E1gina",
			16, 88, colWidth - 32, 26, current.harvest);
		Panel toolsPlaceholder = new Panel();
		toolsPlaceholder.SetBounds(16, 117, colWidth - 32, 24);
		toolsPlaceholder.BackColor = FieldSurface;
		toolsPlaceholder.Paint += (object sender, PaintEventArgs e) =>
		{
			e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
			using (System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath())
			using (Pen border = new Pen(CardBorder, 1f))
			{
				border.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
				Rectangle r = new Rectangle(0, 0, toolsPlaceholder.Width - 1, toolsPlaceholder.Height - 1);
				int radius = 8;
				path.AddArc(r.Left, r.Top, radius, radius, 180f, 90f);
				path.AddArc(r.Right - radius, r.Top, radius, radius, 270f, 90f);
				path.AddArc(r.Right - radius, r.Bottom - radius, radius, radius, 0f, 90f);
				path.AddArc(r.Left, r.Bottom - radius, radius, radius, 90f, 90f);
				path.CloseFigure();
				e.Graphics.DrawPath(border, path);
			}
		};
		privacy.Controls.Add(toolsPlaceholder);
		MakeLabel(toolsPlaceholder, "Mais ferramentas em breve", 10, 0, colWidth - 52, 24,
			7.6f, FontStyle.Regular, TextMuted);
		ApplyRoundedShape(toolsPlaceholder, 8);

		AdBlock.Load();
		Panel info = MakeCard(scroll, colWidth + gap, y, colWidth, 148, "Resumo atual",
			"Abertura: sempre na home, com todas as IAs dispon\u00EDveis.");
		string root = string.IsNullOrWhiteSpace(current.downloadRoot)
			? ""
			: current.downloadRoot;
		string folder = string.IsNullOrWhiteSpace(current.folder) ? "" : ("\\" + current.folder);
		MakeLabel(info, "Destino: " + (string.IsNullOrWhiteSpace(root) ? folder : root + folder) + "\\<site>\\", 16, 63, colWidth - 32, 24,
			7.8f, FontStyle.Regular, TextMuted);
		MakeLabel(info, "Bloqueador: " + AdBlock.Rules + " dom\u00EDnios de an\u00FAncio/rastreador",
			16, 94, colWidth - 32, 22, 7.8f, FontStyle.Regular, TextMuted);
		y += 148;

		scroll.AutoScrollMinSize = new Size(0, y + 4);

		Panel footer = new Panel();
		footer.SetBounds(0, formHeight - 70, formWidth, 70);
		footer.BackColor = Color.FromArgb(6, 22, 33);
		footer.Paint += (object sender, PaintEventArgs e) =>
		{
			using (Pen line = new Pen(CardBorder, 1f))
			{
				e.Graphics.DrawLine(line, 0, 0, footer.Width, 0);
			}
		};
		Controls.Add(footer);
		MakeLabel(footer, "As altera\u00E7\u00F5es s\u00F3 s\u00E3o aplicadas ao selecionar Salvar.",
			28, 23, 520, 23, 8.2f, FontStyle.Regular, TextMuted);

		Button cancel = MakeButton("Cancelar", formWidth - 250, 18, 104, 36, false);
		cancel.DialogResult = DialogResult.Cancel;
		footer.Controls.Add(cancel);
		Button save = MakeButton("Salvar", formWidth - 132, 18, 104, 36, true);
		save.DialogResult = DialogResult.OK;
		save.Click += (object sender, EventArgs e) => Collect();
		footer.Controls.Add(save);

		AcceptButton = save;
		CancelButton = cancel;

		Panel macBar = MacChrome.Build(this, "Settings - MeshCo3D \u00A9 Corporation Models", allowMaximize: false);
		Controls.Add(macBar);
		macBar.BringToFront();
		MeshCursorAssets.Apply(this);
	}

	private void Collect()
	{
		Settings.downloadRoot = _root.Text.Trim();
		Settings.folder = _folder.Text.Trim();
		List<string> list = new List<string>();
		for (int i = 0; i < _formats.Count; i++)
		{
			if (_formats[i].Checked)
			{
				list.Add(AppSettings.AllFormats[i]);
			}
		}
		Settings.enabledFormats = list;
		Settings.autoDownload = _auto.Checked;
		Settings.askSaveLocation = _askSave.Checked;
		Settings.autoFbx = _autoFbx.Checked;
		Settings.fbxTriangles = FbxTriangles[Math.Max(0, _fbxTris.SelectedIndex)];
		Settings.openFolderAfterSave = _openFolder.Checked;
		Settings.adblock = _adblock.Checked;
		Settings.harvest = _harvest.Checked;
		Settings.minFileKB = (int)_minFile.Value;
		Settings.maxFileMB = (int)_maxFile.Value;
	}
}

internal static class MacChrome
{
	[DllImport("user32.dll")]
	private static extern bool ReleaseCapture();

	[DllImport("user32.dll")]
	private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

	private static Button ChromeButton(string glyph, Color color, string hint)
	{
		Button button = new Button();
		button.Text = "";
		button.AccessibleName = hint;
		button.Size = new Size(24, 26);
		button.Margin = new Padding(3, 3, 3, 0);
		button.FlatStyle = FlatStyle.Flat;
		button.FlatAppearance.BorderSize = 0;
		button.FlatAppearance.MouseOverBackColor = Color.Transparent;
		button.FlatAppearance.MouseDownBackColor = Color.Transparent;
		button.BackColor = Color.Transparent;
		button.UseVisualStyleBackColor = false;
		button.Cursor = MeshCursorAssets.Hand ?? Cursors.Hand;
		button.TabStop = false;
		button.Paint += (object sender, PaintEventArgs e) =>
		{
			e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
			float cx = button.ClientSize.Width / 2f;
			float cy = button.ClientSize.Height / 2f;
			bool hover = button.ClientRectangle.Contains(button.PointToClient(Control.MousePosition));
			float diameter = hover ? 13f : 12f;
			RectangleF dot = new RectangleF(cx - diameter / 2f, cy - diameter / 2f, diameter, diameter);
			using (SolidBrush fill = new SolidBrush(color))
			using (Pen border = new Pen(Color.FromArgb(145, color.R, color.G, color.B), 0.8f))
			{
				e.Graphics.FillEllipse(fill, dot);
				e.Graphics.DrawEllipse(border, dot);
			}
			if (hover)
			{
				Color glyphColor = Color.FromArgb(190, 48, 42, 35);
				using (Pen glyphPen = new Pen(glyphColor, 1.15f))
				{
					glyphPen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
					glyphPen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
					if (glyph == "_")
					{
						e.Graphics.DrawLine(glyphPen, cx - 3.4f, cy + 2f, cx + 3.4f, cy + 2f);
					}
					else if (glyph == "\u25A1")
					{
						e.Graphics.DrawRectangle(glyphPen, cx - 3f, cy - 3f, 6f, 6f);
					}
					else if (glyph == "X")
					{
						e.Graphics.DrawLine(glyphPen, cx - 2.6f, cy - 2.6f, cx + 2.6f, cy + 2.6f);
						e.Graphics.DrawLine(glyphPen, cx + 2.6f, cy - 2.6f, cx - 2.6f, cy + 2.6f);
					}
				}
			}
		};
		button.MouseEnter += (object sender, EventArgs e) => button.Invalidate();
		button.MouseLeave += (object sender, EventArgs e) => button.Invalidate();
		ToolTip tip = new ToolTip();
		tip.SetToolTip(button, hint);
		return button;
	}

	internal static Panel Build(Form owner, string title, bool allowMaximize)
	{
		Panel bar = new Panel();
		bar.Dock = DockStyle.Top;
		bar.Height = 36;
		bar.BackColor = Color.FromArgb(9, 31, 44);
		FlowLayoutPanel controls = new FlowLayoutPanel();
		controls.Dock = DockStyle.Right;
		controls.Width = 102;
		controls.Height = 36;
		controls.Padding = new Padding(0, 4, 6, 0);
		controls.Margin = new Padding(0);
		controls.BackColor = Color.Transparent;
		controls.WrapContents = false;
		controls.FlowDirection = FlowDirection.LeftToRight;
		Button minimize = ChromeButton("_", Color.FromArgb(255, 189, 46), "Minimizar");
		minimize.Click += (object sender, EventArgs e) => owner.WindowState = FormWindowState.Minimized;
		Button maximize = ChromeButton("\u25A1", allowMaximize ? Color.FromArgb(39, 201, 63) : Color.FromArgb(92, 112, 108), allowMaximize ? "Maximizar / restaurar" : "Janela fixa");
		maximize.Enabled = allowMaximize;
		if (allowMaximize)
		{
			maximize.Click += (object sender, EventArgs e) =>
			{
				owner.WindowState = owner.WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
			};
		}
		Button close = ChromeButton("X", Color.FromArgb(255, 95, 86), "Fechar");
		close.Click += (object sender, EventArgs e) => owner.Close();
		controls.Controls.Add(minimize);
		controls.Controls.Add(maximize);
		controls.Controls.Add(close);
		Label caption = new Label();
		caption.Dock = DockStyle.Fill;
		caption.Text = title ?? "";
		caption.TextAlign = ContentAlignment.MiddleCenter;
		caption.ForeColor = Color.FromArgb(205, 236, 241);
		caption.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
		caption.BackColor = Color.Transparent;
		MouseEventHandler drag = (object sender, MouseEventArgs e) =>
		{
			if (e.Button == MouseButtons.Left)
			{
				ReleaseCapture();
				SendMessage(owner.Handle, 0x00A1, (IntPtr)2, IntPtr.Zero);
			}
		};
		bar.MouseDown += drag;
		caption.MouseDown += drag;
		bar.Controls.Add(caption);
		bar.Controls.Add(controls);
		controls.BringToFront();
		return bar;
	}
}
internal static class MeshCursorAssets
{
	internal static Cursor Arrow;
	internal static Cursor Hand;

	[StructLayout(LayoutKind.Sequential)]
	private struct BitmapInfoHeader
	{
		internal uint Size;
		internal int Width;
		internal int Height;
		internal ushort Planes;
		internal ushort BitCount;
		internal uint Compression;
		internal uint SizeImage;
		internal int XPelsPerMeter;
		internal int YPelsPerMeter;
		internal uint ColorsUsed;
		internal uint ColorsImportant;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct BitmapInfo
	{
		internal BitmapInfoHeader Header;
		internal uint Colors;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct IconInfo
	{
		[MarshalAs(UnmanagedType.Bool)]
		internal bool IsIcon;
		internal uint XHotspot;
		internal uint YHotspot;
		internal IntPtr Mask;
		internal IntPtr Color;
	}

	[DllImport("gdi32.dll", SetLastError = true)]
	private static extern IntPtr CreateDIBSection(IntPtr hdc, ref BitmapInfo info, uint usage, out IntPtr bits, IntPtr section, uint offset);

	[DllImport("gdi32.dll", SetLastError = true)]
	private static extern IntPtr CreateBitmap(int width, int height, uint planes, uint bitsPixel, byte[] bits);

	[DllImport("gdi32.dll")]
	private static extern bool DeleteObject(IntPtr handle);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern IntPtr CreateIconIndirect(ref IconInfo info);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool DestroyCursor(IntPtr cursor);

	internal static void Apply(Control root)
	{
		if (root == null)
		{
			return;
		}
		if (root is TextBoxBase)
		{
			root.Cursor = Cursors.IBeam;
		}
		else if (root is ButtonBase || root is LinkLabel)
		{
			root.Cursor = Hand ?? Cursors.Hand;
		}
		else
		{
			root.Cursor = Arrow ?? Cursors.Arrow;
		}
		NativeCursorWindowHook.Attach(root);
		foreach (Control child in root.Controls)
		{
			Apply(child);
		}
	}

	internal static void Load(string arrowPath, string handPath)
	{
		try
		{
			Arrow = CreateCursor(arrowPath, 2, 2);
			Hand = CreateCursor(handPath, 18, 3);
			Log.Info("cursor.assets", "Cursores personalizados carregados: arrow=" + (Arrow != null) + "; hand=" + (Hand != null) + "; arrowHandle=" + (Arrow == null ? 0 : Arrow.Handle.ToInt64()) + "; handHandle=" + (Hand == null ? 0 : Hand.Handle.ToInt64()) + "; systemArrow=" + Cursors.Arrow.Handle.ToInt64() + "; systemHand=" + Cursors.Hand.Handle.ToInt64());
		}
		catch (Exception ex)
		{
			Log.Exception("cursor.assets", ex, "Falha ao carregar cursor personalizado; usando fallback do Windows");
			Arrow = Cursors.Arrow;
			Hand = Cursors.Hand;
		}
	}

	private static Cursor CreateCursor(string path, int hotX, int hotY)
	{
		if (!File.Exists(path))
		{
			throw new FileNotFoundException("Arquivo de cursor ausente.", path);
		}
		using Bitmap bitmap = new Bitmap(path);
		int width = bitmap.Width;
		int height = bitmap.Height;
		if (width < 1 || height < 1 || width > 64 || height > 64)
		{
			throw new InvalidDataException("O cursor deve ter dimensÃµes entre 1 e 64 pixels.");
		}
		BitmapInfo info = new BitmapInfo();
		info.Header.Size = (uint)Marshal.SizeOf(typeof(BitmapInfoHeader));
		info.Header.Width = width;
		info.Header.Height = -height;
		info.Header.Planes = 1;
		info.Header.BitCount = 32;
		info.Header.Compression = 0;
		info.Header.SizeImage = (uint)(width * height * 4);
		IntPtr pixels;
		IntPtr colorBitmap = CreateDIBSection(IntPtr.Zero, ref info, 0, out pixels, IntPtr.Zero, 0);
		if (colorBitmap == IntPtr.Zero || pixels == IntPtr.Zero)
		{
			throw new Win32Exception(Marshal.GetLastWin32Error(), "NÃ£o foi possÃ­vel criar o bitmap colorido do cursor.");
		}
		int maskStride = ((width + 15) / 16) * 2;
		byte[] maskBits = new byte[maskStride * height];
		IntPtr maskBitmap = IntPtr.Zero;
		IntPtr cursorHandle = IntPtr.Zero;
		try
		{
			for (int y = 0; y < height; y++)
			{
				for (int x = 0; x < width; x++)
				{
					Color pixel = bitmap.GetPixel(x, y);
					int offset = ((y * width) + x) * 4;
					byte alpha = pixel.A;
					Marshal.WriteByte(pixels, offset, (byte)(pixel.B * alpha / 255));
					Marshal.WriteByte(pixels, offset + 1, (byte)(pixel.G * alpha / 255));
					Marshal.WriteByte(pixels, offset + 2, (byte)(pixel.R * alpha / 255));
					Marshal.WriteByte(pixels, offset + 3, alpha);
					if (alpha < 128)
					{
						int maskOffset = ((height - 1 - y) * maskStride) + (x / 8);
						maskBits[maskOffset] |= (byte)(0x80 >> (x & 7));
					}
				}
			}
			maskBitmap = CreateBitmap(width, height, 1, 1, maskBits);
			if (maskBitmap == IntPtr.Zero)
			{
				throw new Win32Exception(Marshal.GetLastWin32Error(), "NÃ£o foi possÃ­vel criar a mÃ¡scara do cursor.");
			}
			IconInfo icon = new IconInfo();
			icon.IsIcon = false;
			icon.XHotspot = (uint)Math.Max(0, Math.Min(width - 1, hotX));
			icon.YHotspot = (uint)Math.Max(0, Math.Min(height - 1, hotY));
			icon.Mask = maskBitmap;
			icon.Color = colorBitmap;
			cursorHandle = CreateIconIndirect(ref icon);
			if (cursorHandle == IntPtr.Zero)
			{
				throw new Win32Exception(Marshal.GetLastWin32Error(), "NÃ£o foi possÃ­vel criar o cursor colorido.");
			}
			return new Cursor(cursorHandle);
		}
		finally
		{
			if (maskBitmap != IntPtr.Zero)
			{
				DeleteObject(maskBitmap);
			}
			if (colorBitmap != IntPtr.Zero)
			{
				DeleteObject(colorBitmap);
			}
			if (cursorHandle != IntPtr.Zero)
			{
				// Ownership of this handle has been transferred to the Cursor object.
			}
		}
	}

}
internal static class NativeCursorWindowHook
{
	private sealed class CursorWindow : NativeWindow
	{
		private readonly Control _control;
		private bool _loggedSetCursor;
		private bool _attached;

		[DllImport("user32.dll")]
		private static extern IntPtr SetCursor(IntPtr hCursor);

		[DllImport("user32.dll")]
		private static extern IntPtr GetCursor();
		internal CursorWindow(Control control)
		{
			_control = control;
		}

		internal void Attach()
		{
			if (_attached || _control.IsDisposed || !_control.IsHandleCreated)
			{
				return;
			}
			AssignHandle(_control.Handle);
			_attached = true;
			Log.Info("cursor.native.hook", "HWND subclass anexado; controle=" + _control.GetType().Name + "; handle=" + _control.Handle.ToInt64());
		}

		internal void Detach()
		{
			if (_attached)
			{
				if (Handle != IntPtr.Zero)
				{
					ReleaseHandle();
				}
				_attached = false;
			}
		}

		protected override void WndProc(ref Message m)
		{
			if (m.Msg == 0x0020 && (m.LParam.ToInt64() & 0xFFFF) == 1)
			{
				Cursor cursor = (_control is TextBoxBase)
					? Cursors.IBeam
					: ((_control is ButtonBase || _control is LinkLabel)
						? (MeshCursorAssets.Hand ?? Cursors.Hand)
						: (MeshCursorAssets.Arrow ?? Cursors.Arrow));
				if (cursor != null)
				{
					SetCursor(cursor.Handle);
					if (!_loggedSetCursor)
					{
						_loggedSetCursor = true;
						Log.Info("cursor.native.event", "WM_SETCURSOR interceptado; controle=" + _control.GetType().Name + "; cursor=" + cursor.Handle.ToInt64() + "; current=" + GetCursor().ToInt64() + "; hitTest=" + (m.LParam.ToInt64() & 0xFFFF));
					}
					m.Result = (IntPtr)1;
					return;
				}
			}
			base.WndProc(ref m);
		}
	}

	private static readonly ConditionalWeakTable<Control, CursorWindow> Hooks =
		new ConditionalWeakTable<Control, CursorWindow>();

	internal static void Attach(Control root)
	{
		if (root == null || root.IsDisposed || root is WebView2)
		{
			return;
		}
		CursorWindow hook;
		if (!Hooks.TryGetValue(root, out hook))
		{
			hook = new CursorWindow(root);
			Hooks.Add(root, hook);
			CursorWindow captured = hook;
			root.HandleCreated += (object sender, EventArgs args) => captured.Attach();
			root.HandleDestroyed += (object sender, EventArgs args) => captured.Detach();
			root.ControlAdded += (object sender, ControlEventArgs args) =>
			{
				Attach(args.Control);
			};
		}
		hook.Attach();
	}
}
