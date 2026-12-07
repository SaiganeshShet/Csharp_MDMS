namespace MDMS.Web.Services;

/// <summary>
/// Typed HTTP client interface for communicating with the MDMS Backend API.
/// </summary>
public interface IMdmsApiClient
{
    Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default);
}
