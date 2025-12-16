using System;

namespace PLCConnecter.LogNet;

public class LogNetException : Exception
{
	public LogNetException(Exception innerException)
		: base(innerException.Message, innerException)
	{
	}
}
