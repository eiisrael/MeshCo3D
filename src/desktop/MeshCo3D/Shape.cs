using System.Globalization;

namespace MeshCo3D;

internal class Shape
{
	public float Height = 1f;

	public float HipsY = 0.55f;

	public float KneeY = 0.28f;

	public float AnkleY = 0.05f;

	public float ToeZ;

	public float ArmY = 0.85f;

	public float HandX = 0.55f;

	public float ArmX = 0.16f;

	public float ShoulderX = 0.055f;

	public float NeckY = 0.86f;

	public float HeadY = 0.9f;

	public float HeadTopY = 1f;

	public float LegX = 0.09f;

	public float TorsoHalf;

	public bool ArmsOut;

	public bool Valid;

	public string Describe()
	{
		return "silhueta: ombro " + P(ShoulderX) + " · mão " + P(HandX) + " · quadril " + P(HipsY) + " · joelho " + P(KneeY) + " · tornozelo " + P(AnkleY) + " · " + (ArmsOut ? "T-pose" : "braços não abertos");
	}

	private string P(float v)
	{
		return (v * 100f).ToString("0", CultureInfo.InvariantCulture) + "% da altura";
	}
}
