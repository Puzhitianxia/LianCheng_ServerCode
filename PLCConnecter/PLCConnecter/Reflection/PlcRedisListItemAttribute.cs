using System;

namespace PLCConnecter.Reflection;

[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public class PlcRedisListItemAttribute : Attribute
{
	public string ListKey { get; set; }

	public long Index { get; set; }

	public PlcRedisListItemAttribute(string listKey, long index)
	{
		ListKey = listKey;
		Index = index;
	}
}
