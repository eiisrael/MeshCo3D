using System;
using System.Collections.Generic;
using System.Globalization;

namespace MeshCo3D;

internal static class RigFit
{
	private const int Bands = 96;

	private const int LegBins = 256;

	public static List<RigBone> Build(G3 mesh, string prefix, out string detail)
	{
		Shape s;
		return Build(mesh, prefix, out detail, out s);
	}

	public static List<RigBone> Build(G3 mesh, string prefix, out string detail, out Shape s)
	{
		string kind;
		return BuildAuto(mesh, prefix, out detail, out s, out kind);
	}

	public static GeoKind Classify(G3 mesh, Shape s)
	{
		mesh.Bounds(out var min, out var max);
		float num = Math.Max(max[0] - min[0], 0.0001f);
		float num2 = Math.Max(max[1] - min[1], 0.0001f);
		float num3 = Math.Max(max[2] - min[2], 0.0001f);
		float num4 = SliceWidth(mesh, min[1] + num2 * 0.93f);
		float num5 = 0f;
		for (int i = 4; i <= 7; i++)
		{
			float yc = min[1] + num2 * (0.45f + 0.05f * (float)i);
			float num6 = SliceWidth(mesh, yc);
			if (num6 > num5)
			{
				num5 = num6;
			}
		}
		bool flag = num5 > num * 0.2f && num4 < num5 * 0.72f;
		float num7 = SliceWidth(mesh, min[1] + num2 * 0.35f);
		float num8 = SliceWidth(mesh, min[1] + num2 * 0.72f);
		bool flag2 = num7 > 0.0001f && num8 > num7 * 1.15f;
		float num9 = Math.Max(num, Math.Max(num2, num3));
		float num10 = Math.Min(num, Math.Min(num2, num3));
		int num11 = ((num3 >= num) ? 2 : 0);
		float num12 = ((num11 == 2) ? num3 : num);
		float num13 = ((num11 == 2) ? num : num3);
		Quad quad = null;
		bool flag3 = false;
		if (num12 >= 1.1f * num2 && num13 <= 0.8f * num2)
		{
			quad = Analyze(mesh, num11, (num11 == 2) ? min[2] : min[0], (num11 == 2) ? max[2] : max[0], num2, min[1]);
			flag3 = quad.Belly >= 0.18f * num2 && quad.Groups >= 2 && quad.Groups <= 4;
		}
		GeoKind geoKind = new GeoKind();
		string text = F(num) + " x " + F(num2) + " x " + F(num3);
		Log.W("classe: dims=" + num.ToString("0.####", CultureInfo.InvariantCulture) + "x" + num2.ToString("0.####", CultureInfo.InvariantCulture) + "x" + num3.ToString("0.####", CultureInfo.InvariantCulture) + " topW=" + F(num4) + " chest=" + F(num5) + " bracosAbertos=" + s.ArmsOut + " cabecaEstreita=" + flag + " ombro=" + F(num8) + " cintura=" + F(num7));
		if ((s.ArmsOut || (flag && flag2 && num2 >= 1.4f * num3)) && num2 >= 1.05f * num3 && num2 >= 0.55f * num)
		{
			geoKind.Kind = "humanoide";
			geoKind.Detail = "geometria " + text + " · personagem " + (s.ArmsOut ? "em T-pose" : "em pé");
		}
		else if (flag3)
		{
			geoKind.Kind = "quadrupede";
			geoKind.Body = quad;
			geoKind.Detail = "geometria " + text + " · quadrúpede (cavalo, cão, gato…): coluna, pescoço, cabeça, cauda e 4 patas · barriga a " + Math.Round(quad.Belly / num2 * 100f) + "% da altura";
		}
		else if (num9 / num10 >= 2.2f)
		{
			geoKind.Kind = "cadeia";
			geoKind.Detail = "geometria " + text + " · peça alongada: cadeia de 3 ossos no eixo mais comprido";
		}
		else
		{
			geoKind.Kind = "objeto";
			geoKind.Detail = "geometria " + text + " · peça compacta: rig rígido de 1 osso raiz";
		}
		return geoKind;
	}

