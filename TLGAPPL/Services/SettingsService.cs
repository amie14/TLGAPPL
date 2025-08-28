using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TLGAPP.Data;
using TLGAPP.Models;

namespace TLGAPP.Services
{
    public class SettingsService : ISettingsService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMemoryCache _cache;
        private const string SettingsCacheKey = "AppSettingsCache";

        public SettingsService(ApplicationDbContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        public async Task<Dictionary<string, string>> GetAllSettingsAsync()
        {
            // محاولة جلب الإعدادات من ذاكرة التخزين المؤقت أولاً
            if (_cache.TryGetValue(SettingsCacheKey, out Dictionary<string, string>? settings))
            {
                if (settings != null) return settings;
            }

            // إذا لم تكن موجودة في الكاش، قم بجلبها من قاعدة البيانات
            var settingsFromDb = await _context.AppSettings
                                               .AsNoTracking()
                                               .ToDictionaryAsync(s => s.Key, s => s.Value);

            // تخزين الإعدادات في الكاش لمدة ساعة واحدة
            var cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(System.TimeSpan.FromHours(1));

            _cache.Set(SettingsCacheKey, settingsFromDb, cacheEntryOptions);

            return settingsFromDb;
        }

        public async Task<string?> GetSettingAsync(string key)
        {
            var allSettings = await GetAllSettingsAsync();
            allSettings.TryGetValue(key, out var value);
            return value;
        }

        public async Task UpdateSettingsAsync(Dictionary<string, string> settingsToUpdate)
        {
            foreach (var setting in settingsToUpdate)
            {
                var existingSetting = await _context.AppSettings.FindAsync(setting.Key);

                if (existingSetting != null)
                {
                    // تحديث القيمة إذا كان الإعداد موجودًا
                    existingSetting.Value = setting.Value;
                }
                else
                {
                    // إضافة إعداد جديد إذا لم يكن موجودًا
                    _context.AppSettings.Add(new AppSetting { Key = setting.Key, Value = setting.Value });
                }
            }

            await _context.SaveChangesAsync();

            // مسح ذاكرة التخزين المؤقت بعد التحديث لضمان جلب البيانات الجديدة في المرة القادمة
            _cache.Remove(SettingsCacheKey);
        }
    }
}
