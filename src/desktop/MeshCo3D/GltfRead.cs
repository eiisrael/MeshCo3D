using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Web.Script.Serialization;

namespace MeshCo3D;

internal static class GltfRead
{
	private static readonly JavaScriptSerializer Js;

	static GltfRead()
	{
		Js = new JavaScriptSerializer();
		Js.MaxJsonLength = int.MaxValue;
	}

	public static G3 Load(byte[] bytes)
	{
		if (bytes == null || bytes.Length < 20)
		{
			throw new Exception("arquivo vazio");
		}
		string text = null;
		byte[] array = null;
		uint num = BitConverter.ToUInt32(bytes, 0);
		if (num == 1179937895)
		{
			int i = 12;
			while (i + 8 <= bytes.Length)
			{
				uint num2 = BitConverter.ToUInt32(bytes, i);
				uint num3 = BitConverter.ToUInt32(bytes, i + 4);
				int num4 = i + 8;
				if (num2 != 0 && num4 + (int)num2 > bytes.Length)
				{
					break;
				}
				switch (num3)
				{
				case 1313821514u:
					text = Encoding.UTF8.GetString(bytes, num4, (int)num2);
					break;
				case 5130562u:
					array = new byte[num2];
					Array.Copy(bytes, num4, array, 0, (int)num2);
					break;
				}
				for (i = num4 + (int)num2; i % 4 != 0; i++)
				{
				}
			}
		}
		else
		{
			text = Encoding.UTF8.GetString(bytes);
		}
		if (string.IsNullOrEmpty(text))
		{
			throw new Exception("JSON do glTF não encontrado");
		}
		if (!(Js.DeserializeObject(text) is Dictionary<string, object> dictionary))
		{
			throw new Exception("glTF inválido");
		}
		G3 g = new G3();
		object[] array2 = Arr(dictionary, "nodes");
		object[] meshes = Arr(dictionary, "meshes");
		object[] array3 = Arr(dictionary, "scenes");
		if (array == null)
		{
			array = BufferBytes(dictionary, 0);
		}
		List<int> list = new List<int>();
		object[] array4 = ((array3 != null && array3.Length > 0) ? Arr(AsDict(array3[0]), "nodes") : null);
		if (array4 != null)
		{
			for (int j = 0; j < array4.Length; j++)
			{
				list.Add(ToI(array4[j]));
			}
		}
		else if (array2 != null)
		{
			for (int k = 0; k < array2.Length; k++)
			{
				list.Add(k);
			}
		}
		float[] parent = new float[16]
		{
			1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f,
			1f, 0f, 0f, 0f, 0f, 1f
		};
		for (int l = 0; l < list.Count; l++)
		{
			Walk(dictionary, array, array2, meshes, list[l], parent, g, 0);
		}
		if (g.I.Count == 0)
		{
			int num5 = g.P.Count / 3;
			for (int m = 0; m + 2 < num5; m += 3)
			{
				g.I.AddRange(new int[3]
				{
					m,
					m + 1,
					m + 2
				});
			}
		}
		return g;
	}

	private static void Walk(Dictionary<string, object> root, byte[] bin, object[] nodes, object[] meshes, int index, float[] parent, G3 out3, int depth)
	{
		if (depth > 96 || nodes == null || index < 0 || index >= nodes.Length)
		{
			return;
		}
		Dictionary<string, object> dictionary = AsDict(nodes[index]);
		if (dictionary == null)
		{
			return;
		}
		float[] array = Mul(parent, LocalMatrix(dictionary));
		int num = ToI(Get(dictionary, "mesh"), -1);
		if (num >= 0 && meshes != null && num < meshes.Length)
		{
			AddMesh(root, bin, AsDict(meshes[num]), array, out3);
		}
		object[] array2 = Arr(dictionary, "children");
		if (array2 != null)
		{
			for (int i = 0; i < array2.Length; i++)
			{
				Walk(root, bin, nodes, meshes, ToI(array2[i]), array, out3, depth + 1);
			}
		}
	}

