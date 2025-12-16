using PLCConnecter.BasicFramework;
using PLCConnecter.Core;
using PLCConnecter.Core.Net;
using PLCConnecter.Profinet.AllenBradley;
using PLCConnecter.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace PLCConnecter.Profinet.Omron;

public class OmronCipNet : AllenBradleyNet
{
	public OmronCipNet()
	{
	}

	public OmronCipNet(string ipAddress, int port = 44818)
		: base(ipAddress, port)
	{
	}

	private bool CheckAddressArrayTag(string address)
	{
		return Regex.IsMatch(address, "\\[[0-9]+\\]$");
	}

	protected override bool GetBoolWritePadding()
	{
		return true;
	}

	[PlcMqttApi("ReadByteArray", "")]
	public override OperateResult<byte[]> Read(string address, ushort length)
	{
		if (length > 1)
		{
			if (CheckAddressArrayTag(address))
			{
				return Read(new string[1] { address }, new ushort[1] { length });
			}
			return Read(new string[1] { address }, new ushort[1] { 1 });
		}
		return Read(new string[1] { address }, new ushort[1] { length });
	}

	[PlcMqttApi("ReadBoolArray", "")]
	public override OperateResult<bool[]> ReadBool(string address, ushort length)
	{
		if (address.StartsWith("i="))
		{
			return base.ReadBool(address, length);
		}
		OperateResult<byte[]> operateResult = Read(address, length);
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<bool[]>(operateResult);
		}
		if (CheckAddressArrayTag(address))
		{
			return OperateResult.CreateSuccessResult(operateResult.Content.Select((byte m) => m != 0).Take(length).ToArray());
		}
		return OperateResult.CreateSuccessResult(SoftBasic.ByteToBoolArray(operateResult.Content, length));
	}

	public override OperateResult<string> ReadString(string address, ushort length, Encoding encoding)
	{
		OperateResult<byte[]> operateResult = Read(address, length);
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<string>(operateResult);
		}
		try
		{
			int count = base.ByteTransform.TransUInt16(operateResult.Content, 0);
			return OperateResult.CreateSuccessResult(encoding.GetString(operateResult.Content, 2, count));
		}
		catch (Exception ex)
		{
			return new OperateResult<string>("Parse failed: " + ex.Message + Environment.NewLine + "Source: " + operateResult.Content.ToHexString(' '));
		}
	}

	protected override int GetWriteValueLength(string address, int length)
	{
		return (!CheckAddressArrayTag(address)) ? 1 : length;
	}

	public override OperateResult<T> ReadStruct<T>(string address, ushort length)
	{
		return ReadWriteNetHelper.ReadStruct<T>(this, address, length, base.ByteTransform, 2);
	}

	public override OperateResult Write(string address, string value, Encoding encoding)
	{
		if (string.IsNullOrEmpty(value))
		{
			value = string.Empty;
		}
		byte[] array = SoftBasic.SpliceArray<byte>(new byte[2], SoftBasic.ArrayExpandToLengthEven(encoding.GetBytes(value)));
		array[0] = BitConverter.GetBytes(array.Length - 2)[0];
		array[1] = BitConverter.GetBytes(array.Length - 2)[1];
		return WriteTag(address, 208, array);
	}

	[PlcMqttApi("WriteByte", "")]
	public override OperateResult Write(string address, byte value)
	{
		return WriteTag(address, 209, new byte[1] { value });
    }

    [PlcMqttApi("WriteSByte", "")]
    public OperateResult Write(string address, sbyte value)
    {
        return WriteTag(address, 194, new byte[1] { (byte)value });
    }

    [PlcMqttApi("WriteSByteArray", "")]
    public OperateResult Write(string address, sbyte[] value)
    {
        return WriteTag(address, 194, value.Select(x => (byte)x).ToArray(), (!PlcHelper.IsAddressEndWithIndex(address)) ? 1 : value.Length);
    }

    [PlcMqttApi("WriteCharArray", "")]
    public OperateResult Write(string address, char[] value)
    {
        return WriteTag(address, 209, value.Select(x => (byte)x).ToArray(), (!PlcHelper.IsAddressEndWithIndex(address)) ? 1 : value.Length);
    }

    [PlcMqttApi("WriteUSint", "")]
    public OperateResult WriteUsint(string address, byte value)
    {
        return WriteTag(address, 198, new byte[1] { value });
    }

    [PlcMqttApi("WriteUSintArray", "")]
    public OperateResult WriteUsint(string address, byte[] value)
    {
        return WriteTag(address, 198, value, (!PlcHelper.IsAddressEndWithIndex(address)) ? 1 : value.Length);
    }

    [PlcMqttApi("WriteWord", "")]
    public OperateResult WriteWord(string address, ushort value)
    {
        return WriteTag(address, 210, BitConverter.GetBytes(value));
    }

    [PlcMqttApi("WriteWordArray", "")]
    public OperateResult WriteWord(string address, ushort[] value)
    {
        return WriteTag(address, 210, base.ByteTransform.TransByte(value), GetWriteValueLength(address, value.Length));
    }

    [PlcMqttApi("WriteDWord", "")]
    public OperateResult WriteDWord(string address, uint value)
    {
        return WriteTag(address, 211, BitConverter.GetBytes(value));
    }

    [PlcMqttApi("WriteDWordArray", "")]
    public OperateResult WriteDWord(string address, uint[] value)
    {
        return WriteTag(address, 211, base.ByteTransform.TransByte(value), GetWriteValueLength(address, value.Length));
    }

    [PlcMqttApi("WriteLWord", "")]
    public OperateResult WriteLWord(string address, ulong value)
    {
        return WriteTag(address, 212, BitConverter.GetBytes(value));
    }

    [PlcMqttApi("WriteDWordArray", "")]
    public OperateResult WriteLWord(string address, ulong[] value)
    {
        return WriteTag(address, 212, base.ByteTransform.TransByte(value), GetWriteValueLength(address, value.Length));
    }

    [PlcMqttApi("WriteDate", "")]
    public OperateResult WriteDate(string address, byte[] value)
    {
        return WriteTag(address, 8, value);
    }

	[PlcMqttApi("WriteTimeAndDateArray", "")]
	public OperateResult WriteDateArray(string address, DateTime[] value)
	{
		return WriteTag(address, 8, value.SelectMany(d => ByteTransform.TransByte((d.Date - new DateTime(1970, 1, 1)).Ticks * 100)).ToArray());
	}

	[PlcMqttApi("WriteTime", "")]
    public OperateResult WriteTime(string address, byte[] value)
    {
        return WriteTag(address, 9, value);
    }

    [PlcMqttApi("WriteTimeArray", "")]
    public OperateResult WriteTimeArray(string address, TimeSpan[] value)
    {
        return WriteTag(address, 9, value.SelectMany(t => ByteTransform.TransByte(t.Ticks * 100)).ToArray());
    }

    [PlcMqttApi("WriteTimeAndDate", "")]
    public OperateResult WriteTimeAndDate(string address, byte[] value)
    {
        return WriteTag(address, 10, value);
    }

	[PlcMqttApi("WriteTimeAndDateArray", "")]
	public OperateResult WriteTimeAndDateArray(string address, DateTime[] value)
	{
        return WriteTag(address, 10, value.SelectMany(d => ByteTransform.TransByte((d - new DateTime(1970, 1, 1)).Ticks * 100)).ToArray());
	}

	public override async Task<OperateResult<byte[]>> ReadAsync(string address, ushort length)
	{
		if (length > 1)
		{
			if (CheckAddressArrayTag(address))
			{
				return await ReadAsync(new string[1] { address }, new ushort[1] { length });
			}
			return await ReadAsync(new string[1] { address }, new ushort[1] { 1 });
		}
		return await ReadAsync(new string[1] { address }, new ushort[1] { length });
	}

	public override async Task<OperateResult<bool[]>> ReadBoolAsync(string address, ushort length)
	{
		if (address.StartsWith("i="))
		{
			return await base.ReadBoolAsync(address, length);
		}
		OperateResult<byte[]> read = await ReadAsync(address, length);
		if (!read.IsSuccess)
		{
			return OperateResult.CreateFailedResult<bool[]>(read);
		}
		if (CheckAddressArrayTag(address))
		{
			return OperateResult.CreateSuccessResult(read.Content.Select((byte m) => m != 0).Take(length).ToArray());
		}
		return OperateResult.CreateSuccessResult(SoftBasic.ByteToBoolArray(read.Content, length));
	}

	public override async Task<OperateResult<string>> ReadStringAsync(string address, ushort length, Encoding encoding)
	{
		OperateResult<byte[]> read = await ReadAsync(address, length);
		if (!read.IsSuccess)
		{
			return OperateResult.CreateFailedResult<string>(read);
		}
		try
		{
			return OperateResult.CreateSuccessResult(encoding.GetString(count: base.ByteTransform.TransUInt16(read.Content, 0), bytes: read.Content, index: 2));
		}
		catch (Exception ex)
		{
			return new OperateResult<string>("Parse failed: " + ex.Message + Environment.NewLine + "Source: " + read.Content.ToHexString(' '));
		}
	}

	public override async Task<OperateResult> WriteAsync(string address, string value, Encoding encoding)
	{
		if (string.IsNullOrEmpty(value))
		{
			value = string.Empty;
		}
		byte[] data = SoftBasic.SpliceArray<byte>(new byte[2], SoftBasic.ArrayExpandToLengthEven(encoding.GetBytes(value)));
		data[0] = BitConverter.GetBytes(data.Length - 2)[0];
		data[1] = BitConverter.GetBytes(data.Length - 2)[1];
		return await WriteTagAsync(address, 208, data);
	}

	public override async Task<OperateResult> WriteAsync(string address, byte value)
	{
		return await WriteTagAsync(address, 209, new byte[1] { value });
	}

	public override string ToString()
	{
		return $"OmronCipNet[{IpAddress}:{Port}]";
	}
}
