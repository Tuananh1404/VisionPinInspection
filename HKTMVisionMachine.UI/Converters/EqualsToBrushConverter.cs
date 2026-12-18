using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace HKTMVisionMachine.UI.Converters
{
    /// <summary>Gia tri bang ConverterParameter -> ActiveBrush, nguoc lai -> InactiveBrush. Dung cho tab menu dang chon.</summary>
    public sealed class EqualsToBrushConverter : IValueConverter
    {
        public Brush ActiveBrush { get; set; }
        public Brush InactiveBrush { get; set; }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool isActive = value != null && parameter != null
                && string.Equals(value.ToString(), parameter.ToString(), StringComparison.OrdinalIgnoreCase);
            return isActive ? ActiveBrush : InactiveBrush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
