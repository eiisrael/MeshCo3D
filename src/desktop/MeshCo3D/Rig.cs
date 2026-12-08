using System;
using System.Collections.Generic;

namespace MeshCo3D;

internal static class Rig
{
	public static List<RigBone> Humanoid(float height, float widthX, bool mixamoNames)
	{
		if (height < 0.0001f)
		{
			height = 1f;
		}
		float num = height;
		string text = (mixamoNames ? "mixamorig:" : "");
		List<RigBone> list = new List<RigBone>();
		int parent = Add(list, text + "Hips", -1, 0f, 0.55f * num);
		int parent2 = Add(list, text + "Spine", parent, 0f, 0.62f * num);
		int parent3 = Add(list, text + "Spine1", parent2, 0f, 0.7f * num);
		int num2 = Add(list, text + "Spine2", parent3, 0f, 0.78f * num);
		int parent4 = Add(list, text + "Neck", num2, 0f, 0.86f * num);
		int parent5 = Add(list, text + "Head", parent4, 0f, 0.9f * num);
		Add(list, text + "HeadTop_End", parent5, 0f, 1f * num);
		float shoulderX = 0.055f * num;
		float armX = 0.16f * num;
		float elbowX = 0.36f * num;
		float handX = 0.55f * num;
		Side(list, text, "Left", 1f, num2, shoulderX, armX, elbowX, handX, num);
		Side(list, text, "Right", -1f, num2, shoulderX, armX, elbowX, handX, num);
		return list;
	}

	private static void Side(List<RigBone> b, string p, string side, float dir, int spine2, float shoulderX, float armX, float elbowX, float handX, float h)
	{
		int parent = Add(b, p + side + "Shoulder", spine2, dir * shoulderX, 0.85f * h);
		int parent2 = Add(b, p + side + "Arm", parent, dir * armX, 0.85f * h);
		int parent3 = Add(b, p + side + "ForeArm", parent2, dir * elbowX, 0.85f * h);
		Add(b, p + side + "Hand", parent3, dir * handX, 0.85f * h);
		int parent4 = Add(b, p + side + "UpLeg", 0, dir * 0.09f * h, 0.52f * h);
		int parent5 = Add(b, p + side + "Leg", parent4, dir * 0.09f * h, 0.28f * h);
		int parent6 = Add(b, p + side + "Foot", parent5, dir * 0.09f * h, 0.05f * h);
		Add(b, p + side + "ToeBase", parent6, dir * 0.09f * h, 0.02f * h);
	}

	private static int Add(List<RigBone> list, string name, int parent, float x, float y)
	{
		RigBone rigBone = new RigBone();
		rigBone.Name = name;
		rigBone.Parent = parent;
		rigBone.X = x;
		rigBone.Y = y;
		rigBone.Z = 0f;
		list.Add(rigBone);
		return list.Count - 1;
	}

	public static List<int>[] Skinning(G3 mesh, List<RigBone> bones, out List<float>[] weights)
	{
		int num = mesh.P.Count / 3;
		List<int>[] array = new List<int>[bones.Count];
		weights = new List<float>[bones.Count];
		for (int i = 0; i < bones.Count; i++)
		{
			array[i] = new List<int>();
			weights[i] = new List<float>();
		}
		float[] array2 = new float[4];
		int[] array3 = new int[4];
		for (int j = 0; j < num; j++)
		{
			float px = mesh.P[j * 3];
			float py = mesh.P[j * 3 + 1];
			float pz = mesh.P[j * 3 + 2];
			for (int k = 0; k < 4; k++)
			{
				array2[k] = float.MaxValue;
				array3[k] = -1;
			}
			for (int l = 0; l < bones.Count; l++)
			{
				RigBone rigBone = bones[l];
				float x = rigBone.X;
				float y = rigBone.Y;
				float z = rigBone.Z;
				RigBone rigBone2 = ((rigBone.Parent >= 0) ? bones[rigBone.Parent] : null);
				float bx = rigBone2?.X ?? x;
				float num2 = rigBone2?.Y ?? (y + 0.05f);
				float bz = rigBone2?.Z ?? z;
				float num3 = DistToSegment(px, py, pz, x, y, z, bx, num2, bz);
				for (int m = 0; m < 4; m++)
				{
					if (num3 < array2[m])
					{
						for (int num4 = 3; num4 > m; num4--)
						{
							array2[num4] = array2[num4 - 1];
							array3[num4] = array3[num4 - 1];
						}
						array2[m] = num3;
						array3[m] = l;
						break;
					}
				}
			}
			float num5 = 0f;
			float[] array4 = new float[4];
			for (int n = 0; n < 4; n++)
			{
				if (array3[n] >= 0)
				{
					float num6 = array2[n];
					array4[n] = 1f / (num6 * num6 + 1E-06f);
					num5 += array4[n];
				}
			}
			if (num5 <= 0f)
			{
				continue;
			}
			for (int num7 = 0; num7 < 4; num7++)
			{
				if (array3[num7] >= 0 && !(array4[num7] <= 0f))
				{
					array[array3[num7]].Add(j);
					weights[array3[num7]].Add(array4[num7] / num5);
				}
			}
		}
		return array;
	}

	private static float DistToSegment(float px, float py, float pz, float ax, float ay, float az, float bx, float by, float bz)
	{
		float num = bx - ax;
		float num2 = by - ay;
		float num3 = bz - az;
		float num4 = px - ax;
		float num5 = py - ay;
		float num6 = pz - az;
		float num7 = num * num + num2 * num2 + num3 * num3;
		float num8 = ((num7 <= 1E-09f) ? 0f : ((num4 * num + num5 * num2 + num6 * num3) / num7));
		if (num8 < 0f)
		{
			num8 = 0f;
		}
		else if (num8 > 1f)
		{
			num8 = 1f;
		}
		float num9 = num4 - num * num8;
		float num10 = num5 - num2 * num8;
		float num11 = num6 - num3 * num8;
		return (float)Math.Sqrt(num9 * num9 + num10 * num10 + num11 * num11);
	}
}
