using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Services.Models.Admin;

namespace PlateWise.Services.Contracts
{
    public interface IAdminDashboardService
    {
        Task<AdminDashboardModel> GetStatsAsync();
    }
}
