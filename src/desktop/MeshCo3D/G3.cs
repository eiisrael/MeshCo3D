using System.Collections.Generic;

namespace MeshCo3D;

internal class G3
{
	public List<float> P = new List<float>();

	public List<float> N = new List<float>();

	public List<float> T = new List<float>();

	public List<int> I = new List<int>();

	public byte[] Tex;

	public string TexName = "";

	public bool HasNormals => N.Count == P.Count;

	public bool HasUV => T.Count == P.Count / 3 * 2;

	public int Triangles => I.Count / 3;

	public void Bounds(out float[] min, out float[] max)
	{
		min = new float[3]
		{
			float.MaxValue,
			float.MaxValue,
			float.MaxValue
		};
		max = new float[3]
		{
			float.MinValue,
			float.MinValue,
			float.MinValue
		};
		for (int i = 0; i + 2 < P.Count; i += 3)
		{
			for (int j = 0; j < 3; j++)
			{
				float num = P[i + j];
				if (num < min[j])
				{
					min[j] = num;
				}
				if (num > max[j])
				{
					max[j] = num;
				}
			}
		}
		if (P.Count == 0)
		{
			min = new float[3];
			max = new float[3];
		}
	}
}
