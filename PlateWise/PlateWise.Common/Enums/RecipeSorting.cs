using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;

namespace PlateWise.Common.Enums
{
    public enum RecipeSorting
    {
        [Display(Name = "Newest first")]
        Newest = 1,

        [Display(Name = "Oldest first")]
        Oldest = 2,

        [Display(Name = "Title A-Z")]
        TitleAscending = 3,

        [Display(Name = "Best rated")]
        BestRated = 4,

        [Display(Name = "Quickest first")]
        Quickest = 5
    }
}
