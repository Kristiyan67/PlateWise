using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Web.ViewModels.Shared;
using Xunit;

namespace PlateWise.Tests.ViewModelTests
{
    public class PagingModelTests
    {
        [Fact]
        public void RouteForPage_KeepsFiltersAndSetsPageWithoutChangingTheOriginal()
        {
            var paging = new PagingModel
            {
                RouteValues = new Dictionary<string, string> { ["search"] = "soup" }
            };

            var values = paging.RouteForPage(3);

            Assert.Equal("soup", values["search"]);
            Assert.Equal("3", values["page"]);
            Assert.False(paging.RouteValues.ContainsKey("page"));
        }

        [Theory]
        [InlineData(1, 3, false, true)]
        [InlineData(2, 3, true, true)]
        [InlineData(3, 3, true, false)]
        [InlineData(1, 1, false, false)]
        public void HasPreviousAndHasNext_FollowTheCurrentPage(int current, int total, bool hasPrevious, bool hasNext)
        {
            var paging = new PagingModel { CurrentPage = current, TotalPages = total };

            Assert.Equal(hasPrevious, paging.HasPrevious);
            Assert.Equal(hasNext, paging.HasNext);
        }
    }
}
