using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MeshCo3D;

internal static class Fbx
{
	private const int GeometryId = 100000;

	private const int ModelId = 100001;

	private const int SkinId = 100002;

	private const int MaterialId = 400000;

	private const int TextureId = 400001;

	private const int VideoId = 400002;

	private const int StackId = 600000;

	private const int LayerId = 600001;

	private const int CurveNodeId = 700000;

	private const int CurveId = 710000;

	private const double TicksPerSecond = 46186158000.0;

	private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

	private static void L(StringBuilder s, int tabs, string text)
	{
		for (int i = 0; i < tabs; i++)
		{
			s.Append('\t');
		}
		s.Append(text).Append('\n');
	}

	public static byte[] Build(G3 mesh, string name, List<RigBone> bones)
	{
		return Build(mesh, name, bones, null);
	}

	public static byte[] Build(G3 mesh, string name, List<RigBone> bones, MixAnim anim)
	{
		StringBuilder stringBuilder = new StringBuilder(1048576);
		string name2 = (name ?? "modelo").Replace("\"", "'");
		int num = bones?.Count ?? 0;
		bool flag = num > 0;
		byte[] tex = mesh.Tex;
		bool flag2 = tex != null && tex.Length > 0;
		string texName = (string.IsNullOrEmpty(mesh.TexName) ? "textura.png" : mesh.TexName);
		L(stringBuilder, 0, "; FBX 7.4.0 project file");
		L(stringBuilder, 0, "; --------------------------------------------------------------------");
		L(stringBuilder, 0, "");
		L(stringBuilder, 0, "FBXHeaderExtension:  {");
		L(stringBuilder, 1, "FBXHeaderVersion: 1003");
		L(stringBuilder, 1, "FBXVersion: 7400");
		L(stringBuilder, 1, "Creator: \"MeshCo3D\"");
		L(stringBuilder, 0, "}");
		L(stringBuilder, 0, "GlobalSettings:  {");
		L(stringBuilder, 1, "Version: 1000");
		L(stringBuilder, 1, "Properties70:  {");
		L(stringBuilder, 2, "P: \"UpAxis\", \"int\", \"Integer\", \"\",1");
		L(stringBuilder, 2, "P: \"UpAxisSign\", \"int\", \"Integer\", \"\",1");
		L(stringBuilder, 2, "P: \"FrontAxis\", \"int\", \"Integer\", \"\",2");
		L(stringBuilder, 2, "P: \"FrontAxisSign\", \"int\", \"Integer\", \"\",1");
		L(stringBuilder, 2, "P: \"CoordAxis\", \"int\", \"Integer\", \"\",0");
		L(stringBuilder, 2, "P: \"CoordAxisSign\", \"int\", \"Integer\", \"\",1");
		L(stringBuilder, 2, "P: \"OriginalUpAxis\", \"int\", \"Integer\", \"\",1");
		L(stringBuilder, 2, "P: \"UnitScaleFactor\", \"double\", \"Number\", \"\",100");
		L(stringBuilder, 2, "P: \"OriginalUnitScaleFactor\", \"double\", \"Number\", \"\",100");
		L(stringBuilder, 1, "}");
		L(stringBuilder, 0, "}");
		MixBone[] array = null;
		int num2 = 0;
		if (anim != null && flag)
		{
			array = new MixBone[num];
			for (int i = 0; i < num; i++)
			{
				array[i] = anim.Find(bones[i].Name);
				if (array[i] != null)
				{
					num2++;
				}
			}
			if (num2 == 0)
			{
				anim = null;
				array = null;
			}
		}
		bool flag3 = anim != null && num2 > 0;
		int num3 = 1 + (flag ? num : 0);
		int num4 = (flag ? (1 + num) : 0);
		int num5 = (flag3 ? (2 + num2 + num2 * 3) : 0);
		L(stringBuilder, 0, "Definitions:  {");
		L(stringBuilder, 1, "Version: 100");
		L(stringBuilder, 1, "Count: " + (1 + num3 + num4 + 1 + (flag2 ? 3 : 0) + num5));
		L(stringBuilder, 1, "ObjectType: \"GlobalSettings\" {");
		L(stringBuilder, 2, "Count: 1");
		L(stringBuilder, 1, "}");
		L(stringBuilder, 1, "ObjectType: \"Model\" {");
		L(stringBuilder, 2, "Count: " + num3);
		L(stringBuilder, 1, "}");
		L(stringBuilder, 1, "ObjectType: \"Geometry\" {");
		L(stringBuilder, 2, "Count: 1");
		L(stringBuilder, 1, "}");
		L(stringBuilder, 1, "ObjectType: \"Pose\" {");
		L(stringBuilder, 2, "Count: 1");
		L(stringBuilder, 1, "}");
		if (flag)
		{
			L(stringBuilder, 1, "ObjectType: \"Deformer\" {");
			L(stringBuilder, 2, "Count: " + num4);
			L(stringBuilder, 1, "}");
		}
		if (flag2)
		{
			L(stringBuilder, 1, "ObjectType: \"Material\" {");
			L(stringBuilder, 2, "Count: 1");
			L(stringBuilder, 1, "}");
			L(stringBuilder, 1, "ObjectType: \"Texture\" {");
			L(stringBuilder, 2, "Count: 1");
			L(stringBuilder, 1, "}");
			L(stringBuilder, 1, "ObjectType: \"Video\" {");
			L(stringBuilder, 2, "Count: 1");
			L(stringBuilder, 1, "}");
		}
		if (flag3)
		{
			L(stringBuilder, 1, "ObjectType: \"AnimationStack\" {");
			L(stringBuilder, 2, "Count: 1");
			L(stringBuilder, 1, "}");
			L(stringBuilder, 1, "ObjectType: \"AnimationLayer\" {");
			L(stringBuilder, 2, "Count: 1");
			L(stringBuilder, 1, "}");
			L(stringBuilder, 1, "ObjectType: \"AnimationCurveNode\" {");
			L(stringBuilder, 2, "Count: " + num2);
			L(stringBuilder, 1, "}");
			L(stringBuilder, 1, "ObjectType: \"AnimationCurve\" {");
			L(stringBuilder, 2, "Count: " + num2 * 3);
			L(stringBuilder, 1, "}");
		}
		L(stringBuilder, 0, "}");
		L(stringBuilder, 0, "Objects:  {");
		WriteGeometry(stringBuilder, mesh, name2, flag2);
		WriteModel(stringBuilder, 100001, name2, "Mesh");
		if (flag2)
		{
			WriteMaterial(stringBuilder, texName, tex);
		}
		WriteBindPose(stringBuilder, bones, num);
		if (flag)
		{
			L(stringBuilder, 1, "Deformer: " + 100002 + ", \"Deformer::Skin\", \"Skin\" {");
			L(stringBuilder, 2, "Version: 101");
			L(stringBuilder, 2, "Link_DeformAcuracy: 50");
			L(stringBuilder, 1, "}");
			List<int>[] array2 = Rig.Skinning(mesh, bones, out var weights);
			for (int j = 0; j < num; j++)
			{
				WriteBoneModel(stringBuilder, 200000 + j, bones, j);
				WriteCluster(stringBuilder, 300000 + j, bones[j].Name, array2[j], weights[j], bones[j]);
			}
		}
		if (flag3)
		{
			WriteAnimation(stringBuilder, array, anim);
		}
		L(stringBuilder, 0, "}");
		L(stringBuilder, 0, "Connections:  {");
		L(stringBuilder, 1, "C: \"OO\"," + 100001 + ",0");
		L(stringBuilder, 1, "C: \"OO\"," + 100000 + "," + 100001);
		if (flag2)
		{
			L(stringBuilder, 1, "C: \"OO\"," + 400000 + "," + 100001);
			L(stringBuilder, 1, "C: \"OP\"," + 400001 + "," + 400000 + ", \"DiffuseColor\"");
			L(stringBuilder, 1, "C: \"OO\"," + 400002 + "," + 400001);
		}
		if (flag)
		{
			L(stringBuilder, 1, "C: \"OO\"," + 100002 + "," + 100000);
			for (int k = 0; k < num; k++)
			{
				int num6 = 200000 + k;
				int num7 = 300000 + k;
				L(stringBuilder, 1, "C: \"OO\"," + num7 + "," + 100002);
				L(stringBuilder, 1, "C: \"OO\"," + num6 + "," + num7);
				L(stringBuilder, 1, "C: \"OO\"," + num6 + "," + ((bones[k].Parent >= 0) ? (200000 + bones[k].Parent).ToString(Inv) : "0"));
			}
		}
		if (flag3)
		{
			L(stringBuilder, 1, "C: \"OO\"," + 600001 + "," + 600000);
			for (int l = 0; l < array.Length; l++)
			{
				if (array[l] != null)
				{
					int num8 = 700000 + l;
					L(stringBuilder, 1, "C: \"OO\"," + num8 + "," + 600001);
					L(stringBuilder, 1, "C: \"OP\"," + num8 + "," + (200000 + l) + ", \"Lcl Rotation\"");
					for (int m = 0; m < 3; m++)
					{
						L(stringBuilder, 1, string.Concat("C: \"OP\",", 710000 + l * 3 + m, ",", num8, ", \"d|", m switch
						{
							1 => (object)"Y", 
							0 => "X", 
							_ => "Z", 
						}, "\""));
					}
				}
			}
		}
		L(stringBuilder, 0, "}");
		L(stringBuilder, 0, "Takes:  {");
		L(stringBuilder, 1, "Current: \"" + (flag3 ? "Take 001" : "") + "\"");
		if (flag3)
		{
			string text = Ticks(anim.Duration);
			L(stringBuilder, 1, "Take: \"Take 001\" {");
			L(stringBuilder, 2, "FileName: \"Take 001.tak\"");
			L(stringBuilder, 2, "LocalTime: 0," + text);
			L(stringBuilder, 2, "ReferenceTime: 0," + text);
			L(stringBuilder, 1, "}");
		}
		L(stringBuilder, 0, "}");
		return Encoding.ASCII.GetBytes(stringBuilder.ToString());
	}

