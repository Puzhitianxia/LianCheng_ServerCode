using System.Diagnostics;
using System.Threading.Tasks;
using PLCConnecter.ModBus;
using PLCConnecter.Reflection;

namespace PLCConnecter.Profinet.XINJE;

public class XinJETcpNet : ModbusTcpNet
{
	public XinJESeries Series { get; set; }

	public XinJETcpNet()
	{
		Series = XinJESeries.XC;
	}

	public XinJETcpNet(string ipAddress, int port = 502, byte station = 1)
		: base(ipAddress, port, station)
	{
		Series = XinJESeries.XC;
	}

	public XinJETcpNet(XinJESeries series, string ipAddress, int port = 502, byte station = 1)
		: base(ipAddress, port, station)
	{
		Series = series;
	}

	public override OperateResult<string> TranslateToModbusAddress(string address, byte modbusCode)
	{
		return XinJEHelper.PraseXinJEAddress(Series, address, modbusCode);
	}

	[PlcMqttApi("ReadByteArray", "")]
	public override OperateResult<byte[]> Read(string address, ushort length)
	{
		return XinJEHelper.Read(this, address, length, base.Read);
	}

	[PlcMqttApi("WriteByteArray", "")]
	public override OperateResult Write(string address, byte[] value)
	{
		return XinJEHelper.Write(this, address, value, base.Write);
	}

	[PlcMqttApi("WriteInt16", "")]
	public override OperateResult Write(string address, short value)
	{
		return XinJEHelper.Write(this, address, value, base.Write);
	}

	[PlcMqttApi("WriteUInt16", "")]
	public override OperateResult Write(string address, ushort value)
	{
		return XinJEHelper.Write(this, address, value, base.Write);
	}

	[PlcMqttApi("ReadBoolArray", "")]
	public override OperateResult<bool[]> ReadBool(string address, ushort length)
	{
		return XinJEHelper.ReadBool(this, address, length, base.ReadBool);
	}

	[PlcMqttApi("WriteBoolArray", "")]
	public override OperateResult Write(string address, bool[] values)
	{
		return XinJEHelper.Write(this, address, values, base.Write);
	}

	[PlcMqttApi("WriteBool", "")]
	public override OperateResult Write(string address, bool value)
	{
		return XinJEHelper.Write(this, address, value, base.Write);
	}

	public override async Task<OperateResult<byte[]>> ReadAsync(string address, ushort length)
	{
		return await XinJEHelper.ReadAsync(this, address, length, [DebuggerHidden] (string address, ushort length) => base.ReadAsync(address, length));
	}

	public override async Task<OperateResult> WriteAsync(string address, byte[] value)
	{
		return await XinJEHelper.WriteAsync(this, address, value, [DebuggerHidden] (string address, byte[] value) => base.WriteAsync(address, value));
	}

	public override async Task<OperateResult> WriteAsync(string address, short value)
	{
		return await XinJEHelper.WriteAsync(this, address, value, [DebuggerHidden] (string address, short value) => base.WriteAsync(address, value));
	}

	public override async Task<OperateResult> WriteAsync(string address, ushort value)
	{
		return await XinJEHelper.WriteAsync(this, address, value, [DebuggerHidden] (string address, ushort value) => base.WriteAsync(address, value));
	}

	public override async Task<OperateResult<bool[]>> ReadBoolAsync(string address, ushort length)
	{
		return await XinJEHelper.ReadBoolAsync(this, address, length, [DebuggerHidden] (string address, ushort length) => base.ReadBoolAsync(address, length));
	}

	public override async Task<OperateResult> WriteAsync(string address, bool[] values)
	{
		return await XinJEHelper.WriteAsync(this, address, values, [DebuggerHidden] (string address, bool[] values) => base.WriteAsync(address, values));
	}

	public override async Task<OperateResult> WriteAsync(string address, bool value)
	{
		return await XinJEHelper.WriteAsync(this, address, value, [DebuggerHidden] (string address, bool value) => base.WriteAsync(address, value));
	}

	public override string ToString()
	{
		return $"XinJETcpNet<{Series}>[{IpAddress}:{Port}]";
	}
}
