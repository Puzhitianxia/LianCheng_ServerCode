using System;

namespace PLCConnecter.Reflection;

[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public class PlcRedisKeyAttribute : Attribute
{
	public string KeyName { get; set; }

	public PlcRedisKeyAttribute(string key)
	{
		KeyName = key;
	}
}
