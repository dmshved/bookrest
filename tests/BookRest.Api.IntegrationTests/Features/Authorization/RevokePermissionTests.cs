using System.Net;
using BookRest.Api.IntegrationTests.Infrastructure;
using BookRest.Domain.Constants;

namespace BookRest.Api.IntegrationTests.Features.Authorization;

[Collection(IntegrationTestCollection.Name)]
public class RevokePermissionTests
{
    private readonly BookRestWebApplicationFactory _factory;

    public RevokePermissionTests(BookRestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task RevokePermission_WhenValidRequest_ShouldReturn204NoContentAndRevokePermission()
    {
        var admin = await _factory.CreateRoleManagerAsync();
        var roleName = await _factory.CreateRoleWithPermissionsAsync(Permissions.Orders.Create, Permissions.Orders.Delete);

        var revokeResponse = await admin.Client.DeleteRevokePermissionAsync(roleName, Permissions.Orders.Delete);

        Assert.Equal(HttpStatusCode.NoContent, revokeResponse.StatusCode);
        Assert.Equal(new[] { Permissions.Orders.Create }, await _factory.GetPermissionsForRoleAsync(roleName));
    }

    [Fact]
    public async Task RevokePermission_WhenRoleHaveNoPermissions_ShouldReturn204NoContentAndRevokePermission()
    {
        var admin = await _factory.CreateRoleManagerAsync();
        var roleName = await _factory.CreateRoleWithPermissionsAsync(Permissions.Orders.Create);

        var revokeResponse = await admin.Client.DeleteRevokePermissionAsync(roleName, Permissions.Orders.Delete);

        Assert.Equal(HttpStatusCode.NoContent, revokeResponse.StatusCode);
        Assert.Equal(new[] { Permissions.Orders.Create }, await _factory.GetPermissionsForRoleAsync(roleName));
    }

    [Fact]
    public async Task RevokePermission_WhenRevokePermissionTwice_ShouldReturn204NoContentTwice()
    {
        var admin = await _factory.CreateRoleManagerAsync();
        var roleName = await _factory.CreateRoleWithPermissionsAsync(Permissions.Orders.Create);

        var firstRevokeResponse = await admin.Client.DeleteRevokePermissionAsync(roleName, Permissions.Orders.Create);
        var secondRevokeResponse = await admin.Client.DeleteRevokePermissionAsync(roleName, Permissions.Orders.Create);

        Assert.Equal(HttpStatusCode.NoContent, firstRevokeResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, secondRevokeResponse.StatusCode);
        Assert.Empty(await _factory.GetPermissionsForRoleAsync(roleName));
    }

    [Fact]
    public async Task RevokePermission_WhenOtherRoleHasSamePermission_ShouldRevokeOnlyTargetRole()
    {
        var admin = await _factory.CreateRoleManagerAsync();
        var targetRole = await _factory.CreateRoleWithPermissionsAsync(Permissions.Orders.Create);
        var otherRole = await _factory.CreateRoleWithPermissionsAsync(Permissions.Orders.Create);

        var revokeResponse = await admin.Client.DeleteRevokePermissionAsync(targetRole, Permissions.Orders.Create);

        Assert.Equal(HttpStatusCode.NoContent, revokeResponse.StatusCode);
        Assert.Equal(new[] { Permissions.Orders.Create }, await _factory.GetPermissionsForRoleAsync(otherRole));
    }

    [Fact]
    public async Task RevokePermission_WhenPermissionRevoked_ShouldTakeEffectImmediately()
    {
        var admin = await _factory.CreateRoleManagerAsync();
        var roleName = await _factory.CreateRoleWithPermissionsAsync(Permissions.Customers.Edit);
        var user = await _factory.LoginAuthenticatedUserAsync(await _factory.CreateUserWithRoleAsync(roleName));

        // Before revoke: user can perform the action, but since the profile doesn't exist the output is 404
        var beforeResponse = await user.Client.PutUpdateCustomerProfileAsync();
        Assert.Equal(HttpStatusCode.NotFound, beforeResponse.StatusCode);

        // Revoke permission
        var revokeResponse = await admin.Client.DeleteRevokePermissionAsync(roleName, Permissions.Customers.Edit);
        Assert.Equal(HttpStatusCode.NoContent, revokeResponse.StatusCode);

        // After revoke: user cannot perform the action
        var afterResponse = await user.Client.PutUpdateCustomerProfileAsync();
        Assert.Equal(HttpStatusCode.Forbidden, afterResponse.StatusCode);
    }

    [Fact]
    public async Task RevokePermission_WhenRoleManagerRevokesHisPermissions_ShouldTakeEffect()
    {
        var roleName = await _factory.CreateRoleWithPermissionsAsync(Permissions.Roles.Manage);
        var roleManager = await _factory.LoginAuthenticatedUserAsync(await _factory.CreateUserWithRoleAsync(roleName));

        var revokeResponse = await roleManager.Client.DeleteRevokePermissionAsync(roleName, Permissions.Roles.Manage);
        var grantResponse = await roleManager.Client.PostGrantPermissionAsync(roleName, Permissions.Roles.Manage);

        Assert.Equal(HttpStatusCode.NoContent, revokeResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, grantResponse.StatusCode);
    }

    [Fact]
    public async Task RevokePermission_WhenRoleDoesNotExists_ShouldReturn404NotFoundAndRevokeNothing()
    {
        var admin = await _factory.CreateRoleManagerAsync();
        var roleName = "non-existent-role-name";

        var revokeResponse = await admin.Client.DeleteRevokePermissionAsync(roleName, Permissions.Orders.Create);

        Assert.Equal(HttpStatusCode.NotFound, revokeResponse.StatusCode);
    }

    [Theory]
    [InlineData("")] // Empty permission name
    [InlineData(" ")] // White space
    [InlineData("Permission.Unknown.Value")] // Unknown value
    [InlineData("permission.unknown.value")] // Permission name is case-sensitive
    public async Task RevokePermission_WhenPermissionIsInvalid_ShouldReturn400BadRequestAndChangeNothing(string permissionName)
    {
        var admin = await _factory.CreateRoleManagerAsync();
        var roleName = await _factory.CreateRoleWithPermissionsAsync(Permissions.Orders.Create);

        var revokeResponse = await admin.Client.DeleteRevokePermissionAsync(roleName, permissionName);

        Assert.Equal(HttpStatusCode.BadRequest, revokeResponse.StatusCode);
        Assert.Equal(new[] { Permissions.Orders.Create }, await _factory.GetPermissionsForRoleAsync(roleName));
    }
}
