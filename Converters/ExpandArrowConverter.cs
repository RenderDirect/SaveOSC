using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace SaveOSC
{

    ///<see cref="bool"/> (IsExpanded) set rotation angle in degrees for the category expanded arrow: 0° when collapsed, 90° when expanded.
    public class ExpandArrowConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            bool expanded = value is bool b && b;
            return expanded ? 90.0 : 0.0;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}
