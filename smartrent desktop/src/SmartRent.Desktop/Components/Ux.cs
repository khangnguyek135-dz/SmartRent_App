using System.Windows;
using System.Windows.Media;
using Wpf.Ui.Controls;

namespace SmartRent.Desktop.Components;

/// <summary>
/// Thuộc tính đính kèm dùng chung cho các ControlTemplate của Design System
/// (icon trên nút, màu hover/pressed theo biến thể, độ bo góc...).
/// </summary>
public static class Ux
{
    public static readonly DependencyProperty IconProperty = DependencyProperty.RegisterAttached(
        "Icon", typeof(SymbolRegular), typeof(Ux), new PropertyMetadata(SymbolRegular.Empty));

    public static SymbolRegular GetIcon(DependencyObject o) => (SymbolRegular)o.GetValue(IconProperty);
    public static void SetIcon(DependencyObject o, SymbolRegular value) => o.SetValue(IconProperty, value);

    public static readonly DependencyProperty HoverBackgroundProperty = DependencyProperty.RegisterAttached(
        "HoverBackground", typeof(Brush), typeof(Ux), new PropertyMetadata(null));

    public static Brush? GetHoverBackground(DependencyObject o) => (Brush?)o.GetValue(HoverBackgroundProperty);
    public static void SetHoverBackground(DependencyObject o, Brush? value) => o.SetValue(HoverBackgroundProperty, value);

    public static readonly DependencyProperty PressedBackgroundProperty = DependencyProperty.RegisterAttached(
        "PressedBackground", typeof(Brush), typeof(Ux), new PropertyMetadata(null));

    public static Brush? GetPressedBackground(DependencyObject o) => (Brush?)o.GetValue(PressedBackgroundProperty);
    public static void SetPressedBackground(DependencyObject o, Brush? value) => o.SetValue(PressedBackgroundProperty, value);

    public static readonly DependencyProperty HoverForegroundProperty = DependencyProperty.RegisterAttached(
        "HoverForeground", typeof(Brush), typeof(Ux), new PropertyMetadata(null));

    public static Brush? GetHoverForeground(DependencyObject o) => (Brush?)o.GetValue(HoverForegroundProperty);
    public static void SetHoverForeground(DependencyObject o, Brush? value) => o.SetValue(HoverForegroundProperty, value);

    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.RegisterAttached(
        "CornerRadius", typeof(CornerRadius), typeof(Ux), new PropertyMetadata(new CornerRadius(10)));

    public static CornerRadius GetCornerRadius(DependencyObject o) => (CornerRadius)o.GetValue(CornerRadiusProperty);
    public static void SetCornerRadius(DependencyObject o, CornerRadius value) => o.SetValue(CornerRadiusProperty, value);

    /// <summary>Số đếm hiển thị dạng badge (menu, nút chuông...). 0 = ẩn.</summary>
    public static readonly DependencyProperty BadgeProperty = DependencyProperty.RegisterAttached(
        "Badge", typeof(int), typeof(Ux), new PropertyMetadata(0));

    public static int GetBadge(DependencyObject o) => (int)o.GetValue(BadgeProperty);
    public static void SetBadge(DependencyObject o, int value) => o.SetValue(BadgeProperty, value);
}