	private static void AddMesh(Dictionary<string, object> root, byte[] bin, Dictionary<string, object> mesh, float[] world, G3 out3)
	{
		object[] array = ((mesh == null) ? null : Arr(mesh, "primitives"));
		if (array == null)
		{
			return;
		}
		for (int i = 0; i < array.Length; i++)
		{
			Dictionary<string, object> dictionary = AsDict(array[i]);
			if (dictionary == null || ToI(Get(dictionary, "mode"), 4) != 4)
			{
				continue;
			}
			Dictionary<string, object> dictionary2 = AsDict(Get(dictionary, "attributes"));
			if (dictionary2 == null)
			{
				continue;
			}
			float[] array2 = ReadFloats(root, bin, ToI(Get(dictionary2, "POSITION"), -1), 3);
			if (array2 == null || array2.Length == 0)
			{
				continue;
			}
			if (out3.Tex == null)
			{
				PickTexture(root, bin, dictionary, out3);
			}
			float[] array3 = ReadFloats(root, bin, ToI(Get(dictionary2, "NORMAL"), -1), 3);
			float[] array4 = ReadFloats(root, bin, ToI(Get(dictionary2, "TEXCOORD_0"), -1), 2);
			int[] array5 = ReadIndices(root, bin, ToI(Get(dictionary, "indices"), -1));
			int num = out3.P.Count / 3;
			int num2 = array2.Length / 3;
			for (int j = 0; j < num2; j++)
			{
				float num3 = array2[j * 3];
				float num4 = array2[j * 3 + 1];
				float num5 = array2[j * 3 + 2];
				out3.P.Add(world[0] * num3 + world[4] * num4 + world[8] * num5 + world[12]);
				out3.P.Add(world[1] * num3 + world[5] * num4 + world[9] * num5 + world[13]);
				out3.P.Add(world[2] * num3 + world[6] * num4 + world[10] * num5 + world[14]);
				if (array3 != null && array3.Length >= (j + 1) * 3)
				{
					float num6 = array3[j * 3];
					float num7 = array3[j * 3 + 1];
					float num8 = array3[j * 3 + 2];
					float num9 = world[0] * num6 + world[4] * num7 + world[8] * num8;
					float num10 = world[1] * num6 + world[5] * num7 + world[9] * num8;
					float num11 = world[2] * num6 + world[6] * num7 + world[10] * num8;
					float num12 = (float)Math.Sqrt(num9 * num9 + num10 * num10 + num11 * num11);
					if (num12 < 1E-06f)
					{
						num9 = 0f;
						num10 = 1f;
						num11 = 0f;
						num12 = 1f;
					}
					out3.N.Add(num9 / num12);
					out3.N.Add(num10 / num12);
					out3.N.Add(num11 / num12);
				}
				else
				{
					out3.N.Add(0f);
					out3.N.Add(1f);
					out3.N.Add(0f);
				}
				if (array4 != null && array4.Length >= (j + 1) * 2)
				{
					out3.T.Add(array4[j * 2]);
					out3.T.Add(array4[j * 2 + 1]);
				}
				else
				{
					out3.T.Add(0f);
					out3.T.Add(0f);
				}
			}
			if (array5 != null)
			{
				for (int k = 0; k + 2 < array5.Length; k += 3)
				{
					out3.I.Add(num + array5[k]);
					out3.I.Add(num + array5[k + 1]);
					out3.I.Add(num + array5[k + 2]);
				}
			}
			else
			{
				for (int l = 0; l + 2 < num2; l += 3)
				{
					out3.I.Add(num + l);
					out3.I.Add(num + l + 1);
					out3.I.Add(num + l + 2);
				}
			}
		}
	}

