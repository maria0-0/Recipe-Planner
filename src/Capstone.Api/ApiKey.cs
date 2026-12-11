using SharpQuest.Contracts;

namespace Capstone.Api;


public static class ApiKey
{
    public static bool IsAuthorized(string? configuredKey, string? presentedKey) =>
        !string.IsNullOrWhiteSpace(configuredKey)
        && !string.IsNullOrEmpty(presentedKey)
        && string.Equals(configuredKey, presentedKey, StringComparison.Ordinal);

    public static async ValueTask<object?> Require(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var config = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var configuredKey = config[ApiConventions.ApiKeySetting];
        var presentedKey = context.HttpContext.Request.Headers[ApiConventions.ApiKeyHeader].FirstOrDefault();

        if (!IsAuthorized(configuredKey, presentedKey))
            return TypedResults.Unauthorized();

        return await next(context);
    }
}
