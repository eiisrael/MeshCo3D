namespace MeshCo3D;

internal class Quad
{
	public int Groups;

	public float[] At = new float[4];

	public float CrossHalf;

	public float Belly = float.MaxValue;

	public float TopCenter = float.MinValue;

	public float TopFront = float.MinValue;

	public float TopBack = float.MinValue;

	public float FrontSign = 1f;
}
