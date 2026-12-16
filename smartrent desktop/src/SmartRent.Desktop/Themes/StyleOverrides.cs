using System.Windows;
using System.Windows.Controls;
using SmartRent.Desktop.Components.Forms;

namespace SmartRent.Desktop.Themes;

/// <summary>
/// Tạo style kế thừa style WPF UI bằng code lúc khởi động.
/// Lý do: trong App.xaml, <c>BasedOn="{StaticResource {x:Type TextBox}}"</c> trùng khóa với chính style mới nên
/// BasedOn thành null và control mất template WPF UI. Lấy style gốc trước rồi mới ghi đè khóa giải quyết triệt để.
/// </summary>
public static class StyleOverrides
{
    public static void Apply(Application app)
    {
        var errorTemplate = (ControlTemplate)app.FindResource("Validation.ErrorTemplate");

        Style Derive(Type target, Type baseKey, params Setter[] extra)
        {
            var style = new Style(target, app.TryFindResource(baseKey) as Style);
            style.Setters.Add(new Setter(Validation.ErrorTemplateProperty, errorTemplate));
            foreach (var setter in extra) style.Setters.Add(setter);
            style.Seal();
            return style;
        }

        var uiTextBox = typeof(Wpf.Ui.Controls.TextBox);
        var resources = app.Resources;

        var textBox = Derive(typeof(TextBox), typeof(TextBox));
        var uiText = Derive(uiTextBox, uiTextBox);
        var password = Derive(typeof(Wpf.Ui.Controls.PasswordBox), typeof(Wpf.Ui.Controls.PasswordBox));
        var combo = Derive(typeof(ComboBox), typeof(ComboBox));
        // Ngày dạng dd/MM/yyyy và lịch tiếng Việt (DatePicker định dạng theo Language của chính nó).
        var datePicker = Derive(typeof(DatePicker), typeof(DatePicker),
            new Setter(DatePicker.SelectedDateFormatProperty, DatePickerFormat.Short),
            new Setter(FrameworkElement.LanguageProperty, System.Windows.Markup.XmlLanguage.GetLanguage("vi-VN")));
        var currency = Derive(typeof(CurrencyInput), uiTextBox, new Setter(Wpf.Ui.Controls.TextBox.ClearButtonEnabledProperty, false));
        var percentage = Derive(typeof(PercentageInput), uiTextBox,
            new Setter(Wpf.Ui.Controls.TextBox.ClearButtonEnabledProperty, false),
            new Setter(Wpf.Ui.Controls.TextBox.PlaceholderTextProperty, "0 %"));
        var search = Derive(uiTextBox, uiTextBox,
            new Setter(Wpf.Ui.Controls.TextBox.ClearButtonEnabledProperty, true),
            new Setter(Wpf.Ui.Controls.TextBox.PlaceholderTextProperty, "Tìm kiếm…"));

        resources[typeof(TextBox)] = textBox;
        resources[uiTextBox] = uiText;
        resources[typeof(Wpf.Ui.Controls.PasswordBox)] = password;
        resources[typeof(ComboBox)] = combo;
        resources[typeof(DatePicker)] = datePicker;
        resources[typeof(CurrencyInput)] = currency;
        resources[typeof(PercentageInput)] = percentage;
        resources["SearchBox"] = search;
    }
}
