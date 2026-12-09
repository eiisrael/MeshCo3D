using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;

namespace MeshCo3D;

internal class TabCtx
{
	public WebView2 View;

	public Panel TabItem;

	public Button TabButton;

	public string Title = "nova aba";

	public string Url = "";

	public bool Ready;

	public string ExportFormat = "glb";

	public Timer SceneTimer;

	public Dictionary<string, object> Scene;

	public Dictionary<string, CaptureAsset> Assets = new Dictionary<string, CaptureAsset>();

	public string Kind = "page";

	public bool ViewerReady;

	public bool ViewerSent;

	public string ViewerName = "";

	public string ViewerFormat = "";

	public string ViewerUrl = "";

	public byte[] ViewerBytes;

	// Decoded, uncompressed GLB generated from the live Three.js scene for native rigging.
	public byte[] RigSourceBytes;

	// Original source skeleton retained so Rig Automatic restores it after a reset.
	public List<RigBone> RigSourceBones;

	public MemoryStream RigSourceStream;

	public int RigSourceExpectedBytes;

	public bool RigSourcePending;

	public string RigSourceAction = "auto";

	public List<RigBone> Rig;

	public float RigOffX;

	public float RigOffY;

	public float RigOffZ;

	public bool RigEdited;

	public bool RigArmsOut;

	public string RigKind = "";

	public string RigShape = "";

	public bool IsViewer => Kind == "viewer";
}
