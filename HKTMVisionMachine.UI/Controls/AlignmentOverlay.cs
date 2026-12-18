using System;
using System.Windows;
using System.Windows.Media;

namespace HKTMVisionMachine.UI.Controls
{
    public class AlignmentOverlay : FrameworkElement
    {
        private static readonly Pen GridPen = CreatePen(Color.FromArgb(150, 90, 190, 125), 1);
        private static readonly Pen CenterPen = CreatePen(Color.FromArgb(220, 180, 230, 195), 2);
        private static readonly Pen TolerancePen = CreatePen(Color.FromArgb(180, 120, 220, 150), 1);

        public bool ShowGrid { get; set; }

        public int Columns { get; set; }

        public int Rows { get; set; }

        public int OffsetX { get; set; }

        public int OffsetY { get; set; }

        public int TolerancePercent { get; set; }

        public int ImagePixelWidth { get; set; }

        public int ImagePixelHeight { get; set; }

        public AlignmentOverlay()
        {
            IsHitTestVisible = false;
            ShowGrid = true;
            Columns = 4;
            Rows = 4;
            TolerancePercent = 5;
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);

            if (!ShowGrid || Columns < 1 || Rows < 1)
            {
                return;
            }

            var imageBounds = GetDisplayedImageBounds();
            for (var column = 1; column < Columns; column++)
            {
                var x = imageBounds.Left + imageBounds.Width * column / Columns + OffsetX;
                drawingContext.DrawLine(GridPen, new Point(x, imageBounds.Top), new Point(x, imageBounds.Bottom));
            }

            for (var row = 1; row < Rows; row++)
            {
                var y = imageBounds.Top + imageBounds.Height * row / Rows + OffsetY;
                drawingContext.DrawLine(GridPen, new Point(imageBounds.Left, y), new Point(imageBounds.Right, y));
            }

            var centerX = imageBounds.Left + imageBounds.Width / 2 + OffsetX;
            var centerY = imageBounds.Top + imageBounds.Height / 2 + OffsetY;
            drawingContext.DrawLine(CenterPen, new Point(centerX - 18, centerY), new Point(centerX + 18, centerY));
            drawingContext.DrawLine(CenterPen, new Point(centerX, centerY - 18), new Point(centerX, centerY + 18));

            var toleranceWidth = Math.Max(12, imageBounds.Width * TolerancePercent / 100);
            var toleranceHeight = Math.Max(12, imageBounds.Height * TolerancePercent / 100);
            drawingContext.DrawRectangle(
                null,
                TolerancePen,
                new Rect(centerX - toleranceWidth / 2, centerY - toleranceHeight / 2, toleranceWidth, toleranceHeight));
        }

        private Rect GetDisplayedImageBounds()
        {
            var clientWidth = ActualWidth;
            var clientHeight = ActualHeight;
            if (ImagePixelWidth <= 0 || ImagePixelHeight <= 0 || clientWidth <= 0 || clientHeight <= 0)
            {
                return new Rect(0, 0, Math.Max(0, clientWidth), Math.Max(0, clientHeight));
            }

            var imageRatio = (double)ImagePixelWidth / ImagePixelHeight;
            var clientRatio = clientWidth / Math.Max(1, clientHeight);
            if (imageRatio > clientRatio)
            {
                var height = clientWidth / imageRatio;
                return new Rect(0, (clientHeight - height) / 2, clientWidth, height);
            }

            var width = clientHeight * imageRatio;
            return new Rect((clientWidth - width) / 2, 0, width, clientHeight);
        }

        private static Pen CreatePen(Color color, double thickness)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            var pen = new Pen(brush, thickness);
            pen.Freeze();
            return pen;
        }
    }
}
