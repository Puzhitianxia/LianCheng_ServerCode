using System.IO;
using PLCConnecter.Profinet.Siemens.Helper;

namespace PLCConnecter.Core.IMessage;

public class SiemensPPIMessage : NetMessageBase, INetMessage
{
	public int ProtocolHeadBytesLength => -1;

	public int GetContentLengthByHeadBytes()
	{
		return 0;
	}

	public override bool CheckReceiveDataComplete(byte[] send, MemoryStream ms)
	{
		return SiemensPPIHelper.CheckReceiveDataComplete(ms);
	}
}
