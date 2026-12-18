using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace лаб2
{
    public class GraphControl : UserControl
    {
        private List<SeriesInfo> seriesList = new List<SeriesInfo>();
        private float zoom = 1f;
        private PointF offset;
        private bool isPanning;
        private Point lastMousePos;

        private const int AxisMargin = 48;
        private const int TickLength = 6;

        public GraphControl()
        {
            DoubleBuffered = true;
            BackColor = Color.White;
            ResizeRedraw = true;
            TabStop = true;
        }

        public void SetData(List<SeriesInfo> series)
        {
            seriesList = series ?? new List<SeriesInfo>();
            AutoFit();
            Invalidate();
        }

        private void AutoFit()
        {
            var points = seriesList.Where(s => s?.Points != null)
                .SelectMany(s => s.Points)
                .Where(p => IsFinite(p.X) && IsFinite(p.Y))
                .ToList();

            if (points.Count == 0)
            {
                zoom = 1f;
                offset = new PointF(ClientSize.Width / 2f, ClientSize.Height / 2f);
                return;
            }

            float minX = points.Min(p => p.X);
            float maxX = points.Max(p => p.X);
            float minY = points.Min(p => p.Y);
            float maxY = points.Max(p => p.Y);

            if (Math.Abs(maxX - minX) < 1e-6f) { minX -= 0.5f; maxX += 0.5f; }
            if (Math.Abs(maxY - minY) < 1e-6f) { minY -= 0.5f; maxY += 0.5f; }

            float width = maxX - minX;
            float height = maxY - minY;
            minX -= width * 0.08f;
            maxX += width * 0.08f;
            minY -= height * 0.08f;
            maxY += height * 0.08f;
            width = maxX - minX;
            height = maxY - minY;

            float clientWidth = Math.Max(1, ClientSize.Width - 2 * AxisMargin);
            float clientHeight = Math.Max(1, ClientSize.Height - 2 * AxisMargin);
            zoom = Math.Min(clientWidth / width, clientHeight / height);
            if (!IsFinite(zoom) || zoom <= 0) zoom = 1f;

            float centerX = (minX + maxX) / 2f;
            float centerY = (minY + maxY) / 2f;
            offset = new PointF(ClientSize.Width / 2f - centerX * zoom,
                                ClientSize.Height / 2f + centerY * zoom);
        }

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);

        private PointF WorldToScreen(PointF p) =>
            new PointF(p.X * zoom + offset.X, -p.Y * zoom + offset.Y);

        private PointF ScreenToWorld(PointF p) =>
            new PointF((p.X - offset.X) / zoom, -(p.Y - offset.Y) / zoom);

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);

            Rectangle plot = new Rectangle(AxisMargin, AxisMargin,
                Math.Max(1, ClientSize.Width - 2 * AxisMargin),
                Math.Max(1, ClientSize.Height - 2 * AxisMargin));

            if (!seriesList.Any(s => s?.Points != null && s.Points.Count > 0))
            {
                TextRenderer.DrawText(g, "Нет данных", Font, ClientRectangle,
                    Color.Gray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            DrawAxes(g, plot);

            GraphicsState state = g.Save();
            g.SetClip(plot);
            foreach (SeriesInfo series in seriesList)
            {
                if (series?.Points == null || series.Points.Count == 0) continue;

                using (var pen = new Pen(series.Color, 2f))
                using (var brush = new SolidBrush(series.Color))
                {
                    PointF? previous = null;
                    foreach (PointF p in series.Points)
                    {
                        if (!IsFinite(p.X) || !IsFinite(p.Y))
                        {
                            previous = null;
                            continue;
                        }

                        PointF screen = WorldToScreen(p);
                        if (previous.HasValue)
                            g.DrawLine(pen, previous.Value, screen);
                        g.FillEllipse(brush, screen.X - 3.5f, screen.Y - 3.5f, 7f, 7f);
                        previous = screen;
                    }
                }
            }
            g.Restore(state);
            DrawLegend(g);
        }

        private void DrawAxes(Graphics g, Rectangle plot)
        {
            PointF topLeft = ScreenToWorld(new PointF(plot.Left, plot.Top));
            PointF bottomRight = ScreenToWorld(new PointF(plot.Right, plot.Bottom));
            float minX = topLeft.X;
            float maxX = bottomRight.X;
            float minY = bottomRight.Y;
            float maxY = topLeft.Y;

            float stepX = CalcStep(minX, maxX, Math.Max(2, plot.Width / 85f));
            float stepY = CalcStep(minY, maxY, Math.Max(2, plot.Height / 65f));

            using (var axis = new Pen(Color.Black, 1f))
            using (var grid = new Pen(Color.Gainsboro, 1f) { DashStyle = DashStyle.Dash })
            using (var font = new Font("Arial", 8f))
            {
                float y0 = Math.Max(minY, Math.Min(maxY, 0));
                float x0 = Math.Max(minX, Math.Min(maxX, 0));
                PointF yAxis = WorldToScreen(new PointF(0, y0));
                PointF xAxis = WorldToScreen(new PointF(x0, 0));
                g.DrawLine(axis, plot.Left, yAxis.Y, plot.Right, yAxis.Y);
                g.DrawLine(axis, xAxis.X, plot.Top, xAxis.X, plot.Bottom);

                float firstX = stepX * (float)Math.Ceiling(minX / stepX);
                int guard = 0;
                for (float x = firstX; x <= maxX && guard++ < 1000; x += stepX)
                {
                    float sx = WorldToScreen(new PointF(x, 0)).X;
                    g.DrawLine(grid, sx, plot.Top, sx, plot.Bottom);
                    g.DrawLine(axis, sx, yAxis.Y - TickLength / 2f, sx, yAxis.Y + TickLength / 2f);
                    string label = x.ToString("G3", CultureInfo.InvariantCulture);
                    SizeF size = g.MeasureString(label, font);
                    g.DrawString(label, font, Brushes.Black, sx - size.Width / 2, yAxis.Y + TickLength);
                }

                float firstY = stepY * (float)Math.Ceiling(minY / stepY);
                guard = 0;
                for (float y = firstY; y <= maxY && guard++ < 1000; y += stepY)
                {
                    float sy = WorldToScreen(new PointF(0, y)).Y;
                    g.DrawLine(grid, plot.Left, sy, plot.Right, sy);
                    g.DrawLine(axis, xAxis.X - TickLength / 2f, sy, xAxis.X + TickLength / 2f, sy);
                    string label = y.ToString("G3", CultureInfo.InvariantCulture);
                    SizeF size = g.MeasureString(label, font);
                    g.DrawString(label, font, Brushes.Black, xAxis.X - TickLength - size.Width - 2, sy - size.Height / 2);
                }

                g.DrawString("X", font, Brushes.Black, plot.Right - 12, plot.Bottom + 8);
                g.DrawString("Y", font, Brushes.Black, plot.Left - 18, plot.Top - 10);
            }
        }

        private static float CalcStep(float min, float max, float desiredTicks)
        {
            float range = Math.Abs(max - min);
            if (!IsFinite(range) || range < 1e-6f) return 1f;

            float raw = range / Math.Max(1f, desiredTicks);
            float magnitude = (float)Math.Pow(10, Math.Floor(Math.Log10(raw)));
            float normalized = raw / magnitude;
            if (normalized <= 1f) return magnitude;
            if (normalized <= 2f) return 2f * magnitude;
            if (normalized <= 5f) return 5f * magnitude;
            return 10f * magnitude;
        }

        private void DrawLegend(Graphics g)
        {
            var visible = seriesList.Where(s => s != null && s.Points != null && s.Points.Count > 0).ToList();
            if (visible.Count == 0) return;

            int x = Math.Max(AxisMargin + 4, ClientSize.Width - 150);
            int y = AxisMargin / 2;
            using (var font = new Font("Arial", 8f))
            {
                foreach (SeriesInfo series in visible)
                {
                    using (var pen = new Pen(series.Color, 3f))
                        g.DrawLine(pen, x, y + 5, x + 18, y + 5);
                    string name = series.Name ?? "Series";
                    g.DrawString(name, font, Brushes.Black, x + 23, y);
                    y += 17;
                }
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            PointF world = ScreenToWorld(e.Location);
            float factor = e.Delta > 0 ? 1.15f : 1f / 1.15f;
            float newZoom = zoom * factor;
            if (newZoom < 0.01f || newZoom > 10000f) return;

            zoom = newZoom;
            offset = new PointF(e.X - world.X * zoom, e.Y + world.Y * zoom);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button == MouseButtons.Right || e.Button == MouseButtons.Middle)
            {
                isPanning = true;
                lastMousePos = e.Location;
                Cursor = Cursors.SizeAll;
            }
            else if (e.Button == MouseButtons.Left && e.Clicks == 2)
            {
                AutoFit();
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!isPanning) return;

            offset = new PointF(offset.X + e.X - lastMousePos.X,
                                offset.Y + e.Y - lastMousePos.Y);
            lastMousePos = e.Location;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Right || e.Button == MouseButtons.Middle)
            {
                isPanning = false;
                Cursor = Cursors.Default;
            }
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture)
            {
                isPanning = false;
                Cursor = Cursors.Default;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (seriesList.Count > 0) AutoFit();
            Invalidate();
        }
    }

    public class SeriesInfo
    {
        public string Name { get; set; }
        public Color Color { get; set; }
        public List<PointF> Points { get; set; } = new List<PointF>();
    }
}
