using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using PLCConnecter.Core;
using PLCConnecter.Reflection;

namespace PLCConnecter.LogNet;

public abstract class LogNetBase : IDisposable
{
	protected SimpleHybirdLock m_fileSaveLock;

	private PlcMessageDegree m_messageDegree = PlcMessageDegree.DEBUG;

	private Queue<PlcMessageItem> m_WaitForSave;

	private SimpleHybirdLock m_simpleHybirdLock;

	private int m_SaveStatus = 0;

	private List<string> filtrateKeyword;

	private object filtrateLock;

	private string lastLogSaveFileName = string.Empty;

	private bool disposedValue = false;

	public LogSaveMode LogSaveMode { get; protected set; }

	public LogStatistics LogNetStatistics { get; set; }

	public bool ConsoleOutput { get; set; }

	public bool LogThreadID { get; set; } = true;

	public bool LogStxAsciiCode { get; set; } = true;

	public int HourDeviation { get; set; } = 0;

	public bool EncoderShouldEmitUTF8Identifier { get; set; } = true;

	public event EventHandler<PlcEventArgs> BeforeSaveToFile = null;

	public LogNetBase()
	{
		m_fileSaveLock = new SimpleHybirdLock();
		m_simpleHybirdLock = new SimpleHybirdLock();
		m_WaitForSave = new Queue<PlcMessageItem>();
		filtrateKeyword = new List<string>();
		filtrateLock = new object();
	}

	private void OnBeforeSaveToFile(PlcEventArgs args)
	{
		this.BeforeSaveToFile?.Invoke(this, args);
	}

	[PlcMqttApi]
	public void WriteDebug(string text)
	{
		WriteDebug(string.Empty, text);
	}

	[PlcMqttApi(ApiTopic = "WriteDebugKeyWord")]
	public void WriteDebug(string keyWord, string text)
	{
		RecordMessage(PlcMessageDegree.DEBUG, keyWord, text);
	}

	[PlcMqttApi]
	public void WriteInfo(string text)
	{
		WriteInfo(string.Empty, text);
	}

	[PlcMqttApi(ApiTopic = "WriteInfoKeyWord")]
	public void WriteInfo(string keyWord, string text)
	{
		RecordMessage(PlcMessageDegree.INFO, keyWord, text);
	}

	[PlcMqttApi]
	public void WriteWarn(string text)
	{
		WriteWarn(string.Empty, text);
	}

	[PlcMqttApi(ApiTopic = "WriteWarnKeyWord")]
	public void WriteWarn(string keyWord, string text)
	{
		RecordMessage(PlcMessageDegree.WARN, keyWord, text);
	}

	[PlcMqttApi]
	public void WriteError(string text)
	{
		WriteError(string.Empty, text);
	}

	[PlcMqttApi(ApiTopic = "WriteErrorKeyWord")]
	public void WriteError(string keyWord, string text)
	{
		RecordMessage(PlcMessageDegree.ERROR, keyWord, text);
	}

	[PlcMqttApi]
	public void WriteFatal(string text)
	{
		WriteFatal(string.Empty, text);
	}

	[PlcMqttApi(ApiTopic = "WriteFatalKeyWord")]
	public void WriteFatal(string keyWord, string text)
	{
		RecordMessage(PlcMessageDegree.FATAL, keyWord, text);
	}

	public void WriteException(string keyWord, Exception ex)
	{
		WriteException(keyWord, string.Empty, ex);
	}

	public void WriteException(string keyWord, string text, Exception ex)
	{
		RecordMessage(PlcMessageDegree.FATAL, keyWord, LogNetManagment.GetSaveStringFromException(text, ex));
	}

	public void RecordMessage(PlcMessageDegree degree, string keyWord, string text)
	{
		WriteToFile(degree, keyWord, text);
	}

	[PlcMqttApi]
	public void WriteDescrition(string description)
	{
		if (string.IsNullOrEmpty(description))
		{
			return;
		}
		StringBuilder stringBuilder = new StringBuilder("\u0002");
		stringBuilder.Append(Environment.NewLine);
		stringBuilder.Append("\u0002/");
		int num = 118 - CalculateStringOccupyLength(description);
		if (num >= 8)
		{
			int num2 = (num - 8) / 2;
			AppendCharToStringBuilder(stringBuilder, '*', num2);
			stringBuilder.Append("   ");
			stringBuilder.Append(description);
			stringBuilder.Append("   ");
			if (num % 2 == 0)
			{
				AppendCharToStringBuilder(stringBuilder, '*', num2);
			}
			else
			{
				AppendCharToStringBuilder(stringBuilder, '*', num2 + 1);
			}
		}
		else if (num >= 2)
		{
			int num3 = (num - 2) / 2;
			AppendCharToStringBuilder(stringBuilder, '*', num3);
			stringBuilder.Append(description);
			if (num % 2 == 0)
			{
				AppendCharToStringBuilder(stringBuilder, '*', num3);
			}
			else
			{
				AppendCharToStringBuilder(stringBuilder, '*', num3 + 1);
			}
		}
		else
		{
			stringBuilder.Append(description);
		}
		stringBuilder.Append("/");
		stringBuilder.Append(Environment.NewLine);
		RecordMessage(PlcMessageDegree.None, string.Empty, stringBuilder.ToString());
	}

