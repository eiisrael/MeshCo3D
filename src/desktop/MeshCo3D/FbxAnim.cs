using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace MeshCo3D;

internal static class FbxAnim
{
	private class Node
	{
		public string Name = "";

		public List<object> Props = new List<object>();

		public List<Node> Kids = new List<Node>();
	}

	private const double TicksPerSecond = 46186158000.0;

	public static MixAnim Read(byte[] bytes, string name)
	{
		MixAnim mixAnim = new MixAnim();
		mixAnim.Name = (string.IsNullOrEmpty(name) ? "animacao" : name);
		if (bytes == null || bytes.Length < 27)
		{
			return mixAnim;
		}
		Node node = null;
		try
		{
			using MemoryStream memoryStream = new MemoryStream(bytes);
			using BinaryReader binaryReader = new BinaryReader(memoryStream);
			byte[] array = binaryReader.ReadBytes(23);
			if (array.Length < 23)
			{
				return mixAnim;
			}
			if (Encoding.ASCII.GetString(array, 0, 18) != "Kaydara FBX Binary")
			{
				return mixAnim;
			}
			uint num = binaryReader.ReadUInt32();
			bool wide = num >= 7500;
			node = new Node();
			while (memoryStream.Position < memoryStream.Length)
			{
				Node node2 = ReadNode(binaryReader, wide);
				if (node2 != null)
				{
					node.Kids.Add(node2);
					continue;
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Log.W("fbanim: FBX ilegível: " + ex.Message);
			return mixAnim;
		}
		Collect(node, mixAnim);
		return mixAnim;
	}

	private static Node ReadNode(BinaryReader r, bool wide)
	{
		if (r.BaseStream.Position + (wide ? 25 : 13) > r.BaseStream.Length)
		{
			return null;
		}
		long num = (long)(wide ? r.ReadUInt64() : r.ReadUInt32());
		long num2 = (long)(wide ? r.ReadUInt64() : r.ReadUInt32());
		long num3 = (long)(wide ? r.ReadUInt64() : r.ReadUInt32());
		byte b = r.ReadByte();
		if (num == 0 || b == 0)
		{
			return null;
		}
		if (r.BaseStream.Position + b > r.BaseStream.Length)
		{
			return null;
		}
		Node node = new Node();
		node.Name = Encoding.ASCII.GetString(r.ReadBytes(b));
		for (long num4 = 0L; num4 < num2; num4++)
		{
			node.Props.Add(ReadProp(r));
		}
		if (num3 < 0)
		{
			num3 = 0L;
		}
		while (r.BaseStream.Position < num)
		{
			Node node2 = ReadNode(r, wide);
			if (node2 == null)
			{
				break;
			}
			node.Kids.Add(node2);
		}
		if (num > r.BaseStream.Position && num <= r.BaseStream.Length)
		{
			r.BaseStream.Position = num;
		}
		return node;
	}

	private static object ReadProp(BinaryReader r)
	{
		char c = (char)r.ReadByte();
		switch (c)
		{
		case 'Y':
			return (long)r.ReadInt16();
		case 'I':
			return (long)r.ReadInt32();
		case 'F':
			return (double)r.ReadSingle();
		case 'D':
			return r.ReadDouble();
		case 'L':
			return r.ReadInt64();
		case 'C':
			return (long)r.ReadByte();
		case 'R':
		case 'S':
		{
			int count = r.ReadInt32();
			byte[] array = r.ReadBytes(count);
			if (c == 'S')
			{
				return Encoding.ASCII.GetString(array);
			}
			return array;
		}
		case 'f':
			return ReadFloats(r);
		case 'd':
			return ReadDoubles(r);
		case 'l':
			return ReadLongs(r, 8);
		case 'i':
			return ReadLongs(r, 4);
		case 'b':
			return ReadLongs(r, 1);
		default:
			throw new InvalidDataException("propriedade FBX desconhecida: " + c);
		}
	}

	private static byte[] ReadArray(BinaryReader r, int itemBytes)
	{
		int num = (int)r.ReadUInt32();
		int num2 = (int)r.ReadUInt32();
		int count = (int)r.ReadUInt32();
		byte[] array = r.ReadBytes(count);
		if (num2 != 1)
		{
			return array;
		}
		int num3 = num * itemBytes;
		if (num3 <= 0)
		{
			return new byte[0];
		}
		return Inflate(array, num3);
	}

	private static byte[] Inflate(byte[] zlib, int expected)
	{
		if (zlib == null || zlib.Length < 8)
		{
			return new byte[0];
		}
		byte[] array = new byte[expected];
		int i = 0;
		try
		{
			using MemoryStream stream = new MemoryStream(zlib, 2, zlib.Length - 6);
			using DeflateStream deflateStream = new DeflateStream(stream, CompressionMode.Decompress);
			int num;
			for (; i < expected; i += num)
			{
				num = deflateStream.Read(array, i, expected - i);
				if (num <= 0)
				{
					break;
				}
			}
		}
		catch (Exception)
		{
		}
		if (i == expected)
		{
			return array;
		}
		byte[] array2 = new byte[i];
		Array.Copy(array, array2, i);
		return array2;
	}

	private static float[] ReadFloats(BinaryReader r)
	{
		byte[] array = ReadArray(r, 4);
		float[] array2 = new float[array.Length / 4];
		for (int i = 0; i < array2.Length; i++)
		{
			array2[i] = BitConverter.ToSingle(array, i * 4);
		}
		return array2;
	}

	private static double[] ReadDoubles(BinaryReader r)
	{
		byte[] array = ReadArray(r, 8);
		double[] array2 = new double[array.Length / 8];
		for (int i = 0; i < array2.Length; i++)
		{
			array2[i] = BitConverter.ToDouble(array, i * 8);
		}
		return array2;
	}

	private static long[] ReadLongs(BinaryReader r, int itemBytes)
	{
		byte[] array = ReadArray(r, itemBytes);
		long[] array2 = new long[array.Length / itemBytes];
		for (int i = 0; i < array2.Length; i++)
		{
			switch (itemBytes)
			{
			case 8:
				array2[i] = BitConverter.ToInt64(array, i * 8);
				break;
			case 4:
				array2[i] = BitConverter.ToInt32(array, i * 4);
				break;
			default:
				array2[i] = array[i];
				break;
			}
		}
		return array2;
	}

	private static void Collect(Node root, MixAnim anim)
	{
		Node node = null;
		Node node2 = null;
		for (int i = 0; i < root.Kids.Count; i++)
		{
			if (root.Kids[i].Name == "Objects")
			{
				node = root.Kids[i];
			}
			else if (root.Kids[i].Name == "Connections")
			{
				node2 = root.Kids[i];
			}
		}
		if (node == null || node2 == null)
		{
			return;
		}
		Dictionary<long, string> dictionary = new Dictionary<long, string>();
		Dictionary<long, float[]> dictionary2 = new Dictionary<long, float[]>();
		Dictionary<long, float[]> dictionary3 = new Dictionary<long, float[]>();
		for (int j = 0; j < node.Kids.Count; j++)
		{
			Node node3 = node.Kids[j];
			if (node3.Props.Count < 2)
			{
				continue;
			}
			long key = AsLong(node3.Props[0]);
			string name = AsString(node3.Props[1]);
			if (node3.Name == "Model")
			{
				dictionary[key] = StripType(name);
			}
			else
			{
				if (!(node3.Name == "AnimationCurve"))
				{
					continue;
				}
				float[] array = null;
				float[] array2 = null;
				for (int k = 3; k < node3.Props.Count; k++)
				{
					if (node3.Props[k] is long[] ticks && array == null)
					{
						array = TicksToSeconds(ticks);
					}
					else if (node3.Props[k] is float[] array3 && array2 == null)
					{
						array2 = array3;
					}
				}
				for (int l = 0; l < node3.Kids.Count; l++)
				{
					Node node4 = node3.Kids[l];
					if (node4.Props.Count < 1)
					{
						continue;
					}
					if (node4.Name == "KeyTime" && array == null)
					{
						if (node4.Props[0] is long[] ticks2)
						{
							array = TicksToSeconds(ticks2);
						}
					}
					else if (node4.Name == "KeyValueFloat" && array2 == null)
					{
						array2 = node4.Props[0] as float[];
					}
				}
				if (array != null && array2 != null && array.Length == array2.Length)
				{
					dictionary2[key] = array;
					dictionary3[key] = array2;
				}
			}
		}
		Dictionary<long, long> dictionary4 = new Dictionary<long, long>();
		Dictionary<long, long> dictionary5 = new Dictionary<long, long>();
		Dictionary<long, int> dictionary6 = new Dictionary<long, int>();
		for (int m = 0; m < node2.Kids.Count; m++)
		{
			Node node5 = node2.Kids[m];
			if (node5.Props.Count >= 3 && !(AsString(node5.Props[0]) != "OP"))
			{
				long num = AsLong(node5.Props[1]);
				long num2 = AsLong(node5.Props[2]);
				string text = ((node5.Props.Count > 3) ? AsString(node5.Props[3]) : "");
				if (text == "Lcl Rotation")
				{
					dictionary4[num2] = num;
				}
				else if (text.Length == 3 && text[0] == 'd' && text[1] == '|')
				{
					dictionary5[num] = num2;
					dictionary6[num] = ((text[2] == 'Y') ? 1 : ((text[2] == 'Z') ? 2 : 0));
				}
			}
		}
		Dictionary<long, long[]> dictionary7 = new Dictionary<long, long[]>();
		foreach (KeyValuePair<long, long> item in dictionary5)
		{
			long key2 = item.Key;
			long value = item.Value;
			if (!dictionary7.TryGetValue(value, out var value2))
			{
				value2 = (dictionary7[value] = new long[3] { -1L, -1L, -1L });
			}
			if (dictionary6.TryGetValue(key2, out var value3))
			{
				value2[value3] = key2;
			}
		}
		Log.W("fbanim: " + dictionary.Count + " modelo(s), " + dictionary2.Count + " curva(s), " + dictionary4.Count + " nó(s) de rotação, " + node2.Kids.Count + " conexão(ões)");
		foreach (KeyValuePair<long, long> item2 in dictionary4)
		{
			if (!dictionary.TryGetValue(item2.Key, out var value4) || !dictionary7.TryGetValue(item2.Value, out var value5))
			{
				continue;
			}
			float[] array5 = null;
			float[][] array6 = new float[3][];
			for (int n = 0; n < 3; n++)
			{
				if (value5[n] >= 0 && dictionary2.TryGetValue(value5[n], out var value6) && dictionary3.TryGetValue(value5[n], out var value7) && value6.Length >= 2)
				{
					array6[n] = value7;
					if (array5 == null || value6.Length < array5.Length)
					{
						array5 = value6;
					}
				}
			}
			if (array5 == null)
			{
				continue;
			}
			int num3 = array5.Length;
			for (int num4 = 0; num4 < 3; num4++)
			{
				if (array6[num4] == null)
				{
					array6[num4] = new float[num3];
				}
				else if (array6[num4].Length != num3)
				{
					float[] array7 = new float[num3];
					int length = Math.Min(num3, array6[num4].Length);
					Array.Copy(array6[num4], array7, length);
					array6[num4] = array7;
				}
			}
			MixBone mixBone = new MixBone();
			mixBone.Name = value4;
			mixBone.Times = array5;
			mixBone.Rot = array6;
			anim.Bones.Add(mixBone);
			float num5 = array5[num3 - 1];
			if (num5 > anim.Duration)
			{
				anim.Duration = num5;
			}
		}
	}

	private static float[] TicksToSeconds(long[] ticks)
	{
		float[] array = new float[ticks.Length];
		for (int i = 0; i < ticks.Length; i++)
		{
			array[i] = (float)((double)ticks[i] / 46186158000.0);
		}
		return array;
	}

	private static string StripType(string name)
	{
		string text = name ?? "";
		int num = text.IndexOf('\0');
		if (num >= 0)
		{
			text = text.Substring(0, num);
		}
		int num2 = text.IndexOf("::", StringComparison.Ordinal);
		if (num2 >= 0)
		{
			text = text.Substring(num2 + 2);
		}
		return text.Trim();
	}

	private static long AsLong(object v)
	{
		if (v is long)
		{
			return (long)v;
		}
		if (v is double)
		{
			return (long)(double)v;
		}
		if (v is string s && long.TryParse(s, out var result))
		{
			return result;
		}
		return 0L;
	}

	private static string AsString(object v)
	{
		if (v is string result)
		{
			return result;
		}
		return "";
	}
}
