using System;

namespace PLCConnecter.Reflection;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = false)]
public class PlcMqttApiAttribute : Attribute
{
	public string ApiTopic { get; set; }

	public string Description { get; set; }

	public bool PropertyUnfold { get; set; } = false;

	public string HttpMethod { get; set; } = "POST";

	public PlcMqttApiAttribute(string description)
	{
		Description = description;
	}

	public PlcMqttApiAttribute(string apiTopic, string description)
	{
		ApiTopic = apiTopic;
		Description = description;
	}

	public PlcMqttApiAttribute()
	{
	}
}
