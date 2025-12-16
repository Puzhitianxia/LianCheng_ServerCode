using System;

namespace PLCConnecter.Core;

public interface ICommunicationLock : IDisposable
{
	OperateResult EnterLock(int timeout);

	void LeaveLock();
}
