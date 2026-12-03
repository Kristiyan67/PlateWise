using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Services.Models.Admin;
using PlateWise.Services.Models.Shared;

namespace PlateWise.Services.Contracts
{
    public interface IAdminUserService
    {
        Task<PaginatedResult<AdminUserModel>> GetUsersAsync(string? search, int page, int pageSize);

        Task<bool> SetAdministratorAsync(string userId, bool isAdministrator, string actingUserId);
    }
}
