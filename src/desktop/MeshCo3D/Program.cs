using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MeshCo3D;

internal static class Program
{
	internal class RigData
	{
		public G3 Mesh;

		public List<RigBone> Bones;

		public float OffX;

		public float OffY;

		public float OffZ;

		public string Shape;

		public string Kind = "humanoide";

		public bool ArmsOut;
	}

	internal static bool MeshOffsets(byte[] bytes, out float ox, out float oy, out float oz)
	{
		ox = 0f;
		oy = 0f;
		oz = 0f;
		try
		{
			G3 g = GltfRead.Load(bytes);
			if (g.P.Count == 0)
			{
				return false;
			}
			g.Bounds(out var min, out var max);
			ox = (min[0] + max[0]) * 0.5f;
			oy = min[1];
			oz = (min[2] + max[2]) * 0.5f;
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	internal static List<RigBone> HumanoidRig(byte[] bytes, out float ox, out float oy, out float oz, out string detail)
	{
		G3 g = GltfRead.Load(bytes);
		g.Bounds(out var min, out var max);
		ox = (min[0] + max[0]) * 0.5f;
		oy = min[1];
		oz = (min[2] + max[2]) * 0.5f;
		for (int i = 0; i + 2 < g.P.Count; i += 3)
		{
			g.P[i] -= ox;
			g.P[i + 1] -= oy;
			g.P[i + 2] -= oz;
		}
		Shape s;
		return RigFit.BuildHumanoid(g, "mixamorig:", out detail, out s);
	}

	internal static RigData RigOf(byte[] bytes)
	{
		G3 g = GltfRead.Load(bytes);
		if (g.P.Count == 0 || g.I.Count == 0)
		{
			throw new Exception("malha vazia no glb/gltf");
		}
		g.Bounds(out var min, out var max);
		float num = (min[0] + max[0]) * 0.5f;
		float num2 = (min[2] + max[2]) * 0.5f;
		for (int i = 0; i + 2 < g.P.Count; i += 3)
		{
			g.P[i] -= num;
			g.P[i + 1] -= min[1];
			g.P[i + 2] -= num2;
		}
		RigData rigData = new RigData();
		rigData.Mesh = g;
		rigData.OffX = num;
		rigData.OffY = min[1];
		rigData.OffZ = num2;
		rigData.Bones = RigFit.BuildAuto(g, out rigData.Shape, out var s, out var kind);
		rigData.Kind = kind;
		rigData.ArmsOut = s.ArmsOut && kind == "humanoide";
		return rigData;
	}

	internal static byte[] FbxFromGlbStatic(byte[] bytes, string name, out string info, List<RigBone> custom, int maxTriangles)
	{
		return FbxFromGlbStatic(bytes, name, out info, custom, maxTriangles, null);
	}

	internal static byte[] FbxFromGlbStatic(byte[] bytes, string name, out string info, List<RigBone> custom, int maxTriangles, MixAnim anim)
	{
		if (custom == null || custom.Count == 0)
		{
			SkinData skinData = GltfRead.ReadSkin(bytes);
			if (skinData != null)
			{
				info = skinData.Count + " osso(s) [esqueleto do arquivo] · " + skinData.Mesh.Triangles + " triângulos" + ((skinData.Mesh.Tex != null) ? " · textura embutida" : "") + ((anim != null && anim.Bones.Count > 0) ? (" · animação " + anim.Name) : "");
				return Fbx.BuildSkin(skinData.Mesh, name, skinData, anim);
			}
		}
		RigData rigData = RigOf(bytes);
		bool flag = custom != null && custom.Count > 0;
		List<RigBone> list = (flag ? custom : rigData.Bones);
		int triangles = rigData.Mesh.Triangles;
		G3 g = Decimate.ToTriangles(rigData.Mesh, maxTriangles);
		info = list.Count + " osso(s) [" + rigData.Kind + "] · " + g.Triangles + " triângulos" + ((g.Triangles < triangles) ? (" (de " + triangles + ")") : "") + " · " + (flag ? "esqueleto ajustado à mão" : rigData.Shape) + ((g.Tex != null) ? " · textura embutida" : "") + ((anim != null && anim.Bones.Count > 0) ? (" · animação " + anim.Name) : "");
		return Fbx.Build(g, name, list, anim);
	}

	private static void CliConv(string[] args)
	{
		try
		{
			string text = args[1].Trim().TrimStart('.').ToLowerInvariant();
			string path = args[2];
			string text2 = args[3];
			byte[] array = File.ReadAllBytes(path);
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
			byte[] array2;
			string info;
			switch (text)
			{
			case "glb":
				if (GlbSkin.HasSkin(array))
				{
					array2 = array;
					info = "arquivo original, com o esqueleto que já vinha";
				}
				else
				{
					array2 = GlbSkin.Apply(array, out info);
				}
				break;
			case "fbx":
				array2 = FbxFromGlbStatic(array, fileNameWithoutExtension, out info, null, 0);
				break;
			case "humanoid":
			{
				List<RigBone> list = HumanoidRig(array, out var ox, out var oy, out var oz, out var _);
				G3 g2 = GltfRead.Load(array);
				g2.Bounds(out var _, out var _);
				for (int i = 0; i + 2 < g2.P.Count; i += 3)
				{
					g2.P[i] -= ox;
					g2.P[i + 1] -= oy;
					g2.P[i + 2] -= oz;
				}
				array2 = Fbx.Build(g2, fileNameWithoutExtension, list);
				info = list.Count + " ossos (humanoide forçado)";
				break;
			}
			default:
			{
				G3 g = GltfRead.Load(array);
				if (text == "obj")
				{
					array2 = MeshOut.Obj(g, fileNameWithoutExtension);
				}
				else
				{
					array2 = ((!(text == "stl")) ? MeshOut.Ply(g, fileNameWithoutExtension) : MeshOut.Stl(g, fileNameWithoutExtension));
				}
				info = g.Triangles + " triângulos (só geometria)";
				break;
			}
			}
			File.WriteAllBytes(text2, array2);
			Log.W("conv (cli): " + text + " · " + info + " · " + array2.Length + " B -> " + text2);
		}
		catch (Exception ex)
		{
			Log.W("conv (cli) falhou: " + ex.Message);
		}
	}

	private static void CliSkin(string[] args)
	{
		try
		{
			string path = args[1];
			string text = ((args.Length >= 3) ? args[2] : Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + "_esqueleto.glb"));
			byte[] array = File.ReadAllBytes(path);
			byte[] array2;
			string info;
			if (GlbSkin.HasSkin(array))
			{
				array2 = array;
				info = "arquivo já tinha esqueleto, mantido como está";
			}
			else
			{
				array2 = GlbSkin.Apply(array, out info);
			}
			File.WriteAllBytes(text, array2);
			Log.W("skin (cli): " + info + " · " + array2.Length + " B -> " + text);
		}
		catch (Exception ex)
		{
			Log.W("skin (cli) falhou: " + ex.Message);
		}
	}

	private static void CliFbx(string[] args)
	{
		try
		{
			string path = args[1];
			string text = ((args.Length >= 3) ? args[2] : Path.ChangeExtension(path, ".fbx"));
			int result = 0;
			if (args.Length >= 4)
			{
				int.TryParse(args[3], out result);
			}
			byte[] bytes = FbxFromGlbStatic(File.ReadAllBytes(path), Path.GetFileNameWithoutExtension(path), out var info, null, result);
			File.WriteAllBytes(text, bytes);
			Log.W("fbx (cli): " + info + " -> " + text);
		}
		catch (Exception ex)
		{
			Log.W("fbx (cli) falhou: " + ex.Message);
		}
	}

	private static void CliFbxAnim(string[] args)
	{
		try
		{
			string path = args[1];
			string path2 = args[2];
			string text = ((args.Length >= 4) ? args[3] : Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + "_anim.fbx"));
			int result = 0;
			if (args.Length >= 5)
			{
				int.TryParse(args[4], out result);
			}
			MixAnim mixAnim = FbxAnim.Read(File.ReadAllBytes(path2), Path.GetFileNameWithoutExtension(path2));
			byte[] bytes = FbxFromGlbStatic(File.ReadAllBytes(path), Path.GetFileNameWithoutExtension(path), out var info, null, result, mixAnim);
			File.WriteAllBytes(text, bytes);
			Log.W("fbx+anim (cli): " + info + " · " + mixAnim.Bones.Count + " osso(s) animados -> " + text);
		}
		catch (Exception ex)
		{
			Log.W("fbx+anim (cli) falhou: " + ex.Message);
		}
	}

