using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FloppyLauncher
{
    public class BubbleTooltip : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmGetColorisationColor(out uint color, out bool opaqueBlend);

        // Layout Constraints
        private const int BubbleRadius = 10;
        private const int PointerWidth = 20;
        private const int PointerHeight = 12;
        private const int BubblePadding = 14;
        private const int TileFontSize = 11;
        private const int BodyFontSize = 10;

        // State
        private readonly string _title;
        private readonly string _body;
        private readonly bool _isError;
        private readonly System.Windows.Forms.Timer _fateTimer;
        private int _fateStep;

        // Construct
        public BubbleTooltip(string title, string body, bool isError = false)
        {
            _title = title;
            _body = body;
            _isError = isError;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            Opacity = 1.0;
            BackColor = Color.Magenta;
            TransparencyKey = Color.Magenta;
            DoubleBuffered = true;

            _fateTimer = new System.Windows.Forms.Timer { Interval = 40 };
            _fateTimer.Tick += OnFadeTick;
        }

        public void ShowAbove(Rectangle trayIconBounds)
        {
            SizeForm();

            // Center the bubble pointer over the tray icon
            int x = trayIconBounds.Left + (trayIconBounds.Width / 2) - (Width / 2);
            int y = trayIconBounds.Top - Height - 4;

            MessageBox.Show($"x={x}, y={y}, Width={Width}, Height={Height}, iconBounds={trayIconBounds}");

            // Make sure it doesnt wander off the screen
            Rectangle screen = Screen.FromPoint(trayIconBounds.Location).WorkingArea;
            x = Math.Max(screen.Left + 4, Math.Min(x, screen.Right - Width - 4));

            Show();
            Location = new Point(x, y);

            // fade it out after like 2 seconds, maybe make this a userchangable setting later?
            var delay = new System.Windows.Forms.Timer { Interval = 2500 };
            delay.Tick += (s, e) =>
            {
                delay.Stop();
                delay.Dispose();
                _fateTimer.Start();
            };
            delay.Start();
        }

        private void SizeForm()
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero))
            using (var titleFont = new Font("Segoe UI", TileFontSize, FontStyle.Bold))
            using (var bodyFont = new Font("Segoe UI", BodyFontSize))
            {
                SizeF titleSize = g.MeasureString(_title, titleFont);
                SizeF bodySize = string.IsNullOrEmpty(_body)
                    ? SizeF.Empty
                    : g.MeasureString(_body, bodyFont, 260);

                int bubbleW = (int)Math.Max(titleSize.Width, bodySize.Width) + BubblePadding * 2 + 4;
                int bubbleH = (int)titleSize.Height
                    + (string.IsNullOrEmpty(_body) ? 0 : (int)bodySize.Height + 4)
                    + BubblePadding * 2;
                bubbleW = Math.Max(bubbleW, 160);
                Width = bubbleW;
                Height = bubbleH + PointerHeight;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Color fill = GetBubbleColor();

            // Build the bubble
            using (var path = BuildBubblePath(Width, Height))
            {
                g.FillPath(new SolidBrush(fill), path);
            }

            // Throw the text in there
            int textX = BubblePadding;
            int textY = BubblePadding;

            using (var titleFont = new Font("Segoe UI", TileFontSize, FontStyle.Bold))
            using (var bodyFont = new Font("Segoe UI", BodyFontSize))
            using (var brush = new SolidBrush(Color.White))
            {
                g.DrawString(_title, titleFont, brush, textX, textY);

                if (!string.IsNullOrEmpty(_body))
                {
                    SizeF titleSize = g.MeasureString(_title, titleFont);
                    var bodyRect = new RectangleF(textX, textY + titleSize.Height + 2,
                                                  Width - BubblePadding * 2, Height - BubblePadding * 2);
                    using (var bodyBrush = new SolidBrush(Color.FromArgb(230, Color.White)))
                        g.DrawString(_body, bodyFont, bodyBrush, bodyRect);
                }
            }
        }

        private GraphicsPath BuildBubblePath(int w, int h)
        {
            int bubbleH = h - PointerHeight;
            int r = BubbleRadius;
            int pw = PointerWidth;
            int ph = PointerHeight;
            int cx = w / 2;

            var path = new GraphicsPath();

            // Top-left corner
            path.AddArc(0, 0, r * 2, r * 2, 180, 90);
            // Top edge
            path.AddLine(r, 0, w - r, 0);
            // Top-right corner
            path.AddArc(w - r * 2, 0, r * 2, r * 2, 270, 90);
            // Right edge
            path.AddLine(w, r, w, bubbleH - r);
            // Bottom-right corner
            path.AddArc(w - r * 2, bubbleH - r * 2, r * 2, r * 2, 0, 90);
            // Bottom edge right of pointer
            path.AddLine(w - r, bubbleH, cx + pw / 2, bubbleH);
            // Pointer
            path.AddLine(cx + pw / 2, bubbleH, cx, bubbleH + ph);
            path.AddLine(cx, bubbleH + ph, cx - pw / 2, bubbleH);
            // Bottom edge left of pointer
            path.AddLine(cx - pw / 2, bubbleH, r, bubbleH);
            // Bottom-left corner
            path.AddArc(0, bubbleH - r * 2, r * 2, r * 2, 90, 90);
            path.CloseFigure();

            return path;
        }

        private Color GetBubbleColor()
        {
            // If the whole thing is an error, make it red
            if (_isError)
                return Color.FromArgb(196, 43, 28);

            // if there is a color set in the settings, use that
            try
            {
                DwmGetColorisationColor(out uint color, out _);
                // ARGB from DWM is BGRA packed — extract R, G, B
                byte a = (byte)((color >> 24) & 0xFF);
                byte r = (byte)((color >> 16) & 0xFF);
                byte gr = (byte)((color >> 8) & 0xFF);
                byte b = (byte)(color & 0xFF);
                return Color.FromArgb(255, r, gr, b);
            }
            catch
            {
                // fall back to the default windows blue if no color is set
                return Color.FromArgb(0, 120, 212);
            }
        }

        private void OnFadeTick(object sender, EventArgs e)
        {
            _fateStep++;
            double opacity = 1.0 - (_fateStep / 37.0);

            if (opacity <= 0)
            {
                _fateTimer.Stop();
                Close();
                return;
            }

            Opacity = opacity;
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            _fateTimer.Stop();
            Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _fateTimer?.Dispose();
            base.Dispose(disposing);
        }
    }
}