using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace MeshCo3D;

internal class AppSettings
{
	public string folder = "models";

	public List<string> enabledFormats = new List<string> { "glb", "gltf", "obj", "fbx", "stl", "ply" };

	public bool autoDownload;

	public int maxFileMB = 96;

	public string homePage = "";

	public string downloadRoot = "";

	public int minFileKB;

	public bool openFolderAfterSave;

	public bool askSaveLocation;

	public bool autoFbx;

	public int fbxTriangles;

	public bool skeleton = true;

	public bool adblock = true;

	public bool harvest;

	public static readonly string[] AllFormats;

	private static readonly JavaScriptSerializer Js;

	static AppSettings()
	{
		AllFormats = new string[9] { "glb", "gltf", "obj", "fbx", "stl", "ply", "dae", "3ds", "usdz" };
		Js = new JavaScriptSerializer();
		Js.MaxJsonLength = int.MaxValue;
	}

	public static AppSettings Load()
	{
		AppSettings appSettings = null;
		try
		{
			if (File.Exists(Paths.SettingsFile))
			{
				appSettings = Js.Deserialize<AppSettings>(File.ReadAllText(Paths.SettingsFile));
			}
		}
		catch (Exception ex)
		{
			Log.Exception("settings.load", ex, "Falha ao carregar configurações; usando valores padrão");
			appSettings = null;
		}
		if (appSettings == null)
		{
			appSettings = new AppSettings();
		}
		appSettings.Normalize();
		return appSettings;
	}

	public void Normalize()
	{
		if (string.Equals(folder, "3D Browser Pro", StringComparison.OrdinalIgnoreCase))
		{
			folder = "MeshCo3D";
		}
		string normalizedRoot = (downloadRoot ?? "").Trim().TrimEnd('\\', '/');
		if (string.Equals(folder, "MeshCo3D", StringComparison.OrdinalIgnoreCase)
			&& (string.IsNullOrWhiteSpace(normalizedRoot)
				|| string.Equals(normalizedRoot, Paths.ProjectRoot, StringComparison.OrdinalIgnoreCase)))
		{
			downloadRoot = "";
			folder = "models";
		}
		else if (string.Equals(folder, "models", StringComparison.OrdinalIgnoreCase)
			&& string.Equals(normalizedRoot, Paths.ProjectRoot, StringComparison.OrdinalIgnoreCase))
		{
			downloadRoot = "";
		}
		if (string.IsNullOrEmpty(folder))
		{
			folder = "";
		}
		folder = folder.Replace("..", "").Replace('/', '-').Trim()
			.TrimStart('.');
		if (folder.Length > 60)
		{
			folder = folder.Substring(0, 60);
		}
		if (enabledFormats == null)
		{
			enabledFormats = new List<string>();
		}
		List<string> list = new List<string>();
		for (int i = 0; i < enabledFormats.Count; i++)
		{
			string text = (enabledFormats[i] ?? "").Trim().ToLowerInvariant();
			if (Array.IndexOf(AllFormats, text) >= 0 && !list.Contains(text))
			{
				list.Add(text);
			}
		}
		if (list.Count == 0)
		{
			list.AddRange(new string[4] { "glb", "gltf", "obj", "fbx" });
		}
		enabledFormats = list;
		if (maxFileMB < 8)
		{
			maxFileMB = 8;
		}
		if (maxFileMB > 1024)
		{
			maxFileMB = 1024;
		}
		if (fbxTriangles < 0)
		{
			fbxTriangles = 0;
		}
		if (fbxTriangles > 2000000)
		{
			fbxTriangles = 2000000;
		}
		if (homePage == null)
		{
			homePage = "";
		}
		downloadRoot = (downloadRoot ?? "").Trim().TrimEnd('\\', '/');
		if (minFileKB < 0)
		{
			minFileKB = 0;
		}
		if (minFileKB > 102400)
		{
			minFileKB = 102400;
		}
	}

	public void Save()
	{
		try
		{
			Directory.CreateDirectory(Paths.DataDir);
			File.WriteAllText(Paths.SettingsFile, Js.Serialize(this));
		}
		catch (Exception ex)
		{
			Log.Exception("settings.save", ex, "Falha ao salvar configurações");
		}
	}

	public bool FormatOn(string format)
	{
		if (enabledFormats != null && format != null)
		{
			return enabledFormats.Contains(format);
		}
		return false;
	}

	public string DownloadDir(string host)
	{
		string text = (string.IsNullOrEmpty(downloadRoot) ? Paths.AppDir : downloadRoot);
		if (!string.IsNullOrEmpty(folder))
		{
			text = Path.Combine(text, folder);
		}
		if (!string.IsNullOrEmpty(host))
		{
			text = Path.Combine(text, host);
		}
		return text;
	}
}
