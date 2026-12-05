using Azure.Identity;
using Microsoft.Data.SqlClient;
using Xunit;
using ZplStuff.Web.Data;

namespace ZplStuff.Web.Tests;

public sealed class SqlServerEntraAuthenticationTests
{
    [Fact]
    public void CreateSqlServerConnection_UsesCallbackForDefaultEntraAuthentication()
    {
        using var connection = DatabaseQueryService.CreateSqlServerConnection(
            "Server=localhost;Database=Labels;Authentication=Active Directory Default;Encrypt=True;TrustServerCertificate=False");

        Assert.NotNull(connection.AccessTokenCallback);
        Assert.DoesNotContain("Authentication", connection.ConnectionString, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Application Intent=ReadOnly", connection.ConnectionString, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Pooling=False", connection.ConnectionString, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CreateSqlServerConnection_LeavesSqlLoginAuthenticationUnchanged()
    {
        using var connection = DatabaseQueryService.CreateSqlServerConnection(
            "Server=localhost;Database=Labels;User ID=label-user;Password=secret");

        Assert.Null(connection.AccessTokenCallback);
        Assert.Contains("User ID=label-user", connection.ConnectionString, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Password=secret", connection.ConnectionString, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CreateSqlServerConnection_RejectsInteractiveBrokerAuthentication()
    {
        Assert.Throws<NotSupportedException>(() => DatabaseQueryService.CreateSqlServerConnection(
            "Server=localhost;Database=Labels;Authentication=Active Directory Interactive"));
    }

    [Fact]
    public void CreateCredential_UsesDefaultAzureCredential()
    {
        using var credential = SqlServerEntraAuthentication.CreateCredential(
            "ActiveDirectoryDefault", null, null, "https://login.microsoftonline.com/tenant");

        Assert.IsType<DefaultAzureCredential>(credential);
    }

    [Fact]
    public void CreateCredential_UsesManagedIdentityWithSelectedClientId()
    {
        using var credential = SqlServerEntraAuthentication.CreateCredential(
            "ActiveDirectoryManagedIdentity",
            "11111111-1111-1111-1111-111111111111",
            null,
            "https://login.microsoftonline.com/tenant");

        Assert.IsType<ManagedIdentityCredential>(credential);
    }

    [Fact]
    public void CreateCredential_UsesServicePrincipalClientSecretAndAuthorityTenant()
    {
        using var credential = SqlServerEntraAuthentication.CreateCredential(
            "ActiveDirectoryServicePrincipal",
            "11111111-1111-1111-1111-111111111111",
            "test-secret",
            "https://login.microsoftonline.com/22222222-2222-2222-2222-222222222222/");

        Assert.IsType<ClientSecretCredential>(credential);
    }

    [Fact]
    public void CreateCredential_RejectsServicePrincipalWithoutSecret()
    {
        Assert.Throws<InvalidOperationException>(() =>
            SqlServerEntraAuthentication.CreateCredential(
                "ActiveDirectoryServicePrincipal",
                "11111111-1111-1111-1111-111111111111",
                null,
                "https://login.microsoftonline.com/22222222-2222-2222-2222-222222222222/"));
    }

    [Theory]
    [InlineData("https://database.windows.net/", "https://database.windows.net/.default")]
    [InlineData("https://database.windows.net/.default", "https://database.windows.net/.default")]
    public void CreateScope_UsesDefaultScope(string resource, string expected)
    {
        Assert.Equal(expected, SqlServerEntraAuthentication.CreateScope(resource));
    }

    [Fact]
    public void CreateCallback_RejectsUnsupportedEntraMode()
    {
        Assert.Throws<NotSupportedException>(() =>
            SqlServerEntraAuthentication.CreateCallback("ActiveDirectoryInteractive"));
    }
}
