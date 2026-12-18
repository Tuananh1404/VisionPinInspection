using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace HKTMVisionMachine.UI.Converters
{
    /// <summary>true -> TrueBrush, false -> FalseBrush, null -> NullBrush (neu co, khong thi FalseBrush).</summary>
    public sealed class BoolToBrushConverter : IValueConverter
    {
        public Brush TrueBrush { get; set; }
        public Brush FalseBrush { get; set; }
        public Brush NullBrush { get; set; }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool)
            {
                return (bool)value ? TrueBrush : FalseBrush;
            }

            return NullBrush ?? FalseBrush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
