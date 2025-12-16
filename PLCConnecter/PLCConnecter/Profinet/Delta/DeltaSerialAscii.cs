using PLCConnecter.Core;
using PLCConnecter.ModBus;
using PLCConnecter.Profinet.Delta.Helper;
using PLCConnecter.Reflection;

namespace PLCConnecter.Profinet.Delta;

public class DeltaSerialAscii : ModbusAscii, IDelta, IReadWriteDevice, IReadWriteNet
{
	public DeltaSeries Series { get; set; } = DeltaSeries.Dvp;

	public DeltaSerialAscii()
	{
		base.ByteTransform.DataFormat = DataFormat.CDAB;
	}

	public DeltaSerialAscii(byte station = 1)
		: base(station)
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

	public override string ToString()
	{
		return $"DeltaSerialAscii[{base.PortName}:{base.BaudRate}]";
	}
}
