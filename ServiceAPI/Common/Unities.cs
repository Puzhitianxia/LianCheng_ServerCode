using Newtonsoft.Json;
using SqlSugar;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ServiceAPI.Common
{
    public static class Unities
    {
        /// <summary>
        /// appsettings.json
        /// </summary>
        public static IConfiguration? Configuration;

        /// <summary>
        /// 数据库连接池
        /// </summary>
        private static List<(string, SqlSugarClient)> dbPool = new List<(string, SqlSugarClient)>();

        /// <summary>
        /// 程序集
        /// </summary>
        private static AssemblyLoadContext alc { get; set; } = new AssemblyLoadContext($"{AppDomain.CurrentDomain.FriendlyName}", true);
        public static ConcurrentDictionary<string, Assembly> Assemblies { get; set; } = new ConcurrentDictionary<string, Assembly> { };
        private static ConcurrentDictionary<string, object> assemblyLock { get; set; } = new ConcurrentDictionary<string, object> { };

        /// <summary>
        /// MySql存储时的最大值
        /// </summary>
        private static readonly float _RealMaxValue = 3.4028233E+38f;

        /// <summary>
        /// 配置文件路径
        /// </summary>
        public static string Cwd { get; set; } = AppDomain.CurrentDomain.BaseDirectory;

        /// <summary>
        /// 表缓存 <Terminal, <Schema, Record>>
        /// </summary>
        public static ConcurrentDictionary<string, ConcurrentDictionary<string, List<object>>> EntityCache { get; set; } = new ConcurrentDictionary<string, ConcurrentDictionary<string, List<object>>>();
        public static ConcurrentDictionary<string, ConcurrentDictionary<string, List<object>>> EntityRecordCache { get; set; } = new ConcurrentDictionary<string, ConcurrentDictionary<string, List<object>>>();

        /// <summary>
        /// 线程锁
        /// </summary>
        private static object lockBuffer = new();
        private static object lockDB = new();

        /// <summary>
        /// 是否被初始化
        /// </summary>
        public static bool IsInitialize = false;
        public static object lockInitialize = new object();

        /// <summary>
        /// 设置数据库连接
        /// </summary>
        /// <param name="name">名称</param>
        /// <param name="connection">连接字符串</param>
        public static void SetDb(string name, string connection)
        {
            string[] key = name.Split(':');
            string type = key.Length > 1 ? key[1] : name;
            name = key[0];

            SqlSugarClient db = new SqlSugarClient(new ConnectionConfig()
            {
                ConnectionString = connection,
                DbType = (DbType)Enum.Parse(typeof(DbType), type),
                IsAutoCloseConnection = true,
                MoreSettings = new ConnMoreSettings()
                {
                    PgSqlIsAutoToLower = false,
                    PgSqlIsAutoToLowerCodeFirst = false,
                }
            },
            db =>
            {
                db.Aop.OnError = (er) =>
                {
                    //SugarParameter[] P = (SugarParameter[])er.Parametres;
                    //var Sqlstring = UtilMethods.GetSqlString(DbType.QuestDB, er.Sql, P, false);
                    //Console.WriteLine(er.Sql);
                };
                db.Aop.OnLogExecuting = (sql, pars) =>
                {
                    //Console.WriteLine(sql);
                };
                db.Aop.OnExecutingChangeSql = (sql, pars) =>
                {
                    //if (db.CurrentConnectionConfig.DbType == DbType.MySql)
                    //{
                    //    // Schema 加`{Schema}`
                    //    string pattern = @"(?i)(FROM)\s+(\w+)";
                    //    Regex regex = new Regex(pattern);
                    //    Match match = regex.Match(sql);
                    //    if (match.Success)
                    //    {
                    //        string tableName = match.Groups[1].Value;
                    //        sql = Regex.Replace(sql, pattern, m =>
                    //        {
                    //            return $"{m.Groups[1].Value} `{m.Groups[2].Value}`";
                    //        });
                    //    }
                    //}

                    return new KeyValuePair<string, SugarParameter[]>(sql, pars);
                };
            });


            int index = dbPool.FindIndex(x => x.Item1 == name);
            // 新建
            if (index < 0)
            {
                dbPool.Add((name, db));
            }
            // 更新
            else
            {
                dbPool[index] = (name, db);
            }
        }

        /// <summary>
        /// 获取数据库连接
        /// </summary>
        /// <param name="name">名称</param>
        /// <returns>SqlSugarClient</returns>
        public static SqlSugarClient GetDb(string? name = null)
        {
            return (string.IsNullOrEmpty(name) ? dbPool.FirstOrDefault().Item2 : dbPool.FirstOrDefault(x => x.Item1 == name).Item2).CopyNew();
        }

        /// <summary>
        /// 获取DB连接信息
        /// </summary>
        /// <param name="type">名称</param>
        /// <returns>DB连接信息</returns>
        public static List<object> GetDbConnection(string? name = null)
        {
            List<object> result = new List<object>();

            // 全部
            if (string.IsNullOrEmpty(name))
            {
                foreach ((string, SqlSugarClient) connection in dbPool)
                {
                    result.Add(new
                    {
                        Name = connection.Item1,
                        DBType = connection.Item2.CurrentConnectionConfig.DbType.ToString(),
                        connection.Item2.CurrentConnectionConfig.ConnectionString
                    });
                }
            }
            // 根据名称获取
            else
            {
                (string, SqlSugarClient) connection = dbPool.FirstOrDefault(x => x.Item1 == name);
                result.Add(new
                {
                    Name = name,
                    DBType = connection.Item2.CurrentConnectionConfig.DbType.ToString(),
                    connection.Item2.CurrentConnectionConfig.ConnectionString
                });
            }

            return result;
        }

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
            logger.LogTrace(message: $"{GetMethod(true)} 结束");
        }

        /// <summary>
        /// 结束轨迹日志
        /// </summary>
        /// <param name="logger">日志</param>
        public static void EndTrace(this ILogger logger)
        {
            logger.LogTrace(message: $"{GetMethod(true)} 结束");
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <typeparam name="T">泛型</typeparam>
        /// <param name="obj">对象</param>
        /// <returns>变换对象</returns>
        public static T? ConvertTo<T>(this object obj)
        {
            return JsonConvert.DeserializeObject<T>(obj.ConvertJosn());
        }

        /// <summary>
        /// 将对象转换为Josn字符串
        /// </summary>
        /// <param name="obj">变换对象</param>
        /// <param name="indented">是否缩排表示</param>
        /// <returns>Josn文字</returns>
        public static string ConvertJosn(this object obj, bool indented = false)
        {
            return System.Text.Json.JsonSerializer.Serialize(obj, new JsonSerializerOptions { WriteIndented = indented }).UnescapeUnicode();
        }

        /// <summary>
        /// 将Unicode序列解码为字符串
        /// </summary>
        /// <param name="str">Unicode序列</param>
        /// <returns>解码文字</returns>
        public static string UnescapeUnicode(this string str)
        {
            return Regex.Unescape(str);
        }

        /// <summary>
        /// 读取Json文件
        /// </summary>
        /// <typeparam name="T">反回类型</typeparam>
        /// <param name="path">路径</param>
        /// <returns>文件内容</returns>
        public static T? ReadJson<T>(string path) where T : new()
        {
            string? json = ReadJson(path);
            return json is null ? new T() : JsonConvert.DeserializeObject<T>(json);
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
        /// 项目设定
        /// </summary>
        /// <param name="property">项目属性</param>
        /// <param name="entity">表</param>
        /// <param name="value">设定值</param>
        /// <param name="ignoreKey">是否忽略主键</param>
        public static bool SetValue(this PropertyInfo property, object entity, object value, bool ignoreKey = true)
        {
            // 忽略主键
            if (ignoreKey && (property.Name.ToLower() == "time" || property.Name.ToLower() == "terminal"))
            {
                return false;
            }

            try
            {
                // Boolean
                if (property.PropertyType == typeof(bool))
                {
                    property.SetValue(entity, $"{value}" == "1");
                }
                // Int
                else if (property.PropertyType == typeof(short))
                {
                    short conver = Convert.ToInt16(value);
                    property.SetValue(entity, conver);
                }
                // Int、Word (QuestDB)
                else if (property.PropertyType == typeof(int))
                {
                    int conver = Convert.ToInt32(value);
                    property.SetValue(entity, conver);
                }
                // Word
                else if (property.PropertyType == typeof(ushort))
                {
                    ushort conver = Convert.ToUInt16(value);
                    property.SetValue(entity, conver);
                }
                // Real
                else if (property.PropertyType == typeof(float))
                {
                    float conver = Convert.ToSingle(value);

                    // 解决Real精度问题
                    if (conver > _RealMaxValue)
                    {
                        conver = _RealMaxValue;
                    }
                    property.SetValue(entity, conver);
                }
                else
                {
                    throw new Exception("类型有误！");
                }
            }
            catch (FormatException ex)
            {
                throw new FormatException($"{property.Name}: {ex.Message}", ex);
            }

            return true;
        }

        /// <summary>
        /// SQL文检索
        /// </summary>
        /// <param name="sql">SQL</param>
        /// <param name="db">数据库名</param>
        /// <returns>结果</returns>
        public static List<object> Fetch(string[] sql, string? db = null)
        {
            List<object> records = new List<object>();
            SqlSugarClient client = GetDb(db);
            records = client.Ado.SqlQuery<dynamic>(string.Join("\r\n", sql));
            return records;
        }

        /// <summary>
        /// SQL文检索(一条记录)
        /// </summary>
        /// <param name="sql">SQL</param>
        /// <param name="db">数据库名</param>
        /// <returns>结果</returns>
        public static dynamic First(string[] sql, string? db = null)
        {
            SqlSugarClient client = GetDb(db);
            return client.Ado.SqlQuerySingle<dynamic>(string.Join("\r\n", sql));
        }

        /// <summary>
        /// 分页检索
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="page">页数</param>
        /// <param name="size">每页记录数</param>
        /// <param name="total">总件数</param>
        /// <param name="db">数据库名</param>
        /// <returns>结果</returns>
        public static List<object> GetPage(string entity, string? where, string? orderby, int page, int size, ref int total, string? db = null)
        {
            List<object> records = new List<object>();
            SqlSugarClient client = GetDb(db);
            ISugarQueryable<dynamic> queryable = client.Queryable<dynamic>().AS(entity).Where(where);

            // 排序
            if (!string.IsNullOrEmpty(orderby))
            {
                queryable = queryable.OrderBy(orderby);
            }

            records = queryable.ToPageList(page, size, ref total);
            return records;
        }

        /// <summary>
        /// GET请求
        /// </summary>
        /// <param name="url">URL</param>
        /// <returns>结果</returns>
        public static string? Request(string url)
        {
            string? result = null;

            using (HttpClient client = new HttpClient())
            {
                // GET请求
                using (HttpResponseMessage response = client.GetAsync(url).Result)
                {
                    // 判断请求结果
                    if (response.StatusCode == HttpStatusCode.OK)
                    {
                        // 解析返回结果
                        result = response.Content.ReadAsStringAsync().Result;
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// WORD类型转换为String类型
        /// </summary>
        /// <typeparam name="T">泛型</typeparam>
        /// <param name="sender">对象</param>
        /// <param name="field">项目</param>
        /// <param name="offset">偏移量</param>
        /// <param name="count">字符个数</param>
        /// <param name="isByte">是否按Byte转换</param>
        /// <returns>变换值</returns>
        public static string ConvertWord<T>(object sender, string field, int offset, int count, bool isByte = false)
        {
            Type type = typeof(T);
            char[] array = new char[isByte ? count * 2 : count];

            for (int idx = 0; idx < count + offset; idx++)
            {
                PropertyInfo? propertyInfo = type.GetProperty($"{field}_{idx}");
                object? value = propertyInfo?.GetValue(sender);
                if (value != null)
                {
                    if (!isByte)
                    {
                        array[idx] = Convert.ToChar(value);
                    }
                    else
                    {
                        byte[] bytes = BitConverter.GetBytes((ushort)value);
                        array[idx * 2] = Convert.ToChar(bytes[1]);
                        array[idx * 2 + 1] = Convert.ToChar(bytes[0]);
                    }
                }
            }

            return string.Join("", array).TrimEnd('\0');
        }

        /// <summary>
        /// WORD类型转换为String类型
        /// </summary>
        /// <param name="value">WORD类型值</param>
        /// <param name="isByte">是否按Byte转换</param>
        /// <returns>变换值</returns>
        public static string ConvertWord(object value, bool isByte = false)
        {
            byte[] bytes = BitConverter.GetBytes((ushort)value);
            return (!isByte ? $"{Convert.ToChar(value)}" : $"{Convert.ToChar(bytes[1])}{Convert.ToChar(bytes[0])}").TrimEnd('\0');
        }

        /// <summary>
        /// 转换忽略项目只输出值
        /// </summary>
        /// <param name="obj">对象</param>
        /// <param name="separator">项目分隔符</param>
        /// <param name="isBoolToBit">Bool是否用1表示True、0表示False</param>
        /// <param name="isSkip">是否忽略DBbase</param>
        /// <returns>值</returns>
        public static string ConvertToValues(this object obj, string separator = ",", bool isBoolToBit = true, bool isSkip = true)
        {
            List<string> list = new();
            List<string> dbBase = new();

            PropertyInfo[] propertyInfo = obj.GetType().GetProperties();
            foreach (PropertyInfo property in propertyInfo)
            {
                string value = $"{property.GetValue(obj)}";

                // Boolean、True：1、False：0
                if (property.PropertyType == typeof(bool))
                {
                    list.Add(isBoolToBit ? (bool.Parse(value) ? "1" : "0") : $"{bool.Parse(value)}");
                }
                // String
                else if (property.PropertyType == typeof(string))
                {
                    list.Add($"'{value}'");
                }
                // DateTime
                else if (property.PropertyType == typeof(DateTime))
                {
                    DateTime time = (DateTime)property.GetValue(obj)!;
                    list.Add($"'{time:yyyy-MM-dd HH:mm:ss.ffffff}'");
                }
                else
                {
                    list.Add(value);
                }
            }

            return string.Join(separator, isSkip ? list : dbBase.Concat(list));
        }

        /// <summary>
        /// 转换列表
        /// </summary>
        /// <typeparam name="T">泛型</typeparam>
        /// <param name="list">列表</param>
        /// <returns>转换后列表</returns>
        public static List<T> ConvertList<T>(this List<object> list)
        {
            List<T> result = new List<T>();
            list.ForEach(item => { result.Add((T)item); });
            return result;
        }

        /// <summary>
        /// 加载程序集
        /// </summary>
        /// <param name="references">引用</param>
        public static void LoadAssembly(List<string> references)
        {
            foreach (string reference in references)
            {
                // 程序集
                Assembly assembly;
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @$"{reference}");

                // 判断PDB文件是否存在
                if (!File.Exists($"{path}.pdb"))
                {
                    assembly = alc.LoadFromAssemblyPath($"{path}.dll");
                }
                else
                {
                    byte[] dllBytes = File.ReadAllBytes($"{path}.dll");
                    byte[] pdbBytes = File.ReadAllBytes($"{path}.pdb");
                    assembly = alc.LoadFromStream(new MemoryStream(dllBytes), new MemoryStream(pdbBytes));
                }

                // 存在的场合
                if (assemblyLock.ContainsKey(reference))
                {
                    lock (assemblyLock[reference])
                    {
                        // 删除
                        Assemblies.Remove(reference, out _);

                        // 追加程序集
                        Assemblies.TryAdd(reference, assembly);
                    }
                }
                else
                {
                    // 追加程序集
                    Assemblies.TryAdd(reference, assembly);
                    // 追加程序集锁
                    assemblyLock.TryAdd(reference, new object());
                }
            }
        }

        /// <summary>
        /// 卸载程序集
        /// </summary>
        /// <param name="references">引用</param>
        public static void UnloadAssembly(List<string> references)
        {
            foreach (string reference in references)
            {
                // 存在的场合
                if (assemblyLock.ContainsKey(reference))
                {
                    lock (assemblyLock[reference])
                    {
                        // 删除
                        assemblyLock.Remove(reference, out _);
                    }
                }
            }
        }

        /// <summary>
        /// 获取程序集类型
        /// </summary>
        /// <param name="assemblies">程序集</param>
        /// <param name="reference">引用</param>
        /// <returns>(程序集, 类型)</returns>
        public static Type? GetExportedType(this ICollection<Assembly> assemblies, string reference)
        {
            Type? type = null;
            Assembly? assembly = null;

            foreach (Assembly item in assemblies)
            {
                // 获取类型
                type = item.ExportedTypes.Where(x => x.Name == reference).FirstOrDefault();

                // 存在的场合退出
                if (type != null)
                {
                    assembly = item;
                    break;
                }
            }

            return type;
        }
    }
}
