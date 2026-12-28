using InterviewsOrganizer.Shared.Models;

namespace InterviewsOrganizer.Services;

/// <summary>
/// Shared logic to populate company-derived fields on a <see cref="JobPostingDto"/> from a
/// <see cref="CompanyDocument"/>. Used both for freshly-extracted jobs (JobExtractionAiService)
/// and cache-hit jobs (JobDiscoveryService), so cached results always reflect current company
/// info (including future DescriptionHe translations) without requiring extra API calls.
/// </summary>
public static class CompanyEnrichmentMapper
{
    public record CompanyEnrichment(
        string? WebsiteUrl,
        string? Description,
        string? DescriptionHe,
        string? Address,
        string? EmployeeCount,
        double? Latitude,
        double? Longitude,
        string? GoogleMapsUrl,
        string? WazeUrl);

    /// <summary>
    /// Builds the enrichment data for a company, preferring an address/location that matches the
    /// job's city (when known) and falling back to the first available entry otherwise.
    /// </summary>
    public static CompanyEnrichment BuildEnrichment(CompanyDocument company, string? jobCity = null)
    {
        var websiteUrl = BuildWebsiteUrl(company.NormalizedDomain ?? company.Website);

        var address = SelectAddress(company, jobCity);

        var location = SelectLocation(company, jobCity);
        var latitude = location?.Lat;
        var longitude = location?.Lng;

        var (googleMapsUrl, wazeUrl) = BuildMapsLinks(address, latitude, longitude);

        return new CompanyEnrichment(
            WebsiteUrl: websiteUrl,
            Description: company.Description,
            DescriptionHe: company.DescriptionHe,
            Address: address,
            EmployeeCount: company.Employees,
            Latitude: latitude,
            Longitude: longitude,
            GoogleMapsUrl: googleMapsUrl,
            WazeUrl: wazeUrl);
    }

    /// <summary>
    /// Returns a copy of <paramref name="job"/> with company-derived fields populated/refreshed
    /// from <paramref name="company"/>.
    /// </summary>
    public static JobPostingDto ApplyEnrichment(JobPostingDto job, CompanyDocument company)
    {
        var enrichment = BuildEnrichment(company, job.Location);

        return job with
        {
            CompanyLogoUrl = company.LogoUrl,
            CompanyWebsiteUrl = enrichment.WebsiteUrl,
            CompanyDescription = enrichment.Description,
            CompanyDescriptionHe = enrichment.DescriptionHe,
            CompanyAddress = enrichment.Address,
            CompanyEmployeeCount = enrichment.EmployeeCount,
            CompanyLatitude = enrichment.Latitude,
            CompanyLongitude = enrichment.Longitude,
            GoogleMapsUrl = enrichment.GoogleMapsUrl,
            WazeUrl = enrichment.WazeUrl
        };
    }

    private static string? BuildWebsiteUrl(string? domainOrUrl)
    {
        if (string.IsNullOrWhiteSpace(domainOrUrl))
        {
            return null;
        }

        return domainOrUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || domainOrUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? domainOrUrl
            : $"https://{domainOrUrl}";
    }

    private static string? SelectAddress(CompanyDocument company, string? jobCity)
    {
        if (company.Address is { Count: > 0 })
        {
            // Address entries aren't reliably tagged by city, so prefer one that textually
            // mentions the job's city when possible, otherwise take the first entry.
            if (!string.IsNullOrWhiteSpace(jobCity))
            {
                var matching = company.Address.FirstOrDefault(
                    a => !string.IsNullOrWhiteSpace(a) && a.Contains(jobCity, StringComparison.OrdinalIgnoreCase));

                if (!string.IsNullOrWhiteSpace(matching))
                {
                    return matching;
                }
            }

            var first = company.Address.FirstOrDefault(a => !string.IsNullOrWhiteSpace(a));
            if (!string.IsNullOrWhiteSpace(first))
            {
                return first;
            }
        }

        return null;
    }

    private static CompanyLocation? SelectLocation(CompanyDocument company, string? jobCity)
    {
        if (company.Locations is not { Count: > 0 })
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(jobCity))
        {
            var matching = company.Locations.FirstOrDefault(
                l => string.Equals(l.City, jobCity, StringComparison.OrdinalIgnoreCase));

            if (matching is not null)
            {
                return matching;
            }
        }

        return company.Locations[0];
    }

    private static (string? GoogleMapsUrl, string? WazeUrl) BuildMapsLinks(string? address, double? latitude, double? longitude)
    {
        if (latitude.HasValue && longitude.HasValue)
        {
            var latLng = $"{latitude.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)},{longitude.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
            var googleMapsUrl = $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(latLng)}";
            var wazeUrl = $"https://waze.com/ul?ll={Uri.EscapeDataString(latLng)}&navigate=yes";
            return (googleMapsUrl, wazeUrl);
        }

        if (!string.IsNullOrWhiteSpace(address))
        {
            var googleMapsUrl = $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(address)}";
            var wazeUrl = $"https://waze.com/ul?q={Uri.EscapeDataString(address)}&navigate=yes";
            return (googleMapsUrl, wazeUrl);
        }

        return (null, null);
    }
}