	private static void PickTexture(Dictionary<string, object> root, byte[] bin, Dictionary<string, object> prim, G3 out3)
	{
		int num = ToI(Get(prim, "material"), -1);
		object[] array = Arr(root, "materials");
		if (array == null || num < 0 || num >= array.Length)
		{
			return;
		}
		Dictionary<string, object> dictionary = AsDict(Get(AsDict(array[num]), "pbrMetallicRoughness"));
		Dictionary<string, object> dictionary2 = ((dictionary == null) ? null : AsDict(Get(dictionary, "baseColorTexture")));
		int num2 = ((dictionary2 == null) ? (-1) : ToI(Get(dictionary2, "index"), -1));
		object[] array2 = Arr(root, "textures");
		if (array2 == null || num2 < 0 || num2 >= array2.Length)
		{
			return;
		}
		int num3 = ToI(Get(AsDict(array2[num2]), "source"), -1);
		object[] array3 = Arr(root, "images");
		if (array3 == null || num3 < 0 || num3 >= array3.Length)
		{
			return;
		}
		Dictionary<string, object> dictionary3 = AsDict(array3[num3]);
		if (dictionary3 == null)
		{
			return;
		}
		byte[] array4 = null;
		int num4 = ToI(Get(dictionary3, "bufferView"), -1);
		if (num4 >= 0)
		{
			object[] array5 = Arr(root, "bufferViews");
			Dictionary<string, object> d = ((array5 == null || num4 >= array5.Length) ? null : AsDict(array5[num4]));
			int num5 = ToI(Get(d, "byteOffset"), 0);
			int num6 = ToI(Get(d, "byteLength"), 0);
			if (bin != null && num6 > 0 && num5 >= 0 && num5 + num6 <= bin.Length)
			{
				array4 = new byte[num6];
				Array.Copy(bin, num5, array4, 0, num6);
			}
		}
		else
		{
			string text = ToS(Get(dictionary3, "uri"));
			int num7 = text.IndexOf("base64,", StringComparison.Ordinal);
			if (num7 >= 0)
			{
				try
				{
					array4 = Convert.FromBase64String(text.Substring(num7 + 7));
				}
				catch (Exception)
				{
					return;
				}
			}
		}
		if (array4 != null && array4.Length >= 40)
		{
			string text2 = ImageExt(array4);
			if (text2.Length != 0)
			{
				out3.Tex = array4;
				out3.TexName = "textura" + text2;
			}
		}
	}

	private static string ImageExt(byte[] d)
	{
		if (d.Length > 8 && d[0] == 137 && d[1] == 80 && d[2] == 78 && d[3] == 71)
		{
			return ".png";
		}
		if (d.Length > 3 && d[0] == byte.MaxValue && d[1] == 216)
		{
			return ".jpg";
		}
		return "";
	}

	private static float[] WorldOf(int index, int[] parent, object[] nodes, float[][] world, bool[] done)
	{
		if (world[index] != null)
		{
			return world[index];
		}
		float[] result = new float[16]
		{
			1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f,
			1f, 0f, 0f, 0f, 0f, 1f
		};
		if (done[index])
		{
			return result;
		}
		done[index] = true;
		Dictionary<string, object> node = AsDict(nodes[index]);
		float[] array = LocalMatrix(node);
		return world[index] = ((parent[index] >= 0) ? Mul(WorldOf(parent[index], parent, nodes, world, done), array) : array);
	}

