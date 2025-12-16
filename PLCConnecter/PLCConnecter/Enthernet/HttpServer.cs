using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using PLCConnecter.BasicFramework;
using PLCConnecter.Core;
using PLCConnecter.LogNet;
using PLCConnecter.MQTT;
using PLCConnecter.Reflection;
using Newtonsoft.Json;

namespace PLCConnecter.Enthernet;

public class HttpServer
{
	private Dictionary<string, MqttRpcApiInfo> apiTopicServiceDict;

	private object rpcApiLock;

	private int receiveBufferSize = 2048;

	private int port = 80;

	private HttpListener listener;

	private ILogNet logNet;

	private Encoding encoding = Encoding.UTF8;

	private Func<HttpListenerRequest, HttpListenerResponse, string, object> handleRequestFunc;

	private LogStatisticsDict statisticsDict;

	private bool loginAccess = false;

	private MqttCredential[] loginCredentials;

	private Action<HttpApiCalledInfo> apiCalledAction;

	private bool useHttps = false;

	public Action<HttpListenerRequest, ISessionContext> DealWithHttpListenerRequest { get; set; }

	public LogStatisticsDict LogStatistics => statisticsDict;

	public ILogNet LogNet
	{
		get
		{
			return logNet;
		}
		set
		{
			logNet = value;
		}
	}

	public Encoding ServerEncoding
	{
		get
		{
			return encoding;
		}
		set
		{
			encoding = value;
		}
	}

	public bool IsCrossDomain { get; set; } = true;

	public bool LogHttpBody { get; set; } = false;

	public bool LogHttpHeader { get; set; } = false;

	public Func<HttpListenerRequest, HttpListenerResponse, string, object> HandleRequestFunc
	{
		get
		{
			return handleRequestFunc;
		}
		set
		{
			handleRequestFunc = value;
		}
	}

	public Func<HttpListenerRequest, HttpListenerResponse, HttpUploadFile, string> HandleFileUpload { get; set; }

	public int Port => port;

	public Action<HttpApiCalledInfo> ApiCalledAction
	{
		get
		{
			return apiCalledAction;
		}
		set
		{
			apiCalledAction = value;
		}
	}

	public HttpServer()
	{
		statisticsDict = new LogStatisticsDict(GenerateMode.ByEveryDay, 60);
		apiTopicServiceDict = new Dictionary<string, MqttRpcApiInfo>();
		rpcApiLock = new object();
	}

	public void UseHttps()
	{
		useHttps = true;
	}

	public void Start(int port)
	{
		this.port = port;
		listener = new HttpListener();
		if (useHttps)
		{
			listener.Prefixes.Add($"https://+:{port}/");
			listener.AuthenticationSchemes = AuthenticationSchemes.Anonymous;
		}
		else
		{
			listener.Prefixes.Add($"http://+:{port}/");
		}
		listener.Start();
		listener.BeginGetContext(GetConnectCallBack, listener);
		logNet?.WriteDebug(ToString(), "Server Started, wait for connections");
	}

	public void Close()
	{
		listener?.Close();
	}

