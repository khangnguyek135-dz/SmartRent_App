using SmartRent.Core.Common;

namespace SmartRent.Core.Interfaces;

// ═════════════════════════ ẢNH PHÒNG ═════════════════════════

/// <summary>Thông tin một ảnh kèm ảnh nhỏ. Ảnh đầy đủ lấy riêng bằng <see cref="IRoomPhotoService.GetContentAsync"/>.</summary>
public sealed record RoomPhotoItem(int Id, bool IsCover, string FileName, int Width, int Height, byte[] Thumbnail);

/// <summary>Ảnh JPEG đã thu nhỏ, sẵn sàng để lưu.</summary>
public sealed record RoomPhotoInput(string FileName, int Width, int Height, byte[] Thumbnail, byte[] Content);

public interface IRoomPhotoService
{
    const int MaxPhotos = 12;
    /// <summary>Ảnh bìa đứng đầu, sau đó theo thứ tự tải lên.</summary>
    Task<IReadOnlyList<RoomPhotoItem>> GetAsync(int roomId, CancellationToken ct = default);
    Task<byte[]?> GetContentAsync(int photoId, CancellationToken ct = default);
    Task<OperationResult> AddAsync(int roomId, IReadOnlyList<RoomPhotoInput> photos, CancellationToken ct = default);
    Task<OperationResult> SetCoverAsync(int photoId, CancellationToken ct = default);
    Task<OperationResult> RemoveAsync(int photoId, CancellationToken ct = default);
}