	private static List<float> CollectXs(G3 mesh, float yc)
	{
		List<float> list = new List<float>();
		List<int> i = mesh.I;
		for (int j = 0; j + 2 < i.Count; j += 3)
		{
			int num = i[j] * 3;
			int num2 = i[j + 1] * 3;
			int num3 = i[j + 2] * 3;
			if (num + 2 < mesh.P.Count && num2 + 2 < mesh.P.Count && num3 + 2 < mesh.P.Count)
			{
				CrossX(mesh, num, num2, yc, list);
				CrossX(mesh, num2, num3, yc, list);
				CrossX(mesh, num3, num, yc, list);
			}
		}
		return list;
	}

	private static void CrossX(G3 mesh, int i, int j, float yc, List<float> xs)
	{
		float num = mesh.P[i + 1];
		float num2 = mesh.P[j + 1];
		if (!((num - yc) * (num2 - yc) > 0f) && num != num2)
		{
			float num3 = (yc - num) / (num2 - num);
			if (!(num3 < 0f) && !(num3 > 1f))
			{
				xs.Add(mesh.P[i] + (mesh.P[j] - mesh.P[i]) * num3);
			}
		}
	}

	private static float SliceWidth(G3 mesh, float yc)
	{
		List<float> list = CollectXs(mesh, yc);
		if (list.Count == 0)
		{
			return 0f;
		}
		float num = list[0];
		float num2 = list[0];
		for (int i = 1; i < list.Count; i++)
		{
			if (list[i] < num)
			{
				num = list[i];
			}
			if (list[i] > num2)
			{
				num2 = list[i];
			}
		}
		return num2 - num;
	}

	private static string F(float v)
	{
		return v.ToString("0.0", CultureInfo.InvariantCulture);
	}

	private static void CrossCenter(G3 mesh, int i, int j, int axis, float center, Quad q)
	{
		float num = mesh.P[i + axis];
		float num2 = mesh.P[j + axis];
		if (num == num2 || (num - center) * (num2 - center) > 0f)
		{
			return;
		}
		float num3 = (center - num) / (num2 - num);
		if (!(num3 < 0f) && !(num3 > 1f))
		{
			float num4 = mesh.P[i + 1] + (mesh.P[j + 1] - mesh.P[i + 1]) * num3;
			if (num4 < q.Belly)
			{
				q.Belly = num4;
			}
			if (num4 > q.TopCenter)
			{
				q.TopCenter = num4;
			}
		}
	}

	private static Quad Analyze(G3 mesh, int axis, float minA, float maxA, float h, float minY)
	{
		Quad quad = new Quad();
		float num = Math.Max(maxA - minA, 0.0001f);
		float center = (minA + maxA) * 0.5f;
		int num2 = ((axis != 2) ? 2 : 0);
		int num3 = mesh.P.Count / 3;
		float num4 = 0f;
		int num5 = 0;
		float[] array = new float[256];
		int[] array2 = new int[256];
		float num6 = 255f / num;
		for (int i = 0; i < num3; i++)
		{
			float num7 = mesh.P[i * 3 + 1];
			float num8 = mesh.P[i * 3 + axis];
			if (num7 - minY <= 0.1f * h)
			{
				int num9 = (int)((num8 - minA) * num6);
				if (num9 < 0)
				{
					num9 = 0;
				}
				else if (num9 >= 256)
				{
					num9 = 255;
				}
				array[num9] += num8;
				array2[num9]++;
				num4 += Math.Abs(mesh.P[i * 3 + num2]);
				num5++;
			}
			if (num8 > minA + 0.72f * num && num7 > quad.TopFront)
			{
				quad.TopFront = num7;
			}
			if (num8 < minA + 0.28f * num && num7 > quad.TopBack)
			{
				quad.TopBack = num7;
			}
		}
		for (int j = 0; j + 2 < mesh.I.Count; j += 3)
		{
			int num10 = mesh.I[j] * 3;
			int num11 = mesh.I[j + 1] * 3;
			int num12 = mesh.I[j + 2] * 3;
			if (num10 + 2 < mesh.P.Count && num11 + 2 < mesh.P.Count && num12 + 2 < mesh.P.Count)
			{
				CrossCenter(mesh, num10, num11, axis, center, quad);
				CrossCenter(mesh, num11, num12, axis, center, quad);
				CrossCenter(mesh, num12, num10, axis, center, quad);
			}
		}
		int num13 = Math.Max(1, (int)Math.Round(20.399999544024467));
		int k = 0;
		while (k < 256)
		{
			if (array2[k] == 0)
			{
				k++;
				continue;
			}
			int num14 = k;
			float num15 = 0f;
			int num16 = 0;
			for (; k < 256 && k - num14 <= num13; k++)
			{
				if (array2[k] > 0)
				{
					num15 += array[k];
					num16 += array2[k];
					num14 = k;
				}
			}
			if (num16 >= 4)
			{
				if (quad.Groups < 4)
				{
					quad.At[quad.Groups] = num15 / (float)num16;
				}
				quad.Groups++;
			}
		}
		quad.CrossHalf = ((num5 > 0) ? (num4 / (float)num5) : 0f);
		if (quad.Belly == float.MaxValue)
		{
			quad.Belly = minY;
		}
		if (quad.TopCenter == float.MinValue)
		{
			quad.TopCenter = minY + h;
		}
		quad.FrontSign = ((quad.TopFront >= quad.TopBack) ? 1f : (-1f));
		return quad;
	}

