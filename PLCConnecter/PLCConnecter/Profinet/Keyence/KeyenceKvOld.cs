using System;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using PLCConnecter.Core;
using PLCConnecter.Core.Device;
using PLCConnecter.Core.IMessage;
using PLCConnecter.Reflection;

namespace PLCConnecter.Profinet.Keyence;

public class KeyenceKvOld : DeviceTcpNet
{
	public KeyenceKvOld()
	{
		base.WordLength = 1;
		base.ByteTransform = new RegularByteTransform();
		base.ByteTransform.IsStringReverseByteWord = true;
		LogMsgFormatBinary = false;
	}

	public KeyenceKvOld(string ipAddress, int port = 8501)
		: this()
	{
		IpAddress = ipAddress;
		Port = port;
	}

	protected override INetMessage GetNewNetMessage()
	{
		return new SpecifiedCharacterMessage(13, 10);
	}

	protected override OperateResult InitializationOnConnect()
	{
		OperateResult<byte[]> operateResult = ReadFromCoreServer(CommunicationPipe, KeyenceNanoHelper.GetConnectCmd(0, useStation: false), hasResponseData: true, usePackAndUnpack: true);
		if (!operateResult.IsSuccess)
		{
			return operateResult;
		}
		return OperateResult.CreateSuccessResult();
	}

	protected override OperateResult ExtraOnDisconnect()
	{
		OperateResult<byte[]> operateResult = ReadFromCoreServer(CommunicationPipe, KeyenceNanoHelper.GetDisConnectCmd(0, useStation: false), hasResponseData: true, usePackAndUnpack: true);
		if (!operateResult.IsSuccess)
		{
			return operateResult;
		}
		return OperateResult.CreateSuccessResult();
	}

	protected override async Task<OperateResult> InitializationOnConnectAsync()
	{
		OperateResult<byte[]> result = await ReadFromCoreServerAsync(CommunicationPipe, KeyenceNanoHelper.GetConnectCmd(0, useStation: false), hasResponseData: true, usePackAndUnpack: true);
		if (!result.IsSuccess)
		{
			return result;
		}
		return OperateResult.CreateSuccessResult();
	}

	protected override async Task<OperateResult> ExtraOnDisconnectAsync()
	{
		OperateResult<byte[]> result = await ReadFromCoreServerAsync(CommunicationPipe, KeyenceNanoHelper.GetDisConnectCmd(0, useStation: false), hasResponseData: true, usePackAndUnpack: true);
		if (!result.IsSuccess)
		{
			return result;
		}
		return OperateResult.CreateSuccessResult();
	}

	[PlcMqttApi("ReadByteArray", "")]
	public override OperateResult<byte[]> Read(string address, ushort length)
	{
		OperateResult<byte[]> operateResult = BuildReadWordCommand(address, isBit: false);
		if (!operateResult.IsSuccess)
		{
			return operateResult;
		}
		OperateResult<byte[]> operateResult2 = ReadFromCoreServer(operateResult.Content);
		if (!operateResult2.IsSuccess)
		{
			return operateResult;
		}
		return ExtraResponseContent(address, operateResult2.Content, isRead: true);
	}

	[PlcMqttApi("WriteByteArray", "")]
	public override OperateResult Write(string address, byte[] value)
	{
		OperateResult<byte[]> operateResult = BuildWriteWordCommand(address, value);
		if (!operateResult.IsSuccess)
		{
			return operateResult;
		}
		OperateResult<byte[]> operateResult2 = ReadFromCoreServer(operateResult.Content);
		if (!operateResult2.IsSuccess)
		{
			return operateResult;
		}
		return ExtraResponseContent(address, operateResult2.Content, isRead: false);
	}

	public override async Task<OperateResult<byte[]>> ReadAsync(string address, ushort length)
	{
		OperateResult<byte[]> build = BuildReadWordCommand(address, isBit: false);
		if (!build.IsSuccess)
		{
			return build;
		}
		OperateResult<byte[]> read = await ReadFromCoreServerAsync(build.Content);
		if (!read.IsSuccess)
		{
			return build;
		}
		return ExtraResponseContent(address, read.Content, isRead: true);
	}

	public override async Task<OperateResult> WriteAsync(string address, byte[] value)
	{
		OperateResult<byte[]> build = BuildWriteWordCommand(address, value);
		if (!build.IsSuccess)
		{
			return build;
		}
		OperateResult<byte[]> read = await ReadFromCoreServerAsync(build.Content);
		if (!read.IsSuccess)
		{
			return build;
		}
		return ExtraResponseContent(address, read.Content, isRead: false);
	}