	[PlcMqttApi]
	public void WriteAnyString(string text)
	{
		RecordMessage(PlcMessageDegree.None, string.Empty, text);
	}

	[PlcMqttApi]
	public void WriteNewLine()
	{
		RecordMessage(PlcMessageDegree.None, string.Empty, "\u0002" + Environment.NewLine);
	}

	public void SetMessageDegree(PlcMessageDegree degree)
	{
		m_messageDegree = degree;
	}

	[PlcMqttApi]
	public void FiltrateKeyword(string keyword)
	{
		lock (filtrateLock)
		{
			if (!filtrateKeyword.Contains(keyword))
			{
				filtrateKeyword.Add(keyword);
			}
		}
	}

	[PlcMqttApi]
	public void RemoveFiltrate(string keyword)
	{
		lock (filtrateLock)
		{
			if (filtrateKeyword.Contains(keyword))
			{
				filtrateKeyword.Remove(keyword);
			}
		}
	}

	private void WriteToFile(PlcMessageDegree degree, string keyword, string text)
	{
		if (degree <= m_messageDegree)
		{
			PlcMessageItem plcMessageItem = GetPlcMessageItem(degree, keyword, text);
			AddItemToCache(plcMessageItem, start: true);
		}
	}

	private void AddItemToCache(PlcMessageItem item, bool start)
	{
		m_simpleHybirdLock.Enter();
		m_WaitForSave.Enqueue(item);
		m_simpleHybirdLock.Leave();
		if (start)
		{
			StartSaveFile();
		}
	}

	private void StartSaveFile()
	{
		if (Interlocked.CompareExchange(ref m_SaveStatus, 1, 0) == 0)
		{
			ThreadPool.QueueUserWorkItem(ThreadPoolSaveFile, null);
		}
	}

	private PlcMessageItem GetAndRemoveLogItem()
	{
		PlcMessageItem result = null;
		m_simpleHybirdLock.Enter();
		try
		{
			result = ((m_WaitForSave.Count > 0) ? m_WaitForSave.Dequeue() : null);
		}
		catch
		{
		}
		m_simpleHybirdLock.Leave();
		return result;
	}

	private void ConsoleWriteLog(PlcMessageItem log)
	{
		if (log.Degree == PlcMessageDegree.DEBUG)
		{
			Console.ForegroundColor = ConsoleColor.DarkGray;
		}
		else if (log.Degree == PlcMessageDegree.INFO)
		{
			Console.ForegroundColor = ConsoleColor.White;
		}
		else if (log.Degree == PlcMessageDegree.WARN)
		{
			Console.ForegroundColor = ConsoleColor.Yellow;
		}
		else if (log.Degree == PlcMessageDegree.ERROR)
		{
			Console.ForegroundColor = ConsoleColor.Red;
		}
		else if (log.Degree == PlcMessageDegree.FATAL)
		{
			Console.ForegroundColor = ConsoleColor.DarkRed;
		}
		else
		{
			Console.ForegroundColor = ConsoleColor.White;
		}
		Console.WriteLine(PlcMessageFormat(log, writeFile: false));
	}