	public static List<RigBone> BuildQuadruped(G3 mesh, string prefix)
	{
		return BuildQuadruped(mesh, prefix, null);
	}

	private static List<RigBone> BuildQuadruped(G3 mesh, string prefix, Quad measured)
	{
		mesh.Bounds(out var min, out var max);
		float num = Math.Max(max[0] - min[0], 0.0001f);
		float num2 = Math.Max(max[1] - min[1], 0.0001f);
		float num3 = Math.Max(max[2] - min[2], 0.0001f);
		int num4 = ((num3 >= num) ? 2 : 0);
		float num5 = ((num4 == 2) ? num3 : num);
		float num6 = ((num4 == 2) ? num : num3);
		float num7 = ((num4 == 2) ? min[2] : min[0]);
		float num8 = ((num4 == 2) ? max[2] : max[0]);
		float num9 = (num7 + num8) * 0.5f;
		Quad quad = measured ?? Analyze(mesh, num4, num7, num8, num2, min[1]);
		float frontSign = quad.FrontSign;
		float val = (quad.Belly + quad.TopCenter) * 0.5f;
		val = Math.Min(Math.Max(val, 0.32f * num2), 0.82f * num2);
		float val2 = Math.Max((frontSign > 0f) ? quad.TopFront : quad.TopBack, val + 0.12f * num2);
		val2 = Math.Min(val2, num2);
		float num10 = val2 - 0.06f * num2;
		float y = val + (num10 - val) * 0.55f;
		float val3 = ((quad.CrossHalf > 0.001f) ? quad.CrossHalf : (0.3f * num6));
		val3 = Math.Min(Math.Max(val3, 0.06f * num6), 0.45f * num6);
		float val4 = 0.3f * num5;
		float val5 = -0.3f * num5;
		if (quad.Groups >= 2)
		{
			float num11 = quad.At[0] - num9;
			float num12 = quad.At[Math.Min(quad.Groups, 4) - 1] - num9;
			val4 = ((frontSign > 0f) ? num12 : num11);
			val5 = ((frontSign > 0f) ? num11 : num12);
		}
		float num13 = 0.46f * num5;
		val4 = Math.Min(Math.Max(val4, 0f - num13), num13);
		val5 = Math.Min(Math.Max(val5, 0f - num13), num13);
		if (Math.Abs(val4 - val5) < 0.15f * num5)
		{
			val4 = 0.3f * num5;
			val5 = -0.3f * num5;
		}
		List<RigBone> list = new List<RigBone>();
		int parent = AddAxis(list, num4, prefix + "Hips", -1, (0f - frontSign) * 0.3f * num5, val, 0f);
		int parent2 = AddAxis(list, num4, prefix + "Spine", parent, (0f - frontSign) * 0.18f * num5, val + 0.02f * num2, 0f);
		int parent3 = AddAxis(list, num4, prefix + "Spine1", parent2, (0f - frontSign) * 0.05f * num5, val + 0.04f * num2, 0f);
		int parent4 = AddAxis(list, num4, prefix + "Chest", parent3, frontSign * 0.12f * num5, val + 0.05f * num2, 0f);
		int parent5 = AddAxis(list, num4, prefix + "Neck", parent4, frontSign * 0.26f * num5, y, 0f);
		int parent6 = AddAxis(list, num4, prefix + "Head", parent5, frontSign * 0.38f * num5, num10, 0f);
		AddAxis(list, num4, prefix + "HeadTop_End", parent6, frontSign * 0.44f * num5, val2, 0f);
		int parent7 = AddAxis(list, num4, prefix + "Tail", parent, (0f - frontSign) * 0.4f * num5, val - 0.03f * num2, 0f);
		AddAxis(list, num4, prefix + "Tail1", parent7, (0f - frontSign) * 0.48f * num5, val - 0.1f * num2, 0f);
		QuadLeg(list, num4, prefix, "LeftFront", parent4, 1f, val4 + frontSign * 0.02f * num5, val - 0.04f * num2, num2, num5, frontSign, val3);
		QuadLeg(list, num4, prefix, "RightFront", parent4, -1f, val4 + frontSign * 0.02f * num5, val - 0.04f * num2, num2, num5, frontSign, val3);
		QuadLeg(list, num4, prefix, "LeftBack", parent, 1f, val5 - frontSign * 0.02f * num5, val - 0.06f * num2, num2, num5, frontSign, val3);
		QuadLeg(list, num4, prefix, "RightBack", parent, -1f, val5 - frontSign * 0.02f * num5, val - 0.06f * num2, num2, num5, frontSign, val3);
		return list;
	}

