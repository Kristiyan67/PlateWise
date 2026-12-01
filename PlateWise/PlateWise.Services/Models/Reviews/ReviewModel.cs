using System;
using System.Collections.Generic;
using System.Text;

namespace PlateWise.Services.Models.Reviews
{
    public class ReviewModel
    {
        public int Id { get; set; }

        public int Rating { get; set; }

        public string Comment { get; set; } = string.Empty;

        public string UserId { get; set; } = string.Empty;

        public string AuthorName { get; set; } = string.Empty;

        public DateTime CreatedOn { get; set; }
    }
}
