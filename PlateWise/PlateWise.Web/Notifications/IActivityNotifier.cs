namespace PlateWise.Web.Notifications
{
    public interface IActivityNotifier
    {
        Task ReviewAddedAsync(int recipeId, string reviewerId, int rating);

        Task FavoriteAddedAsync(int recipeId, string userId);
    }
}