	private static void QuadLeg(List<RigBone> b, int axis, string prefix, string name, int parent, float side, float along, float jointY, float h, float len, float front, float crossX)
	{
		int parent2 = AddAxis(b, axis, prefix + name + "UpLeg", parent, along, jointY, side * crossX);
		float y = Math.Max(0.1f * h, jointY * 0.48f);
		int parent3 = AddAxis(b, axis, prefix + name + "Leg", parent2, along, y, side * crossX);
		int parent4 = AddAxis(b, axis, prefix + name + "Foot", parent3, along, 0.08f * h, side * crossX);
		AddAxis(b, axis, prefix + name + "ToeBase", parent4, along + front * 0.04f * len, 0.02f * h, side * crossX);
	}

	private static int AddAxis(List<RigBone> b, int axis, string name, int parent, float along, float y, float cross)
	{
		RigBone rigBone = new RigBone();
		rigBone.Name = name;
		rigBone.Parent = parent;
		if (axis == 2)
		{
			rigBone.X = cross;
			rigBone.Y = y;
			rigBone.Z = along;
		}
		else
		{
			rigBone.X = along;
			rigBone.Y = y;
			rigBone.Z = cross;
		}
		b.Add(rigBone);
		return b.Count - 1;
	}

	private static List<RigBone> Simple(G3 mesh, string kind)
	{
		mesh.Bounds(out var min, out var max);
		float num = max[0] - min[0];
		float num2 = max[1] - min[1];
		float num3 = max[2] - min[2];
		List<RigBone> list = new List<RigBone>();
		if (kind == "objeto")
		{
			Add(list, "Root", -1, 0f, 0f, 0f);
			return list;
		}
		if (num2 >= num && num2 >= num3)
		{
			Add(list, "Root", -1, 0f, 0f, 0f);
			int parent = Add(list, "Spine", 0, 0f, num2 * 0.5f, 0f);
			Add(list, "Top", parent, 0f, num2, 0f);
		}
		else if (num >= num3)
		{
			int parent2 = Add(list, "Root", -1, (0f - num) * 0.45f, num2 * 0.5f, 0f);
			int parent3 = Add(list, "Mid", parent2, 0f, num2 * 0.5f, 0f);
			Add(list, "Tip", parent3, num * 0.45f, num2 * 0.5f, 0f);
		}
		else
		{
			int parent4 = Add(list, "Root", -1, 0f, num2 * 0.5f, (0f - num3) * 0.45f);
			int parent5 = Add(list, "Mid", parent4, 0f, num2 * 0.5f, 0f);
			Add(list, "Tip", parent5, 0f, num2 * 0.5f, num3 * 0.45f);
		}
		return list;
	}

