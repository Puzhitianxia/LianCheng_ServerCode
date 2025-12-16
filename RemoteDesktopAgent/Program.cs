using CommandLine;
using Microsoft.AspNetCore.SignalR.Client;
using RemoteDesktopAgent;
using ScreenCaptureHelper;
using System.Runtime.InteropServices;

internal class Program
{
    private static HubConnection? connection { get; set; }

    private static IRemoteDesktop? remoteDesktop { get; set; }

    public static void Main(string[] args)
    {
        // 启用DPI感知
        SetProcessDpiAwareness(PROCESS_PER_MONITOR_DPI_AWARE);

        ParserResult<Options> result = Parser.Default.ParseArguments<Options>(args)
            .WithParsed(async options =>
            {
                if (connection == null)
                {
                    connection = new HubConnectionBuilder()
                        .WithUrl(options.Url)
                        .WithAutomaticReconnect()
                        .Build();
                    //connection.KeepAliveInterval = TimeSpan.FromSeconds(1);
                    connection.Closed += OnClosed;
                    connection.Reconnecting += OnReconnecting;
                    connection.Reconnected += OnReconnected;

                    try
                    {
                        await connection.StartAsync();
                        if (connection.State == HubConnectionState.Connected)
                        {
                            Console.WriteLine($"连接成功 {connection?.ConnectionId}");
                        }
                    }
                    catch { }
                }

                if (OperatingSystem.IsWindows())
                {
                    byte[]? older = null;
                    remoteDesktop = new Windows();

                    connection?.On("Mouse", new Action<string>(remoteDesktop.Mouse_Event));
                    connection?.On("Keyboard", new Action<string>(remoteDesktop.Keyboard_Event));

                    while (true)
                    {
                        if (connection?.State == HubConnectionState.Connected)
                        {
                            if (options.Delayed > 0)
                            {
                                Thread.Sleep(options.Delayed);
                            }

                            byte[] newer = remoteDesktop.CaptureFullScreen(options.ImageCode, options.Cursor, options.Quality, options.Zoom);
                            // 与前回比较
                            if (older == null || !newer.SequenceEqual(older))
                            {
                                older = newer;
                                // 发送
                                _ = connection.SendAsync("Message", options.To, "Screen", newer);
                            }
                        }
                        else if (connection?.State == HubConnectionState.Disconnected)
                        {
                            try
                            {
                                await connection.StartAsync();
                            }
                            catch { }
                        }
                    }
                }
                else if (OperatingSystem.IsLinux())
                {
                    ;
                }
            })
            .WithNotParsed(errors =>
            {
                // 如果解析失败，打印错误信息
                foreach (var error in errors)
                {
                    Console.WriteLine(error.ToString());
                }
            });
        Console.ReadLine();
    }

    /// <summary>
    /// 断开连接事件
    /// </summary>
    /// <param name="ex">异常</param>
    /// <returns></returns>
    public static Task OnClosed(Exception? ex)
    {
        if (ex is OperationCanceledException)
        {
            Console.WriteLine($"断开连接, 请求重新连接...{ex.ToString()}");

            bool isConnected = false;
            do
            {
                Thread.Sleep(3000);
                try
                {
                    // 请求连接
                    connection?.StartAsync().Wait();
                    isConnected = connection?.State == HubConnectionState.Connected;
                }
                catch { }
            }
            while (!isConnected);
            _ = OnReconnected(connection?.ConnectionId);
        }
        else if (ex != null)
        {
            Console.WriteLine($"断开连接 {ex.ToString()}");
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// 重新连接事件
    /// </summary>
    /// <param name="ex">异常</param>
    /// <returns></returns>
    public static Task OnReconnecting(Exception? ex)
    {
        if (ex != null)
        {
            Console.WriteLine($"请求重新连接...{ex.ToString()}");
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// 重连成功事件
    /// </summary>
    /// <param name="id">连接ID</param>
    /// <returns></returns>
    public static Task OnReconnected(string? id)
    {
        Console.WriteLine($"重连成功 {id}");
        return Task.CompletedTask;
    }

    public class Options
    {
        [Option('u', "Url", Required = false, HelpText = "地址")]
        public string Url { get; set; } = "/signalr";

        [Option('t', "To", Required = false, HelpText = "目标")]
        public string To { get; set; } = "Moniter";

        [Option('m', "Method", Required = false, HelpText = "方法")]
        public string Method { get; set; } = "Receive";

        [Option('i', "ImageCode", Required = false, HelpText = "图片格式")]
        public string ImageCode { get; set; } = "jpeg";

        [Option('c', "Cursor", Required = false, HelpText = "是否包含鼠标")]
        public bool Cursor { get; set; } = false;

        [Option('q', "Quality", Required = false, HelpText = "画面质量")]
        public int Quality { get; set; } = 0;

        [Option('d', "Delayed", Required = false, HelpText = "延时")]
        public int Delayed { get; set; } = 0;

        [Option('z', "Zoom", Required = false, HelpText = "缩放(比例 或 宽,高)")]
        public string Zoom { get; set; } = "50";
    }

    [DllImport("shcore.dll")]
    private static extern int SetProcessDpiAwareness(int awareness);
    const int PROCESS_PER_MONITOR_DPI_AWARE = 2;
}