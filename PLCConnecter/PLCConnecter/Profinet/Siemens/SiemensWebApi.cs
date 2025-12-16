using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using PLCConnecter.BasicFramework;
using PLCConnecter.Core;
using PLCConnecter.Core.Device;
using PLCConnecter.Reflection;
using Newtonsoft.Json.Linq;

namespace PLCConnecter.Profinet.Siemens;

public class SiemensWebApi : DeviceWebApi
{
	private string rawUrl = "api/jsonrpc";

	private string token = string.Empty;

	private SoftIncrementCount incrementCount = new SoftIncrementCount(65535L, 1L);

	public string Token
	{
		get
		{
			return token;
		}
		set
		{
			token = value;
		}
	}

	public SiemensWebApi()
		: this("127.0.0.1")
	{
	}

	public SiemensWebApi(string ipAddress, int port = 443)
		: base(ipAddress, port)
	{
		base.WordLength = 2;
		base.UseHttps = true;
		base.DefaultContentType = "application/json";
		base.ByteTransform = new ReverseBytesTransform();
	}

	protected override void AddRequestHeaders(HttpContentHeaders headers)
	{
		if (!string.IsNullOrEmpty(token))
		{
			headers.Add("X-Auth-Token", token);
		}
	}

	public OperateResult ConnectServer()
	{
		JArray val = BuildConnectBody(incrementCount.GetCurrentValue(), base.UserName, base.Password);
		OperateResult<string> operateResult = Post(rawUrl, ((object)val).ToString());
		if (!operateResult.IsSuccess)
		{
			return operateResult;
		}
		return CheckLoginResult(operateResult.Content);
	}

	public OperateResult ConnectClose()
	{
		return Logout();
	}

	public async Task<OperateResult> ConnectServerAsync()
	{
		OperateResult<string> read = await PostAsync(body: ((object)BuildConnectBody(incrementCount.GetCurrentValue(), base.UserName, base.Password)).ToString(), rawUrl: rawUrl);
		if (!read.IsSuccess)
		{
			return read;
		}
		return CheckLoginResult(read.Content);
	}

	public async Task<OperateResult> ConnectCloseAsync()
	{
		return await LogoutAsync();
	}

