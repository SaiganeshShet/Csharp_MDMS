namespace MDMS.Application.Options;

/// <summary>
/// Configuration options for generating links back to the MVC frontend.
/// </summary>
public sealed class FrontendOptions
{
    public const string SectionName = "Frontend";

    public string BaseUrl { get; set; } = "https://localhost:7002";
}
