using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace ConsoleCenter.Models
{
    public class MinimumElementsAttribute : ValidationAttribute
    {
        private readonly int _minElements;

        public MinimumElementsAttribute(int minElements)
        {
            _minElements = minElements;
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            var result = ValidationResult.Success;

            // 检查是否是ICollection类型
            if (value != null && value is ICollection collection)
            {
                // 如果集合中的元素数量小于最小要求，则返回错误
                if (collection.Count < _minElements)
                {
                    string[]? memberNames = validationContext.MemberName is { } memberName ? new[] { memberName } : null;
                    result = new ValidationResult(FormatErrorMessage(validationContext.DisplayName), memberNames);
                }
            }

            // 如果不是集合或者元素数量满足要求，则验证通过
            return result;
        }
    }
}
