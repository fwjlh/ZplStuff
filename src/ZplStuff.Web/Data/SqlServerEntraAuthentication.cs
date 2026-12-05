using Azure.Core;
using Azure.Identity;
using Microsoft.Data.SqlClient;

namespace ZplStuff.Web.Data;

internal static class SqlServerEntraAuthentication
{
    private const string PublicAuthority = "https://login.microsoftonline.com/";

    internal static bool IsEntraAuthentication(string method) =>
        method.StartsWith("ActiveDirectory", StringComparison.OrdinalIgnoreCase);

    internal static bool Supports(string method) =>
        method.Equals("ActiveDirectoryDefault", StringComparison.OrdinalIgnoreCase)
        || method.Equals("ActiveDirectoryManagedIdentity", StringComparison.OrdinalIgnoreCase)
        || method.Equals("ActiveDirectoryMSI", StringComparison.OrdinalIgnoreCase)
        || method.Equals("ActiveDirectoryWorkloadIdentity", StringComparison.OrdinalIgnoreCase)
        || method.Equals("ActiveDirectoryServicePrincipal", StringComparison.OrdinalIgnoreCase);

    internal static Func<SqlAuthenticationParameters, CancellationToken, Task<SqlAuthenticationToken>> CreateCallback(
        string authenticationMethod)
    {
        if (!Supports(authenticationMethod))
            throw new NotSupportedException(
                "This Microsoft Entra authentication mode is not implemented by the broker-free token callback. Use Active Directory Default, Managed Identity, Workload Identity or Service Principal.");

        return (parameters, cancellationToken) =>
            AcquireTokenAsync(authenticationMethod, parameters, cancellationToken);
    }

    internal static TokenCredential CreateCredential(
        string authenticationMethod,
        string? userId,
        string? password,
        string? authority)
    {
        var authorityHost = GetAuthorityHost();
        return authenticationMethod.ToUpperInvariant() switch
        {
            "ACTIVEDIRECTORYDEFAULT" => new DefaultAzureCredential(
                new DefaultAzureCredentialOptions { AuthorityHost = authorityHost }),
            "ACTIVEDIRECTORYMANAGEDIDENTITY" or "ACTIVEDIRECTORYMSI" =>
                CreateManagedIdentityCredential(userId, authorityHost),
            "ACTIVEDIRECTORYWORKLOADIDENTITY" =>
                CreateWorkloadIdentityCredential(userId, authorityHost),
            "ACTIVEDIRECTORYSERVICEPRINCIPAL" =>
                CreateServicePrincipalCredential(userId, password, authority, authorityHost),
            _ => throw new NotSupportedException(
                "This Microsoft Entra authentication mode is not implemented by the broker-free token callback.")
        };
    }

    internal static string CreateScope(string resource)
    {
        if (string.IsNullOrWhiteSpace(resource))
            throw new InvalidOperationException("The SQL Server authentication resource is missing.");

        var normalizedResource = resource.TrimEnd('/');
        if (normalizedResource.EndsWith("/.default", StringComparison.OrdinalIgnoreCase))
            return normalizedResource;

        return normalizedResource + "/.default";
    }

    private static async Task<SqlAuthenticationToken> AcquireTokenAsync(
        string authenticationMethod,
        SqlAuthenticationParameters parameters,
        CancellationToken cancellationToken)
    {
        var credential = CreateCredential(
            authenticationMethod,
            parameters.UserId,
            parameters.Password,
            parameters.Authority);
        try
        {
            var token = await credential.GetTokenAsync(
                new TokenRequestContext(new[] { CreateScope(parameters.Resource) }),
                cancellationToken);
            return new SqlAuthenticationToken(token.Token, token.ExpiresOn);
        }
        finally
        {
            (credential as IDisposable)?.Dispose();
        }
    }

