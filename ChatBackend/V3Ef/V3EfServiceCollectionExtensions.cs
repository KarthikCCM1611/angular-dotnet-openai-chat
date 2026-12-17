using ChatBackend.V3.Models;
using ChatBackend.V3Ef.Filters;
using ChatBackend.V3Ef.Models;
using ChatBackend.V3Ef.Persistence;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ChatBackend.V3Ef;

public static class V3EfServiceCollectionExtensions
{
    public static IServiceCollection AddV3EfChat(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment)
    {
        var connectionString = configuration.GetConnectionString("V3Chat")
            ?? throw new InvalidOperationException(
                "The ConnectionStrings:V3Chat SQL Server connection string is required.");
        services.AddDbContext<V3EfDbContext>(options => options.UseSqlServer(connectionString));
        services.AddDbContext<V3EfAuthDbContext>(
            options => options.UseSqlServer(connectionString));
        services.AddSingleton<V3EfConversationCache>();
        services.AddScoped<V3EfAuthStore>();
        services.AddScoped<V3EfConversationStore>();
        services.AddScoped<V3EfAntiforgeryFilter>();
        services.AddScoped<IPasswordHasher<V3EfUser>, PasswordHasher<V3EfUser>>();

        services.AddAuthentication()
            .AddCookie(V3EfAuthenticationDefaults.Scheme, options =>
            {
                options.Cookie.Name = isDevelopment
                    ? "chat-v3-ef-auth"
                    : "__Host-chat-v3-ef-auth";
                options.Cookie.Path = "/";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = isDevelopment
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always;
                options.ExpireTimeSpan = TimeSpan.FromHours(12);
                options.SlidingExpiration = true;
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });

        return services;
    }
}
