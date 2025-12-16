/*************************************************************************************
 * 文 件 名: ElevatorUtils
 * 描    述: 电梯共通方法
 * 创 建 者: clark.yang
 * 创建时间: 2024.12.25
 *************************************************************************************/

using CoreLibrary.Component;
using Library.Linton.DaLian.Models;
using Newtonsoft.Json;

namespace Library.Linton.DaLian
{
    /// <summary>
    /// 电梯共通方法
    /// </summary>
    public class ElevatorUtils
    {
        /// <summary>
        /// 点位值与基准值比较（忽略大小写）
        /// </summary>
        /// <param name="pointValue"></param>
        /// <param name="standard"></param>
        /// <returns></returns>
        public static bool IsPlcValueEqual(string pointValue, string standard)
        {
            return string.Equals(pointValue, standard, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 获取电梯信息
        /// </summary>
        /// <param name="hikEntity"></param>
        /// <returns></returns>
        public static ElevatorTask? ElvatorInfo(HikCallBackEntity? hikEntity)
        {
            string? elevator = hikEntity?.Job?.Remark5;
            if (!string.IsNullOrEmpty(elevator))
            {
                ElevatorTask? oritask = JsonConvert.DeserializeObject<ElevatorTask?>(elevator);
                return oritask;
            }
            return null;
        }

        /// <summary>
        /// 序列号电梯信息
        /// </summary>
        /// <param name="ElevatorNo"></param>
        /// <param name="FromFloor"></param>
        /// <param name="ToFloor"></param>
        /// <param name="FinalPoint"></param>
        /// <returns></returns>
        public static string GenerateElvatorInfo(string? ElevatorNo,int? FromFloor=null,int? ToFloor = null, string? FinalPoint = null)
        {
            return JsonConvert.SerializeObject(new ElevatorTask
            {
                FromFloor = FromFloor,
                ToFloor = ToFloor,
                ElevatorNo = ElevatorNo,
                FinalPoint = FinalPoint
            });
        }

    }
}
