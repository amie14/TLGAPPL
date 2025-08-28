using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using TLGAPP.Services;

namespace TLGAPP.Pages.Admin
{
    [Authorize(Roles = "Admin")]
    public class SettingsModel : PageModel
    {
        private readonly ISettingsService _settingsService;

        public SettingsModel(ISettingsService settingsService)
        {
            _settingsService = settingsService;
        }

        [BindProperty]
        public UssdSettingsModel UssdSettings { get; set; } = new();

        public List<SelectListItem> ServiceCodeOptions { get; } = new List<SelectListItem>
        {
            new SelectListItem { Value = "01", Text = "01" },
            new SelectListItem { Value = "02", Text = "02" },
            new SelectListItem { Value = "03", Text = "03" },
            new SelectListItem { Value = "04", Text = "04" },
            new SelectListItem { Value = "05", Text = "05" },
        };

        public async Task<IActionResult> OnGetAsync()
        {
            // جلب الإعدادات الحالية وعرضها
            var settings = await _settingsService.GetAllSettingsAsync();
            UssdSettings.Prefix = settings.GetValueOrDefault("UssdPrefix", "630");
            UssdSettings.ServiceCode = settings.GetValueOrDefault("UssdServiceCode", "04");
            UssdSettings.Pin = settings.GetValueOrDefault("UssdPin", "00000");

            // جلب إعدادات الإشعارات الجديدة
            UssdSettings.NotifyOnSuccess = bool.Parse(settings.GetValueOrDefault("NotifyOnSuccess", "false"));
            UssdSettings.NotifyOnFailure = bool.Parse(settings.GetValueOrDefault("NotifyOnFailure", "true"));

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            // تجهيز الإعدادات الجديدة للحفظ
            var settingsToUpdate = new Dictionary<string, string>
            {
                { "UssdPrefix", UssdSettings.Prefix },
                { "UssdServiceCode", UssdSettings.ServiceCode },
                { "UssdPin", UssdSettings.Pin },
                // حفظ إعدادات الإشعارات الجديدة
                { "NotifyOnSuccess", UssdSettings.NotifyOnSuccess.ToString() },
                { "NotifyOnFailure", UssdSettings.NotifyOnFailure.ToString() }
            };

            await _settingsService.UpdateSettingsAsync(settingsToUpdate);

            TempData["SuccessMessage"] = "Settings saved successfully.";
            return RedirectToPage();
        }
    }

    // نموذج لعرض بيانات إعدادات USSD في الواجهة
    public class UssdSettingsModel
    {
        [Required]
        public string Prefix { get; set; } = string.Empty;

        [Required]
        public string ServiceCode { get; set; } = string.Empty;

        [Required]
        public string Pin { get; set; } = string.Empty;

        // الخاصيتان الجديدتان للتحكم في الإشعارات
        public bool NotifyOnSuccess { get; set; }
        public bool NotifyOnFailure { get; set; }
    }
}