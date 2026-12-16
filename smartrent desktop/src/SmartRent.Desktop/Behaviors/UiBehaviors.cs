using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SmartRent.Desktop.Behaviors;

/// <summary>Đưa focus vào phần tử (hoặc phần tử con nhập liệu đầu tiên) khi được nạp — dùng cho hộp thoại/form.</summary>
public static class FocusBehavior
{
    public static readonly DependencyProperty FocusOnLoadProperty = DependencyProperty.RegisterAttached(
        "FocusOnLoad", typeof(bool), typeof(FocusBehavior), new PropertyMetadata(false, OnChanged));

    public static bool GetFocusOnLoad(DependencyObject o) => (bool)o.GetValue(FocusOnLoadProperty);
    public static void SetFocusOnLoad(DependencyObject o, bool value) => o.SetValue(FocusOnLoadProperty, value);

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement element && e.NewValue is true) element.Loaded += OnLoaded;
    }

    private static void OnLoaded(object sender, RoutedEventArgs e)
    {
        var element = (FrameworkElement)sender;
        element.Loaded -= OnLoaded;
        element.Dispatcher.BeginInvoke(() =>
        {
            if (element.Focusable && element is not ContentControl and not Panel) element.Focus();
            else element.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }, System.Windows.Threading.DispatcherPriority.Input);
    }
}

/// <summary>Chọn hết nội dung khi TextBox nhận focus (bảng nhập nhanh, ô tiền).</summary>
public static class SelectAllOnFocusBehavior
{
    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
        "Enabled", typeof(bool), typeof(SelectAllOnFocusBehavior), new PropertyMetadata(false, OnChanged));

    public static bool GetEnabled(DependencyObject o) => (bool)o.GetValue(EnabledProperty);
    public static void SetEnabled(DependencyObject o, bool value) => o.SetValue(EnabledProperty, value);

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox box) return;
        if (e.NewValue is true) box.GotKeyboardFocus += OnFocus;
        else box.GotKeyboardFocus -= OnFocus;
    }

    private static void OnFocus(object sender, KeyboardFocusChangedEventArgs e) => ((TextBox)sender).SelectAll();
}

/// <summary>
/// ContentControl có hiệu ứng chuyển trang nhẹ (mờ dần + trượt 8px, 180ms).
/// Tắt được bằng <see cref="ReduceMotion"/> (cài đặt giao diện).
/// </summary>
public sealed class TransitionContentControl : ContentControl
{
    public static bool ReduceMotion { get; set; }

    private readonly TranslateTransform _translate = new();

    public TransitionContentControl()
    {
        RenderTransform = _translate;
        Focusable = false;
    }

    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);
        if (ReduceMotion || newContent is null || oldContent is null) return;
        var duration = TimeSpan.FromMilliseconds(180);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration) { EasingFunction = ease });
        _translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(8, 0, duration) { EasingFunction = ease });
    }
}

/// <summary>
/// Con lăn chuột trên vùng cuộn lồng nhau (bảng, ô văn bản nhiều dòng trong trang cuộn): khi vùng trong cùng
/// không cuộn tiếp được theo hướng đó thì chuyển sự kiện cho vùng cuộn bên ngoài, tránh “kẹt” cuộn trang.
/// </summary>
public static class NestedScrollFix
{
    public static void Register() =>
        EventManager.RegisterClassHandler(typeof(ScrollViewer), UIElement.PreviewMouseWheelEvent, new MouseWheelEventHandler(OnPreviewMouseWheel));

    private static void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (e.Handled || sender is not ScrollViewer viewer) return;
        if (!ReferenceEquals(Nearest(e.OriginalSource as DependencyObject), viewer)) return;
        var canScroll = e.Delta > 0 ? viewer.VerticalOffset > 0 : viewer.VerticalOffset < viewer.ScrollableHeight;
        if (canScroll) return;
        if (VisualTreeHelper.GetParent(viewer) is not UIElement parent) return;
        e.Handled = true;
        parent.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = UIElement.MouseWheelEvent, Source = viewer });
    }

    private static ScrollViewer? Nearest(DependencyObject? node)
    {
        while (node is not null)
        {
            if (node is ScrollViewer viewer) return viewer;
            node = node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);
        }
        return null;
    }
}

/// <summary>Enter chuyển focus sang ô nhập kế tiếp (nhập liệu hàng loạt kiểu bảng tính); Shift+Enter quay lại ô trước.</summary>
public static class EnterMovesFocus
{
    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
        "Enabled", typeof(bool), typeof(EnterMovesFocus), new PropertyMetadata(false, OnChanged));

    public static bool GetEnabled(DependencyObject o) => (bool)o.GetValue(EnabledProperty);
    public static void SetEnabled(DependencyObject o, bool value) => o.SetValue(EnabledProperty, value);

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement element) return;
        element.PreviewKeyDown -= OnKeyDown;
        if (e.NewValue is true) element.PreviewKeyDown += OnKeyDown;
    }

    private static void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not UIElement element) return;
        var direction = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? FocusNavigationDirection.Previous : FocusNavigationDirection.Next;
        if (element is TextBox box) box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        element.MoveFocus(new TraversalRequest(direction));
        e.Handled = true;
    }
}
