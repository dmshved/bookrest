using System.Net;
using System.Net.Http.Json;
using BookRest.Api.IntegrationTests.Infrastructure;
using BookRest.Domain.Constants;

namespace BookRest.Api.IntegrationTests.Features.Authorization;

[Collection(IntegrationTestCollection.Name)]
public class GrantPermissionTests
{
    private readonly BookRestWebApplicationFactory _factory;

    public GrantPermissionTests(BookRestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GrantPermission_WhenValidRequest_ShouldReturn204NoContentAndCreatePermission()
    {
        var admin = await _factory.CreateRoleManagerAsync();
        var roleName = await _factory.CreateRoleWithPermissionsAsync();

        var grantResponse = await admin.Client.PostGrantPermissionAsync(roleName, Permissions.Orders.Create);

        Assert.Equal(HttpStatusCode.NoContent, grantResponse.StatusCode);
        Assert.Equal(new[] { Permissions.Orders.Create }, await _factory.GetPermissionsForRoleAsync(roleName));
    }

    [Fact]
    public async Task GrantPermission_WhenPermissionAlreadyGranted_ShouldReturn204NoContentAndKeepSingleClaim()
    {
        var admin = await _factory.CreateRoleManagerAsync();
        var roleName = await _factory.CreateRoleWithPermissionsAsync();

        var firstGrantResponse = await admin.Client.PostGrantPermissionAsync(roleName, Permissions.Orders.Create);
        Assert.Equal(HttpStatusCode.NoContent, firstGrantResponse.StatusCode);
        var secondGrantResponse = await admin.Client.PostGrantPermissionAsync(roleName, Permissions.Orders.Create);
        Assert.Equal(HttpStatusCode.NoContent, secondGrantResponse.StatusCode);

        Assert.Single(await _factory.GetPermissionsForRoleAsync(roleName));
    }

    [Fact]
    public async Task GrantPermission_WhenRoleHasOtherPermissions_ShouldKeepOldPermissions()
    {
        var admin = await _factory.CreateRoleManagerAsync();
        var roleName = await _factory.CreateRoleWithPermissionsAsync(Permissions.Orders.Create);

        var grantResponse = await admin.Client.PostGrantPermissionAsync(roleName, Permissions.Orders.Delete);

        Assert.Equal(HttpStatusCode.NoContent, grantResponse.StatusCode);
        var storedPermissions = await _factory.GetPermissionsForRoleAsync(roleName);
        Assert.Equal(2, storedPermissions.Count);
        Assert.Contains(Permissions.Orders.Create, storedPermissions);
        Assert.Contains(Permissions.Orders.Delete, storedPermissions);
    }

    [Fact]
    public async Task GrantPermission_WhenRoleIsGranted_ShouldNotChangeOtherRoles()
    {
        var admin = await _factory.CreateRoleManagerAsync();
        var targetRole = await _factory.CreateRoleWithPermissionsAsync();
        var otherRole = await _factory.CreateRoleWithPermissionsAsync();

        var grantResponse = await admin.Client.PostGrantPermissionAsync(targetRole, Permissions.Orders.Create);

        Assert.Equal(HttpStatusCode.NoContent, grantResponse.StatusCode);
        Assert.Empty(await _factory.GetPermissionsForRoleAsync(otherRole));
    }

    [Fact]
    public async Task GrantPermission_WhenRoleNameHasDifferentCase_ShouldFindRole()
    {
        var admin = await _factory.CreateRoleManagerAsync();
        var roleName = await _factory.CreateRoleWithPermissionsAsync();

        var grantResponse = await admin.Client.PostGrantPermissionAsync(roleName.ToUpperInvariant(), Permissions.Orders.Create);

        Assert.Equal(HttpStatusCode.NoContent, grantResponse.StatusCode);
        Assert.Contains(Permissions.Orders.Create, await _factory.GetPermissionsForRoleAsync(roleName));
    }

    [Fact]
    public async Task GrantPermission_WhenPermissionGranted_ShouldTakeEffectImmediately()
    {
        var admin = await _factory.CreateRoleManagerAsync();
        var roleName = await _factory.CreateRoleWithPermissionsAsync();
        var user = await _factory.LoginAuthenticatedUserAsync(await _factory.CreateUserWithRoleAsync(roleName));

        // Before grant: user cannot perform the action and gets 403 Forbidden
        var beforeResponse = await user.Client.PutUpdateCustomerProfileAsync();
        Assert.Equal(HttpStatusCode.Forbidden, beforeResponse.StatusCode);

        // Grant permission to the role
        var grantResponse = await admin.Client.PostGrantPermissionAsync(roleName, Permissions.Customers.Edit);
        Assert.Equal(HttpStatusCode.NoContent, grantResponse.StatusCode);

        // After grant: user can perform the action, but since user has no customer profile the output is 404, not 403
        var afterResponse = await user.Client.PutUpdateCustomerProfileAsync();
        Assert.Equal(HttpStatusCode.NotFound, afterResponse.StatusCode);
    }

    [Fact]
    public async Task GrantPermission_WhenRoleDoesNotExist_ShouldReturn404NotFound()
    {
        var admin = await _factory.CreateRoleManagerAsync();
        var roleName = "non-existent-role-name";

        var grantResponse = await admin.Client.PostGrantPermissionAsync(roleName, Permissions.Orders.Create);
        Assert.Equal(HttpStatusCode.NotFound, grantResponse.StatusCode);
    }

    [Theory]
    [InlineData("")] // Empty permission name
    [InlineData(" ")] // White space
    [InlineData("Permissions.Non.Existent")] // Non existent permission name
    [InlineData("permissions.orders.view")] // Permission names are case-sensitive
    public async Task GrantPermission_WhenInvalidPermissionName_ShouldReturn400BadRequestAndChangeNothing(string permissionName)
    {
        var admin = await _factory.CreateRoleManagerAsync();
        var roleName = await _factory.CreateRoleWithPermissionsAsync();

        var grantResponse = await admin.Client.PostGrantPermissionAsync(roleName, permissionName);
        Assert.Equal(HttpStatusCode.BadRequest, grantResponse.StatusCode);
        Assert.Empty(await _factory.GetPermissionsForRoleAsync(roleName));
    }

    [Fact]
    public async Task GrantPermission_WhenMissingPermissionName_ShouldReturn400BadRequest()
    {
        var admin = await _factory.CreateRoleManagerAsync();
        var roleName = await _factory.CreateRoleWithPermissionsAsync();

        // Omit permission name
        var grantResponse = await admin.Client.PostAsJsonAsync($"/api/v1/admin/roles/{Uri.EscapeDataString(roleName)}/permissions", new { });

        Assert.Equal(HttpStatusCode.BadRequest, grantResponse.StatusCode);
    }

    [Fact]
    public async Task GrantPermission_WhenSeedingDatabase_ShouldGrantAdministratorWithAllPermissions()
    {
        var grantedPermissions = await _factory.GetPermissionsForRoleAsync(Roles.Administrator);

        foreach (var permission in Permissions.All)
        {
            Assert.Contains(permission, grantedPermissions);
        }
    }
}
