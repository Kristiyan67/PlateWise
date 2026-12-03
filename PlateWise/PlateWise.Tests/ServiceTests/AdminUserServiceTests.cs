using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PlateWise.Common.Constants;
using PlateWise.Data;
using PlateWise.Data.Models;
using PlateWise.Services.Exceptions;
using PlateWise.Services.Implementations;
using PlateWise.Tests.Helpers;
using Xunit;

namespace PlateWise.Tests.ServiceTests
{
    public class AdminUserServiceTests : IDisposable
    {
        private readonly PlateWiseDbContext context;
        private readonly AdminUserService service;

        public AdminUserServiceTests()
        {
            context = TestDbContextFactory.Create();
            service = new AdminUserService(context);
        }

        //  GetUsersAsync

        [Fact]
        public async Task GetUsersAsync_ReturnsUsersSortedWithRolesAndRecipeCounts()
        {
            var adminRole = await AddAdminRoleAsync();
            var boris = await TestSeed.AddUserAsync(context, "Boris");
            var anna = await TestSeed.AddUserAsync(context, "Anna");
            await MakeAdministratorAsync(anna, adminRole);
            var category = await TestSeed.AddCategoryAsync(context);
            await TestSeed.AddRecipeAsync(context, anna, category, "Anna's recipe");

            var result = await service.GetUsersAsync(null, 1, 10);

            Assert.Equal(new[] { "Anna", "Boris" }, result.Items.Select(u => u.DisplayName));
            Assert.True(result.Items[0].IsAdministrator);
            Assert.Equal(1, result.Items[0].RecipesCount);
            Assert.False(result.Items[1].IsAdministrator);
            Assert.Equal(boris.Id, result.Items[1].Id);
        }

        [Fact]
        public async Task GetUsersAsync_WithoutAdministratorRole_ReturnsNoAdministrators()
        {
            await TestSeed.AddUserAsync(context, "Anna");

            var result = await service.GetUsersAsync(null, 1, 10);

            Assert.All(result.Items, u => Assert.False(u.IsAdministrator));
        }

        [Fact]
        public async Task GetUsersAsync_SearchMatchesDisplayNameAndEmail()
        {
            await TestSeed.AddUserAsync(context, "Anna");
            await TestSeed.AddUserAsync(context, "Boris");

            var byName = await service.GetUsersAsync("Ann", 1, 10);
            var byEmail = await service.GetUsersAsync("Boris@test", 1, 10);

            Assert.Equal("Anna", Assert.Single(byName.Items).DisplayName);
            Assert.Equal("Boris", Assert.Single(byEmail.Items).DisplayName);
        }

        [Fact]
        public async Task GetUsersAsync_PaginatesAndClampsPage()
        {
            for (var i = 1; i <= 3; i++)
            {
                await TestSeed.AddUserAsync(context, $"User{i}");
            }

            var result = await service.GetUsersAsync(null, page: 99, pageSize: 2);

            Assert.Equal(2, result.Page);
            Assert.Single(result.Items);
            Assert.Equal(3, result.TotalCount);
            Assert.Equal(2, result.TotalPages);
        }

        //  SetAdministratorAsync

        [Fact]
        public async Task SetAdministratorAsync_Promote_AddsRoleAndChangesSecurityStamp()
        {
            var role = await AddAdminRoleAsync();
            var acting = await TestSeed.AddUserAsync(context, "Acting");
            var target = await TestSeed.AddUserAsync(context, "Target");
            var stampBefore = target.SecurityStamp;

            var result = await service.SetAdministratorAsync(target.Id, true, acting.Id);

            Assert.True(result);
            Assert.True(await context.UserRoles.AnyAsync(ur => ur.UserId == target.Id && ur.RoleId == role.Id));
            Assert.NotEqual(stampBefore, (await context.Users.SingleAsync(u => u.Id == target.Id)).SecurityStamp);
        }

        [Fact]
        public async Task SetAdministratorAsync_Demote_RemovesRole()
        {
            var role = await AddAdminRoleAsync();
            var acting = await TestSeed.AddUserAsync(context, "Acting");
            var target = await TestSeed.AddUserAsync(context, "Target");
            await MakeAdministratorAsync(target, role);

            var result = await service.SetAdministratorAsync(target.Id, false, acting.Id);

            Assert.True(result);
            Assert.Empty(context.UserRoles);
        }

        [Fact]
        public async Task SetAdministratorAsync_WhenAlreadyInRequestedState_ChangesNothing()
        {
            await AddAdminRoleAsync();
            var acting = await TestSeed.AddUserAsync(context, "Acting");
            var target = await TestSeed.AddUserAsync(context, "Target");
            var stampBefore = target.SecurityStamp;

            var result = await service.SetAdministratorAsync(target.Id, false, acting.Id);

            Assert.True(result);
            Assert.Empty(context.UserRoles);
            Assert.Equal(stampBefore, (await context.Users.SingleAsync(u => u.Id == target.Id)).SecurityStamp);
        }

        [Fact]
        public async Task SetAdministratorAsync_OnYourself_ThrowsBusinessRuleException()
        {
            await AddAdminRoleAsync();
            var acting = await TestSeed.AddUserAsync(context, "Acting");

            await Assert.ThrowsAsync<BusinessRuleException>(
                () => service.SetAdministratorAsync(acting.Id, false, acting.Id));
        }

        [Fact]
        public async Task SetAdministratorAsync_ForMissingUser_ReturnsFalse()
        {
            await AddAdminRoleAsync();

            Assert.False(await service.SetAdministratorAsync("missing", true, "acting"));
        }

        [Fact]
        public async Task SetAdministratorAsync_WithoutSeededRole_ThrowsInvalidOperationException()
        {
            var acting = await TestSeed.AddUserAsync(context, "Acting");
            var target = await TestSeed.AddUserAsync(context, "Target");

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.SetAdministratorAsync(target.Id, true, acting.Id));
        }

        //  helpers

        private async Task<IdentityRole> AddAdminRoleAsync()
        {
            var role = new IdentityRole(RoleNames.Administrator)
            {
                NormalizedName = RoleNames.Administrator.ToUpperInvariant()
            };

            context.Roles.Add(role);
            await context.SaveChangesAsync();
            return role;
        }

        private async Task MakeAdministratorAsync(ApplicationUser user, IdentityRole role)
        {
            context.UserRoles.Add(new IdentityUserRole<string> { UserId = user.Id, RoleId = role.Id });
            await context.SaveChangesAsync();
        }

        public void Dispose() => context.Dispose();
    }
}
