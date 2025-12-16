namespace HikVisionCamera
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();

            for (int i = 0; i < args.Length; i++)
            {
                // 设备参数配置路径
                if (args[i].Equals("--LayoutPath", StringComparison.CurrentCultureIgnoreCase))
                {
                    Unities.LayoutPath = args[++i];
                }
                // 拍照保存路径
                else if (args[i].Equals("--CapturePath", StringComparison.CurrentCultureIgnoreCase))
                {
                    Unities.CapturePath = args[++i];
                }
                // 录像保存路径
                else if (args[i].Equals("--RecordPath", StringComparison.CurrentCultureIgnoreCase))
                {
                    Unities.RecordPath = args[++i];
                }
                // 自动处理配置路径
                else if (args[i].Equals("--AutomationPath", StringComparison.CurrentCultureIgnoreCase))
                {
                    Unities.AutomationPath = args[++i];
                }
                // 自动处理是否有效
                else if (args[i].Equals("--Automation", StringComparison.CurrentCultureIgnoreCase) ||
                         args[i].Equals("-a", StringComparison.CurrentCultureIgnoreCase))
                {
                    Unities.IsAutomationEnable = true;
                }

                // 垃圾回收
                GC.Collect();
            }

            Application.Run(new FormMain());
        }
    }
}