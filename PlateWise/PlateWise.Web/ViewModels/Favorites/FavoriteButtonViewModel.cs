namespace PlateWise.Web.ViewModels.Favorites
{
    public class FavoriteButtonViewModel
    {
        public int RecipeId { get; set; }

        public bool IsAuthenticated { get; set; }

        public bool IsFavorite { get; set; }
    }
}
