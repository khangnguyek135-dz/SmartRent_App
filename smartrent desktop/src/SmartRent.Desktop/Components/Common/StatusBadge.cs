using System.Windows;
using System.Windows.Controls;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;

namespace SmartRent.Desktop.Components.Common;

/// <summary>
/// Nhãn trạng thái dùng chung. Gán <see cref="Status"/> bằng bất kỳ enum trạng thái nào;
/// nhãn và màu lấy từ <see cref="StatusMapper"/> để đồng nhất trên mọi màn hình.
/// </summary>
public sealed class StatusBadge : Control
{
    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
        nameof(Status), typeof(object), typeof(StatusBadge), new PropertyMetadata(null, OnStatusChanged));

    private static readonly DependencyPropertyKey TextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(Text), typeof(string), typeof(StatusBadge), new PropertyMetadata("—"));

    public static readonly DependencyProperty TextProperty = TextPropertyKey.DependencyProperty;

    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(
        nameof(Tone), typeof(StatusTone), typeof(StatusBadge), new PropertyMetadata(StatusTone.Neutral));

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label), typeof(string), typeof(StatusBadge), new PropertyMetadata(null, OnStatusChanged));

    public static readonly DependencyProperty ShowDotProperty = DependencyProperty.Register(
        nameof(ShowDot), typeof(bool), typeof(StatusBadge), new PropertyMetadata(true));

    public object? Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    /// <summary>Ghi đè nhãn hiển thị (giữ màu theo Status hoặc Tone).</summary>
    public string? Label
    {
        get => (string?)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string Text => (string)GetValue(TextProperty);

    public StatusTone Tone
    {
        get => (StatusTone)GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }

    public bool ShowDot
    {
        get => (bool)GetValue(ShowDotProperty);
        set => SetValue(ShowDotProperty, value);
    }

    private static void OnStatusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var badge = (StatusBadge)d;
        if (badge.Status is not null)
        {
            var info = StatusMapper.MapAny(badge.Status);
            badge.SetValue(TextPropertyKey, badge.Label ?? info.Label);
            badge.Tone = info.Tone;
        }
        else
        {
            badge.SetValue(TextPropertyKey, badge.Label ?? "—");
        }
    }
}
