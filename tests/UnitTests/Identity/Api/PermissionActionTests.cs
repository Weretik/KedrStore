using BuildingBlocks.Api.Authorization;

namespace UnitTests.Identity.Api;

/// <summary>Spec identity/003 R-5: the action of a request comes from its HTTP method.</summary>
public sealed class PermissionActionTests
{
    [Theory]
    [InlineData("GET", "view")]
    [InlineData("HEAD", "view")]
    [InlineData("POST", "edit")]
    [InlineData("PUT", "edit")]
    [InlineData("PATCH", "edit")]
    [InlineData("DELETE", "delete")]
    public void Method_GivesTheAction(string method, string action)
        => Assert.Equal(action, PermissionActionMetadata.OfMethod(method));
}
