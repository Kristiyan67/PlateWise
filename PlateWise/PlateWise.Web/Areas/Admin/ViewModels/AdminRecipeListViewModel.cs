using PlateWise.Services.Models.Recipes;
using PlateWise.Services.Models.Shared;
using PlateWise.Web.ViewModels.Shared;

namespace PlateWise.Web.Areas.Admin.ViewModels
{
    public class AdminRecipeListViewModel
    {
        public string? Search { get; set; }

        public PaginatedResult<RecipeCardModel> Result { get; set; } = new();

        public PagingModel Paging { get; set; } = new();
    }
}
