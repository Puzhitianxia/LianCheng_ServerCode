using System.IO.Ports;
using PLCConnecter.Core;
using PLCConnecter.Core.Device;
using PLCConnecter.Core.IMessage;
using PLCConnecter.Profinet.Omron.Helper;
using PLCConnecter.Reflection;

namespace PLCConnecter.Profinet.Omron;

public class OmronHostLink : DeviceSerialPort, IHostLink, IReadWriteDevice, IReadWriteNet
{
	public byte ICF { get; set; } = 0;

	public byte DA2 { get; set; } = 0;

	public byte SA2 { get; set; }

	public byte SID { get; set; } = 0;

	public byte ResponseWaitTime { get; set; } = 48;

	public byte UnitNumber { get; set; }

	public int ReadSplits { get; set; } = 260;

	public OmronPlcType PlcType { get; set; } = OmronPlcType.CSCJ;

	public OmronHostLink()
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

	public override OperateResult<byte[]> UnpackResponseContent(byte[] send, byte[] response)
	{
		return OmronHostLinkHelper.ResponseValidAnalysis(send, response);
	}

	public override void SerialPortInni(string portName)
	{
		base.SerialPortInni(portName);
	}

	public override void SerialPortInni(string portName, int baudRate)
	{
		base.SerialPortInni(portName, baudRate, 7, (StopBits)1, (Parity)2);
	}

	[PlcMqttApi("ReadByteArray", "")]
	public override OperateResult<byte[]> Read(string address, ushort length)
	{
		return OmronHostLinkHelper.Read(this, address, length);
	}

	[PlcMqttApi("WriteByteArray", "")]
	public override OperateResult Write(string address, byte[] value)
	{
		return OmronHostLinkHelper.Write(this, address, value);
	}

	public OperateResult<byte[]> Read(string[] address)
	{
		return OmronHostLinkHelper.Read(this, address);
	}

	[PlcMqttApi("ReadBoolArray", "")]
	public override OperateResult<bool[]> ReadBool(string address, ushort length)
	{
		return OmronHostLinkHelper.ReadBool(this, address, length);
	}

	[PlcMqttApi("WriteBoolArray", "")]
	public override OperateResult Write(string address, bool[] values)
	{
		return OmronHostLinkHelper.Write(this, address, values);
	}

	public override string ToString()
	{
		return $"OmronHostLink[{base.PortName}:{base.BaudRate}]";
	}
}
