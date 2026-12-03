using PlateWise.Services.Models.Admin;
using PlateWise.Services.Models.Shared;
using PlateWise.Web.ViewModels.Shared;

namespace PlateWise.Web.Areas.Admin.ViewModels
{
    public class AdminUserListViewModel
    {
        public string? Search { get; set; }

        public string? CurrentUserId { get; set; }

        public PaginatedResult<AdminUserModel> Result { get; set; } = new();

        public PagingModel Paging { get; set; } = new();
    }
}
