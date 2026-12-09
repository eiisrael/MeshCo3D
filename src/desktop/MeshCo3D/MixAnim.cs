using System;
using System.Collections.Generic;
using System.Text;

namespace MeshCo3D;

internal class MixAnim
{
	public string Name = "animacao";

	public float Duration;

	public List<MixBone> Bones = new List<MixBone>();

	public MixBone Find(string bone)
	{
		if (string.IsNullOrEmpty(bone) || Bones.Count == 0)
		{
			return null;
		}
		string text = Label(bone);
		for (int i = 0; i < Bones.Count; i++)
		{
			if (string.Equals(Bones[i].Name, bone, StringComparison.OrdinalIgnoreCase))
			{
				return Bones[i];
			}
		}
		for (int j = 0; j < Bones.Count; j++)
		{
			if (Label(Bones[j].Name) == text)
			{
				return Bones[j];
			}
		}
		return null;
	}

	public static string Label(string name)
	{
		string text = (name ?? "").Trim();
		int num = text.LastIndexOf(':');
		if (num >= 0)
		{
			text = text.Substring(num + 1);
		}
		StringBuilder stringBuilder = new StringBuilder(text.Length);
		foreach (char c in text)
		{
			if (c >= 'A' && c <= 'Z')
			{
				stringBuilder.Append((char)(c + 32));
			}
			else if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
			{
				stringBuilder.Append(c);
			}
		}
		return stringBuilder.ToString();
	}
}
