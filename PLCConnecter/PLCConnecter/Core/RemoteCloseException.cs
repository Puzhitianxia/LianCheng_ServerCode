using System;

namespace PLCConnecter.Core;

public class RemoteCloseException : Exception
{
	public RemoteCloseException()
		: base("Remote Closed Exception")
	{
	}
}