    private static TokenCredential CreateWorkloadIdentityCredential(string? userId, Uri authorityHost)
    {
        var tenantId = Environment.GetEnvironmentVariable("AZURE_TENANT_ID");
        var clientId = string.IsNullOrWhiteSpace(userId)
            ? Environment.GetEnvironmentVariable("AZURE_CLIENT_ID")
            : userId;
        var tokenFilePath = Environment.GetEnvironmentVariable("AZURE_FEDERATED_TOKEN_FILE");
        if (string.IsNullOrWhiteSpace(tenantId)
            || string.IsNullOrWhiteSpace(clientId)
            || string.IsNullOrWhiteSpace(tokenFilePath))
            throw new InvalidOperationException(
                "Active Directory Workload Identity requires AZURE_TENANT_ID, AZURE_CLIENT_ID and AZURE_FEDERATED_TOKEN_FILE.");

        var options = new WorkloadIdentityCredentialOptions
        {
            AuthorityHost = authorityHost,
            TenantId = tenantId,
            ClientId = clientId,
            TokenFilePath = tokenFilePath
        };
        return new WorkloadIdentityCredential(options);
    }

    private static TokenCredential CreateManagedIdentityCredential(string? userId, Uri authorityHost)
    {
        var identity = string.IsNullOrWhiteSpace(userId)
            ? ManagedIdentityId.SystemAssigned
            : ManagedIdentityId.FromUserAssignedClientId(userId);
        var options = new ManagedIdentityCredentialOptions(identity)
        {
            AuthorityHost = authorityHost
        };
        return new ManagedIdentityCredential(options);
    }

    private static TokenCredential CreateServicePrincipalCredential(
        string? userId,
        string? password,
        string? authority,
        Uri authorityHost)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException(
                "Active Directory Service Principal requires a client ID in User ID and a client secret in Password.");

        var tenantId = GetTenantId(authority);
        var options = new ClientSecretCredentialOptions { AuthorityHost = authorityHost };
        return new ClientSecretCredential(tenantId, userId, password, options);
    }

    private static Uri GetAuthorityHost() =>
        ParseAuthorityHost(Environment.GetEnvironmentVariable("AZURE_AUTHORITY_HOST"));

    internal static Uri ParseAuthorityHost(string? configuredAuthority)
    {
        if (string.IsNullOrWhiteSpace(configuredAuthority))
            return new Uri(PublicAuthority);
        if (!Uri.TryCreate(configuredAuthority, UriKind.Absolute, out var authorityUri)
            || authorityUri.Scheme != Uri.UriSchemeHttps
            || !string.IsNullOrEmpty(authorityUri.UserInfo)
            || authorityUri.Port != 443
            || authorityUri.AbsolutePath != "/"
            || !string.IsNullOrEmpty(authorityUri.Query)
            || !string.IsNullOrEmpty(authorityUri.Fragment))
            throw new InvalidOperationException("AZURE_AUTHORITY_HOST must be an operator-configured HTTPS authority root without credentials, a nonstandard port, path, query or fragment.");

        return new Uri(authorityUri.GetLeftPart(UriPartial.Authority) + "/");
    }

    private static string GetTenantId(string? authority)
    {
        if (Uri.TryCreate(authority, UriKind.Absolute, out var authorityUri))
        {
            var tenant = authorityUri.AbsolutePath
                .Split('/', StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(tenant)
                && !tenant.Equals("common", StringComparison.OrdinalIgnoreCase)
                && !tenant.Equals("organizations", StringComparison.OrdinalIgnoreCase)
                && !tenant.Equals("consumers", StringComparison.OrdinalIgnoreCase))
                return tenant;
        }

        var configuredTenant = Environment.GetEnvironmentVariable("AZURE_TENANT_ID");
        if (!string.IsNullOrWhiteSpace(configuredTenant))
            return configuredTenant;

        throw new InvalidOperationException(
            "Active Directory Service Principal requires a tenant in the authentication authority or AZURE_TENANT_ID.");
    }
}
