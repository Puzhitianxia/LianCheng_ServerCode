using System.ComponentModel.DataAnnotations;

namespace ConsoleCenter.Models
{
    public class ProductLineRequest
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Area { get; set; }
        public string? Category { get; set; }
        public string? Directory { get; set; }
        public string? Reference { get; set; }
        public string? IP { get; set; }
        public bool? IsHealth { get; set; }
        public bool? IsActived { get; set; }
        public int? Suspending { get; set; }
    }

    public class WorkUnitRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "必须项")]
        public int Line { get; set; }
        public string? WorkUnit { get; set; }
        public string? Name { get; set; }
        public string? Reference { get; set; }
        public bool? IsEnabled { get; set; }
        public bool? IsActived { get; set; }
        public int? Suspending { get; set; }
        public int? Count { get; set; }
    }

    public class WorkUnitSettingRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "必须项")]
        public int Line { get; set; }

        [Required(ErrorMessage = "必须项")]
        public string? WorkUnit { get; set; }
        public string? Key { get; set; }
        public string? Name { get; set; }
        public bool? IsEnabled { get; set; }
    }

    public class ComponentRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "必须项")]
        public int Line { get; set; }
        public string? WorkUnit { get; set; }
        public string? Component { get; set; }
        public string? Name { get; set; }
        public string? Reference { get; set; }
        public bool? IsEnabled { get; set; }
        public bool? IsActived { get; set; }
        public int? Suspending { get; set; }
    }

    public class ComponentSettingRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "必须项")]
        public int Line { get; set; }
        public string? WorkUnit { get; set; }

        [Required(ErrorMessage = "必须项")]
        public string? Component { get; set; }
        public string? Key { get; set; }
        public string? Name { get; set; }
        public bool? IsEnabled { get; set; }
    }
}
