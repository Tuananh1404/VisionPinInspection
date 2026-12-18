using System;
using System.Globalization;
using System.Windows.Data;
using HKTMVisionMachine.Domain.Enums;

namespace HKTMVisionMachine.UI.Converters
{
    public sealed class ConnectionStatusToGlyphConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is ConnectionStatus && (ConnectionStatus)value == ConnectionStatus.Connecting ? "◌" : "●";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
