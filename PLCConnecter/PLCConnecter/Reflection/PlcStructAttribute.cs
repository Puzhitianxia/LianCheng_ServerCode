using System;

namespace PLCConnecter.Reflection;

public class PlcStructAttribute : Attribute
{
	public int Index { get; set; }

	public int Length { get; set; }

	public string Encoding { get; set; }

	public int StringMode { get; set; }

	public PlcStructAttribute(int index)
	{
		Index = index;
	}

	public PlcStructAttribute(int index, int length)
		: this(index)
	{
		Length = length;
	}

	public PlcStructAttribute(int index, int length, string encoding)
		: this(index, length)
	{
		Encoding = encoding;
	}

	public PlcStructAttribute(int index, int length, string encoding, int mode)
		: this(index, length, encoding)
	{
		StringMode = mode;
	}
}
