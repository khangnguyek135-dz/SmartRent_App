using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using IContainer = QuestPDF.Infrastructure.IContainer;
using Unit = QuestPDF.Infrastructure.Unit;

namespace SmartRent.WinForms;

/// <summary>
/// Dựng hợp đồng thuê phòng thành PDF khổ A4 để in và ký.
/// Nội dung theo Điều 163 Luật Nhà ở 27/2023/QH15; phần chấm dứt theo Điều 171, 172. Hợp đồng luôn in bằng tiếng Việt.
/// </summary>
internal static class ContractPdf
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    static ContractPdf()
    {
        // Bản Community miễn phí cho cá nhân, trường học và doanh nghiệp nhỏ; không cần khóa, không kết nối mạng.
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = true;
    }

    internal static byte[] Create(ContractDocument contract) => Build(contract).GeneratePdf();

    /// <summary>Ảnh từng trang để xem trên màn hình, đúng như bản in.</summary>
    internal static IReadOnlyList<byte[]> Pages(ContractDocument contract, int dpi = 144) => Build(contract)
        .GenerateImages(new ImageGenerationSettings { ImageFormat = ImageFormat.Png, ImageCompressionQuality = ImageCompressionQuality.High, RasterDpi = dpi }).ToList();

    /// <summary>Tên tệp gợi ý khi tải về, chỉ gồm ký tự dùng được trong tên tệp.</summary>
    internal static string FileName(ContractDocument d)
    {
        var name = $"Hop dong {(d.Code.Length > 0 ? d.Code : "nhap")} - Phong {d.RoomCode} - {d.Tenant.Name}";
        return string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c)) + ".pdf";
    }

    private static string Money(decimal amount) => amount.ToString("N0", Vi) + " đồng";
    private static string Words(decimal amount) => MoneyWords.Read(amount);
    private static string Day(DateOnly? date) => date?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "....../....../..........";
    private static string LongDay(DateOnly? date) => date is { } d ? $"ngày {d:dd} tháng {d:MM} năm {d:yyyy}" : "ngày ...... tháng ...... năm ..........";
    private static string Or(string? value, int dots) => string.IsNullOrWhiteSpace(value) ? new string('.', dots) : value.Trim();
    private static string Number(ContractDocument d) => d.Code.Length > 0 ? d.Code : new string('.', 24);

    private static IDocument Build(ContractDocument d) => Document.Create(file => file.Page(page =>
    {
        page.Size(PageSizes.A4);
        page.MarginTop(1.8f, Unit.Centimetre);
        page.MarginBottom(1.4f, Unit.Centimetre);
        page.MarginLeft(2.5f, Unit.Centimetre);
        page.MarginRight(1.8f, Unit.Centimetre);
        page.DefaultTextStyle(x => x.FontFamily("Times New Roman").FontSize(12.5f).LineHeight(1.18f).FontColor(Colors.Black));
        page.Content().Column(body =>
        {
            body.Spacing(5);
            Heading(body, d);
            Parties(body, d);
            Articles(body, d);
            Signatures(body, d);
            Handover(body, d);
            for (int i = 0; i < d.Annexes.Count; i++) Annex(body, d, d.Annexes[i], i + 2);
        });
        page.Footer().PaddingTop(6).BorderTop(0.5f).BorderColor(Colors.Grey.Medium).PaddingTop(4).DefaultTextStyle(x => x.FontSize(9.5f).FontColor(Colors.Grey.Darken2)).Row(row =>
        {
            row.RelativeItem().Text("Bên A ký nháy: ............    Bên B ký nháy: ............");
            row.AutoItem().Text(t => { t.Span($"Hợp đồng {(d.Code.Length > 0 ? d.Code : "thuê phòng")}  –  Trang "); t.CurrentPageNumber(); t.Span("/"); t.TotalPages(); });
        });
    })).WithMetadata(new DocumentMetadata { Title = $"Hợp đồng thuê phòng {d.RoomCode} {d.Code}".Trim(), Author = d.Landlord.Name, Creator = "SmartRent", Language = "vi-VN" });

    // ----- Khối dựng sẵn -----
    // Phần nằm giữa hai dấu ** được in đậm.
    private static void Rich(IContainer box, string text, bool justify = true) => box.Text(t =>
    {
        if (justify) t.Justify();
        var parts = text.Split("**");
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i].Length == 0) continue;
            var span = t.Span(parts[i]);
            if (i % 2 == 1) span.Bold();
        }
    });

    private static void Article(ColumnDescriptor body, int number, string title, params string[] clauses) => body.Item().PaddingTop(5).Column(part =>
    {
        part.Spacing(3);
        // Tên điều luôn nằm cùng trang với khoản đầu tiên; khoản mở đầu danh sách thì kèm thêm mục a.
        int together = clauses.Length > 1 && clauses[0].EndsWith(':') ? 2 : 1;
        part.Item().ShowEntire().Column(top =>
        {
            top.Spacing(3);
            top.Item().Text($"Điều {number}. {title}").Bold();
            foreach (var clause in clauses.Take(together)) Clause(top, clause);
        });
        foreach (var clause in clauses.Skip(together)) Clause(part, clause);
    });

    // "1. nội dung" và "a) nội dung" được thụt lề, số thứ tự nằm riêng một cột.
    private static void Clause(ColumnDescriptor part, string text)
    {
        int cut = text.IndexOf(' ');
        bool numbered = cut is > 0 and <= 3 && text[cut - 1] is '.' or ')', letter = numbered && text[cut - 1] == ')';
        if (!numbered) { Rich(part.Item(), text); return; }
        part.Item().PaddingLeft(letter ? 20 : 0).Row(row =>
        {
            row.ConstantItem(20).Text(text[..cut]);
            Rich(row.RelativeItem(), text[(cut + 1)..].Trim());
        });
    }

    private static IContainer Cell(IContainer box) => box.Border(0.6f).BorderColor(Colors.Grey.Darken1).PaddingVertical(3).PaddingHorizontal(6);

    private static void Grid(IContainer box, float[] weights, string[] titles, IEnumerable<string[]> rows, params int[] right) => box.Table(table =>
    {
        table.ColumnsDefinition(columns => { foreach (var weight in weights) columns.RelativeColumn(weight); });
        table.Header(header => { foreach (var title in titles) header.Cell().Background(Colors.Grey.Lighten3).Element(Cell).AlignCenter().Text(title).Bold().FontSize(11.5f); });
        foreach (var row in rows)
            for (int i = 0; i < row.Length; i++)
            {
                var cell = table.Cell().Element(Cell);
                (right.Contains(i) ? cell.AlignRight() : cell).Text(row[i]).FontSize(11.5f);
            }
    });

    private static void Sign(ColumnDescriptor body, ContractDocument d) => body.Item().PaddingTop(14).ShowEntire().Row(row =>
    {
        void Side(string title, string name) => row.RelativeItem().Column(side =>
        {
            side.Item().AlignCenter().Text(title).Bold();
            side.Item().AlignCenter().Text("(Ký và ghi rõ họ tên)").Italic().FontSize(11);
            side.Item().Height(78);
            side.Item().AlignCenter().Text(Or(name, 34)).Bold();
        });
        Side("BÊN CHO THUÊ (BÊN A)", d.Landlord.Name);
        Side("BÊN THUÊ (BÊN B)", d.Tenant.Name);
    });

    // ----- Phần đầu và hai bên -----
    private static void Heading(ColumnDescriptor body, ContractDocument d)
    {
        body.Item().AlignCenter().Text("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM").Bold();
        body.Item().AlignCenter().Text("Độc lập – Tự do – Hạnh phúc").Bold();
        body.Item().AlignCenter().Width(150).LineHorizontal(0.8f);
        body.Item().PaddingTop(12).AlignCenter().Text("HỢP ĐỒNG THUÊ PHÒNG TRỌ").Bold().FontSize(16);
        body.Item().PaddingBottom(6).AlignCenter().Text($"Số: {Number(d)}").Italic();
        foreach (var line in new[]
        {
            "Căn cứ Bộ luật Dân sự số 91/2015/QH13 ngày 24 tháng 11 năm 2015;",
            "Căn cứ Luật Nhà ở số 27/2023/QH15 ngày 27 tháng 11 năm 2023;",
            "Căn cứ Luật Cư trú số 68/2020/QH14 ngày 13 tháng 11 năm 2020;",
            "Theo nhu cầu và thỏa thuận của hai bên."
        }) body.Item().PaddingLeft(20).Text("– " + line).Italic();
        Rich(body.Item().PaddingTop(4), $"Hôm nay, {LongDay(d.SignedOn)}, tại {d.Address}, hai bên gồm có:");
    }

    private static void Parties(ColumnDescriptor body, ContractDocument d)
    {
        void Person(string title, ContractPerson p, params (string Label, string? Value)[] more)
        {
            var block = body.Item().PaddingTop(4).ShowEntire();
            block.Column(part =>
            {
                part.Spacing(4);
                part.Item().Text(title).Bold();
                part.Item().PaddingLeft(20).Table(table =>
                {
                    table.ColumnsDefinition(columns => { columns.ConstantColumn(118); columns.RelativeColumn(); });
                    void Line(string label, string value, bool bold = false)
                    {
                        table.Cell().PaddingVertical(1.5f).Text(label);
                        var text = table.Cell().PaddingVertical(1.5f).Text(": " + value);
                        if (bold) text.Bold();
                    }
                    Line("Họ và tên", Or(p.Name, 70), true);
                    Line("Ngày sinh", Day(p.Born));
                    Line($"Số {p.IdLabel}", Or(p.IdNumber, 40));
                    Line("Ngày cấp, nơi cấp", $"{Day(p.IdIssuedOn)}, {Or(p.IdIssuedPlace, 46)}");
                    Line("Địa chỉ", Or(p.Address, 90));
                    Line("Điện thoại", Or(p.Phone, 40));
                    if (!string.IsNullOrWhiteSpace(p.Email)) Line("Email", p.Email);
                    foreach (var (label, value) in more) if (!string.IsNullOrWhiteSpace(value)) Line(label, value);
                });
            });
        }

        Person("BÊN CHO THUÊ (sau đây gọi là Bên A)", d.Landlord, ("Đơn vị", d.LandlordUnit), ("Mã số thuế", d.LandlordTaxCode));
        Person("BÊN THUÊ (sau đây gọi là Bên B)", d.Tenant);
        if (d.CoResidents.Count > 0)
        {
            body.Item().PaddingLeft(20).Text("Người ở cùng Bên B:");
            Grid(body.Item().PaddingLeft(20), [0.7f, 3, 2, 2.4f, 2], ["STT", "Họ và tên", "Quan hệ", "Số giấy tờ", "Điện thoại"],
                d.CoResidents.Select((p, i) => new[] { $"{i + 1}", p.FullName, p.Relationship, p.IdNumber ?? "", p.Phone ?? "" }));
        }
        body.Item().PaddingTop(4).Text("Hai bên thống nhất ký hợp đồng với các điều khoản sau:");
    }

    // ----- Các điều khoản -----
    private static void Articles(ColumnDescriptor body, ContractDocument d)
    {
        var t = d.Terms;
        var room = string.Join(", ", new[]
        {
            $"phòng số **{d.RoomCode}**", d.FloorName, $"loại {d.RoomType.ToLower(Vi)}", d.Area > 0 ? $"diện tích {d.Area.ToString("0.##", Vi)} m²" : null, $"tối đa {d.Capacity} người ở"
        }.OfType<string>());
        Article(body, 1, "Phòng cho thuê và mục đích thuê",
            $"1. Bên A cho Bên B thuê {room}, tại {d.PropertyName}, địa chỉ: {d.Address}.",
            (d.Amenities.Count > 0 ? $"2. Trang bị sẵn của phòng: {string.Join(", ", d.Amenities.Select(a => a.Skip(1).Any(char.IsUpper) ? a : a.ToLower(Vi)))}. " : "2. ") + "Tình trạng phòng và tài sản bàn giao kèm theo ghi tại Phụ lục 01.",
            "3. Mục đích thuê: để ở. Bên B không dùng phòng vào mục đích khác.");

        Article(body, 2, "Thời hạn thuê và giao nhận phòng",
            $"1. Thời hạn thuê là **{t.DurationMonths} tháng**, từ ngày **{Day(t.StartDate)}** đến hết ngày **{Day(t.EndDate)}**.",
            $"2. Bên A giao phòng cho Bên B vào ngày {Day(t.StartDate)}. Khi giao nhận, hai bên cùng kiểm tra và ký biên bản tại Phụ lục 01.",
            "3. Nếu muốn thuê tiếp, Bên B báo cho Bên A trước ngày hết hạn ít nhất 30 ngày. Việc gia hạn được lập thành phụ lục hợp đồng.");

        Article(body, 3, "Giá thuê",
            $"1. Giá thuê phòng là **{Money(t.MonthlyRent)}/tháng** (bằng chữ: {Words(t.MonthlyRent)} một tháng). Giá này chưa gồm tiền điện, tiền nước và các khoản phí tại Điều 4.",
            "2. Giá thuê được giữ nguyên trong thời hạn tại Điều 2. Bên nào muốn điều chỉnh thì báo cho bên kia trước ít nhất 30 ngày; giá mới chỉ áp dụng khi hai bên đồng ý và ký phụ lục hợp đồng.");

        body.Item().PaddingTop(5).ShowEntire().Column(part =>
        {
            part.Spacing(4);
            part.Item().Text("Điều 4. Tiền điện, tiền nước và phí dịch vụ").Bold();
            Clause(part, "1. Ngoài tiền thuê phòng, Bên B trả các khoản sau:");
            Grid(part.Item().PaddingLeft(20), [2.4f, 2.6f, 3.6f], ["Khoản thu", "Mức thu", "Cách tính"],
                new[]
                {
                    new[] { "Tiền điện", Money(d.ElectricityPrice) + "/kWh", "Theo chỉ số công tơ điện của phòng" },
                    ["Tiền nước", Money(d.WaterPrice) + "/m³", "Theo chỉ số đồng hồ nước của phòng"]
                }.Concat(d.Fees.Select(f => new[] { f.Name, $"{Money(f.Amount)}/{f.Unit}", f.Unit == "tháng" ? "Thu cố định hằng tháng" : f.Unit.Contains("một lần") || f.Unit == "lần" ? "Thu một lần" : "Theo số lượng thực tế" })), 1);
        });
        foreach (var clause in new[]
        {
            t.FixUtilityPrices ? "2. Đơn giá điện, nước nêu trên được giữ cố định trong thời hạn hợp đồng." : "2. Khi thay đổi đơn giá điện, nước hoặc phí dịch vụ, Bên A báo cho Bên B trước ít nhất 30 ngày.",
            "3. Giá điện Bên B phải trả không cao hơn giá bán lẻ điện sinh hoạt theo quy định của pháp luật tại từng thời điểm. Nếu đơn giá điện nêu trên cao hơn mức đó thì áp dụng mức pháp luật quy định.",
            "4. Bên A ghi chỉ số điện, nước hằng tháng. Bên B có quyền cùng kiểm tra và đối chiếu chỉ số."
        }) Clause(body, clause);

        if (t.Deposit > 0)
            Article(body, 5, "Tiền đặt cọc",
                $"1. Bên B đặt cọc cho Bên A **{Money(t.Deposit)}** (bằng chữ: {Words(t.Deposit)}) để bảo đảm thực hiện hợp đồng. Bên A xác nhận số tiền đã nhận bằng phiếu thu.",
                "2. Khi hợp đồng chấm dứt và Bên B đã giao lại phòng, Bên A trả lại tiền cọc trong vòng 07 ngày, sau khi trừ các khoản Bên B còn nợ và chi phí sửa chữa hư hỏng do Bên B gây ra (nếu có).",
                "3. Bên B đơn phương chấm dứt hợp đồng trái với Điều 9 thì tiền cọc thuộc về Bên A. Bên A đơn phương chấm dứt hợp đồng trái với Điều 9 thì trả lại tiền cọc và trả thêm cho Bên B một khoản tiền bằng số tiền cọc.",
                "4. Bên B không tự trừ tiền cọc vào tiền thuê hằng tháng nếu Bên A chưa đồng ý.");
        else Article(body, 5, "Tiền đặt cọc", "Hai bên thỏa thuận không đặt cọc.");

        Article(body, 6, "Thời hạn và phương thức thanh toán",
            $"1. Bên B thanh toán tiền thuê phòng và các khoản tại Điều 4 mỗi tháng một lần, vào **ngày {t.PaymentDay}** hằng tháng, theo hóa đơn Bên A lập.",
            "2. Hình thức thanh toán: tiền mặt hoặc chuyển khoản" + (d.LandlordBank is { } bank ? $" vào {bank}" : "") + ". Bên A lập phiếu thu cho mỗi lần nhận tiền.",
            "3. Bên B chậm thanh toán thì phải trả thêm tiền lãi trên số tiền chậm trả theo Điều 357 Bộ luật Dân sự.");

        Article(body, 7, "Quyền và nghĩa vụ của Bên A",
            "1. Bên A có quyền:",
            "a) Yêu cầu Bên B trả đủ tiền đúng hạn;",
            "b) Yêu cầu Bên B dùng phòng đúng mục đích, sửa chữa hoặc bồi thường phần hư hỏng do Bên B gây ra;",
            "c) Nhận lại phòng và tài sản khi hợp đồng chấm dứt.",
            "2. Bên A có nghĩa vụ:",
            "a) Giao phòng và tài sản đúng thời điểm, đúng tình trạng ghi tại Phụ lục 01;",
            "b) Bảo đảm Bên B được sử dụng phòng ổn định trong thời hạn thuê; không vào phòng khi Bên B chưa đồng ý, trừ trường hợp khẩn cấp như cháy, nổ, chập điện, vỡ ống nước;",
            "c) Bảo trì, sửa chữa kịp thời những hư hỏng không do lỗi của Bên B;",
            "d) Bảo đảm điều kiện an ninh, vệ sinh, phòng cháy và chữa cháy của nhà trọ;",
            "đ) Cung cấp giấy tờ, phối hợp để Bên B và người ở cùng đăng ký tạm trú theo Luật Cư trú;",
            "e) Kê khai, nộp thuế và thực hiện các nghĩa vụ khác đối với việc cho thuê phòng theo quy định của pháp luật.");

        Article(body, 8, "Quyền và nghĩa vụ của Bên B",
            "1. Bên B có quyền:",
            "a) Nhận phòng và tài sản đúng thời điểm, đúng tình trạng ghi tại Phụ lục 01;",
            "b) Yêu cầu Bên A sửa chữa kịp thời những hư hỏng không do lỗi của mình;",
            "c) Được thuê tiếp theo hợp đồng này đến hết thời hạn khi Bên A chuyển quyền sở hữu nhà cho người khác.",
            "2. Bên B có nghĩa vụ:",
            "a) Trả đủ tiền thuê và các khoản tại Điều 4 đúng hạn;",
            "b) Dùng phòng đúng mục đích, giữ gìn phòng và tài sản, sửa chữa hoặc bồi thường phần hư hỏng do mình gây ra;",
            "c) Không sửa chữa, cải tạo, cơi nới phòng khi Bên A chưa đồng ý bằng văn bản;",
            "d) Không cho thuê lại, cho mượn hoặc chuyển hợp đồng cho người khác khi Bên A chưa đồng ý;",
            "đ) Cung cấp giấy tờ của mình và người ở cùng để đăng ký tạm trú; báo trước cho Bên A khi thêm người ở;",
            "e) Chấp hành quy định về phòng cháy và chữa cháy, an ninh trật tự, vệ sinh; không tàng trữ chất cấm, chất dễ cháy, nổ;",
            "g) Giao lại phòng và tài sản khi hợp đồng chấm dứt, đúng tình trạng lúc nhận, trừ hao mòn tự nhiên.");

        Article(body, 9, "Chấm dứt hợp đồng",
            "1. Hợp đồng chấm dứt khi:",
            "a) Hết thời hạn thuê mà hai bên không gia hạn;",
            "b) Hai bên thỏa thuận chấm dứt trước thời hạn;",
            "c) Phòng không còn; hoặc nhà hư hỏng nặng, có nguy cơ sập đổ; hoặc nhà thuộc khu vực có quyết định thu hồi đất, giải tỏa, phá dỡ. Bên A báo cho Bên B bằng văn bản trước ít nhất 30 ngày, trừ khi hai bên có thỏa thuận khác;",
            "d) Bên B chết hoặc được Tòa án tuyên bố mất tích mà không có người đang cùng ở;",
            "đ) Một bên đơn phương chấm dứt theo khoản 2 hoặc khoản 3 Điều này.",
            "2. Bên A được đơn phương chấm dứt hợp đồng khi Bên B:",
            "a) Không trả đủ tiền thuê từ 03 tháng trở lên mà không có lý do chính đáng;",
            "b) Dùng phòng không đúng mục đích;",
            "c) Tự ý đục phá, cơi nới, cải tạo hoặc phá dỡ phòng;",
            "d) Cho thuê lại, cho mượn hoặc chuyển đổi phòng khi Bên A chưa đồng ý;",
            "đ) Làm mất trật tự, vệ sinh, ảnh hưởng nghiêm trọng đến sinh hoạt của người xung quanh, đã bị lập biên bản đến lần thứ ba mà không khắc phục.",
            "3. Bên B được đơn phương chấm dứt hợp đồng khi:",
            "a) Bên A không sửa chữa phòng khi phòng hư hỏng nặng;",
            "b) Bên A tăng giá thuê bất hợp lý hoặc tăng giá mà không báo trước theo Điều 3;",
            "c) Quyền sử dụng phòng của Bên B bị hạn chế do lợi ích của người thứ ba.",
            "4. Bên đơn phương chấm dứt phải báo cho bên kia bằng văn bản trước ít nhất 30 ngày. Vi phạm khoản này mà gây thiệt hại thì phải bồi thường.",
            "5. Khi hợp đồng chấm dứt, hai bên chốt chỉ số điện, nước, thanh toán các khoản còn lại, kiểm tra tài sản, giao lại phòng và hoàn trả tiền cọc theo Điều 5.");

        Article(body, 10, "Cam kết của hai bên",
            "1. Bên A cam kết có quyền cho thuê phòng này hợp pháp; phòng không có tranh chấp và không bị kê biên để thi hành án.",
            "2. Bên B đã xem phòng, biết rõ tình trạng phòng và đồng ý thuê.",
            "3. Thông tin về nhân thân của mỗi bên trong hợp đồng là đúng sự thật.",
            "4. Hai bên tự nguyện ký và thực hiện đúng hợp đồng. Bên nào vi phạm mà gây thiệt hại thì phải bồi thường.");

        var other = d.OtherTerms.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
        if (!string.IsNullOrWhiteSpace(t.Note)) other.Add("Ghi chú: " + t.Note.Trim());
        // Dấu ** do người dùng gõ là chữ thường, không phải lệnh in đậm.
        Article(body, 11, "Nội quy và thỏa thuận khác", other.Count == 0 ? ["Không có."] : other.Select(o => o.Replace("**", "*")).ToArray());

        Article(body, 12, "Hiệu lực và giải quyết tranh chấp",
            d.SignedOn is { } signed ? $"1. Hợp đồng có hiệu lực từ ngày ký, {LongDay(signed)}." : "1. Hợp đồng có hiệu lực từ ngày hai bên ký.",
            "2. Mọi sửa đổi, bổ sung phải được lập thành phụ lục có chữ ký của hai bên.",
            "3. Khi có tranh chấp, hai bên thương lượng, hòa giải. Nếu không thành, mỗi bên có quyền yêu cầu Tòa án nhân dân có thẩm quyền giải quyết.",
            "4. Phụ lục là một phần của hợp đồng. Hợp đồng được lập thành 02 bản có giá trị như nhau, mỗi bên giữ 01 bản.");
    }

    private static void Signatures(ColumnDescriptor body, ContractDocument d) => Sign(body, d);

    // ----- Phụ lục -----
    private static void AnnexTitle(ColumnDescriptor body, ContractDocument d, int number, string title)
    {
        body.Item().PageBreak();
        body.Item().AlignCenter().Text($"PHỤ LỤC {number:00}").Bold().FontSize(14);
        body.Item().AlignCenter().Text(title.ToUpper(Vi)).Bold().FontSize(14);
        body.Item().PaddingBottom(8).AlignCenter().Text($"(Kèm theo hợp đồng thuê phòng số {Number(d)}, phòng {d.RoomCode})").Italic();
    }

    private static void Handover(ColumnDescriptor body, ContractDocument d)
    {
        AnnexTitle(body, d, 1, "Biên bản bàn giao phòng");
        Rich(body.Item(), $"Ngày bàn giao: {Day(d.Terms.StartDate)}. Hai bên đã cùng kiểm tra và thống nhất tình trạng phòng {d.RoomCode} như sau:");
        body.Item().PaddingTop(4).Text("1. Chỉ số công tơ khi bàn giao").Bold();
        Grid(body.Item().PaddingLeft(20), [3, 3, 3], ["Công tơ", "Chỉ số", "Đơn vị"],
        [
            ["Điện", d.ElectricityReading?.ToString("N0", Vi) ?? "", "kWh"],
            ["Nước", d.WaterReading?.ToString("N0", Vi) ?? "", "m³"]
        ], 1);
        body.Item().PaddingTop(4).Text("2. Tài sản trong phòng").Bold();
        // Chừa vài dòng trống để ghi thêm bằng tay.
        var rows = d.Assets.Select((a, i) => new[] { $"{i + 1}", a.Name, a.Condition, a.Note ?? "" }).ToList();
        for (int i = 0; i < (rows.Count == 0 ? 5 : 2); i++) rows.Add([" ", "", "", ""]);
        Grid(body.Item().PaddingLeft(20), [0.8f, 3.4f, 2, 3], ["STT", "Tên tài sản", "Tình trạng", "Ghi chú"], rows);
        body.Item().PaddingTop(4).Text("3. Nội dung khác").Bold();
        body.Item().PaddingLeft(20).Text("Số chìa khóa, thẻ ra vào đã giao: " + new string('.', 60));
        body.Item().PaddingLeft(20).Text("Tình trạng tường, trần, cửa: " + new string('.', 70));
        Sign(body, d);
    }

    private static void Annex(ColumnDescriptor body, ContractDocument d, ContractVersion v, int number)
    {
        var before = number == 2 ? d.Terms : d.Annexes[number - 3];
        AnnexTitle(body, d, number, v.Kind switch
        {
            ContractVersionKind.Renewal => "Gia hạn hợp đồng", ContractVersionKind.PriceAdjustment => "Điều chỉnh giá thuê", _ => "Sửa đổi, bổ sung hợp đồng"
        });
        Rich(body.Item(), $"Bên A: **{Or(d.Landlord.Name, 40)}**. Bên B: **{Or(d.Tenant.Name, 40)}**.");
        Rich(body.Item(), $"Lập {LongDay(DateOnly.FromDateTime(v.CreatedAt))}. Hai bên thống nhất các nội dung sau, áp dụng từ ngày **{Day(v.EffectiveFrom)}**:");
        var changes = new List<string>();
        if (v.Kind == ContractVersionKind.Renewal) changes.Add($"Gia hạn thời hạn thuê thêm {v.DurationMonths} tháng, đến hết ngày **{Day(v.EndDate)}**.");
        if (v.MonthlyRent != before.MonthlyRent) changes.Add($"Giá thuê phòng: từ {Money(before.MonthlyRent)}/tháng thành **{Money(v.MonthlyRent)}/tháng** (bằng chữ: {Words(v.MonthlyRent)} một tháng).");
        else if (v.Kind == ContractVersionKind.Renewal) changes.Add($"Giá thuê phòng giữ nguyên {Money(v.MonthlyRent)}/tháng.");
        if (v.ServiceFee != before.ServiceFee) changes.Add($"Phí dịch vụ: từ {Money(before.ServiceFee)}/tháng thành **{Money(v.ServiceFee)}/tháng**.");
        if (v.FixUtilityPrices && (!before.FixUtilityPrices || v.ElectricityPrice != before.ElectricityPrice || v.WaterPrice != before.WaterPrice))
            changes.Add($"Đơn giá cố định: điện {Money(v.ElectricityPrice)}/kWh, nước {Money(v.WaterPrice)}/m³. Giá điện không cao hơn mức pháp luật quy định tại từng thời điểm.");
        else if (!v.FixUtilityPrices && before.FixUtilityPrices) changes.Add("Đơn giá điện, nước chuyển sang theo bảng giá của nhà trọ.");
        if (v.PaymentDay != before.PaymentDay) changes.Add($"Ngày thanh toán: ngày {v.PaymentDay} hằng tháng.");
        if (!string.IsNullOrWhiteSpace(v.Note)) changes.Add("Nội dung khác: " + v.Note.Replace("**", "*").Trim());
        for (int i = 0; i < changes.Count; i++) Clause(body, $"{i + 1}. {changes[i]}");
        Rich(body.Item(), "Các điều khoản khác của hợp đồng giữ nguyên. Phụ lục được lập thành 02 bản có giá trị như nhau, mỗi bên giữ 01 bản.");
        Sign(body, d);
    }
}
