using BookRest.Api.IntegrationTests.Common.Models;
using BookRest.Application.Common.Interfaces;
using BookRest.Domain.Constants;
using BookRest.Infrastructure.Identity.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace BookRest.Api.IntegrationTests.Infrastructure;

internal static class PermissionTestExtensions
{
    /// <summary>
    /// Creates a role and assigns permissions to it.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <param name="permissions">An array of permission names.</param>
    /// <returns>Name of the created role.</returns>
    public static async Task<string> CreateRoleWithPermissionsAsync(this BookRestWebApplicationFactory factory, params string[] permissions)
    {
        var guid = Guid.NewGuid();
        var roleName = $"role-{guid}";

        using var scope = factory.Services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var permissionService = scope.ServiceProvider.GetRequiredService<IPermissionService>();

        var roleResult = await roleManager.CreateAsync(new ApplicationRole(roleName));

        if (!roleResult.Succeeded)
        {
            var errors = string.Join(
                separator: "| ",
                values: roleResult.Errors.Select(e => e.Description));

            throw new InvalidOperationException($"Failed to create the role: {errors}");
        }

        foreach (var permission in permissions)
        {
            var grantResult = await permissionService.GrantPermissionAsync(roleName, permission);

            if (grantResult.IsFailure)
            {
                var error = grantResult.Error?.Description;
                throw new InvalidOperationException($"Failed to grant permission '{permission}': {error}");
            }
        }

        return roleName;
    }

    /// <summary>
    /// Creates a user that belongs to a randomly generated role with given permissions.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <param name="roleName">The role name.</param>
    /// <returns>The <see cref="string"/> email of created user.</returns>
    public static async Task<string> CreateUserWithRoleAsync(this BookRestWebApplicationFactory factory, string roleName)
    {
        var guid = Guid.NewGuid();
        var userName = $"user-{guid}";
        var email = $"{guid}@gmail.com";
        var password = AuthenticationHttpClientExtensions.DefaultPassword;

        using var scope = factory.Services.CreateScope();
        var identityService = scope.ServiceProvider.GetRequiredService<IIdentityService>();

        var userResult = await identityService.CreateUserAsync(userName, email, password);

        if (userResult.IsFailure)
        {
            var error = userResult.Error?.Description;
            throw new InvalidOperationException($"Failed to create the user: {error}");
        }

        var addToRoleResult = await identityService.AddToRoleAsync(userResult.Value, roleName);

        if (addToRoleResult.IsFailure)
        {
            var error = addToRoleResult.Error?.Description;
            throw new InvalidOperationException($"Failed to assign the role '{roleName}': {error}");
        }

        return email;
    }

    /// <summary>
    /// Creates a user that belongs to a randomly generated role with given permissions.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <param name="permissions">An array of permission names.</param>
    /// <returns>The <see cref="string"/> email of created user.</returns>
    public static async Task<string> CreateUserWithPermissionsAsync(this BookRestWebApplicationFactory factory, params string[] permissions)
    {
        var roleName = await factory.CreateRoleWithPermissionsAsync(permissions);

        return await factory.CreateUserWithRoleAsync(roleName);
    }

    /// <summary>
    /// Returns the list of permissions for role.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <param name="roleName">The role name.</param>
    /// <returns>An <see cref="IReadOnlyList{T}"/> carrying the permission names.</returns>
    /// <exception cref="InvalidOperationException">Thrown if the provided <paramref name="roleName"/> does not exist.</exception>
    public static async Task<IReadOnlyList<string>> GetPermissionsForRoleAsync(this BookRestWebApplicationFactory factory, string roleName)
    {
        using var scope = factory.Services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

        var role = await roleManager.FindByNameAsync(roleName);

        if (role == null)
        {
            throw new InvalidOperationException($"Role '{roleName}' does not exist.");
        }

        var claims = await roleManager.GetClaimsAsync(role);

        return claims.Where(claim => claim.Type == Permissions.ClaimType)
            .Select(claim => claim.Value)
            .ToList();
    }

    /// <summary>
    /// Registers an authenticated user with permissions for role managing.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <returns>An <see cref="AuthenticatedUser"/> containing authenticated user data.</returns>
    public static async Task<AuthenticatedUser> CreateRoleManagerAsync(this BookRestWebApplicationFactory factory)
    {
        var email = await factory.CreateUserWithPermissionsAsync(Permissions.Roles.Manage);

        return await factory.LoginAuthenticatedUserAsync(email);
    }

    /// <summary>
    /// Creates a user with permission to view customers.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <returns>The instance of <see cref="AuthenticatedUser"/>.</returns>
    public static async Task<AuthenticatedUser> CreateCustomerViewerAsync(this BookRestWebApplicationFactory factory)
    {
        var email = await factory.CreateUserWithPermissionsAsync(Permissions.Customers.View);
        return await factory.LoginAuthenticatedUserAsync(email);
    }

    /// <summary>
    /// Creates a user with permission to view owners.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <returns>The instance of <see cref="AuthenticatedUser"/>.</returns>
    public static async Task<AuthenticatedUser> CreateOwnerViewerAsync(this BookRestWebApplicationFactory factory)
    {
        var email = await factory.CreateUserWithPermissionsAsync(Permissions.Owners.View);
        return await factory.LoginAuthenticatedUserAsync(email);
    }
}
