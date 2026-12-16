using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace SmartRent.Desktop.Features.Ai;

public partial class AiChatView : UserControl
{
    private AiChatViewModel? _vm;

    public AiChatView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Unloaded += (_, _) => Attach(null);
        Loaded += (_, _) => Attach(DataContext as AiChatViewModel);
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e) => Attach(e.NewValue as AiChatViewModel);

    private void Attach(AiChatViewModel? vm)
    {
        if (_vm is not null) _vm.Messages.CollectionChanged -= OnMessagesChanged;
        _vm = vm;
        if (_vm is not null) _vm.Messages.CollectionChanged += OnMessagesChanged;
    }

    /// <summary>Tự cuộn xuống tin mới nhất.</summary>
    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () => MessageScroll.ScrollToEnd());

    /// <summary>Enter gửi, Shift+Enter xuống dòng.</summary>
    private void OnInputKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) return;
        e.Handled = true;
        if (_vm?.SendCommand.CanExecute(null) == true) _vm.SendCommand.Execute(null);
    }
}
