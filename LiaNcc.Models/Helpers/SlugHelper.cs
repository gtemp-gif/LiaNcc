using System.Text.RegularExpressions;

namespace LiaNcc.Models.Helpers
{
    public static class SlugHelper
    {
        public static string NormalizeSlug(string? rawSlug)
        {
            if (string.IsNullOrWhiteSpace(rawSlug))
                return string.Empty;

            var slug = System.Net.WebUtility.UrlDecode(rawSlug).Trim();

            slug = slug.Replace("%2f", "/", System.StringComparison.OrdinalIgnoreCase)
                       .Replace("%20", "-", System.StringComparison.OrdinalIgnoreCase)
                       .Trim();

            // Strip leading /tour/, tour/, tour-, tour (with space or hyphen) prefixes
            if (slug.StartsWith("/tour/", System.StringComparison.OrdinalIgnoreCase))
            {
                slug = slug.Substring(6);
            }
            else if (slug.StartsWith("tour/", System.StringComparison.OrdinalIgnoreCase))
            {
                slug = slug.Substring(5);
            }
            else if (slug.StartsWith("tour ", System.StringComparison.OrdinalIgnoreCase))
            {
                slug = slug.Substring(5);
            }
            else if (slug.StartsWith("tour-", System.StringComparison.OrdinalIgnoreCase))
            {
                slug = slug.Substring(5);
            }

            // Replace slashes, spaces, underscores, and special chars with hyphens
            slug = slug.ToLowerInvariant();
            slug = Regex.Replace(slug, @"[\s_/\\]+", "-");
            slug = Regex.Replace(slug, @"[^a-z0-9\-]", "");
            slug = Regex.Replace(slug, @"\-+", "-");
            slug = slug.Trim('-');

            return slug;
        }
    }
}
