namespace CoreLibrary.Interface
{
    /// <summary>
    /// PLC值变更事件接口
    /// </summary>
    public interface IPlcValueChanged
    {
        /// <summary>
        /// PLC值变更事件
        /// </summary>
        /// <param name="sender">PLC组件</param>
        /// <param name="name">对象名</param>
        /// <param name="value">点位值</param>
        /// <param name="points">变更值 <属性, (源值, 目标值)> </param>
        public virtual void OnPlcValueChanged(object sender, string name, object value, IDictionary<string, IChangedValue> points) { }
    }

    /// <summary>
    /// 变更值接口
    /// </summary>
    public interface IChangedValue
    {
        /// <summary>
        /// 变更前
        /// </summary>
        public string? Source { get; set; }

        /// <summary>
        /// 变更后
        /// </summary>
        public string Target { get; set; }
    }
}
