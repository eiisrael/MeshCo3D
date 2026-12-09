using System;

namespace MeshCo3D;

internal static class Sniff
{
	public const string Junk = "-";

	public static string Identify(byte[] b)
	{
		if (b == null || b.Length < 8)
		{
			return null;
		}
		if (b[0] == 137 && b[1] == 80 && b[2] == 78 && b[3] == 71)
		{
			return "-";
		}
		if (b[0] == byte.MaxValue && b[1] == 216 && b[2] == byte.MaxValue)
		{
			return "-";
		}
		if (b[0] == 71 && b[1] == 73 && b[2] == 70)
		{
			return "-";
		}
		if (b[0] == 68 && b[1] == 68 && b[2] == 83 && b[3] == 32)
		{
			return "-";
		}
		if (b[0] == 171 && b[1] == 75 && b[2] == 84 && b[3] == 88)
		{
			return "-";
		}
		if (b[0] == 31 && b[1] == 139)
		{
			return "-";
		}
		if (b[0] == 37 && b[1] == 80 && b[2] == 68 && b[3] == 70)
		{
			return "-";
		}
		if (b[0] == 66 && b[1] == 77)
		{
			return "-";
		}
		if (b[0] == 0 && b[1] == 97 && b[2] == 115 && b[3] == 109)
		{
			return "-";
		}
		if (b[0] == 73 && b[1] == 68 && b[2] == 51)
		{
			return "-";
		}
		if (b[4] == 102 && b[5] == 116 && b[6] == 121 && b[7] == 112)
		{
			return "-";
		}
		string text = Text(b, 2048);
		if (text.StartsWith("#?RADIANCE") || text.StartsWith("#?RGBE"))
		{
			return "-";
		}
		if (text.StartsWith("OggS") || text.StartsWith("fLaC"))
		{
			return "-";
		}
		if (text.StartsWith("RIFF") && text.IndexOf("WEBP") == 4)
		{
			return "-";
		}
		if (b[0] == 103 && b[1] == 108 && b[2] == 84 && b[3] == 70)
		{
			return "glb";
		}
		if (text.StartsWith("Kaydara FBX Binary"))
		{
			return "fbx";
		}
		if (text.StartsWith("; FBX") || (text.StartsWith("FBX") && text.IndexOf("Model:") > 0))
		{
			return "fbx";
		}
		if (text.Length > 4 && (text.StartsWith("ply\r") || text.StartsWith("ply\n") || text.StartsWith("ply ")))
		{
			return "ply";
		}
		if (b[0] == 77 && b[1] == 77)
		{
			return "3ds";
		}
		if (b[0] == 80 && b[1] == 75)
		{
			if (!HasUsd(text))
			{
				return "-";
			}
			return "usdz";
		}
		string text2 = text.TrimStart(' ', '\r', '\n', '\t', '\ufeff');
		if (text2.Length > 0 && text2[0] == '{')
		{
			bool flag = text2.IndexOf("\"asset\"") >= 0;
			bool flag2 = text2.IndexOf("\"version\"") >= 0;
			bool flag3 = text2.IndexOf("\"meshes\"") >= 0 || text2.IndexOf("\"nodes\"") >= 0 || text2.IndexOf("\"accessors\"") >= 0 || text2.IndexOf("\"buffers\"") >= 0 || text2.IndexOf("\"scenes\"") >= 0;
			if (!flag || !flag2 || !flag3)
			{
				return null;
			}
			return "gltf";
		}
		if (text2.Length > 0 && text2[0] == '<')
		{
			if (text.IndexOf("COLLADA") < 0)
			{
				return null;
			}
			return "dae";
		}
		if (text2.StartsWith("solid") && (text.IndexOf("facet") > 0 || text.IndexOf("vertex") > 0))
		{
			return "stl";
		}
		if (LooksObj(text))
		{
			return "obj";
		}
		if (LooksStlBinary(b))
		{
			return "stl";
		}
		return null;
	}

	public static bool IsTextual(string format)
	{
		string text = (format ?? "").ToLowerInvariant();
		switch (text)
		{
		default:
			return text == "stl";
		case "gltf":
		case "obj":
		case "dae":
		case "ply":
			return true;
		}
	}

	private static bool HasUsd(string head)
	{
		if (head.IndexOf("usdc") < 0 && head.IndexOf("usda") < 0)
		{
			return head.IndexOf("usdz") >= 0;
		}
		return true;
	}

	private static bool LooksObj(string head)
	{
		string[] array = head.Split('\n');
		int num = 0;
		int num2 = Math.Min(array.Length, 240);
		for (int i = 0; i < num2; i++)
		{
			string text = array[i].Trim();
			if (text.Length >= 2)
			{
				if (text[0] == 'v' && text[1] == ' ')
				{
					num++;
				}
				else if (text[0] == 'f' && text[1] == ' ')
				{
					num += 2;
				}
				else if (text.StartsWith("vt ") || text.StartsWith("vn "))
				{
					num++;
				}
				else if (text.StartsWith("mtllib ") || text.StartsWith("usemtl ") || text.StartsWith("g ") || text.StartsWith("o "))
				{
					num++;
				}
			}
		}
		return num >= 3;
	}

	private static bool LooksStlBinary(byte[] b)
	{
		if (b.Length < 84)
		{
			return false;
		}
		uint num = BitConverter.ToUInt32(b, 80);
		if (num == 0)
		{
			return false;
		}
		return 84 + (long)num * 50L == b.Length;
	}

	private static string Text(byte[] b, int max)
	{
		int num = Math.Min(b.Length, max);
		char[] array = new char[num];
		for (int i = 0; i < num; i++)
		{
			byte b2 = b[i];
			switch (b2)
			{
			case 9:
			case 10:
			case 13:
				array[i] = (char)b2;
				break;
			default:
				array[i] = ' ';
				break;
			case 32:
			case 33:
			case 34:
			case 35:
			case 36:
			case 37:
			case 38:
			case 39:
			case 40:
			case 41:
			case 42:
			case 43:
			case 44:
			case 45:
			case 46:
			case 47:
			case 48:
			case 49:
			case 50:
			case 51:
			case 52:
			case 53:
			case 54:
			case 55:
			case 56:
			case 57:
			case 58:
			case 59:
			case 60:
			case 61:
			case 62:
			case 63:
			case 64:
			case 65:
			case 66:
			case 67:
			case 68:
			case 69:
			case 70:
			case 71:
			case 72:
			case 73:
			case 74:
			case 75:
			case 76:
			case 77:
			case 78:
			case 79:
			case 80:
			case 81:
			case 82:
			case 83:
			case 84:
			case 85:
			case 86:
			case 87:
			case 88:
			case 89:
			case 90:
			case 91:
			case 92:
			case 93:
			case 94:
			case 95:
			case 96:
			case 97:
			case 98:
			case 99:
			case 100:
			case 101:
			case 102:
			case 103:
			case 104:
			case 105:
			case 106:
			case 107:
			case 108:
			case 109:
			case 110:
			case 111:
			case 112:
			case 113:
			case 114:
			case 115:
			case 116:
			case 117:
			case 118:
			case 119:
			case 120:
			case 121:
			case 122:
			case 123:
			case 124:
			case 125:
			case 126:
				array[i] = (char)b2;
				break;
			}
		}
		return new string(array);
	}
}
