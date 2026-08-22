using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Globalization;

namespace LiaNcc.FE.Controllers
{
    public abstract class BaseController : Controller
    {
        protected string CurrentCulture => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var req = context.HttpContext.Request;
            var path = req.Path.Value ?? "";

            bool isEnglish = path.StartsWith("/en/", StringComparison.OrdinalIgnoreCase) ||
                            path.Equals("/en", StringComparison.OrdinalIgnoreCase) ||
                            (req.Query.TryGetValue("culture", out var cVal) && cVal.ToString().Equals("en", StringComparison.OrdinalIgnoreCase)) ||
                            (req.Query.TryGetValue("ui-culture", out var uicVal) && uicVal.ToString().Equals("en", StringComparison.OrdinalIgnoreCase));

            var cultureCode = isEnglish ? "en" : "it";
            var culture = new CultureInfo(cultureCode);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;

            var requestCulture = new RequestCulture(culture, culture);
            context.HttpContext.Features.Set<IRequestCultureFeature>(
                new RequestCultureFeature(requestCulture, null));

            context.HttpContext.Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(requestCulture),
                new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, SameSite = SameSiteMode.Lax }
            );

            await next();
        }
    }
}
