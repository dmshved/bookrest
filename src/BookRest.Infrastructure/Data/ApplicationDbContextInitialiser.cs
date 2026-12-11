// See Database Initialisation Strategies at https://jasontaylor.dev/ef-core-database-initialisation-strategies/
// See Applying Migrations at https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying?tabs=dotnet-core-cli
// Currently Eearly Development strategy

using System.Security.Claims;
using BookRest.Application.Common.Interfaces;
using BookRest.Application.Common.Interfaces.Repositories;
using BookRest.Domain.Constants;
using BookRest.Domain.Entities;
using BookRest.Domain.ValueObjects;
using BookRest.Infrastructure.Identity.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BookRest.Infrastructure.Data;

public static class InitialiserExtensions
{
    public static async Task InitialiseDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();

        var initialiser = scope.ServiceProvider.GetRequiredService<ApplicationDbContextInitialiser>();

        await initialiser.InitialiseAsync();
        await initialiser.SeedAsync();
    }
}

public class ApplicationDbContextInitialiser
{
    private readonly ILogger<ApplicationDbContextInitialiser> _logger;
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly ICustomerRepository _customerRepository;
    private readonly IOwnerRepository _ownerRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ApplicationDbContextInitialiser(
            ILogger<ApplicationDbContextInitialiser> logger,
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            ICustomerRepository customerRepository,
            IOwnerRepository ownerRepository,
            IUnitOfWork unitOfWork)
    {
        _logger = logger;
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
        _customerRepository = customerRepository;
        _ownerRepository = ownerRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task InitialiseAsync()
    {
        try
        {
            await _context.Database.EnsureDeletedAsync();
            await _context.Database.EnsureCreatedAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occured while initialising the database.");
            throw;
        }
    }

    public async Task SeedAsync()
    {
        try
        {
            await TrySeedAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occured while seeding the database.");
            throw;
        }
    }

    public async Task TrySeedAsync()
    {
        // Default roles
        foreach (var role in Roles.All())
        {
            if (!await _roleManager.RoleExistsAsync(role))
            {
                await _roleManager.CreateAsync(new ApplicationRole(role));
            }
        }

        // Default administrator
        var administrator = new ApplicationUser { UserName = "administrator@localhost", Email = "administrator@localhost" };
        if (await _userManager.FindByNameAsync(administrator.UserName) == null)
        {
            await _userManager.CreateAsync(administrator, "Administrator1!");
            if (!string.IsNullOrWhiteSpace(Roles.Administrator))
            {
                await _userManager.AddToRolesAsync(administrator, new[] { Roles.Administrator });
            }
        }

        // Default customer
        var customer = new ApplicationUser { UserName = "customer@localhost", Email = "customer@localhost.com" };
        if (await _userManager.FindByNameAsync(customer.UserName) == null)
        {
            await _userManager.CreateAsync(customer, "Password1!");
            if (!string.IsNullOrWhiteSpace(Roles.Customer))
            {
                await _userManager.AddToRolesAsync(customer, new[] { Roles.Customer });
            }

            var emailResult = Email.Create(customer.Email);

            if (emailResult.IsFailure)
            {
                throw new InvalidOperationException("Failed to create an email for default customer.");
            }

            var email = emailResult.Value;
            var customerEntity = Customer.Create(customer.Id, customer.UserName, email);

            _customerRepository.Add(customerEntity);
            await _unitOfWork.SaveChangesAsync();
        }

        // Default owner
        var owner = new ApplicationUser { UserName = "owner@localhost", Email = "owner@localhost.com" };
        if (await _userManager.FindByNameAsync(owner.UserName) == null)
        {
            await _userManager.CreateAsync(owner, "Password1!");
            if (!string.IsNullOrWhiteSpace(Roles.Owner))
            {
                await _userManager.AddToRolesAsync(owner, new[] { Roles.Owner });
            }

            var emailResult = Email.Create(owner.Email);

            if (emailResult.IsFailure)
            {
                throw new InvalidOperationException("Failed to create an email for default owner.");
            }

            var email = emailResult.Value;
            var ownerEntity = Owner.Create(owner.Id, owner.UserName, email);

            _ownerRepository.Add(ownerEntity);
            await _unitOfWork.SaveChangesAsync();
        }

        // Administrator permissions
        await GrantAsync(Roles.Administrator, Permissions.All);

        // Owner permissions
        await GrantAsync(Roles.Owner,
        [
            Permissions.Owners.Edit,
            Permissions.Owners.ViewSelf,
            Permissions.Restaurants.View,
            Permissions.Restaurants.Create,
            Permissions.Restaurants.Edit,
            Permissions.Orders.View,
            Permissions.Orders.Edit
        ]);

        // Customer permissions
        await GrantAsync(Roles.Customer,
        [
            Permissions.Customers.Edit,
            Permissions.Customers.ViewSelf,
            Permissions.Restaurants.View,
            Permissions.Orders.View,
            Permissions.Orders.Create
        ]);
    }

    private async Task GrantAsync(string roleName, IEnumerable<string> permissions)
    {
        var role = await _roleManager.FindByNameAsync(roleName);

        if (role == null)
        {
            throw new InvalidOperationException($"Role '{roleName}' was not found.");
        }

        var existingClaims = await _roleManager.GetClaimsAsync(role);

        foreach (var permission in permissions)
        {
            if (existingClaims.Any(claim =>
                    claim.Type == Permissions.ClaimType &&
                    claim.Value == permission))
            {
                // Skip if permission is already persisted
                continue;
            }

            var result = await _roleManager.AddClaimAsync(role, new Claim(Permissions.ClaimType, permission));

            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Cannot grant permission '{permission}' to the role '{roleName}'.");
            }
        }
    }
}
