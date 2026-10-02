using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace лаб2
{
    public class GraphControl : UserControl
    {
        private List<SeriesInfo> seriesList = new List<SeriesInfo>();

        private float zoom = 1.0f;
        private PointF offset = new PointF(0, 0);
        private bool isPanning = false;
        private Point lastMousePos;

        private const int AxisMargin = 40;
        private const int TickLength = 6;

        public GraphControl()
        {
            this.DoubleBuffered = true;
            this.BackColor = Color.White;
            this.ResizeRedraw = true;
        }

        public void SetData(List<SeriesInfo> series)
        {
            seriesList = series ?? new List<SeriesInfo>();
            AutoFit();
            Invalidate();
        }

        private void AutoFit()
        {
            if (seriesList == null || seriesList.Count == 0 || !seriesList.Any(s => s.Points.Count > 0))
            {
                zoom = 1.0f;
                offset = new PointF(0, 0);
                return;
            }

            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var series in seriesList)
            {
                foreach (var pt in series.Points)
                {
                    if (pt.X < minX) minX = pt.X;
                    if (pt.X > maxX) maxX = pt.X;
                    if (pt.Y < minY) minY = pt.Y;
                    if (pt.Y > maxY) maxY = pt.Y;
                }
            }

            if (maxX - minX < 0.1f) { minX -= 0.5f; maxX += 0.5f; }
            if (maxY - minY < 0.1f) { minY -= 0.5f; maxY += 0.5f; }

            float dataWidth = maxX - minX;
            float dataHeight = maxY - minY;
            float padding = 0.1f;
            minX -= dataWidth * padding;
            maxX += dataWidth * padding;
            minY -= dataHeight * padding;
            maxY += dataHeight * padding;
            dataWidth = maxX - minX;
            dataHeight = maxY - minY;

            float clientWidth = this.ClientSize.Width - 2 * AxisMargin;
            float clientHeight = this.ClientSize.Height - 2 * AxisMargin;
            float scaleX = clientWidth / dataWidth;
            float scaleY = clientHeight / dataHeight;
            zoom = Math.Min(scaleX, scaleY);

            float centerWorldX = (minX + maxX) / 2;
            float centerWorldY = (minY + maxY) / 2;
            float screenCenterX = clientWidth / 2 + AxisMargin;
            float screenCenterY = clientHeight / 2 + AxisMargin;
            offset.X = screenCenterX - centerWorldX * zoom;
            offset.Y = screenCenterY - centerWorldY * zoom;
        }

        private PointF WorldToScreen(PointF world)
        {
            return new PointF(world.X * zoom + offset.X, -world.Y * zoom + offset.Y);
        }

        private PointF ScreenToWorld(PointF screen)
        {
            return new PointF((screen.X - offset.X) / zoom, -(screen.Y - offset.Y) / zoom);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.White);

            if (seriesList == null || seriesList.Count == 0)
            {
                g.DrawString("No data", this.Font, Brushes.Gray,
                    new PointF(this.ClientSize.Width / 2 - 30, this.ClientSize.Height / 2 - 10));
                return;
            }

            Rectangle plotRect = new Rectangle(
                AxisMargin, AxisMargin,
                this.ClientSize.Width - 2 * AxisMargin,
                this.ClientSize.Height - 2 * AxisMargin
            );

            DrawAxes(g, plotRect);

            foreach (var series in seriesList)
            {
                if (series.Points.Count < 2) continue;
                using (Pen pen = new Pen(series.Color, 2))
                {
                    PointF prev = WorldToScreen(series.Points[0]);
                    for (int i = 1; i < series.Points.Count; i++)
                    {
                        PointF cur = WorldToScreen(series.Points[i]);
                        g.DrawLine(pen, prev, cur);
                        prev = cur;
                    }
                }
            }

            DrawLegend(g);
        }

        private void DrawAxes(Graphics g, Rectangle plotRect)
        {
            PointF topLeftWorld = ScreenToWorld(new PointF(plotRect.Left, plotRect.Top));
            PointF bottomRightWorld = ScreenToWorld(new PointF(plotRect.Right, plotRect.Bottom));
            float minX = topLeftWorld.X;
            float maxX = bottomRightWorld.X;
            float minY = bottomRightWorld.Y;
            float maxY = topLeftWorld.Y;

            float stepX = CalcStep(minX, maxX, plotRect.Width / 80f);
            float stepY = CalcStep(minY, maxY, plotRect.Height / 80f);

            using (Pen axisPen = new Pen(Color.Black, 1))
            using (Pen gridPen = new Pen(Color.LightGray, 1) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash })
            using (Font labelFont = new Font("Arial", 8))
            using (StringFormat sf = new StringFormat() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Far })
            {
                float yAxisWorld = 0;
                if (yAxisWorld < minY || yAxisWorld > maxY) yAxisWorld = minY;
                PointF yAxisScreen = WorldToScreen(new PointF(0, yAxisWorld));
                g.DrawLine(axisPen, plotRect.Left, yAxisScreen.Y, plotRect.Right, yAxisScreen.Y);

                float xAxisWorld = 0;
                if (xAxisWorld < minX || xAxisWorld > maxX) xAxisWorld = minX;
                PointF xAxisScreen = WorldToScreen(new PointF(xAxisWorld, 0));
                g.DrawLine(axisPen, xAxisScreen.X, plotRect.Top, xAxisScreen.X, plotRect.Bottom);

                float x = stepX * (float)Math.Ceiling(minX / stepX);
                while (x <= maxX)
                {
                    PointF screen = WorldToScreen(new PointF(x, 0));
                    if (screen.X >= plotRect.Left && screen.X <= plotRect.Right)
                    {
                        g.DrawLine(gridPen, screen.X, plotRect.Top, screen.X, plotRect.Bottom);
                        g.DrawLine(axisPen, screen.X, yAxisScreen.Y - TickLength / 2, screen.X, yAxisScreen.Y + TickLength / 2);
                        string label = x.ToString("G3");
                        g.DrawString(label, labelFont, Brushes.Black, screen.X, yAxisScreen.Y + TickLength, sf);
                    }
                    x += stepX;
                }

                float y = stepY * (float)Math.Ceiling(minY / stepY);
                while (y <= maxY)
                {
                    PointF screen = WorldToScreen(new PointF(0, y));
                    if (screen.Y >= plotRect.Top && screen.Y <= plotRect.Bottom)
                    {
                        g.DrawLine(gridPen, plotRect.Left, screen.Y, plotRect.Right, screen.Y);
                        g.DrawLine(axisPen, xAxisScreen.X - TickLength / 2, screen.Y, xAxisScreen.X + TickLength / 2, screen.Y);
                        string label = y.ToString("G3");
                        g.DrawString(label, labelFont, Brushes.Black, xAxisScreen.X - TickLength - 2, screen.Y - 6,
                            new StringFormat() { Alignment = StringAlignment.Far });
                    }
                    y += stepY;
                }

                sf.LineAlignment = StringAlignment.Near;
                g.DrawString("X", labelFont, Brushes.Black, plotRect.Right - 20, plotRect.Bottom + 10);
                sf.Alignment = StringAlignment.Far;
                g.DrawString("Y", labelFont, Brushes.Black, plotRect.Left - 20, plotRect.Top - 10);
            }
        }

        private float CalcStep(float min, float max, float desiredTicks)
        {
            float range = max - min;
            if (range < 0.0001f) return 0.1f;
            float step = range / desiredTicks;
            float magnitude = (float)Math.Pow(10, Math.Floor(Math.Log10(step)));
            float normalized = step / magnitude;
            if (normalized < 1.5) step = magnitude;
            else if (normalized < 3.5) step = 2 * magnitude;
            else if (normalized < 7.5) step = 5 * magnitude;
            else step = 10 * magnitude;
            return step;
        }

        private void DrawLegend(Graphics g)
        {
            if (seriesList == null || seriesList.Count == 0) return;
            int legendX = this.ClientSize.Width - 120;
            int legendY = 20;
            using (Font font = new Font("Arial", 8))
            {
                foreach (var series in seriesList)
                {
                    using (Pen pen = new Pen(series.Color, 3))
                    {
                        g.DrawLine(pen, legendX, legendY + 4, legendX + 15, legendY + 4);
                        g.DrawString(series.Name, font, Brushes.Black, legendX + 20, legendY);
                    }
                    legendY += 18;
                }
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            float factor = 1.0f + (e.Delta > 0 ? 0.1f : -0.1f);
            if (zoom * factor < 0.01f || zoom * factor > 1000f) return;
            PointF centerScreen = new PointF(this.ClientSize.Width / 2f, this.ClientSize.Height / 2f);
            PointF centerWorld = ScreenToWorld(centerScreen);
            zoom *= factor;
            offset.X = centerScreen.X - centerWorld.X * zoom;
            offset.Y = centerScreen.Y - centerWorld.Y * zoom;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right)
            {
                isPanning = true;
                lastMousePos = e.Location;
                this.Cursor = Cursors.SizeAll;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (isPanning)
            {
                PointF worldPos = ScreenToWorld(e.Location);
                PointF worldPrev = ScreenToWorld(lastMousePos);
                float deltaX = worldPos.X - worldPrev.X;
                float deltaY = worldPos.Y - worldPrev.Y;
                // Исправленное смещение:
                offset.X -= deltaX * zoom;
                offset.Y += deltaY * zoom;
                lastMousePos = e.Location;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Right)
            {
                isPanning = false;
                this.Cursor = Cursors.Default;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            base.OnDoubleClick(e);
            AutoFit();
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