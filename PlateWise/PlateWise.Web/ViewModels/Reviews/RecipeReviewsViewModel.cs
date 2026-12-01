using PlateWise.Services.Models.Reviews;

namespace PlateWise.Web.ViewModels.Reviews
{
    public class RecipeReviewsViewModel
    {
        public int RecipeId { get; set; }

        public IReadOnlyList<ReviewModel> Reviews { get; set; } = new List<ReviewModel>();

        public ReviewFormModel Form { get; set; } = new();

        public string? CurrentUserId { get; set; }

        public bool IsAdministrator { get; set; }

        public bool IsAuthor { get; set; }

        public bool HasReviewed { get; set; }

        public bool IsAuthenticated => CurrentUserId != null;

        public bool CanReview => IsAuthenticated && !IsAuthor && !HasReviewed;

        public bool CanDelete(ReviewModel review) =>
            IsAuthenticated && (IsAdministrator || review.UserId == CurrentUserId);
    }
}
