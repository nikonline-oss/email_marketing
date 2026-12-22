namespace EmailMarketing.AspNetCore;

internal static class RoutePaths
{
    public static string NormalizeRoutePrefix(string? prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix))
        {
            return "/api/email-marketing";
        }

        return "/" + prefix.Trim().Trim('/');
    }

    public static string NormalizePath(string? path, string fallback) =>
        string.IsNullOrWhiteSpace(path) ? fallback : "/" + path.Trim().Trim('/');
}
