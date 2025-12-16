using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using PLCConnecter.Secs.Helper;

namespace PLCConnecter.Secs.Types;

public class SecsValue
{
	private object obj = null;

	private int length = 1;

	public SecsItemType ItemType { get; set; }

	public int Length => length;

	public object Value
	{
		get
		{
			return obj;
		}
		set
		{
			if (ItemType == SecsItemType.None && value != null)
			{
				throw new ArgumentException("Must set ItemType before set value.", "value");
			}
			obj = value;
			length = GetValueLength(this);
		}
	}

	public SecsValue()
	{
		ItemType = SecsItemType.None;
	}

	public SecsValue(string value)
		: this(SecsItemType.ASCII, value)
	{
	}

	public SecsValue(string[] value)
	{
		ItemType = SecsItemType.List;
		List<SecsValue> list = new List<SecsValue>();
		if (value == null)
		{
			value = new string[0];
		}
		string[] array = value;
		foreach (string value2 in array)
		{
			list.Add(new SecsValue(value2));
		}
		Value = list.ToArray();
	}

	public SecsValue(sbyte value)
		: this(SecsItemType.SByte, value)
	{
	}

	public SecsValue(sbyte[] value)
		: this(SecsItemType.SByte, value)
	{
	}

	public SecsValue(byte value)
		: this(SecsItemType.Byte, value)
	{
	}

	public SecsValue(short value)
		: this(SecsItemType.Int16, value)
	{
	}

	public SecsValue(short[] value)
		: this(SecsItemType.Int16, value)
	{
	}

	public SecsValue(ushort value)
		: this(SecsItemType.UInt16, value)
	{
	}

	public SecsValue(ushort[] value)
		: this(SecsItemType.UInt16, value)
	{
	}

	public SecsValue(int value)
		: this(SecsItemType.Int32, value)
	{
	}

	public SecsValue(int[] value)
		: this(SecsItemType.Int32, value)
	{
	}

	public SecsValue(uint value)
		: this(SecsItemType.UInt32, value)
	{
	}

	public SecsValue(uint[] value)
		: this(SecsItemType.UInt32, value)
	{
	}

	public SecsValue(long value)
		: this(SecsItemType.Int64, value)
	{
	}

	public SecsValue(long[] value)
		: this(SecsItemType.Int64, value)
	{
	}

	public SecsValue(ulong value)
		: this(SecsItemType.UInt64, value)
	{
	}

	public SecsValue(ulong[] value)
		: this(SecsItemType.UInt64, value)
	{
	}

	public SecsValue(float value)
		: this(SecsItemType.Single, value)
	{
	}

	public SecsValue(float[] value)
		: this(SecsItemType.Single, value)
	{
	}

	public SecsValue(double value)
		: this(SecsItemType.Double, value)
	{
	}

	public SecsValue(double[] value)
		: this(SecsItemType.Double, value)
	{
	}

	public SecsValue(byte[] value)
	{
		ItemType = SecsItemType.Binary;
		Value = value;
	}

	public SecsValue(bool value)
		: this(SecsItemType.Bool, value)
	{
	}

	public SecsValue(bool[] value)
		: this(SecsItemType.Bool, value)
	{
	}

