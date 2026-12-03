namespace Pr00f;

static class Theme
{
    public static readonly Color Bg = Color.FromArgb(0x0B, 0x0F, 0x14);
    public static readonly Color Card = Color.FromArgb(0x15, 0x1B, 0x23);
    public static readonly Color Cyan = Color.FromArgb(0x22, 0xD3, 0xEE);
    public static readonly Color Text = Color.FromArgb(0xE6, 0xED, 0xF3);
    public static readonly Color Dim = Color.FromArgb(0x8B, 0x98, 0xA5);
    public static readonly Color Red = Color.FromArgb(0xF8, 0x71, 0x71);
    public static readonly Color Green = Color.FromArgb(0x4A, 0xDE, 0x80);

    public static Label L(string s, float size, Color c, bool bold = false, int maxW = 0) => new()
    {
        Text = s, AutoSize = true, ForeColor = c, BackColor = Color.Transparent,
        Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
        MaximumSize = new Size(maxW, 0)
    };

    public static Button B(string s, bool filled) => new()
    {
        Text = s, AutoSize = true, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
        Font = new Font("Segoe UI", 13, FontStyle.Bold), Padding = new Padding(10, 6, 10, 6),
        BackColor = filled ? Cyan : Bg, ForeColor = filled ? Bg : Cyan,
        FlatAppearance = { BorderColor = Cyan, BorderSize = 2 }
    };

    /// Schloss-Symbol für Tray und Fenster
    public static Icon AppIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillEllipse(new SolidBrush(Bg), 0, 0, 31, 31);
            using var pen = new Pen(Cyan, 3);
            g.DrawArc(pen, 10, 6, 12, 14, 180, 180);
            g.DrawLine(pen, 10, 13, 10, 16);
            g.DrawLine(pen, 22, 13, 22, 16);
            g.FillRectangle(new SolidBrush(Cyan), 8, 15, 16, 11);
            g.FillEllipse(new SolidBrush(Bg), 14, 18, 4, 4);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }
}
