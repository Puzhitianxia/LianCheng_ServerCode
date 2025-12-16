using Newtonsoft.Json;
using PLCConnecter.Core;
using PLCConnecter.LogNet;
using PLCConnecter.Reflection;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace PLCConnecter;

public class PlcTimeOut
{
	private static long plcTimeoutId;

	private static List<PlcTimeOut> WaitHandleTimeOut;

	private static object listLock;

	private static Thread threadCheckTimeOut;

	private static long threadUniqueId;

	private static DateTime threadActiveTime;

	private static int activeDisableCount;

	public static long TimeoutDealCount;

	private static bool isLinuxPlatform;

	public long UniqueId { get; private set; }

	public DateTime StartTime { get; set; }

	public bool IsSuccessful { get; set; }

	public int DelayTime { get; set; }

	[JsonIgnore]
	public Socket WorkSocket { get; set; }

	public bool IsTimeout { get; set; }

	public static ILogNet TimeoutLogNet { get; set; }

	[PlcMqttApi(Description = "Get the number of current check timeout objects", HttpMethod = "GET")]
	public static int TimeOutCheckCount => WaitHandleTimeOut.Count;

	public PlcTimeOut()
	{
		UniqueId = Interlocked.Increment(ref plcTimeoutId);
		StartTime = DateTime.Now;
		IsSuccessful = false;
		IsTimeout = false;
	}

	public TimeSpan GetConsumeTime()
	{
		return DateTime.Now - StartTime;
	}

	public override string ToString()
	{
		return $"PlcTimeOut[{DelayTime}]";
	}

	public static void HandleTimeOutCheck(PlcTimeOut timeOut)
	{
		lock (listLock)
		{
			if ((DateTime.Now - threadActiveTime).TotalSeconds > 60.0)
			{
				threadActiveTime = DateTime.Now;
				if (Interlocked.Increment(ref activeDisableCount) >= 2)
				{
					CreateTimeoutCheckThread();
				}
			}
			WaitHandleTimeOut.Add(timeOut);
		}
	}

	[PlcMqttApi(Description = "Get the current list of all waiting timeout check objects, do not manually change the property value of the object", HttpMethod = "GET")]
	public static PlcTimeOut[] GetPlcTimeOutsSnapShoot()
	{
		lock (listLock)
		{
			return WaitHandleTimeOut.ToArray();
		}
	}

	public static PlcTimeOut HandleTimeOutCheck(Socket socket, int timeout)
	{
		PlcTimeOut plcTimeOut = new PlcTimeOut
		{
			DelayTime = timeout,
			IsSuccessful = false,
			StartTime = DateTime.Now,
			WorkSocket = socket
		};
		if (timeout > 0)
		{
			HandleTimeOutCheck(plcTimeOut);
		}
		return plcTimeOut;
	}

	static PlcTimeOut()
	{
		plcTimeoutId = 0L;
		WaitHandleTimeOut = new List<PlcTimeOut>(128);
		listLock = new object();
		threadUniqueId = 0L;
		activeDisableCount = 0;
		TimeoutDealCount = 0L;
		isLinuxPlatform = false;
		CreateTimeoutCheckThread();
	}

	private static void CreateTimeoutCheckThread()
	{
		threadActiveTime = DateTime.Now;
		try
		{
			threadCheckTimeOut?.Abort();
		}
		catch
		{
		}
		threadCheckTimeOut = new Thread(CheckTimeOut);
		threadCheckTimeOut.IsBackground = true;
		threadCheckTimeOut.Priority = ThreadPriority.AboveNormal;
		threadCheckTimeOut.Start(Interlocked.Increment(ref threadUniqueId));
	}

	private static void CheckTimeOut(object obj)
	{
		isLinuxPlatform = RuntimeInformation.IsOSPlatform(OSPlatform.Linux);
		long num = (long)obj;
		TimeoutLogNet?.WriteInfo("PLCConnecter.TimeoutThread", $"ID[{num}] CheckTimeOut start.");
		while (true)
		{
			PlcHelper.ThreadSleep(100);
			if (num != threadUniqueId)
			{
				break;
			}
			threadActiveTime = DateTime.Now;
			activeDisableCount = 0;
			lock (listLock)
			{
				for (int num2 = WaitHandleTimeOut.Count - 1; num2 >= 0; num2--)
				{
					PlcTimeOut plcTimeOut = WaitHandleTimeOut[num2];
					if (plcTimeOut.IsSuccessful)
					{
						WaitHandleTimeOut.RemoveAt(num2);
						Interlocked.Increment(ref TimeoutDealCount);
					}
					else
					{
						double num3 = (DateTime.Now - plcTimeOut.StartTime).TotalMilliseconds;
						if (num3 < 0.0)
						{
							plcTimeOut.StartTime = DateTime.Now;
							num3 = 0.0;
						}
						if (num3 > (double)plcTimeOut.DelayTime)
						{
							if (!plcTimeOut.IsSuccessful)
							{
								if (isLinuxPlatform)
								{
									try
									{
										plcTimeOut.WorkSocket?.Disconnect(reuseSocket: false);
									}
									catch
									{
									}
								}
								plcTimeOut.WorkSocket?.Close();
								plcTimeOut.IsTimeout = true;
							}
							WaitHandleTimeOut.RemoveAt(num2);
							Interlocked.Increment(ref TimeoutDealCount);
						}
					}
				}
			}
		}
		TimeoutLogNet?.WriteWarn("PLCConnecter.TimeoutThread", $"ID[{num}] break not same as {threadUniqueId}");
	}
}
