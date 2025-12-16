using System.IO;
using PLCConnecter.Profinet.FATEK.Helper;

namespace PLCConnecter.Core.IMessage;

public class FatekProgramMessage : NetMessageBase, INetMessage
{
	public int ProtocolHeadBytesLength => -1;

	public int GetContentLengthByHeadBytes()
	{
		return 0;
	}

	public override bool CheckReceiveDataComplete(byte[] send, MemoryStream ms)
	{
		return FatekProgramHelper.CheckReceiveDataComplete(ms);
	}
}
