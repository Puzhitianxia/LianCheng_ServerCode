using System.Diagnostics;
using System.Threading.Tasks;
using PLCConnecter.BasicFramework;
using PLCConnecter.Core;
using PLCConnecter.Core.Device;
using PLCConnecter.Core.IMessage;
using PLCConnecter.Profinet.YASKAWA.Helper;
using PLCConnecter.Reflection;

namespace PLCConnecter.Profinet.YASKAWA;

public class MemobusTcpNet : DeviceTcpNet, IMemobus, IReadWriteDevice, IReadWriteNet
{
	private byte cpuTo = 2;

	private byte cpuFrom = 1;

	private readonly SoftIncrementCount softIncrementCount;

	public byte CpuTo
	{
		get
		{
			return cpuTo;
		}
		set
		{
			cpuTo = value;
		}
	}

	public byte CpuFrom
	{
		get
		{
			return cpuFrom;
		}
		set
		{
			cpuFrom = value;
		}
	}

	public MemobusTcpNet()
	{
		softIncrementCount = new SoftIncrementCount(255L, 0L);
		base.WordLength = 1;
		base.ByteTransform = new RegularByteTransform(DataFormat.CDAB);
	}

	public MemobusTcpNet(string ipAddress, int port = 502)
		: this()
	{
		IpAddress = ipAddress;
		Port = port;
	}

	protected override INetMessage GetNewNetMessage()
	{
		return new MemobusMessage();
	}

	public override byte[] PackCommandWithHeader(byte[] command)
	{
		return MemobusHelper.PackCommandWithHeader(command, softIncrementCount.GetCurrentValue());
	}

	public override OperateResult<byte[]> UnpackResponseContent(byte[] send, byte[] response)
	{
		return MemobusHelper.UnpackResponseContent(send, response);
	}

	[PlcMqttApi("ReadBoolArray", "")]
	public override OperateResult<bool[]> ReadBool(string address, ushort length)
	{
		return MemobusHelper.ReadBool(this, address, length);
	}

	[PlcMqttApi("WriteBool", "")]
	public override OperateResult Write(string address, bool value)
	{
		return MemobusHelper.Write(this, address, value);
	}

	[PlcMqttApi("WriteBoolArray", "")]
	public override OperateResult Write(string address, bool[] value)
	{
		return MemobusHelper.Write(this, address, value);
	}

	[PlcMqttApi("ReadByteArray", "")]
	public override OperateResult<byte[]> Read(string address, ushort length)
	{
		return MemobusHelper.Read(this, address, length);
	}

	[PlcMqttApi("WriteByteArray", "")]
	public override OperateResult Write(string address, byte[] value)
	{
		return MemobusHelper.Write(this, address, value);
	}

	[PlcMqttApi("WriteInt16", "")]
	public override OperateResult Write(string address, short value)
	{
		if (ushort.TryParse(address, out var _))
		{
			return MemobusHelper.Write(this, address, value, base.Write);
		}
		return base.Write(address, value);
	}

	[PlcMqttApi("WriteUInt16", "")]
	public override OperateResult Write(string address, ushort value)
	{
		if (ushort.TryParse(address, out var _))
		{
			return MemobusHelper.Write(this, address, value, base.Write);
		}
		return base.Write(address, value);
	}

	public override async Task<OperateResult<bool[]>> ReadBoolAsync(string address, ushort length)
	{
		return await MemobusHelper.ReadBoolAsync(this, address, length).ConfigureAwait(continueOnCapturedContext: false);
	}

	public override async Task<OperateResult> WriteAsync(string address, bool value)
	{
		return await MemobusHelper.WriteAsync(this, address, value).ConfigureAwait(continueOnCapturedContext: false);
	}

	public override async Task<OperateResult> WriteAsync(string address, bool[] value)
	{
		return await MemobusHelper.WriteAsync(this, address, value).ConfigureAwait(continueOnCapturedContext: false);
	}

	public override async Task<OperateResult<byte[]>> ReadAsync(string address, ushort length)
	{
		return await MemobusHelper.ReadAsync(this, address, length).ConfigureAwait(continueOnCapturedContext: false);
	}

	public override async Task<OperateResult> WriteAsync(string address, byte[] value)
	{
		return await MemobusHelper.WriteAsync(this, address, value).ConfigureAwait(continueOnCapturedContext: false);
	}

	public override async Task<OperateResult> WriteAsync(string address, short value)
	{
		if (ushort.TryParse(address, out var _))
		{
			return await MemobusHelper.WriteAsync(this, address, value, [DebuggerHidden] (string address, short value) => base.WriteAsync(address, value)).ConfigureAwait(continueOnCapturedContext: false);
		}
		return await base.WriteAsync(address, value).ConfigureAwait(continueOnCapturedContext: false);
	}

	public override async Task<OperateResult> WriteAsync(string address, ushort value)
	{
		if (ushort.TryParse(address, out var _))
		{
			return await MemobusHelper.WriteAsync(this, address, value, [DebuggerHidden] (string address, ushort value) => base.WriteAsync(address, value)).ConfigureAwait(continueOnCapturedContext: false);
		}
		return await base.WriteAsync(address, value).ConfigureAwait(continueOnCapturedContext: false);
	}

	public OperateResult<byte[]> ReadRandom(string[] address)
	{
		return MemobusHelper.ReadRandom(this, address);
	}

	public OperateResult<byte[]> ReadRandom(ushort[] address)
	{
		return MemobusHelper.ReadRandom(this, address);
	}

	public OperateResult WriteRandom(ushort[] address, byte[] value)
	{
		return MemobusHelper.WriteRandom(this, address, value);
	}

	public async Task<OperateResult<byte[]>> ReadRandomAsync(string[] address)
	{
		return await MemobusHelper.ReadRandomAsync(this, address).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task<OperateResult<byte[]>> ReadRandomAsync(ushort[] address)
	{
		return await MemobusHelper.ReadRandomAsync(this, address).ConfigureAwait(continueOnCapturedContext: false);
	}

	public async Task<OperateResult> WriteRandomAsync(ushort[] address, byte[] value)
	{
		return await MemobusHelper.WriteRandomAsync(this, address, value).ConfigureAwait(continueOnCapturedContext: false);
	}

	public override string ToString()
	{
		return $"MemobusTcpNet[{IpAddress}:{Port}]";
	}
}
