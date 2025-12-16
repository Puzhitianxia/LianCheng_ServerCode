using System.Diagnostics;
using System.Threading.Tasks;
using PLCConnecter.Core;
using PLCConnecter.ModBus;
using PLCConnecter.Profinet.Delta.Helper;
using PLCConnecter.Reflection;

namespace PLCConnecter.Profinet.Delta;

public class DeltaTcpNet : ModbusTcpNet, IDelta, IReadWriteDevice, IReadWriteNet
{
	public DeltaSeries Series { get; set; } = DeltaSeries.Dvp;

	public DeltaTcpNet()
	{
		base.ByteTransform.DataFormat = DataFormat.CDAB;
	}

	public DeltaTcpNet(string ipAddress, int port = 502, byte station = 1)
		: base(ipAddress, port, station)
	{
		base.ByteTransform.DataFormat = DataFormat.CDAB;
	}

	public override OperateResult<string> TranslateToModbusAddress(string address, byte modbusCode)
	{
		return DeltaHelper.TranslateToModbusAddress(this, address, modbusCode);
	}

	[PlcMqttApi("ReadBoolArray", "")]
	public override OperateResult<bool[]> ReadBool(string address, ushort length)
	{
		return DeltaHelper.ReadBool(this, base.ReadBool, address, length);
	}

	[PlcMqttApi("WriteBoolArray", "")]
	public override OperateResult Write(string address, bool[] values)
	{
		return DeltaHelper.Write(this, base.Write, address, values);
	}

	[PlcMqttApi("WriteBool", "")]
	public override OperateResult Write(string address, bool value)
	{
		return base.Write(address, value);
	}

	[PlcMqttApi("ReadByteArray", "")]
	public override OperateResult<byte[]> Read(string address, ushort length)
	{
		return DeltaHelper.Read(this, base.Read, address, length);
	}

	[PlcMqttApi("WriteByteArray", "")]
	public override OperateResult Write(string address, byte[] value)
	{
		return DeltaHelper.Write(this, base.Write, address, value);
	}

	public override async Task<OperateResult<bool[]>> ReadBoolAsync(string address, ushort length)
	{
		return await DeltaHelper.ReadBoolAsync(this, [DebuggerHidden] (string address, ushort length) => base.ReadBoolAsync(address, length), address, length);
	}

	public override async Task<OperateResult> WriteAsync(string address, bool[] values)
	{
		return await DeltaHelper.WriteAsync(this, [DebuggerHidden] (string address, bool[] values) => base.WriteAsync(address, values), address, values);
	}

	public override async Task<OperateResult<byte[]>> ReadAsync(string address, ushort length)
	{
		return await DeltaHelper.ReadAsync(this, [DebuggerHidden] (string address, ushort length) => base.ReadAsync(address, length), address, length);
	}

	public override async Task<OperateResult> WriteAsync(string address, byte[] value)
	{
		return await DeltaHelper.WriteAsync(this, [DebuggerHidden] (string address, byte[] value) => base.WriteAsync(address, value), address, value);
	}

	public override string ToString()
	{
		return $"DeltaTcpNet[{IpAddress}:{Port}]";
	}
}