	public SecsValue(IEnumerable<object> value)
	{
		ItemType = SecsItemType.List;
		List<SecsValue> list = new List<SecsValue>();
		if (value == null)
		{
			value = new object[0];
		}
		foreach (object item in value)
		{
			Type type = item.GetType();
			if (type == typeof(SecsValue))
			{
				list.Add((SecsValue)item);
			}
			if (type == typeof(bool))
			{
				list.Add(new SecsValue((bool)item));
			}
			if (type == typeof(bool[]))
			{
				list.Add(new SecsValue((bool[])item));
			}
			if (type == typeof(sbyte))
			{
				list.Add(new SecsValue((sbyte)item));
			}
			if (type == typeof(sbyte[]))
			{
				list.Add(new SecsValue((sbyte[])item));
			}
			if (type == typeof(byte))
			{
				list.Add(new SecsValue((byte)item));
			}
			if (type == typeof(short))
			{
				list.Add(new SecsValue((short)item));
			}
			if (type == typeof(short[]))
			{
				list.Add(new SecsValue((short[])item));
			}
			if (type == typeof(ushort))
			{
				list.Add(new SecsValue((ushort)item));
			}
			if (type == typeof(ushort[]))
			{
				list.Add(new SecsValue((ushort[])item));
			}
			if (type == typeof(int))
			{
				list.Add(new SecsValue((int)item));
			}
			if (type == typeof(int[]))
			{
				list.Add(new SecsValue((int[])item));
			}
			if (type == typeof(uint))
			{
				list.Add(new SecsValue((uint)item));
			}
			if (type == typeof(uint[]))
			{
				list.Add(new SecsValue((uint[])item));
			}
			if (type == typeof(long))
			{
				list.Add(new SecsValue((long)item));
			}
			if (type == typeof(long[]))
			{
				list.Add(new SecsValue((long[])item));
			}
			if (type == typeof(ulong))
			{
				list.Add(new SecsValue((ulong)item));
			}
			if (type == typeof(ulong[]))
			{
				list.Add(new SecsValue((ulong[])item));
			}
			if (type == typeof(float))
			{
				list.Add(new SecsValue((float)item));
			}
			if (type == typeof(float[]))
			{
				list.Add(new SecsValue((float[])item));
			}
			if (type == typeof(double))
			{
				list.Add(new SecsValue((double)item));
			}
			if (type == typeof(double[]))
			{
				list.Add(new SecsValue((double[])item));
			}
			if (type == typeof(string))
			{
				list.Add(new SecsValue((string)item));
			}
			if (type == typeof(string[]))
			{
				list.Add(new SecsValue((string[])item));
			}
			if (type == typeof(byte[]))
			{
				list.Add(new SecsValue((byte[])item));
			}
			if (type == typeof(object[]))
			{
				list.Add(new SecsValue((object[])item));
			}
			if (type == typeof(List<object>))
			{
				list.Add(new SecsValue((List<object>)item));
			}
		}
		Value = list.ToArray();
	}

	public SecsValue(SecsItemType type, object value)
	{
		ItemType = type;
		Value = value;
	}

	public SecsValue(SecsItemType type, object value, int length)
	{
		ItemType = type;
		Value = value;
		this.length = length;
	}

	public SecsValue(XElement element)
	{
		if (element.Name == "List")
		{
			ItemType = SecsItemType.List;
			List<SecsValue> list = new List<SecsValue>();
			foreach (XElement item in element.Elements())
			{
				SecsValue secsValue = new SecsValue(item);
				if (secsValue != null)
				{
					list.Add(secsValue);
				}
			}
			Value = list.ToArray();
		}
		else if (element.Name == "SByte")
		{
			ItemType = SecsItemType.SByte;
			Value = GetObjectValue(element, sbyte.Parse);
		}
		else if (element.Name == "Byte")
		{
			ItemType = SecsItemType.Byte;
			Value = GetObjectValue(element, byte.Parse);
		}
		else if (element.Name == "Int16")
		{
			ItemType = SecsItemType.Int16;
			Value = GetObjectValue(element, short.Parse);
		}
		else if (element.Name == "UInt16")
		{
			ItemType = SecsItemType.UInt16;
			Value = GetObjectValue(element, ushort.Parse);
		}
		else if (element.Name == "Int32")
		{
			ItemType = SecsItemType.Int32;
			Value = GetObjectValue(element, int.Parse);
		}
		else if (element.Name == "UInt32")
		{
			ItemType = SecsItemType.UInt32;
			Value = GetObjectValue(element, uint.Parse);
		}
		else if (element.Name == "Int64")
		{
			ItemType = SecsItemType.Int64;
			Value = GetObjectValue(element, long.Parse);
		}
		else if (element.Name == "UInt64")
		{
			ItemType = SecsItemType.UInt64;
			Value = GetObjectValue(element, ulong.Parse);
		}
		else if (element.Name == "Single")
		{
			ItemType = SecsItemType.Single;
			Value = GetObjectValue(element, float.Parse);
		}
		else if (element.Name == "Double")
		{
			ItemType = SecsItemType.Double;
			Value = GetObjectValue(element, double.Parse);
		}
		else if (element.Name == "Bool")
		{
			ItemType = SecsItemType.Bool;
			Value = GetObjectValue(element, bool.Parse);
		}
		else if (element.Name == "ASCII")
		{
			ItemType = SecsItemType.ASCII;
			Value = GetAttribute(element, "Value", null, (string m) => m);
		}
		else if (element.Name == "Binary")
		{
			ItemType = SecsItemType.Binary;
			Value = GetAttribute(element, "Value", new byte[0], (string m) => m.ToHexBytes());
		}
		else if (element.Name == "JIS8")
		{
			ItemType = SecsItemType.JIS8;
			Value = GetAttribute(element, "Value", new byte[0], (string m) => m.ToHexBytes());
		}
		else
		{
			if (!(element.Name == "None"))
			{
				throw new ArgumentException("element");
			}
			ItemType = SecsItemType.None;
			Value = GetAttribute(element, "Value", null, (string m) => m);
		}
	}

