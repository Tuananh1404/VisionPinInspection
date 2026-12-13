using System;

namespace HVisionMachine.Application.Models
{
    public enum GmesDirection
    {
        Sent,
        Received,
        Info,
        Error
    }

    /// <summary>Mot dong trong nhat ky GMES (ban tin gui/nhan hoac su kien ket noi).</summary>
    public sealed class GmesMessage
    {
        public GmesMessage(DateTime time, GmesDirection direction, string text)
        {
            Time = time;
            Direction = direction;
            Text = text ?? string.Empty;
        }

        public DateTime Time { get; }
        public GmesDirection Direction { get; }
        public string Text { get; }
    }
}
