using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NshReader
{
    /// <summary>
    /// Checkbox with theme-aware text and glyph colors, including when disabled.
    /// WinForms' standard disabled checkbox text ignores ForeColor and is hard
    /// to read on dark backgrounds, so these controls paint their own text.
    /// </summary>
    public sealed class ThemedCheckBox : CheckBox
    {
        public Color DisabledTextColor { get; set; }
        public Color AccentColor { get; set; }
        public Color GlyphBackgroundColor { get; set; }
        public Color GlyphBorderColor { get; set; }

        public ThemedCheckBox()
        {
            DisabledTextColor = SystemColors.GrayText;
            AccentColor = SystemColors.Highlight;
            GlyphBackgroundColor = SystemColors.Window;
            GlyphBorderColor = SystemColors.ControlDark;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);

            Color textColor = Enabled ? ForeColor : DisabledTextColor;
            Color borderColor = Enabled
                ? (Checked ? AccentColor : GlyphBorderColor)
                : DisabledTextColor;
            Color checkColor = Enabled ? AccentColor : DisabledTextColor;

            const int glyphSize = 14;
            int glyphX = 1;
            int glyphY = (ClientSize.Height - glyphSize) / 2;
            Rectangle glyph = new Rectangle(glyphX, glyphY, glyphSize, glyphSize);

            using (SolidBrush fill = new SolidBrush(GlyphBackgroundColor))
            {
                g.FillRectangle(fill, glyph);
            }
            using (Pen border = new Pen(borderColor, 1F))
            {
                g.DrawRectangle(border, glyph.X, glyph.Y, glyph.Width - 1, glyph.Height - 1);
            }
            if (Checked)
            {
                using (Pen check = new Pen(checkColor, 2F))
                {
                    check.LineJoin = LineJoin.Round;
                    check.StartCap = LineCap.Round;
                    check.EndCap = LineCap.Round;
                    Point[] points = new Point[]
                    {
                        new Point(glyph.Left + 3, glyph.Top + 7),
                        new Point(glyph.Left + 6, glyph.Top + 10),
                        new Point(glyph.Left + 11, glyph.Top + 4)
                    };
                    g.DrawLines(check, points);
                }
            }

            Rectangle textRect = new Rectangle(
                glyph.Right + 6,
                0,
                Math.Max(0, ClientSize.Width - glyph.Right - 6),
                ClientSize.Height);
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                textRect,
                textColor,
                BackColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (Focused && ShowFocusCues)
            {
                Rectangle focus = new Rectangle(textRect.Left - 2, textRect.Top + 2, Math.Max(0, textRect.Width - 2), textRect.Height - 4);
                ControlPaint.DrawFocusRectangle(g, focus, textColor, BackColor);
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            base.OnCheckedChanged(e);
            Invalidate();
        }
    }

    /// <summary>
    /// Radio button counterpart to ThemedCheckBox.
    /// </summary>
    public sealed class ThemedRadioButton : RadioButton
    {
        public Color DisabledTextColor { get; set; }
        public Color AccentColor { get; set; }
        public Color GlyphBackgroundColor { get; set; }
        public Color GlyphBorderColor { get; set; }

        public ThemedRadioButton()
        {
            DisabledTextColor = SystemColors.GrayText;
            AccentColor = SystemColors.Highlight;
            GlyphBackgroundColor = SystemColors.Window;
            GlyphBorderColor = SystemColors.ControlDark;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);

            Color textColor = Enabled ? ForeColor : DisabledTextColor;
            Color borderColor = Enabled
                ? (Checked ? AccentColor : GlyphBorderColor)
                : DisabledTextColor;
            Color dotColor = Enabled ? AccentColor : DisabledTextColor;

            const int glyphSize = 14;
            int glyphX = 1;
            int glyphY = (ClientSize.Height - glyphSize) / 2;
            Rectangle glyph = new Rectangle(glyphX, glyphY, glyphSize, glyphSize);

            using (SolidBrush fill = new SolidBrush(GlyphBackgroundColor))
            {
                g.FillEllipse(fill, glyph);
            }
            using (Pen border = new Pen(borderColor, 1F))
            {
                g.DrawEllipse(border, glyph.X, glyph.Y, glyph.Width - 1, glyph.Height - 1);
            }
            if (Checked)
            {
                Rectangle dot = new Rectangle(glyph.X + 4, glyph.Y + 4, glyph.Width - 8, glyph.Height - 8);
                using (SolidBrush dotBrush = new SolidBrush(dotColor))
                {
                    g.FillEllipse(dotBrush, dot);
                }
            }

            Rectangle textRect = new Rectangle(
                glyph.Right + 6,
                0,
                Math.Max(0, ClientSize.Width - glyph.Right - 6),
                ClientSize.Height);
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                textRect,
                textColor,
                BackColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (Focused && ShowFocusCues)
            {
                Rectangle focus = new Rectangle(textRect.Left - 2, textRect.Top + 2, Math.Max(0, textRect.Width - 2), textRect.Height - 4);
                ControlPaint.DrawFocusRectangle(g, focus, textColor, BackColor);
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            base.OnCheckedChanged(e);
            Invalidate();
        }
    }
}
