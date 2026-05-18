using Microsoft.Win32;

namespace NeoTools;

internal enum AppTheme
{
    Light,
    Dark
}

internal sealed class ThemeService
{
    private const string PersonalizeKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string AppsUseLightThemeValue = "AppsUseLightTheme";

    public AppTheme CurrentTheme
    {
        get
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKeyPath, false);
                var raw = key?.GetValue(AppsUseLightThemeValue);
                return raw is int value && value == 0 ? AppTheme.Dark : AppTheme.Light;
            }
            catch
            {
                return AppTheme.Light;
            }
        }
    }
}

internal sealed record ThemePalette(
    AppTheme Theme,
    Color Window,
    Color Surface,
    Color SurfaceRaised,
    Color Border,
    Color Text,
    Color MutedText,
    Color Accent,
    Color AccentHover,
    Color AccentText,
    Color Danger,
    Color Input,
    Color MenuHighlight)
{
    public static ThemePalette From(AppTheme theme)
    {
        return theme == AppTheme.Dark
            ? new ThemePalette(
                theme,
                Color.FromArgb(22, 24, 28),
                Color.FromArgb(31, 34, 39),
                Color.FromArgb(42, 46, 52),
                Color.FromArgb(63, 68, 76),
                Color.FromArgb(240, 243, 247),
                Color.FromArgb(166, 174, 184),
                Color.FromArgb(66, 135, 245),
                Color.FromArgb(82, 151, 255),
                Color.White,
                Color.FromArgb(222, 84, 84),
                Color.FromArgb(17, 19, 23),
                Color.FromArgb(47, 51, 58))
            : new ThemePalette(
                theme,
                Color.FromArgb(247, 248, 250),
                Color.White,
                Color.FromArgb(241, 243, 246),
                Color.FromArgb(212, 216, 222),
                Color.FromArgb(29, 35, 43),
                Color.FromArgb(94, 103, 116),
                Color.FromArgb(32, 102, 212),
                Color.FromArgb(18, 86, 192),
                Color.White,
                Color.FromArgb(190, 55, 55),
                Color.White,
                Color.FromArgb(229, 237, 250));
    }
}

internal static class ThemeApplier
{
    public static void Apply(Form form, ThemePalette palette)
    {
        form.BackColor = palette.Window;
        form.ForeColor = palette.Text;
        ApplyToChildren(form, palette);
    }

    public static void ApplyToChildren(Control parent, ThemePalette palette)
    {
        foreach (Control child in parent.Controls)
        {
            Apply(child, palette);
            ApplyToChildren(child, palette);
        }
    }

    public static void Apply(Control control, ThemePalette palette)
    {
        control.ForeColor = palette.Text;

        switch (control)
        {
            case Button button:
                ApplyButton(button, palette);
                break;
            case TextBox textBox:
                textBox.BackColor = palette.Input;
                textBox.ForeColor = palette.Text;
                textBox.BorderStyle = BorderStyle.FixedSingle;
                break;
            case RichTextBox richTextBox:
                richTextBox.BackColor = palette.Input;
                richTextBox.ForeColor = palette.Text;
                richTextBox.BorderStyle = BorderStyle.FixedSingle;
                break;
            case Panel or TableLayoutPanel or FlowLayoutPanel:
                control.BackColor = control.Tag as string == "Raised" ? palette.SurfaceRaised : palette.Surface;
                break;
            case Label label:
                label.BackColor = Color.Transparent;
                label.ForeColor = label.Tag as string == "Muted" ? palette.MutedText : palette.Text;
                break;
            case CheckBox checkBox:
                checkBox.BackColor = palette.Surface;
                checkBox.ForeColor = palette.Text;
                break;
            default:
                control.BackColor = control.Parent?.BackColor ?? palette.Surface;
                break;
        }
    }

    public static void Apply(ToolStrip toolStrip, ThemePalette palette)
    {
        toolStrip.BackColor = palette.Surface;
        toolStrip.ForeColor = palette.Text;
        toolStrip.Renderer = new ToolStripProfessionalRenderer(new ThemedColorTable(palette));

        foreach (ToolStripItem item in toolStrip.Items)
        {
            Apply(item, palette);
        }
    }

    public static void Apply(ContextMenuStrip contextMenu, ThemePalette palette)
    {
        contextMenu.BackColor = palette.Surface;
        contextMenu.ForeColor = palette.Text;
        contextMenu.Renderer = new ToolStripProfessionalRenderer(new ThemedColorTable(palette));

        foreach (ToolStripItem item in contextMenu.Items)
        {
            Apply(item, palette);
        }
    }

    private static void Apply(ToolStripItem item, ThemePalette palette)
    {
        item.BackColor = palette.Surface;
        item.ForeColor = palette.Text;

        if (item is ToolStripMenuItem menuItem)
        {
            foreach (ToolStripItem dropDownItem in menuItem.DropDownItems)
            {
                Apply(dropDownItem, palette);
            }
        }
    }

    private static void ApplyButton(Button button, ThemePalette palette)
    {
        var primary = button.Tag as string == "Primary";
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = primary ? palette.Accent : palette.Border;
        button.BackColor = primary ? palette.Accent : palette.SurfaceRaised;
        button.ForeColor = primary ? palette.AccentText : palette.Text;
        button.UseVisualStyleBackColor = false;
    }

    private sealed class ThemedColorTable : ProfessionalColorTable
    {
        private readonly ThemePalette _palette;

        public ThemedColorTable(ThemePalette palette)
        {
            _palette = palette;
        }

        public override Color ToolStripDropDownBackground => _palette.Surface;
        public override Color ImageMarginGradientBegin => _palette.Surface;
        public override Color ImageMarginGradientMiddle => _palette.Surface;
        public override Color ImageMarginGradientEnd => _palette.Surface;
        public override Color MenuBorder => _palette.Border;
        public override Color MenuItemBorder => _palette.Border;
        public override Color MenuItemSelected => _palette.MenuHighlight;
        public override Color MenuItemSelectedGradientBegin => _palette.MenuHighlight;
        public override Color MenuItemSelectedGradientEnd => _palette.MenuHighlight;
        public override Color MenuItemPressedGradientBegin => _palette.SurfaceRaised;
        public override Color MenuItemPressedGradientMiddle => _palette.SurfaceRaised;
        public override Color MenuItemPressedGradientEnd => _palette.SurfaceRaised;
        public override Color SeparatorDark => _palette.Border;
        public override Color SeparatorLight => _palette.Border;
        public override Color ToolStripBorder => _palette.Border;
        public override Color ToolStripGradientBegin => _palette.Surface;
        public override Color ToolStripGradientMiddle => _palette.Surface;
        public override Color ToolStripGradientEnd => _palette.Surface;
    }
}