	public XElement ToXElement()
	{
		if (ItemType == SecsItemType.List)
		{
			XElement xElement = new XElement("List");
			if (Value is IEnumerable<SecsValue> enumerable)
			{
				xElement.SetAttributeValue("Length", enumerable.Count());
				foreach (SecsValue item in enumerable)
				{
					xElement.Add(item.ToXElement());
				}
			}
			else
			{
				xElement.SetAttributeValue("Length", 0);
			}
			return xElement;
		}
		XElement xElement2 = new XElement(ItemType.ToString());
		xElement2.SetAttributeValue("Length", Length);
		if (ItemType == SecsItemType.Binary || ItemType == SecsItemType.JIS8)
		{
			xElement2.SetAttributeValue("Value", (Value as byte[]).ToHexString());
		}
		else if (ItemType == SecsItemType.ASCII)
		{
			xElement2.SetAttributeValue("Value", Value);
		}
		else if (ItemType != SecsItemType.None)
		{
			if (Value is Array array)
			{
				StringBuilder stringBuilder = new StringBuilder("[");
				for (int i = 0; i < array.Length; i++)
				{
					stringBuilder.Append(array.GetValue(i).ToString());
					if (i != array.Length - 1)
					{
						stringBuilder.Append(",");
					}
				}
				stringBuilder.Append("]");
				xElement2.SetAttributeValue("Value", stringBuilder.ToString());
			}
			else
			{
				xElement2.SetAttributeValue("Value", Value);
			}
		}
		return xElement2;
	}

	public byte[] ToSourceBytes()
	{
		return ToSourceBytes(Encoding.Default);
	}

	public byte[] ToSourceBytes(Encoding encoding)
	{
		if (ItemType == SecsItemType.None)
		{
			return new byte[0];
		}
		List<byte> list = new List<byte>();
		if (ItemType == SecsItemType.List)
		{
			Secs2.AddCodeAndValueSource(list, this, encoding);
			if (Value is SecsValue[] array)
			{
				SecsValue[] array2 = array;
				foreach (SecsValue secsValue in array2)
				{
					list.AddRange(secsValue.ToSourceBytes(encoding));
				}
			}
		}
		else
		{
			Secs2.AddCodeAndValueSource(list, this, encoding);
		}
		return list.ToArray();
	}

	private static string getSpace(int spaceDegree, bool format)
	{
		if (!format)
		{
			return string.Empty;
		}
		if (spaceDegree == 0)
		{
			return string.Empty;
		}
		return "".PadLeft(spaceDegree * 4, ' ');
	}

