using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace MeshCo3D;

internal static class GlbSkin
{
	private class Bin
	{
		private readonly MemoryStream S = new MemoryStream();

		public int Length => (int)S.Length;

		public void Align4()
		{
			while (S.Length % 4 != 0)
			{
				S.WriteByte(0);
			}
		}

		public void Push(byte[] data, out int offset, out int length)
		{
			Align4();
			offset = (int)S.Length;
			length = data.Length;
			S.Write(data, 0, data.Length);
		}

		public byte[] ToArray()
		{
			byte[] array = S.ToArray();
			int num = (array.Length + 3) / 4 * 4;
			if (num == array.Length)
			{
				return array;
			}
			byte[] array2 = new byte[num];
			Array.Copy(array, array2, array.Length);
			return array2;
		}
	}

	private const int ARRAY_BUFFER = 34962;

	private const int ELEMENT_ARRAY = 34963;

	public static bool HasSkin(byte[] src)
	{
		try
		{
			string text = JsonOf(src);
			return text != null && text.IndexOf("\"skins\"", StringComparison.Ordinal) >= 0;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static string JsonOf(byte[] bytes)
	{
		if (bytes == null || bytes.Length < 12)
		{
			return null;
		}
		uint num = BitConverter.ToUInt32(bytes, 0);
		if (num != 1179937895)
		{
			return Encoding.UTF8.GetString(bytes);
		}
		int i = 12;
		while (i + 8 <= bytes.Length)
		{
			uint num2 = BitConverter.ToUInt32(bytes, i);
			uint num3 = BitConverter.ToUInt32(bytes, i + 4);
			int num4 = i + 8;
			if (num2 == 0 || num4 + (int)num2 > bytes.Length)
			{
				break;
			}
			if (num3 == 1313821514)
			{
				return Encoding.UTF8.GetString(bytes, num4, (int)num2);
			}
			for (i = num4 + (int)num2; i % 4 != 0; i++)
			{
			}
		}
		return null;
	}

	public static byte[] Apply(byte[] src, out string info)
	{
		Program.RigData d = Program.RigOf(src);
		return Build(d, out info);
	}

	public static byte[] Apply(byte[] src, List<RigBone> custom, out string info)
	{
		if (custom == null || custom.Count == 0)
		{
			return Apply(src, out info);
		}
		Program.RigData rigData = Program.RigOf(src);
		rigData.Bones = custom;
		rigData.Kind = "desenhado";
		return Build(rigData, out info);
	}

	public static byte[] Build(Program.RigData d, out string info)
	{
		List<RigBone> bones = d.Bones;
		G3 mesh = d.Mesh;
		int num = mesh.P.Count / 3;
		if (num == 0)
		{
			throw new Exception("malha vazia");
		}
		if (bones == null || bones.Count == 0)
		{
			throw new Exception("sem esqueleto");
		}
		if (mesh.I.Count == 0)
		{
			throw new Exception("sem triângulos");
		}
		info = bones.Count + " osso(s) [" + d.Kind + "] · " + num + " vértices";
		List<int>[] array = Rig.Skinning(mesh, bones, out var weights);
		List<int>[] array2 = new List<int>[num];
		List<float>[] array3 = new List<float>[num];
		for (int i = 0; i < array.Length; i++)
		{
			for (int j = 0; j < array[i].Count; j++)
			{
				int num2 = array[i][j];
				if (num2 >= 0 && num2 < num)
				{
					if (array2[num2] == null)
					{
						array2[num2] = new List<int>(4);
						array3[num2] = new List<float>(4);
					}
					array2[num2].Add(i);
					array3[num2].Add(weights[i][j]);
				}
			}
		}
		ushort[] array4 = new ushort[num * 4];
		float[] array5 = new float[num * 4];
		for (int k = 0; k < num; k++)
		{
			List<int> list = array2[k];
			List<float> list2 = array3[k];
			int num3 = list?.Count ?? 0;
			int l = 0;
			if (num3 > 4)
			{
				for (; l < 4; l++)
				{
					int num4 = -1;
					float num5 = -1f;
					for (int m = 0; m < list.Count; m++)
					{
						if (list2[m] > num5)
						{
							num5 = list2[m];
							num4 = m;
						}
					}
					if (num4 < 0)
					{
						break;
					}
					array4[k * 4 + l] = (ushort)list[num4];
					array5[k * 4 + l] = list2[num4];
					list2[num4] = -1f;
				}
				num3 = l;
			}
			else
			{
				for (int n = 0; n < num3; n++)
				{
					array4[k * 4 + n] = (ushort)list[n];
					array5[k * 4 + n] = list2[n];
				}
			}
			float num6 = 0f;
			for (int num7 = 0; num7 < 4; num7++)
			{
				num6 += array5[k * 4 + num7];
			}
			if (num6 <= 1E-06f)
			{
				array4[k * 4] = 0;
				array5[k * 4] = 1f;
				for (int num8 = 1; num8 < 4; num8++)
				{
					array4[k * 4 + num8] = 0;
					array5[k * 4 + num8] = 0f;
				}
			}
			else
			{
				for (int num9 = 0; num9 < 4; num9++)
				{
					array5[k * 4 + num9] /= num6;
				}
			}
		}
		Bin bin = new Bin();
		List<string> list3 = new List<string>();
		List<string> list4 = new List<string>();
		float[] array6 = mesh.P.ToArray();
		mesh.Bounds(out var min, out var max);
		int view = AddView(bin, Floats(array6), 34962, list3);
		string extra = ",\"min\":[" + N(min[0]) + "," + N(min[1]) + "," + N(min[2]) + "],\"max\":[" + N(max[0]) + "," + N(max[1]) + "," + N(max[2]) + "]";
		int value = AddAccessor(list4, view, 5126, num, "VEC3", extra);
		int num10 = -1;
		if (mesh.N.Count == array6.Length && array6.Length > 0)
		{
			int view2 = AddView(bin, Floats(mesh.N.ToArray()), 34962, list3);
			num10 = AddAccessor(list4, view2, 5126, num, "VEC3", "");
		}
		int num11 = -1;
		if (mesh.T.Count == num * 2 && num > 0)
		{
			int view3 = AddView(bin, Floats(mesh.T.ToArray()), 34962, list3);
			num11 = AddAccessor(list4, view3, 5126, num, "VEC2", "");
		}
		int view4 = AddView(bin, UShorts(array4), 34962, list3);
		int value2 = AddAccessor(list4, view4, 5123, num, "VEC4", "");
		int view5 = AddView(bin, Floats(array5), 34962, list3);
		int value3 = AddAccessor(list4, view5, 5126, num, "VEC4", "");
		int[] array7 = mesh.I.ToArray();
		bool flag = num > 65535;
		int view6 = AddView(bin, flag ? UInts(array7) : UShorts(array7), 34963, list3);
		int value4 = AddAccessor(list4, view6, flag ? 5125 : 5123, array7.Length, "SCALAR", "");
		float[] array8 = new float[bones.Count * 16];
		for (int num12 = 0; num12 < bones.Count; num12++)
		{
			RigBone rigBone = bones[num12];
			int num13 = num12 * 16;
			array8[num13] = 1f;
			array8[num13 + 5] = 1f;
			array8[num13 + 10] = 1f;
			array8[num13 + 15] = 1f;
			array8[num13 + 12] = 0f - rigBone.X;
			array8[num13 + 13] = 0f - rigBone.Y;
			array8[num13 + 14] = 0f - rigBone.Z;
		}
		int view7 = AddView(bin, Floats(array8), 0, list3);
		int value5 = AddAccessor(list4, view7, 5126, bones.Count, "MAT4", "");
		bin.Align4();
		StringBuilder stringBuilder = new StringBuilder();
		List<int> list5 = new List<int>();
		for (int num14 = 0; num14 < bones.Count; num14++)
		{
			RigBone rigBone2 = bones[num14];
			RigBone rigBone3 = ((rigBone2.Parent >= 0 && rigBone2.Parent < bones.Count) ? bones[rigBone2.Parent] : null);
			float v = ((rigBone3 == null) ? rigBone2.X : (rigBone2.X - rigBone3.X));
			float v2 = ((rigBone3 == null) ? rigBone2.Y : (rigBone2.Y - rigBone3.Y));
			float v3 = ((rigBone3 == null) ? rigBone2.Z : (rigBone2.Z - rigBone3.Z));
			StringBuilder stringBuilder2 = new StringBuilder();
			for (int num15 = 0; num15 < bones.Count; num15++)
			{
				if (bones[num15].Parent == num14)
				{
					if (stringBuilder2.Length > 0)
					{
						stringBuilder2.Append(',');
					}
					stringBuilder2.Append(num15);
				}
			}
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append(',');
			}
			stringBuilder.Append("{\"name\":\"").Append(Esc(rigBone2.Name)).Append("\",\"translation\":[")
				.Append(N(v))
				.Append(',')
				.Append(N(v2))
				.Append(',')
				.Append(N(v3))
				.Append(']')
				.Append((stringBuilder2.Length > 0) ? string.Concat(",\"children\":[", stringBuilder2, "]") : "")
				.Append('}');
			if (rigBone3 == null)
			{
				list5.Add(num14);
			}
		}
		int count = bones.Count;
		stringBuilder.Append(',').Append("{\"name\":\"Modelo\",\"mesh\":0,\"skin\":0}");
		StringBuilder stringBuilder3 = new StringBuilder();
		for (int num16 = 0; num16 < list4.Count; num16++)
		{
			if (num16 > 0)
			{
				stringBuilder3.Append(',');
			}
			stringBuilder3.Append(list4[num16]);
		}
		StringBuilder stringBuilder4 = new StringBuilder();
		for (int num17 = 0; num17 < list3.Count; num17++)
		{
			if (num17 > 0)
			{
				stringBuilder4.Append(',');
			}
			stringBuilder4.Append(list3[num17]);
		}
		StringBuilder stringBuilder5 = new StringBuilder();
		stringBuilder5.Append("\"POSITION\":").Append(value);
		if (num10 >= 0)
		{
			stringBuilder5.Append(",\"NORMAL\":").Append(num10);
		}
		if (num11 >= 0)
		{
			stringBuilder5.Append(",\"TEXCOORD_0\":").Append(num11);
		}
		stringBuilder5.Append(",\"JOINTS_0\":").Append(value2);
		stringBuilder5.Append(",\"WEIGHTS_0\":").Append(value3);
		StringBuilder stringBuilder6 = new StringBuilder();
		for (int num18 = 0; num18 < bones.Count; num18++)
		{
			if (num18 > 0)
			{
				stringBuilder6.Append(',');
			}
			stringBuilder6.Append(num18);
		}
		StringBuilder stringBuilder7 = new StringBuilder();
		for (int num19 = 0; num19 < list5.Count; num19++)
		{
			if (num19 > 0)
			{
				stringBuilder7.Append(',');
			}
			stringBuilder7.Append(list5[num19]);
		}
		StringBuilder stringBuilder8 = new StringBuilder(stringBuilder7.ToString());
		if (stringBuilder8.Length > 0)
		{
			stringBuilder8.Append(',');
		}
		stringBuilder8.Append(count);
		StringBuilder stringBuilder9 = new StringBuilder();
		stringBuilder9.Append("{\"asset\":{\"version\":\"2.0\",\"generator\":\"MeshCo3D — esqueleto automático\"}");
		stringBuilder9.Append(",\"scene\":0");
		stringBuilder9.Append(",\"scenes\":[{\"name\":\"Cena\",\"nodes\":[").Append(stringBuilder8).Append("]}]");
		stringBuilder9.Append(",\"nodes\":[").Append(stringBuilder).Append(']');
		stringBuilder9.Append(",\"meshes\":[{\"name\":\"Malha\",\"primitives\":[{");
		stringBuilder9.Append("\"attributes\":{").Append(stringBuilder5).Append("}");
		stringBuilder9.Append(",\"indices\":").Append(value4);
		stringBuilder9.Append(",\"material\":0,\"mode\":4}]}]");
		stringBuilder9.Append(",\"materials\":[{\"name\":\"material\",\"doubleSided\":true,");
		stringBuilder9.Append("\"pbrMetallicRoughness\":{\"baseColorFactor\":[0.82,0.82,0.86,1],\"metallicFactor\":0,\"roughnessFactor\":0.85}}]");
		stringBuilder9.Append(",\"skins\":[{\"name\":\"Armature\",\"joints\":[").Append(stringBuilder6).Append(']');
		stringBuilder9.Append(",\"inverseBindMatrices\":").Append(value5);
		stringBuilder9.Append(",\"skeleton\":").Append((list5.Count > 0) ? list5[0] : 0).Append("}]");
		stringBuilder9.Append(",\"accessors\":[").Append(stringBuilder3).Append(']');
		stringBuilder9.Append(",\"bufferViews\":[").Append(stringBuilder4).Append(']');
		stringBuilder9.Append(",\"buffers\":[{\"byteLength\":").Append(bin.Length).Append("}]");
		stringBuilder9.Append('}');
		return Glb(stringBuilder9.ToString(), bin.ToArray());
	}

	private static byte[] Glb(string json, byte[] binBytes)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(json);
		int num = (bytes.Length + 3) / 4 * 4;
		int num2 = (binBytes.Length + 3) / 4 * 4;
		int num3 = 20 + num + 8 + num2;
		byte[] array = new byte[num3];
		int o = 0;
		PutU32(array, ref o, 1179937895u);
		PutU32(array, ref o, 2u);
		PutU32(array, ref o, (uint)num3);
		PutU32(array, ref o, (uint)num);
		PutU32(array, ref o, 1313821514u);
		Array.Copy(bytes, 0, array, o, bytes.Length);
		for (int i = bytes.Length; i < num; i++)
		{
			array[o + i] = 32;
		}
		o += num;
		PutU32(array, ref o, (uint)num2);
		PutU32(array, ref o, 5130562u);
		Array.Copy(binBytes, 0, array, o, binBytes.Length);
		o += num2;
		return array;
	}

