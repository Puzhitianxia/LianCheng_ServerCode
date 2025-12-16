using System;

namespace PLCConnecter.BasicFramework;

[Serializable]
public abstract class ExceptionArgs
{
	public virtual string Message => string.Empty;
}
