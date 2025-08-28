using System.ComponentModel.DataAnnotations;

namespace TLGAPP.Models
{
    public class AppSetting
    {
        [Key] // المفتاح الأساسي للجدول سيكون هو اسم الإعداد
        [Required]
        public string Key { get; set; } = string.Empty;

        [Required]
        public string Value { get; set; } = string.Empty;
    }
}
