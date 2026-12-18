using Microsoft.AspNetCore.Identity;

namespace PavingServiceManagement.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services, bool development)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        foreach (var role in new[] { "Customer", "Employee", "Administrator" })
            if (!await roles.RoleExistsAsync(role))
                Check(await roles.CreateAsync(new IdentityRole(role)));

        if (development)
        {
            // These fictional accounts exist only in a local classroom database.
            await CreateAccount("admin@example.com", "Administrator", "Paving123!");
            await CreateAccount("employee@example.com", "Employee", "Paving123!");
            await CreateAccount("customer@example.com", "Customer", "Paving123!");
        }
        else
        {
            // On a host, staff accounts are provisioned with private settings.
            // Never promote an existing customer based on an email match.
            var config = services.GetRequiredService<IConfiguration>();
            foreach (var role in new[] { "Administrator", "Employee" })
            {
                var email = config[$"Staff:{role}:Email"];
                var password = config[$"Staff:{role}:Password"];
                if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password))
                    await CreateAccount(email, role, password);
            }
        }

        async Task CreateAccount(string email, string role, string password)
        {
            var user = await users.FindByEmailAsync(email);
            if (user != null)
            {
                if (!await users.IsInRoleAsync(user, role))
                    throw new InvalidOperationException("A configured account already has a different role.");
                return;
            }
            user = new IdentityUser { UserName = email, Email = email };
            Check(await users.CreateAsync(user, password));
            Check(await users.AddToRoleAsync(user, role));
        }
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
