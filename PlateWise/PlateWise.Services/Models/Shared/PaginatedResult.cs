using System;
using System.Collections.Generic;
using System.Text;

namespace PlateWise.Services.Models.Shared
{
    public class PaginatedResult<T>
    {
        public IReadOnlyList<T> Items { get; set; } = new List<T>();

        public int Page { get; set; } = 1;

        public int PageSize { get; set; }

        public int TotalCount { get; set; }

        public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    }
}