	private static void PutU32(byte[] buf, ref int o, uint v)
	{
		buf[o++] = (byte)(v & 0xFF);
		buf[o++] = (byte)((v >> 8) & 0xFF);
		buf[o++] = (byte)((v >> 16) & 0xFF);
		buf[o++] = (byte)((v >> 24) & 0xFF);
	}

	private static int AddView(Bin bin, byte[] data, int target, List<string> views)
	{
		bin.Push(data, out var offset, out var length);
		string item = "{\"buffer\":0,\"byteOffset\":" + offset + ",\"byteLength\":" + length + ((target > 0) ? (",\"target\":" + target) : "") + "}";
		views.Add(item);
		return views.Count - 1;
	}

	private static int AddAccessor(List<string> acc, int view, int componentType, int count, string type, string extra)
	{
		acc.Add("{\"bufferView\":" + view + ",\"componentType\":" + componentType + ",\"count\":" + count + ",\"type\":\"" + type + "\"" + extra + "}");
		return acc.Count - 1;
	}

	private static byte[] Floats(float[] v)
	{
		byte[] array = new byte[v.Length * 4];
		for (int i = 0; i < v.Length; i++)
		{
			byte[] bytes = BitConverter.GetBytes(v[i]);
			array[i * 4] = bytes[0];
			array[i * 4 + 1] = bytes[1];
			array[i * 4 + 2] = bytes[2];
			array[i * 4 + 3] = bytes[3];
		}
		return array;
	}