	private static float[] InverseAffine(float[] m, int off)
	{
		float num = m[off];
		float num2 = m[off + 4];
		float num3 = m[off + 8];
		float num4 = m[off + 1];
		float num5 = m[off + 5];
		float num6 = m[off + 9];
		float num7 = m[off + 2];
		float num8 = m[off + 6];
		float num9 = m[off + 10];
		float num10 = num5 * num9 - num6 * num8;
		float num11 = 0f - (num4 * num9 - num6 * num7);
		float num12 = num4 * num8 - num5 * num7;
		float num13 = num * num10 + num2 * num11 + num3 * num12;
		if (Math.Abs(num13) < 1E-12f)
		{
			return new float[16]
			{
				1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f,
				1f, 0f, 0f, 0f, 0f, 1f
			};
		}
		float num14 = 1f / num13;
		float num15 = num10 * num14;
		float num16 = num11 * num14;
		float num17 = num12 * num14;
		float num18 = (0f - (num2 * num9 - num3 * num8)) * num14;
		float num19 = (num * num9 - num3 * num7) * num14;
		float num20 = (0f - (num * num8 - num2 * num7)) * num14;
		float num21 = (num2 * num6 - num3 * num5) * num14;
		float num22 = (0f - (num * num6 - num3 * num4)) * num14;
		float num23 = (num * num5 - num2 * num4) * num14;
		float num24 = m[off + 12];
		float num25 = m[off + 13];
		float num26 = m[off + 14];
		return new float[16]
		{
			num15,
			num16,
			num17,
			0f,
			num18,
			num19,
			num20,
			0f,
			num21,
			num22,
			num23,
			0f,
			0f - (num15 * num24 + num18 * num25 + num21 * num26),
			0f - (num16 * num24 + num19 * num25 + num22 * num26),
			0f - (num17 * num24 + num20 * num25 + num23 * num26),
			1f
		};
	}

