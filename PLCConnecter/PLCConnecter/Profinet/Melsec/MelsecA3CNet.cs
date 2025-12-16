using PLCConnecter.Core;
using PLCConnecter.Core.Device;
using PLCConnecter.Profinet.Melsec.Helper;
using PLCConnecter.Reflection;

namespace PLCConnecter.Profinet.Melsec;

public class MelsecA3CNet : DeviceSerialPort, IReadWriteA3C, IReadWriteDevice, IReadWriteNet
{
	private byte station = 0;

	public byte Station
	{
		get
		{
			return station;
		}
		set
		{
			station = value;
		}
	}

	public bool SumCheck { get; set; } = true;

	public int Format { get; set; } = 1;

	public bool EnableWriteBitToWordRegister { get; set; }

	public MelsecA3CNet()
	{
		base.ByteTransform = new RegularByteTransform();
		base.WordLength = 1;
	}

	[PlcMqttApi("ReadByteArray", "")]
	public override OperateResult<byte[]> Read(string address, ushort length)
	{
		return MelsecA3CNetHelper.Read(this, address, length);
	}

	[PlcMqttApi("WriteByteArray", "")]
	public override OperateResult Write(string address, byte[] value)
	{
		return MelsecA3CNetHelper.Write(this, address, value);
	}

	[PlcMqttApi("ReadBoolArray", "")]
	public override OperateResult<bool[]> ReadBool(string address, ushort length)
	{
		return MelsecA3CNetHelper.ReadBool(this, address, length);
	}

	[PlcMqttApi("WriteBoolArray", "")]
	public override OperateResult Write(string address, bool[] value)
	{
		return MelsecA3CNetHelper.Write(this, address, value);
	}

	[PlcMqttApi]
	public OperateResult RemoteRun()
	{
		return MelsecA3CNetHelper.RemoteRun(this);
	}

	[PlcMqttApi]
	public OperateResult RemoteStop()
	{
		return MelsecA3CNetHelper.RemoteStop(this);
	}

	[PlcMqttApi]
	public OperateResult<string> ReadPlcType()
	{
		return MelsecA3CNetHelper.ReadPlcType(this);
	}

	public override string ToString()
	{
		return $"MelsecA3CNet[{base.PortName}:{base.BaudRate}]";
	}
}
