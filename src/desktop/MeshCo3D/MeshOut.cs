using System;
using System.Globalization;
using System.Text;

namespace MeshCo3D;

internal static class MeshOut
{
	public static byte[] Obj(G3 mesh, string name)
	{
		StringBuilder stringBuilder = new StringBuilder(1024 + mesh.P.Count * 16);
		string value = (string.IsNullOrEmpty(name) ? "modelo" : name.Replace(" ", "_"));
		stringBuilder.Append("# MeshCo3D — ").Append(value).Append('\n');
		stringBuilder.Append("o ").Append(value).Append('\n');
		for (int i = 0; i + 2 < mesh.P.Count; i += 3)
		{
			stringBuilder.Append("v ").Append(N(mesh.P[i])).Append(' ')
				.Append(N(mesh.P[i + 1]))
				.Append(' ')
				.Append(N(mesh.P[i + 2]))
				.Append('\n');
		}
		bool flag = mesh.T.Count == mesh.P.Count / 3 * 2;
		if (flag)
		{
			for (int j = 0; j + 1 < mesh.T.Count; j += 2)
			{
				stringBuilder.Append("vt ").Append(N(mesh.T[j])).Append(' ')
					.Append(N(mesh.T[j + 1]))
					.Append('\n');
			}
		}
		for (int k = 0; k + 2 < mesh.I.Count; k += 3)
		{
			int value2 = mesh.I[k] + 1;
			int value3 = mesh.I[k + 1] + 1;
			int value4 = mesh.I[k + 2] + 1;
			if (flag)
			{
				stringBuilder.Append("f ").Append(value2).Append('/')
					.Append(value2)
					.Append(' ')
					.Append(value3)
					.Append('/')
					.Append(value3)
					.Append(' ')
					.Append(value4)
					.Append('/')
					.Append(value4)
					.Append('\n');
			}
			else
			{
				stringBuilder.Append("f ").Append(value2).Append(' ')
					.Append(value3)
					.Append(' ')
					.Append(value4)
					.Append('\n');
			}
		}
		return Encoding.UTF8.GetBytes(stringBuilder.ToString());
	}

	public static byte[] Stl(G3 mesh, string name)
	{
		int num = mesh.I.Count / 3;
		byte[] array = new byte[84 + num * 50];
		byte[] bytes = Encoding.ASCII.GetBytes("MeshCo3D " + (name ?? "modelo"));
		Array.Copy(bytes, 0, array, 0, Math.Min(bytes.Length, 79));
		PutU32(array, 80, (uint)num);
		int o = 84;
		for (int i = 0; i + 2 < mesh.I.Count; i += 3)
		{
			int num2 = mesh.I[i];
			int num3 = mesh.I[i + 1];
			int num4 = mesh.I[i + 2];
			float num5 = mesh.P[num2 * 3];
			float num6 = mesh.P[num2 * 3 + 1];
			float num7 = mesh.P[num2 * 3 + 2];
			float num8 = mesh.P[num3 * 3];
			float num9 = mesh.P[num3 * 3 + 1];
			float num10 = mesh.P[num3 * 3 + 2];
			float num11 = mesh.P[num4 * 3];
			float num12 = mesh.P[num4 * 3 + 1];
			float num13 = mesh.P[num4 * 3 + 2];
			float num14 = num8 - num5;
			float num15 = num9 - num6;
			float num16 = num10 - num7;
			float num17 = num11 - num5;
			float num18 = num12 - num6;
			float num19 = num13 - num7;
			float num20 = num15 * num19 - num16 * num18;
			float num21 = num16 * num17 - num14 * num19;
			float num22 = num14 * num18 - num15 * num17;
			float num23 = (float)Math.Sqrt(num20 * num20 + num21 * num21 + num22 * num22);
			if (num23 > 1E-09f)
			{
				num20 /= num23;
				num21 /= num23;
				num22 /= num23;
			}
			o = PutF(array, o, num20);
			o = PutF(array, o, num21);
			o = PutF(array, o, num22);
			o = PutF(array, o, num5);
			o = PutF(array, o, num6);
			o = PutF(array, o, num7);
			o = PutF(array, o, num8);
			o = PutF(array, o, num9);
			o = PutF(array, o, num10);
			o = PutF(array, o, num11);
			o = PutF(array, o, num12);
			o = PutF(array, o, num13);
			o = PutU16(array, o, 0);
		}
		return array;
	}

	public static byte[] Ply(G3 mesh, string name)
	{
		int num = mesh.P.Count / 3;
		int num2 = mesh.I.Count / 3;
		StringBuilder stringBuilder = new StringBuilder(512 + num * 26 + num2 * 24);
		stringBuilder.Append("ply\nformat ascii 1.0\n");
		stringBuilder.Append("comment MeshCo3D ").Append(name ?? "modelo").Append('\n');
		stringBuilder.Append("element vertex ").Append(num).Append('\n');
		stringBuilder.Append("property float x\nproperty float y\nproperty float z\n");
		stringBuilder.Append("element face ").Append(num2).Append('\n');
		stringBuilder.Append("property list uchar int vertex_indices\n");
		stringBuilder.Append("end_header\n");
		for (int i = 0; i + 2 < mesh.P.Count; i += 3)
		{
			stringBuilder.Append(N(mesh.P[i])).Append(' ').Append(N(mesh.P[i + 1]))
				.Append(' ')
				.Append(N(mesh.P[i + 2]))
				.Append('\n');
		}
		for (int j = 0; j + 2 < mesh.I.Count; j += 3)
		{
			stringBuilder.Append("3 ").Append(mesh.I[j]).Append(' ')
				.Append(mesh.I[j + 1])
				.Append(' ')
				.Append(mesh.I[j + 2])
				.Append('\n');
		}
		return Encoding.UTF8.GetBytes(stringBuilder.ToString());
	}

	private static string N(float v)
	{
		return v.ToString("0.######", CultureInfo.InvariantCulture);
	}

	private static int PutF(byte[] b, int o, float v)
	{
		byte[] bytes = BitConverter.GetBytes(v);
		b[o] = bytes[0];
		b[o + 1] = bytes[1];
		b[o + 2] = bytes[2];
		b[o + 3] = bytes[3];
		return o + 4;
	}

	private static int PutU16(byte[] b, int o, ushort v)
	{
		b[o] = (byte)(v & 0xFF);
		b[o + 1] = (byte)((v >> 8) & 0xFF);
		return o + 2;
	}

	private static void PutU32(byte[] b, int o, uint v)
	{
		b[o] = (byte)(v & 0xFF);
		b[o + 1] = (byte)((v >> 8) & 0xFF);
		b[o + 2] = (byte)((v >> 16) & 0xFF);
		b[o + 3] = (byte)((v >> 24) & 0xFF);
	}
}
