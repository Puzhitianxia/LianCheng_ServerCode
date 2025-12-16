using PLCConnecter.Core;
using PLCConnecter.Core.Pipe;
using PLCConnecter.Profinet.YASKAWA.Helper;

namespace PLCConnecter.Profinet.YASKAWA;

public class MemobusUdpNet : MemobusTcpNet, IMemobus, IReadWriteDevice, IReadWriteNet
{
	public MemobusUdpNet()
	{
		CommunicationPipe = new PipeUdpNet();
	}

	public MemobusUdpNet(string ipAddress, int port = 502)
		: this()
	{
		IpAddress = ipAddress;
		Port = port;
	}

	public override string ToString()
	{
		return $"MemobusUdpNet[{IpAddress}:{Port}]";
	}
}
