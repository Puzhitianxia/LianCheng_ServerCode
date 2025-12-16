using System.Threading.Tasks;
using PLCConnecter.Core;
using PLCConnecter.Core.Device;
using PLCConnecter.Core.IMessage;
using PLCConnecter.Profinet.Siemens.Helper;
using PLCConnecter.Reflection;

namespace PLCConnecter.Profinet.Siemens;

public class SiemensPPI : DeviceSerialPort, ISiemensPPI, IReadWriteNet
{
	private byte station = 2;

	private object communicationLock;

	[PlcMqttApi]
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

	public SiemensPPI()
	{
		base.ByteTransform = new ReverseBytesTransform();
		base.WordLength = 2;
		communicationLock = new object();
		base.ReceiveEmptyDataCount = 5;
	}

	protected override INetMessage GetNewNetMessage()
	{
		return new SiemensPPIMessage();
	}

	[PlcMqttApi("ReadByteArray", "")]
	public override OperateResult<byte[]> Read(string address, ushort length)
	{
		return SiemensPPIHelper.Read(this, address, length, Station, communicationLock);
	}

	[PlcMqttApi("ReadBool", "")]
	public override OperateResult<bool> ReadBool(string address)
	{
		return SiemensPPIHelper.ReadBool(this, address, Station, communicationLock);
	}

	[PlcMqttApi("ReadBoolArray", "")]
	public override OperateResult<bool[]> ReadBool(string address, ushort length)
	{
		return SiemensPPIHelper.ReadBool(this, address, length, Station, communicationLock);
	}

	[PlcMqttApi("WriteByteArray", "")]
	public override OperateResult Write(string address, byte[] value)
	{
		return SiemensPPIHelper.Write(this, address, value, Station, communicationLock);
	}

	[PlcMqttApi("WriteBoolArray", "")]
	public override OperateResult Write(string address, bool[] value)
	{
		return SiemensPPIHelper.Write(this, address, value, Station, communicationLock);
	}

	[PlcMqttApi("ReadByte", "")]
	public OperateResult<byte> ReadByte(string address)
	{
		return ByteTransformHelper.GetResultFromArray(Read(address, 1));
	}

	[PlcMqttApi("WriteByte", "向西门子的PLC中写入byte数据，地址为\"M100\",\"AI100\",\"I0\",\"Q0\",\"V100\",\"S100\"等，详细请参照API文档")]
	public OperateResult Write(string address, byte value)
	{
		return Write(address, new byte[1] { value });
	}

	public override async Task<OperateResult<bool>> ReadBoolAsync(string address)
	{
		return await Task.Run(() => ReadBool(address));
	}

	[PlcMqttApi]
	public OperateResult Start(string parameter = "")
	{
		return SiemensPPIHelper.Start(this, parameter, Station, communicationLock);
	}

	[PlcMqttApi]
	public OperateResult Stop(string parameter = "")
	{
		return SiemensPPIHelper.Stop(this, parameter, Station, communicationLock);
	}

	[PlcMqttApi]
	public OperateResult<string> ReadPlcType(string parameter = "")
	{
		return SiemensPPIHelper.ReadPlcType(this, parameter, Station, communicationLock);
	}

	public override string ToString()
	{
		return $"SiemensPPI[{base.PortName}:{base.BaudRate}]";
	}
}
