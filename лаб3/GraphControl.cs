using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace лаб3
{
    public class GraphControl : Control
    {
        private List<SeriesData> seriesList = new List<SeriesData>();
        private double zoom = 1.0;
        private Point offset = new Point(0, 0);
        private bool isPanning = false;
        private Point lastMousePos;

        private const double AxisMargin = 40;
        private const double TickLength = 6;

        public GraphControl()
        {
            this.Focusable = true;
            this.MouseWheel += OnMouseWheel;
            this.MouseDown += OnMouseDown;
            this.MouseMove += OnMouseMove;
            this.MouseUp += OnMouseUp;
            // Вместо MouseDoubleClick используем проверку ClickCount в MouseDown
        }

        public void SetData(List<SeriesData> series)
        {
            seriesList = series ?? new List<SeriesData>();
            AutoFit();
            InvalidateVisual();
        }

        private void AutoFit()
        {
            if (seriesList == null || seriesList.Count == 0 || !seriesList.Any(s => s.Points.Count > 0))
            {
                zoom = 1.0;
                offset = new Point(0, 0);
                return;
            }

            double minX = double.MaxValue, maxX = double.MinValue;
            double minY = double.MaxValue, maxY = double.MinValue;
            foreach (var series in seriesList)
                foreach (var pt in series.Points)
                {
                    if (pt.X < minX) minX = pt.X;
                    if (pt.X > maxX) maxX = pt.X;
                    if (pt.Y < minY) minY = pt.Y;
                    if (pt.Y > maxY) maxY = pt.Y;
                }

            if (maxX - minX < 0.1) { minX -= 0.5; maxX += 0.5; }
            if (maxY - minY < 0.1) { minY -= 0.5; maxY += 0.5; }

            double dataWidth = maxX - minX;
            double dataHeight = maxY - minY;
            double padding = 0.1;
            minX -= dataWidth * padding;
            maxX += dataWidth * padding;
            minY -= dataHeight * padding;
            maxY += dataHeight * padding;
            dataWidth = maxX - minX;
            dataHeight = maxY - minY;

            double clientWidth = this.RenderSize.Width - 2 * AxisMargin;
            double clientHeight = this.RenderSize.Height - 2 * AxisMargin;
            if (clientWidth <= 0 || clientHeight <= 0) return;

            double scaleX = clientWidth / dataWidth;
            double scaleY = clientHeight / dataHeight;
            zoom = Math.Min(scaleX, scaleY);

            double centerWorldX = (minX + maxX) / 2;
            double centerWorldY = (minY + maxY) / 2;
            double screenCenterX = clientWidth / 2 + AxisMargin;
            double screenCenterY = clientHeight / 2 + AxisMargin;
            offset.X = screenCenterX - centerWorldX * zoom;
            offset.Y = screenCenterY - centerWorldY * zoom;
        }

        private Point WorldToScreen(Point world)
        {
            return new Point(world.X * zoom + offset.X, -world.Y * zoom + offset.Y);
        }

        private Point ScreenToWorld(Point screen)
        {
            return new Point((screen.X - offset.X) / zoom, -(screen.Y - offset.Y) / zoom);
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, RenderSize.Width, RenderSize.Height));

            if (seriesList == null || seriesList.Count == 0)
            {
                FormattedText text = new FormattedText("Нет данных",
                    System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Arial"), 14, Brushes.Gray,
                    VisualTreeHelper.GetDpi(this).PixelsPerDip);
                dc.DrawText(text, new Point(RenderSize.Width / 2 - text.Width / 2, RenderSize.Height / 2 - text.Height / 2));
                return;
            }

            Rect plotRect = new Rect(AxisMargin, AxisMargin,
                RenderSize.Width - 2 * AxisMargin,
                RenderSize.Height - 2 * AxisMargin);

            DrawAxes(dc, plotRect);

            foreach (var series in seriesList)
            {
                if (series.Points.Count < 2) continue;
                Pen pen = new Pen(new SolidColorBrush(series.Color), 2);
                Point prev = WorldToScreen(series.Points[0]);
                for (int i = 1; i < series.Points.Count; i++)
                {
                    Point cur = WorldToScreen(series.Points[i]);
                    dc.DrawLine(pen, prev, cur);
                    prev = cur;
                }
            }

            DrawLegend(dc);
        }

        private void DrawAxes(DrawingContext dc, Rect plotRect)
        {
            Point topLeftWorld = ScreenToWorld(new Point(plotRect.Left, plotRect.Top));
            Point bottomRightWorld = ScreenToWorld(new Point(plotRect.Right, plotRect.Bottom));
            double minX = topLeftWorld.X;
            double maxX = bottomRightWorld.X;
            double minY = bottomRightWorld.Y;
            double maxY = topLeftWorld.Y;

            double stepX = CalcStep(minX, maxX, plotRect.Width / 80);
            double stepY = CalcStep(minY, maxY, plotRect.Height / 80);

            Pen axisPen = new Pen(Brushes.Black, 1);
            Pen gridPen = new Pen(Brushes.LightGray, 1) { DashStyle = new DashStyle(new double[] { 4, 4 }, 0) };
            Typeface font = new Typeface("Arial");
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

            double yAxisWorld = 0;
            if (yAxisWorld < minY || yAxisWorld > maxY) yAxisWorld = minY;
            Point yAxisScreen = WorldToScreen(new Point(0, yAxisWorld));
            dc.DrawLine(axisPen, new Point(plotRect.Left, yAxisScreen.Y), new Point(plotRect.Right, yAxisScreen.Y));

            double xAxisWorld = 0;
            if (xAxisWorld < minX || xAxisWorld > maxX) xAxisWorld = minX;
            Point xAxisScreen = WorldToScreen(new Point(xAxisWorld, 0));
            dc.DrawLine(axisPen, new Point(xAxisScreen.X, plotRect.Top), new Point(xAxisScreen.X, plotRect.Bottom));

            double x = stepX * Math.Ceiling(minX / stepX);
            while (x <= maxX)
            {
                Point screen = WorldToScreen(new Point(x, 0));
                if (screen.X >= plotRect.Left && screen.X <= plotRect.Right)
                {
                    dc.DrawLine(gridPen, new Point(screen.X, plotRect.Top), new Point(screen.X, plotRect.Bottom));
                    dc.DrawLine(axisPen, new Point(screen.X, yAxisScreen.Y - TickLength / 2), new Point(screen.X, yAxisScreen.Y + TickLength / 2));
                    FormattedText label = new FormattedText(x.ToString("G3"),
                        System.Globalization.CultureInfo.InvariantCulture,
                        FlowDirection.LeftToRight, font, 8, Brushes.Black, dpi);
                    dc.DrawText(label, new Point(screen.X - label.Width / 2, yAxisScreen.Y + TickLength));
                }
                x += stepX;
            }

            double y = stepY * Math.Ceiling(minY / stepY);
            while (y <= maxY)
            {
                Point screen = WorldToScreen(new Point(0, y));
                if (screen.Y >= plotRect.Top && screen.Y <= plotRect.Bottom)
                {
                    dc.DrawLine(gridPen, new Point(plotRect.Left, screen.Y), new Point(plotRect.Right, screen.Y));
                    dc.DrawLine(axisPen, new Point(xAxisScreen.X - TickLength / 2, screen.Y), new Point(xAxisScreen.X + TickLength / 2, screen.Y));
                    FormattedText label = new FormattedText(y.ToString("G3"),
                        System.Globalization.CultureInfo.InvariantCulture,
                        FlowDirection.LeftToRight, font, 8, Brushes.Black, dpi);
                    dc.DrawText(label, new Point(xAxisScreen.X - TickLength - label.Width - 2, screen.Y - label.Height / 2));
                }
                y += stepY;
            }

            FormattedText labelX = new FormattedText("X", System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, font, 10, Brushes.Black, dpi);
            dc.DrawText(labelX, new Point(plotRect.Right - labelX.Width, plotRect.Bottom + 8));
            FormattedText labelY = new FormattedText("Y", System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, font, 10, Brushes.Black, dpi);
            dc.DrawText(labelY, new Point(plotRect.Left - labelY.Width - 8, plotRect.Top));
        }

        private double CalcStep(double min, double max, double desiredTicks)
        {
            double range = max - min;
            if (range < 0.0001) return 0.1;
            double step = range / desiredTicks;
            double magnitude = Math.Pow(10, Math.Floor(Math.Log10(step)));
            double normalized = step / magnitude;
            if (normalized < 1.5) step = magnitude;
            else if (normalized < 3.5) step = 2 * magnitude;
            else if (normalized < 7.5) step = 5 * magnitude;
            else step = 10 * magnitude;
            return step;
        }

        private void DrawLegend(DrawingContext dc)
        {
            if (seriesList == null || seriesList.Count == 0) return;
            double legendX = this.RenderSize.Width - 120;
            double legendY = 20;
            Typeface font = new Typeface("Arial");
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

            foreach (var series in seriesList)
            {
                Pen pen = new Pen(new SolidColorBrush(series.Color), 3);
                dc.DrawLine(pen, new Point(legendX, legendY + 4), new Point(legendX + 15, legendY + 4));
                FormattedText label = new FormattedText(series.Name,
                    System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight, font, 8, Brushes.Black, dpi);
                dc.DrawText(label, new Point(legendX + 20, legendY));
                legendY += 18;
            }
        }

        // === Обработка событий мыши ===

        private void OnMouseWheel(object sender, MouseWheelEventArgs e)
        {
            double factor = 1.0 + (e.Delta > 0 ? 0.1 : -0.1);
            if (zoom * factor < 0.01 || zoom * factor > 1000) return;
            Point centerScreen = new Point(this.RenderSize.Width / 2, this.RenderSize.Height / 2);
            Point centerWorld = ScreenToWorld(centerScreen);
            zoom *= factor;
            offset.X = centerScreen.X - centerWorld.X * zoom;
            offset.Y = centerScreen.Y - centerWorld.Y * zoom;
            InvalidateVisual();
            e.Handled = true;
        }

        private void OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Right)
            {
                isPanning = true;
                lastMousePos = e.GetPosition(this);
                this.Cursor = Cursors.SizeAll;
                e.Handled = true;
            }
            else if (e.ChangedButton == MouseButton.Left && e.ClickCount == 2)
            {
                // Двойной клик – сброс масштаба
                AutoFit();
                InvalidateVisual();
                e.Handled = true;
            }
            else if (e.ChangedButton == MouseButton.Left)
            {
                this.Focus();
            }
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (isPanning)
            {
                Point currentPos = e.GetPosition(this);
                Point worldPos = ScreenToWorld(currentPos);
                Point worldPrev = ScreenToWorld(lastMousePos);
                double deltaX = worldPos.X - worldPrev.X;
                double deltaY = worldPos.Y - worldPrev.Y;
                offset.X -= deltaX * zoom;
                offset.Y += deltaY * zoom;
                lastMousePos = currentPos;
                InvalidateVisual();
                e.Handled = true;
            }
        }

        private void OnMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Right)
            {
                isPanning = false;
                this.Cursor = Cursors.Arrow;
                e.Handled = true;
            }
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            InvalidateVisual();
        }
    }

    public class SeriesData
    {
        public string Name { get; set; } = "Series";
        public Color Color { get; set; } = Colors.Blue;
        public List<Point> Points { get; set; } = new List<Point>();
    }
}