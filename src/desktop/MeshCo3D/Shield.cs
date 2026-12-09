using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace MeshCo3D;

internal static class Shield
{
	private static readonly string[] Tools = new string[24]
	{
		X(62, 52, 41, 42, 35),
		X(62, 52, 41, 42, 35, 119, 34, 98, 108),
		X(62, 52, 41, 42, 35, 116, 57, 53, 52, 41, 53, 54, 63),
		X(51, 54, 41, 42, 35),
		X(51, 54, 41, 42, 35, 57, 55, 62),
		X(62, 53, 46, 42, 63, 63, 49),
		X(48, 47, 41, 46, 62, 63, 57, 53, 55, 42, 51, 54, 63),
		X(40, 63, 60, 54, 63, 57, 46, 53, 40),
		X(62, 63, 110, 62, 53, 46),
		X(61, 50, 51, 62, 40, 59),
		X(51, 62, 59),
		X(51, 62, 59, 108, 110),
		X(51, 62, 59, 43),
		X(51, 62, 59, 43, 108, 110),
		X(34, 108, 110, 62, 56, 61),
		X(34, 105, 104, 62, 56, 61),
		X(53, 54, 54, 35, 62, 56, 61),
		X(57, 50, 63, 59, 46, 63, 52, 61, 51, 52, 63),
		X(57, 50, 63, 59, 46, 63, 52, 61, 51, 52, 63, 119, 34, 98, 108, 5, 108, 110),
		X(55, 63, 61, 59, 62, 47, 55, 42, 63, 40),
		X(41, 57, 35, 54, 54, 59),
		X(42, 63, 119, 56, 63, 59, 40),
		X(50, 34, 62),
		X(42, 40, 53, 57, 63, 41, 41, 50, 59, 57, 49, 63, 40)
	};

	private static bool _alarm;

