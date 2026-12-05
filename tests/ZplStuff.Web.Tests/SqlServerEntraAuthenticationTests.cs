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
        var builder = new SqlConnectionStringBuilder(connection.ConnectionString);
        Assert.Equal(SqlAuthenticationMethod.NotSpecified, builder.Authentication);
        Assert.Equal(ApplicationIntent.ReadOnly, builder.ApplicationIntent);
        Assert.False(builder.Pooling);
    }

    [Fact]
    public void CreateSqlServerConnection_LeavesSqlLoginAuthenticationUnchanged()
    {
        using var connection = DatabaseQueryService.CreateSqlServerConnection(
            "Server=localhost;Database=Labels;User ID=label-user;Password=secret");

        Assert.Null(connection.AccessTokenCallback);
        var builder = new SqlConnectionStringBuilder(connection.ConnectionString);
        Assert.Equal("label-user", builder.UserID);
        Assert.Equal("secret", builder.Password);
    }

    [Fact]
    public void CreateSqlServerConnection_RejectsEntraWithIntegratedSecurity()
    {
        Assert.Throws<InvalidOperationException>(() => DatabaseQueryService.CreateSqlServerConnection(
            "Server=localhost;Database=Labels;Authentication=Active Directory Default;Integrated Security=True"));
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
        var credential = SqlServerEntraAuthentication.CreateCredential(
            "ActiveDirectoryDefault", null, null, "https://login.microsoftonline.com/tenant");
        using var disposable = credential as IDisposable;

        Assert.IsType<DefaultAzureCredential>(credential);
    }

    [Fact]
    public void CreateCredential_UsesManagedIdentityWithSelectedClientId()
    {
        var credential = SqlServerEntraAuthentication.CreateCredential(
            "ActiveDirectoryManagedIdentity",
            "11111111-1111-1111-1111-111111111111",
            null,
            "https://login.microsoftonline.com/tenant");
        using var disposable = credential as IDisposable;

        Assert.IsType<ManagedIdentityCredential>(credential);
    }

    [Fact]
    public void CreateCredential_UsesServicePrincipalClientSecretAndAuthorityTenant()
    {
        var credential = SqlServerEntraAuthentication.CreateCredential(
            "ActiveDirectoryServicePrincipal",
            "11111111-1111-1111-1111-111111111111",
            "test-secret",
            "https://login.microsoftonline.com/22222222-2222-2222-2222-222222222222/");
        using var disposable = credential as IDisposable;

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
    public void Supports_IncludesWorkloadIdentityAndManagedIdentityAlias()
    {
        Assert.True(SqlServerEntraAuthentication.Supports("ActiveDirectoryWorkloadIdentity"));
        Assert.True(SqlServerEntraAuthentication.Supports("ActiveDirectoryMSI"));
        Assert.False(SqlServerEntraAuthentication.Supports("ActiveDirectoryInteractive"));
    }

    [Fact]
    public void ParseAuthorityHost_UsesPublicCloudByDefault()
    {
        Assert.Equal(
            new Uri("https://login.microsoftonline.com"),
            SqlServerEntraAuthentication.ParseAuthorityHost(null));
    }

    [Fact]
    public void ParseAuthorityHost_AcceptsSovereignCloudAuthorityRoot()
    {
        Assert.Equal(
            new Uri("https://login.microsoftonline.us"),
            SqlServerEntraAuthentication.ParseAuthorityHost("https://login.microsoftonline.us/"));
    }

    [Fact]
    public void ParseAuthorityHost_AcceptsOperatorConfiguredPrivateCloudRoot()
    {
        Assert.Equal(
            new Uri("https://login.customcloud.example"),
            SqlServerEntraAuthentication.ParseAuthorityHost("https://login.customcloud.example/"));
    }

    [Theory]
    [InlineData("http://login.microsoftonline.com")]
    [InlineData("https://login.microsoftonline.com/tenant")]
    [InlineData("https://user@login.microsoftonline.com/")]
    [InlineData("https://login.microsoftonline.com/?redirect=1")]
    public void ParseAuthorityHost_RejectsNonRootOrUnsafeAuthority(string authority)
    {
        Assert.Throws<InvalidOperationException>(() =>
            SqlServerEntraAuthentication.ParseAuthorityHost(authority));
    }

    [Fact]
    public void CreateCallback_RejectsUnsupportedEntraMode()
    {
        Assert.Throws<NotSupportedException>(() =>
            SqlServerEntraAuthentication.CreateCallback("ActiveDirectoryInteractive"));
    }
}
