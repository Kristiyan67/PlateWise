using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PlateWise.Common.Constants;
using PlateWise.Data;
using PlateWise.Services.Contracts;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Models.Admin;
using PlateWise.Services.Models.Shared;

namespace PlateWise.Services.Implementations
{
    public class AdminUserService : IAdminUserService
    {
        private readonly PlateWiseDbContext context;

        public AdminUserService(PlateWiseDbContext context)
        {
            this.context = context;
        }

        public async Task<PaginatedResult<AdminUserModel>> GetUsersAsync(string? search, int page, int pageSize)
        {
            pageSize = Math.Clamp(pageSize, 1, ValidationConstants.Paging.MaxPageSize);

            var query = context.Users.AsNoTracking();

            var term = search?.Trim();
            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(u =>
                    u.DisplayName.Contains(term)
                    || (u.Email != null && u.Email.Contains(term)));
            }

            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var adminIds = await GetAdministratorIdsAsync();

            var items = await query
                .OrderBy(u => u.DisplayName)
                .ThenBy(u => u.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new AdminUserModel
                {
                    Id = u.Id,
                    DisplayName = u.DisplayName,
                    Email = u.Email ?? string.Empty,
                    CreatedOn = u.CreatedOn,
                    RecipesCount = u.Recipes.Count,
                    IsAdministrator = adminIds.Contains(u.Id)
                })
                .ToListAsync();

            return new PaginatedResult<AdminUserModel>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<bool> SetAdministratorAsync(string userId, bool isAdministrator, string actingUserId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);
            ArgumentException.ThrowIfNullOrWhiteSpace(actingUserId);

            if (userId == actingUserId)
            {
                throw new BusinessRuleException("You can't change your own role.");
            }

            var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return false;
            }

            var adminRoleId = await context.Roles
                .Where(r => r.Name == RoleNames.Administrator)
                .Select(r => r.Id)
                .FirstOrDefaultAsync();

            if (adminRoleId == null)
            {
                throw new InvalidOperationException("The Administrator role has not been seeded.");
            }

            var link = await context.UserRoles
                .FirstOrDefaultAsync(ur => ur.UserId == userId && ur.RoleId == adminRoleId);

            if (isAdministrator && link == null)
            {
                context.UserRoles.Add(new IdentityUserRole<string> { UserId = userId, RoleId = adminRoleId });
            }
            else if (!isAdministrator && link != null)
            {
                context.UserRoles.Remove(link);
            }
            else
            {
                return true;
            }

            user.SecurityStamp = Guid.NewGuid().ToString();

            await context.SaveChangesAsync();
            return true;
        }

        private async Task<List<string>> GetAdministratorIdsAsync()
        {
            return await context.UserRoles
                .Join(
                    context.Roles.Where(r => r.Name == RoleNames.Administrator),
                    ur => ur.RoleId,
                    r => r.Id,
                    (ur, _) => ur.UserId)
                .ToListAsync();
        }
    }
}
