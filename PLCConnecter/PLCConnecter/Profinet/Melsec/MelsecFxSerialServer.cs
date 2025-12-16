using System;
using System.Text;
using PLCConnecter.BasicFramework;
using PLCConnecter.Core;
using PLCConnecter.Core.Device;
using PLCConnecter.Core.IMessage;
using PLCConnecter.Core.Net;
using PLCConnecter.Profinet.Melsec.Helper;
using PLCConnecter.Reflection;

namespace PLCConnecter.Profinet.Melsec;

public class MelsecFxSerialServer : DeviceServer
{
	private SoftBuffer softBuffer;

	private const int DataPoolLength = 65536;

	public bool IsNewVersion { get; set; }

	public MelsecFxSerialServer()
	{
		base.WordLength = 1;
		base.ByteTransform = new RegularByteTransform();
		LogMsgFormatBinary = false;
		softBuffer = new SoftBuffer(131072);
	}

	[PlcMqttApi("ReadByteArray", "")]
	public override OperateResult<byte[]> Read(string address, ushort length)
	{
		OperateResult<ushort> operateResult = MelsecFxSerialHelper.FxCalculateWordStartAddress(address, IsNewVersion);
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<byte[]>(operateResult);
		}
		return OperateResult.CreateSuccessResult(softBuffer.GetBytes(operateResult.Content, length * 2));
	}

	[PlcMqttApi("WriteByteArray", "")]
	public override OperateResult Write(string address, byte[] value)
	{
		OperateResult<ushort> operateResult = MelsecFxSerialHelper.FxCalculateWordStartAddress(address, IsNewVersion);
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<byte[]>(operateResult);
		}
		softBuffer.SetBytes(value, operateResult.Content);
		return OperateResult.CreateSuccessResult();
	}

	[PlcMqttApi("ReadBoolArray", "")]
	public override OperateResult<bool[]> ReadBool(string address, ushort length)
	{
		OperateResult<ushort, ushort, ushort> operateResult = MelsecFxSerialHelper.FxCalculateBoolStartAddress(address, IsNewVersion);
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<bool[]>(operateResult);
		}
		return OperateResult.CreateSuccessResult(softBuffer.GetBool(operateResult.Content1 * 8 + operateResult.Content3, length));
	}

	[PlcMqttApi("WriteBoolArray", "")]
	public override OperateResult Write(string address, bool[] value)
	{
		OperateResult<ushort, ushort, ushort> operateResult = MelsecFxSerialHelper.FxCalculateBoolStartAddress(address, IsNewVersion);
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<bool[]>(operateResult);
		}
		softBuffer.SetBool(value, operateResult.Content1 * 8 + operateResult.Content3);
		return OperateResult.CreateSuccessResult();
	}

	protected override INetMessage GetNewNetMessage()
	{
		return null;
	}

	protected override OperateResult<byte[]> ReadFromCoreServer(PipeSession session, byte[] receive)
	{
		if (receive[1] == 48)
		{
			return ReadByCommand(receive, 2);
		}
		if (receive[1] == 49)
		{
			return WriteByCommand(receive, 2);
		}
		if (receive[1] == 55)
		{
			return WriteBitByCommand(receive, 2, value: true);
		}
		if (receive[1] == 56)
		{
			return WriteBitByCommand(receive, 2, value: false);
		}
		if (receive[1] == 69)
		{
			if (receive[2] == 48)
			{
				return ReadByCommand(receive, 4);
			}
			if (receive[2] == 49)
			{
				return WriteByCommand(receive, 4);
			}
		}
		return OperateResult.CreateSuccessResult(new byte[0]);
	}

	private OperateResult<byte[]> ReadByCommand(byte[] cmd, int offset)
	{
		int index = Convert.ToInt32(Encoding.ASCII.GetString(cmd, offset, 4), 16);
		int length = Convert.ToInt32(Encoding.ASCII.GetString(cmd, offset + 4, 2), 16);
		return OperateResult.CreateSuccessResult(BuildReadResponse(softBuffer.GetBytes(index, length)));
	}

	private OperateResult<byte[]> WriteByCommand(byte[] cmd, int offset)
	{
		int destIndex = Convert.ToInt32(Encoding.ASCII.GetString(cmd, offset, 4), 16);
		int num = Convert.ToInt32(Encoding.ASCII.GetString(cmd, offset + 4, 2), 16);
		if (num * 2 == cmd.Length - offset - 9)
		{
			byte[] array = new byte[num];
			for (int i = 0; i < array.Length; i++)
			{
				int num2 = Convert.ToInt32(Encoding.ASCII.GetString(cmd, 6 + offset + i * 2, 2), 16);
				array[i] = (byte)num2;
			}
			softBuffer.SetBytes(array, destIndex);
			return OperateResult.CreateSuccessResult(new byte[2] { 6, 3 });
		}
		return OperateResult.CreateSuccessResult(new byte[0]);
	}

	private OperateResult<byte[]> WriteBitByCommand(byte[] cmd, int offset, bool value)
	{
		byte[] bytes = new byte[4]
		{
			cmd[offset + 2],
			cmd[offset + 3],
			cmd[offset],
			cmd[offset + 1]
		};
		int num = Convert.ToInt32(Encoding.ASCII.GetString(bytes), 16);
		if (IsNewVersion)
		{
			if (num >= 2048 && num < 10048)
			{
				num = 278528 + (num - 2048);
			}
			else if (num >= 1024 && num < 1280)
			{
				num = 288000 + (num - 1024);
			}
			else if (num >= 1280 && num < 1536)
			{
				num = 286208 + (num - 1280);
			}
			else if (num >= 0 && num < 1024)
			{
				num = 288512 + num;
			}
		}
		softBuffer.SetBool(value, num);
		return OperateResult.CreateSuccessResult(new byte[2] { 6, 3 });
	}

	private byte[] BuildReadResponse(byte[] data)
	{
		byte[] array = new byte[4 + data.Length * 2];
		array[0] = 2;
		for (int i = 0; i < data.Length; i++)
		{
			array[1 + 2 * i] = SoftBasic.BuildAsciiBytesFrom(data[i])[0];
			array[2 + 2 * i] = SoftBasic.BuildAsciiBytesFrom(data[i])[1];
		}
		array[^3] = 3;
		MelsecHelper.FxCalculateCRC(array).CopyTo(array, array.Length - 2);
		return array;
	}

	public override string ToString()
	{
		return $"MelsecFxSerialServer[{base.Port}]";
	}
}
