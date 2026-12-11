using Capstone.Api;

namespace Capstone.Tests;

public class ApiKeyTests
{
    [Fact]
    public void Exact_match_is_authorized()
    {
        Assert.True(ApiKey.IsAuthorized("secret-123", "secret-123"));
    }

    [Theory]
    [InlineData(null, "secret-123")]
    [InlineData("", "secret-123")]
    [InlineData("   ", "secret-123")]
    [InlineData(null, null)]
    [InlineData(null, "")]
    [InlineData("", "")]
    public void Missing_or_blank_configured_key_is_never_authorized(string? configured, string? presented)
    {
        Assert.False(ApiKey.IsAuthorized(configured, presented));
    }

    [Theory]
    [InlineData("secret-123", null)]
    [InlineData("secret-123", "")]
    [InlineData("secret-123", "wrong-key")]
    [InlineData("Secret-123", "secret-123")]
    public void Missing_empty_or_mismatched_presented_key_is_rejected(string configured, string? presented)
    {
        Assert.False(ApiKey.IsAuthorized(configured, presented));
    }
}
