using PlcAPI;
using System.Net;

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
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

#region Log4net
builder.Logging.AddLog4Net(new Log4NetProviderOptions()
{
    Log4NetConfigFileName = Path.Combine("Config", "log4net.config"),
    Watch = true
});
#endregion

// 点位路径
Unities.PointPath = builder.Configuration.GetSection("PointPath").Value;

// 加载程序集
string? assembly = builder.Configuration.GetSection("Assembly").Value;
if (!string.IsNullOrEmpty(assembly))
{
    Unities.LoadAssembly(assembly.Split(";").ToList());
}

// 是否模拟PLC
string? simulator = builder.Configuration.GetSection("Simulator").Value;
if (!string.IsNullOrEmpty(simulator))
{
    if (bool.TryParse(simulator, out bool isSimulator))
    {
        Unities.IsSimulator = isSimulator;
    }
}

var app = builder.Build();

ServicePointManager.DefaultConnectionLimit = 512;
Console.WriteLine($"PlcAPI is running...");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