	[PlcMqttApi("ReadBool", "")]
	public override OperateResult<bool> ReadBool(string address)
	{
		OperateResult<byte[]> operateResult = BuildReadWordCommand(address, isBit: true);
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<bool>(operateResult);
		}
		OperateResult<byte[]> operateResult2 = ReadFromCoreServer(operateResult.Content);
		if (!operateResult2.IsSuccess)
		{
			return OperateResult.CreateFailedResult<bool>(operateResult2);
		}
		return ExtraBoolContent(address, operateResult2.Content, isRead: true);
	}

	[PlcMqttApi("WriteBool", "")]
	public override OperateResult Write(string address, bool value)
	{
		OperateResult<byte[]> operateResult = BuildWriteBoolCommand(address, value);
		if (!operateResult.IsSuccess)
		{
			return operateResult;
		}
		OperateResult<byte[]> operateResult2 = ReadFromCoreServer(operateResult.Content);
		if (!operateResult2.IsSuccess)
		{
			return operateResult2;
		}
		return ExtraBoolContent(address, operateResult2.Content, isRead: false);
	}

	public override async Task<OperateResult<bool>> ReadBoolAsync(string address)
	{
		OperateResult<byte[]> build = BuildReadWordCommand(address, isBit: true);
		if (!build.IsSuccess)
		{
			return OperateResult.CreateFailedResult<bool>(build);
		}
		OperateResult<byte[]> read = await ReadFromCoreServerAsync(build.Content);
		if (!read.IsSuccess)
		{
			return OperateResult.CreateFailedResult<bool>(read);
		}
		return ExtraBoolContent(address, read.Content, isRead: true);
	}

	public override async Task<OperateResult> WriteAsync(string address, bool value)
	{
		OperateResult<byte[]> build = BuildWriteBoolCommand(address, value);
		if (!build.IsSuccess)
		{
			return build;
		}
		OperateResult<byte[]> read = await ReadFromCoreServerAsync(build.Content);
		if (!read.IsSuccess)
		{
			return read;
		}
		return ExtraBoolContent(address, read.Content, isRead: false);
	}

	public override string ToString()
	{
		return $"KeyenceKvOld<{CommunicationPipe}>";
	}

	private static OperateResult<string> AnalysisAddress(string address, bool isBit)
	{
		if (isBit)
		{
			if (address.StartsWithAndNumber("CTH"))
			{
				return OperateResult.CreateSuccessResult(address);
			}
			if (address.StartsWithAndNumber("CTC"))
			{
				return OperateResult.CreateSuccessResult(address);
			}
			if (address.StartsWithAndNumber("C"))
			{
				return OperateResult.CreateSuccessResult(address);
			}
			if (address.StartsWithAndNumber("T"))
			{
				return OperateResult.CreateSuccessResult(address);
			}
			if (address.StartsWithAndNumber("R"))
			{
				address = address.Substring(1);
				int num = address.IndexOf(".");
				if (num > 0 && num < address.Length - 1)
				{
					return OperateResult.CreateSuccessResult(address.Substring(0, num) + address.Substring(num + 1).PadLeft(2, '0'));
				}
				return OperateResult.CreateSuccessResult(address);
			}
			if (Regex.IsMatch(address, "^[0-9]+$"))
			{
				return OperateResult.CreateSuccessResult(address);
			}
			return new OperateResult<string>(StringResources.Language.NotSupportedDataType);
		}
		if (address.StartsWithAndNumber("DM"))
		{
			return OperateResult.CreateSuccessResult(address);
		}
		if (address.StartsWithAndNumber("CC"))
		{
			return OperateResult.CreateSuccessResult("C" + address.Substring(2));
		}
		if (address.StartsWithAndNumber("CS"))
		{
			return OperateResult.CreateSuccessResult("C" + address.Substring(2));
		}
		if (address.StartsWithAndNumber("CTH"))
		{
			return OperateResult.CreateSuccessResult(address);
		}
		if (address.StartsWithAndNumber("TC"))
		{
			return OperateResult.CreateSuccessResult("T" + address.Substring(2));
		}
		if (address.StartsWithAndNumber("TS"))
		{
			return OperateResult.CreateSuccessResult("T" + address.Substring(2));
		}
		if (address.StartsWithAndNumber("AT"))
		{
			return OperateResult.CreateSuccessResult(address);
		}
		if (address.StartsWithAndNumber("TM"))
		{
			return OperateResult.CreateSuccessResult(address);
		}
		return new OperateResult<string>(StringResources.Language.NotSupportedDataType);
	}

	private static OperateResult<byte[]> BuildReadWordCommand(string address, bool isBit)
	{
		OperateResult<string> operateResult = AnalysisAddress(address, isBit);
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<byte[]>(operateResult);
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("RD");
		stringBuilder.Append(" ");
		stringBuilder.Append(operateResult.Content);
		stringBuilder.Append("\r");
		return OperateResult.CreateSuccessResult(Encoding.ASCII.GetBytes(stringBuilder.ToString()));
	}

	private static OperateResult<byte[]> BuildWriteWordCommand(string address, byte[] value)
	{
		OperateResult<string> operateResult = AnalysisAddress(address, isBit: false);
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<byte[]>(operateResult);
		}
		StringBuilder stringBuilder = new StringBuilder();
		if (address.StartsWithAndNumber("CC"))
		{
			stringBuilder.Append("WR");
		}
		else if (address.StartsWithAndNumber("CS"))
		{
			stringBuilder.Append("WS");
		}
		else if (address.StartsWithAndNumber("CTH"))
		{
			stringBuilder.Append("WR");
		}
		else if (address.StartsWithAndNumber("TC"))
		{
			stringBuilder.Append("WR");
		}
		else if (address.StartsWithAndNumber("TS"))
		{
			stringBuilder.Append("WS");
		}
		else
		{
			stringBuilder.Append("WR");
		}
		stringBuilder.Append(" ");
		stringBuilder.Append(operateResult.Content);
		stringBuilder.Append(" ");
		stringBuilder.Append(BitConverter.ToUInt16(value, 0));
		stringBuilder.Append("\r");
		return OperateResult.CreateSuccessResult(Encoding.ASCII.GetBytes(stringBuilder.ToString()));
	}

	private static OperateResult<byte[]> BuildWriteBoolCommand(string address, bool value)
	{
		OperateResult<string> operateResult = AnalysisAddress(address, isBit: true);
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<byte[]>(operateResult);
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(value ? "ST" : "RS");
		stringBuilder.Append(" ");
		stringBuilder.Append(operateResult.Content);
		stringBuilder.Append("\r");
		return OperateResult.CreateSuccessResult(Encoding.ASCII.GetBytes(stringBuilder.ToString()));
	}

	private static OperateResult<bool> ExtraBoolContent(string address, byte[] ack, bool isRead)
	{
		if (ack.Length == 0)
		{
			return new OperateResult<bool>(StringResources.Language.MelsecFxReceiveZero);
		}
		if (ack[0] == 69)
		{
			return new OperateResult<bool>(KeyenceNanoHelper.GetErrorText(Encoding.ASCII.GetString(ack)));
		}
		if (!isRead)
		{
			string @string = Encoding.ASCII.GetString(ack);
			if (@string.StartsWith("OK", StringComparison.OrdinalIgnoreCase))
			{
				return OperateResult.CreateSuccessResult(value: true);
			}
			return new OperateResult<bool>(@string);
		}
		try
		{
			string text = Encoding.ASCII.GetString(ack).TrimEnd('\r', '\n');
			return OperateResult.CreateSuccessResult(ushort.Parse(text.Split(new char[1] { ',' })[0]) != 0);
		}
		catch (Exception ex)
		{
			return new OperateResult<bool>(ex.Message + " Ack: " + ack.ToHexString(' '));
		}
	}

	private static OperateResult<byte[]> ExtraResponseContent(string address, byte[] ack, bool isRead)
	{
		if (ack.Length == 0)
		{
			return new OperateResult<byte[]>(StringResources.Language.MelsecFxReceiveZero);
		}
		if (ack[0] == 69)
		{
			return new OperateResult<byte[]>(KeyenceNanoHelper.GetErrorText(Encoding.ASCII.GetString(ack)));
		}
		if (!isRead)
		{
			string @string = Encoding.ASCII.GetString(ack);
			if (@string.StartsWith("OK", StringComparison.OrdinalIgnoreCase))
			{
				return OperateResult.CreateSuccessResult(new byte[0]);
			}
			return new OperateResult<byte[]>(@string);
		}
		try
		{
			string text = Encoding.ASCII.GetString(ack).TrimEnd('\r', '\n');
			if (address.StartsWithAndNumber("CC"))
			{
				return OperateResult.CreateSuccessResult(BitConverter.GetBytes(ushort.Parse(text.Split(new char[1] { ',' })[1])));
			}
			if (address.StartsWithAndNumber("CS"))
			{
				return OperateResult.CreateSuccessResult(BitConverter.GetBytes(ushort.Parse(text.Split(new char[1] { ',' })[2])));
			}
			if (address.StartsWithAndNumber("CTH"))
			{
				return OperateResult.CreateSuccessResult(BitConverter.GetBytes(ushort.Parse(text.Split(new char[1] { ',' })[1])));
			}
			if (address.StartsWithAndNumber("TC"))
			{
				return OperateResult.CreateSuccessResult(BitConverter.GetBytes(ushort.Parse(text.Split(new char[1] { ',' })[1])));
			}
			if (address.StartsWithAndNumber("TS"))
			{
				return OperateResult.CreateSuccessResult(BitConverter.GetBytes(ushort.Parse(text.Split(new char[1] { ',' })[2])));
			}
			if (address.StartsWithAndNumber("AT"))
			{
				return OperateResult.CreateSuccessResult(BitConverter.GetBytes(ushort.Parse(text.Split(new char[1] { ',' })[1])));
			}
			return OperateResult.CreateSuccessResult(BitConverter.GetBytes(ushort.Parse(text)));
		}
		catch (Exception ex)
		{
			return new OperateResult<byte[]>(ex.Message + " Ack: " + ack.ToHexString(' '));
		}
	}
}
