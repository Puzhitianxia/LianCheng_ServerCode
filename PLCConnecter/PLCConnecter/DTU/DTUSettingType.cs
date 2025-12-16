using System;
using System.Collections.Generic;
using PLCConnecter.Core.Device;
using PLCConnecter.ModBus;
using PLCConnecter.Profinet.AllenBradley;
using PLCConnecter.Profinet.Melsec;
using PLCConnecter.Profinet.Omron;
using PLCConnecter.Profinet.Siemens;
using Newtonsoft.Json.Linq;

namespace PLCConnecter.DTU;

public class DTUSettingType
{
	public string DtuId { get; set; }

	public string DtuType { get; set; } = "ModbusRtuOverTcp";

	public string JsonParameter { get; set; } = "{}";

	public override string ToString()
	{
		return DtuId + " [" + DtuType + "]";
	}

	public virtual DeviceTcpNet GetClient()
	{
		JObject val = JObject.Parse(JsonParameter);
		if (DtuType == "ModbusRtuOverTcp")
		{
			return new ModbusRtuOverTcp("127.0.0.1", 502, Extensions.Value<byte>((IEnumerable<JToken>)val["Station"]))
			{
				ConnectionId = DtuId
			};
		}
		if (DtuType == "ModbusTcpNet")
		{
			return new ModbusTcpNet("127.0.0.1", 502, Extensions.Value<byte>((IEnumerable<JToken>)val["Station"]))
			{
				ConnectionId = DtuId
			};
		}
		if (DtuType == "MelsecMcNet")
		{
			return new MelsecMcNet("127.0.0.1", 5000)
			{
				ConnectionId = DtuId
			};
		}
		if (DtuType == "MelsecMcAsciiNet")
		{
			return new MelsecMcAsciiNet("127.0.0.1", 5000)
			{
				ConnectionId = DtuId
			};
		}
		if (DtuType == "MelsecA1ENet")
		{
			return new MelsecA1ENet("127.0.0.1", 5000)
			{
				ConnectionId = DtuId
			};
		}
		if (DtuType == "MelsecA1EAsciiNet")
		{
			return new MelsecA1EAsciiNet("127.0.0.1", 5000)
			{
				ConnectionId = DtuId
			};
		}
		if (DtuType == "MelsecA3CNetOverTcp")
		{
			return new MelsecA3CNetOverTcp("127.0.0.1", 5000)
			{
				ConnectionId = DtuId
			};
		}
		if (DtuType == "MelsecFxLinksOverTcp")
		{
			return new MelsecFxLinksOverTcp("127.0.0.1", 5000)
			{
				ConnectionId = DtuId
			};
		}
		if (DtuType == "MelsecFxSerialOverTcp")
		{
			return new MelsecFxSerialOverTcp("127.0.0.1", 5000)
			{
				ConnectionId = DtuId
			};
		}
		if (DtuType == "SiemensS7Net")
		{
			return new SiemensS7Net((SiemensPLCS)Enum.Parse(typeof(SiemensPLCS), Extensions.Value<string>((IEnumerable<JToken>)val["SiemensPLCS"])))
			{
				ConnectionId = DtuId
			};
		}
		if (DtuType == "SiemensFetchWriteNet")
		{
			return new SiemensFetchWriteNet("127.0.0.1", 5000)
			{
				ConnectionId = DtuId
			};
		}
		if (DtuType == "SiemensPPIOverTcp")
		{
			return new SiemensPPIOverTcp("127.0.0.1", 5000)
			{
				ConnectionId = DtuId
			};
		}
		if (DtuType == "OmronFinsNet")
		{
			return new OmronFinsNet("127.0.0.1", 5000)
			{
				ConnectionId = DtuId
			};
		}
		if (DtuType == "OmronHostLinkOverTcp")
		{
			return new OmronHostLinkOverTcp("127.0.0.1", 5000)
			{
				ConnectionId = DtuId
			};
		}
		if (DtuType == "AllenBradleyNet")
		{
			return new AllenBradleyNet("127.0.0.1", 5000)
			{
				ConnectionId = DtuId
			};
		}
		throw new NotImplementedException();
	}
}
