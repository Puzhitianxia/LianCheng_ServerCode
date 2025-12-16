using System.Threading.Tasks;
using PLCConnecter.Core;

namespace PLCConnecter.Profinet.Melsec.Helper;

public interface IMelsecFxSerial : IReadWriteNet
{
	OperateResult ActivePlc();

	Task<OperateResult> ActivePlcAsync();
}