	public static List<RigBone> BuildAuto(G3 mesh, out string detail, out Shape s, out string kind)
	{
		s = Measure(mesh);
		GeoKind geoKind = Classify(mesh, s);
		kind = geoKind.Kind;
		return BuildAutoFrom(mesh, (kind == "humanoide") ? "mixamorig:" : "", geoKind, s, out detail);
	}

	public static List<RigBone> BuildAuto(G3 mesh, string prefix, out string detail, out Shape s, out string kind)
	{
		s = Measure(mesh);
		GeoKind geoKind = Classify(mesh, s);
		kind = geoKind.Kind;
		return BuildAutoFrom(mesh, prefix, geoKind, s, out detail);
	}

	private static List<RigBone> BuildAutoFrom(G3 mesh, string prefix, GeoKind geo, Shape s, out string detail)
	{
		if (geo.Kind == "quadrupede")
		{
			detail = geo.Detail;
			return BuildQuadruped(mesh, "", geo.Body);
		}
		if (geo.Kind != "humanoide")
		{
			detail = geo.Detail + " · " + s.Describe();
			return Simple(mesh, geo.Kind);
		}
		List<RigBone> result = BuildHumanoidOf(mesh, prefix, s, out var detail2);
		detail = geo.Detail + " · " + detail2;
		return result;
	}

	public static List<RigBone> BuildHumanoid(G3 mesh, string prefix, out string detail, out Shape s)
	{
		s = Measure(mesh);
		return BuildHumanoidOf(mesh, prefix, s, out detail);
	}

	private static List<RigBone> BuildHumanoidOf(G3 mesh, string prefix, Shape s, out string detail)
	{
		detail = "esqueleto humanoide (T-pose) · " + s.Describe();
		if (!s.Valid)
		{
			return Rig.Humanoid(s.Height, 0f, prefix.Length > 0);
		}
		List<RigBone> list = new List<RigBone>();
		float height = s.Height;
		int num = Add(list, prefix + "Hips", -1, 0f, s.HipsY * height, 0f);
		float num2 = s.NeckY * height - s.HipsY * height;
		if (num2 < 0.1f * height)
		{
			num2 = 0.3f * height;
		}
		int parent = Add(list, prefix + "Spine", num, 0f, s.HipsY * height + num2 * 0.22f, 0f);
		int parent2 = Add(list, prefix + "Spine1", parent, 0f, s.HipsY * height + num2 * 0.5f, 0f);
		int num3 = Add(list, prefix + "Spine2", parent2, 0f, s.HipsY * height + num2 * 0.78f, 0f);
		int parent3 = Add(list, prefix + "Neck", num3, 0f, s.NeckY * height, 0f);
		int parent4 = Add(list, prefix + "Head", parent3, 0f, s.HeadY * height, 0f);
		Add(list, prefix + "HeadTop_End", parent4, 0f, s.HeadTopY * height, 0f);
		Side(list, prefix, "Left", 1f, num3, num, s);
		Side(list, prefix, "Right", -1f, num3, num, s);
		return list;
	}

	private static void Side(List<RigBone> b, string p, string side, float dir, int spine2, int hips, Shape s)
	{
		float height = s.Height;
		float y = s.ArmY * height;
		int parent = Add(b, p + side + "Shoulder", spine2, dir * s.ShoulderX * height, y, 0f);
		int parent2 = Add(b, p + side + "Arm", parent, dir * s.ArmX * height, y, 0f);
		float num = s.ArmX + (s.HandX - s.ArmX) * 0.55f;
		int parent3 = Add(b, p + side + "ForeArm", parent2, dir * num * height, y, 0f);
		Add(b, p + side + "Hand", parent3, dir * s.HandX * height, y, 0f);
		float x = dir * s.LegX * height;
		int parent4 = Add(b, p + side + "UpLeg", hips, x, s.HipsY * height - 0.02f * height, 0f);
		int parent5 = Add(b, p + side + "Leg", parent4, x, s.KneeY * height, 0f);
		int parent6 = Add(b, p + side + "Foot", parent5, x, s.AnkleY * height, 0f);
		Add(b, p + side + "ToeBase", parent6, x, Math.Max(s.AnkleY * 0.35f, 0.012f) * height, s.ToeZ * height);
	}

