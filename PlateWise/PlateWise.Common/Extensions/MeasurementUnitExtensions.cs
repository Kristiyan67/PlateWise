using System;
using System.Collections.Generic;
using System.Text;
using PlateWise.Common.Enums;

namespace PlateWise.Common.Extensions
{
    public static class MeasurementUnitExtensions
    {
        public static string ToShortText(this MeasurementUnit unit) => unit switch
        {
            MeasurementUnit.Gram => "g",
            MeasurementUnit.Kilogram => "kg",
            MeasurementUnit.Milliliter => "ml",
            MeasurementUnit.Liter => "l",
            MeasurementUnit.Teaspoon => "tsp",
            MeasurementUnit.Tablespoon => "tbsp",
            MeasurementUnit.Cup => "cup",
            MeasurementUnit.Piece => "pc",
            MeasurementUnit.Pinch => "pinch",
            _ => unit.ToString().ToLowerInvariant()
        };
    }
}
