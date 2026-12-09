using System.Collections.Generic;
using System.IO;

namespace MeshCo3D;

internal class Transfer
{
	public string kind = "bytes";

	public string url = "";

	public string mime = "";

	public string format = "";

	public string rid = "";

	public bool ok = true;

	public string error = "";

	public string name = "";

	public int meshes;

	public int triangles;

	public Dictionary<string, object> info;

	public MemoryStream data = new MemoryStream();
}