	public static SkinData ReadSkin(byte[] bytes)
	{
		if (bytes == null || bytes.Length < 20)
		{
			return null;
		}
		string text = null;
		byte[] array = null;
		uint num = BitConverter.ToUInt32(bytes, 0);
		if (num == 1179937895)
		{
			int i = 12;
			while (i + 8 <= bytes.Length)
			{
				uint num2 = BitConverter.ToUInt32(bytes, i);
				uint num3 = BitConverter.ToUInt32(bytes, i + 4);
				int num4 = i + 8;
				if (num2 != 0 && num4 + (int)num2 > bytes.Length)
				{
					break;
				}
				switch (num3)
				{
				case 1313821514u:
					text = Encoding.UTF8.GetString(bytes, num4, (int)num2);
					break;
				case 5130562u:
					array = new byte[num2];
					Array.Copy(bytes, num4, array, 0, (int)num2);
					break;
				}
				for (i = num4 + (int)num2; i % 4 != 0; i++)
				{
				}
			}
		}
		else
		{
			text = Encoding.UTF8.GetString(bytes);
		}
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		if (!(Js.DeserializeObject(text) is Dictionary<string, object> dictionary))
		{
			return null;
		}
		if (array == null)
		{
			array = BufferBytes(dictionary, 0);
		}
		object[] array2 = Arr(dictionary, "nodes");
		object[] array3 = Arr(dictionary, "meshes");
		object[] array4 = Arr(dictionary, "skins");
		if (array2 == null || array3 == null || array4 == null)
		{
			return null;
		}
		int num5 = array2.Length;
		int[] array5 = new int[num5];
		for (int j = 0; j < num5; j++)
		{
			array5[j] = -1;
		}
		for (int k = 0; k < num5; k++)
		{
			object[] array6 = Arr(AsDict(array2[k]), "children");
			if (array6 != null)
			{
				for (int l = 0; l < array6.Length; l++)
				{
					array5[ToI(array6[l])] = k;
				}
			}
		}
		float[][] world = new float[num5][];
		bool[] done = new bool[num5];
		int num6 = -1;
		int num7 = -1;
		int num8 = -1;
		for (int m = 0; m < num5; m++)
		{
			Dictionary<string, object> d = AsDict(array2[m]);
			int num9 = ToI(Get(d, "skin"), -1);
			int num10 = ToI(Get(d, "mesh"), -1);
			if (num9 >= 0 && num10 >= 0)
			{
				num6 = m;
				num7 = num10;
				num8 = num9;
				break;
			}
		}
		if (num6 < 0)
		{
			return null;
		}
		Dictionary<string, object> d2 = AsDict(array4[num8]);
		object[] array7 = Arr(d2, "joints");
		if (array7 == null || array7.Length == 0)
		{
			return null;
		}
		SkinData skinData = new SkinData();
		skinData.Count = array7.Length;
		skinData.Names = new string[skinData.Count];
		skinData.Parents = new int[skinData.Count];
		skinData.Bind = new float[skinData.Count * 16];
		Dictionary<int, int> dictionary2 = new Dictionary<int, int>();
		for (int n = 0; n < skinData.Count; n++)
		{
			dictionary2[ToI(array7[n])] = n;
		}
		float[] array8 = ReadFloats(dictionary, array, ToI(Get(d2, "inverseBindMatrices"), -1), 16);
		for (int num11 = 0; num11 < skinData.Count; num11++)
		{
			int num12 = ToI(array7[num11]);
			Dictionary<string, object> dictionary3 = ((num12 >= 0 && num12 < num5) ? AsDict(array2[num12]) : null);
			skinData.Names[num11] = ((dictionary3 == null) ? "" : ToS(Get(dictionary3, "name")));
			if (string.IsNullOrEmpty(skinData.Names[num11]))
			{
				skinData.Names[num11] = "bone_" + num12;
			}
			int num13 = ((num12 >= 0 && num12 < num5) ? array5[num12] : (-1));
			while (num13 >= 0 && !dictionary2.ContainsKey(num13))
			{
				num13 = array5[num13];
			}
			skinData.Parents[num11] = ((num13 >= 0) ? dictionary2[num13] : (-1));
			if (array8 != null && (num11 + 1) * 16 <= array8.Length)
			{
				float[] sourceArray = InverseAffine(array8, num11 * 16);
				Array.Copy(sourceArray, 0, skinData.Bind, num11 * 16, 16);
				continue;
			}
			float[] sourceArray2 = new float[16]
			{
				1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f,
				1f, 0f, 0f, 0f, 0f, 1f
			};
			Array.Copy(sourceArray2, 0, skinData.Bind, num11 * 16, 16);
		}
		skinData.MeshBind = WorldOf(num6, array5, array2, world, done);
		skinData.Mesh = new G3();
		List<int> list = new List<int>();
		List<float> list2 = new List<float>();
		Dictionary<string, object> d3 = AsDict(array3[num7]);
		object[] array9 = Arr(d3, "primitives");
		int num14 = 0;
		if (array9 != null)
		{
			for (int num15 = 0; num15 < array9.Length; num15++)
			{
				Dictionary<string, object> dictionary4 = AsDict(array9[num15]);
				if (dictionary4 == null || ToI(Get(dictionary4, "mode"), 4) != 4)
				{
					continue;
				}
				Dictionary<string, object> dictionary5 = AsDict(Get(dictionary4, "attributes"));
				if (dictionary5 == null)
				{
					continue;
				}
				float[] array10 = ReadFloats(dictionary, array, ToI(Get(dictionary5, "POSITION"), -1), 3);
				if (array10 == null || array10.Length == 0)
				{
					continue;
				}
				if (skinData.Mesh.Tex == null)
				{
					PickTexture(dictionary, array, dictionary4, skinData.Mesh);
				}
				float[] array11 = ReadFloats(dictionary, array, ToI(Get(dictionary5, "NORMAL"), -1), 3);
				float[] array12 = ReadFloats(dictionary, array, ToI(Get(dictionary5, "TEXCOORD_0"), -1), 2);
				int[] array13 = ReadIndices(dictionary, array, ToI(Get(dictionary4, "indices"), -1));
				int[] array14 = ReadIndices(dictionary, array, ToI(Get(dictionary5, "JOINTS_0"), -1));
				float[] array15 = ReadFloats(dictionary, array, ToI(Get(dictionary5, "WEIGHTS_0"), -1), 4);
				int num16 = array10.Length / 3;
				for (int num17 = 0; num17 < num16; num17++)
				{
					skinData.Mesh.P.Add(array10[num17 * 3]);
					skinData.Mesh.P.Add(array10[num17 * 3 + 1]);
					skinData.Mesh.P.Add(array10[num17 * 3 + 2]);
					if (array11 != null && array11.Length >= (num17 + 1) * 3)
					{
						float num18 = array11[num17 * 3];
						float num19 = array11[num17 * 3 + 1];
						float num20 = array11[num17 * 3 + 2];
						float num21 = (float)Math.Sqrt(num18 * num18 + num19 * num19 + num20 * num20);
						if (num21 < 1E-06f)
						{
							num18 = 0f;
							num19 = 1f;
							num20 = 0f;
							num21 = 1f;
						}
						skinData.Mesh.N.Add(num18 / num21);
						skinData.Mesh.N.Add(num19 / num21);
						skinData.Mesh.N.Add(num20 / num21);
					}
					else
					{
						skinData.Mesh.N.Add(0f);
						skinData.Mesh.N.Add(1f);
						skinData.Mesh.N.Add(0f);
					}
					if (array12 != null && array12.Length >= (num17 + 1) * 2)
					{
						skinData.Mesh.T.Add(array12[num17 * 2]);
						skinData.Mesh.T.Add(array12[num17 * 2 + 1]);
					}
					else
					{
						skinData.Mesh.T.Add(0f);
						skinData.Mesh.T.Add(0f);
					}
					float num22 = 0f;
					float[] array16 = new float[4];
					for (int num23 = 0; num23 < 4; num23++)
					{
						int num24 = num17 * 4 + num23;
						array16[num23] = ((array15 != null && num24 < array15.Length && array15[num24] > 0f) ? array15[num24] : 0f);
						num22 += array16[num23];
					}
					for (int num25 = 0; num25 < 4; num25++)
					{
						int num26 = num17 * 4 + num25;
						list.Add((array14 != null && num26 < array14.Length) ? array14[num26] : 0);
						list2.Add((num22 > 0f) ? (array16[num25] / num22) : 0f);
					}
				}
				if (array13 != null)
				{
					for (int num27 = 0; num27 + 2 < array13.Length; num27 += 3)
					{
						skinData.Mesh.I.Add(num14 + array13[num27]);
						skinData.Mesh.I.Add(num14 + array13[num27 + 1]);
						skinData.Mesh.I.Add(num14 + array13[num27 + 2]);
					}
				}
				else
				{
					for (int num28 = 0; num28 + 2 < num16; num28 += 3)
					{
						skinData.Mesh.I.Add(num14 + num28);
						skinData.Mesh.I.Add(num14 + num28 + 1);
						skinData.Mesh.I.Add(num14 + num28 + 2);
					}
				}
				num14 += num16;
			}
		}
		if (skinData.Mesh.P.Count == 0)
		{
			return null;
		}
		skinData.Joints = list.ToArray();
		skinData.Weights = list2.ToArray();
		return skinData;
	}

