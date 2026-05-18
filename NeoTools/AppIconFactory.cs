using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace NeoTools;

internal static class AppIconFactory
{
    private static readonly Color Background = Color.FromArgb(44, 46, 50);
    private static readonly Color Glyph = Color.FromArgb(206, 210, 216);
    private static readonly Color Shadow = Color.FromArgb(120, 14, 16, 18);

    public static Icon CreateTrayIcon()
    {
        var size = Math.Max(16, Math.Max(SystemInformation.SmallIconSize.Width, SystemInformation.SmallIconSize.Height));
        return CreateIcon(size);
    }

    public static Icon CreateWindowIcon()
    {
        return CreateIcon(32);
    }

    private static Icon CreateIcon(int size)
    {
        using var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);

        graphics.Clear(Color.Transparent);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

        DrawBackground(graphics, size);
        DrawUndereyeMark(graphics, size);

        var handle = bitmap.GetHicon();
        try
        {
            using var icon = Icon.FromHandle(handle);
            return (Icon)icon.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    private static void DrawBackground(Graphics graphics, int size)
    {
        var inset = Math.Max(1f, size * 0.06f);
        var radius = Math.Max(4f, size * 0.24f);
        var bounds = new RectangleF(inset, inset, size - (inset * 2), size - (inset * 2));

        using var path = RoundedRectangle(bounds, radius);
        using var brush = new SolidBrush(Background);
        graphics.FillPath(brush, path);
    }

    private static void DrawUndereyeMark(Graphics graphics, int size)
    {
        var stroke = Math.Max(1.55f, size * 0.105f);
        var underlineStroke = Math.Max(1.35f, size * 0.085f);
        var pupil = Math.Max(2.35f, size * 0.17f);

        var left = new PointF(size * 0.22f, size * 0.43f);
        var right = new PointF(size * 0.78f, size * 0.43f);
        var upperLeft = new PointF(size * 0.34f, size * 0.25f);
        var upperRight = new PointF(size * 0.66f, size * 0.25f);
        var lowerRight = new PointF(size * 0.66f, size * 0.60f);
        var lowerLeft = new PointF(size * 0.34f, size * 0.60f);

        using var eyePath = new GraphicsPath();
        eyePath.AddBezier(left, upperLeft, upperRight, right);
        eyePath.AddBezier(right, lowerRight, lowerLeft, left);

        using var shadowPen = new Pen(Shadow, stroke + 0.8f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        using var glyphPen = new Pen(Glyph, stroke)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        graphics.DrawPath(shadowPen, eyePath);
        graphics.DrawPath(glyphPen, eyePath);

        using var pupilBrush = new SolidBrush(Glyph);
        var pupilBounds = new RectangleF((size - pupil) / 2f, (size * 0.43f) - (pupil / 2f), pupil, pupil);
        graphics.FillEllipse(pupilBrush, pupilBounds);

        using var underlinePen = new Pen(Glyph, underlineStroke)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        graphics.DrawBezier(
            underlinePen,
            new PointF(size * 0.31f, size * 0.73f),
            new PointF(size * 0.42f, size * 0.80f),
            new PointF(size * 0.58f, size * 0.80f),
            new PointF(size * 0.69f, size * 0.73f));
    }

    private static GraphicsPath RoundedRectangle(RectangleF bounds, float radius)
    {
        var diameter = radius * 2f;
        var path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr handle);
}
