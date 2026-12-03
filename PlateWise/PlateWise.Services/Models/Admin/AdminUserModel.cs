using System;
using System.Collections.Generic;
using System.Text;

namespace PlateWise.Services.Models.Admin
{
    public class AdminUserModel
    {
        public string Id { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public DateTime CreatedOn { get; set; }

        public int RecipesCount { get; set; }

        public bool IsAdministrator { get; set; }
    }
}
