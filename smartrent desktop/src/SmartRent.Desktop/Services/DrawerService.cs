using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Services;

/// <summary>Nội dung ngăn kéo bên phải (xem nhanh, thao tác nhanh). View chọn qua DataTemplate theo kiểu.</summary>
public abstract partial class DrawerViewModel : ViewModelBase
{
    [ObservableProperty] public partial string Title { get; set; } = string.Empty;
    [ObservableProperty] public partial string? Subtitle { get; set; }
    [ObservableProperty] public partial bool IsLoading { get; set; }

    public virtual double Width => 440;
    internal IDrawerService? Host { get; set; }

    public virtual Task LoadAsync() => Task.CompletedTask;

    [RelayCommand]
    public void Close() => Host?.Close();
}

public interface IDrawerService
{
    DrawerViewModel? Current { get; }
    bool IsOpen { get; }
    Task OpenAsync(DrawerViewModel drawer);
    void Close();
}

/// <summary>Một ngăn kéo tại một thời điểm, thuộc phiên làm việc (scoped).</summary>
public sealed partial class DrawerService : ObservableObject, IDrawerService
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpen))]
    public partial DrawerViewModel? Current { get; private set; }

    public bool IsOpen => Current is not null;

    public async Task OpenAsync(DrawerViewModel drawer)
    {
        drawer.Host = this;
        Current = drawer;
        drawer.IsLoading = true;
        try
        {
            await drawer.LoadAsync();
        }
        finally
        {
            drawer.IsLoading = false;
        }
    }

    public void Close() => Current = null;
}