	private void ThreadPoolSaveFile(object obj)
	{
		PlcMessageItem andRemoveLogItem = GetAndRemoveLogItem();
		m_fileSaveLock.Enter();
		string fileSaveName = GetFileSaveName();
		bool createNewLogFile = false;
		if (!string.IsNullOrEmpty(fileSaveName))
		{
			if (fileSaveName != lastLogSaveFileName)
			{
				createNewLogFile = true;
				lastLogSaveFileName = fileSaveName;
			}
			StreamWriter streamWriter = null;
			try
			{
				streamWriter = new StreamWriter(fileSaveName, append: true, EncoderShouldEmitUTF8Identifier ? Encoding.UTF8 : new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
				while (andRemoveLogItem != null)
				{
					if (!andRemoveLogItem.HasLogOutput)
					{
						andRemoveLogItem.HasLogOutput = true;
						if (ConsoleOutput)
						{
							ConsoleWriteLog(andRemoveLogItem);
						}
						OnBeforeSaveToFile(new PlcEventArgs
						{
							PlcMessage = andRemoveLogItem
						});
						LogNetStatistics?.StatisticsAdd(1L);
					}
					bool flag = true;
					lock (filtrateLock)
					{
						flag = !filtrateKeyword.Contains(andRemoveLogItem.KeyWord);
					}
					if (andRemoveLogItem.Cancel)
					{
						flag = false;
					}
					if (flag)
					{
						streamWriter.Write(PlcMessageFormat(andRemoveLogItem, writeFile: true));
						streamWriter.Write(Environment.NewLine);
						streamWriter.Flush();
					}
					andRemoveLogItem = GetAndRemoveLogItem();
				}
			}
			catch
			{
				Interlocked.Increment(ref andRemoveLogItem.WriteRetryTimes);
				AddItemToCache(andRemoveLogItem, start: false);
			}
			finally
			{
				streamWriter?.Dispose();
			}
		}
		else
		{
			while (andRemoveLogItem != null)
			{
				if (ConsoleOutput)
				{
					ConsoleWriteLog(andRemoveLogItem);
				}
				OnBeforeSaveToFile(new PlcEventArgs
				{
					PlcMessage = andRemoveLogItem
				});
				andRemoveLogItem = GetAndRemoveLogItem();
			}
		}
		m_fileSaveLock.Leave();
		Interlocked.Exchange(ref m_SaveStatus, 0);
		OnWriteCompleted(createNewLogFile);
		if (m_WaitForSave.Count > 0)
		{
			PlcHelper.ThreadSleep(0);
			StartSaveFile();
		}
	}

	protected virtual string PlcMessageFormat(PlcMessageItem plcMessage, bool writeFile)
	{
		StringBuilder stringBuilder = new StringBuilder();
		if (plcMessage.Degree != PlcMessageDegree.None)
		{
			if (writeFile && LogStxAsciiCode)
			{
				stringBuilder.Append("\u0002");
			}
			stringBuilder.Append("[");
			stringBuilder.Append(LogNetManagment.GetDegreeDescription(plcMessage.Degree));
			stringBuilder.Append("] ");
			stringBuilder.Append(plcMessage.Time.ToString("yyyy-MM-dd HH:mm:ss.fff"));
			stringBuilder.Append(" ");
			if (LogThreadID)
			{
				stringBuilder.Append("Thread:[");
				stringBuilder.Append(plcMessage.ThreadId.ToString("D3"));
				stringBuilder.Append("] ");
			}
			if (plcMessage.WriteRetryTimes == 2)
			{
				stringBuilder.Append("[Retry] ");
			}
			else if (plcMessage.WriteRetryTimes > 2)
			{
				stringBuilder.Append($"[Retry{plcMessage.WriteRetryTimes}] ");
			}
			if (!string.IsNullOrEmpty(plcMessage.KeyWord))
			{
				stringBuilder.Append(plcMessage.KeyWord);
				stringBuilder.Append(" : ");
			}
		}
		stringBuilder.Append(plcMessage.Text);
		return stringBuilder.ToString();
	}

	public override string ToString()
	{
		return $"LogNetBase[{LogSaveMode}]";
	}

	protected virtual string GetFileSaveName()
	{
		return string.Empty;
	}

	protected virtual void OnWriteCompleted(bool createNewLogFile)
	{
	}

	private PlcMessageItem GetPlcMessageItem(PlcMessageDegree degree, string keyWord, string text)
	{
		if (HourDeviation == 0)
		{
			return new PlcMessageItem
			{
				KeyWord = keyWord,
				Degree = degree,
				Text = text,
				ThreadId = Thread.CurrentThread.ManagedThreadId
			};
		}
		return new PlcMessageItem
		{
			KeyWord = keyWord,
			Degree = degree,
			Text = text,
			ThreadId = Thread.CurrentThread.ManagedThreadId,
			Time = DateTime.Now.AddHours(HourDeviation)
		};
	}

	private int CalculateStringOccupyLength(string str)
	{
		if (string.IsNullOrEmpty(str))
		{
			return 0;
		}
		int num = 0;
		for (int i = 0; i < str.Length; i++)
		{
			num = ((str[i] < '一' || str[i] > '龻') ? (num + 1) : (num + 2));
		}
		return num;
	}

	private void AppendCharToStringBuilder(StringBuilder sb, char c, int count)
	{
		for (int i = 0; i < count; i++)
		{
			sb.Append(c);
		}
	}

	protected virtual void Dispose(bool disposing)
	{
		if (!disposedValue)
		{
			if (disposing)
			{
				this.BeforeSaveToFile = null;
				m_simpleHybirdLock.Enter();
				m_WaitForSave.Clear();
				m_simpleHybirdLock.Leave();
				m_simpleHybirdLock.Dispose();
				m_fileSaveLock.Dispose();
			}
			disposedValue = true;
		}
	}

	public void Dispose()
	{
		Dispose(disposing: true);
	}
}
