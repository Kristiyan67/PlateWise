using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Services.Models.Shared;
using Xunit;

namespace PlateWise.Tests.ServiceTests
{
    public class PaginatedResultTests
    {
        [Theory]
        [InlineData(0, 9, 0)]
        [InlineData(1, 9, 1)]
        [InlineData(9, 9, 1)]
        [InlineData(10, 9, 2)]
        [InlineData(5, 0, 0)]
        public void TotalPages_RoundsUpAndHandlesZeroPageSize(int totalCount, int pageSize, int expected)
        {
            var result = new PaginatedResult<string> { TotalCount = totalCount, PageSize = pageSize };

            Assert.Equal(expected, result.TotalPages);
        }
    }
}
