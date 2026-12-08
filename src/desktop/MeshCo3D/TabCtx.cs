using System.Collections.Generic;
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
