using Auth.Api.Database;
using Microsoft.EntityFrameworkCore;

namespace Auth.Api.Extensions;

public static class DatabaseExtensions
{
    public static async Task ApplyMigrationsAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        await using var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        
        await using  var identityDbContext = scope.ServiceProvider.GetRequiredService<ApplicationIdentityDbContext>();
        
        

        try
        {
            await dbContext.Database.MigrateAsync();
            app.Logger.LogInformation("Database migrations applied successfully.");
            
            await identityDbContext.Database.MigrateAsync();
            app.Logger.LogInformation("Identity Database migrations applied successfully.");


        }
        catch (Exception ex)
        {
            app.Logger.LogError(ex, "Database migration failed.");
            throw;
        }

    }
}