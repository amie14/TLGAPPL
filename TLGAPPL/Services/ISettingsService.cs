using System.Collections.Generic;
using System.Threading.Tasks;
using TLGAPP.Models;

namespace TLGAPP.Services
{
    public interface ISettingsService
    {
        // دالة لجلب جميع الإعدادات كقاموس (Dictionary)
        Task<Dictionary<string, string>> GetAllSettingsAsync();

        // دالة لجلب قيمة إعداد معين
        Task<string?> GetSettingAsync(string key);

        // دالة لتحديث مجموعة من الإعدادات
        Task UpdateSettingsAsync(Dictionary<string, string> settings);
    }
}
