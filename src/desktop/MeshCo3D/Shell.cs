using System;
using System.Diagnostics;

namespace MeshCo3D;

internal static class Shell
{
	public static void OpenUrl(string url)
	{
		string text = (url ?? "").Trim();
		if (!text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
		{
			Log.W("shell: link recusado (" + text + ")");
			return;
		}
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(text);
			processStartInfo.UseShellExecute = true;
			Process.Start(processStartInfo);
			Log.W("shell: aberto no navegador padrão -> " + text);
		}
		catch (Exception ex)
		{
			Log.W("shell: falhou ao abrir " + text + " (" + ex.Message + ")");
		}
	}
}