	private OperateResult CheckLoginResult(string response)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Expected O, but got Unknown
		try
		{
			JArray val = JArray.Parse(response);
			JObject val2 = (JObject)val[0];
			OperateResult operateResult = CheckErrorResult(val2);
			if (!operateResult.IsSuccess)
			{
				return OperateResult.CreateFailedResult<JToken>(operateResult);
			}
			if (val2.ContainsKey("result"))
			{
				JToken obj = val2["result"];
				JObject val3 = (JObject)(object)((obj is JObject) ? obj : null);
				token = ((JToken)val3).Value<string>((object)"token");
				return OperateResult.CreateSuccessResult();
			}
			return new OperateResult("Can't find result key and none token, login failed:" + Environment.NewLine + response);
		}
		catch (Exception ex)
		{
			return new OperateResult("CheckLoginResult failed:" + ex.Message + Environment.NewLine + response);
		}
	}

	[PlcMqttApi("ReadByteArray", "")]
	public override OperateResult<byte[]> Read(string address, ushort length)
	{
		JArray val = BuildReadRawBody(incrementCount.GetCurrentValue(), address);
		OperateResult<string> operateResult = Post(rawUrl, ((object)val).ToString());
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<byte[]>(operateResult);
		}
		return CheckReadRawResult(operateResult.Content);
	}

	[PlcMqttApi("ReadByte", "")]
	public OperateResult<byte> ReadByte(string address)
	{
		return ByteTransformHelper.GetResultFromArray(Read(address, 1));
	}

	[PlcMqttApi("ReadBoolArray", "")]
	public override OperateResult<bool[]> ReadBool(string address, ushort length)
	{
		OperateResult<byte[]> operateResult = Read(address, 0);
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<bool[]>(operateResult);
		}
		return OperateResult.CreateSuccessResult(operateResult.Content.ToBoolArray().SelectBegin(length));
	}

	[PlcMqttApi("WriteByteArray", "")]
	public override OperateResult Write(string address, byte[] value)
	{
		JArray val = BuildWriteRawBody(incrementCount.GetCurrentValue(), address, value);
		OperateResult<string> operateResult = Post(rawUrl, ((object)val).ToString());
		if (!operateResult.IsSuccess)
		{
			return operateResult;
		}
		return CheckWriteResult(operateResult.Content);
	}

	[PlcMqttApi("WriteByte", "")]
	public OperateResult Write(string address, byte value)
	{
		return Write(address, new byte[1] { value });
	}

	[PlcMqttApi("WriteBoolArray", "")]
	public override OperateResult Write(string address, bool[] value)
	{
		byte[] value2 = value.ToByteArray();
		return Write(address, value2);
	}

	[PlcMqttApi("ReadString", "读取字符串")]
	public override OperateResult<string> ReadString(string address, ushort length)
	{
		JArray val = BuildReadJTokenBody(incrementCount.GetCurrentValue(), address);
		OperateResult<string> operateResult = Post(rawUrl, ((object)val).ToString());
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<string>(operateResult);
		}
		OperateResult<JToken> operateResult2 = CheckAndExtraOneJsonResult(operateResult.Content);
		if (!operateResult2.IsSuccess)
		{
			return OperateResult.CreateFailedResult<string>(operateResult2);
		}
		return OperateResult.CreateSuccessResult(Extensions.Value<string>((IEnumerable<JToken>)operateResult2.Content));
	}

	[PlcMqttApi("WriteString", "")]
	public override OperateResult Write(string address, string value)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected O, but got Unknown
		JArray val = BuildWriteJTokenBody(incrementCount.GetCurrentValue(), address, (JToken)new JValue(value));
		OperateResult<string> operateResult = Post(rawUrl, ((object)val).ToString());
		if (!operateResult.IsSuccess)
		{
			return operateResult;
		}
		return CheckWriteResult(operateResult.Content);
	}

	public override async Task<OperateResult<byte[]>> ReadAsync(string address, ushort length)
	{
		OperateResult<string> read = await PostAsync(body: ((object)BuildReadRawBody(incrementCount.GetCurrentValue(), address)).ToString(), rawUrl: rawUrl);
		if (!read.IsSuccess)
		{
			return OperateResult.CreateFailedResult<byte[]>(read);
		}
		return CheckReadRawResult(read.Content);
	}

	public async Task<OperateResult<byte>> ReadByteAsync(string address)
	{
		return ByteTransformHelper.GetResultFromArray(await ReadAsync(address, 1));
	}

	public override async Task<OperateResult<bool[]>> ReadBoolAsync(string address, ushort length)
	{
		OperateResult<byte[]> read = await ReadAsync(address, 0);
		if (!read.IsSuccess)
		{
			return OperateResult.CreateFailedResult<bool[]>(read);
		}
		return OperateResult.CreateSuccessResult(read.Content.ToBoolArray().SelectBegin(length));
	}

	public override async Task<OperateResult<string>> ReadStringAsync(string address, ushort length)
	{
		OperateResult<string> read = await PostAsync(body: ((object)BuildReadJTokenBody(incrementCount.GetCurrentValue(), address)).ToString(), rawUrl: rawUrl);
		if (!read.IsSuccess)
		{
			return OperateResult.CreateFailedResult<string>(read);
		}
		OperateResult<JToken> extra = CheckAndExtraOneJsonResult(read.Content);
		if (!extra.IsSuccess)
		{
			return OperateResult.CreateFailedResult<string>(extra);
		}
		return OperateResult.CreateSuccessResult(Extensions.Value<string>((IEnumerable<JToken>)extra.Content));
	}

	public override async Task<OperateResult> WriteAsync(string address, byte[] value)
	{
		OperateResult<string> read = await PostAsync(body: ((object)BuildWriteRawBody(incrementCount.GetCurrentValue(), address, value)).ToString(), rawUrl: rawUrl);
		if (!read.IsSuccess)
		{
			return read;
		}
		return CheckWriteResult(read.Content);
	}

	public async Task<OperateResult> WriteAsync(string address, byte value)
	{
		return await WriteAsync(address, new byte[1] { value });
	}

	public override async Task<OperateResult> WriteAsync(string address, bool[] value)
	{
		byte[] buffer = value.ToByteArray();
		return await WriteAsync(address, buffer);
	}

	public override async Task<OperateResult> WriteAsync(string address, string value)
	{
		OperateResult<string> read = await PostAsync(body: ((object)BuildWriteJTokenBody(incrementCount.GetCurrentValue(), address, (JToken)new JValue(value))).ToString(), rawUrl: rawUrl);
		if (!read.IsSuccess)
		{
			return read;
		}
		return CheckWriteResult(read.Content);
	}

	[PlcMqttApi("读取当前PLC的操作模式，如果读取成功，结果将会是如下值之一：STOP, STARTUP, RUN, HOLD, -")]
	public OperateResult<string> ReadOperatingMode()
	{
		JArray val = BuildRequestBody("Plc.ReadOperatingMode", null, incrementCount.GetCurrentValue());
		OperateResult<string> operateResult = Post(rawUrl, ((object)val).ToString());
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<string>(operateResult);
		}
		OperateResult<JToken> operateResult2 = CheckAndExtraOneJsonResult(operateResult.Content);
		if (!operateResult2.IsSuccess)
		{
			return OperateResult.CreateFailedResult<string>(operateResult2);
		}
		return OperateResult.CreateSuccessResult(Extensions.Value<string>((IEnumerable<JToken>)operateResult2.Content));
	}

	public async Task<OperateResult<string>> ReadOperatingModeAsync()
	{
		OperateResult<string> read = await PostAsync(body: ((object)BuildRequestBody("Plc.ReadOperatingMode", null, incrementCount.GetCurrentValue())).ToString(), rawUrl: rawUrl);
		if (!read.IsSuccess)
		{
			return OperateResult.CreateFailedResult<string>(read);
		}
		OperateResult<JToken> extra = CheckAndExtraOneJsonResult(read.Content);
		if (!extra.IsSuccess)
		{
			return OperateResult.CreateFailedResult<string>(extra);
		}
		return OperateResult.CreateSuccessResult(Extensions.Value<string>((IEnumerable<JToken>)extra.Content));
	}

	[PlcMqttApi("ReadJTokens", "从PLC读取多个地址的数据信息，每个地址的数据类型可以不一致")]
	public OperateResult<JToken[]> Read(string[] address)
	{
		JArray val = BuildReadJTokenBody(incrementCount.GetCurrentValue(), address);
		OperateResult<string> operateResult = Post(rawUrl, ((object)val).ToString());
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<JToken[]>(operateResult);
		}
		return CheckAndExtraJsonResult(operateResult.Content);
	}

	public async Task<OperateResult<JToken[]>> ReadAsync(string[] address)
	{
		OperateResult<string> read = await PostAsync(body: ((object)BuildReadJTokenBody(incrementCount.GetCurrentValue(), address)).ToString(), rawUrl: rawUrl);
		if (!read.IsSuccess)
		{
			return OperateResult.CreateFailedResult<JToken[]>(read);
		}
		return CheckAndExtraJsonResult(read.Content);
	}

	[PlcMqttApi("ReadDateTime", "读取PLC的时间格式的数据，这个格式是s7格式的一种")]
	public OperateResult<DateTime> ReadDateTime(string address)
	{
		OperateResult<byte[]> operateResult = Read(address, 8);
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<DateTime>(operateResult);
		}
		return SiemensDateTime.FromByteArray(operateResult.Content);
	}

	[PlcMqttApi("WriteDateTime", "写入PLC的时间格式的数据，这个格式是s7格式的一种")]
	public OperateResult Write(string address, DateTime dateTime)
	{
		return Write(address, SiemensDateTime.ToByteArray(dateTime));
	}

	public async Task<OperateResult<DateTime>> ReadDateTimeAsync(string address)
	{
		OperateResult<byte[]> read = await ReadAsync(address, 8);
		if (!read.IsSuccess)
		{
			return OperateResult.CreateFailedResult<DateTime>(read);
		}
		return SiemensDateTime.FromByteArray(read.Content);
	}

	public async Task<OperateResult> WriteAsync(string address, DateTime dateTime)
	{
		return await WriteAsync(address, SiemensDateTime.ToByteArray(dateTime));
	}

	[PlcMqttApi("读取PLC的RPC接口的版本号信息")]
	public OperateResult<double> ReadVersion()
	{
		JArray val = BuildRequestBody("Api.Version", null, incrementCount.GetCurrentValue());
		OperateResult<string> operateResult = Post(rawUrl, ((object)val).ToString());
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<double>(operateResult);
		}
		OperateResult<JToken> operateResult2 = CheckAndExtraOneJsonResult(operateResult.Content);
		if (!operateResult2.IsSuccess)
		{
			return OperateResult.CreateFailedResult<double>(operateResult2);
		}
		return OperateResult.CreateSuccessResult(Extensions.Value<double>((IEnumerable<JToken>)operateResult2.Content));
	}

	public async Task<OperateResult<double>> ReadVersionAsync()
	{
		OperateResult<string> read = await PostAsync(body: ((object)BuildRequestBody("Api.Version", null, incrementCount.GetCurrentValue())).ToString(), rawUrl: rawUrl);
		if (!read.IsSuccess)
		{
			return OperateResult.CreateFailedResult<double>(read);
		}
		OperateResult<JToken> extra = CheckAndExtraOneJsonResult(read.Content);
		if (!extra.IsSuccess)
		{
			return OperateResult.CreateFailedResult<double>(extra);
		}
		return OperateResult.CreateSuccessResult(Extensions.Value<double>((IEnumerable<JToken>)extra.Content));
	}

	[PlcMqttApi("对PLC对象进行PING操作")]
	public OperateResult ReadPing()
	{
		JArray val = BuildRequestBody("Api.Ping", null, incrementCount.GetCurrentValue());
		OperateResult<string> operateResult = Post(rawUrl, ((object)val).ToString());
		if (!operateResult.IsSuccess)
		{
			return operateResult;
		}
		JToken obj = JArray.Parse(operateResult.Content)[0];
		return CheckErrorResult((JObject)(object)((obj is JObject) ? obj : null));
	}

	public async Task<OperateResult> ReadPingAsync()
	{
		OperateResult<string> read = await PostAsync(body: ((object)BuildRequestBody("Api.Ping", null, incrementCount.GetCurrentValue())).ToString(), rawUrl: rawUrl);
		if (!read.IsSuccess)
		{
			return read;
		}
		JToken obj = JArray.Parse(read.Content)[0];
		return CheckErrorResult((JObject)(object)((obj is JObject) ? obj : null));
	}

	[PlcMqttApi("从PLC退出登录，当前的token信息失效，需要再次调用ConnectServer获取新的token信息才可以")]
	public OperateResult Logout()
	{
		JArray val = BuildRequestBody("Api.Logout", null, incrementCount.GetCurrentValue());
		OperateResult<string> operateResult = Post(rawUrl, ((object)val).ToString());
		if (!operateResult.IsSuccess)
		{
			return operateResult;
		}
		JToken obj = JArray.Parse(operateResult.Content)[0];
		return CheckErrorResult((JObject)(object)((obj is JObject) ? obj : null));
	}

	public async Task<OperateResult> LogoutAsync()
	{
		OperateResult<string> read = await PostAsync(body: ((object)BuildRequestBody("Api.Logout", null, incrementCount.GetCurrentValue())).ToString(), rawUrl: rawUrl);
		if (!read.IsSuccess)
		{
			return read;
		}
		JToken obj = JArray.Parse(read.Content)[0];
		return CheckErrorResult((JObject)(object)((obj is JObject) ? obj : null));
	}

	private static JObject GetJsonRpc(string method, JObject paramsJson, long id)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Expected O, but got Unknown
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Expected O, but got Unknown
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Expected O, but got Unknown
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Expected O, but got Unknown
		JObject val = new JObject();
		val.Add("jsonrpc", (JToken)new JValue("2.0"));
		val.Add("method", (JToken)new JValue(method));
		val.Add("id", (JToken)new JValue(id));
		if (paramsJson != null)
		{
			val.Add("params", (JToken)(object)paramsJson);
		}
		return val;
	}

	private static JArray BuildRequestBody(string method, JObject paramsJson, long id)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Expected O, but got Unknown
		JArray val = new JArray();
		val.Add((JToken)(object)GetJsonRpc(method, paramsJson, id));
		return val;
	}

	private static JArray BuildConnectBody(long id, string name, string password)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Expected O, but got Unknown
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected O, but got Unknown
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Expected O, but got Unknown
		JObject val = new JObject();
		val.Add("user", (JToken)new JValue(name));
		val.Add("password", (JToken)new JValue(password));
		return BuildRequestBody("Api.Login", val, id);
	}

	private static JArray BuildReadRawBody(long id, string address)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Expected O, but got Unknown
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected O, but got Unknown
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Expected O, but got Unknown
		JObject val = new JObject();
		val.Add("var", (JToken)new JValue(address));
		val.Add("mode", (JToken)new JValue("raw"));
		return BuildRequestBody("PlcProgram.Read", val, id);
	}

	private static JArray BuildWriteRawBody(long id, string address, byte[] value)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Expected O, but got Unknown
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected O, but got Unknown
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Expected O, but got Unknown
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Expected O, but got Unknown
		JObject val = new JObject();
		val.Add("var", (JToken)new JValue(address));
		val.Add("mode", (JToken)new JValue("raw"));
		val.Add("value", (JToken)new JArray((object)((IEnumerable<byte>)value).Select((Func<byte, int>)((byte m) => m)).ToArray()));
		return BuildRequestBody("PlcProgram.Write", val, id);
	}

	private static JArray BuildWriteJTokenBody(long id, string address, JToken value)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Expected O, but got Unknown
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected O, but got Unknown
		JObject val = new JObject();
		val.Add("var", (JToken)new JValue(address));
		val.Add("value", value);
		return BuildRequestBody("PlcProgram.Write", val, id);
	}

	private static JArray BuildReadJTokenBody(long id, string address)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Expected O, but got Unknown
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected O, but got Unknown
		JObject val = new JObject();
		val.Add("var", (JToken)new JValue(address));
		return BuildRequestBody("PlcProgram.Read", val, id);
	}

	private static JArray BuildReadJTokenBody(long id, string[] address)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Expected O, but got Unknown
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected O, but got Unknown
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Expected O, but got Unknown
		JArray val = new JArray();
		for (int i = 0; i < address.Length; i++)
		{
			JObject val2 = new JObject();
			val2.Add("var", (JToken)new JValue(address[i]));
			val.Add((JToken)(object)GetJsonRpc("PlcProgram.Read", val2, id + i));
		}
		return val;
	}

	private static OperateResult CheckErrorResult(JObject json)
	{
		if (json.ContainsKey("error"))
		{
			JToken obj = json["error"];
			JObject val = (JObject)(object)((obj is JObject) ? obj : null);
			int err = ((JToken)val).Value<int>((object)"code");
			string msg = ((JToken)val).Value<string>((object)"message");
			return new OperateResult(err, msg);
		}
		return OperateResult.CreateSuccessResult();
	}

	private static OperateResult<byte[]> CheckReadRawResult(string response)
	{
		OperateResult<JToken> operateResult = CheckAndExtraOneJsonResult(response);
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<byte[]>(operateResult);
		}
		JToken content = operateResult.Content;
		JArray source = (JArray)(object)((content is JArray) ? content : null);
		return OperateResult.CreateSuccessResult(((IEnumerable<JToken>)source).Select((JToken m) => Extensions.Value<byte>((IEnumerable<JToken>)m)).ToArray());
	}

	private static OperateResult CheckWriteResult(string response)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Expected O, but got Unknown
		JArray val = JArray.Parse(response);
		JObject val2 = (JObject)val[0];
		OperateResult operateResult = CheckErrorResult(val2);
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<JToken>(operateResult);
		}
		if (val2.ContainsKey("result"))
		{
			return Extensions.Value<bool>((IEnumerable<JToken>)val2["result"]) ? OperateResult.CreateSuccessResult() : new OperateResult(((object)val2).ToString());
		}
		return new OperateResult<JToken>("Can't find result key and none token, login failed:" + Environment.NewLine + response);
	}

	private static OperateResult<JToken> CheckAndExtraOneJsonResult(string response)
	{
		OperateResult<JToken[]> operateResult = CheckAndExtraJsonResult(response);
		if (!operateResult.IsSuccess)
		{
			return OperateResult.CreateFailedResult<JToken>(operateResult);
		}
		return OperateResult.CreateSuccessResult<JToken>(operateResult.Content[0]);
	}

	private static OperateResult<JToken[]> CheckAndExtraJsonResult(string response)
	{
		try
		{
			JArray val = JArray.Parse(response);
			List<JToken> list = new List<JToken>();
			for (int i = 0; i < ((JContainer)val).Count; i++)
			{
				JToken obj = val[i];
				JObject val2 = (JObject)(object)((obj is JObject) ? obj : null);
				if (val2 != null)
				{
					OperateResult operateResult = CheckErrorResult(val2);
					if (!operateResult.IsSuccess)
					{
						return OperateResult.CreateFailedResult<JToken[]>(operateResult);
					}
					if (!val2.ContainsKey("result"))
					{
						return new OperateResult<JToken[]>("Can't find result key and none token, login failed:" + Environment.NewLine + response);
					}
					list.Add(val2["result"]);
				}
			}
			return OperateResult.CreateSuccessResult(list.ToArray());
		}
		catch (Exception ex)
		{
			return new OperateResult<JToken[]>("CheckAndExtraJsonResult failed: " + ex.Message + Environment.NewLine + "Content: " + response);
		}
	}
}