	private static string getSourceCode(SecsValue secsValue, bool format = true, int spaceDegree = 0)
	{
		if (secsValue.ItemType == SecsItemType.List)
		{
			StringBuilder stringBuilder = new StringBuilder("new object[] { ");
			if (format)
			{
				stringBuilder.Append(Environment.NewLine);
			}
			if (secsValue.Value is IEnumerable<SecsValue> enumerable)
			{
				foreach (SecsValue item in enumerable)
				{
					stringBuilder.Append(getSpace(spaceDegree + 1, format) + getSourceCode(item, format, spaceDegree + 1));
					stringBuilder.Append(",");
					if (format)
					{
						stringBuilder.Append(Environment.NewLine);
					}
					else
					{
						stringBuilder.Append(" ");
					}
				}
			}
			stringBuilder.Append((format ? getSpace(spaceDegree, format) : " ") + "}");
			return stringBuilder.ToString();
		}
		if (secsValue.ItemType == SecsItemType.Binary || secsValue.ItemType == SecsItemType.JIS8)
		{
			return "\"" + (secsValue.Value as byte[]).ToHexString() + "\".ToHexBytes( )";
		}
		if (secsValue.ItemType == SecsItemType.ASCII)
		{
			return $"\"{secsValue.Value}\"";
		}
		if (secsValue.ItemType == SecsItemType.Int16)
		{
			if (secsValue.Value is Array array)
			{
				return "new short[]{ " + getArrayString(array) + " }";
			}
			return $"(short){secsValue.Value}";
		}
		if (secsValue.ItemType == SecsItemType.Bool)
		{
			if (secsValue.Value is Array array2)
			{
				return "new bool[]{ " + getArrayString(array2) + " }";
			}
			return secsValue.Value.ToString().ToLower() ?? "";
		}
		if (secsValue.ItemType == SecsItemType.UInt16)
		{
			if (secsValue.Value is Array array3)
			{
				return "new ushort[]{ " + getArrayString(array3) + " }";
			}
			return $"(ushort){secsValue.Value}";
		}
		if (secsValue.ItemType == SecsItemType.Int32)
		{
			if (secsValue.Value is Array array4)
			{
				return "new int[]{ " + getArrayString(array4) + " }";
			}
			return $"{secsValue.Value}";
		}
		if (secsValue.ItemType == SecsItemType.UInt32)
		{
			if (secsValue.Value is Array array5)
			{
				return "new uint[]{ " + getArrayString(array5) + " }";
			}
			return $"(uint){secsValue.Value}";
		}
		if (secsValue.ItemType == SecsItemType.Int64)
		{
			if (secsValue.Value is Array array6)
			{
				return "new long[]{ " + getArrayString(array6) + " }";
			}
			return $"{secsValue.Value}L";
		}
		if (secsValue.ItemType == SecsItemType.UInt64)
		{
			if (secsValue.Value is Array array7)
			{
				return "new ulong[]{ " + getArrayString(array7) + " }";
			}
			return $"{secsValue.Value}UL";
		}
		if (secsValue.ItemType == SecsItemType.Single)
		{
			if (secsValue.Value is Array array8)
			{
				return "new float[]{ " + getArrayString(array8, "f") + " }";
			}
			return $"{secsValue.Value}f";
		}
		if (secsValue.ItemType == SecsItemType.Double)
		{
			if (secsValue.Value is Array array9)
			{
				return "new double[]{ " + getArrayString(array9, "d") + " }";
			}
			return $"{secsValue.Value}d";
		}
		if (secsValue.ItemType == SecsItemType.Byte)
		{
			if (secsValue.Value is Array array10)
			{
				return "new byte[]{ " + getArrayString(array10) + " }";
			}
			return $"(byte){secsValue.Value}";
		}
		if (secsValue.ItemType == SecsItemType.SByte)
		{
			if (secsValue.Value is Array array11)
			{
				return "new sbyte[]{ " + getArrayString(array11) + " }";
			}
			return $"(sbyte){secsValue.Value}";
		}
		if (secsValue.Value is Array)
		{
			return "Unkonw data";
		}
		return secsValue.Value.ToString();
	}

	private static string getArrayString(Array array, string tail = "")
	{
		StringBuilder stringBuilder = new StringBuilder("");
		for (int i = 0; i < array.Length; i++)
		{
			stringBuilder.Append(array.GetValue(i).ToString());
			if (!string.IsNullOrEmpty(tail))
			{
				stringBuilder.Append(tail);
			}
			if (i != array.Length - 1)
			{
				stringBuilder.Append(",");
			}
		}
		return stringBuilder.ToString();
	}

	public string ToSourceCode(bool format = false)
	{
		if (ItemType == SecsItemType.None)
		{
			return "SecsValue.EmptySecsValue( )";
		}
		StringBuilder stringBuilder = new StringBuilder("new SecsValue( ");
		stringBuilder.Append(getSourceCode(this, format));
		stringBuilder.Append(")");
		return stringBuilder.ToString();
	}

