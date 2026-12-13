using System.Windows;
using System.Windows.Media;

namespace NZN.ClipJoin.App;

public static class ButtonIcon
{
    public static readonly DependencyProperty GlyphProperty =
        DependencyProperty.RegisterAttached("Glyph", typeof(Geometry), typeof(ButtonIcon));

    public static Geometry? GetGlyph(DependencyObject element) => (Geometry?)element.GetValue(GlyphProperty);

    public static void SetGlyph(DependencyObject element, Geometry? glyph) => element.SetValue(GlyphProperty, glyph);
}
