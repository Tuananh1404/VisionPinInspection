using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace HKTMVisionMachine.UI.Converters
{
    /// <summary>So (do cao) -> Thickness(0,0,0,so). Dung de dat duong muc tieu tren bieu do.</summary>
    public sealed class BottomMarginConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            double bottom = value is double ? (double)value : 0;
            return new Thickness(0, 0, 0, Math.Max(0, bottom));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
