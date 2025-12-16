using System;

namespace PLCConnecter.Reflection;

[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public class PlcRedisHashFieldAttribute : Attribute
{
	public string HaskKey { get; set; }

	public string Field { get; set; }

	public PlcRedisHashFieldAttribute(string hashKey, string filed)
	{
		HaskKey = hashKey;
		Field = filed;
	}
}
