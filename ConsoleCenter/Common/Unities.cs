using ConsoleCenter.Models;
using CoreLibrary.Class;
using CoreLibrary.Interface;
using CoreLibrary.Models;
using log4net;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ConsoleCenter
{
    public static class Unities
    {
        /// <summary>
        /// 日志
        /// </summary>
        public static ILog? Log { get; set; }
        public static LoggerHelper LogConfig { get; set; } = new LoggerHelper();

        /// <summary>
        /// appsettings.json
        /// </summary>
        public static IConfiguration? Configuration;

        /// <summary>
        /// PlcAPI Url
        /// </summary>
        public static string? PlcUrl
        {
            get => CoreLibrary.Class.Common.PlcUrl;
            set => CoreLibrary.Class.Common.PlcUrl = value;
        }

        /// <summary>
        /// 是否并发启动
        /// </summary>
        public static bool IsParallelStart { get; set; } = true;

        /// <summary>
        /// SingalR参数
        /// </summary>
        public static Microsoft.AspNetCore.SignalR.HubOptions? SingalRHubOptions { get; set; }

        /// <summary>
        /// 消息事件
        /// </summary>
        public static MessageDelegate MessageDelegate { get; set; } = new MessageDelegate(SendMessage);

        /// <summary>
        /// 程序集
        /// </summary>
        public static ConcurrentDictionary<int, AssemblyLoadContext> AssemblyLoadContexts { get; set; } = new ConcurrentDictionary<int, AssemblyLoadContext>();

        /// <summary>
        /// 配置文件路径
        /// </summary>
        public static string Cwd { get; set; } = AppDomain.CurrentDomain.BaseDirectory;

        /// <summary>
        /// 产线
        /// </summary>
        public static ConcurrentDictionary<int, ProductLine> ProductLines { get; set; } = new ConcurrentDictionary<int, ProductLine>();

        /// <summary>
        /// 获取ServiceAPI Url
        /// </summary>
        /// <param name="db">数据库名称</param>
        /// <returns>ServiceAPI Url</returns>
        public static string? GetServiceUrl(string? db = null) => Common.GetServiceUrl(db);

        /// <summary>
        /// 设置ServiceAPI Url
        /// </summary>
        /// <param name="db">数据库名称</param>
        /// <param name="url">URL</param>
        public static void SetServiceUrl(string db, string url) => Common.SetServiceUrl(db, url);

        /// <summary>
        /// 取得当前函数名
        /// </summary>
        /// <param name="isFullName">是否显示全名</param>
        /// <returns>当前函数名</returns>
        public static string? GetMethod(bool isFullName = false)
        {
            // 函数名
            string? method = null;

            // 当前函数取得
            MethodBase? methodBase = MethodBase.GetCurrentMethod();
            if (methodBase != null)
            {
                // 堆栈追踪
                StackTrace trance = new(true);
                StackFrame[] frames = trance.GetFrames();

                // 栈帧遍历
                foreach (StackFrame frame in frames)
                {
                    // 函数取得
                    MethodBase? frameMethod = frame.GetMethod();
                    if (frameMethod != null)
                    {
                        // 当前函数除外
                        if (frameMethod.DeclaringType != methodBase.DeclaringType)
                        {
                            // 函数名取得
                            method = isFullName && frameMethod.DeclaringType is not null ? $"{frameMethod.DeclaringType!.FullName} - {frameMethod.Name}" : frameMethod.Name;
                            break;
                        }
                    }
                }
            }

            // 返回函数名
            return method;
        }

        /// <summary>
        /// 开始轨迹日志
        /// </summary>
        /// <param name="logger">日志</param>
        public static void BeginTrace(this ILogger logger)
        {
            logger.LogTrace(message: $"{GetMethod(true)} 开始");
        }
        public static void BeginTrace(this ILog logger)
        {
            logger.Debug(message: $"{GetMethod(true)} 开始");
        }

        /// <summary>
        /// 结束轨迹日志
        /// </summary>
        /// <param name="logger">日志</param>
        public static void EndTrace(this ILogger logger)
        {
            logger.LogTrace(message: $"{GetMethod(true)} 结束");
        }
        public static void EndTrace(this ILog logger)
        {
            logger.Debug(message: $"{GetMethod(true)} 结束");
        }

        /// <summary>
        /// ILogger => ILog
        /// </summary>
        /// <param name="logger">日志</param>
        /// <param name="message">内容</param>
        public static void LogInformation(this ILog logger, object message) => logger.Info(message);
        public static void LogDebug(this ILog logger, object message) => logger.Debug(message);
        public static void LogError(this ILog logger, object message) => logger.Debug(message);

        /// <summary>
        /// 读取Json文件
        /// </summary>
        /// <typeparam name="T">反回类型</typeparam>
        /// <param name="path">路径</param>
        /// <returns>文件内容</returns>
        public static T? ReadJson<T>(string path) where T : new()
        {
            string? json = ReadJson(path);
            // 移除单行注释
            json = Regex.Replace($"{json}", @"(?m)^\s*//.*$", "", RegexOptions.Multiline);
            // 移除块注释
            json = Regex.Replace($"{json}", @"/\*.*?\*/", "", RegexOptions.Singleline);

            return string.IsNullOrEmpty(json) ? new T() :
                System.Text.Json.JsonSerializer.Deserialize<T>(json,
                new JsonSerializerOptions()
                {
                    PropertyNameCaseInsensitive = true
                });
            //return json is null ? new T() : JsonConvert.DeserializeObject<T>(json);
        }

        /// <summary>
        /// 读取Json文件
        /// </summary>
        /// <param name="path">路径</param>
        /// <returns>文件内容</returns>
        public static string? ReadJson(string path)
        {
            string? result = null;

            try
            {
                // 打开文件
                using StreamReader read = new(path);
                // 取得文字内容
                result = read.ReadToEnd();
            }
            catch
            {
                ;
            }

            return result;
        }

        /// <summary>
        /// 写入Json文件
        /// </summary>
        /// <param name="json"></param>
        /// <param name="path">路径</param>
        /// <returns>文件内容</returns>
        public static bool WriteJson(this object json, string path)
        {
            bool result = false;

            try
            {
                // 写入文件
                using (StreamWriter writer = new(path))
                {
                    writer.Write(json.ConvertJosn(true));
                    result = true;
                }
            }
            catch
            {
                ;
            }

            return result;
        }

        /// <summary>
        /// 字符串转换
        /// </summary>
        /// <typeparam name="T">泛型</typeparam>
        /// <param name="value">字符串</param>
        /// <returns>转换值</returns>
        public static T Parse<T>(string? value)
        {
            _ = TryParse<T>(value, out object result);
            return (T)result;
        }

        /// <summary>
        /// 字符串转换
        /// </summary>
        /// <typeparam name="T">泛型</typeparam>
        /// <param name="value">字符串</param>
        /// <param name="result">转换值</param>
        /// <returns>是否成功</returns>
        public static bool TryParse<T>(string? value, out object result)
        {
            bool flag = false;
            result = 0;

            if (typeof(T) == typeof(int))
            {
                flag = int.TryParse(value, out int o);
                result = o;
            }
            else if (typeof(T) == typeof(double))
            {
                flag = double.TryParse(value, out double o);
                result = o;
            }
            else if (typeof(T) == typeof(float))
            {
                _ = float.TryParse(value, out float o);
                result = o;
            }
            else if (typeof(T) == typeof(decimal))
            {
                _ = decimal.TryParse(value, out decimal o);
                result = o;
            }

            return flag;
        }

        /// <summary>
        /// 下载产线
        /// </summary>
        /// <param name="line">产线</param>
        /// <returns>产线信息</returns>
        public static IEnumerable<object> DownloadProductLine(int line = 0)
        {
            IEnumerable<object> result =
                from l in ProductLines
                where line == 0 ? true : l.Key == line
                select new
                {
                    // ID
                    l.Value.Body!.Id,
                    // 名称
                    l.Value.Body.Name,
                    // 描述
                    l.Value.Body.Description,
                    // 区域
                    l.Value.Body.Area,
                    // 类别
                    l.Value.Body.Category,
                    // IP地址
                    l.Value.Body.IP,
                    // 端口
                    l.Value.Body.Port,
                    // 目录
                    l.Value.Body.Directory,
                    // 引用
                    l.Value.Body.Reference,
                    // 依赖
                    ((ProductLineBody)l.Value.Body).Assembly,
                    // 作业单元
                    ((ProductLineBody)l.Value.Body).WorkUnits,
                    // 公共组件
                    ((ProductLineBody)l.Value.Body).Components,
                    // 创建时间
                    ((ProductLineBody)l.Value.Body).CreateTime,
                    // 变更时间
                    ((ProductLineBody)l.Value.Body).ModifyTime
                };

            return result;
        }

        /// <summary>
        /// 保存产线信息到文件
        /// </summary>
        public static void SaveProductLine()
        {
            // 保存到文件
            DownloadProductLine().WriteJson(@$"{Cwd}{(string.IsNullOrEmpty(Cwd) ? "" : "/")}Config/ProductLines.json");

            // 未加载log4net配置文件
            if (LogConfig.Configuration == null)
            {
                // 加载配置文件
                LogConfig.Load();
            }
            // 保存log4net配置文件
            LogConfig.Save();
        }

        /// <summary>
        /// 加载程序集
        /// </summary>
        /// <param name="line">产线</param>
        /// <returns>程序集</returns>
        /// <exception cref="Exception">异常</exception>
        public static List<Assembly> LoadAssembly(IProductLine line)
        {
            // 重复加载
            if (AssemblyLoadContexts.ContainsKey(line.Id))
            {
                throw new Exception($"产线: {line.Id} {line.Name} 重复加载");
            }

            List<Assembly> assemblies = new List<Assembly>();

            // 加载程序集
            AssemblyLoadContext alc = new AssemblyLoadContext($"{line.Name}", true);
            AssemblyLoadContexts.TryAdd(line.Id, alc);

            foreach (string reference in line.Assembly)
            {
                string path = Path.Combine(Cwd, $"{line.Directory}", $"{reference}");

                // 判断DLL文件是否存在
                if (!File.Exists($"{path}.dll"))
                {
                    path = Path.Combine(Cwd, @$"{reference}");
                }

                //// 判断PDB文件是否存在
                //if (!File.Exists($"{path}.pdb"))
                //{
                //    assembly = alc.LoadFromAssemblyPath($"{path}.dll");
                //}
                //else
                //{
                //    byte[] dllBytes = File.ReadAllBytes($"{path}.dll");
                //    byte[] pdbBytes = File.ReadAllBytes($"{path}.pdb");
                //    assembly = alc.LoadFromStream(new MemoryStream(dllBytes), new MemoryStream(pdbBytes));
                //}

                // 程序集
                Assembly assembly = alc.LoadFromStream(
                    new MemoryStream(File.ReadAllBytes($"{path}.dll")),
                    File.Exists($"{path}.pdb") ? new MemoryStream(File.ReadAllBytes($"{path}.pdb")) : null);

                assemblies.Add(assembly);
            }

            return assemblies;
        }

        /// <summary>
        /// 追加产线
        /// </summary>
        /// <param name="body">请求内容</param>
        /// <param name="now">当前时间</param>
        /// <param name="isAppendLog">追加log4net配置文件</param>
        public static void Append(List<ProductLineBody> body, DateTime? now = null, bool isAppendLog = false)
        {
            // 处理中的产线ID
            List<int> listId = new List<int>();

            try
            {
                _ = Parallel.ForEach(body, item =>
                //foreach (ProductLineBody item in body)
                {
                    // 产线是否存在
                    if (ProductLines.ContainsKey(item.Id))
                    {
                        throw new Exception($"产线: {item.Id} 已经存在");
                    }

                    if (now != null)
                    {
                        // 创建时间
                        item.AttachTime(now.Value, false);
                    }
                    else
                    {
                        // 创建时间
                        item.AttachTime(item.CreateDateTime ?? DateTime.Now, false);
                    }

                    // 处理中的产线ID
                    listId.Add(item.Id);
                    // 加载程序集
                    List<Assembly> assemblies = LoadAssembly(item);

                    // 新建产线
                    ProductLine productLine;

                    if (string.IsNullOrEmpty(item.Reference))
                    {
                        // 实例化产线
                        productLine = (ProductLine)Activator.CreateInstance(typeof(ProductLine), item, assemblies, MessageDelegate)!;
                    }
                    else
                    {
                        // 查找产线类型
                        Type? type = assemblies.GetExportedType(item.Reference);

                        if (type != null)
                        {
                            // 实例化产线
                            productLine = (ProductLine)Activator.CreateInstance(type, item, assemblies, MessageDelegate)!;
                        }
                        else
                        {
                            throw new Exception($"引用无效: {item.Reference}");
                        }
                    }

                    // 追加产线
                    ProductLines.GetOrAdd(item.Id, productLine);

                    // 追加log4net配置文件
                    if (isAppendLog)
                    {
                        LogConfig.Append(LogConfig.Create($"Line{item.Id}", item.Directory!));
                    }
                });
            }
            catch (Exception ex)
            {
                // 删除程序集
                foreach (int id in listId)
                {
                    if (AssemblyLoadContexts.TryRemove(id, out AssemblyLoadContext? load))
                    {
                        load.Unload();
                        load = null;
                    }
                }

                Log?.Error(ex.ToString());
                throw;
            }
        }

        /// <summary>
        /// 更新产线
        /// </summary>
        /// <param name="target">目标产线</param>
        /// <param name="source">源产线</param>
        /// <param name="time">变更时间</param>
        /// <param name="isUpdateLog">是否更新log4net配置</param>
        public static void Update(this ProductLineBody target, ProductLineBody source, DateTime? time = null, bool isUpdateLog = false)
        {
            ProductLineBody backup = target.Clone<ProductLineBody>();

            // 变更时间
            if ((target as IProductLine).Update(source))
            {
                target.ModifyDateTime = time;
            }

            try
            {
                // 获取产线
                ProductLine productLine = ProductLines[target.Id];

                // 清除产线
                productLine.Dispose();

                // 删除程序集
                AssemblyLoadContexts.Remove(target.Id, out AssemblyLoadContext? removedAlc);
                removedAlc?.Unload();

                // 重新加载程序集
                List<Assembly> assemblies = LoadAssembly(source);

                if (string.IsNullOrEmpty(target.Reference))
                {
                    // 实例化产线
                    productLine = (ProductLine)Activator.CreateInstance(typeof(ProductLine), target, assemblies, MessageDelegate)!;
                }
                else
                {
                    // 查找产线类型
                    Type? type = assemblies.GetExportedType(target.Reference);

                    if (type != null)
                    {
                        // 实例化产线
                        productLine = (ProductLine)Activator.CreateInstance(type, target, assemblies, MessageDelegate)!;
                    }
                    else
                    {
                        throw new Exception($"引用无效: {target.Reference}");
                    }
                }

                // 更新产线
                ProductLines[target.Id] = productLine;

                // 更新log4net配置文件
                if (isUpdateLog)
                {
                    Log4Net config = LogConfig.Create($"Line{productLine.Body!.Id}", productLine.Body!.Directory!);
                    LogConfig.Update($"Line{productLine.Body!.Id}", config.Appenders![0]);
                }
            }
            catch
            {
                target = backup;
                throw;
            }
        }

        /// <summary>
        /// 更新作业单元
        /// </summary>
        /// <param name="dictionary">作业单元集</param>
        /// <param name="list">作业单元列</param>
        /// <param name="time">变更时间</param>
        /// <param name="isModify">True：更新；False：创建</param>
        public static void Update(this ConcurrentDictionary<string, WorkUnitBody> dictionary, int line, List<WorkUnitBody> list, DateTime? time = null, bool isModify = true)
        {
            list.ForEach(item =>
            {
                // 作业单元存在时
                if (dictionary.ContainsKey($"{item.WorkUnit}"))
                {
                    // 删除的场合
                    if (item.IsRemoved)
                    {
                        // 删除作业单元
                        _ = dictionary.TryRemove($"{item.WorkUnit}", out _);
                    }
                    else
                    {
                        // 更新作业单元
                        dictionary[$"{item.WorkUnit}"].Update(item, line, time);
                    }
                }
                // 作业单元不存在时
                else
                {
                    if (!isModify)
                    {
                        // 附加作业单元时间
                        time = time ?? DateTime.Now;
                        item.AttachTime(time!.Value, isModify);
                    }

                    // 追加作业单元
                    _ = dictionary.TryAdd($"{item.WorkUnit}", item);
                }
            });
        }

        /// <summary>
        /// 更新作业单元
        /// </summary>
        /// <param name="target">目标作业单元</param>
        /// <param name="source">源作业单元</param>
        /// <param name="time">变更时间</param>
        /// <param name="isUpdateSetting">是否更新配置</param>
        public static void Update(this WorkUnitBody target, WorkUnitBody source, int line, DateTime? time = null, bool isUpdateSetting = true)
        {
            WorkUnitBody backup = target.Clone<WorkUnitBody>();

            // 变更时间
            if ((target as IWorkUnit).Update(source))
            {
                target.ModifyDateTime = time;
            }

            if (isUpdateSetting && source.DictWorkUnitSetting.Any())
            {
                // 更新作业单元配置
                target.DictWorkUnitSetting.Update(source.WorkUnitSettings, time);
            }

            try
            {
                if (line > 0)
                {
                    // 获取作业单元
                    WorkUnit workUnit = Find<WorkUnit>(line, target.WorkUnit!);

                    // 清除作业单元
                    workUnit.Dispose();

                    if (workUnit.Line != null)
                    {
                        foreach (Component component in workUnit.Line.Component.Values)
                        {
                            // 判断是否在公共组件中存在
                            if (component.WorkUnits.ContainsKey(target.WorkUnit!))
                            {
                                // 从公共组件中删除
                                component.WorkUnits.TryRemove(target.WorkUnit!, out _);
                            }
                        }
                    }

                    // 查找作业单元类型
                    Type? type = workUnit.Line?.Assemblies?.GetExportedType(target.Reference!);

                    if (type != null)
                    {
                        // 从产线中删除作业单元
                        _ = workUnit.Line!.WorkUnit.TryRemove(target.WorkUnit!, out _);

                        // 实例化作业单元
                        WorkUnit? item = Activator.CreateInstance(type, target, workUnit.Line, Log, MessageDelegate) as WorkUnit;

                        if (item == null)
                        {
                            throw new Exception($"实例化作业单元失败: {target.Reference}");
                        }
                    }
                    else
                    {
                        throw new Exception($"未找到该作业单元: {source.Reference}");
                    }
                }
            }
            catch
            {
                target = backup;
                throw;
            }
        }

        /// <summary>
        /// 更新组件单元
        /// </summary>
        /// <param name="dictionary">组件集</param>
        /// <param name="list">组件列</param>
        /// <param name="time">变更时间</param>
        /// <param name="isModify">True：更新；False：创建</param>
        public static void Update(this ConcurrentDictionary<string, ComponentBody> dictionary, List<ComponentBody> list, DateTime? time = null, bool isModify = true)
        {
            list.ForEach(item =>
            {
                // 组件存在时
                if (dictionary.ContainsKey($"{item.Component}"))
                {
                    // 删除的场合
                    if (item.IsRemoved)
                    {
                        // 删除组件
                        _ = dictionary.TryRemove($"{item.Component}", out _);
                    }
                    else
                    {
                        // 更新组件
                        dictionary[$"{item.Component}"].Update(item, 0, null, time);
                    }
                }
                // 组件不存在时
                else
                {
                    if (!isModify)
                    {
                        // 附加组件时间
                        time = time ?? DateTime.Now;
                        item.AttachTime(time!.Value, isModify);
                    }

                    // 追加组件
                    _ = dictionary.TryAdd($"{item.Component}", item);
                }
            });
        }

        /// <summary>
        /// 更新组件
        /// </summary>
        /// <param name="target">目标组件</param>
        /// <param name="source">源组件</param>
        /// <param name="time">变更时间</param>
        /// <param name="isUpdateSetting">是否更新配置</param>
        public static void Update(this ComponentBody target, ComponentBody source, int line, string? workunit, DateTime? time = null, bool isUpdateSetting = true)
        {
            ComponentBody backup = target.Clone<ComponentBody>();

            // 变更时间
            if (target.Update(source as IComponent))
            {
                target.ModifyDateTime = time;
            }

            if (isUpdateSetting && source.DictComponentSetting.Any())
            {
                // 更新组件配置
                target.DictComponentSetting.Update(source.ComponentSettings, time);
            }

            try
            {
                if (line > 0)
                {
                    // 获取组件
                    Component component = FindComponent<Component>(line, workunit, target.Component!);

                    // 作业单元组件
                    if (component.WorkUnit != null)
                    {
                        // 清除作业单元组件
                        component.Dispose();

                        // 查找组件类型
                        Type? type = component.Line?.Assemblies?.GetExportedType(component.Body!.Reference!);

                        if (type != null)
                        {
                            // 从作业单元中删除组件
                            _ = component.WorkUnit.Component.TryRemove(target.Component!, out _);

                            // 实例化组件
                            Component? item = Activator.CreateInstance(type, target, component.Line, component.WorkUnit, Log) as Component;

                            if (item == null)
                            {
                                throw new Exception($"实例化组件失败: {target.Reference}");
                            }
                        }
                        else
                        {
                            throw new Exception($"未找到该组件: {target.Reference}");
                        }
                    }
                }
            }
            catch
            {
                target = backup;
                throw;
            }
        }

        /// <summary>
        /// 更新作业单元配置
        /// </summary>
        /// <param name="dictionary">作业单元配置集</param>
        /// <param name="list">作业单元列表</param>
        /// <param name="time">变更时间</param>
        /// <param name="isModify">True：更新；False：创建</param>
        public static void Update(this ConcurrentDictionary<string, WorkUnitSettingBody> dictionary, List<WorkUnitSettingBody> list, DateTime? time = null, bool isModify = true)
        {
            list.ForEach(item =>
            {
                // 作业单元配置存在时
                if (dictionary.ContainsKey($"{item.Key}"))
                {
                    // 删除的场合
                    if (item.IsRemoved)
                    {
                        // 删除作业单元配置
                        _ = dictionary.TryRemove($"{item.Key}", out _);
                    }
                    else
                    {
                        // 更新作业单元配置
                        dictionary[$"{item.Key}"].Update(item, time);
                    }
                }
                // 作业单元配置不存在时
                else
                {
                    if (!isModify)
                    {
                        // 附加作业单元时间
                        time = time ?? DateTime.Now;
                        item.AttachTime(time!.Value, isModify);
                    }

                    // 追加作业单元配置
                    _ = dictionary.TryAdd($"{item.Key}", item);
                }
            });
        }

        /// <summary>
        /// 更新作业单元配置
        /// </summary>
        /// <param name="target">目标作业单元配置</param>
        /// <param name="source">源作业单元配置</param>
        /// <param name="time">变更时间</param>
        public static void Update(this WorkUnitSettingBody target, WorkUnitSettingBody source, DateTime? time = null)
        {
            // 变更时间
            if ((target as IWorkUnitSetting).Update(source))
            {
                target.ModifyDateTime = time;
            }
        }

        /// <summary>
        /// 更新组件配置
        /// </summary>
        /// <param name="dictionary">组件配置集</param>
        /// <param name="list">组件列表</param>
        /// <param name="time">变更时间</param>
        /// <param name="isModify">True：更新；False：创建</param>
        public static void Update(this ConcurrentDictionary<string, ComponentSettingBody> dictionary, List<ComponentSettingBody> list, DateTime? time = null, bool isModify = true)
        {
            list.ForEach(item =>
            {
                // 组件配置存在时
                if (dictionary.ContainsKey($"{item.Key}"))
                {
                    // 删除的场合
                    if (item.IsRemoved)
                    {
                        // 删除组件配置
                        _ = dictionary.TryRemove($"{item.Key}", out _);
                    }
                    else
                    {
                        // 更新组件配置
                        dictionary[$"{item.Key}"].Update(item, time);
                    }
                }
                // 组件配置不存在时
                else
                {
                    if (!isModify)
                    {
                        // 附加组件时间
                        time = time ?? DateTime.Now;
                        item.AttachTime(time!.Value, isModify);
                    }

                    // 追加组件配置
                    _ = dictionary.TryAdd($"{item.Key}", item);
                }
            });
        }

        /// <summary>
        /// 更新组件配置
        /// </summary>
        /// <param name="target">目标组件配置</param>
        /// <param name="source">源组件配置</param>
        /// <param name="time">变更时间</param>
        public static void Update(this ComponentSettingBody target, ComponentSettingBody source, DateTime? time = null)
        {
            // 变更时间
            if ((target as IComponentSetting).Update(source))
            {
                target.ModifyDateTime = time;
            }
        }

        /// <summary>
        /// 附加产线时间
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="time">时间</param>
        /// <param name="isModify">True：更新；False：创建</param>
        public static void AttachTime(this ProductLineBody line, DateTime time, bool isModify = true)
        {
            if (isModify)
            {
                // 更新时间
                line.ModifyDateTime = time;
            }
            else
            {
                // 创建时间
                line.CreateDateTime = time;
            }

            // 附加公共组件时间
            line.DictComponent.AttachTime(time, isModify);

            // 附加作业单元时间
            line.DictWorkUnit.AttachTime(time, isModify);
        }

        /// <summary>
        /// 附加作业单元时间
        /// </summary>
        /// <param name="body">作业单元</param>
        /// <param name="time">时间</param>
        /// <param name="isModify">True：更新；False：创建</param>
        public static void AttachTime(this WorkUnitBody body, DateTime time, bool isModify = true)
        {
            if (isModify)
            {
                // 更新时间
                body.ModifyDateTime = time;
            }
            else
            {
                if (body.CreateDateTime is null)
                {
                    // 创建时间
                    body.CreateDateTime = time;
                }
            }

            // 附加作业单元配置时间
            body.DictWorkUnitSetting.AttachTime(time, isModify);
        }

        /// <summary>
        /// 附加组件时间
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="time">时间</param>
        /// <param name="isModify">True：更新；False：创建</param>
        public static void AttachTime(this ComponentBody body, DateTime time, bool isModify = true)
        {
            if (isModify)
            {
                // 更新时间
                body.ModifyDateTime = time;
            }
            else
            {
                if (body.CreateDateTime is null)
                {
                    // 创建时间
                    body.CreateDateTime = time;
                }
            }

            // 附加组件配置时间
            body.DictComponentSetting.AttachTime(time, isModify);
        }

        /// <summary>
        /// 附加作业单元配置时间
        /// </summary>
        /// <param name="body">作业单元配置</param>
        /// <param name="time">时间</param>
        /// <param name="isModify">True：更新；False：创建</param>
        public static void AttachTime(this WorkUnitSettingBody body, DateTime time, bool isModify = true)
        {
            if (isModify)
            {
                // 更新时间
                body.ModifyDateTime = time;
            }
            else
            {
                if (body.CreateDateTime is null)
                {
                    // 创建时间
                    body.CreateDateTime = time;
                }
            }
        }

        /// <summary>
        /// 附加组件配置时间
        /// </summary>
        /// <param name="body">组件配置</param>
        /// <param name="time">时间</param>
        /// <param name="isModify">True：更新；False：创建</param>
        public static void AttachTime(this ComponentSettingBody body, DateTime time, bool isModify = true)
        {
            if (isModify)
            {
                // 更新时间
                body.ModifyDateTime = time;
            }
            else
            {
                if (body.CreateDateTime is null)
                {
                    // 创建时间
                    body.CreateDateTime = time;
                }
            }
        }

        /// <summary>
        /// 附加作业单元时间
        /// </summary>
        /// <param name="dictionary">作业单元</param>
        /// <param name="time">时间</param>
        /// <param name="isModify">True：更新；False：创建</param>
        public static void AttachTime(this ConcurrentDictionary<string, WorkUnitBody> dictionary, DateTime time, bool isModify = true)
        {
            foreach (WorkUnitBody item in dictionary.Values)
            {
                // 附加作业单元时间
                item.AttachTime(time, isModify);
            }
        }

        /// <summary>
        /// 附加组件时间
        /// </summary>
        /// <param name="dictionary">组件</param>
        /// <param name="time">时间</param>
        /// <param name="isModify">True：更新；False：创建</param>
        public static void AttachTime(this ConcurrentDictionary<string, ComponentBody> dictionary, DateTime time, bool isModify = true)
        {
            foreach (ComponentBody item in dictionary.Values)
            {
                // 附加组件时间
                item.AttachTime(time, isModify);
            }
        }

        /// <summary>
        /// 附加作业单元配置时间
        /// </summary>
        /// <param name="dictionary">作业单元配置</param>
        /// <param name="time">时间</param>
        /// <param name="isModify">True：更新；False：创建</param>
        public static void AttachTime(this ConcurrentDictionary<string, WorkUnitSettingBody> dictionary, DateTime time, bool isModify = true)
        {
            foreach (WorkUnitSettingBody item in dictionary.Values)
            {
                // 附加作业单元配置时间
                item.AttachTime(time, isModify);
            }
        }

        /// <summary>
        /// 附加组件配置时间
        /// </summary>
        /// <param name="dictionary">组件配置</param>
        /// <param name="time">时间</param>
        /// <param name="isModify">True：更新；False：创建</param>
        public static void AttachTime(this ConcurrentDictionary<string, ComponentSettingBody> dictionary, DateTime time, bool isModify = true)
        {
            foreach (ComponentSettingBody item in dictionary.Values)
            {
                // 附加组件配置时间
                item.AttachTime(time, isModify);
            }
        }

        /// <summary>
        /// 查找产线作业单元相关
        /// </summary>
        /// <typeparam name="T">泛型</typeparam>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="key">作业单元配置项目</param>
        /// <exception cref="Exception">异常</exception>
        /// <returns>结果</returns>
        public static T Find<T>(int line, string? workunit = null, string? key = null) where T : new()
        {
            object? result = null;
            StringBuilder path = new StringBuilder($"产线 {line}");

            // 检查产线是否存在
            if (line > 0 && ProductLines.ContainsKey(line))
            {
                // 获取产线
                ProductLine productLine = ProductLines.Find(line);

                // 产线的场合
                if (typeof(T) == typeof(ProductLine))
                {
                    result = productLine;
                }
                // 产线结构体的场合
                else if (typeof(T) == typeof(ProductLineBody))
                {
                    result = productLine.Body;
                }
                // 检查是否指定作业单元
                if (!string.IsNullOrEmpty(workunit))
                {
                    // 获取作业单元
                    WorkUnit? workUnit = productLine.GetWorkUnit(workunit);
                    path.Append($"/作业单元 {workunit}");

                    if (workUnit != null)
                    {
                        // 作业单元的场合
                        if (typeof(T) == typeof(WorkUnit))
                        {
                            result = workUnit;
                        }
                        // 作业单元结构体的场合
                        else if (typeof(T) == typeof(WorkUnitBody))
                        {
                            result = workUnit.Body;
                        }
                        // 检查是否指定作业单元配置
                        else if (!string.IsNullOrEmpty(key))
                        {
                            // 获取作业单元配置
                            WorkUnitSetting? workUnitSetting = workUnit.GetWorkUnitSetting(key, false);
                            path.Append($"/配置 {key}");

                            if (workUnitSetting != null)
                            {
                                // 作业单元配置的场合
                                if (typeof(T) == typeof(WorkUnitSetting))
                                {
                                    result = workUnitSetting;
                                }
                                // 作业单元配置结构体的场合
                                else if (typeof(T) == typeof(WorkUnitSettingBody))
                                {
                                    result = workUnitSetting.Body;
                                }
                                else
                                {
                                    throw new Exception($"类型指定错误");
                                }
                            }
                        }
                        else
                        {
                            throw new Exception($"未指定作业单元配置");
                        }
                    }
                    else
                    {
                        throw new Exception($"{path.ToString()} 不存在");
                    }
                }
            }

            if (result == null)
            {
                throw new Exception($"{path} 不存在");
            }

            return (T)result;
        }

        /// <summary>
        /// 查找组件相关
        /// </summary>
        /// <typeparam name="T">泛型</typeparam>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="component">组件</param>
        /// <param name="key">组件配置项目</param>
        /// <exception cref="Exception">异常</exception>
        /// <returns>结果</returns>
        public static T FindComponent<T>(int line, string? workunit, string component, string? key = null)
        {
            object? result = null;
            string path = $"产线 {line}";

            // 获取产线
            ProductLine productLine = ProductLines.Find(line);

            // 未指定作业单元时为公共组件
            if (string.IsNullOrEmpty(workunit))
            {
                path += $"/公共组件 {component}";

                // 获取公共组件
                Component? publicComponent = productLine.GetComponent(component);

                if (publicComponent == null)
                {
                    throw new Exception($"{path} 不存在");
                }

                // 公共组件的场合
                if (typeof(T) == typeof(Component))
                {
                    result = publicComponent;
                }
                else if (typeof(T) == typeof(ComponentBody))
                {
                    result = publicComponent.Body;
                }
                // 公共组件配置的场合
                else if (typeof(T) == typeof(ComponentSetting) || typeof(T) == typeof(ComponentSettingBody))
                {
                    if (string.IsNullOrEmpty(key))
                    {
                        throw new Exception($"未指定组件配置");
                    }

                    path += $"/公共组件配置 {key}";

                    // 获取公共组件配置
                    ComponentSetting? publicComponentSetting = publicComponent.GetComponentSetting(key, false);

                    if (publicComponentSetting == null)
                    {
                        throw new Exception($"{path} 不存在");
                    }

                    result = typeof(T) == typeof(ComponentSetting) ? publicComponentSetting : publicComponentSetting.Body;
                }
                else
                {
                    throw new Exception($"类型指定有误");
                }
            }
            else
            {
                path += $"/作业单元 {workunit}";

                // 获取作业单元
                WorkUnit? workUnit = productLine.GetWorkUnit(workunit);

                if (workUnit == null)
                {
                    throw new Exception($"{path} 不存在");
                }

                path += $"/组件 {component}";

                // 获取组件
                Component? workunitComponent = workUnit.GetComponent(component);

                if (workunitComponent == null)
                {
                    throw new Exception($"{path} 不存在");
                }

                // 作业单元组件的场合
                if (typeof(T) == typeof(Component))
                {
                    result = workunitComponent;
                }
                else if (typeof(T) == typeof(ComponentBody))
                {
                    result = workunitComponent.Body;
                }
                // 作业单元组件配置的场合
                else if (typeof(T) == typeof(ComponentSetting) || typeof(T) == typeof(ComponentSettingBody))
                {
                    if (string.IsNullOrEmpty(key))
                    {
                        throw new Exception($"未指定组件配置");
                    }

                    path += $"/配置 {key}";

                    // 获取组件配置
                    ComponentSetting? componentSetting = workunitComponent.GetComponentSetting(key, false);

                    if (componentSetting == null)
                    {
                        throw new Exception($"{path} 不存在");
                    }

                    result = typeof(T) == typeof(ComponentSetting) ? componentSetting : componentSetting.Body;
                }
                else
                {
                    throw new Exception($"类型指定有误");
                }
            }

            if (result == null)
            {
                throw new Exception($"{path} 不存在");
            }

            return (T)result;
        }

        /// <summary>
        /// 删除作业单元
        /// </summary>
        /// <param name="productLine">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <returns>是否成功</returns>
        public static bool Remove(this ProductLine productLine, WorkUnit workunit)
        {
            bool result = false;

            if (productLine.Body != null && workunit.Body != null)
            {
                // 删除作业单元
                if (((ProductLineBody)productLine.Body).DictWorkUnit.Remove(workunit.Body.WorkUnit!, out WorkUnitBody? workUnitBody))
                {
                    if (productLine.WorkUnit.Remove(workUnitBody.WorkUnit!, out _))
                    {
                        // 删除公共组件关联作业单元
                        foreach (Component component in productLine.Component.Values)
                        {
                            component.WorkUnits.Remove(workUnitBody.WorkUnit!, out _);
                        }

                        // 清除作业单元
                        workunit.Dispose();

                        result = true;
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 删除公共组件
        /// </summary>
        /// <param name="productLine">产线</param>
        /// <param name="component">组件</param>
        /// <returns>是否成功</returns>
        public static bool Remove(this ProductLine productLine, Component component)
        {
            bool result = false;

            if (productLine.Body != null && component.Body != null)
            {
                // 删除公共组件
                if (((ProductLineBody)productLine.Body).DictComponent.Remove(component.Body.Component!, out ComponentBody? componentBody))
                {
                    if (productLine.Component.Remove(componentBody.Component!, out _))
                    {
                        // 删除关联作业单元组件
                        foreach (WorkUnit workUnit in component.WorkUnits.Values)
                        {
                            if (workUnit.Body != null && component.Body != null)
                            {
                                // 删除作业单元中的组件
                                _ = ((WorkUnitBody)workUnit.Body).DictComponent.TryRemove(component.Body.Component!, out _);
                                _ = workUnit.Component.TryRemove(component.Body.Component!, out _);
                            }
                        }

                        // 清除组件
                        component.Dispose();

                        result = true;
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 删除作业单元组件
        /// </summary>
        /// <param name="workunit">作业单元</param>
        /// <param name="component">组件</param>
        /// <returns>是否成功</returns>
        public static bool Remove(this WorkUnit workunit, Component component)
        {
            bool result = false;

            if (workunit.Body != null && component.Body != null)
            {
                // 删除作业单元中的组件
                if (((WorkUnitBody)workunit.Body).DictComponent.TryRemove(component.Body.Component!, out ComponentBody? componentBody))
                {
                    if (workunit.Component.Remove(componentBody.Component!, out _))
                    {
                        // 清除作业单元组件
                        if (component.WorkUnit != null)
                        {
                            component.Dispose();
                        }
                    }
                    // 公共组件
                    else
                    {
                        // 删除关联作业单元
                        component.WorkUnits.Remove(workunit.Body.WorkUnit!, out _);
                    }

                    result = true;
                }
            }

            return result;
        }

        /// <summary>
        /// 删除作业单元配置
        /// </summary>
        /// <param name="workunit">作业单元</param>
        /// <param name="workunitSetting">配置</param>
        /// <returns>是否成功</returns>
        public static bool Remove(this WorkUnit workunit, WorkUnitSetting workunitSetting)
        {
            bool result = false;

            if (workunit.Body != null && workunitSetting.Body != null)
            {
                result = ((WorkUnitBody)workunit.Body).DictWorkUnitSetting.TryRemove(workunitSetting.Body.Key!, out _);
            }

            return result;
        }

        /// <summary>
        /// 删除组件配置
        /// </summary>
        /// <param name="component">组件</param>
        /// <param name="body">配置</param>
        /// <returns>是否成功</returns>
        public static bool Remove(this Component component, ComponentSetting componentSetting)
        {
            bool result = false;

            if (component.Body != null && componentSetting.Body != null)
            {
                result = ((ComponentBody)component.Body).DictComponentSetting.TryRemove(componentSetting.Body.Key!, out _);
            }

            return result;
        }

        /// <summary>
        /// 委托发送消息事件
        /// </summary>
        /// <param name="sender">来源作业单元</param>
        /// <param name="line">目标产线</param>
        /// <param name="workunit">目标作业单元</param>
        /// <param name="message">消息</param>
        public static void SendMessage(WorkUnit? sender, int line, string workunit, object message)
        {
            WorkUnit workUnit = Find<WorkUnit>(line, workunit);

            // 活动作业单元
            if (workUnit.Line != null &&
                workUnit.Line.Body != null &&
                workUnit.Body != null &&
                workUnit.Body.WorkUnit != null &&
                workUnit.IsActived && workUnit is IMessage)
            {
                Task.Run(() =>
                {
                    try
                    {
                        // 接收消息
                        ((IMessage)workUnit).Receive(sender, message);
                    }
                    catch (Exception ex)
                    {
                        workUnit.Log?.Error(ex.ToMessage());
                        workUnit.State = "异常";

                        // 异常发给产线
                        if (workUnit.Line != null)
                        {
                            workUnit.Line.State = workUnit.State;
                        }
                    }
                });
            }
        }

        /// <summary>
        /// 显示异常信息
        /// </summary>
        /// <param name="ex">异常</param>
        /// <returns>异常信息</returns>
        public static string ToMessage(this Exception ex)
        {
            string message = ex.Message;

            if (ex.InnerException != null)
            {
                message = ex.InnerException.ToMessage();
            }

            return message;
        }
    }
}
