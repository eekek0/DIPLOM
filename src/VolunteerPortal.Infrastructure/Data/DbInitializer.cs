using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VolunteerPortal.Domain;
using VolunteerPortal.Infrastructure.Options;

namespace VolunteerPortal.Infrastructure.Data;

public static class DbInitializer
{
    public static readonly Guid PortalSettingsId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var db = provider.GetRequiredService<AppDbContext>();
        var seed = provider.GetRequiredService<IOptions<SeedAdminOptions>>().Value;

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role).ConfigureAwait(false))
                await roleManager.CreateAsync(new IdentityRole(role)).ConfigureAwait(false);
        }

        if (!await db.PortalSettings.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            db.PortalSettings.Add(new PortalSettings { Id = PortalSettingsId });
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        if (string.IsNullOrWhiteSpace(seed.Email) || string.IsNullOrWhiteSpace(seed.Password))
            return;

        var admin = await userManager.FindByEmailAsync(seed.Email).ConfigureAwait(false);
        if (admin is not null)
            return;

        admin = new ApplicationUser
        {
            UserName = seed.Email,
            Email = seed.Email,
            EmailConfirmed = true,
            UserType = UserType.Employee,
            FirstName = "Admin",
            LastName = "User",
            EmployeePosition = "Administrator"
        };
        var create = await userManager.CreateAsync(admin, seed.Password).ConfigureAwait(false);
        if (!create.Succeeded)
            throw new InvalidOperationException("Failed to seed admin: " +
                                                string.Join("; ", create.Errors.Select(e => e.Description)));

        await userManager.AddToRoleAsync(admin, Roles.Administrator).ConfigureAwait(false);
    }
}
