using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;
using PlateWise.Common.Constants;

namespace PlateWise.Services.Models.Reviews
{
    public class ReviewFormModel
    {
        [Range(ValidationConstants.Review.MinRating, ValidationConstants.Review.MaxRating)]
        public int Rating { get; set; } = ValidationConstants.Review.MaxRating;

        [Required]
        [StringLength(
            ValidationConstants.Review.CommentMaxLength,
            MinimumLength = ValidationConstants.Review.CommentMinLength)]
        public string Comment { get; set; } = string.Empty;
    }
}
