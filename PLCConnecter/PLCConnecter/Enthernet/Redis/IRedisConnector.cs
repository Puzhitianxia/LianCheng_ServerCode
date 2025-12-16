using System;
using PLCConnecter.Algorithms.ConnectPool;

namespace PLCConnecter.Enthernet.Redis;

public class IRedisConnector : IConnector
{
	public bool IsConnectUsing { get; set; }

	public string GuidToken { get; set; }

	public DateTime LastUseTime { get; set; }

	public RedisClient Redis { get; set; }

	public void Close()
	{
		Redis?.ConnectClose();
	}

	public void Open()
	{
		Redis?.SetPersistentConnection();
	}
}
