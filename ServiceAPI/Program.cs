using ServiceAPI.Common;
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
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

#region SqlSugar
IConfigurationSection dbSection = builder.Configuration.GetSection("ConnectionStrings");
foreach (var item in dbSection.GetChildren())
{
    if (!string.IsNullOrEmpty(item.Value))
    {
        Unities.SetDb(item.Key, item.Value);
    }
}
#endregion

#region Log4net
builder.Logging.AddLog4Net(new Log4NetProviderOptions()
{
    Log4NetConfigFileName = Path.Combine("Config", "log4net.config"),
    Watch = true
});
#endregion

ServicePointManager.DefaultConnectionLimit = 512;
Console.WriteLine($"ServiceAPI is running...");

var app = builder.Build();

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