	private static float[] ReadFloats(Dictionary<string, object> root, byte[] bin, int accIndex, int comps)
	{
		if (accIndex < 0)
		{
			return null;
		}
		object[] array = Arr(root, "accessors");
		if (array == null || accIndex >= array.Length)
		{
			return null;
		}
		Dictionary<string, object> d = AsDict(array[accIndex]);
		int num = ToI(Get(d, "count"), 0);
		int num2 = ToI(Get(d, "componentType"), 5126);
		if (num <= 0)
		{
			return null;
		}
		int num3 = Components(Get(d, "type"));
		float[] array2 = new float[num * comps];
		int offset = 0;
		int stride = 0;
		byte[] array3 = Bin(root, bin, ToI(Get(d, "bufferView"), -1), out offset, out stride);
		if (array3 == null)
		{
			if (num2 == 5126)
			{
				return null;
			}
			return array2;
		}
		int num4 = ToI(Get(d, "byteOffset"), 0);
		int num5 = num2 switch
		{
			5123 => 2, 
			5125 => 4, 
			5126 => 4, 
			_ => 1, 
		};
		int num6 = num5 * num3;
		int num7 = ((stride > 0) ? stride : num6);
		for (int i = 0; i < num; i++)
		{
			int num8 = offset + num4 + i * num7;
			for (int j = 0; j < comps && j < num3; j++)
			{
				int num9 = num8 + j * num5;
				if (num9 + num5 > array3.Length)
				{
					break;
				}
				array2[i * comps + j] = Sample(array3, num9, num2);
			}
		}
		return array2;
	}

