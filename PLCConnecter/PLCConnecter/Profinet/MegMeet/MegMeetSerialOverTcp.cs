using System.Diagnostics;
using System.Threading.Tasks;
using PLCConnecter.ModBus;
using PLCConnecter.Reflection;

namespace PLCConnecter.Profinet.MegMeet;

public class MegMeetSerialOverTcp : ModbusRtuOverTcp
{
	public MegMeetSerialOverTcp()
	{
	}

	public MegMeetSerialOverTcp(string ipAddress, int port = 502, byte station = 1)
		: base(ipAddress, port, station)
	{
	}

	[PlcMqttApi("ReadBoolArray", "")]
	public override OperateResult<bool[]> ReadBool(string address, ushort length)
	{
		return MegMeetHelper.ReadBool(base.ReadBool, address, length);
	}

	[PlcMqttApi("ReadByteArray", "")]
	public override OperateResult<byte[]> Read(string address, ushort length)
	{
		return MegMeetHelper.Read(base.Read, address, length);
	}

	public override async Task<OperateResult<bool[]>> ReadBoolAsync(string address, ushort length)
	{
		return await MegMeetHelper.ReadBoolAsync([DebuggerHidden] (string address, ushort length) => base.ReadBoolAsync(address, length), address, length);
	}

	public override async Task<OperateResult<byte[]>> ReadAsync(string address, ushort length)
	{
		return await MegMeetHelper.ReadAsync([DebuggerHidden] (string address, ushort length) => base.ReadAsync(address, length), address, length);
	}

	public override OperateResult<string> TranslateToModbusAddress(string address, byte modbusCode)
	{
		return MegMeetHelper.PraseMegMeetAddress(address, modbusCode);
	}

	public override string ToString()
	{
		return $"MegMeetSerialOverTcp[{IpAddress}:{Port}]";
	}
}
