using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CommuneX.Areas.Identity.Pages.Account.Manage
{
    public class SettingsModel : PageModel
    {
        // >>> KHU V?C THU?C TÍNH (?ã di chuy?n lên trên) <<<
        public string Culture { get; set; }
        public string DisplayName { get; set; } = "Tên ng??i dùng c?a tôi";
        public string Email { get; set; } = "user@example.com";

        // >>> KHU V?C PH??NG TH?C OnGet (?ã h?p nh?t và di chuy?n lên trên) <<<
        public void OnGet()
        {
            // 1. L?y ngôn ng? hi?n t?i t? Request
            var currentCultureFeature = HttpContext.Features.Get<IRequestCultureFeature>();
            Culture = currentCultureFeature?.RequestCulture.Culture.Name ?? "vi";

            // (B?n có th? thêm logic t?i DisplayName và Email t?i ?ây)
        }

        // >>> KHU V?C PH??NG TH?C OnPostSetLanguage (Gi? nguyên) <<<
        public IActionResult OnPostSetLanguage(string culture, string returnUrl)
        {
            if (string.IsNullOrEmpty(culture))
            {
                // N?u culture không h?p l?, quay l?i trang cài ??t
                return LocalRedirect(returnUrl ?? "/Identity/Account/Manage/Settings");
            }

            // 2. Thi?t l?p Cookie ?? l?u l?a ch?n ngôn ng?
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1) }
            );

            // 3. Chuy?n h??ng ng??i dùng tr? l?i trang c? ?? t?i l?i giao di?n v?i ngôn ng? m?i
            return LocalRedirect(returnUrl ?? "/Identity/Account/Manage/Settings");
        }
    }
}