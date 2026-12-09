using System;
using System.Collections.Generic;

namespace MeshCo3D;

internal static class Decimate
{
	public static G3 ToTriangles(G3 mesh, int maxTriangles)
	{
		if (mesh == null || maxTriangles <= 0 || mesh.Triangles <= maxTriangles)
		{
			return mesh;
		}
		mesh.Bounds(out var min, out var max);
		float num = Math.Max(max[0] - min[0], Math.Max(max[1] - min[1], max[2] - min[2]));
		if (num <= 1E-06f)
		{
			return mesh;
		}
		int num2 = (int)Math.Sqrt((double)maxTriangles / 2.0);
		if (num2 < 4)
		{
			num2 = 4;
		}
		if (num2 > 2048)
		{
			num2 = 2048;
		}
		int num3 = 4;
		int num4 = 2049;
		G3 g = null;
		for (int i = 0; i < 7; i++)
		{
			if (num3 >= num4)
			{
				break;
			}
			G3 g2 = Weld(mesh, min, num, num2);
			int triangles = g2.Triangles;
			if (triangles <= maxTriangles)
			{
				g = g2;
				num3 = num2 + 1;
				if (triangles * 100 >= maxTriangles * 97)
				{
					break;
				}
			}
			else
			{
				num4 = num2;
			}
			int num5 = ((triangles <= maxTriangles) ? ((int)Math.Ceiling((double)num2 * Math.Sqrt((double)maxTriangles / (double)triangles))) : ((int)((double)num2 * Math.Sqrt((double)maxTriangles / (double)triangles) * 0.97)));
			if (num5 < num3)
			{
				num5 = num3;
			}
			if (num5 >= num4)
			{
				num5 = num3 + (num4 - num3) / 2;
			}
			if (num5 < num3 || num5 >= num4 || num5 == num2)
			{
				break;
			}
			num2 = num5;
		}
		G3 g3 = g ?? Weld(mesh, min, num, 4);
		g3.Tex = mesh.Tex;
		g3.TexName = mesh.TexName;
		return g3;
	}

	private static G3 Weld(G3 mesh, float[] min, float size, int res)
	{
		G3 g = new G3();
		int num = mesh.P.Count / 3;
		bool flag = mesh.T.Count == num * 2;
		bool flag2 = mesh.N.Count == num * 3;
		int[] array = new int[num];
		List<int> list = new List<int>(num);
		Dictionary<long, int> dictionary = new Dictionary<long, int>(num);
		for (int i = 0; i < num; i++)
		{
			long key = ((long)Cell(mesh.P[i * 3], min[0], size, res) * (long)(res + 1) + Cell(mesh.P[i * 3 + 1], min[1], size, res)) * (res + 1) + Cell(mesh.P[i * 3 + 2], min[2], size, res);
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = list.Count);
				list.Add(0);
				g.P.Add(0f);
				g.P.Add(0f);
				g.P.Add(0f);
				g.N.Add(0f);
				g.N.Add(0f);
				g.N.Add(0f);
				if (flag)
				{
					g.T.Add(0f);
					g.T.Add(0f);
				}
			}
			array[i] = value;
			list[value]++;
			g.P[value * 3] += mesh.P[i * 3];
			g.P[value * 3 + 1] += mesh.P[i * 3 + 1];
			g.P[value * 3 + 2] += mesh.P[i * 3 + 2];
			if (flag2)
			{
				g.N[value * 3] += mesh.N[i * 3];
				g.N[value * 3 + 1] += mesh.N[i * 3 + 1];
				g.N[value * 3 + 2] += mesh.N[i * 3 + 2];
			}
			if (flag)
			{
				g.T[value * 2] += mesh.T[i * 2];
				g.T[value * 2 + 1] += mesh.T[i * 2 + 1];
			}
		}
		for (int j = 0; j < list.Count; j++)
		{
			float num2 = Math.Max(1, list[j]);
			g.P[j * 3] /= num2;
			g.P[j * 3 + 1] /= num2;
			g.P[j * 3 + 2] /= num2;
			if (flag)
			{
				g.T[j * 2] /= num2;
				g.T[j * 2 + 1] /= num2;
			}
			float num3 = g.N[j * 3];
			float num4 = g.N[j * 3 + 1];
			float num5 = g.N[j * 3 + 2];
			float num6 = (float)Math.Sqrt(num3 * num3 + num4 * num4 + num5 * num5);
			if (num6 < 1E-06f)
			{
				num3 = 0f;
				num4 = 1f;
				num5 = 0f;
				num6 = 1f;
			}
			g.N[j * 3] = num3 / num6;
			g.N[j * 3 + 1] = num4 / num6;
			g.N[j * 3 + 2] = num5 / num6;
		}
		bool flag3 = list.Count < 2097152;
		HashSet<long> hashSet = (flag3 ? new HashSet<long>() : null);
		for (int k = 0; k + 2 < mesh.I.Count; k += 3)
		{
			int num7 = array[mesh.I[k]];
			int num8 = array[mesh.I[k + 1]];
			int num9 = array[mesh.I[k + 2]];
			if (num7 != num8 && num8 != num9 && num7 != num9 && (!flag3 || hashSet.Add(FaceKey(num7, num8, num9))))
			{
				g.I.Add(num7);
				g.I.Add(num8);
				g.I.Add(num9);
			}
		}
		return g;
	}

	private static int Cell(float value, float min, float size, int res)
	{
		int num = (int)((value - min) / size * (float)res);
		if (num < 0)
		{
			return 0;
		}
		if (num <= res)
		{
			return num;
		}
		return res;
	}

	private static long FaceKey(int a, int b, int c)
	{
		if (a > b)
		{
			int num = a;
			a = b;
			b = num;
		}
		if (b > c)
		{
			int num2 = b;
			b = c;
			c = num2;
		}
		if (a > b)
		{
			int num3 = a;
			a = b;
			b = num3;
		}
		return (long)(((ulong)(uint)a << 42) | ((ulong)(uint)b << 21) | (uint)c);
	}
}
