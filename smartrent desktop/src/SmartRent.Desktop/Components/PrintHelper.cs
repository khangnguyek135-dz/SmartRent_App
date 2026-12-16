using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace SmartRent.Desktop.Components;

/// <summary>Gắn vào nút: bấm mở hộp thoại in của Windows và in phần tử đích (bản in hóa đơn, biên bản…). Không in khi người dùng hủy.</summary>
public static class PrintHelper
{
    public static readonly DependencyProperty PrintTargetProperty = DependencyProperty.RegisterAttached(
        "PrintTarget", typeof(FrameworkElement), typeof(PrintHelper), new PropertyMetadata(null, OnChanged));

    public static readonly DependencyProperty DocumentNameProperty = DependencyProperty.RegisterAttached(
        "DocumentName", typeof(string), typeof(PrintHelper), new PropertyMetadata("SmartRent"));

    public static FrameworkElement? GetPrintTarget(DependencyObject o) => (FrameworkElement?)o.GetValue(PrintTargetProperty);
    public static void SetPrintTarget(DependencyObject o, FrameworkElement? value) => o.SetValue(PrintTargetProperty, value);
    public static string GetDocumentName(DependencyObject o) => (string)o.GetValue(DocumentNameProperty);
    public static void SetDocumentName(DependencyObject o, string value) => o.SetValue(DocumentNameProperty, value);

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ButtonBase button) return;
        button.Click -= OnClick;
        if (e.NewValue is not null) button.Click += OnClick;
    }

    private static void OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not ButtonBase button || GetPrintTarget(button) is not { } target) return;
        var dialog = new PrintDialog();
        if (dialog.ShowDialog() == true) dialog.PrintVisual(target, GetDocumentName(button));
    }
}
