using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace TombolaElectronica
{
    /// <summary>
    /// Draws the gift certificate (landscape, full 11 x 8.5 page) in the Grupo Rica style.
    /// Units are 1/100 inch (the PrintPage default). The PrintDocument must be set to Landscape.
    /// </summary>
    public static class CertificadoImpresion
    {
        static readonly Color Blue = Color.FromArgb(27, 58, 156);
        static readonly Color Red = Color.FromArgb(228, 0, 43);
        static readonly Color Ink = Color.FromArgb(31, 41, 55);
        static readonly Color Muted = Color.FromArgb(107, 114, 128);
        static readonly Color Line = Color.FromArgb(217, 222, 236);
        static readonly Color Tint = Color.FromArgb(235, 239, 251);

        const string Font1 = "Segoe UI";

        public static void Dibujar(Graphics g, Image logo, object codigo, string nombre, string premio)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            RectangleF card = new RectangleF(40, 40, 1020, 770);
            float panelW = 320;
            StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            StringFormat leftFmt = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };

            // Card
            using (GraphicsPath p = Rounded(card, 28))
            using (SolidBrush b = new SolidBrush(Color.White))
            using (Pen pen = new Pen(Line, 2))
            {
                g.FillPath(b, p);
                g.DrawPath(pen, p);
            }

            // Left blue panel (rounded on the left) + red accent line
            RectangleF panel = new RectangleF(card.X, card.Y, panelW, card.Height);
            using (GraphicsPath p = Rounded(panel, 28, true, false, false, true))
            using (SolidBrush b = new SolidBrush(Blue))
                g.FillPath(b, p);
            using (SolidBrush b = new SolidBrush(Red))
                g.FillRectangle(b, panel.Right - 8, panel.Y, 8, panel.Height);

            // Logo chip (centered in the panel)
            float pcx = panel.X + (panelW - 8) / 2;
            RectangleF chip = new RectangleF(pcx - 105, card.Y + 120, 210, 170);
            using (GraphicsPath p = Rounded(chip, 22))
            using (SolidBrush b = new SolidBrush(Color.White))
                g.FillPath(b, p);
            if (logo != null)
            {
                float scale = Math.Min((chip.Width - 30) / logo.Width, (chip.Height - 26) / logo.Height);
                float w = logo.Width * scale, h = logo.Height * scale;
                g.DrawImage(logo, chip.X + (chip.Width - w) / 2, chip.Y + (chip.Height - h) / 2, w, h);
            }

            // Title in the panel
            using (Font f = new Font(Font1 + " Light", 28, FontStyle.Regular))
            using (SolidBrush b = new SolidBrush(Color.White))
                g.DrawString("CERTIFICADO\nDE REGALO", f, b, new RectangleF(panel.X, chip.Bottom + 30, panelW - 8, 110), center);
            using (Font f = new Font(Font1, 12, FontStyle.Regular))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(205, 215, 245)))
                g.DrawString("Rifa Electrónica · Grupo Rica", f, b, new RectangleF(panel.X, card.Bottom - 70, panelW - 8, 30), center);

            // Right content area
            float x = panel.Right + 56;
            float w2 = card.Right - 56 - x;
            float y = card.Y + 62;

            using (Font f = new Font(Font1, 26, FontStyle.Bold))
            using (SolidBrush b = new SolidBrush(Red))
                g.DrawString("¡Felicidades!", f, b, new RectangleF(x, y, w2, 56), leftFmt);
            y += 62;

            DibujarAjustado(g, nombre ?? "", FontStyle.Bold, 38, 18, Ink, new RectangleF(x, y, w2, 76), false);
            y += 84;

            using (Font f = new Font(Font1, 15, FontStyle.Regular))
            using (SolidBrush b = new SolidBrush(Muted))
                g.DrawString("Código de empleado:  " + codigo, f, b, new RectangleF(x, y, w2, 30), leftFmt);
            y += 52;

            using (Pen pen = new Pen(Line, 2f))
                g.DrawLine(pen, x, y, x + w2, y);
            y += 24;

            using (Font f = new Font(Font1, 15, FontStyle.Regular))
            using (SolidBrush b = new SolidBrush(Muted))
                g.DrawString("Ha sido agraciado con:", f, b, new RectangleF(x, y, w2, 30), leftFmt);
            y += 44;

            // Prize box
            RectangleF box = new RectangleF(x, y, w2, 160);
            using (GraphicsPath p = Rounded(box, 20))
            using (SolidBrush b = new SolidBrush(Tint))
                g.FillPath(b, p);
            using (GraphicsPath p = Rounded(new RectangleF(box.X, box.Y, 14, box.Height), 7, true, false, false, true))
            using (SolidBrush b = new SolidBrush(Red))
                g.FillPath(b, p);
            DibujarAjustado(g, premio ?? "", FontStyle.Bold, 34, 16, Blue, new RectangleF(box.X + 36, box.Y + 14, box.Width - 60, box.Height - 28), true);
            y = box.Bottom + 28;

            // Footer note
            using (Font f = new Font(Font1, 13, FontStyle.Regular))
            using (SolidBrush b = new SolidBrush(Muted))
                g.DrawString("Favor de pasar por el área de Recursos Humanos a retirar su premio.", f, b, new RectangleF(x, y, w2, 28), leftFmt);

            // Signature (right, near the bottom)
            float sx = card.Right - 56 - 300;
            float sy = card.Bottom - 70;
            using (Pen pen = new Pen(Ink, 1.5f))
                g.DrawLine(pen, sx, sy, sx + 300, sy);
            using (Font f = new Font(Font1, 13, FontStyle.Regular))
            using (SolidBrush b = new SolidBrush(Ink))
            {
                g.DrawString("Atentamente,", f, b, new RectangleF(sx, sy - 32, 300, 26), center);
                g.DrawString("Dirección de Recursos Humanos", f, b, new RectangleF(sx, sy + 6, 300, 28), center);
            }
        }

        // Draws text left-aligned, shrinking the font until it fits (one line, or inside the box when wrap is true).
        static void DibujarAjustado(Graphics g, string text, FontStyle style, float size, float minSize, Color color, RectangleF r, bool wrap)
        {
            float s = size;
            Font f = new Font(Font1, s, style);
            while (s > minSize)
            {
                SizeF m = wrap ? g.MeasureString(text, f, (int)r.Width) : g.MeasureString(text, f);
                if (wrap ? m.Height <= r.Height : m.Width <= r.Width) break;
                f.Dispose();
                s -= 1;
                f = new Font(Font1, s, style);
            }
            StringFormat sf = new StringFormat
            {
                Alignment = StringAlignment.Near,
                LineAlignment = wrap ? StringAlignment.Center : StringAlignment.Near,
                Trimming = StringTrimming.EllipsisCharacter
            };
            if (!wrap) sf.FormatFlags = StringFormatFlags.NoWrap;
            using (f)
            using (SolidBrush b = new SolidBrush(color))
                g.DrawString(text, f, b, r, sf);
        }

        static GraphicsPath Rounded(RectangleF r, float radius)
        {
            return Rounded(r, radius, true, true, true, true);
        }

        static GraphicsPath Rounded(RectangleF r, float rad, bool tl, bool tr, bool br, bool bl)
        {
            GraphicsPath p = new GraphicsPath();
            float d = rad * 2;
            if (tl) p.AddArc(r.X, r.Y, d, d, 180, 90); else p.AddLine(r.X, r.Y, r.X, r.Y);
            if (tr) p.AddArc(r.Right - d, r.Y, d, d, 270, 90); else p.AddLine(r.Right, r.Y, r.Right, r.Y);
            if (br) p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); else p.AddLine(r.Right, r.Bottom, r.Right, r.Bottom);
            if (bl) p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); else p.AddLine(r.X, r.Bottom, r.X, r.Bottom);
            p.CloseFigure();
            return p;
        }
    }
}