	private static int[] ReadIndices(Dictionary<string, object> root, byte[] bin, int accIndex)
	{
		if (accIndex < 0)
		{
			return null;
		}
		object[] array = Arr(root, "accessors");
		if (array == null || accIndex >= array.Length)
		{
			return null;
		}
		Dictionary<string, object> d = AsDict(array[accIndex]);
		int num = ToI(Get(d, "count"), 0);
		int num2 = ToI(Get(d, "componentType"), 5123);
		if (num <= 0)
		{
			return null;
		}
		int[] array2 = new int[num];
		int offset = 0;
		int stride = 0;
		byte[] array3 = Bin(root, bin, ToI(Get(d, "bufferView"), -1), out offset, out stride);
		if (array3 == null)
		{
			return null;
		}
		int num3 = ToI(Get(d, "byteOffset"), 0);
		int num4 = num2 switch
		{
			5123 => 2, 
			5125 => 4, 
			_ => 1, 
		};
		int num5 = ((stride > 0) ? stride : num4);
		for (int i = 0; i < num; i++)
		{
			int num6 = offset + num3 + i * num5;
			if (num6 + num4 > array3.Length)
			{
				break;
			}
			array2[i] = num2 switch
			{
				5123 => BitConverter.ToUInt16(array3, num6), 
				5125 => (int)BitConverter.ToUInt32(array3, num6), 
				_ => array3[num6], 
			};
		}
		return array2;
	}

	private static float Sample(byte[] raw, int at, int comp)
	{
		return comp switch
		{
			5126 => BitConverter.ToSingle(raw, at), 
			5125 => BitConverter.ToUInt32(raw, at), 
			5123 => (int)BitConverter.ToUInt16(raw, at), 
			5121 => (int)raw[at], 
			5122 => BitConverter.ToInt16(raw, at), 
			5120 => (sbyte)raw[at], 
			_ => 0f, 
		};
	}

	private static byte[] Bin(Dictionary<string, object> root, byte[] bin, int viewIndex, out int offset, out int stride)
	{
		offset = 0;
		stride = 0;
		if (viewIndex < 0)
		{
			return null;
		}
		object[] array = Arr(root, "bufferViews");
		if (array == null || viewIndex >= array.Length)
		{
			return null;
		}
		Dictionary<string, object> d = AsDict(array[viewIndex]);
		int num = ToI(Get(d, "buffer"), 0);
		offset = ToI(Get(d, "byteOffset"), 0);
		stride = ToI(Get(d, "byteStride"), 0);
		return (num == 0) ? bin : BufferBytes(root, num);
	}

	private static byte[] BufferBytes(Dictionary<string, object> root, int index)
	{
		object[] array = Arr(root, "buffers");
		if (array == null || index >= array.Length)
		{
			return new byte[0];
		}
		string text = ToS(Get(AsDict(array[index]), "uri"));
		if (string.IsNullOrEmpty(text) || text.IndexOf("base64,", StringComparison.Ordinal) < 0)
		{
			return new byte[0];
		}
		try
		{
			int startIndex = text.IndexOf("base64,", StringComparison.Ordinal) + 7;
			return Convert.FromBase64String(text.Substring(startIndex));
		}
		catch (Exception)
		{
			return new byte[0];
		}
	}

	private static int Components(object type)
	{
		return Convert.ToString(type) switch
		{
			"VEC3" => 3, 
			"VEC4" => 4, 
			"VEC2" => 2, 
			"MAT4" => 16, 
			_ => 1, 
		};
	}

