using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;
using PlateWise.Common.Constants;

namespace PlateWise.Services.Models.Admin
{
    public class CategoryFormModel
    {
        [Required]
        [StringLength(
            ValidationConstants.Category.NameMaxLength,
            MinimumLength = ValidationConstants.Category.NameMinLength)]
        public string Name { get; set; } = string.Empty;

        [StringLength(ValidationConstants.Category.DescriptionMaxLength)]
        public string? Description { get; set; }
    }
}
