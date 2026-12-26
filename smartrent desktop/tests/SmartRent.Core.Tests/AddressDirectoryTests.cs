using System.Net;
using SmartRent.Core.Services;

namespace SmartRent.Core.Tests;

/// <summary>Danh mục tỉnh, phường/xã: bản đi kèm, tách địa chỉ cũ và cập nhật qua API (không gọi mạng thật).</summary>
public class AddressDirectoryTests
{
    private sealed class FakeApi(Func<string, string?> reply) : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request.RequestUri!.ToString());
            return Task.FromResult(reply(request.RequestUri.ToString()) is { } body
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) } : new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        }
    }

    [Fact]
    public void Bundled_list_has_the_two_level_units()
    {
        var directory = new AddressDirectory();
        Assert.Equal(34, directory.Provinces.Count);
        Assert.Equal(3321, directory.WardCount);
        Assert.All(directory.Provinces, p => Assert.NotEmpty(p.Wards));
    }

    [Theory]
    [InlineData("12 Nguyễn Trãi, Phường Bến Thành, TP. Hồ Chí Minh", "12 Nguyễn Trãi", "Phường Bến Thành", "Thành phố Hồ Chí Minh")]
    [InlineData("Số 5, ngõ 10, Ba Đình, Hà Nội", "Số 5, ngõ 10", "Phường Ba Đình", "Thành phố Hà Nội")]
    [InlineData("45 Lê Lợi, Phường 1, Quận 3, TP. Hồ Chí Minh", "45 Lê Lợi, Phường 1, Quận 3", "", "Thành phố Hồ Chí Minh")]
    [InlineData("Thôn 3, tỉnh không có thật", "Thôn 3, tỉnh không có thật", "", "")]
    [InlineData("", "", "", "")]
    [InlineData(null, "", "", "")]
    public void Address_is_split_without_guessing(string? text, string street, string ward, string province) =>
        Assert.Equal(new AddressParts(street, ward, province), new AddressDirectory().Split(text));

    [Fact]
    public void Names_that_differ_only_by_accents_are_not_mixed_up()
    {
        var directory = new AddressDirectory();
        var province = directory.FindProvince("Đồng Tháp");
        Assert.Equal("Xã Tân Thạnh", AddressDirectory.FindWard(province, "Xã Tân Thạnh")?.Name);
        Assert.Equal("Xã Tân Thành", AddressDirectory.FindWard(province, "xã tân thành")?.Name);
        Assert.Null(AddressDirectory.FindWard(province, "xa tan thanh"));
    }

    [Fact]
    public async Task Update_uses_the_backup_api_and_is_kept_for_the_next_start()
    {
        var file = Path.Combine(Path.GetTempPath(), $"smartrent-dia-chi-{Guid.NewGuid():N}.json");
        try
        {
            var body = "[" + string.Join(",", Enumerable.Range(1, 34).Select(p => $$"""{"name":"Tỉnh Số {{p}}","code":{{p}},"wards":[""" +
                string.Join(",", Enumerable.Range(1, 80).Select(w => $$"""{"name":"Xã \n {{p}}-{{w}}","code":{{p * 100 + w}}}""")) + "]}")) + "]";
            var api = new FakeApi(url => url.Contains("open-api") ? body : null);
            var directory = new AddressDirectory(file, api);
            var changed = 0;
            directory.Changed += () => changed++;
            Assert.True((await directory.RefreshAsync()).Success);
            Assert.Equal((2, 1), (api.Requests.Count, changed));
            Assert.Equal("Xã 7-3", AddressDirectory.FindWard(directory.FindProvince("Số 7"), "7-3")?.Name);
            Assert.Equal("Tỉnh Số 1", new AddressDirectory(file).Provinces[0].Name);
        }
        finally { File.Delete(file); }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("[]")]
    [InlineData("<html>bảo trì</html>")]
    public async Task Bad_answers_never_replace_the_current_list(string? body)
    {
        var directory = new AddressDirectory(null, new FakeApi(_ => body));
        Assert.False((await directory.RefreshAsync()).Success);
        Assert.Equal(3321, directory.WardCount);
    }
}