	[STAThread]
	private static void Main(string[] args)
	{
		Log.Info("process.start", "Iniciando MeshCo3D; versão=1.3.8; pid=" + System.Diagnostics.Process.GetCurrentProcess().Id
			+ "; bitness=" + (IntPtr.Size * 8) + "; OS=" + Environment.OSVersion
			+ "; CLR=" + Environment.Version + "; argc=" + (args == null ? 0 : args.Length));
		Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
		Application.ThreadException += (object sender, System.Threading.ThreadExceptionEventArgs e) =>
		{
			Log.Exception("exception.ui.unhandled", e.Exception, "Exceção não tratada na thread da interface");
		};
		AppDomain.CurrentDomain.UnhandledException += (object sender, UnhandledExceptionEventArgs e) =>
		{
			Exception exception = e.ExceptionObject as Exception;
			if (exception != null)
			{
				Log.Exception("exception.domain.unhandled", exception, "Exceção não tratada no AppDomain; terminating=" + e.IsTerminating);
			}
			else
			{
				Log.Error("exception.domain.unhandled", "Objeto de exceção não gerenciado; terminating=" + e.IsTerminating);
			}
		};
		TaskScheduler.UnobservedTaskException += (object sender, UnobservedTaskExceptionEventArgs e) =>
		{
			Log.Exception("exception.task.unobserved", e.Exception, "Exceção não observada em tarefa");
		};
		Application.ApplicationExit += (object sender, EventArgs e) =>
		{
			Log.Info("process.exit", "ApplicationExit acionado");
		};
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		Log.Info("security.shield", "Iniciando validação de proteção");
		if (!Shield.Guard())
		{
			Log.Warn("security.shield", "A proteção bloqueou a inicialização");
			return;
		}
		Log.Info("security.shield", "Validação de proteção permitiu a inicialização");
		if (args.Length >= 3 && args[0] == "--fbx-anim")
		{
			CliFbxAnim(args);
			return;
		}
		if (args.Length >= 2 && args[0] == "--fbx")
		{
			CliFbx(args);
			return;
		}
		if (args.Length >= 2 && args[0] == "--skin")
		{
			CliSkin(args);
			return;
		}
		if (args.Length >= 4 && args[0] == "--conv")
		{
			CliConv(args);
			return;
		}
		string text = null;
		for (int i = 0; i < args.Length; i++)
		{
			if (!args[i].StartsWith("--"))
			{
				text = args[i];
				break;
			}
		}
		Log.Info("process.start", "Splash sound disabled; opening the home page directly.");
		try
		{
			Log.Info("process.start", "Entrando no loop da aplicação; modo=" + (string.IsNullOrEmpty(text) ? "home" : "arquivo inicial"));
			Application.Run(new MainForm(text));
			Log.Info("process.exit", "Application.Run retornou normalmente");
		}
		catch (Exception ex)
		{
			Log.Exception("process.startup", ex, "Falha ao iniciar o MeshCo3D");
			MessageBox.Show("Falha ao iniciar o MeshCo3D:\n\n" + ex.Message, "MeshCo3D", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		}
	}
}