	private static float[] LocalMatrix(Dictionary<string, object> node)
	{
		object[] array = Arr(node, "matrix");
		if (array != null && array.Length == 16)
		{
			float[] array2 = new float[16];
			for (int i = 0; i < 16; i++)
			{
				array2[i] = ToF(array[i]);
			}
			return array2;
		}
		float[] array3 = Vec3(node, "translation", 0f, 0f, 0f);
		float[] array4 = Vec4(node, "rotation", 0f, 0f, 0f, 1f);
		float[] array5 = Vec3(node, "scale", 1f, 1f, 1f);
		float num = array4[0];
		float num2 = array4[1];
		float num3 = array4[2];
		float num4 = array4[3];
		float num5 = num + num;
		float num6 = num2 + num2;
		float num7 = num3 + num3;
		float num8 = num * num5;
		float num9 = num * num6;
		float num10 = num * num7;
		float num11 = num2 * num6;
		float num12 = num2 * num7;
		float num13 = num3 * num7;
		float num14 = num4 * num5;
		float num15 = num4 * num6;
		float num16 = num4 * num7;
		return new float[16]
		{
			(1f - (num11 + num13)) * array5[0],
			(num9 + num16) * array5[0],
			(num10 - num15) * array5[0],
			0f,
			(num9 - num16) * array5[1],
			(1f - (num8 + num13)) * array5[1],
			(num12 + num14) * array5[1],
			0f,
			(num10 + num15) * array5[2],
			(num12 - num14) * array5[2],
			(1f - (num8 + num11)) * array5[2],
			0f,
			array3[0],
			array3[1],
			array3[2],
			1f
		};
	}

	private static float[] Mul(float[] a, float[] b)
	{
		float[] array = new float[16];
		for (int i = 0; i < 4; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				float num = 0f;
				for (int k = 0; k < 4; k++)
				{
					num += a[k * 4 + j] * b[i * 4 + k];
				}
				array[i * 4 + j] = num;
			}
		}
		return array;
	}

	private static float[] Vec3(Dictionary<string, object> d, string key, float dx, float dy, float dz)
	{
		object[] array = Arr(d, key);
		if (array == null || array.Length < 3)
		{
			return new float[3] { dx, dy, dz };
		}
		return new float[3]
		{
			ToF(array[0]),
			ToF(array[1]),
			ToF(array[2])
		};
	}

	private static float[] Vec4(Dictionary<string, object> d, string key, float dx, float dy, float dz, float dw)
	{
		object[] array = Arr(d, key);
		if (array == null || array.Length < 4)
		{
			return new float[4] { dx, dy, dz, dw };
		}
		return new float[4]
		{
			ToF(array[0]),
			ToF(array[1]),
			ToF(array[2]),
			ToF(array[3])
		};
	}

	public static object Get(Dictionary<string, object> d, string key)
	{
		if (d == null || !d.TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}

	public static Dictionary<string, object> AsDict(object o)
	{
		return o as Dictionary<string, object>;
	}

	public static object[] Arr(Dictionary<string, object> d, string key)
	{
		return Get(d, key) as object[];
	}

	public static int ToI(object o)
	{
		return ToI(o, 0);
	}

	public static int ToI(object o, int fallback)
	{
		if (o == null)
		{
			return fallback;
		}
		try
		{
			return Convert.ToInt32(o, CultureInfo.InvariantCulture);
		}
		catch (Exception)
		{
			return fallback;
		}
	}

	public static float ToF(object o)
	{
		if (o == null)
		{
			return 0f;
		}
		try
		{
			return Convert.ToSingle(o, CultureInfo.InvariantCulture);
		}
		catch (Exception)
		{
			return 0f;
		}
	}

	public static string ToS(object o)
	{
		if (o != null)
		{
			return Convert.ToString(o, CultureInfo.InvariantCulture);
		}
		return "";
	}
}