	private static byte[] UShorts(ushort[] v)
	{
		byte[] array = new byte[v.Length * 2];
		for (int i = 0; i < v.Length; i++)
		{
			array[i * 2] = (byte)(v[i] & 0xFF);
			array[i * 2 + 1] = (byte)((v[i] >> 8) & 0xFF);
		}
		return array;
	}

	private static byte[] UShorts(int[] v)
	{
		byte[] array = new byte[v.Length * 2];
		for (int i = 0; i < v.Length; i++)
		{
			array[i * 2] = (byte)(v[i] & 0xFF);
			array[i * 2 + 1] = (byte)((v[i] >> 8) & 0xFF);
		}
		return array;
	}

	private static byte[] UInts(int[] v)
	{
		byte[] array = new byte[v.Length * 4];
		for (int i = 0; i < v.Length; i++)
		{
			array[i * 4] = (byte)(v[i] & 0xFF);
			array[i * 4 + 1] = (byte)((v[i] >> 8) & 0xFF);
			array[i * 4 + 2] = (byte)((v[i] >> 16) & 0xFF);
			array[i * 4 + 3] = (byte)((v[i] >> 24) & 0xFF);
		}
		return array;
	}

	private static string N(float v)
	{
		return v.ToString("0.######", CultureInfo.InvariantCulture);
	}

	private static string Esc(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		return s.Replace("\\", "/").Replace("\"", "'");
	}
}
