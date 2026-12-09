using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace MeshCo3D;

internal static class ZipOut
{
	public static byte[] Build(List<string> names, List<byte[]> files)
	{
		using MemoryStream memoryStream = new MemoryStream();
		using (ZipArchive zipArchive = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
		{
			for (int i = 0; i < names.Count && i < files.Count; i++)
			{
				if (files[i] != null)
				{
					ZipArchiveEntry zipArchiveEntry = zipArchive.CreateEntry(names[i]);
					using Stream stream = zipArchiveEntry.Open();
					stream.Write(files[i], 0, files[i].Length);
				}
			}
		}
		return memoryStream.ToArray();
	}
}
