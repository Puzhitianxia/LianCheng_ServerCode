using PLCConnecter.Reflection;

namespace PLCConnecter.Profinet.Keyence;

internal interface IKeyenceSR2000Series
{
	[PlcMqttApi]
	OperateResult<string> ReadBarcode();

	[PlcMqttApi]
	OperateResult Reset();

	[PlcMqttApi]
	OperateResult OpenIndicator();

	[PlcMqttApi]
	OperateResult CloseIndicator();

	[PlcMqttApi]
	OperateResult<string> ReadVersion();

	[PlcMqttApi]
	OperateResult<string> ReadCommandState();

	[PlcMqttApi]
	OperateResult<string> ReadErrorState();

	[PlcMqttApi]
	OperateResult<bool> CheckInput(int number);

	[PlcMqttApi]
	OperateResult SetOutput(int number, bool value);

	[PlcMqttApi]
	OperateResult<int[]> ReadRecord();

	[PlcMqttApi]
	OperateResult Lock();

	[PlcMqttApi]
	OperateResult UnLock();

	[PlcMqttApi]
	OperateResult<string> ReadCustomer(string command);
}
