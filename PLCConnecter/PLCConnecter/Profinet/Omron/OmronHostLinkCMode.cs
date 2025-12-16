using PLCConnecter.Core;
using PLCConnecter.Core.Device;
using PLCConnecter.Core.IMessage;
using PLCConnecter.Profinet.Omron.Helper;
using PLCConnecter.Reflection;

namespace PLCConnecter.Profinet.Omron;

public class OmronHostLinkCMode : DeviceSerialPort, IHostLinkCMode, IReadWriteNet
{
	public byte UnitNumber { get; set; }

	public OmronHostLinkCMode()
	{
		base.ByteTransform = new RegularByteTransform(DataFormat.CDAB);
		base.WordLength = 1;
		base.ByteTransform.IsStringReverseByteWord = true;
		LogMsgFormatBinary = false;
		base.ReceiveEmptyDataCount = 5;
	}

	protected override INetMessage GetNewNetMessage()
	{
		return new SpecifiedCharacterMessage(13);
	}

	[PlcMqttApi("ReadBoolArray", "")]
	public override OperateResult<bool[]> ReadBool(string address, ushort length)
	{
		return PlcHelper.ReadBool(this, address, length, 16, reverseByWord: true);
	}

	[PlcMqttApi("WriteBoolArray", "")]
	public override OperateResult Write(string address, bool[] value)
	{
		return PlcHelper.WriteBool(this, address, value, 16, reverseByWord: true);
	}

	[PlcMqttApi("ReadByteArray", "")]
	public override OperateResult<byte[]> Read(string address, ushort length)
	{
		return OmronHostLinkCModeHelper.Read(this, UnitNumber, address, length);
	}

	[PlcMqttApi("WriteByteArray", "")]
	public override OperateResult Write(string address, byte[] value)
	{
		return OmronHostLinkCModeHelper.Write(this, UnitNumber, address, value);
	}

	[PlcMqttApi("读取PLC的当前的型号信息")]
	public OperateResult<string> ReadPlcType()
	{
		return ReadPlcType(UnitNumber);
	}

	public OperateResult<string> ReadPlcType(byte unitNumber)
	{
		return OmronHostLinkCModeHelper.ReadPlcType(this, unitNumber);
	}

	[PlcMqttApi("读取PLC当前的操作模式，0: 编程模式  1: 运行模式  2: 监视模式")]
	public OperateResult<int> ReadPlcMode()
	{
		return ReadPlcMode(UnitNumber);
	}

	public OperateResult<int> ReadPlcMode(byte unitNumber)
	{
		return OmronHostLinkCModeHelper.ReadPlcMode(this, unitNumber);
	}

	[PlcMqttApi("将当前PLC的模式变更为指定的模式，0: 编程模式  1: 运行模式  2: 监视模式")]
	public OperateResult ChangePlcMode(byte mode)
	{
		return ChangePlcMode(UnitNumber, mode);
	}

	public OperateResult ChangePlcMode(byte unitNumber, byte mode)
	{
		return OmronHostLinkCModeHelper.ChangePlcMode(this, unitNumber, mode);
	}

	public override string ToString()
	{
		return $"OmronHostLinkCMode[{base.PortName}:{base.BaudRate}]";
	}
}
