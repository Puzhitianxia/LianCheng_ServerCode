using System.IO;
using PLCConnecter.Profinet.Vigor.Helper;

namespace PLCConnecter.Core.IMessage;

public class VigorSerialMessage : NetMessageBase, INetMessage
{
	public int ProtocolHeadBytesLength => -1;

	public int GetContentLengthByHeadBytes()
	{
		return 0;
	}

	public override bool CheckReceiveDataComplete(byte[] send, MemoryStream ms)
	{
		byte[] array = ms.ToArray();
		return VigorVsHelper.CheckReceiveDataComplete(array, array.Length);
	}
}
