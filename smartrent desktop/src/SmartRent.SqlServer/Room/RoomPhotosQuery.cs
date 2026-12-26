namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    // Không lấy cột content: mở danh sách ảnh chỉ cần ảnh nhỏ.
    public async Task<IReadOnlyList<RoomPhotoItem>> RoomPhotosAsync(int roomId, CancellationToken ct) =>
        await Rows<RoomPhoto>().Where(p => p.RoomId == roomId).OrderByDescending(p => p.IsCover).ThenBy(p => p.SortOrder)
            .Select(p => new RoomPhotoItem(p.Id, p.IsCover, p.FileName, p.Width, p.Height, p.Thumbnail)).ToListAsync(ct);
}
