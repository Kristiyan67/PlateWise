using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Common.Enums;
using PlateWise.Common.Extensions;
using Xunit;

namespace PlateWise.Tests.ServiceTests
{
    public class MeasurementUnitExtensionsTests
    {
        [Theory]
        [InlineData(MeasurementUnit.Gram, "g")]
        [InlineData(MeasurementUnit.Kilogram, "kg")]
        [InlineData(MeasurementUnit.Milliliter, "ml")]
        [InlineData(MeasurementUnit.Liter, "l")]
        [InlineData(MeasurementUnit.Teaspoon, "tsp")]
        [InlineData(MeasurementUnit.Tablespoon, "tbsp")]
        [InlineData(MeasurementUnit.Cup, "cup")]
        [InlineData(MeasurementUnit.Piece, "pc")]
        [InlineData(MeasurementUnit.Pinch, "pinch")]
        public void ToShortText_ReturnsTheAbbreviation(MeasurementUnit unit, string expected)
        {
            Assert.Equal(expected, unit.ToShortText());
        }

        [Fact]
        public void ToShortText_ForUnknownValue_FallsBackToLowercaseName()
        {
            Assert.Equal("99", ((MeasurementUnit)99).ToShortText());
        }
    }
}
