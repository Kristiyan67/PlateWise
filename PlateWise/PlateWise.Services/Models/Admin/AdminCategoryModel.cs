using System;
using System.Collections.Generic;
using System.Text;

namespace PlateWise.Services.Models.Admin
{
    public class AdminCategoryModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public int RecipesCount { get; set; }
    }
}
