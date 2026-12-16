using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Desktop.Services;

namespace SmartRent.Desktop.Components.Media;

/// <summary>Trình xem ảnh lớn (lightbox) trong hộp thoại, chuyển ảnh trước/sau.</summary>
public sealed partial class ImageViewerDialogViewModel : DialogViewModel
{
    public ImageViewerDialogViewModel(IReadOnlyList<string> sources, int index)
    {
        Sources = sources;
        Index = Math.Clamp(index, 0, Math.Max(0, sources.Count - 1));
        Title = "Xem ảnh";
        UpdateSubtitle();
    }

    public IReadOnlyList<string> Sources { get; }
    public override DialogSize Size => DialogSize.ExtraLarge;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Current))]
    [NotifyCanExecuteChangedFor(nameof(PreviousCommand), nameof(NextCommand))]
    public partial int Index { get; set; }

    public string Current => Sources.Count == 0 ? "demo:5" : Sources[Index];

    partial void OnIndexChanged(int value) => UpdateSubtitle();

    private void UpdateSubtitle() =>
        Subtitle = Sources.Count == 0 ? "Chưa có ảnh" : $"Ảnh {Index + 1}/{Sources.Count}" + (Current.StartsWith("demo:") ? " · ảnh minh họa demo" : $" · {System.IO.Path.GetFileName(Current)}");

    private bool CanPrevious() => Index > 0;
    private bool CanNext() => Index < Sources.Count - 1;

    [RelayCommand(CanExecute = nameof(CanPrevious))] private void Previous() => Index--;
    [RelayCommand(CanExecute = nameof(CanNext))] private void Next() => Index++;
}
