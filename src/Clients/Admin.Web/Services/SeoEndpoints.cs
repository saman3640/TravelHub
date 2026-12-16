using System.Xml.Linq;

namespace Admin.Web.Services;

/// <summary>
/// Crawler files for the public part of the site. Admin screens stay out of the index
/// with robots.txt and with a noindex meta tag on each private page.
/// </summary>
public static class SeoEndpoints
{
    public static IEndpointRouteBuilder MapSeoEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/robots.txt", (IConfiguration configuration) =>
        {
            var baseUrl = BaseUrl(configuration);
            var robots = $"User-agent: *\nAllow: /\nDisallow: /dashboard\nDisallow: /gsas\nDisallow: /tenants\nDisallow: /users\nDisallow: /wallets\nDisallow: /transactions\nDisallow: /reservations\nDisallow: /payments\nDisallow: /visa-requests\nDisallow: /audit-logs\nSitemap: {baseUrl}/sitemap.xml\n";
            return Results.Text(robots, "text/plain; charset=utf-8");
        }).AllowAnonymous();

        app.MapGet("/sitemap.xml", (IConfiguration configuration) =>
        {
            var baseUrl = BaseUrl(configuration);
            XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
            var document = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement(ns + "urlset",
                    new XElement(ns + "url",
                        new XElement(ns + "loc", $"{baseUrl}/"),
                        new XElement(ns + "changefreq", "weekly"),
                        new XElement(ns + "priority", "1.0")),
                    new XElement(ns + "url",
                        new XElement(ns + "loc", $"{baseUrl}/login"),
                        new XElement(ns + "changefreq", "monthly"),
                        new XElement(ns + "priority", "0.5"))));

            return Results.Text(document.ToString(), "application/xml; charset=utf-8");
        }).AllowAnonymous();

        return app;
    }

    public static string BaseUrl(IConfiguration configuration) =>
        (configuration["Seo:BaseUrl"] ?? "https://travelhub.example").TrimEnd('/');
}
