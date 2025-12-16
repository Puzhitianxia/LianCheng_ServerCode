using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using static MvHelper.GammaSelector;

namespace MvHelper
{
    public class NormalAttribute
    {
        [Category("基本属性")]
        [Description("使能采集帧率控制")]
        [Browsable(true)]
        [ReadOnly(false)]
        public bool AcquisitionFrameRateEnable { get; set; }

        [Category("基本属性")]
        [Description("采集帧率 (fps)")]
        [Browsable(true)]
        [ReadOnly(false)]
        public float AcquisitionFrameRate { get; set; }

        [Category("基本属性")]
        [Description("实际帧速率 (Fps)")]
        [Browsable(true)]
        [ReadOnly(true)]
        public float ResultingFrameRate { get; set; }

        [Category("基本属性")]
        [Description("自动曝光")]
        [Browsable(true)]
        [ReadOnly(false)]
        [TypeConverter(typeof(AutoConverter))]
        public uint ExposureAuto { get; set; }

        [Category("基本属性")]
        [Description("曝光时间 (us)")]
        [Browsable(true)]
        [ReadOnly(false)]
        public float ExposureTime { get; set; }

        [Category("基本属性")]
        [Description("自动增益")]
        [Browsable(true)]
        [ReadOnly(false)]
        [TypeConverter(typeof(AutoConverter))]
        public uint GainAuto { get; set; }

        [Category("基本属性")]
        [Description("增益(dB)")]
        [Browsable(true)]
        [ReadOnly(false)]
        public float Gain { get; set; }

        [Category("基本属性")]
        [Description("使能采集帧率控制")]
        [Browsable(true)]
        [ReadOnly(false)]
        public bool GammaEnable { get; set; }

        [Category("基本属性")]
        [Description("伽马校正选择器")]
        [Browsable(true)]
        [ReadOnly(false)]
        [TypeConverter(typeof(GammaSelector))]
        public uint GammaSelector { get; set; }

        [Category("基本属性")]
        [Description("伽马校正")]
        [Browsable(true)]
        [ReadOnly(false)]
        public float Gamma { get; set; }

        [Category("基本属性")]
        [Description("锐度使能")]
        [Browsable(true)]
        [ReadOnly(false)]
        public bool SharpnessEnable { get; set; }

        [Category("基本属性")]
        [Description("锐度")]
        [Browsable(true)]
        [ReadOnly(false)]
        public uint Sharpness { get; set; }

        [Category("基本属性")]
        [Description("亮度")]
        [Browsable(true)]
        [ReadOnly(false)]
        public uint Brightness { get; set; }

        [Category("传输层控制")]
        [Description("GEV SCPS数据包大小 (B)")]
        [Browsable(true)]
        [ReadOnly(false)]
        public uint GevSCPSPacketSize { get; set; }

        [Category("传输层控制")]
        [Description("Gev SCPD")]
        [Browsable(true)]
        [ReadOnly(false)]
        public uint GevSCPD { get; set; }

        [Category("采集控制")]
        [Description("触发器选择器")]
        [Browsable(true)]
        [ReadOnly(false)]
        [TypeConverter(typeof(TriggerSelector))]
        public uint TriggerSelector { get; set; }

        [Category("采集控制")]
        [Description("触发模式")]
        [Browsable(true)]
        [ReadOnly(false)]
        [TypeConverter(typeof(OpenMode))]
        public uint TriggerMode { get; set; }

        [Category("采集控制")]
        [Description("触发源")]
        [Browsable(true)]
        [ReadOnly(false)]
        [TypeConverter(typeof(TriggerSource))]
        public uint TriggerSource { get; set; }

        [Category("采集控制")]
        [Description("触发极性")]
        [Browsable(true)]
        [ReadOnly(false)]
        [TypeConverter(typeof(TriggerActivation))]
        public uint TriggerActivation { get; set; }

