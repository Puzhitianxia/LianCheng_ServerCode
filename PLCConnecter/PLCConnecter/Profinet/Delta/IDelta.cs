using PLCConnecter.Core;

namespace PLCConnecter.Profinet.Delta;

public interface IDelta : IReadWriteDevice, IReadWriteNet
{
	DeltaSeries Series { get; set; }
}
