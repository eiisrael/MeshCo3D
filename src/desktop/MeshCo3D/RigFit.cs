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
		int footClusters = 0;
		if (num12 >= 0.3f * num2 && num13 <= 1.2f * num2)
		{
			quad = Analyze(mesh, num11, (num11 == 2) ? min[2] : min[0], (num11 == 2) ? max[2] : max[0], num2, min[1]);
			footClusters = CountFootClusters(mesh, min[1], num2);
			bool bodyProfile = quad.Belly >= min[1] + 0.18f * num2 &&
				quad.Groups >= 2 && quad.Groups <= 4;
			flag3 = bodyProfile && footClusters >= 3;
		}
		GeoKind geoKind = new GeoKind();
		string text = F(num) + " x " + F(num2) + " x " + F(num3);
		Log.W("classe: dims=" + num.ToString("0.####", CultureInfo.InvariantCulture) + "x" + num2.ToString("0.####", CultureInfo.InvariantCulture) + "x" + num3.ToString("0.####", CultureInfo.InvariantCulture) + " topW=" + F(num4) + " chest=" + F(num5) + " bracosAbertos=" + s.ArmsOut + " cabecaEstreita=" + flag + " patasBaixas=" + footClusters + " ombro=" + F(num8) + " cintura=" + F(num7));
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

	// Detects the four separated foot/ankle regions in a low horizontal
	// slice. This is intentionally geometric: two clusters indicate a biped,
	// while three or four robust clusters support a quadruped classification.
	private static int CountFootClusters(G3 mesh, float minY, float height)
	{
		const int gridSize = 24;
		if (mesh == null || mesh.P == null || mesh.P.Count < 3 || height <= 0.0001f)
		{
			return 0;
		}

		mesh.Bounds(out var min, out var max);
		float widthX = Math.Max(max[0] - min[0], 0.0001f);
		float widthZ = Math.Max(max[2] - min[2], 0.0001f);
		float cutoffY = minY + height * 0.14f;
		int[] occupiedCounts = new int[gridSize * gridSize];
		int pointCount = 0;

		for (int i = 0; i + 2 < mesh.P.Count; i += 3)
		{
			float y = mesh.P[i + 1];
			if (y > cutoffY)
			{
				continue;
			}

			int x = (int)((mesh.P[i] - min[0]) / widthX * (gridSize - 1));
			int z = (int)((mesh.P[i + 2] - min[2]) / widthZ * (gridSize - 1));
			x = Math.Min(Math.Max(x, 0), gridSize - 1);
			z = Math.Min(Math.Max(z, 0), gridSize - 1);
			occupiedCounts[z * gridSize + x]++;
			pointCount++;
		}

		if (pointCount < 24)
		{
			return 0;
		}

		bool[] expanded = new bool[gridSize * gridSize];
		bool[] visited = new bool[gridSize * gridSize];
		for (int z = 0; z < gridSize; z++)
		{
			for (int x = 0; x < gridSize; x++)
			{
				if (occupiedCounts[z * gridSize + x] == 0)
				{
					continue;
				}
				for (int dz = -1; dz <= 1; dz++)
				{
					for (int dx = -1; dx <= 1; dx++)
					{
						int nx = x + dx;
						int nz = z + dz;
						if (nx >= 0 && nx < gridSize && nz >= 0 && nz < gridSize)
						{
							expanded[nz * gridSize + nx] = true;
						}
					}
				}
			}
		}

		int minimumSupport = Math.Max(4, (int)Math.Ceiling(pointCount * 0.025f));
		int clusters = 0;
		Queue<int> queue = new Queue<int>();

		for (int seed = 0; seed < expanded.Length; seed++)
		{
			if (!expanded[seed] || visited[seed])
			{
				continue;
			}

			queue.Clear();
			queue.Enqueue(seed);
			visited[seed] = true;
			int support = 0;
			int occupiedCells = 0;

			while (queue.Count > 0)
			{
				int current = queue.Dequeue();
				support += occupiedCounts[current];
				if (occupiedCounts[current] > 0)
				{
					occupiedCells++;
				}

				int cx = current % gridSize;
				int cz = current / gridSize;
				for (int dz = -1; dz <= 1; dz++)
				{
					for (int dx = -1; dx <= 1; dx++)
					{
						int nx = cx + dx;
						int nz = cz + dz;
						if (nx < 0 || nx >= gridSize || nz < 0 || nz >= gridSize)
						{
							continue;
						}
						int next = nz * gridSize + nx;
						if (expanded[next] && !visited[next])
						{
							visited[next] = true;
							queue.Enqueue(next);
						}
					}
				}
			}

			if (occupiedCells >= 3 && support >= minimumSupport)
			{
				clusters++;
			}
		}

		return clusters;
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
		if (!s.Valid)
		{
			detail = "esqueleto humanoide com propor\u00e7\u00f5es seguras | " + s.Describe();
			return Rig.Humanoid(s.Height, 0f, prefix.Length > 0);
		}

		s.LeftArm = EstimateArmPose(mesh, s, 1f);
		s.RightArm = EstimateArmPose(mesh, s, -1f);
		detail = "esqueleto humanoide com pose dos bra\u00e7os ajustada pela malha | " + s.Describe();

		List<RigBone> list = new List<RigBone>();
		float height = s.Height;
		float bodyCenterX = s.CenterX;
		int hips = Add(list, prefix + "Hips", -1, bodyCenterX, s.HipsY * height, 0f);
		float torsoLength = s.NeckY * height - s.HipsY * height;
		if (torsoLength < 0.1f * height)
		{
			torsoLength = 0.3f * height;
		}
		int spine = Add(list, prefix + "Spine", hips, bodyCenterX, s.HipsY * height + torsoLength * 0.22f, 0f);
		int spine1 = Add(list, prefix + "Spine1", spine, bodyCenterX, s.HipsY * height + torsoLength * 0.5f, 0f);
		int chest = Add(list, prefix + "Spine2", spine1, bodyCenterX, s.HipsY * height + torsoLength * 0.78f, 0f);
		int neck = Add(list, prefix + "Neck", chest, bodyCenterX, s.NeckY * height, 0f);
		int head = Add(list, prefix + "Head", neck, bodyCenterX, s.HeadY * height, 0f);
		Add(list, prefix + "HeadTop_End", head, bodyCenterX, s.HeadTopY * height, 0f);

		Side(list, prefix, "Left", 1f, chest, hips, s.LeftArm, s);
		Side(list, prefix, "Right", -1f, chest, hips, s.RightArm, s);
		return list;
	}

	private static void Side(List<RigBone> b, string p, string side, float dir, int spine2, int hips, ArmPose arm, Shape s)
	{
		float height = s.Height;
		if (arm == null)
		{
			arm = EstimateArmPose(null, s, dir);
		}

		int shoulder = Add(b, p + side + "Shoulder", spine2,
			s.CenterX + dir * arm.ShoulderX * height, arm.ShoulderY * height, 0f);
		int upperArm = Add(b, p + side + "Arm", shoulder,
			s.CenterX + dir * arm.ArmX * height, arm.ArmY * height, 0f);
		int elbow = Add(b, p + side + "ForeArm", upperArm,
			s.CenterX + dir * arm.ElbowX * height, arm.ElbowY * height, 0f);
		Add(b, p + side + "Hand", elbow,
			s.CenterX + dir * arm.HandX * height, arm.HandY * height, 0f);

		float x = s.CenterX + dir * s.LegX * height;
		int upperLeg = Add(b, p + side + "UpLeg", hips, x, s.HipsY * height - 0.02f * height, 0f);
		int lowerLeg = Add(b, p + side + "Leg", upperLeg, x, s.KneeY * height, 0f);
		int foot = Add(b, p + side + "Foot", lowerLeg, x, s.AnkleY * height, 0f);
		Add(b, p + side + "ToeBase", foot, x, Math.Max(s.AnkleY * 0.35f, 0.012f) * height, s.ToeZ * height);
	}

	private static ArmPose EstimateArmPose(G3 mesh, Shape shape, float side)
	{
		float height = Math.Max(shape.Height, 0.0001f);
		float shoulderX = Clamp(shape.ShoulderX, 0.035f, 0.15f);
		float shoulderY = Clamp(shape.NeckY - 0.045f, 0.68f, 0.91f);
		if (shape.ArmsOut)
		{
			shoulderY = Clamp((shoulderY + shape.ArmY) * 0.5f, 0.68f, 0.92f);
		}

		float bestScore = float.MinValue;
		float bestAngle = shape.ArmsOut ? 0f : -38f;
		float bestLength = shape.ArmsOut
			? Clamp(shape.HandX - shoulderX, 0.30f, 0.58f)
			: 0.46f;
		float bestStartY = shoulderY;
		int bestCoverage = 0;
		float bestMeanRadius = 0f;
		float[] bestStationRadii = new float[7];
		bool[] bestStationValid = new bool[7];

		int vertexCount = (mesh == null || mesh.P == null) ? 0 : mesh.P.Count / 3;
		if (vertexCount >= 48)
		{
			int stride = Math.Max(1, vertexCount / 6000);
			const int stations = 7;
			float[] radii = new float[96];

			for (int yOffset = -1; yOffset <= 1; yOffset++)
			{
				float startY = Clamp(shoulderY + yOffset * 0.025f, 0.68f, 0.91f);
				for (int degrees = -85; degrees <= 25; degrees += 5)
				{
					double radians = degrees * Math.PI / 180.0;
					float dirX = (float)Math.Cos(radians);
					float dirY = (float)Math.Sin(radians);

					for (int lengthStep = 0; lengthStep < 8; lengthStep++)
					{
						float length = 0.32f + lengthStep * 0.04f;
						int covered = 0;
						int totalSupport = 0;
						float radiusSum = 0f;
						float radiusSquareSum = 0f;
						float[] currentStationRadii = new float[stations];
						bool[] currentStationValid = new bool[stations];

						for (int station = 0; station < stations; station++)
						{
							float t = 0.18f + station * 0.12f;
							float targetAlong = length * t;
							float halfAlong = length * 0.075f + 0.008f;
							int count = 0;

							for (int vertex = 0; vertex < vertexCount; vertex += stride)
							{
								int offset = vertex * 3;
								float vx = side * (mesh.P[offset] - shape.CenterX) / height;
								float vy = mesh.P[offset + 1] / height;
								float vz = mesh.P[offset + 2] / height;

								float relX = vx - shoulderX;
								float relY = vy - startY;
								float along = relX * dirX + relY * dirY;
								if (Math.Abs(along - targetAlong) > halfAlong)
								{
									continue;
								}

								float perpendicular = -relX * dirY + relY * dirX;
								float radial = (float)Math.Sqrt(perpendicular * perpendicular + vz * vz);
								if (radial < 0.004f || radial > 0.105f)
								{
									continue;
								}

								if (count < radii.Length)
								{
									radii[count] = radial;
								}
								else
								{
									long hash = ((long)(count + 1) * 1103515245L + 12345L) & 0x7fffffffL;
									int sampleIndex = (int)(hash % (count + 1));
									if (sampleIndex < radii.Length)
									{
										radii[sampleIndex] = radial;
									}
								}
								count++;
							}

							if (count >= 2)
							{
								int stored = Math.Min(count, radii.Length);
								Array.Sort(radii, 0, stored);
								float median = radii[stored / 2];
								if (median <= 0.09f)
								{
									covered++;
									totalSupport += Math.Min(count, 12);
									radiusSum += median;
									radiusSquareSum += median * median;
									currentStationRadii[station] = median;
									currentStationValid[station] = true;
								}
							}
						}

						if (covered < 5)
						{
							continue;
						}

						float meanRadius = radiusSum / covered;
						float variance = Math.Max(0f, radiusSquareSum / covered - meanRadius * meanRadius);
						float deviation = (float)Math.Sqrt(variance);
						float score = covered * 2.2f +
							totalSupport * 0.035f -
							meanRadius * 9f -
							deviation * 8f -
							Math.Abs(degrees) * (shape.ArmsOut ? 0.006f : 0.001f);

						if (score > bestScore)
						{
							bestScore = score;
							bestAngle = degrees;
							bestLength = length;
							bestStartY = startY;
							bestCoverage = covered;
							bestMeanRadius = meanRadius;
							Array.Copy(currentStationRadii, bestStationRadii, stations);
							Array.Copy(currentStationValid, bestStationValid, stations);
						}
					}
				}
			}
		}

		bool detected = bestCoverage >= 5 && bestMeanRadius <= 0.075f && bestScore > 10.5f;
		if (!detected)
		{
			bestAngle = shape.ArmsOut ? 0f : -38f;
			bestLength = shape.ArmsOut
				? Clamp(shape.HandX - shoulderX, 0.30f, 0.58f)
				: 0.46f;
			bestStartY = shoulderY;
		}

		float elbowT = detected ? EstimateElbowFraction(bestStationRadii, bestStationValid) : 0.54f;
		double finalRadians = bestAngle * Math.PI / 180.0;
		float dx = (float)Math.Cos(finalRadians);
		float dy = (float)Math.Sin(finalRadians);
		float armT = Clamp(elbowT * 0.52f, 0.22f, 0.34f);
		float handT = 0.96f;

		ArmPose pose = new ArmPose();
		pose.ShoulderX = shoulderX;
		pose.ShoulderY = bestStartY;
		pose.ArmX = Clamp(shoulderX + dx * bestLength * armT, 0.015f, 0.85f);
		pose.ArmY = Clamp(bestStartY + dy * bestLength * armT, 0.04f, 0.96f);
		pose.ElbowX = Clamp(shoulderX + dx * bestLength * elbowT, 0.015f, 0.90f);
		pose.ElbowY = Clamp(bestStartY + dy * bestLength * elbowT, 0.035f, 0.96f);
		pose.HandX = Clamp(shoulderX + dx * bestLength * handT, 0.015f, 0.95f);
		pose.HandY = Clamp(bestStartY + dy * bestLength * handT, 0.025f, 0.96f);
		pose.ElbowT = elbowT;
		pose.AngleDegrees = bestAngle;
		pose.Detected = detected;
		pose.Confidence = detected
			? Clamp((bestCoverage / 7f) * (1f - bestMeanRadius / 0.12f), 0f, 1f)
			: 0f;
		return pose;
	}

	private static float EstimateElbowFraction(float[] radii, bool[] valid)
	{
		float bestDrop = 0f;
		int bestTransition = -1;
		for (int station = 2; station <= 4; station++)
		{
			if (!valid[station - 1] || !valid[station])
			{
				continue;
			}

			float upperRadius = radii[station - 1];
			float lowerRadius = radii[station];
			if (upperRadius <= 0.0001f)
			{
				continue;
			}

			float drop = (upperRadius - lowerRadius) / upperRadius;
			if (drop > bestDrop)
			{
				bestDrop = drop;
				bestTransition = station;
			}
		}

		// A meaningful volume reduction often marks the elbow-to-forearm transition.
		// Otherwise keep a conservative anatomical midpoint rather than overfitting noise.
		if (bestTransition >= 0 && bestDrop >= 0.14f)
		{
			float transitionT = 0.18f + (bestTransition - 0.5f) * 0.12f;
			return Clamp(transitionT, 0.44f, 0.68f);
		}

		return 0.54f;
	}

	private static float Clamp(float value, float min, float max)
	{
		return Math.Min(Math.Max(value, min), max);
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

	private static float EstimateBodyCenterX(G3 mesh, float minY, float height)
	{
		if (mesh == null || mesh.P == null || height <= 0.0001f)
		{
			return 0f;
		}

		List<float> samples = new List<float>();
		int vertexCount = mesh.P.Count / 3;
		for (int i = 0; i < vertexCount; i++)
		{
			float y = (mesh.P[i * 3 + 1] - minY) / height;
			if (y >= 0.42f && y <= 0.68f)
			{
				samples.Add(mesh.P[i * 3]);
			}
		}

		if (samples.Count < 16)
		{
			samples.Clear();
			for (int i = 0; i < vertexCount; i++)
			{
				float y = (mesh.P[i * 3 + 1] - minY) / height;
				if (y >= 0.35f && y <= 0.75f)
				{
					samples.Add(mesh.P[i * 3]);
				}
			}
		}

		if (samples.Count < 16)
		{
			return 0f;
		}

		samples.Sort();
		int middle = samples.Count / 2;
		if ((samples.Count & 1) != 0)
		{
			return samples[middle];
		}
		return (samples[middle - 1] + samples[middle]) * 0.5f;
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
		shape.CenterX = EstimateBodyCenterX(mesh, num2, num8);
		float[] array = new float[96];
		float[] array2 = new float[96];
		float[] array3 = new float[96];
		float[] array4 = new float[96];
		int[] array5 = new int[96];
		float[] array6 = new float[96];
		List<float>[] bandAbsX = new List<float>[96];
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
			float num9 = mesh.P[k * 3] - shape.CenterX;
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
			if (bandAbsX[num12] == null)
			{
				bandAbsX[num12] = new List<float>(16);
			}
			bandAbsX[num12].Add(num13);
		}
		float[] array7 = new float[96];
		for (int l = 0; l < 96; l++)
		{
			if (array5[l] == 0)
			{
				array7[l] = 0f;
				continue;
			}
			List<float> samples = bandAbsX[l];
			if (samples != null && samples.Count >= 12)
			{
				samples.Sort();
				int percentileIndex = (int)Math.Floor((samples.Count - 1) * 0.99f);
				array7[l] = samples[percentileIndex] / num8;
			}
			else
			{
				array7[l] = Math.Max(0f - array[l], array2[l]) / num8;
			}
		}
		float[] rawProfile = (float[])array7.Clone();
		for (int l = 0; l < 96; l++)
		{
			float previous = rawProfile[Math.Max(0, l - 1)];
			float next = rawProfile[Math.Min(95, l + 1)];
			array7[l] = (previous + 2f * rawProfile[l] + next) * 0.25f;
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
			float value = mesh.P[num21 * 3] - shape.CenterX;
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
				float num31 = mesh.P[num29 * 3] - shape.CenterX;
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
		float footMinZ = float.MaxValue;
		float footMaxZ = float.MinValue;
		for (int foot = 0; foot < num; foot++)
		{
			float footY = (mesh.P[foot * 3 + 1] - num2) / num8;
			float footX = Math.Abs(mesh.P[foot * 3] - shape.CenterX) / num8;
			if (footY <= 0.16f && footX <= Math.Max(0.18f, shape.LegX * 2.2f))
			{
				float footZ = mesh.P[foot * 3 + 2];
				if (footZ < footMinZ) footMinZ = footZ;
				if (footZ > footMaxZ) footMaxZ = footZ;
			}
		}
		float toeMagnitude = num38;
		float toeSign = 1f;
		if (footMinZ != float.MaxValue && footMaxZ != float.MinValue)
		{
			if (Math.Abs(footMinZ) >= Math.Abs(footMaxZ))
			{
				toeMagnitude = Math.Abs(footMinZ);
				toeSign = -1f;
			}
			else
			{
				toeMagnitude = Math.Abs(footMaxZ);
				toeSign = 1f;
			}
		}
		shape.ToeZ = toeSign * Math.Min(Math.Max(toeMagnitude / num8 * 0.45f, 0.012f), 0.16f);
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
