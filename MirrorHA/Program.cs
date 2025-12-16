using MirrorHA.Common;
using MirrorHA.Module;
using System.Net;

// 并发连接数
ServicePointManager.DefaultConnectionLimit = 1024;
// 关闭头部的请求
ServicePointManager.Expect100Continue = false;

// 池化，启动时预热可启动的线程数（可以较好应对瞬时高并发,比如服务刚启动时获取点位）
ThreadPool.GetAvailableThreads(out int WorkThreadCount, out int CompletionThreadCount);
ThreadPool.SetMinThreads(CompletionThreadCount, CompletionThreadCount);

var builder = WebApplication.CreateBuilder(args);

string? urls = null;
foreach (string item in args)
{
    if (item.StartsWith("--urls="))
    {
        urls = item[2..];
        Console.WriteLine($"{item}");
    }
}

//builder.WebHost.ConfigureKestrel(opt =>
//{
//    opt.Limits.MinRequestBodyDataRate = null;
//    opt.Limits.MaxConcurrentConnections = null;
//    opt.Limits.MaxConcurrentUpgradedConnections = null;
//});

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
builder.Logging.AddLog4Net(new Log4NetProviderOptions()
{
    Log4NetConfigFileName = Path.Combine("Config", "log4net.config"),
    Watch = true
});

Unities.Log = log4net.LogManager.GetLogger($"MirrorHA");
#endregion

// 跨域
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", builder =>
    {
        builder
            .AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

// 读取配置文件
Unities.Config = Unities.ReadJson<Config>(Unities.ConfigPath);
Unities.Configuration = builder.Configuration;

List<string> error = new List<string>();

if (Unities.Config != null)
{
    // 心跳
    Unities.Heartbeat = new Heartbeat();

    // 检查配置是否有效
    error.AddRange(Unities.Heartbeat.CheckConfig(Unities.Config.Heartbeat));
    error.AddRange(Unities.Monitor.CheckConfig(Unities.Config.Monitor));
    error.AddRange(Unities.Database.CheckConfig(Unities.Config.Database));
    error.AddRange(Unities.FileWatcher.CheckConfig(Unities.Config.FileWatcher));

    if (error.Any())
    {
        string message = string.Join("\n", error);
        Unities.Log.Error(message);
        Console.WriteLine(message);
    }

    if (!error.Any() && Unities.Config.Automation)
    {
        // 心跳
        Unities.Heartbeat.Instance();

        // 数据库监控
        Unities.Database.Instance();

        // 文件监视
        Unities.FileWatcher.Instance();

        // 进程监控
        Unities.Monitor.Instance();

        if (Unities.Config.Heartbeat != null)
        {
            // 心跳启动
            Unities.Heartbeat.Start();
        }

        if (Unities.Config.Database != null && Unities.Config.Database.Any())
        {
            // 数据库监控启动
            Unities.Database.Start();
        }
    }
}

if (!error.Any())
{
    ServicePointManager.DefaultConnectionLimit = 512;
    Console.WriteLine($"MirrorHA is running...");

    var app = builder.Build();

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    // 使用全局异常中间件
    app.UseMiddleware<MirrorHA.Middleware.ApplicationExceptionMiddleware>();

    app.UseHttpsRedirection();

    app.UseAuthorization();

    app.MapControllers();

    app.UseCors("CorsPolicy");

    app.Run();
}