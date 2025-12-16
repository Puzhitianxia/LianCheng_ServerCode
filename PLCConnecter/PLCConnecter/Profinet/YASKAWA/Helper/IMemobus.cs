using PLCConnecter.Core;

namespace PLCConnecter.Profinet.YASKAWA.Helper;

public interface IMemobus : IReadWriteDevice, IReadWriteNet
{
	byte CpuTo { get; set; }

	byte CpuFrom { get; set; }
}