	[DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
	private static extern bool CheckRemoteDebuggerPresent(IntPtr process, ref bool present);

	private static string X(params byte[] codes)
	{
		char[] array = new char[codes.Length];
		for (int i = 0; i < codes.Length; i++)
		{
			array[i] = (char)(codes[i] ^ 0x5A);
		}
		return new string(array);
	}

	private static string DebuggerAlarm()
	{
		bool present = false;
		try
		{
			CheckRemoteDebuggerPresent(Process.GetCurrentProcess().Handle, ref present);
		}
		catch (Exception)
		{
		}
		bool flag = false;
		try
		{
			flag = Debugger.IsAttached || Debugger.IsLogging() || present;
		}
		catch (Exception)
		{
			flag = present;
		}
		if (!flag)
		{
			return null;
		}
		return "Há um depurador gerenciado/nativo anexado a este processo.";
	}

	private static string ToolAlarm()
	{
		List<string> list = new List<string>();
		Process[] processes;
		try
		{
			processes = Process.GetProcesses();
		}
		catch (Exception)
		{
			return null;
		}
		for (int i = 0; i < processes.Length; i++)
		{
			string text;
			try
			{
				text = (processes[i].ProcessName ?? "").ToLowerInvariant();
			}
			catch (Exception)
			{
				continue;
			}
			if (text.Length == 0)
			{
				continue;
			}
			for (int j = 0; j < Tools.Length; j++)
			{
				if (text == Tools[j] || text.StartsWith(Tools[j] + "-", StringComparison.Ordinal))
				{
					if (!list.Contains(text))
					{
						list.Add(text);
					}
					break;
				}
			}
		}
		if (list.Count != 0)
		{
			return "Ferramenta de engenharia reversa aberta: " + string.Join(", ", list.ToArray()) + ".";
		}
		return null;
	}

	private static string TamperAlarm()
	{
		try
		{
			string text = "home.html=119772cf4279f41e28f95660bf3ad2623d58e05ea2b54d35e77b54ae27b76547;native/ui/viewer.html=531307803fc9bae72e36833fb143d0a1ec045e56441685fc6514673513fc820b;native/ui/panel.html=692d05d8e5b39fdb3ae82670e928a16bfcd0083fd060c0ccb63368e9c5acf6d3;native/ui/panel.css=e6d16c71605497fefe3f4fb3a9c537659fee4d20576820d5bf54296906554782;native/ui/panel.js=045125b121f32041da4a1832e616a059bad2f63e17a74875f365597575214985;native/ui/viewer.css=c66c70b1d298da7dbef3e31b9806f7297f51651b31aa281eb761b503cbd17f7a;native/inject/shim.js=14f8eb4ebfb6138cf472cf223bdc84384460ff59fc77b00401c7a2c18f97e29c;native/inject/runtime-monitor.js=5b715f4a8a172a6136f65c9a05947fca9525b941458647c44954f6fe6e1c4d07;src/content/hook.js=5d5f472fcb4269d0f421ffc11cede6321245ce975c79b5fc2e2aa4c8c7616f95;assets/icon.ico=a58a8c08803a899ea6f86423cbec248bb1a2ead0ac97bd14e948dc47da86a1e3;assets/logos/sansland.png=179ed2debe646f82993707f6b645347b12b39a18c363de03181cc4eb8e999193;assets/cursor.png=ee6eb8242c5c47bb551ece7d56d52779de4fa1dcac3bfbdacb7086da45438f41;assets/handcursor.png=be1e161bf33a89093b88970e906520f19fe30512baa535f25e1620ac6ffbf12b;";
			string[] array = text.Split(new char[1] { ';' }, StringSplitOptions.RemoveEmptyEntries);
			if (array.Length == 0)
			{
				return "Assinatura interna ausente — o build está incompleto.";
			}
			for (int i = 0; i < array.Length; i++)
			{
				int num = array[i].IndexOf('=');
				if (num <= 0)
				{
					continue;
				}
				string text2 = array[i].Substring(0, num);
				string text3 = array[i].Substring(num + 1).Trim().ToLowerInvariant();
				string path = Path.Combine(Paths.AppDir, text2.Replace('/', Path.DirectorySeparatorChar));
				if (!File.Exists(path))
				{
					return "Arquivo do app removido: " + text2 + ".";
				}
				string text4;
				using (SHA256 sHA = SHA256.Create())
				{
					using FileStream inputStream = File.OpenRead(path);
					byte[] array2 = sHA.ComputeHash(inputStream);
					StringBuilder stringBuilder = new StringBuilder(array2.Length * 2);
					for (int j = 0; j < array2.Length; j++)
					{
						stringBuilder.Append(array2[j].ToString("x2"));
					}
					text4 = stringBuilder.ToString();
				}
				if (text4 != text3)
				{
					return "Arquivo do app modificado: " + text2 + ".";
				}
			}
		}
		catch (Exception ex)
		{
			return "Falha ao conferir os arquivos do app: " + ex.Message;
		}
		return null;
	}

	internal static string Why()
	{
		string text = DebuggerAlarm();
		if (text != null)
		{
			return text;
		}
		text = ToolAlarm();
		if (text != null)
		{
			return text;
		}
		return TamperAlarm();
	}

	internal static bool Guard()
	{
		string text = Why();
		if (text == null)
		{
			Log.W("shield: ok");
			return true;
		}
		Log.W("shield: bloqueado — " + text);
		Mensagem(text, fechando: false);
		return false;
	}

	internal static void Watch(Form owner)
	{
		Timer t = new Timer();
		t.Interval = 15000;
		t.Tick += (object param0, EventArgs param1) =>
		{
			if (!_alarm)
			{
				string text = DebuggerAlarm() ?? ToolAlarm();
				if (text != null)
				{
					_alarm = true;
					t.Stop();
					Log.W("shield: fechando — " + text);
					Mensagem(text, fechando: true);
					try
					{
						Environment.Exit(4);
					}
					catch (Exception)
					{
						Application.Exit();
					}
				}
			}
		};
		t.Start();
	}

	private static void Mensagem(string why, bool fechando)
	{
		try
		{
			MessageBox.Show((fechando ? "Esta sessão será fechada.\n\n" : "") + why + "\n\nO MeshCo3D não roda com depurador, decompilador ou despejador de IL ativos, e não roda com os arquivos do programa alterados.\n\nFeche o programa citado (ou pare a depuração) e abra o MeshCo3D de novo.\nO código-fonte reconstruído está disponível na pasta MeshCo3D e no pacote MeshCo3D-Project.zip.", "MeshCo3D — proteção", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
		}
		catch (Exception)
		{
		}
	}
}