        [Category("采集控制")]
        [Description("触发延迟 (us)")]
        [Browsable(true)]
        [ReadOnly(false)]
        public float TriggerDelay { get; set; }

        [Category("采集控制")]
        [Description("自动触发时间 (ms)")]
        [Browsable(true)]
        [ReadOnly(false)]
        public double TriggerAutoTime { get; set; }

        [Category("采集控制")]
        [Description("自动触发使能")]
        [Browsable(true)]
        [ReadOnly(false)]
        public bool TriggerAutoEnable { get; set; }
    }

    public class AutoConverter : TypeConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) =>
            // 表示支持标准值列表
            true;

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context)
            => new StandardValuesCollection(new[] { 0, 1, 2 });

        public override bool CanConvertTo(ITypeDescriptorContext? context, [NotNullWhen(true)] Type? destinationType)
            => destinationType == typeof(string);

        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
            => $"{value}" == "1" ? "一次" : $"{value}" == "2" ? "连续" : "关闭";

        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
            => sourceType == typeof(string);

        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
            => $"{value}" == "一次" ? 1u : $"{value}" == "连续" ? 2u : 0u;
    }

    public class GammaSelector : TypeConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) => true;

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context)
            => new StandardValuesCollection(new[] { 0, 1 });

        public override bool CanConvertTo(ITypeDescriptorContext? context, [NotNullWhen(true)] Type? destinationType)
            => destinationType == typeof(string);

        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
            => $"{value}" == "1" ? "sRGB" : "用户";

        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
            => sourceType == typeof(string);

        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
            => $"{value}" == "sRGB" ? 1u : 0u;
    }

    public class TriggerSelector : TypeConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) => true;

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context)
            => new StandardValuesCollection(new[] { 6 });

        public override bool CanConvertTo(ITypeDescriptorContext? context, [NotNullWhen(true)] Type? destinationType)
            => destinationType == typeof(string);

        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
            => "帧突发开始";

        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
            => sourceType == typeof(string);

        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
            => 6u;
    }

    public class OpenMode : TypeConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) => true;

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context)
            => new StandardValuesCollection(new[] { 0, 1 });

        public override bool CanConvertTo(ITypeDescriptorContext? context, [NotNullWhen(true)] Type? destinationType)
            => destinationType == typeof(string);

        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
            => $"{value}" == "1" ? "打开" : "关闭";

        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
            => sourceType == typeof(string);

        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
            => $"{value}" == "打开" ? 1u : 0u;
    }

    public class TriggerSource : TypeConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) => true;

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context)
            => new StandardValuesCollection(new[] { 7, 0, 2, 4, 9, 13 });

        public override bool CanConvertTo(ITypeDescriptorContext? context, [NotNullWhen(true)] Type? destinationType)
            => destinationType == typeof(string);

        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
            => $"{value}" == "0" ? "线路0" :
               $"{value}" == "2" ? "线路2" :
               $"{value}" == "4" ? "计数器0" :
               $"{value}" == "9" ? "动作1" :
               $"{value}" == "13" ? "多路" : "软触发"; // 7u

        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
            => sourceType == typeof(string);

        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
            => $"{value}" == "线路0" ? 0u :
               $"{value}" == "线路2" ? 2u :
               $"{value}" == "计数器0" ? 4u :
               $"{value}" == "动作1" ? 9u :
               $"{value}" == "多路" ? 13u : 7u;
    }

    public class TriggerActivation : TypeConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) => true;

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context)
            => new StandardValuesCollection(new[] { 0, 1 });

        public override bool CanConvertTo(ITypeDescriptorContext? context, [NotNullWhen(true)] Type? destinationType)
            => destinationType == typeof(string);

        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
            => $"{value}" == "1" ? "下降沿" : "上升沿";

        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
            => sourceType == typeof(string);

        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
            => $"{value}" == "下降沿" ? 1u : 0u;
    }
}
