using ConsoleCenter;
using ConsoleCenter.Middleware;
using System.Net;

var builder = WebApplication.CreateBuilder(args);

// 并发连接数
ServicePointManager.DefaultConnectionLimit = int.Parse(builder.Configuration.GetSection("DefaultConnectionLimit").Value ?? "1024");
// 关闭头部的请求
ServicePointManager.Expect100Continue = bool.Parse(builder.Configuration.GetSection("Expect100Continue").Value ?? "False");

// 池化，启动时预热可启动的线程数（可以较好应对瞬时高并发,比如服务刚启动时获取点位）
ThreadPool.GetAvailableThreads(out int WorkThreadCount, out int CompletionThreadCount);
ThreadPool.SetMinThreads(CompletionThreadCount, CompletionThreadCount);

// Add services to the container.
// 解决首字母变小写问题
//builder.Services.AddControllers();
builder.Services.AddControllers().AddJsonOptions(config =>
{
    config.JsonSerializerOptions.PropertyNamingPolicy = null;
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

#region Log4net
LoggerHelper loggerHelper = new LoggerHelper();
builder.Logging.AddLog4Net(new Log4NetProviderOptions()
{
    Log4NetConfigFileName = loggerHelper.ConfigFileName,
    Watch = true
});
Unities.Log = loggerHelper.Console;
#endregion

#region 跨域
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", builder =>
    {
        builder
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});
#endregion

#region SingalR
IConfigurationSection signalR = builder.Configuration.GetSection("SignalR");
if (signalR.Exists())
{
    _ = builder.Services.AddSignalR(options =>
    {
        // 设置连接最大寿命时间（默认15秒）
        IConfigurationSection section = signalR.GetSection("HandshakeTimeout");
        if (section.Exists()) options.HandshakeTimeout = TimeSpan.FromSeconds(double.Parse(section.Value ?? "15"));
        // 心跳检测（默认15秒）
        section = signalR.GetSection("KeepAliveInterval");
        if (section.Exists()) options.KeepAliveInterval = TimeSpan.FromSeconds(double.Parse(section.Value ?? "15"));
        // 设置客户端超时时间（默认30秒）
        section = signalR.GetSection("ClientTimeoutInterval");
        if (section.Exists()) options.ClientTimeoutInterval = TimeSpan.FromSeconds(double.Parse(section.Value ?? "30"));
        // 可接收的信息大小（默认32KB）
        section = signalR.GetSection("MaximumReceiveMessageSize");
        if (section.Exists()) options.MaximumReceiveMessageSize = long.Parse(section.Value ?? "1") * 1024;

        Unities.SingalRHubOptions = options;
    });
}
#endregion

var app = builder.Build();

// 加载产线文件
List<ConsoleCenter.Models.ProductLineBody>? lines =
    Unities.ReadJson<List<ConsoleCenter.Models.ProductLineBody>>(Path.Combine("Config", "ProductLines.json"));

if (lines != null)
{
    // 还原产线
    Unities.Append(lines);
}

// 是否并发启动
Unities.IsParallelStart = bool.Parse(builder.Configuration.GetSection("ParallelStart").Value ?? "True");

Console.WriteLine($"ConsoleCenter is running...");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
// 使用全局异常中间件
app.UseMiddleware<ApplicationExceptionMiddleware>();

app.UseHttpsRedirection();

app.UseRouting();
app.UseAuthorization();

app.MapControllers();

app.UseCors("CorsPolicy");

if (signalR.Exists())
{
    app.MapHub<SignalRHub>(signalR.GetSection("Url").Value ?? "/signalr");
}

app.Run();
