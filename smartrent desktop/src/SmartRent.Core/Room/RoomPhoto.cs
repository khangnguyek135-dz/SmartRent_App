namespace SmartRent.Core.Models;

/// <summary>
/// Ảnh thật của phòng, lưu ở bảng riêng để danh sách phòng không phải tải dữ liệu ảnh và website đọc được trực tiếp.
/// <see cref="Room.Images"/> chỉ còn giữ ảnh minh họa của bản demo.
/// </summary>
public sealed class RoomPhoto : Entity
{
    public int RoomId { get; set; }
    public int SortOrder { get; set; }
    public bool IsCover { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "image/jpeg";
    public int Width { get; set; }
    public int Height { get; set; }
    /// <summary>Ảnh nhỏ cho danh sách.</summary>
    public byte[] Thumbnail { get; set; } = [];
    /// <summary>Ảnh đầy đủ, đã thu nhỏ khi tải lên.</summary>
    public byte[] Content { get; set; } = [];
    public DateTime CreatedAt { get; set; }
}