	private static int Add(List<RigBone> list, string name, int parent, float x, float y, float z)
	{
		RigBone rigBone = new RigBone();
		rigBone.Name = name;
		rigBone.Parent = parent;
		rigBone.X = x;
		rigBone.Y = y;
		rigBone.Z = z;
		list.Add(rigBone);
		return list.Count - 1;
	}

	public static Shape Measure(G3 mesh)
	{
		Shape shape = new Shape();
		int num = mesh.P.Count / 3;
		if (num < 32)
		{
			shape.Valid = false;
			return shape;
		}
		float num2 = float.MaxValue;
		float num3 = float.MinValue;
		float num4 = float.MaxValue;
		float num5 = float.MinValue;
		for (int i = 0; i < num; i++)
		{
			float num6 = mesh.P[i * 3 + 1];
			float num7 = mesh.P[i * 3 + 2];
			if (num6 < num2)
			{
				num2 = num6;
			}
			if (num6 > num3)
			{
				num3 = num6;
			}
			if (num7 < num4)
			{
				num4 = num7;
			}
			if (num7 > num5)
			{
				num5 = num7;
			}
		}
		float num8 = num3 - num2;
		if (num8 < 0.0001f)
		{
			shape.Valid = false;
			return shape;
		}
		float[] array = new float[96];
		float[] array2 = new float[96];
		float[] array3 = new float[96];
		float[] array4 = new float[96];
		int[] array5 = new int[96];
		float[] array6 = new float[96];
		for (int j = 0; j < 96; j++)
		{
			array[j] = float.MaxValue;
			array2[j] = float.MinValue;
			array3[j] = float.MaxValue;
			array4[j] = float.MinValue;
			array6[j] = float.MaxValue;
		}
		for (int k = 0; k < num; k++)
		{
			float num9 = mesh.P[k * 3];
			float num10 = mesh.P[k * 3 + 1];
			float num11 = mesh.P[k * 3 + 2];
			int num12 = (int)((num10 - num2) / num8 * 95f);
			if (num12 < 0)
			{
				num12 = 0;
			}
			else if (num12 >= 96)
			{
				num12 = 95;
			}
			if (num9 < array[num12])
			{
				array[num12] = num9;
			}
			if (num9 > array2[num12])
			{
				array2[num12] = num9;
			}
			if (num11 < array3[num12])
			{
				array3[num12] = num11;
			}
			if (num11 > array4[num12])
			{
				array4[num12] = num11;
			}
			float num13 = ((num9 < 0f) ? (0f - num9) : num9);
			if (num13 < array6[num12])
			{
				array6[num12] = num13;
			}
			array5[num12]++;
		}
		float[] array7 = new float[96];
		for (int l = 0; l < 96; l++)
		{
			array7[l] = ((array5[l] == 0) ? 0f : (Math.Max(0f - array[l], array2[l]) / num8));
		}
		float num14 = 0f;
		for (int m = 0; m < 96; m++)
		{
			float num15 = ((float)m + 0.5f) / 96f;
			if (!(num15 < 0.42f) && !(num15 > 0.64f) && array7[m] > num14)
			{
				num14 = array7[m];
			}
		}
		if (num14 <= 0.01f)
		{
			shape.Valid = false;
			return shape;
		}
		shape.TorsoHalf = num14;
		float num16 = 0f;
		int num17 = -1;
		for (int n = 0; n < 96; n++)
		{
			float num18 = ((float)n + 0.5f) / 96f;
			if (!(num18 < 0.6f) && !(num18 > 0.96f) && array7[n] > num16)
			{
				num16 = array7[n];
				num17 = n;
			}
		}
		shape.ArmsOut = num17 >= 0 && num16 > num14 * 1.3f;
		if (shape.ArmsOut)
		{
			shape.ArmY = ((float)num17 + 0.5f) / 96f;
			shape.HandX = num16 * 0.96f;
			shape.ArmX = num14 * 1.02f;
			shape.ShoulderX = num14 * 0.52f;
		}
		else
		{
			shape.ArmY = 0.85f;
			shape.HandX = 0.55f;
			shape.ArmX = 0.16f;
			shape.ShoulderX = 0.055f;
		}
		float num19 = 0f;
		float num20 = 0.015f * num8;
		for (int num21 = 0; num21 < num; num21++)
		{
			float value = mesh.P[num21 * 3];
			float num22 = mesh.P[num21 * 3 + 1] - num2;
			if (!(num22 < 0.25f * num8) && !(num22 > 0.72f * num8) && !(Math.Abs(value) > num20))
			{
				float num23 = num22 / num8;
				if (num19 <= 0f || num23 < num19)
				{
					num19 = num23;
				}
			}
		}
		if (num19 <= 0f)
		{
			num19 = 0.48f;
		}
		float val = num19 + 0.03f;
		float num24 = 0.1f * num14;
		float num25 = 0f;
		float num26 = 0f;
		int num27 = 0;
		int num28 = 0;
		for (int num29 = 0; num29 < num; num29++)
		{
			float num30 = (mesh.P[num29 * 3 + 1] - num2) / num8;
			if (!(num30 < 0.08f) && !(num30 > 0.22f))
			{
				float num31 = mesh.P[num29 * 3];
				if (num31 < (0f - num24) * num8 * 0.5f)
				{
					num25 += 0f - num31;
					num27++;
				}
				else if (num31 > num24 * num8 * 0.5f)
				{
					num26 += num31;
					num28++;
				}
			}
		}
		float num32 = 0f;
		if (num27 > 0)
		{
			num32 += num25 / (float)num27 / num8;
		}
		if (num28 > 0)
		{
			num32 += num26 / (float)num28 / num8;
		}
		if (num27 > 0 && num28 > 0)
		{
			num32 *= 0.5f;
		}
		shape.LegX = ((num32 > 0.005f) ? Math.Min(num32, num14) : 0.09f);
		float num33 = 0f;
		float num34 = float.MaxValue;
		for (int num35 = 0; num35 < 96; num35++)
		{
			float num36 = ((float)num35 + 0.5f) / 96f;
			if (!(num36 < 0.03f) && !(num36 > 0.18f) && array5[num35] >= 8 && !(array7[num35] <= 0f) && array7[num35] < num34)
			{
				num34 = array7[num35];
				num33 = num36;
			}
		}
		if (num33 <= 0f)
		{
			num33 = 0.05f;
		}
		if (num33 > 0.14f)
		{
			num33 = 0.14f;
		}
		float val2 = (shape.ArmsOut ? (shape.ArmY * 0.64f) : 0f);
		float val3 = Math.Max(val, val2);
		val3 = Math.Min(Math.Max(val3, 0.42f), 0.6f);
		float num37 = num33 + (val3 - num33) * 0.45f;
		if (num37 > val3 - 0.05f)
		{
			num37 = val3 - 0.05f;
		}
		shape.AnkleY = num33;
		shape.KneeY = num37;
		shape.HipsY = val3;
		float num38 = ((Math.Abs(num5) >= Math.Abs(num4)) ? num5 : num4);
		shape.ToeZ = num38 / num8 * 0.55f;
		float num39 = 0.86f;
		float num40 = float.MaxValue;
		for (int num41 = 0; num41 < 96; num41++)
		{
			if (array5[num41] != 0)
			{
				float num42 = ((float)num41 + 0.5f) / 96f;
				if (!(num42 < 0.7f) && !(num42 > 0.95f) && !(array7[num41] <= 0f) && array7[num41] < num40)
				{
					num40 = array7[num41];
					num39 = num42;
				}
			}
		}
		shape.NeckY = num39;
		shape.HeadY = Math.Min(num39 + 0.05f, 0.97f);
		shape.HeadTopY = 1f;
		shape.Height = num8;
		if (shape.HipsY < 0.3f || shape.HipsY > 0.75f)
		{
			shape.HipsY = 0.55f;
		}
		if (shape.KneeY >= shape.HipsY || shape.KneeY <= shape.AnkleY)
		{
			shape.KneeY = shape.AnkleY + (shape.HipsY - shape.AnkleY) * 0.52f;
		}
		if (shape.NeckY <= shape.HipsY)
		{
			shape.NeckY = shape.HipsY + 0.25f;
		}
		shape.Valid = true;
		return shape;
	}
}
