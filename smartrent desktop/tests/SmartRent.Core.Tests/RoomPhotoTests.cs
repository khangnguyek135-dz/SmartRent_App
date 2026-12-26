using Microsoft.Extensions.DependencyInjection;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Tests;

/// <summary>Ảnh phòng: ảnh bìa, giới hạn, quyền và phạm vi cơ sở.</summary>
public class RoomPhotoTests
{
    private static readonly DateTime Now = new(2026, 10, 15, 10, 30, 0);
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

    private static RoomPhotoInput Photo(string name, byte[]? content = null) => new(name, 1600, 1200, Jpeg, content ?? Jpeg);

    private static async Task<ServiceProvider> LoginAsync(UserRole role = UserRole.Owner)
    {
        var sp = DemoDataConsistencyTests.Build(Now);
        await SwitchAsync(sp, role);
        return sp;
    }

    private static async Task SwitchAsync(IServiceProvider sp, UserRole role)
    {
        var auth = sp.GetRequiredService<IAuthService>();
        Assert.True((await auth.LoginAsync(auth.GetDemoAccounts().First(a => a.Role == role).Email, DemoSeeder.DemoPassword)).Success);
    }

    [Fact]
    public async Task A_room_with_photos_always_has_exactly_one_cover()
    {
        using var sp = await LoginAsync();
        var photos = sp.GetRequiredService<IRoomPhotoService>();
        int room = sp.GetRequiredService<IDataContext>().Rooms.GetAll()[0].Id;
        Assert.True((await photos.AddAsync(room, [Photo("a.jpg"), Photo("b.jpg")])).Success);
        Assert.True((await photos.AddAsync(room, [Photo("c.jpg")])).Success);
        var list = await photos.GetAsync(room);
        Assert.Equal(["a.jpg", "b.jpg", "c.jpg"], list.Select(p => p.FileName));
        Assert.Equal("a.jpg", list.Single(p => p.IsCover).FileName);

        Assert.True((await photos.SetCoverAsync(list[2].Id)).Success);
        list = await photos.GetAsync(room);
        Assert.Equal(["c.jpg", "a.jpg", "b.jpg"], list.Select(p => p.FileName));
        Assert.Single(list, p => p.IsCover);

        Assert.True((await photos.RemoveAsync(list[0].Id)).Success);
        list = await photos.GetAsync(room);
        Assert.Equal("a.jpg", list.Single(p => p.IsCover).FileName);
        Assert.Equal(Jpeg, await photos.GetContentAsync(list[0].Id));
        Assert.Null(await photos.GetContentAsync(999));
    }

    [Fact]
    public async Task Rejects_too_many_oversized_and_non_image_files()
    {
        using var sp = await LoginAsync();
        var photos = sp.GetRequiredService<IRoomPhotoService>();
        int room = sp.GetRequiredService<IDataContext>().Rooms.GetAll()[0].Id;
        Assert.False((await photos.AddAsync(room, [Photo("virus.exe", "MZ"u8.ToArray())])).Success);
        Assert.False((await photos.AddAsync(room, [Photo("to.jpg", [.. Jpeg, .. new byte[5 * 1024 * 1024]])])).Success);
        Assert.False((await photos.AddAsync(room, Enumerable.Range(1, 13).Select(i => Photo($"{i}.jpg")).ToList())).Success);
        Assert.Empty(await photos.GetAsync(room));
        Assert.True((await photos.AddAsync(room, Enumerable.Range(1, 12).Select(i => Photo($"{i}.jpg")).ToList())).Success);
        Assert.False((await photos.AddAsync(room, [Photo("13.jpg")])).Success);
        Assert.Equal(12, (await photos.GetAsync(room)).Count);
    }

    [Fact]
    public async Task Staff_see_photos_in_their_properties_only_and_cannot_change_them()
    {
        using var sp = await LoginAsync();
        var data = sp.GetRequiredService<IDataContext>();
        var photos = sp.GetRequiredService<IRoomPhotoService>();
        var allowed = data.Users.GetAll().First(u => u.Role == UserRole.Staff).AllowedPropertyIds;
        int inside = data.Rooms.GetAll().First(r => allowed.Contains(r.PropertyId)).Id, outside = data.Rooms.GetAll().First(r => !allowed.Contains(r.PropertyId)).Id;
        Assert.True((await photos.AddAsync(inside, [Photo("in.jpg")])).Success);
        Assert.True((await photos.AddAsync(outside, [Photo("out.jpg")])).Success);
        int hidden = (await photos.GetAsync(outside))[0].Id;

        await SwitchAsync(sp, UserRole.Staff);
        var visible = Assert.Single(await photos.GetAsync(inside));
        Assert.Empty(await photos.GetAsync(outside));
        Assert.Null(await photos.GetContentAsync(hidden));
        Assert.False((await photos.AddAsync(inside, [Photo("x.jpg")])).Success);
        Assert.False((await photos.RemoveAsync(visible.Id)).Success);
        Assert.False((await photos.SetCoverAsync(hidden)).Success);
    }

    [Fact]
    public async Task Deleting_a_room_deletes_its_photos()
    {
        using var sp = await LoginAsync();
        var data = sp.GetRequiredService<IDataContext>();
        var rooms = sp.GetRequiredService<IRoomService>();
        var created = await rooms.CreateAsync(new(data.Properties.GetAll()[0].Id, null, "ANH1", null, RoomType.Studio, 20, 2, null, 1, 1, true, null,
            [], [], [], null, null, [], RoomStatus.Available, null));
        Assert.True(created.Success, created.ErrorSummary);
        Assert.True((await sp.GetRequiredService<IRoomPhotoService>().AddAsync(created.Value, [Photo("a.jpg")])).Success);
        Assert.True((await rooms.DeleteAsync(created.Value)).Success);
        Assert.Empty(data.RoomPhotos.GetAll());
    }
}