	private async void GetConnectCallBack(IAsyncResult ar)
	{
		object asyncState = ar.AsyncState;
		if (!(asyncState is HttpListener listener))
		{
			return;
		}
		HttpListenerContext context = null;
		try
		{
			context = listener.EndGetContext(ar);
		}
		catch (Exception ex)
		{
			Exception ex2 = ex;
			logNet?.WriteException(ToString(), ex2);
		}
		int restartcount = 0;
		while (true)
		{
			try
			{
				listener.BeginGetContext(GetConnectCallBack, listener);
			}
			catch (Exception ex)
			{
				Exception ex3 = ex;
				logNet?.WriteException(ToString(), ex3);
				restartcount++;
				if (restartcount >= 3)
				{
					logNet?.WriteError(ToString(), "ReGet Content Failed!");
					return;
				}
				PlcHelper.ThreadSleep(1000);
				continue;
			}
			break;
		}
		if (context == null)
		{
			return;
		}
		HttpListenerRequest request = context.Request;
		HttpListenerResponse response = context.Response;
		if (response != null)
		{
			try
			{
				if (IsCrossDomain)
				{
					context.Response.AppendHeader("Access-Control-Allow-Origin", request.Headers["Origin"]);
					context.Response.AppendHeader("Access-Control-Allow-Headers", "*");
					context.Response.AppendHeader("Access-Control-Allow-Method", "POST,GET,PUT,OPTIONS,DELETE");
					context.Response.AppendHeader("Access-Control-Allow-Credentials", "true");
					context.Response.AppendHeader("Access-Control-Max-Age", "3600");
				}
				context.Response.AddHeader("Content-type", "text/html; charset=utf-8");
			}
			catch (Exception ex)
			{
				Exception ex4 = ex;
				logNet?.WriteError(ToString(), ex4.Message);
			}
		}
		byte[] data = await GetDataFromRequestAsync(request);
		response.StatusCode = 200;
		try
		{
			DateTime start = DateTime.Now;
			object ret = await HandleRequest(request, response, data);
			StringBuilder stringBuilder = new StringBuilder();
			if (LogHttpHeader)
			{
				stringBuilder.AppendLine("Header Request=======================");
				if (request.Headers != null)
				{
					string[] allKeys = request.Headers.AllKeys;
					foreach (string key in allKeys)
					{
						stringBuilder.AppendLine(key + " : " + request.Headers[key]);
					}
				}
			}
			if (LogHttpBody)
			{
				stringBuilder.AppendLine("Body Request=========================");
				stringBuilder.AppendLine(Encoding.UTF8.GetString(data));
			}
			if (LogHttpHeader)
			{
				stringBuilder.AppendLine("Header Response =======================");
				if (response.Headers != null)
				{
					string[] allKeys2 = response.Headers.AllKeys;
					foreach (string key2 in allKeys2)
					{
						stringBuilder.AppendLine(key2 + " : " + response.Headers[key2]);
					}
				}
			}
			if (ret == null)
			{
				return;
			}
			using (Stream stream = response.OutputStream)
			{
				if (ret is string ret_str)
				{
					if (string.IsNullOrEmpty(ret_str))
					{
						await stream.WriteAsync(new byte[0], 0, 0);
					}
					else
					{
						byte[] buffer = encoding.GetBytes(ret_str);
						await stream.WriteAsync(buffer, 0, buffer.Length);
					}
					if (LogHttpBody)
					{
						stringBuilder.AppendLine("Body Response ==========================");
						stringBuilder.AppendLine(ret_str);
					}
				}
				else if (ret is byte[] ret_bytes)
				{
					response.ContentLength64 = ret_bytes.Length;
					await stream.WriteAsync(ret_bytes, 0, ret_bytes.Length);
					if (LogHttpBody)
					{
						stringBuilder.AppendLine("Body Response ==========================");
						stringBuilder.AppendLine(SoftBasic.ByteToHexString(ret_bytes));
					}
				}
			}
			logNet?.WriteDebug(ToString(), $"Request [{request.HttpMethod}], Url: {HttpUtility.UrlDecode(request.RawUrl)} Timecost: {(DateTime.Now - start).TotalMilliseconds:F1}");
			if (LogHttpBody || LogHttpHeader)
			{
				logNet?.WriteDebug(ToString(), stringBuilder.ToString());
			}
		}
		catch (Exception ex5)
		{
			logNet?.WriteException(ToString(), "Request[" + request.HttpMethod + "], " + request.RawUrl, ex5);
		}
	}

	private byte[] GetDataFromRequest(HttpListenerRequest request)
	{
		try
		{
			MemoryStream memoryStream = new MemoryStream();
			byte[] array = new byte[receiveBufferSize];
			int num = 0;
			do
			{
				num = request.InputStream.Read(array, 0, array.Length);
				if (num > 0)
				{
					memoryStream.Write(array, 0, num);
				}
			}
			while (num != 0);
			return memoryStream.ToArray();
		}
		catch
		{
			return new byte[0];
		}
	}

	private async Task<byte[]> GetDataFromRequestAsync(HttpListenerRequest request)
	{
		try
		{
			MemoryStream ms = new MemoryStream();
			byte[] byteArr = new byte[receiveBufferSize];
			int readLen;
			do
			{
				readLen = await request.InputStream.ReadAsync(byteArr, 0, byteArr.Length);
				if (readLen > 0)
				{
					ms.Write(byteArr, 0, readLen);
				}
			}
			while (readLen != 0);
			return ms.ToArray();
		}
		catch
		{
			return new byte[0];
		}
	}

