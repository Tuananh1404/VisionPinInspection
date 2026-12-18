using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using HKTMVisionMachine.Domain.Enums;

namespace HKTMVisionMachine.UI.Converters
{
    public sealed class ConnectionStatusToBrushConverter : IValueConverter
    {
        public Brush ConnectedBrush { get; set; }
        public Brush ConnectingBrush { get; set; }
        public Brush DisconnectedBrush { get; set; }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var status = value is ConnectionStatus ? (ConnectionStatus)value : ConnectionStatus.Disconnected;
            if (status == ConnectionStatus.Connected)
            {
                return ConnectedBrush;
            }

            if (status == ConnectionStatus.Connecting && ConnectingBrush != null)
            {
                return ConnectingBrush;
            }

            return DisconnectedBrush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