	private static void WriteGeometry(StringBuilder s, G3 mesh, string name, bool useTex)
	{
		L(s, 1, "Geometry: " + 100000 + ", \"Geometry::" + name + "\", \"Mesh\" {");
		L(s, 2, "Vertices: *" + mesh.P.Count + " {");
		L(s, 3, "a: " + Floats(mesh.P));
		L(s, 2, "}");
		L(s, 2, "PolygonVertexIndex: *" + mesh.I.Count + " {");
		StringBuilder stringBuilder = new StringBuilder(mesh.I.Count * 6);
		for (int i = 0; i < mesh.I.Count; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append(',');
			}
			stringBuilder.Append((i % 3 == 2) ? (~mesh.I[i]).ToString(Inv) : mesh.I[i].ToString(Inv));
		}
		L(s, 3, "a: " + stringBuilder);
		L(s, 2, "}");
		L(s, 2, "GeometryVersion: 124");
		L(s, 2, "LayerElementNormal: 0 {");
		L(s, 3, "Version: 101");
		L(s, 3, "Name: \"\"");
		L(s, 3, "MappingInformationType: \"ByPolygonVertex\"");
		L(s, 3, "ReferenceInformationType: \"Direct\"");
		L(s, 3, "Normals: *" + mesh.I.Count * 3 + " {");
		StringBuilder stringBuilder2 = new StringBuilder(mesh.I.Count * 24);
		for (int j = 0; j < mesh.I.Count; j++)
		{
			if (j > 0)
			{
				stringBuilder2.Append(',');
			}
			int num = mesh.I[j] * 3;
			stringBuilder2.Append(N(mesh.N[num])).Append(',').Append(N(mesh.N[num + 1]))
				.Append(',')
				.Append(N(mesh.N[num + 2]));
		}
		L(s, 4, "a: " + stringBuilder2);
		L(s, 3, "}");
		L(s, 2, "}");
		L(s, 2, "LayerElementUV: 0 {");
		L(s, 3, "Version: 101");
		L(s, 3, "Name: \"UVChannel_1\"");
		L(s, 3, "MappingInformationType: \"ByPolygonVertex\"");
		L(s, 3, "ReferenceInformationType: \"IndexToDirect\"");
		L(s, 3, "UV: *" + mesh.I.Count * 2 + " {");
		StringBuilder stringBuilder3 = new StringBuilder(mesh.I.Count * 16);
		for (int k = 0; k < mesh.I.Count; k++)
		{
			if (k > 0)
			{
				stringBuilder3.Append(',');
			}
			int num2 = mesh.I[k] * 2;
			stringBuilder3.Append(N(mesh.T[num2])).Append(',').Append(N(mesh.T[num2 + 1]));
		}
		L(s, 4, "a: " + stringBuilder3);
		L(s, 3, "}");
		L(s, 3, "UVIndex: *" + mesh.I.Count + " {");
		StringBuilder stringBuilder4 = new StringBuilder(mesh.I.Count * 6);
		for (int l = 0; l < mesh.I.Count; l++)
		{
			if (l > 0)
			{
				stringBuilder4.Append(',');
			}
			stringBuilder4.Append(l.ToString(Inv));
		}
		L(s, 4, "a: " + stringBuilder4);
		L(s, 3, "}");
		L(s, 2, "}");
		if (useTex)
		{
			L(s, 2, "LayerElementMaterial: 0 {");
			L(s, 3, "Version: 101");
			L(s, 3, "Name: \"\"");
			L(s, 3, "MappingInformationType: \"AllSame\"");
			L(s, 3, "ReferenceInformationType: \"IndexToDirect\"");
			L(s, 3, "Materials: *1 {");
			L(s, 4, "a: 0");
			L(s, 3, "}");
			L(s, 2, "}");
		}
		L(s, 2, "Layer: 0 {");
		L(s, 3, "Version: 100");
		L(s, 3, "LayerElement:  {");
		L(s, 4, "Type: \"LayerElementNormal\"");
		L(s, 4, "TypedIndex: 0");
		L(s, 3, "}");
		L(s, 3, "LayerElement:  {");
		L(s, 4, "Type: \"LayerElementUV\"");
		L(s, 4, "TypedIndex: 0");
		L(s, 3, "}");
		if (useTex)
		{
			L(s, 3, "LayerElement:  {");
			L(s, 4, "Type: \"LayerElementMaterial\"");
			L(s, 4, "TypedIndex: 0");
			L(s, 3, "}");
		}
		L(s, 2, "}");
		L(s, 1, "}");
	}

	private static void WriteModel(StringBuilder s, int id, string name, string type)
	{
		L(s, 1, "Model: " + id + ", \"Model::" + name + "\", \"" + type + "\" {");
		L(s, 2, "Version: 232");
		L(s, 2, "Properties70:  {");
		L(s, 3, "P: \"DefaultAttributeIndex\", \"int\", \"Integer\", \"\",0");
		L(s, 2, "}");
		if (type == "Mesh")
		{
			L(s, 2, "Shading: T");
			L(s, 2, "Culling: \"CullingOff\"");
		}
		L(s, 1, "}");
	}

	private static void WriteBoneModel(StringBuilder s, int id, List<RigBone> bones, int i)
	{
		RigBone rigBone = bones[i];
		float num = ((rigBone.Parent >= 0) ? bones[rigBone.Parent].X : 0f);
		float num2 = ((rigBone.Parent >= 0) ? bones[rigBone.Parent].Y : 0f);
		float num3 = ((rigBone.Parent >= 0) ? bones[rigBone.Parent].Z : 0f);
		L(s, 1, "Model: " + id + ", \"Model::" + rigBone.Name.Replace("\"", "'") + "\", \"LimbNode\" {");
		L(s, 2, "Version: 232");
		L(s, 2, "Properties70:  {");
		L(s, 3, "P: \"InheritType\", \"enum\", \"\", \"\",1");
		L(s, 3, "P: \"Lcl Translation\", \"Lcl Translation\", \"\", \"A\"," + N(rigBone.X - num) + "," + N(rigBone.Y - num2) + "," + N(rigBone.Z - num3));
		L(s, 3, "P: \"Lcl Rotation\", \"Lcl Rotation\", \"\", \"A\",0,0,0");
		L(s, 3, "P: \"Lcl Scaling\", \"Lcl Scaling\", \"\", \"A\",1,1,1");
		L(s, 2, "}");
		L(s, 1, "}");
	}

	private static void WriteBindPose(StringBuilder s, List<RigBone> bones, int boneCount)
	{
		L(s, 1, "Pose: 500000, \"BindPose\", \"BindPose\" {");
		L(s, 2, "Type: \"BindPose\"");
		L(s, 2, "Version: 100");
		L(s, 2, "NbPoseNodes: " + (boneCount + 1));
		L(s, 2, "PoseNode:  {");
		L(s, 3, "Node: " + 100001);
		L(s, 3, "Matrix: *16 {");
		L(s, 4, "a: " + Matrix(0f, 0f, 0f));
		L(s, 3, "}");
		L(s, 2, "}");
		for (int i = 0; i < boneCount; i++)
		{
			RigBone rigBone = bones[i];
			L(s, 2, "PoseNode:  {");
			L(s, 3, "Node: " + (200000 + i));
			L(s, 3, "Matrix: *16 {");
			L(s, 4, "a: " + Matrix(rigBone.X, rigBone.Y, rigBone.Z));
			L(s, 3, "}");
			L(s, 2, "}");
		}
		L(s, 1, "}");
	}

	private static void WriteMaterial(StringBuilder s, string texName, byte[] tex)
	{
		L(s, 1, "Material: " + 400000 + ", \"Material::material\", \"\" {");
		L(s, 2, "Version: 102");
		L(s, 2, "ShadingModel: \"phong\"");
		L(s, 2, "MultiLayer: 0");
		L(s, 2, "Properties70:  {");
		L(s, 3, "P: \"DiffuseColor\", \"Color\", \"\", \"A\",1,1,1");
		L(s, 3, "P: \"DiffuseFactor\", \"Number\", \"\", \"A\",1");
		L(s, 3, "P: \"AmbientColor\", \"Color\", \"\", \"A\",0,0,0");
		L(s, 3, "P: \"SpecularColor\", \"Color\", \"\", \"A\",0,0,0");
		L(s, 3, "P: \"SpecularFactor\", \"Number\", \"\", \"A\",0");
		L(s, 3, "P: \"ShininessExponent\", \"Number\", \"\", \"A\",2");
		L(s, 3, "P: \"EmissiveColor\", \"Color\", \"\", \"A\",0,0,0");
		L(s, 3, "P: \"Opacity\", \"Number\", \"\", \"A\",1");
		L(s, 2, "}");
		L(s, 1, "}");
		L(s, 1, "Texture: " + 400001 + ", \"Texture::" + texName + "\", \"\" {");
		L(s, 2, "Type: \"TextureVideoClip\"");
		L(s, 2, "Version: 202");
		L(s, 2, "TextureName: \"Texture::" + texName + "\"");
		L(s, 2, "Media: \"Video::" + texName + "\"");
		L(s, 2, "FileName: \"" + texName + "\"");
		L(s, 2, "RelativeFilename: \"" + texName + "\"");
		L(s, 2, "ModelUVTranslation: 0,0");
		L(s, 2, "ModelUVScaling: 1,1");
		L(s, 2, "Texture_Alpha_Source: \"None\"");
		L(s, 2, "Cropping: 0,0,0,0");
		L(s, 1, "}");
		L(s, 1, "Video: " + 400002 + ", \"Video::" + texName + "\", \"Clip\" {");
		L(s, 2, "Type: \"Clip\"");
		L(s, 2, "Properties70:  {");
		L(s, 3, "P: \"Path\", \"KString\", \"XRefUrl\", \"\", \"" + texName + "\"");
		L(s, 2, "}");
		L(s, 2, "UseMipMap: 0");
		L(s, 2, "Filename: \"" + texName + "\"");
		L(s, 2, "RelativeFilename: \"" + texName + "\"");
		L(s, 2, "Content: \"" + Convert.ToBase64String(tex) + "\"");
		L(s, 1, "}");
	}

	private static void WriteCluster(StringBuilder s, int id, string boneName, List<int> indexes, List<float> weights, RigBone bone)
	{
		L(s, 1, "Deformer: " + id + ", \"SubDeformer::" + boneName.Replace("\"", "'") + "\", \"Cluster\" {");
		L(s, 2, "Version: 100");
		L(s, 2, "UserData: \"\"");
		StringBuilder stringBuilder = new StringBuilder(indexes.Count * 6);
		for (int i = 0; i < indexes.Count; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append(',');
			}
			stringBuilder.Append(indexes[i].ToString(Inv));
		}
		L(s, 2, "Indexes: *" + indexes.Count + " {");
		L(s, 3, "a: " + stringBuilder);
		L(s, 2, "}");
		StringBuilder stringBuilder2 = new StringBuilder(weights.Count * 8);
		for (int j = 0; j < weights.Count; j++)
		{
			if (j > 0)
			{
				stringBuilder2.Append(',');
			}
			stringBuilder2.Append(N(weights[j]));
		}
		L(s, 2, "Weights: *" + weights.Count + " {");
		L(s, 3, "a: " + stringBuilder2);
		L(s, 2, "}");
		L(s, 2, "Transform: *16 {");
		L(s, 3, "a: " + Matrix(0f, 0f, 0f));
		L(s, 2, "}");
		L(s, 2, "TransformLink: *16 {");
		L(s, 3, "a: " + Matrix(bone.X, bone.Y, bone.Z));
		L(s, 2, "}");
		L(s, 1, "}");
	}

	private static void WriteAnimation(StringBuilder s, MixBone[] animOf, MixAnim anim)
	{
		L(s, 1, "AnimationStack: " + 600000 + ", \"AnimStack::Take 001\", \"\" {");
		L(s, 2, "Properties70:  {");
		L(s, 3, "P: \"LocalStop\", \"KTime\", \"Time\", \"\", " + Ticks(anim.Duration));
		L(s, 2, "}");
		L(s, 1, "}");
		L(s, 1, "AnimationLayer: " + 600001 + ", \"AnimLayer::BaseLayer\", \"\" {");
		L(s, 1, "}");
		for (int i = 0; i < animOf.Length; i++)
		{
			if (animOf[i] != null)
			{
				WriteCurveNode(s, 700000 + i);
				for (int j = 0; j < 3; j++)
				{
					WriteCurve(s, 710000 + i * 3 + j, animOf[i], j);
				}
			}
		}
	}

	private static void WriteCurveNode(StringBuilder s, int id)
	{
		L(s, 1, "AnimationCurveNode: " + id + ", \"AnimCurveNode::T\", \"\" {");
		L(s, 2, "Properties70:  {");
		L(s, 3, "P: \"d|X\", \"Number\", \"\", \"A\",0");
		L(s, 3, "P: \"d|Y\", \"Number\", \"\", \"A\",0");
		L(s, 3, "P: \"d|Z\", \"Number\", \"\", \"A\",0");
		L(s, 2, "}");
		L(s, 1, "}");
	}

	private static void WriteCurve(StringBuilder s, int id, MixBone bone, int axis)
	{
		int num = bone.Times.Length;
		StringBuilder stringBuilder = new StringBuilder(num * 18);
		StringBuilder stringBuilder2 = new StringBuilder(num * 10);
		for (int i = 0; i < num; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append(',');
				stringBuilder2.Append(',');
			}
			stringBuilder.Append(Ticks(bone.Times[i]));
			float v = ((bone.Rot[axis] != null && i < bone.Rot[axis].Length) ? bone.Rot[axis][i] : 0f);
			stringBuilder2.Append(N(v));
		}
		L(s, 1, "AnimationCurve: " + id + ", \"AnimCurve::\", \"\" {");
		L(s, 2, "Default: 0");
		L(s, 2, "KeyVer: 4009");
		L(s, 2, "KeyTime: *" + num + " {");
		L(s, 3, "a: " + stringBuilder);
		L(s, 2, "}");
		L(s, 2, "KeyValueFloat: *" + num + " {");
		L(s, 3, "a: " + stringBuilder2);
		L(s, 2, "}");
		L(s, 2, "KeyAttrFlags: *1 {");
		L(s, 3, "a: 24840");
		L(s, 2, "}");
		L(s, 2, "KeyAttrDataFloat: *4 {");
		L(s, 3, "a: 0,0,218434821,0");
		L(s, 2, "}");
		L(s, 2, "KeyAttrRefCount: *1 {");
		L(s, 3, "a: " + num);
		L(s, 2, "}");
		L(s, 1, "}");
	}

	public static byte[] BuildSkin(G3 mesh, string name, SkinData skin, MixAnim anim)
	{
		StringBuilder stringBuilder = new StringBuilder(1048576);
		string name2 = (name ?? "modelo").Replace("\"", "'");
		int num = skin?.Count ?? 0;
		bool flag = num > 0;
		byte[] tex = mesh.Tex;
		bool flag2 = tex != null && tex.Length > 0;
		string texName = (string.IsNullOrEmpty(mesh.TexName) ? "textura.png" : mesh.TexName);
		L(stringBuilder, 0, "; FBX 7.4.0 project file");
		L(stringBuilder, 0, "; --------------------------------------------------------------------");
		L(stringBuilder, 0, "");
		L(stringBuilder, 0, "FBXHeaderExtension:  {");
		L(stringBuilder, 1, "FBXHeaderVersion: 1003");
		L(stringBuilder, 1, "FBXVersion: 7400");
		L(stringBuilder, 1, "Creator: \"MeshCo3D\"");
		L(stringBuilder, 0, "}");
		L(stringBuilder, 0, "GlobalSettings:  {");
		L(stringBuilder, 1, "Version: 1000");
		L(stringBuilder, 1, "Properties70:  {");
		L(stringBuilder, 2, "P: \"UpAxis\", \"int\", \"Integer\", \"\",1");
		L(stringBuilder, 2, "P: \"UpAxisSign\", \"int\", \"Integer\", \"\",1");
		L(stringBuilder, 2, "P: \"FrontAxis\", \"int\", \"Integer\", \"\",2");
		L(stringBuilder, 2, "P: \"FrontAxisSign\", \"int\", \"Integer\", \"\",1");
		L(stringBuilder, 2, "P: \"CoordAxis\", \"int\", \"Integer\", \"\",0");
		L(stringBuilder, 2, "P: \"CoordAxisSign\", \"int\", \"Integer\", \"\",1");
		L(stringBuilder, 2, "P: \"OriginalUpAxis\", \"int\", \"Integer\", \"\",1");
		L(stringBuilder, 2, "P: \"UnitScaleFactor\", \"double\", \"Number\", \"\",100");
		L(stringBuilder, 2, "P: \"OriginalUnitScaleFactor\", \"double\", \"Number\", \"\",100");
		L(stringBuilder, 1, "}");
		L(stringBuilder, 0, "}");
		MixBone[] array = null;
		int num2 = 0;
		if (anim != null && flag)
		{
			array = new MixBone[num];
			for (int i = 0; i < num; i++)
			{
				array[i] = anim.Find(skin.Names[i]);
				if (array[i] != null)
				{
					num2++;
				}
			}
			if (num2 == 0)
			{
				anim = null;
				array = null;
			}
		}
		bool flag3 = anim != null && num2 > 0;
		bool[] array2 = new bool[num];
		if (flag && skin.Joints != null)
		{
			for (int j = 0; j < skin.Joints.Length; j++)
			{
				int num3 = skin.Joints[j];
				if (num3 >= 0 && num3 < num && skin.Weights[j] > 0f)
				{
					array2[num3] = true;
				}
			}
		}
		int num4 = 0;
		for (int k = 0; k < num; k++)
		{
			if (array2[k])
			{
				num4++;
			}
		}
		int num5 = 1 + num;
		int num6 = (flag ? (1 + num) : 0);
		int num7 = (flag3 ? (2 + num2 + num2 * 3) : 0);
		L(stringBuilder, 0, "Definitions:  {");
		L(stringBuilder, 1, "Version: 100");
		L(stringBuilder, 1, "Count: " + (1 + num5 + num6 + 1 + (flag2 ? 3 : 0) + num7));
		L(stringBuilder, 1, "ObjectType: \"GlobalSettings\" {");
		L(stringBuilder, 2, "Count: 1");
		L(stringBuilder, 1, "}");
		L(stringBuilder, 1, "ObjectType: \"Model\" {");
		L(stringBuilder, 2, "Count: " + num5);
		L(stringBuilder, 1, "}");
		L(stringBuilder, 1, "ObjectType: \"Geometry\" {");
		L(stringBuilder, 2, "Count: 1");
		L(stringBuilder, 1, "}");
		L(stringBuilder, 1, "ObjectType: \"Pose\" {");
		L(stringBuilder, 2, "Count: 1");
		L(stringBuilder, 1, "}");
		if (flag)
		{
			L(stringBuilder, 1, "ObjectType: \"Deformer\" {");
			L(stringBuilder, 2, "Count: " + num6);
			L(stringBuilder, 1, "}");
		}
		if (flag2)
		{
			L(stringBuilder, 1, "ObjectType: \"Material\" {");
			L(stringBuilder, 2, "Count: 1");
			L(stringBuilder, 1, "}");
			L(stringBuilder, 1, "ObjectType: \"Texture\" {");
			L(stringBuilder, 2, "Count: 1");
			L(stringBuilder, 1, "}");
			L(stringBuilder, 1, "ObjectType: \"Video\" {");
			L(stringBuilder, 2, "Count: 1");
			L(stringBuilder, 1, "}");
		}
		if (flag3)
		{
			L(stringBuilder, 1, "ObjectType: \"AnimationStack\" {");
			L(stringBuilder, 2, "Count: 1");
			L(stringBuilder, 1, "}");
			L(stringBuilder, 1, "ObjectType: \"AnimationLayer\" {");
			L(stringBuilder, 2, "Count: 1");
			L(stringBuilder, 1, "}");
			L(stringBuilder, 1, "ObjectType: \"AnimationCurveNode\" {");
			L(stringBuilder, 2, "Count: " + num2);
			L(stringBuilder, 1, "}");
			L(stringBuilder, 1, "ObjectType: \"AnimationCurve\" {");
			L(stringBuilder, 2, "Count: " + num2 * 3);
			L(stringBuilder, 1, "}");
		}
		L(stringBuilder, 0, "}");
		L(stringBuilder, 0, "Objects:  {");
		WriteGeometry(stringBuilder, mesh, name2, flag2);
		WriteSkinMeshModel(stringBuilder, 100001, name2, skin.MeshBind);
		if (flag2)
		{
			WriteMaterial(stringBuilder, texName, tex);
		}
		WriteSkinBindPose(stringBuilder, skin);
		if (flag)
		{
			L(stringBuilder, 1, "Deformer: " + 100002 + ", \"Deformer::Skin\", \"Skin\" {");
			L(stringBuilder, 2, "Version: 101");
			L(stringBuilder, 2, "Link_DeformAcuracy: 50");
			L(stringBuilder, 1, "}");
			for (int l = 0; l < num; l++)
			{
				WriteSkinBoneModel(stringBuilder, 200000 + l, skin, l);
				WriteSkinCluster(stringBuilder, 300000 + l, skin, l, skin.Names[l]);
			}
		}
		if (flag3)
		{
			WriteAnimation(stringBuilder, array, anim);
		}
		L(stringBuilder, 0, "}");
		L(stringBuilder, 0, "Connections:  {");
		L(stringBuilder, 1, "C: \"OO\"," + 100001 + ",0");
		L(stringBuilder, 1, "C: \"OO\"," + 100000 + "," + 100001);
		if (flag2)
		{
			L(stringBuilder, 1, "C: \"OO\"," + 400000 + "," + 100001);
			L(stringBuilder, 1, "C: \"OP\"," + 400001 + "," + 400000 + ", \"DiffuseColor\"");
			L(stringBuilder, 1, "C: \"OO\"," + 400002 + "," + 400001);
		}
		if (flag)
		{
			L(stringBuilder, 1, "C: \"OO\"," + 100002 + "," + 100000);
			for (int m = 0; m < num; m++)
			{
				L(stringBuilder, 1, "C: \"OO\"," + (200000 + m) + "," + ((skin.Parents[m] >= 0) ? (200000 + skin.Parents[m]).ToString(Inv) : "0"));
				L(stringBuilder, 1, "C: \"OO\"," + (300000 + m) + "," + 100002);
				L(stringBuilder, 1, "C: \"OO\"," + (200000 + m) + "," + (300000 + m));
			}
		}
		if (flag3)
		{
			L(stringBuilder, 1, "C: \"OO\"," + 600001 + "," + 600000);
			for (int n = 0; n < array.Length; n++)
			{
				if (array[n] != null)
				{
					int num8 = 700000 + n;
					L(stringBuilder, 1, "C: \"OO\"," + num8 + "," + 600001);
					L(stringBuilder, 1, "C: \"OP\"," + num8 + "," + (200000 + n) + ", \"Lcl Rotation\"");
					for (int num9 = 0; num9 < 3; num9++)
					{
						L(stringBuilder, 1, string.Concat("C: \"OP\",", 710000 + n * 3 + num9, ",", num8, ", \"d|", num9 switch
						{
							1 => (object)"Y", 
							0 => "X", 
							_ => "Z", 
						}, "\""));
					}
				}
			}
		}
		L(stringBuilder, 0, "}");
		L(stringBuilder, 0, "Takes:  {");
		L(stringBuilder, 1, "Current: \"" + (flag3 ? "Take 001" : "") + "\"");
		if (flag3)
		{
			string text = Ticks(anim.Duration);
			L(stringBuilder, 1, "Take: \"Take 001\" {");
			L(stringBuilder, 2, "FileName: \"Take 001.tak\"");
			L(stringBuilder, 2, "LocalTime: 0," + text);
			L(stringBuilder, 2, "ReferenceTime: 0," + text);
			L(stringBuilder, 1, "}");
		}
		L(stringBuilder, 0, "}");
		return Encoding.ASCII.GetBytes(stringBuilder.ToString());
	}

	private static void WriteSkinMeshModel(StringBuilder s, int id, string name, float[] m)
	{
		Trs(m, out var tx, out var ty, out var tz, out var rx, out var ry, out var rz, out var sx, out var sy, out var sz);
		L(s, 1, "Model: " + id + ", \"Model::" + name + "\", \"Mesh\" {");
		L(s, 2, "Version: 232");
		L(s, 2, "Properties70:  {");
		L(s, 3, "P: \"DefaultAttributeIndex\", \"int\", \"Integer\", \"\",0");
		L(s, 3, "P: \"RotationOrder\", \"enum\", \"Integer\", \"\",5");
		L(s, 3, "P: \"Lcl Translation\", \"Lcl Translation\", \"\", \"A\"," + N(tx) + "," + N(ty) + "," + N(tz));
		L(s, 3, "P: \"Lcl Rotation\", \"Lcl Rotation\", \"\", \"A\"," + N(rx) + "," + N(ry) + "," + N(rz));
		L(s, 3, "P: \"Lcl Scaling\", \"Lcl Scaling\", \"\", \"A\"," + N(sx) + "," + N(sy) + "," + N(sz));
		L(s, 2, "}");
		L(s, 2, "Shading: T");
		L(s, 2, "Culling: \"CullingOff\"");
		L(s, 1, "}");
	}

	private static void WriteSkinBindPose(StringBuilder s, SkinData skin)
	{
		L(s, 1, "Pose: 500000, \"BindPose\", \"BindPose\" {");
		L(s, 2, "Type: \"BindPose\"");
		L(s, 2, "Version: 100");
		L(s, 2, "NbPoseNodes: " + (skin.Count + 1));
		L(s, 2, "PoseNode:  {");
		L(s, 3, "Node: " + 100001);
		L(s, 3, "Matrix: *16 {");
		L(s, 4, "a: " + M16(skin.MeshBind, 0));
		L(s, 3, "}");
		L(s, 2, "}");
		for (int i = 0; i < skin.Count; i++)
		{
			L(s, 2, "PoseNode:  {");
			L(s, 3, "Node: " + (200000 + i));
			L(s, 3, "Matrix: *16 {");
			L(s, 4, "a: " + M16(skin.Bind, i * 16));
			L(s, 3, "}");
			L(s, 2, "}");
		}
		L(s, 1, "}");
	}

	private static void WriteSkinBoneModel(StringBuilder s, int id, SkinData skin, int i)
	{
		float[] m = Local4(skin, i);
		Trs(m, out var tx, out var ty, out var tz, out var rx, out var ry, out var rz, out var sx, out var sy, out var sz);
		L(s, 1, "Model: " + id + ", \"Model::" + skin.Names[i].Replace("\"", "'") + "\", \"LimbNode\" {");
		L(s, 2, "Version: 232");
		L(s, 2, "Properties70:  {");
		L(s, 3, "P: \"InheritType\", \"enum\", \"\", \"\",1");
		L(s, 3, "P: \"RotationOrder\", \"enum\", \"Integer\", \"\",5");
		L(s, 3, "P: \"Lcl Translation\", \"Lcl Translation\", \"\", \"A\"," + N(tx) + "," + N(ty) + "," + N(tz));
		L(s, 3, "P: \"Lcl Rotation\", \"Lcl Rotation\", \"\", \"A\"," + N(rx) + "," + N(ry) + "," + N(rz));
		L(s, 3, "P: \"Lcl Scaling\", \"Lcl Scaling\", \"\", \"A\"," + N(sx) + "," + N(sy) + "," + N(sz));
		L(s, 2, "}");
		L(s, 1, "}");
	}

	private static void WriteSkinCluster(StringBuilder s, int id, SkinData skin, int bone, string boneName)
	{
		List<int> list = new List<int>();
		List<float> list2 = new List<float>();
		for (int i = 0; i * 4 + 3 < skin.Joints.Length; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				int num = i * 4 + j;
				if (skin.Joints[num] == bone && !(skin.Weights[num] <= 0f))
				{
					list.Add(i);
					list2.Add(skin.Weights[num]);
				}
			}
		}
		if (list.Count == 0)
		{
			list.Add(0);
			list2.Add(0f);
		}
		L(s, 1, "Deformer: " + id + ", \"SubDeformer::" + boneName.Replace("\"", "'") + "\", \"Cluster\" {");
		L(s, 2, "Version: 100");
		L(s, 2, "UserData: \"\"");
		StringBuilder stringBuilder = new StringBuilder(list.Count * 6);
		for (int k = 0; k < list.Count; k++)
		{
			if (k > 0)
			{
				stringBuilder.Append(',');
			}
			stringBuilder.Append(list[k].ToString(Inv));
		}
		L(s, 2, "Indexes: *" + list.Count + " {");
		L(s, 3, "a: " + stringBuilder);
		L(s, 2, "}");
		StringBuilder stringBuilder2 = new StringBuilder(list2.Count * 8);
		for (int l = 0; l < list2.Count; l++)
		{
			if (l > 0)
			{
				stringBuilder2.Append(',');
			}
			stringBuilder2.Append(N(list2[l]));
		}
		L(s, 2, "Weights: *" + list2.Count + " {");
		L(s, 3, "a: " + stringBuilder2);
		L(s, 2, "}");
		L(s, 2, "Transform: *16 {");
		L(s, 3, "a: " + M16(Inv4(skin.MeshBind, 0), 0));
		L(s, 2, "}");
		L(s, 2, "TransformLink: *16 {");
		L(s, 3, "a: " + M16(skin.Bind, bone * 16));
		L(s, 2, "}");
		L(s, 1, "}");
	}

	private static string M16(float[] m, int off)
	{
		StringBuilder stringBuilder = new StringBuilder(240);
		for (int i = 0; i < 16; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append(',');
			}
			stringBuilder.Append(N(m[off + i]));
		}
		return stringBuilder.ToString();
	}

	private static float[] Slice16(float[] m, int off)
	{
		float[] array = new float[16];
		Array.Copy(m, off, array, 0, 16);
		return array;
	}

	private static float[] Mul4(float[] a, float[] b)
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

	private static float[] Inv4(float[] m, int off)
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

	private static float[] Local4(SkinData skin, int i)
	{
		int num = skin.Parents[i];
		float[] array = Slice16(skin.Bind, i * 16);
		if (num < 0)
		{
			return array;
		}
		return Mul4(Inv4(skin.Bind, num * 16), array);
	}

	private static float Len3(float x, float y, float z)
	{
		return (float)Math.Sqrt(x * x + y * y + z * z);
	}

	private static void Trs(float[] m, out float tx, out float ty, out float tz, out float rx, out float ry, out float rz, out float sx, out float sy, out float sz)
	{
		tx = m[12];
		ty = m[13];
		tz = m[14];
		sx = Len3(m[0], m[1], m[2]);
		sy = Len3(m[4], m[5], m[6]);
		sz = Len3(m[8], m[9], m[10]);
		if (sx < 1E-08f)
		{
			sx = 1f;
		}
		if (sy < 1E-08f)
		{
			sy = 1f;
		}
		if (sz < 1E-08f)
		{
			sz = 1f;
		}
		float num = m[0] * (m[5] * m[10] - m[9] * m[6]) - m[4] * (m[1] * m[10] - m[9] * m[2]) + m[8] * (m[1] * m[6] - m[5] * m[2]);
		if (num < 0f)
		{
			sx = 0f - sx;
		}
		float num2 = m[0] / sx;
		float num3 = m[4] / sy;
		float num4 = m[8] / sz;
		_ = m[1] / sx;
		float num5 = m[5] / sy;
		float num6 = m[9] / sz;
		_ = m[2] / sx;
		float num7 = m[6] / sy;
		float num8 = m[10] / sz;
		float num9 = num4;
		if (num9 > 1f)
		{
			num9 = 1f;
		}
		if (num9 < -1f)
		{
			num9 = -1f;
		}
		ry = (float)(Math.Asin(num9) * 180.0 / Math.PI);
		if (Math.Abs(num9) < 0.9999999f)
		{
			rx = (float)(Math.Atan2(0f - num6, num8) * 180.0 / Math.PI);
			rz = (float)(Math.Atan2(0f - num3, num2) * 180.0 / Math.PI);
		}
		else
		{
			rx = (float)(Math.Atan2(num7, num5) * 180.0 / Math.PI);
			rz = 0f;
		}
	}

	private static string Ticks(float seconds)
	{
		long num = (long)Math.Round((double)seconds * 46186158000.0);
		if (num < 0)
		{
			num = 0L;
		}
		return num.ToString(Inv);
	}

	private static string Floats(List<float> list)
	{
		StringBuilder stringBuilder = new StringBuilder(list.Count * 8);
		for (int i = 0; i < list.Count; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append(',');
			}
			stringBuilder.Append(N(list[i]));
		}
		return stringBuilder.ToString();
	}

	private static string Matrix(float x, float y, float z)
	{
		return "1,0,0,0,0,1,0,0,0,0,1,0," + N(x) + "," + N(y) + "," + N(z) + ",1";
	}

	private static string N(float v)
	{
		if (float.IsNaN(v) || float.IsInfinity(v))
		{
			v = 0f;
		}
		string text = v.ToString("0.######", Inv);
		if (!(text == "-0"))
		{
			return text;
		}
		return "0";
	}
}
