namespace PlcController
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

            Form? form = null;
            string url = string.Empty;

            foreach (string arg in args)
            {
                // 西门子 S7
                if (arg.Equals("--Siemens", StringComparison.CurrentCultureIgnoreCase) ||
                    arg.Equals("-s", StringComparison.CurrentCultureIgnoreCase))
                {
                    form = new FrmMain();
                }
                // 欧姆龙 CIP
                else if (arg.Equals("--Omron", StringComparison.CurrentCultureIgnoreCase) ||
                         arg.Equals("-o", StringComparison.CurrentCultureIgnoreCase))
                {
                    form = new frmOmron();
                }
                // 三菱 MC
                else if (arg.Equals("--Melsec", StringComparison.CurrentCultureIgnoreCase) ||
                         arg.Equals("-m", StringComparison.CurrentCultureIgnoreCase))
                {
                    form = new frmMelsec();
                }
                // 汇川 TagCom
                else if (arg.Equals("--Inovance", StringComparison.CurrentCultureIgnoreCase) ||
                         arg.Equals("-i", StringComparison.CurrentCultureIgnoreCase))
                {
                    form = new frmInovance();
                }
                else if (arg.StartsWith("--Url", StringComparison.CurrentCultureIgnoreCase))
                {
                    url = arg["--Url=".Length..];
                }
            }

            // PlcAPI Url
            if (!string.IsNullOrEmpty(url))
            {
                Common.Unities.Url = url;
            }
            else
            {
                Common.Unities.Url = Common.Unities.GetConfig("Url")?.ToObject<string>();
            }
            // 启动窗体
            Application.Run(form ?? new FrmMain());
        }
    }
}