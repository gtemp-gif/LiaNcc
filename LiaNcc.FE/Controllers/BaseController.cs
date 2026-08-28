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
            var path = context.HttpContext.Request.Path.Value ?? "";
            var isEnglish = path.StartsWith("/en/", StringComparison.OrdinalIgnoreCase) ||
                            path.Equals("/en", StringComparison.OrdinalIgnoreCase) ||
                            (context.HttpContext.Request.Query.TryGetValue("culture", out var cultureVal) &&
                             cultureVal.ToString().Equals("en", StringComparison.OrdinalIgnoreCase)) ||
                            (context.HttpContext.Request.Query.TryGetValue("ui-culture", out var uiCultureVal) &&
                             uiCultureVal.ToString().Equals("en", StringComparison.OrdinalIgnoreCase));

            var cultureCode = isEnglish ? "en" : "it";
            var culture = new CultureInfo(cultureCode);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;

            // Update RequestCultureFeature
            var requestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(culture, culture);
            context.HttpContext.Features.Set<Microsoft.AspNetCore.Localization.IRequestCultureFeature>(
                new Microsoft.AspNetCore.Localization.RequestCultureFeature(requestCulture, null));

            await next();
        }
    }
}
