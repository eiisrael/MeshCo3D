using System.Globalization;

namespace MeshCo3D;

internal sealed class ArmPose
{
    public float ShoulderX;
    public float ShoulderY;
    public float ArmX;
    public float ArmY;
    public float ElbowX;
    public float ElbowY;
    public float HandX;
    public float HandY;
    public float Confidence;
    public float AngleDegrees;
    public float ElbowT = 0.54f;
    public bool Detected;
}

internal class Shape
{
    public float Height = 1f;
    public float CenterX;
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
    public ArmPose LeftArm;
    public ArmPose RightArm;

    public string Describe()
    {
        string arms = "";
        if (LeftArm != null && RightArm != null)
        {
            arms = " | bra\u00e7os E/D " +
                LeftArm.AngleDegrees.ToString("0", CultureInfo.InvariantCulture) + "\u00b0/" +
                RightArm.AngleDegrees.ToString("0", CultureInfo.InvariantCulture) + "\u00b0" +
                (LeftArm.Detected && RightArm.Detected ? " (geometria)" : " (estimativa)");
        }

        return "silhueta: ombro " + P(ShoulderX) +
            " | quadril " + P(HipsY) +
            " | joelho " + P(KneeY) +
            " | tornozelo " + P(AnkleY) +
            " | " + (ArmsOut ? "T-pose" : "pose dos bra\u00e7os analisada") + arms;
    }

    private string P(float v)
    {
        return (v * 100f).ToString("0", CultureInfo.InvariantCulture) + "% da altura";
    }
}
