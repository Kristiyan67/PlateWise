using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PlateWise.Data;

namespace PlateWise.Tests.Helpers
{
    public static class TestDbContextFactory
    {
        public static PlateWiseDbContext Create()
        {
            var options = new DbContextOptionsBuilder<PlateWiseDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new PlateWiseDbContext(options);
        }
    }
}
