using PlateWise.Services.Models.Recipes;
using PlateWise.Services.Models.Shared;
using PlateWise.Web.ViewModels.Shared;

namespace PlateWise.Web.ViewModels.Favorites
{
    public class FavoritesListViewModel
    {
        public PaginatedResult<RecipeCardModel> Result { get; set; } = new();

        public PagingModel Paging { get; set; } = new();
    }
}
