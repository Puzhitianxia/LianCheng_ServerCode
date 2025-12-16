using System.Reflection;

namespace PLCConnecter.Reflection;

public class PlcAddressProperty
{
	public PlcDeviceAddressAttribute DeviceAddressAttribute { get; set; }

	public PropertyInfo PropertyInfo { get; set; }

	public int ByteOffset { get; set; }

	public int ByteLength { get; set; }

	public byte[] Buffer { get; set; }
}
