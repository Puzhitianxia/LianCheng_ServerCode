using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;

namespace CoreLibrary.Class
{
    public static class Export
    {
        /// <summary>
        /// 导出数据到Excel文件
        /// </summary>
        /// <param name="content"><工作表, 数据内容></param>
        /// <param name="colmuns">显示项目</param>
        /// <param name="ignore">忽略项目</param>
        /// <param name="showHeader">是否显示标题行</param>
        /// <param name="showRowIndex">是否显示行号</param>
        /// <returns>数据流</returns>
        public static byte[] ToExcel(Dictionary<string, object> content, string[]? colmuns = null, string[]? ignore = null, bool showHeader = true, bool showRowIndex = false)
        {
            // 返回内容
            using (MemoryStream memoryStream = new MemoryStream())
            {
                // 创建工作簿（非线性安全）
                using (IWorkbook workbook = new XSSFWorkbook())
                {
                    // 添加各工作表
                    foreach (KeyValuePair<string, object> item in content)
                    {
                        ISheet sheet = workbook.CreateSheet(item.Key);

                        if (item.Value is List<object> list)
                        {
                            int rowIndex = 0;
                            int colIndex = 0;

                            foreach (IDictionary<string, object> property in list)
                            {
                                IRow row;

                                // 标题行
                                if (showHeader && rowIndex < 1)
                                {
                                    // 添加行
                                    row = sheet.CreateRow(rowIndex++);

                                    foreach (string column in property.Keys)
                                    {
                                        // 显示项目
                                        if (colmuns != null && column.Any() && !colmuns.Contains(column))
                                        {
                                            continue;
                                        }
                                        // 忽略项目
                                        if (ignore != null && ignore.Contains(column))
                                        {
                                            continue;
                                        }

                                        row.CreateCell(colIndex++).SetCellValue(column);
                                    }
                                }

                                // 添加行
                                row = sheet.CreateRow(rowIndex++);
                                // 列号
                                colIndex = 0;

                                if (showRowIndex)
                                {
                                    row.CreateCell(colIndex++).SetCellValue($"{rowIndex + (showHeader ? 0 : 1)}");
                                }

                                foreach (string column in property.Keys)
                                {
                                    // 显示项目
                                    if (colmuns != null && column.Any() && !colmuns.Contains(column))
                                    {
                                        continue;
                                    }
                                    // 忽略项目
                                    if (ignore != null && ignore.Contains(column))
                                    {
                                        continue;
                                    }

                                    row.CreateCell(colIndex++).SetCellValue($"{property[column]}");
                                }
                            }
                        }
                    }

                    // 将工作簿写入内存流
                    workbook.Write(memoryStream);
                }

                return memoryStream.ToArray();
            }
        }
    }
}
