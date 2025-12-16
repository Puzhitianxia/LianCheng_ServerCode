using PLCConnecter.Reflection;
using PLCConnecter.Serial;

namespace PLCConnecter.Profinet.Keyence;

public class KeyenceSR2000Serial : SerialBase, IKeyenceSR2000Series
{
	public KeyenceSR2000Serial()
	{
		base.ReceiveTimeOut = 10000;
		base.SleepTime = 20;
	}

	[PlcMqttApi]
	public OperateResult<string> ReadBarcode()
	{
		return KeyenceSR2000Helper.ReadBarcode(ReadFromCoreServer);
	}

	[PlcMqttApi]
	public OperateResult Reset()
	{
		return KeyenceSR2000Helper.Reset(ReadFromCoreServer);
	}

	[PlcMqttApi]
	public OperateResult OpenIndicator()
	{
		return KeyenceSR2000Helper.OpenIndicator(ReadFromCoreServer);
	}

	[PlcMqttApi]
	public OperateResult CloseIndicator()
	{
		return KeyenceSR2000Helper.CloseIndicator(ReadFromCoreServer);
	}

	[PlcMqttApi]
	public OperateResult<string> ReadVersion()
	{
		return KeyenceSR2000Helper.ReadVersion(ReadFromCoreServer);
	}

	[PlcMqttApi]
	public OperateResult<string> ReadCommandState()
	{
		return KeyenceSR2000Helper.ReadCommandState(ReadFromCoreServer);
	}

	[PlcMqttApi]
	public OperateResult<string> ReadErrorState()
	{
		return KeyenceSR2000Helper.ReadErrorState(ReadFromCoreServer);
	}

	[PlcMqttApi]
	public OperateResult<bool> CheckInput(int number)
	{
		return KeyenceSR2000Helper.CheckInput(number, ReadFromCoreServer);
	}

	[PlcMqttApi]
	public OperateResult SetOutput(int number, bool value)
	{
		return KeyenceSR2000Helper.SetOutput(number, value, ReadFromCoreServer);
	}

	[PlcMqttApi]
	public OperateResult<int[]> ReadRecord()
	{
		return KeyenceSR2000Helper.ReadRecord(ReadFromCoreServer);
	}

	[PlcMqttApi]
	public OperateResult Lock()
	{
		return KeyenceSR2000Helper.Lock(ReadFromCoreServer);
	}

	[PlcMqttApi]
	public OperateResult UnLock()
	{
		return KeyenceSR2000Helper.UnLock(ReadFromCoreServer);
	}

	[PlcMqttApi]
	public OperateResult<string> ReadCustomer(string command)
	{
		return KeyenceSR2000Helper.ReadCustomer(command, ReadFromCoreServer);
	}

	public override string ToString()
	{
		return $"KeyenceSR2000Serial[{base.PortName}:{base.BaudRate}]";
	}
}
