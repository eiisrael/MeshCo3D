using System;

namespace MeshCo3D;

internal class CaptureAsset
{
	public string key;

	public string url = "";

	public string mime = "";

	public string format = "";

	public string name = "";

	public long size;

	public byte[] bytes;

	public DateTime ts = DateTime.Now;
}