	private string getSMLString(SecsValue secsValue, bool format = true, int spaceDegree = 0)
	{
		if (secsValue.ItemType == SecsItemType.List)
		{
			StringBuilder stringBuilder = new StringBuilder("<L ");
			IEnumerable<SecsValue> enumerable = secsValue.Value as IEnumerable<SecsValue>;
			if (enumerable != null)
			{
				stringBuilder.Append($"[{enumerable.Count()}]");
			}
			else
			{
				stringBuilder.Append("[0]");
			}
			if (format)
			{
				stringBuilder.Append(Environment.NewLine);
			}
			if (enumerable != null)
			{
				foreach (SecsValue item in enumerable)
				{
					stringBuilder.Append(getSpace(spaceDegree + 1, format) + getSMLString(item, format, spaceDegree + 1));
					if (format)
					{
						stringBuilder.Append(Environment.NewLine);
					}
				}
			}
			stringBuilder.Append((format ? getSpace(spaceDegree, format) : " ") + ">");
			return stringBuilder.ToString();
		}
		if (secsValue.ItemType == SecsItemType.Binary)
		{
			return "<B  \"" + (secsValue.Value as byte[]).ToHexString() + "\">";
		}
		if (secsValue.ItemType == SecsItemType.JIS8)
		{
			return "<J  \"" + (secsValue.Value as byte[]).ToHexString() + "\">";
		}
		if (secsValue.ItemType == SecsItemType.ASCII)
		{
			return $"<A [{secsValue.Length}] \"{secsValue.Value}\">";
		}
		if (secsValue.ItemType == SecsItemType.Int16)
		{
			if (secsValue.Value is Array array)
			{
				return $"<I2 [{array.Length}] {getArrayString(array)}>";
			}
			return $"<I2  {secsValue.Value}>";
		}
		if (secsValue.ItemType == SecsItemType.Bool)
		{
			if (secsValue.Value is Array array2)
			{
				return $"<Boolean [{array2.Length}] {getArrayString(array2)}>";
			}
			return "<Boolean  " + secsValue.Value.ToString().ToLower() + ">";
		}
		if (secsValue.ItemType == SecsItemType.UInt16)
		{
			if (secsValue.Value is Array array3)
			{
				return $"<U2 [{array3.Length}] {getArrayString(array3)}>";
			}
			return $"<U2  {secsValue.Value}>";
		}
		if (secsValue.ItemType == SecsItemType.Int32)
		{
			if (secsValue.Value is Array array4)
			{
				return $"<I4 [{array4.Length}] {getArrayString(array4)}>";
			}
			return $"<I4  {secsValue.Value}>";
		}
		if (secsValue.ItemType == SecsItemType.UInt32)
		{
			if (secsValue.Value is Array array5)
			{
				return $"<U4 [{array5.Length}] {getArrayString(array5)}>";
			}
			return $"<U4  {secsValue.Value}>";
		}
		if (secsValue.ItemType == SecsItemType.Int64)
		{
			if (secsValue.Value is Array array6)
			{
				return $"<I8 [{array6.Length}] {getArrayString(array6)}>";
			}
			return $"<I8  {secsValue.Value}>";
		}
		if (secsValue.ItemType == SecsItemType.UInt64)
		{
			if (secsValue.Value is Array array7)
			{
				return $"<8 [{array7.Length}] {getArrayString(array7)}>";
			}
			return $"<U8  {secsValue.Value}>";
		}
		if (secsValue.ItemType == SecsItemType.Single)
		{
			if (secsValue.Value is Array array8)
			{
				return string.Format("<F4 [{0}] {1}>", array8.Length, getArrayString(array8, "f"));
			}
			return $"<F4  {secsValue.Value}>";
		}
		if (secsValue.ItemType == SecsItemType.Double)
		{
			if (secsValue.Value is Array array9)
			{
				return string.Format("<F8 [{0}] {1}>", array9.Length, getArrayString(array9, "d"));
			}
			return $"<F8  {secsValue.Value}>";
		}
		if (secsValue.ItemType == SecsItemType.Byte)
		{
			if (secsValue.Value is Array array10)
			{
				return $"<U1 [{array10.Length}] {getArrayString(array10)}>";
			}
			return $"<U1  {secsValue.Value}>";
		}
		if (secsValue.ItemType == SecsItemType.SByte)
		{
			if (secsValue.Value is Array array11)
			{
				return $"<I1 [{array11.Length}] {getArrayString(array11)}>";
			}
			return $"<I1  {secsValue.Value}>";
		}
		if (secsValue.Value is Array)
		{
			return "Unkonw data";
		}
		if (secsValue.Value == null)
		{
			return "<None>";
		}
		return secsValue.Value.ToString();
	}

