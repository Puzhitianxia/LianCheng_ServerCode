using System;
using System.Text;

namespace PLCConnecter.LogNet;

public class LogNetManagment
{
	internal const string LogFileHeadString = "Logs_";

	public static ILogNet LogNet { get; set; }

	internal static string GetDegreeDescription(PlcMessageDegree degree)
	{
		return degree switch
		{
			PlcMessageDegree.DEBUG => StringResources.Language.LogNetDebug, 
			PlcMessageDegree.INFO => StringResources.Language.LogNetInfo, 
			PlcMessageDegree.WARN => StringResources.Language.LogNetWarn, 
			PlcMessageDegree.ERROR => StringResources.Language.LogNetError, 
			PlcMessageDegree.FATAL => StringResources.Language.LogNetFatal, 
			PlcMessageDegree.None => StringResources.Language.LogNetAbandon, 
			_ => StringResources.Language.LogNetAbandon, 
		};
	}

	public static string GetSaveStringFromException(string text, Exception ex)
	{
		StringBuilder stringBuilder = new StringBuilder(text);
		if (ex != null)
		{
			if (!string.IsNullOrEmpty(text))
			{
				stringBuilder.Append(" : ");
			}
			try
			{
				stringBuilder.Append(StringResources.Language.ExceptionMessage);
				stringBuilder.Append(ex.Message);
				stringBuilder.Append(Environment.NewLine);
				stringBuilder.Append(StringResources.Language.ExceptionSource);
				stringBuilder.Append(ex.Source);
				stringBuilder.Append(Environment.NewLine);
				stringBuilder.Append(StringResources.Language.ExceptionStackTrace);
				stringBuilder.Append(ex.StackTrace);
				stringBuilder.Append(Environment.NewLine);
				stringBuilder.Append(StringResources.Language.ExceptionType);
				stringBuilder.Append(ex.GetType().ToString());
				stringBuilder.Append(Environment.NewLine);
				stringBuilder.Append(StringResources.Language.ExceptionTargetSite);
				stringBuilder.Append(ex.TargetSite?.ToString());
			}
			catch
			{
			}
			stringBuilder.Append(Environment.NewLine);
			stringBuilder.Append("\u0002/=================================================[    Exception    ]================================================/");
		}
		try
		{
			return stringBuilder.ToString();
		}
		catch
		{
			return string.IsNullOrEmpty(text) ? ex.Message : (text + ":" + ex.Message);
		}
	}
}
