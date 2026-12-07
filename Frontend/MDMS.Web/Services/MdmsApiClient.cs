namespace MDMS.Web.Services;

/// <summary>
/// Typed HTTP client for communicating with the MDMS Backend API.
/// </summary>
public sealed class MdmsApiClient(HttpClient httpClient) : IMdmsApiClient
{
    public async Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync("api/health", cancellationToken);
        return response.IsSuccessStatusCode;
    }
}
