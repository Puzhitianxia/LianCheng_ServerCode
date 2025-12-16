using System.Xml.Serialization;

namespace ConsoleCenter.Models
{
    /// <summary>
    /// 根节点结构体
    /// </summary>
    [XmlRoot("configuration")]
    public class Log4NetConfiguration
    {
        [XmlElement("configSections")]
        public Configurations? ConfigSections { get; set; }

        [XmlElement("log4net")]
        public Log4Net? Log4Net { get; set; }
    }

    public class Configurations
    {
        [XmlElement("section")]
        public List<Section>? Sections { get; set; }
    }

    public class Section
    {
        [XmlAttribute("name")]
        public string? Name { get; set; }

        [XmlAttribute("type")]
        public string? Type { get; set; }
    }

    public class Log4Net
    {
        [XmlElement("logger")]
        public List<Logger>? Loggers { get; set; }

        [XmlElement("appender")]
        public List<Appender>? Appenders { get; set; }
    }

    public class Logger
    {
        [XmlAttribute("name")]
        public string? Name { get; set; }

        [XmlElement("level")]
        public Level? Level { get; set; }

        [XmlElement("appender-ref")]
        public AppenderRef? AppenderRef { get; set; }
    }

    public class Level
    {
        [XmlAttribute("value")]
        public string? Value { get; set; }
    }

    public class AppenderRef
    {
        [XmlAttribute("ref")]
        public string? Ref { get; set; }
    }

    public class Appender
    {
        [XmlAttribute("name")]
        public string? Name { get; set; }

        [XmlAttribute("type")]
        public string? Type { get; set; }

        [XmlElement("param")]
        public List<Param>? Params { get; set; }

        [XmlElement("filter")]
        public Filter? Filter { get; set; }

        [XmlElement("layout")]
        public Layout? Layout { get; set; }
    }

    public class Param
    {
        [XmlAttribute("name")]
        public string? Name { get; set; }

        [XmlAttribute("value")]
        public string? Value { get; set; }

        [XmlAttribute("type")]
        public string? Type { get; set; }
    }

    public class Filter
    {
        [XmlAttribute("type")]
        public string? Type { get; set; }

        [XmlElement("param")]
        public List<Param>? Params { get; set; }
    }

    public class Layout
    {
        [XmlAttribute("type")]
        public string? Type { get; set; }

        [XmlElement("param")]
        public List<Param>? Params { get; set; }
    }
}
