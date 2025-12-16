using System;
using System.Threading;

namespace PLCConnecter.LogNet;

public class PlcMessageItem
{
	private static long IdNumber;

	internal int WriteRetryTimes = 1;

	internal bool HasLogOutput = false;

	public long Id { get; private set; }

	public PlcMessageDegree Degree { get; set; } = PlcMessageDegree.DEBUG;

	public int ThreadId { get; set; }

	public string Text { get; set; }

	public DateTime Time { get; set; }

	public string KeyWord { get; set; }

	public bool Cancel { get; set; }

	public PlcMessageItem()
	{
		Id = Interlocked.Increment(ref IdNumber);
		Time = DateTime.Now;
	}

	public override string ToString()
	{
		if (Degree != PlcMessageDegree.None)
		{
			if (string.IsNullOrEmpty(KeyWord))
			{
				return $"[{LogNetManagment.GetDegreeDescription(Degree)}] {Time:yyyy-MM-dd HH:mm:ss.fff} Thread [{ThreadId:D3}] {Text}";
			}
			return $"[{LogNetManagment.GetDegreeDescription(Degree)}] {Time:yyyy-MM-dd HH:mm:ss.fff} Thread [{ThreadId:D3}] {KeyWord} : {Text}";
		}
		return Text;
	}

	public string ToStringWithoutKeyword()
	{
		if (Degree != PlcMessageDegree.None)
		{
			return $"[{LogNetManagment.GetDegreeDescription(Degree)}] {Time:yyyy-MM-dd HH:mm:ss.fff} Thread [{ThreadId:D3}] {Text}";
		}
		return Text;
	}
}
