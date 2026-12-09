using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Web.Script.Serialization;

namespace MeshCo3D;

internal static class Glb
{
	private static readonly JavaScriptSerializer Js;

	static Glb()
	{
		Js = new JavaScriptSerializer();
		Js.MaxJsonLength = int.MaxValue;
	}

	public static string ToGltfJson(byte[] buffer)
	{
		if (buffer == null || buffer.Length < 20)
		{
			throw new Exception("GLB inválido");
		}
		uint num = BitConverter.ToUInt32(buffer, 0);
		if (num != 1179937895)
		{
			throw new Exception("GLB inválido");
		}
		uint num2 = BitConverter.ToUInt32(buffer, 4);
		if (num2 != 2)
		{
			throw new Exception("só GLB versão 2");
		}
		int num3 = 12;
		byte[] array = null;
		string text = null;
		while (num3 + 8 <= buffer.Length)
		{
			uint num4 = BitConverter.ToUInt32(buffer, num3);
			uint num5 = BitConverter.ToUInt32(buffer, num3 + 4);
			int num6 = num3 + 8;
			if (num6 + (int)num4 > buffer.Length)
			{
				break;
			}
			switch (num5)
			{
			case 1313821514u:
				text = Encoding.UTF8.GetString(buffer, num6, (int)num4);
				break;
			case 5130562u:
				array = new byte[num4];
				Array.Copy(buffer, num6, array, 0, (int)num4);
				break;
			}
			num3 = num6 + (int)num4 + (int)((4 - num4 % 4) % 4);
		}
		if (text == null)
		{
			throw new Exception("chunk JSON não encontrado");
		}
		if (!(Js.DeserializeObject(text) is Dictionary<string, object> dictionary))
		{
			throw new Exception("JSON do GLB inválido");
		}
		if (array != null)
		{
			string value = "data:application/octet-stream;base64," + Convert.ToBase64String(array);
			object obj = (dictionary.ContainsKey("buffers") ? dictionary["buffers"] : null);
			object[] array2 = obj as object[];
			ArrayList arrayList = obj as ArrayList;
			Dictionary<string, object> dictionary2 = null;
			int num7 = array2?.Length ?? arrayList?.Count ?? 0;
			if (num7 > 0)
			{
				dictionary2 = ((array2 != null) ? array2[0] : arrayList[0]) as Dictionary<string, object>;
			}
			if (dictionary2 == null)
			{
				Dictionary<string, object> dictionary3 = new Dictionary<string, object>();
				dictionary3["byteLength"] = array.Length;
				dictionary3["uri"] = value;
				ArrayList arrayList2 = new ArrayList();
				arrayList2.Add(dictionary3);
				dictionary["buffers"] = arrayList2;
			}
			else
			{
				dictionary2["uri"] = value;
			}
		}
		return Js.Serialize(dictionary);
	}
}