	protected virtual async Task<object> HandleRequest(HttpListenerRequest request, HttpListenerResponse response, byte[] data)
	{
		if (request.HttpMethod == "OPTIONS")
		{
			return "OK";
		}
		if (loginAccess)
		{
			string[] values = request.Headers.GetValues("Authorization");
			if (values == null || values.Length < 1 || string.IsNullOrEmpty(values[0]))
			{
				response.StatusCode = 401;
				response.AddHeader("WWW-Authenticate", "Basic realm=\"Secure Area\"");
				return "";
			}
			try
			{
				string base64String = values[0].Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries)[1];
				string accountString = Encoding.UTF8.GetString(Convert.FromBase64String(base64String));
				string[] account = accountString.Split(new char[1] { ':' }, StringSplitOptions.RemoveEmptyEntries);
				if (account.Length < 2)
				{
					response.StatusCode = 401;
					response.AddHeader("WWW-Authenticate", "Basic realm=\"Secure Area\"");
					return "";
				}
				MqttCredential[] credentials = loginCredentials;
				bool loginEnable = false;
				for (int i = 0; i < credentials.Length; i++)
				{
					if (account[0] == credentials[i].UserName && account[1] == credentials[i].Password)
					{
						loginEnable = true;
						break;
					}
				}
				if (!loginEnable)
				{
					response.StatusCode = 401;
					response.AddHeader("WWW-Authenticate", "Basic realm=\"Secure Area\"");
					return "";
				}
			}
			catch
			{
				response.StatusCode = 401;
				response.AddHeader("WWW-Authenticate", "Basic realm=\"Secure Area\"");
				return "";
			}
		}
		if (request.HttpMethod == "PLC")
		{
			if (request.RawUrl.StartsWith("/Apis"))
			{
				response.AddHeader("Content-type", "application/json; charset=utf-8");
				return GetAllRpcApiInfo().ToJsonString((Formatting)1);
			}
			if (request.RawUrl.StartsWith("/Logs"))
			{
				response.AddHeader("Content-type", "application/json; charset=utf-8");
				if (request.RawUrl == "/Logs" || request.RawUrl == "/Logs/")
				{
					return LogStatistics.LogStat.GetStatisticsSnapshot().ToJsonString((Formatting)1);
				}
				return LogStatistics.GetStatisticsSnapshot(request.RawUrl.Substring(6)).ToJsonString((Formatting)1);
			}
			response.AddHeader("Content-type", "application/json; charset=utf-8");
			return GetAllRpcApiInfo().ToJsonString((Formatting)1);
		}
		if (request.HttpMethod == "OPTIONS")
		{
			return "OK";
		}
		MqttRpcApiInfo apiInformation = GetMqttRpcApiInfo(GetMethodName(HttpUtility.UrlDecode(request.RawUrl)));
		if (apiInformation == null)
		{
			if (request.ContentType != null && request.ContentType.StartsWith("multipart/form-data; boundary=--------------------------"))
			{
				int index = -1;
				for (int j = 0; j < data.Length - 4; j++)
				{
					if (data[j] == 13 && data[j + 1] == 10 && data[j + 2] == 13 && data[j + 3] == 10)
					{
						index = j + 4;
						break;
					}
				}
				if (index == -1)
				{
					return "Not file content!";
				}
				int last = data.Length - 3;
				for (int i2 = last; i2 > 0; i2--)
				{
					if (data[i2] == 13 && data[i2 + 1] == 10)
					{
						last = i2;
						break;
					}
				}
				if (HandleFileUpload != null)
				{
					string context = encoding.GetString(data, 0, index - 4);
					HttpUploadFile uploadFile = new HttpUploadFile
					{
						FileName = SoftBasic.UrlDecode(Regex.Match(context, "filename=\"[^\"]+").Value.Substring(10), Encoding.UTF8),
						Name = Regex.Match(context, "name=\"[^\"]+").Value.Substring(6),
						Content = data.SelectMiddle(index, last - index)
					};
					return HandleFileUpload(request, response, uploadFile);
				}
			}
			else if (HandleRequestFunc != null)
			{
				return HandleRequestFunc(request, response, encoding.GetString(data));
			}
			return "This is PlcWebServer, Thank you for use!";
		}
		response.AddHeader("Content-type", "application/json; charset=utf-8");
		DateTime dateTime = DateTime.Now;
		string url = HttpUtility.UrlDecode(request.RawUrl);
		string body = encoding.GetString(data);
		string result = await HandleObjectMethod(request, url, body, apiInformation, DealWithHttpListenerRequest);
		double timeSpend = Math.Round((DateTime.Now - dateTime).TotalSeconds, 5);
		apiInformation.CalledCountAddOne((long)(timeSpend * 100000.0));
		statisticsDict.StatisticsAdd(apiInformation.ApiTopic, 1L);
		if (apiCalledAction != null)
		{
			HttpApiCalledInfo httpApiCalledInfo = new HttpApiCalledInfo
			{
				HttpMethod = request.HttpMethod,
				Url = url,
				Body = body,
				Result = result,
				CostTime = timeSpend * 1000.0,
				CalledCount = apiInformation.CalledCount
			};
			apiCalledAction?.Invoke(httpApiCalledInfo);
		}
		return result;
	}

	private MqttRpcApiInfo GetMqttRpcApiInfo(string apiTopic)
	{
		MqttRpcApiInfo result = null;
		lock (rpcApiLock)
		{
			if (apiTopicServiceDict.ContainsKey(apiTopic))
			{
				result = apiTopicServiceDict[apiTopic];
			}
		}
		return result;
	}

	private void MqttRpcAdd(string apiTopic, MqttRpcApiInfo apiInfo)
	{
		if (apiTopicServiceDict.ContainsKey(apiTopic))
		{
			apiTopicServiceDict[apiTopic] = apiInfo;
		}
		else
		{
			apiTopicServiceDict.Add(apiTopic, apiInfo);
		}
	}

	private bool MqttRpcRemove(string apiTopic)
	{
		if (apiTopicServiceDict.ContainsKey(apiTopic))
		{
			return apiTopicServiceDict.Remove(apiTopic);
		}
		return false;
	}

	public MqttRpcApiInfo[] GetAllRpcApiInfo()
	{
		MqttRpcApiInfo[] result = null;
		lock (rpcApiLock)
		{
			result = apiTopicServiceDict.Values.ToArray();
		}
		return result;
	}

	public void RegisterHttpRpcApi(string api, object obj)
	{
		lock (rpcApiLock)
		{
			foreach (MqttRpcApiInfo item in MqttHelper.GetSyncServicesApiInformationFromObject(api, obj))
			{
				MqttRpcAdd(item.ApiTopic, item);
			}
		}
	}

	public void RegisterHttpRpcApi(object obj)
	{
		lock (rpcApiLock)
		{
			foreach (MqttRpcApiInfo item in MqttHelper.GetSyncServicesApiInformationFromObject(obj))
			{
				MqttRpcAdd(item.ApiTopic, item);
			}
		}
	}

	public void UnRegisterHttpRpcApi(string api, object obj)
	{
		lock (rpcApiLock)
		{
			foreach (MqttRpcApiInfo item in MqttHelper.GetSyncServicesApiInformationFromObject(api, obj))
			{
				MqttRpcRemove(item.ApiTopic);
			}
		}
	}

	public void UnRegisterHttpRpcApi(object obj)
	{
		lock (rpcApiLock)
		{
			foreach (MqttRpcApiInfo item in MqttHelper.GetSyncServicesApiInformationFromObject(obj))
			{
				MqttRpcRemove(item.ApiTopic);
			}
		}
	}

	public bool UnRegisterHttpRpcApiSingle(string apiTopic)
	{
		lock (rpcApiLock)
		{
			return MqttRpcRemove(apiTopic);
		}
	}

	public void SetLoginAccessControl(MqttCredential[] credentials)
	{
		if (credentials == null)
		{
			loginAccess = false;
			return;
		}
		if (credentials.Length == 0)
		{
			loginAccess = false;
			return;
		}
		loginAccess = true;
		loginCredentials = credentials;
	}

	public override string ToString()
	{
		return $"HttpServer[{port}]";
	}

	public static async Task<string> HandleObjectMethod(HttpListenerRequest request, string deceodeUrl, string json, object obj, Action<HttpListenerRequest, ISessionContext> action)
	{
		string method = GetMethodName(deceodeUrl);
		if (method.LastIndexOf('/') >= 0)
		{
			method = method.Substring(method.LastIndexOf('/') + 1);
		}
		MethodInfo methodInfo = obj.GetType().GetMethod(method);
		if (methodInfo == null)
		{
			return new OperateResult<string>("Current MqttSync Api ：[" + method + "] not exsist").ToJsonString((Formatting)1);
		}
		OperateResult<MqttRpcApiInfo> apiResult = MqttHelper.GetMqttSyncServicesApiFromMethod("", methodInfo, obj);
		if (!apiResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<string>(apiResult).ToJsonString((Formatting)1);
		}
		return await HandleObjectMethod(request, deceodeUrl, json, apiResult.Content, action);
	}

	public static string GetMethodName(string url)
	{
		string empty = string.Empty;
		empty = ((url.IndexOf('?') <= 0) ? url : url.Substring(0, url.IndexOf('?')));
		if (empty.EndsWith("/") || empty.StartsWith("/"))
		{
			empty = empty.Trim('/');
		}
		return empty;
	}

	private static ISessionContext GetSessionContextFromHeaders(HttpListenerRequest request, Action<HttpListenerRequest, ISessionContext> userParse)
	{
		try
		{
			string[] values = request.Headers.GetValues("Authorization");
			if (values == null || values.Length < 1 || string.IsNullOrEmpty(values[0]))
			{
				return null;
			}
			string s = values[0].Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries)[1];
			string @string = Encoding.UTF8.GetString(Convert.FromBase64String(s));
			string[] array = @string.Split(new char[1] { ':' }, StringSplitOptions.RemoveEmptyEntries);
			if (array.Length < 1)
			{
				return null;
			}
			SessionContext sessionContext = new SessionContext
			{
				UserName = array[0]
			};
			userParse?.Invoke(request, sessionContext);
			return sessionContext;
		}
		catch
		{
			return null;
		}
	}

	public static async Task<string> HandleObjectMethod(HttpListenerRequest request, string deceodeUrl, string json, MqttRpcApiInfo apiInformation, Action<HttpListenerRequest, ISessionContext> action)
	{
		ISessionContext context = GetSessionContextFromHeaders(request, action);
		if (apiInformation.PermissionAttribute != null)
		{
			try
			{
				string[] values = request.Headers.GetValues("Authorization");
				if (values == null || values.Length < 1 || string.IsNullOrEmpty(values[0]))
				{
					return new OperateResult<string>("Mqtt RPC Api ：[" + apiInformation.ApiTopic + "] has none Authorization information, access not permission").ToJsonString((Formatting)1);
				}
				string base64String = values[0].Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries)[1];
				string accountString = Encoding.UTF8.GetString(Convert.FromBase64String(base64String));
				string[] account = accountString.Split(new char[1] { ':' }, StringSplitOptions.RemoveEmptyEntries);
				if (account.Length < 1)
				{
					return new OperateResult<string>("Mqtt RPC Api ：[" + apiInformation.ApiTopic + "] has none Username information, access not permission").ToJsonString((Formatting)1);
				}
				if (!apiInformation.PermissionAttribute.CheckUserName(account[0]))
				{
					return new OperateResult<string>("Mqtt RPC Api ：[" + apiInformation.ApiTopic + "] Check Username[" + account[0] + "] failed, access not permission").ToJsonString((Formatting)1);
				}
			}
			catch (Exception ex)
			{
				return new OperateResult<string>("Mqtt RPC Api ：[" + apiInformation.ApiTopic + "] Check Username failed, access not permission, reason:" + ex.Message).ToJsonString((Formatting)1);
			}
		}
		try
		{
			if (apiInformation.Method != null)
			{
				MethodInfo methodInfo = apiInformation.Method;
				string apiName = apiInformation.ApiTopic;
				if (request.HttpMethod != apiInformation.HttpMethod)
				{
					return new OperateResult("Current Api ：" + apiName + " not support diffrent httpMethod").ToJsonString((Formatting)1);
				}
				object obj = methodInfo.Invoke(parameters: (!(request.HttpMethod == "GET")) ? PlcReflectionHelper.GetParametersFromJson(context, request, methodInfo.GetParameters(), json) : ((deceodeUrl.IndexOf('?') <= 0) ? PlcReflectionHelper.GetParametersFromJson(context, request, methodInfo.GetParameters(), json) : PlcReflectionHelper.GetParametersFromUrl(context, request, methodInfo.GetParameters(), deceodeUrl)), obj: apiInformation.SourceObject);
				if (obj is Task task)
				{
					await task;
					return task.GetType().GetProperty("Result").GetValue(task, null)
						.ToJsonString((Formatting)1);
				}
				return obj.ToJsonString((Formatting)1);
			}
			if (apiInformation.Property != null)
			{
				string apiName2 = apiInformation.ApiTopic;
				if (request.HttpMethod != apiInformation.HttpMethod)
				{
					return new OperateResult("Current Api ：" + apiName2 + " not support diffrent httpMethod").ToJsonString((Formatting)1);
				}
				if (request.HttpMethod != "GET")
				{
					return new OperateResult("Current Api ：" + apiName2 + " not support POST").ToJsonString((Formatting)1);
				}
				return apiInformation.Property.GetValue(apiInformation.SourceObject, null).ToJsonString((Formatting)1);
			}
			return new OperateResult("Current Api ：" + deceodeUrl + " not supported").ToJsonString((Formatting)1);
		}
		catch (Exception ex2)
		{
			return new OperateResult("Current Api ：" + deceodeUrl + " Wrong，Reason：" + ex2.Message).ToJsonString((Formatting)1);
		}
	}
}
