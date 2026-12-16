using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SmartRent.Core.Common;

namespace SmartRent.Desktop.Components.Forms;

/// <summary>
/// Ô nhập tiền VND: chỉ nhận chữ số, tự thêm dấu phân cách nghìn khi gõ, giữ vị trí con trỏ,
/// giá trị nguồn là decimal (không dùng float/double). Đơn vị “₫” ghi ở nhãn trường hoặc placeholder.
/// </summary>
public class CurrencyInput : Wpf.Ui.Controls.TextBox
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(decimal?), typeof(CurrencyInput),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(nameof(Maximum), typeof(decimal), typeof(CurrencyInput), new PropertyMetadata(99_999_999_999_999m));

    private bool _formatting;

    public CurrencyInput()
    {
        TextAlignment = TextAlignment.Right;
        PlaceholderText = "0 ₫";
        InputScope = new InputScope { Names = { new InputScopeName(InputScopeNameValue.Number) } };
        DataObject.AddPastingHandler(this, OnPaste);
    }

    public decimal? Value { get => (decimal?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public decimal Maximum { get => (decimal)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }

    protected override void OnPreviewTextInput(TextCompositionEventArgs e)
    {
        if (!e.Text.All(char.IsDigit)) e.Handled = true;
        base.OnPreviewTextInput(e);
    }

    private void OnPaste(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetData(typeof(string)) is not string text || Money.TryParse(text) is null) e.CancelCommand();
    }

    protected override void OnTextChanged(TextChangedEventArgs e)
    {
        base.OnTextChanged(e);
        if (_formatting) return;
        _formatting = true;
        try
        {
            var digitsBeforeCaret = Text[..Math.Min(CaretIndex, Text.Length)].Count(char.IsDigit);
            var parsed = Money.TryParse(Text);
            if (parsed is { } value && value > Maximum) value = Maximum;
            else if (parsed is null) value = 0;
            else value = parsed.Value;

            if (parsed is null)
            {
                Value = null;
                Text = string.Empty;
                return;
            }

            Value = value;
            var formatted = Money.FormatNumber(value);
            Text = formatted;
            // Đặt lại con trỏ sau đúng số chữ số đã gõ.
            var caret = 0;
            var seen = 0;
            while (caret < formatted.Length && seen < digitsBeforeCaret)
            {
                if (char.IsDigit(formatted[caret])) seen++;
                caret++;
            }
            CaretIndex = caret;
        }
        finally
        {
            _formatting = false;
        }
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var input = (CurrencyInput)d;
        if (input._formatting) return;
        input._formatting = true;
        input.Text = e.NewValue is decimal value ? Money.FormatNumber(value) : string.Empty;
        input._formatting = false;
    }
}

/// <summary>Ô nhập phần trăm (0–100, tối đa 2 chữ số thập phân, dấu phẩy kiểu Việt Nam).</summary>
public class PercentageInput : Wpf.Ui.Controls.TextBox
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(decimal?), typeof(PercentageInput),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    private bool _formatting;

    public PercentageInput() => TextAlignment = TextAlignment.Right;

    public decimal? Value { get => (decimal?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    protected override void OnPreviewTextInput(TextCompositionEventArgs e)
    {
        if (!e.Text.All(c => char.IsDigit(c) || c is ',' or '.')) e.Handled = true;
        base.OnPreviewTextInput(e);
    }

    protected override void OnTextChanged(TextChangedEventArgs e)
    {
        base.OnTextChanged(e);
        if (_formatting) return;
        _formatting = true;
        var normalized = Text.Replace(',', '.');
        Value = decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? Math.Clamp(Math.Round(v, 2), 0, 100) : null;
        _formatting = false;
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        _formatting = true;
        Text = Value is { } v ? v.ToString("0.##", Money.Vietnamese) : string.Empty;
        _formatting = false;
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var input = (PercentageInput)d;
        if (input._formatting) return;
        input._formatting = true;
        input.Text = e.NewValue is decimal v ? v.ToString("0.##", Money.Vietnamese) : string.Empty;
        input._formatting = false;
    }
}
