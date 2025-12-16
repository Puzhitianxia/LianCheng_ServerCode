using System;

namespace PLCConnecter.Reflection;

[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public class PlcRedisListAttribute : Attribute
{
	public string ListKey { get; set; }

	public long StartIndex { get; set; }

	public long EndIndex { get; set; } = -1L;

	public PlcRedisListAttribute(string listKey)
	{
		ListKey = listKey;
	}

	public PlcRedisListAttribute(string listKey, long startIndex)
	{
		ListKey = listKey;
		StartIndex = startIndex;
	}

	public PlcRedisListAttribute(string listKey, long startIndex, long endIndex)
	{
		ListKey = listKey;
		StartIndex = startIndex;
		EndIndex = endIndex;
	}
}
