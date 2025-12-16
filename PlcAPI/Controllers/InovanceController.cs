using Microsoft.AspNetCore.Mvc;
using System.Collections.Concurrent;
using System.Text;

namespace PlcAPI.Controllers
{
    [ApiController]
    [Route("inovance")]
    public class InovanceController : ControllerBase
    {
        /// <summary>
        /// 日志
        /// </summary>
        private ILogger? log => Unities.Logger;

        /// <summary>
        /// 构造方法
        /// </summary>
        /// <param name="logger">日志</param>
        public InovanceController(ILogger<InovanceController> logger, IConfiguration configuration)
        {
            Unities.Logger = Unities.Logger ?? logger;
            Unities.Configuration = Unities.Configuration ?? configuration;
        }

        /// <summary>
        /// 初始化PLC(并发读取同一PLC设备时，一定要先进行初始化)
        /// </summary>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPut("Initial")]
        public IActionResult Initial([FromBody] List<PlcBody> body)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Body: {body.ConvertJosn()}");
            StringBuilder error = new StringBuilder();

            try
            {
                if (!Unities.IsSimulator)
                {
                    // 初始化PLC
                    Common.Inovance.Initial(body);
                }
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.ToString());
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常"
            });
        }

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="body">请求内容</param>
        /// <param name="isRecord">是否返回详细内容</param>
        /// <param name="isCompress">是否压缩记录</param>
        /// <param name="display">显示类型0: Char、1: Hex、2: Dec、3: String</param>
        /// <returns>结果</returns>
        [HttpPost("Read")]
        public IActionResult Read([FromBody] PlcBody[] body, bool isRecord = false, bool isCompress = false, int display = -1)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: ?isRecord={isRecord}&isCompress={isCompress} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            Dictionary<string, Dictionary<string, object>>? records = null;
            JsonResult result;

            try
            {
                // 读取 PLC
                List<byte[]> read = Common.Inovance.Read(body.ToList(), false);

                if (isRecord)
                {
                    records = Common.Inovance.ConvertToRecords(body, read, isCompress, display);
                }
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.ToString());
            }

            if (isRecord)
            {
                result = new JsonResult(new
                {
                    // 200: 正常  500：异常
                    StatusCode = error.Length > 0 ? 500 : 200,
                    Message = error.Length > 0 ? error.ToString() : "正常",
                    Record = records
                });
            }
            else
            {
                result = new JsonResult(new
                {
                    // 200: 正常  500：异常
                    StatusCode = error.Length > 0 ? 500 : 200,
                    Message = error.Length > 0 ? error.ToString() : "正常"
                });
            }

            // 结束
            log?.EndTrace();

            // 结束时间
            DateTime end = DateTime.Now;

            return result;
        }

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPost("Write")]
        public IActionResult Write([FromBody] List<WriteBody> body)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();

            try
            {
                // 写入 PLC
                Common.Inovance.Write(body);
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.ToString());
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常"
            });
        }

        /// <summary>
        /// 获取PLC缓存内容
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="db">DB块</param>
        /// <returns>结果</returns>
        [HttpGet("Get/{terminal}")]
        public IActionResult Get(string terminal, int? db)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: ?terminal={terminal}&db={db}");

            ConcurrentDictionary<int, object>? terminalEntity = null;
            object? moduleEntity = null;

            // 判断设备是否存在
            if (Common.Inovance.EntityBuffer.ContainsKey(terminal))
            {
                terminalEntity = Common.Inovance.EntityBuffer[terminal];

                // 指定DB块时
                if (db != null)
                {
                    // 判断DB块是否存在
                    if (terminalEntity.ContainsKey(db ?? 0))
                    {
                        moduleEntity = terminalEntity[db ?? 0];
                    }
                }
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(db == null ? terminalEntity : moduleEntity);
        }
    }
}