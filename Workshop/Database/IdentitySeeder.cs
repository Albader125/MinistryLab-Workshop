using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MinistryLab.Data;

namespace MinistryLab.Database;

public static class IdentitySeeder
{
    private static readonly string[] Roles = ["Employee", "Approver", "Finance", "Admin"];
    private const string StaffDomain = "ministrylab.local";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, IHostEnvironment environment)
    {
        await SeedRolesAndAdmin(services, configuration);
        // Staff sign-ins with shared starting passwords are a local classroom convenience, never for deployment.
        if (environment.IsDevelopment()) await SeedStaffAccounts(services, configuration);
    }

    private static async Task SeedRolesAndAdmin(IServiceProvider services, IConfiguration configuration)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<int>>>();
        foreach (var role in Roles)
        {
            if (await roleManager.RoleExistsAsync(role)) continue;
            var result = await roleManager.CreateAsync(new IdentityRole<int>(role));
            if (!result.Succeeded)
                throw new InvalidOperationException($"Could not create Identity role '{role}': {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var adminRole = await roleManager.FindByNameAsync("Admin")
            ?? throw new InvalidOperationException("The Admin Identity role was not created.");
        var adminExists = (await userManager.GetUsersInRoleAsync("Admin")).Count > 0;
        if (adminExists) return;

        var email = configuration["Identity:BootstrapAdmin:Email"];
        var password = configuration["Identity:BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Configure Identity:BootstrapAdmin:Email and Identity:BootstrapAdmin:Password using user secrets or environment variables to create the first administrator.");

        email = email.Trim();

        // Check if user with this email already exists
        var existingUser = await userManager.FindByEmailAsync(email);
        ApplicationUser admin;

        if (existingUser is not null)
        {
            admin = existingUser;
            // Ensure user is in Admin role if not already
            if (!await userManager.IsInRoleAsync(admin, adminRole.Name!))
            {
                var assigned = await userManager.AddToRoleAsync(admin, adminRole.Name!);
                if (!assigned.Succeeded)
                    throw new InvalidOperationException($"Could not assign the Admin role: {string.Join("; ", assigned.Errors.Select(error => error.Description))}");
            }
            return;
        }

        // Create new admin user
        admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };
        var created = await userManager.CreateAsync(admin, password);
        if (!created.Succeeded)
            throw new InvalidOperationException($"Could not create the bootstrap administrator: {string.Join("; ", created.Errors.Select(error => error.Description))}");

        var roleAssignment = await userManager.AddToRoleAsync(admin, adminRole.Name!);
        if (!roleAssignment.Succeeded)
        {
            await userManager.DeleteAsync(admin);
            throw new InvalidOperationException($"Could not assign the Admin role: {string.Join("; ", roleAssignment.Errors.Select(error => error.Description))}");
        }
    }

    /// <summary>Creates one sign-in for each Person that has none, linked so the workspace can resolve department and role.</summary>
    private static async Task SeedStaffAccounts(IServiceProvider services, IConfiguration configuration)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(IdentitySeeder).FullName!);
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var db = services.GetRequiredService<WorkshopIdentityDbContext>();
        var people = await db.Set<PersonIdentityReference>().AsNoTracking()
            .Where(person => !db.Users.Any(user => user.PersonId == person.Id))
            .OrderBy(person => person.Id).ToListAsync();

        foreach (var person in people)
        {
            if (person.Role is not ("Employee" or "Approver" or "Finance")) continue;

            var passwordKey = $"Identity:Bootstrap{person.Role}:Password";
            var password = configuration[passwordKey];
            if (string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("No sign-in was created for person {PersonId}: {PasswordKey} is not configured.", person.Id, passwordKey);
                continue;
            }

            var email = StaffEmail(person.Name, person.Id);
            if (await userManager.FindByEmailAsync(email) is not null)
                email = $"staff{person.Id}@{StaffDomain}"; // Two people can share a name.

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                PersonId = person.Id
            };
            var created = await userManager.CreateAsync(user, password);
            if (!created.Succeeded)
                throw new InvalidOperationException($"Could not create the account '{email}': {string.Join("; ", created.Errors.Select(error => error.Description))}");

            var assigned = await userManager.AddToRoleAsync(user, person.Role);
            if (!assigned.Succeeded)
            {
                await userManager.DeleteAsync(user);
                throw new InvalidOperationException($"Could not assign the {person.Role} role to '{email}': {string.Join("; ", assigned.Errors.Select(error => error.Description))}");
            }
            logger.LogInformation("Created {Role} sign-in {Email}.", person.Role, email);
        }
    }

    // "Maya Nouri" becomes maya.nouri; names without Latin letters fall back to the person ID.
    private static string StaffEmail(string name, int personId)
    {
        var parts = name.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => string.Concat(part.Where(char.IsAsciiLetterOrDigit)))
            .Where(part => part.Length > 0);
        var local = string.Join('.', parts);
        return $"{(local.Length > 0 ? local : $"staff{personId}")}@{StaffDomain}";
    }
}
