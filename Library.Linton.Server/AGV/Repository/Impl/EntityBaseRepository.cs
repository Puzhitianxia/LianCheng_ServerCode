/*************************************************************************************
 * 文 件 名:EntityBaseService
 * 描    述:有实体基类
 * 创 建 者:clark.yang
 * 创建时间:2024.12.3
*************************************************************************************/
using CoreLibrary.Class;
using CoreLibrary.Interface;
using Library.Linton.Server.AGV.Repository.Interface;
using Library.Linton.Server.Models;
using Newtonsoft.Json;
using System.Reflection;

namespace Library.Linton.Server.AGV.Repository.Impl
{
    /// <summary>
    /// 有实体基类
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class EntityBaseRepository<T>: IEntityBaseRepository<T> where T : class,new()
    {
        public string orderby { get; set; } = string.Empty;
        /// <summary>
        /// 数据库组件
        /// </summary>
        public IDbComponent _component;
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="settings"></param>
        public EntityBaseRepository(IDbComponent component)
        {
            this._component = component;
        }


        public EntityBaseRepository()
        {

        }

        
        /// <summary>
        /// 添加
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        public async Task<int> Add(List<T> entity)
        {
            int res = await _component.InsertAsync<T>(entity);
            // 返回成功响应
            return res;
        }

        /// <summary>
        /// 重新装箱请求
        /// </summary>
        /// <param name="list"></param>
        /// <returns></returns>
        private List<Dictionary<string, object>> PackageRequest(List<T> list)
        {
            List<Dictionary<string, object>> keyValuePairs = new List<Dictionary<string, object>>();
            // 获取类型
            Type type = typeof(T);
            // 请求内容解析
            PropertyInfo[] propertyInfo = type.GetProperties();
            foreach (T code in list)
            {
                Dictionary<string, object> kv = new Dictionary<string, object>();

                // 遍历所有属性
                foreach (PropertyInfo property in propertyInfo)
                {
                    // 获取偏移量属性
                    Attribute? attirbute = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == "SugarColumn");

                    if (attirbute != null)
                    {
                        // 获取PrimaryKey属性
                        PropertyInfo? isPrimaryKeyProperty = attirbute.GetType().GetProperties().FirstOrDefault(x => x.Name == "IsPrimaryKey");
                        if (isPrimaryKeyProperty != null)
                        {
                            // 获取IsIgnore属性值
                            object? isPrimaryKey = isPrimaryKeyProperty.GetValue(attirbute);

                            // 判断项目是否被忽略
                            if (isPrimaryKey != null && (bool)isPrimaryKey && property.GetValue(code)!=null)
                            {
                                kv.Add(property.Name, property.GetValue(code)!);
                            }
                        }
                    }                    
                }                

                keyValuePairs.Add(kv);
            }
            return keyValuePairs;
        }

        public virtual string GenerateWhere(T? t)
        {
            return string.Empty;
        }

        /// <summary>
        /// 删除
        /// </summary>
        /// <param name="list"></param>
        /// <returns></returns>
        public async Task<int> Delete(List<T> list)
        {
            Type type = typeof(T);
            //处理请求参数
            int res = await _component.DeleteAsync(type.Name,PackageRequest(list));
            // 返回成功响应
            return res;
        }
        
        /// <summary>
        /// 修改
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        public async Task<int> Update(List<T> entity)
        {
            int res = await _component.UpdateAsync<T>(entity);
            // 返回成功响应
            return res;
        }

        public async Task<List<T>?> Get(T request)
        {
            // 组装查询参数
            string? where = GenerateWhere(request);
            var res = await _component.GetRecodeAsync(typeof(T).Name, where, orderby);
            var resentity = _component.ConvertTo<T>(res);
            // 组装返回值
            // 返回成功响应
            return resentity;
        }

        public async Task<T?> Single(T request)
        {
            // 组装查询参数
            string? where = GenerateWhere(request);
            var res = await _component.GetFirstAsync(typeof(T).Name, where, orderby);
            string strRes = res.ConvertJosn();
            T? t = (T?)JsonConvert.DeserializeObject(strRes, typeof(T));
            // 组装返回值
            // 返回成功响应
            return t;
        }

        /// <summary>
        /// 检索
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<PagedResponse> GetPage(PagedRequest<T> request)
        {
            // 组装查询参数
            string? where = GenerateWhere(request.Request);
            var res = await _component.GetPageAsync(typeof(T).Name, where, orderby, request.CurrentPage, request.PageSize);
            var resentity = _component.ConvertTo<T>(res.Item2!);
            // 组装返回值
            // 返回成功响应
            return new PagedResponse()
            {
                Data = GeneratePageResponse((res.Item1, resentity), request)
            };
        }

        /// <summary>
        /// 组装返回值
        /// </summary>
        /// <param name="res"></param>
        /// <returns></returns>
        private PagedResponse GeneratePageResponse((int, List<T>?) res, PagedRequest<T> request)
        {
            PagedResponse pagedResult = new PagedResponse();
            pagedResult.Total = res.Item1;
            pagedResult.Data = res.Item2 ?? new List<T>();
            pagedResult.CurrentPage = request.CurrentPage;
            pagedResult.PageSize = request.PageSize;
            return pagedResult;
        }

        /// <summary>
        /// 设置DB组件
        /// </summary>
        /// <param name="db"></param>
        /// <exception cref="NotImplementedException"></exception>
        public void SetDB(IDbComponent db)
        {
            this._component = db;
        }

        public IDbComponent GetDB()
        {
            return this._component;
        }
    }
}
