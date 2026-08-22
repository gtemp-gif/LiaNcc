using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;

namespace LiaNcc.FE.Middleware
{
    public class SeoNormalizationMiddleware
    {
        private readonly RequestDelegate _next;

        public SeoNormalizationMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var request = context.Request;
            var host = request.Host.Host.ToLowerInvariant();
            var scheme = request.Scheme.ToLowerInvariant();
            var path = request.Path.Value ?? "/";
            var query = request.Query;

            bool isProdDomain = host.EndsWith("liancc.it");
            bool needsHostRedirect = isProdDomain && (scheme == "http" || !host.Equals("www.liancc.it"));

            var targetHost = isProdDomain ? "www.liancc.it" : request.Host.Value;
            var targetScheme = isProdDomain ? "https" : request.Scheme;

            // 1. GET /Contact/SendMessage redirect
            if (path.Equals("/Contact/SendMessage", StringComparison.OrdinalIgnoreCase) && request.Method == "GET")
            {
                context.Response.Redirect($"{targetScheme}://{targetHost}/contatti", permanent: true);
                return;
            }

            // Determine language intent
            bool hasCultureEn = query.TryGetValue("culture", out var cVal) && cVal.ToString().Equals("en", StringComparison.OrdinalIgnoreCase);
            bool hasCultureIt = query.TryGetValue("culture", out var cValIt) && cValIt.ToString().Equals("it", StringComparison.OrdinalIgnoreCase);
            bool hasUiCulture = query.ContainsKey("ui-culture");
            bool isEnPath = path.StartsWith("/en/", StringComparison.OrdinalIgnoreCase) || path.Equals("/en", StringComparison.OrdinalIgnoreCase);

            bool isEnglish = isEnPath || hasCultureEn;

            // Compute target path
            string targetPath = path;

            // Normalize legacy controller paths
            if (path.Equals("/Home/Index", StringComparison.OrdinalIgnoreCase) || path.Equals("/Home", StringComparison.OrdinalIgnoreCase))
            {
                targetPath = isEnglish ? "/en" : "/";
            }
            else if (path.Equals("/Home/Tours", StringComparison.OrdinalIgnoreCase))
            {
                targetPath = isEnglish ? "/en/tours" : "/tour";
            }
            else if (path.Equals("/Home/Fleet", StringComparison.OrdinalIgnoreCase))
            {
                targetPath = isEnglish ? "/en/fleet" : "/flotta";
            }
            else if (path.Equals("/Home/NccMatera", StringComparison.OrdinalIgnoreCase))
            {
                targetPath = isEnglish ? "/en/ncc-matera" : "/ncc-matera";
            }
            else if (path.Equals("/note-legali", StringComparison.OrdinalIgnoreCase) || path.Equals("/Home/Legal", StringComparison.OrdinalIgnoreCase))
            {
                targetPath = isEnglish ? "/en/legal" : "/note-legali";
            }
            else if (path.Equals("/Home/TourDetail", StringComparison.OrdinalIgnoreCase))
            {
                if (query.TryGetValue("slug", out var tourSlug) && !string.IsNullOrWhiteSpace(tourSlug))
                {
                    targetPath = isEnglish ? $"/en/tours/{tourSlug}" : $"/tour/{tourSlug}";
                }
            }

            // Remove culture and ui-culture query parameters from clean routes
            var remainingQueryParams = new List<string>();
            foreach (var kvp in query)
            {
                if (kvp.Key.Equals("culture", StringComparison.OrdinalIgnoreCase) ||
                    kvp.Key.Equals("ui-culture", StringComparison.OrdinalIgnoreCase) ||
                    (targetPath.StartsWith("/tour/") && kvp.Key.Equals("slug", StringComparison.OrdinalIgnoreCase)) ||
                    (targetPath.StartsWith("/en/tours/") && kvp.Key.Equals("slug", StringComparison.OrdinalIgnoreCase)))
                {
                    continue; // Strip redundant SEO query parameters
                }
                remainingQueryParams.Add($"{kvp.Key}={kvp.Value}");
            }

            string targetQuery = remainingQueryParams.Count > 0 ? "?" + string.Join("&", remainingQueryParams) : "";

            // Check if redirect is necessary
            bool pathChanged = !path.Equals(targetPath, StringComparison.Ordinal);
            bool queryChanged = hasCultureIt || hasUiCulture || (hasCultureEn && (targetPath.StartsWith("/en") || isEnPath));

            if (needsHostRedirect || pathChanged || queryChanged)
            {
                var redirectUrl = $"{targetScheme}://{targetHost}{targetPath}{targetQuery}";
                if (!redirectUrl.Equals($"{request.Scheme}://{request.Host}{path}{request.QueryString}", StringComparison.Ordinal))
                {
                    context.Response.Redirect(redirectUrl, permanent: true);
                    return;
                }
            }

            await _next(context);
        }
    }
}
