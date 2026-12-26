using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>Ảnh phòng. Phòng có ảnh thì luôn có đúng một ảnh bìa.</summary>
public sealed class RoomPhotoService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), IRoomPhotoService
{
    private const int MaxBytes = 5 * 1024 * 1024;

    private Room? RoomInScope(int? id) =>
        id is { } key && Data.Rooms.GetById(key) is { } room && InScope(room.PropertyId) ? room : null;

    public async Task<IReadOnlyList<RoomPhotoItem>> GetAsync(int roomId, CancellationToken ct = default)
    {
        if (!User.Can(Permission.ViewRooms) || RoomInScope(roomId) is null) return [];
        if (Data is ISelectionQueries sql) return await sql.RoomPhotosAsync(roomId, ct);
        return Data.RoomPhotos.Find(p => p.RoomId == roomId).OrderByDescending(p => p.IsCover).ThenBy(p => p.SortOrder)
            .Select(p => new RoomPhotoItem(p.Id, p.IsCover, p.FileName, p.Width, p.Height, p.Thumbnail)).ToList();
    }

    public Task<byte[]?> GetContentAsync(int photoId, CancellationToken ct = default)
    {
        var photo = User.Can(Permission.ViewRooms) ? Data.RoomPhotos.GetById(photoId) : null;
        return Task.FromResult(RoomInScope(photo?.RoomId) is null ? null : photo!.Content);
    }

    public Task<OperationResult> AddAsync(int roomId, IReadOnlyList<RoomPhotoInput> photos, CancellationToken ct = default) => Task.FromResult(Add(roomId, photos));
    public Task<OperationResult> SetCoverAsync(int photoId, CancellationToken ct = default) => Task.FromResult(SetCover(photoId));
    public Task<OperationResult> RemoveAsync(int photoId, CancellationToken ct = default) => Task.FromResult(Remove(photoId));

    private OperationResult Add(int roomId, IReadOnlyList<RoomPhotoInput> photos)
    {
        if (Require(Permission.ManageRooms) is { } denied) return denied;
        if (RoomInScope(roomId) is not { } room) return OperationResult.Fail("Không tìm thấy phòng.");
        if (photos.Count == 0) return OperationResult.Fail("Chưa chọn ảnh.");
        var count = Data.RoomPhotos.CountWhere(p => p.RoomId == roomId);
        if (count + photos.Count > IRoomPhotoService.MaxPhotos)
            return OperationResult.Fail($"Mỗi phòng tối đa {IRoomPhotoService.MaxPhotos} ảnh. Phòng {room.Code} đang có {count} ảnh.");
        if (photos.FirstOrDefault(p => !IsJpeg(p.Content) || !IsJpeg(p.Thumbnail)) is { } bad)
            return OperationResult.Fail($"{bad.FileName} không phải ảnh hợp lệ.");
        if (photos.FirstOrDefault(p => p.Content.Length > MaxBytes) is { } big)
            return OperationResult.Fail($"{big.FileName} vượt quá {MaxBytes / 1024 / 1024} MB.");
        Data.Write(() =>
        {
            var existing = count == 0 ? [] : Data.RoomPhotos.Find(p => p.RoomId == roomId);
            int order = existing.Count == 0 ? 0 : existing.Max(p => p.SortOrder);
            bool cover = existing.Any(p => p.IsCover);
            foreach (var p in photos)
            {
                Data.RoomPhotos.Add(new RoomPhoto
                {
                    RoomId = roomId, SortOrder = ++order, IsCover = !cover, FileName = p.FileName.Length > 200 ? p.FileName[..200] : p.FileName,
                    Width = p.Width, Height = p.Height, Thumbnail = p.Thumbnail, Content = p.Content, CreatedAt = Now
                });
                cover = true;
            }
            Audit("Thêm ảnh phòng", EntityKind.Room, roomId, $"Phòng {room.Code}", $"Thêm {photos.Count} ảnh", room.PropertyId);
        }, EntityKind.Room);
        return OperationResult.Ok();
    }

    private OperationResult SetCover(int photoId)
    {
        if (Require(Permission.ManageRooms) is { } denied) return denied;
        var photo = Data.RoomPhotos.GetById(photoId);
        if (RoomInScope(photo?.RoomId) is not { } room) return OperationResult.Fail("Không tìm thấy ảnh.");
        if (photo!.IsCover) return OperationResult.Ok();
        Data.Write(() =>
        {
            foreach (var p in Data.RoomPhotos.Find(p => p.RoomId == room.Id && p.IsCover)) p.IsCover = false;
            photo.IsCover = true;
            Audit("Đổi ảnh bìa phòng", EntityKind.Room, room.Id, $"Phòng {room.Code}", photo.FileName, room.PropertyId);
        }, EntityKind.Room);
        return OperationResult.Ok();
    }

    private OperationResult Remove(int photoId)
    {
        if (Require(Permission.ManageRooms) is { } denied) return denied;
        var photo = Data.RoomPhotos.GetById(photoId);
        if (RoomInScope(photo?.RoomId) is not { } room) return OperationResult.Fail("Không tìm thấy ảnh.");
        Data.Write(() =>
        {
            if (photo!.IsCover && Data.RoomPhotos.Find(p => p.RoomId == room.Id && p.Id != photoId).MinBy(p => p.SortOrder) is { } next)
                next.IsCover = true;
            Data.RoomPhotos.Remove(photoId);
            Audit("Xóa ảnh phòng", EntityKind.Room, room.Id, $"Phòng {room.Code}", photo.FileName, room.PropertyId);
        }, EntityKind.Room);
        return OperationResult.Ok();
    }

    private static bool IsJpeg(byte[] data) => data is [0xFF, 0xD8, 0xFF, ..];
}