	public string ToSMLString()
	{
		if (ItemType == SecsItemType.None)
		{
			return string.Empty;
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(getSMLString(this));
		return stringBuilder.ToString();
	}

	public override string ToString()
	{
		return ToXElement().ToString();
	}

	public VariableName[] ToVaruableNames()
	{
		TypeHelper.TypeListCheck(this);
		List<VariableName> list = new List<VariableName>();
		if (Value is SecsValue[] array)
		{
			SecsValue[] array2 = array;
			foreach (SecsValue secsValue in array2)
			{
				TypeHelper.TypeListCheck(secsValue);
				list.Add(secsValue);
			}
		}
		return list.ToArray();
	}

	public static SecsValue CreateListSecsValue(params object[] objs)
	{
		return new SecsValue(objs);
	}

	public static SecsValue ParseFromSource(byte[] source, Encoding encoding)
	{
		return Secs2.ExtraToSecsItemValue(source, encoding);
	}

	public static SecsValue EmptyListValue()
	{
		return new SecsValue(SecsItemType.List, null);
	}

	public static SecsValue EmptySecsValue()
	{
		return new SecsValue(SecsItemType.None, null);
	}

	public static int GetValueLength(SecsValue secsValue)
	{
		if (secsValue.ItemType == SecsItemType.None)
		{
			return 0;
		}
		if (secsValue.ItemType == SecsItemType.List)
		{
			return (secsValue.Value is IEnumerable<SecsValue> source) ? source.Count() : 0;
		}
		if (secsValue.Value == null)
		{
			return 0;
		}
		if (secsValue.ItemType == SecsItemType.SByte)
		{
			return (secsValue.Value.GetType() == typeof(sbyte)) ? 1 : (secsValue.Value as Array).Length;
		}
		if (secsValue.ItemType == SecsItemType.Byte)
		{
			return (secsValue.Value.GetType() == typeof(byte)) ? 1 : (secsValue.Value as Array).Length;
		}
		if (secsValue.ItemType == SecsItemType.Int16)
		{
			return (secsValue.Value.GetType() == typeof(short)) ? 1 : (secsValue.Value as Array).Length;
		}
		if (secsValue.ItemType == SecsItemType.UInt16)
		{
			return (secsValue.Value.GetType() == typeof(ushort)) ? 1 : (secsValue.Value as Array).Length;
		}
		if (secsValue.ItemType == SecsItemType.Int32)
		{
			return (secsValue.Value.GetType() == typeof(int)) ? 1 : (secsValue.Value as Array).Length;
		}
		if (secsValue.ItemType == SecsItemType.UInt32)
		{
			return (secsValue.Value.GetType() == typeof(uint)) ? 1 : (secsValue.Value as Array).Length;
		}
		if (secsValue.ItemType == SecsItemType.Int64)
		{
			return (secsValue.Value.GetType() == typeof(long)) ? 1 : (secsValue.Value as Array).Length;
		}
		if (secsValue.ItemType == SecsItemType.UInt64)
		{
			return (secsValue.Value.GetType() == typeof(ulong)) ? 1 : (secsValue.Value as Array).Length;
		}
		if (secsValue.ItemType == SecsItemType.Single)
		{
			return (secsValue.Value.GetType() == typeof(float)) ? 1 : (secsValue.Value as Array).Length;
		}
		if (secsValue.ItemType == SecsItemType.Double)
		{
			return (secsValue.Value.GetType() == typeof(double)) ? 1 : (secsValue.Value as Array).Length;
		}
		if (secsValue.ItemType == SecsItemType.Bool)
		{
			return (secsValue.Value.GetType() == typeof(bool)) ? 1 : (secsValue.Value as Array).Length;
		}
		if (secsValue.ItemType == SecsItemType.Binary)
		{
			return (secsValue.Value as byte[]).Length;
		}
		if (secsValue.ItemType == SecsItemType.JIS8)
		{
			return (secsValue.Value as byte[]).Length;
		}
		if (secsValue.ItemType == SecsItemType.ASCII)
		{
			return secsValue.Value.ToString().Length;
		}
		return 0;
	}

	private static object GetObjectValue<T>(XElement element, Func<string, T> trans)
	{
		string attribute = GetAttribute(element, "Value", "", (string m) => m);
		if (!attribute.Contains(","))
		{
			return trans(attribute);
		}
		return attribute.ToStringArray(trans);
	}

	private static T GetAttribute<T>(XElement element, string name, T defaultValue, Func<string, T> trans)
	{
		XAttribute xAttribute = element.Attribute(name);
		if (xAttribute == null)
		{
			return defaultValue;
		}
		return trans(xAttribute.Value);
	}
}
