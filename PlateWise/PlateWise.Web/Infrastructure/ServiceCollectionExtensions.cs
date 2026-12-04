using PlateWise.Services.Contracts;
using PlateWise.Services.Implementations;
using PlateWise.Web.Notifications;

namespace PlateWise.Web.Infrastructure
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            services.AddScoped<IRecipeService, RecipeService>();
            services.AddScoped<ICategoryService, CategoryService>();
            services.AddScoped<IIngredientService, IngredientService>();
            services.AddScoped<IReviewService, ReviewService>();
            services.AddScoped<IFavoriteService, FavoriteService>();
            services.AddScoped<IMealPlanService, MealPlanService>();
            services.AddScoped<IAdminCategoryService, AdminCategoryService>();
            services.AddScoped<IAdminUserService, AdminUserService>();
            services.AddScoped<IAdminDashboardService, AdminDashboardService>();
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<IActivityNotifier, SignalRActivityNotifier>();

            return services;
        }
    }
}
