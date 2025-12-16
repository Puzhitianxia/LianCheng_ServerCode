using System.Drawing;

namespace PLCConnecter.Core;

public class PlcPieItem
{
	public string Name { get; set; }

	public int Value { get; set; }

	public Color Back { get; set; }

	public PlcPieItem()
	{
		Back = Color.DodgerBlue;
	}
}
