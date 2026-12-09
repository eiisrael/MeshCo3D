using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Web.WebView2.Core;

namespace MeshCo3D;

internal static class AdBlock
{
	private static HashSet<string> _hosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static string _css = "";

	private static bool _loaded;

	private static int _blocked;

	private static readonly string[] Allow = new string[15]
	{
		"jsdelivr.net", "unpkg.com", "cdnjs.cloudflare.com", "cdn.jsdelivr.net", "googleapis.com", "gstatic.com", "githubusercontent.com", "heroforge.com", "meshy.ai", "tripo3d.ai",
		"sketchfab.com", "bing.com", "livepix.gg", "discord.com", "discordapp.com"
	};

	public static int Rules => _hosts.Count;

	public static void Load()
	{
		if (_loaded)
		{
			return;
		}
		_loaded = true;
		try
		{
			string path = Paths.In("src/adblock/hosts.txt");
			int num = 0;
			if (File.Exists(path))
			{
				using StreamReader streamReader = new StreamReader(path, Encoding.UTF8);
				string text;
				while ((text = streamReader.ReadLine()) != null)
				{
					string text2 = text.Trim().ToLowerInvariant();
					if (text2.Length != 0 && text2[0] != '#')
					{
						if (text2.StartsWith("www."))
						{
							text2 = text2.Substring(4);
						}
						if (text2.IndexOf('.') >= 0 && _hosts.Add(text2))
						{
							num++;
						}
					}
				}
			}
			Log.W("adblock: " + num + " domínio(s) na lista");
			string path2 = Paths.In("src/adblock/cosmetic.css");
			if (File.Exists(path2))
			{
				_css = File.ReadAllText(path2);
			}
		}
		catch (Exception ex)
		{
			Log.W("adblock: falhou ao carregar a lista (" + ex.Message + ")");
		}
	}

	public static bool IsBlocked(string url)
	{
		if (string.IsNullOrEmpty(url))
		{
			return false;
		}
		if (_hosts.Count == 0)
		{
			Load();
		}
		string text;
		try
		{
			Uri uri = new Uri(url);
			if (uri.Scheme != "http" && uri.Scheme != "https")
			{
				return false;
			}
			text = uri.Host.ToLowerInvariant();
		}
		catch (Exception)
		{
			return false;
		}
		if (text.Length == 0)
		{
			return false;
		}
		if (text.StartsWith("www."))
		{
			text = text.Substring(4);
		}
		for (int i = 0; i < Allow.Length; i++)
		{
			if (text == Allow[i] || text.EndsWith("." + Allow[i], StringComparison.Ordinal))
			{
				return false;
			}
		}
		string text2 = text;
		while (text2.Length > 0)
		{
			if (_hosts.Contains(text2))
			{
				return true;
			}
			int num = text2.IndexOf('.');
			if (num < 0)
			{
				break;
			}
			text2 = text2.Substring(num + 1);
		}
		return false;
	}

	public static void Attach(CoreWebView2 core)
	{
		Load();
		try
		{
			core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
			core.WebResourceRequested += (object s, CoreWebView2WebResourceRequestedEventArgs e) =>
			{
				try
				{
					if (IsBlocked(e.Request.Uri))
					{
						_blocked++;
						if (_blocked <= 30 || _blocked % 100 == 0)
						{
							Log.W("adblock: bloqueado #" + _blocked + " " + Short(e.Request.Uri));
						}
						MemoryStream content = new MemoryStream(new byte[0]);
						e.Response = core.Environment.CreateWebResourceResponse(content, 200, "OK", "Content-Type: text/plain");
					}
				}
				catch (Exception)
				{
				}
			};
		}
		catch (Exception ex)
		{
			Log.W("adblock: não foi possível ligar o filtro (" + ex.Message + ")");
		}
	}

	public static string CosmeticScript()
	{
		Load();
		if (string.IsNullOrEmpty(_css))
		{
			return "";
		}
		return "(function(){var css=" + Quote(_css) + ";function add(){try{var h=document.head||document.documentElement;if(!h){setTimeout(add,15);return;}if(document.getElementById('bp3d-adblock'))return;var s=document.createElement('style');s.id='bp3d-adblock';s.textContent=css;h.appendChild(s);}catch(e){}}add();})();";
	}

	private static string Quote(string text)
	{
		StringBuilder stringBuilder = new StringBuilder(text.Length + 16);
		stringBuilder.Append('"');
		foreach (char c in text)
		{
			switch (c)
			{
			case '"':
				stringBuilder.Append("\\\"");
				break;
			case '\\':
				stringBuilder.Append("\\\\");
				break;
			case '\n':
				stringBuilder.Append("\\n");
				break;
			case '\t':
				stringBuilder.Append("\\t");
				break;
			default:
				stringBuilder.Append(c);
				break;
			case '\r':
				break;
			}
		}
		stringBuilder.Append('"');
		return stringBuilder.ToString();
	}

	private static string Short(string url)
	{
		if (url == null)
		{
			return "";
		}
		if (url.Length > 90)
		{
			return url.Substring(0, 90) + "…";
		}
		return url;
	}
}
