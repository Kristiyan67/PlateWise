using PlateWise.Services.Models.Recipes;
using PlateWise.Services.Models.Shared;
using PlateWise.Web.ViewModels.Shared;

namespace PlateWise.Web.ViewModels.Recipes
{
    public class RecipeListViewModel
    {
        public RecipeFilterModel Filter { get; set; } = new();

        public PaginatedResult<RecipeCardModel> Result { get; set; } = new();

        public IReadOnlyList<LookupItemModel> Categories { get; set; } = new List<LookupItemModel>();

        public PagingModel Paging { get; set; } = new();
    }
}
