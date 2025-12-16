using System.IO;

namespace PLCConnecter.Core.Net;

internal class FileStateObject : StateOneBase
{
	public Stream Stream { get; set; }
}
