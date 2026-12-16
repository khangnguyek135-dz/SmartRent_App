namespace SmartRent.Desktop.Features.Rooms;

/// <summary>Tham số mở form phòng: sửa (RoomId) hoặc thêm mới với cơ sở/tầng chọn sẵn.</summary>
public sealed record RoomEditorArgs(int? RoomId, int? PropertyId = null, int? FloorId = null);
