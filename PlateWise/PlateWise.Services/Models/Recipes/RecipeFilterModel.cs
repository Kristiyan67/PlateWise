using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;
using PlateWise.Common.Constants;
using PlateWise.Common.Enums;

namespace PlateWise.Services.Models.Recipes
{
    public class RecipeFilterModel
    {
        [StringLength(ValidationConstants.RecipeFilter.SearchMaxLength)]
        public string? Search { get; set; }

        [Range(1, int.MaxValue)]
        public int? CategoryId { get; set; }

        public Difficulty? Difficulty { get; set; }

        [Range(1, ValidationConstants.Recipe.MaxMinutes)]
        public int? MaxMinutes { get; set; }

        public RecipeSorting Sort { get; set; } = RecipeSorting.Newest;

        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = ValidationConstants.Paging.DefaultPageSize;
    }
}
