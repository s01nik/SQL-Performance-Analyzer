using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SQLPerformanceAnalyzer.Core
{
    public class SqlGauge : Control
    {
        private double _value = 0;
        public double Value
        {
            get => _value;
            set { _value = value; this.Invalidate(); }
        }

        public SqlGauge()
        {
            this.DoubleBuffered = true;
            this.Size = new Size(220, 140);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = new Rectangle(15, 25, Width - 40, (Height - 20) * 2);

            using (Pen p = new Pen(Color.Tomato, 25)) g.DrawArc(p, rect, 180, 60);
            using (Pen p = new Pen(Color.Gold, 25)) g.DrawArc(p, rect, 240, 60);
            using (Pen p = new Pen(Color.LimeGreen, 25)) g.DrawArc(p, rect, 300, 60);

            float arrowAngle = (float)(180 + (Value * 1.8));
            float centerX = Width / 2 - 5;
            float centerY = Height - 15;
            float length = Width / 2 - 35;

            float endX = centerX + (float)(length * Math.Cos(arrowAngle * Math.PI / 180));
            float endY = centerY + (float)(length * Math.Sin(arrowAngle * Math.PI / 180));

            using (Pen arrowPen = new Pen(Color.FromArgb(64, 64, 64), 5))
            {
                arrowPen.EndCap = LineCap.ArrowAnchor;
                g.DrawLine(arrowPen, centerX, centerY, endX, endY);
            }
            g.FillEllipse(Brushes.DimGray, centerX - 10, centerY - 10, 20, 20);

            Brush textBrush = new SolidBrush(this.ForeColor);
            g.DrawString($"{Value}%", new Font("Segoe UI", 16, FontStyle.Bold), textBrush, centerX - 30, centerY - 60);
        }
    }
}