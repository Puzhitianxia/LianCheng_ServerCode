using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library.Linton.Server.Models
{
    /// <summary>
    /// 接口请求实体带分页
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class PagedRequest<T> : PageInfo
    {
        public T? Request { get; set; }
    }
}
