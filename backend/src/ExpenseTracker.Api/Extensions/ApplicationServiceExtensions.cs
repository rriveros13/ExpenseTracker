using ExpenseTracker.Application.Auth;
using ExpenseTracker.Application.Categories;
using ExpenseTracker.Application.Expenses;
using ExpenseTracker.Application.Users;

namespace ExpenseTracker.Api.Extensions;

internal static class ApplicationServiceExtensions
{
    /// <summary>Registers the use-case services. Application has no DI dependency, so wiring lives in the composition root.</summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<UserService>();
        services.AddScoped<AuthService>();
        services.AddScoped<ExpenseService>();
        services.AddScoped<CategoryService>();

        return services;
    }
}
