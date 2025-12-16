using System;
using System.IO.Ports;
using PLCConnecter.Core.Net;
using PLCConnecter.Core.Pipe;
using PLCConnecter.Reflection;

namespace PLCConnecter.Serial;

public class SerialBase : BinaryCommunication, IDisposable
{
	private bool disposedValue = false;

	private PipeSerialPort pipe;

	public override CommunicationPipe CommunicationPipe
	{
		get
		{
			return base.CommunicationPipe;
		}
		set
		{
			base.CommunicationPipe = value;
			if (value is PipeSerialPort pipeSerialPort)
			{
				pipe = pipeSerialPort;
			}
		}
	}

	[PlcMqttApi(Description = "Gets or sets a value indicating whether the request sending (RTS) signal is enabled in serial communication.")]
	public bool RtsEnable
	{
		get
		{
			return pipe.RtsEnable;
		}
		set
		{
			pipe.RtsEnable = value;
		}
	}

	[PlcMqttApi(Description = "Get or set the number of consecutive empty data receptions, which is valid when data reception is completed, default is 1")]
	public int ReceiveEmptyDataCount
	{
		get
		{
			return pipe.ReceiveEmptyDataCount;
		}
		set
		{
			pipe.ReceiveEmptyDataCount = value;
		}
	}

	[PlcMqttApi(Description = "Whether to empty the buffer before sending data, the default is false")]
	public bool IsClearCacheBeforeRead
	{
		get
		{
			return pipe.IsClearCacheBeforeRead;
		}
		set
		{
			pipe.IsClearCacheBeforeRead = value;
		}
	}

	[PlcMqttApi(Description = "The port name of the current connection serial port information")]
	public string PortName { get; private set; }

	[PlcMqttApi(Description = "Baud rate of current connection serial port information")]
	public int BaudRate { get; private set; }

	public SerialBase()
	{
		CommunicationPipe = new PipeSerialPort();
	}

	public virtual void SerialPortInni(string portName)
	{
		pipe.SerialPortInni(portName);
	}

	public virtual void SerialPortInni(string portName, int baudRate)
	{
		SerialPortInni(portName, baudRate, 8, (StopBits)1, (Parity)0);
	}

	public virtual void SerialPortInni(string portName, int baudRate, int dataBits, StopBits stopBits, Parity parity)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		pipe.SerialPortInni(portName, baudRate, dataBits, stopBits, parity);
	}

	public void SerialPortInni(Action<SerialPort> initi)
	{
		pipe.SerialPortInni(initi);
		PortName = pipe.GetPipe().PortName;
		BaudRate = pipe.GetPipe().BaudRate;
	}

	public virtual OperateResult Open()
	{
		OperateResult<bool> operateResult = pipe.OpenCommunication();
		if (!operateResult.IsSuccess)
		{
			return operateResult;
		}
		if (operateResult.Content)
		{
			return InitializationOnConnect();
		}
		return OperateResult.CreateSuccessResult();
	}

	public bool IsOpen()
	{
		return pipe.GetPipe().IsOpen;
	}

	public void Close()
	{
		if (pipe.GetPipe().IsOpen)
		{
			ExtraOnDisconnect();
			pipe.CloseCommunication();
		}
	}

	protected virtual void Dispose(bool disposing)
	{
		if (!disposedValue)
		{
			if (disposing)
			{
				pipe?.CloseCommunication();
			}
			disposedValue = true;
		}
	}

	public void Dispose()
	{
		Dispose(disposing: true);
	}

	public override string ToString()
	{
		return $"SerialBase{CommunicationPipe}";
	}
}
