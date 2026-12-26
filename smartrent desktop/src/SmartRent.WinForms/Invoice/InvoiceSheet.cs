namespace SmartRent.WinForms;

/// <summary>Nội dung trang hóa đơn. Bản xem trước và hóa đơn đã lập dùng chung nên chủ trọ thấy gì thì khách nhận đúng như vậy.</summary>
internal static class InvoiceSheet
{
    private static readonly SheetView.Column[] FeeColumns =
        [new("Khoản", 44), new("Số lượng", 16, true), new("Đơn giá", 18, true), new("Thành tiền", 22, true, true)];
    private static readonly SheetView.Column[] MeterColumns =
        [new("Loại", 17), new("Số cũ", 14, true), new("Số mới", 14, true), new("Đã dùng", 17, true, true), new("Đơn giá", 16, true), new("Thành tiền", 22, true, true)];

    /// <summary>Hóa đơn chỉ có ba trạng thái để thao tác; trả một phần và quá hạn vẫn là chưa thanh toán.</summary>
    internal static string State(InvoiceDisplayStatus status) => Ui.Text(status switch
    {
        InvoiceDisplayStatus.Paid => "Đã thanh toán", InvoiceDisplayStatus.Cancelled => "Đã hủy",
        InvoiceDisplayStatus.Draft => "Chưa phát hành", _ => "Chưa thanh toán"
    });

    internal static void Preview(SheetView sheet, InvoicePrintHeader issuer, BillingPreview p, DateOnly issue, int dueDays)
    {
        sheet.Clear();
        sheet.Header(issuer.Name, Contact(issuer), Ui.Text("Xem trước"), StatusTone.Info, Ui.Text("HÓA ĐƠN TIỀN PHÒNG"), Ui.Month(p.Period));
        if (!p.CanIssue && p.BlockReason != null) sheet.Note(p.BlockReason, StatusTone.Danger);
        sheet.Facts(("Khách thuê", p.TenantName), ("Phòng", Place(p.RoomCode, p.RoomName)), ("Điện thoại", p.TenantPhone), ("Cơ sở", p.PropertyName),
            ("Ngày lập", issue.ToString("dd/MM/yyyy")), ("Địa chỉ", p.PropertyAddress), ("Hạn thanh toán", issue.AddDays(dueDays).ToString("dd/MM/yyyy")),
            ("Hợp đồng", p.ContractCode ?? Ui.Text("Chưa có hợp đồng")), ("Số ngày tính tiền", $"{p.BilledDays} / {p.DaysInMonth}"));
        Items(sheet, p.Items);
        sheet.Sum("Tổng cộng", Money.Format(p.Total), true);
        Words(sheet, p.Total);
        foreach (var note in p.Notes) sheet.Note(note, StatusTone.Info);
        if (issuer.BankInfo is { Length: > 0 } bank) sheet.Note($"{Ui.Text("Chuyển khoản")}: {bank}");
        sheet.Done();
    }

    internal static void Detail(SheetView sheet, InvoicePrintHeader issuer, InvoiceDetail d)
    {
        var invoice = d.Invoice;
        var row = d.Row;
        sheet.Clear();
        sheet.Header(issuer.Name, Contact(issuer), State(row.Status), Tone(row), $"{Ui.Text("HÓA ĐƠN TIỀN PHÒNG")}\n{row.Code}", Ui.Month(row.Period));
        if (row.Status == InvoiceDisplayStatus.Overdue)
            sheet.Note(Ui.English ? $"Overdue by {d.DaysOverdue} days. Outstanding {Money.Format(row.Outstanding)}." : $"Quá hạn {d.DaysOverdue} ngày, còn phải thu {Money.Format(row.Outstanding)}.", StatusTone.Danger);
        else if (row.Status == InvoiceDisplayStatus.PartiallyPaid)
            sheet.Note(Ui.English ? $"Partly paid: {Money.Format(row.Paid)} received, {Money.Format(row.Outstanding)} left." : $"Đã thu một phần {Money.Format(row.Paid)}, còn phải thu {Money.Format(row.Outstanding)}.", StatusTone.Warning);
        else if (row.Status == InvoiceDisplayStatus.Cancelled)
            sheet.Note($"{Ui.Text("Đã hủy")} {invoice.CancelledAt:HH:mm dd/MM/yyyy}, {invoice.CancelledBy}. {Ui.Text("Lý do")}: {invoice.CancelReason}");
        sheet.Facts(("Khách thuê", row.TenantName), ("Phòng", Place(row.RoomCode, d.RoomName)), ("Điện thoại", d.TenantPhone), ("Cơ sở", row.PropertyName),
            ("Ngày lập", $"{row.IssueDate:dd/MM/yyyy}, {invoice.CreatedBy}"), ("Địa chỉ", d.PropertyAddress), ("Hạn thanh toán", row.DueDate.ToString("dd/MM/yyyy")),
            ("Hợp đồng", d.ContractCode ?? Ui.Text("Chưa có hợp đồng")), ("Loại", invoice.IsSettlement ? Ui.Text("Quyết toán khi trả phòng") : null));
        Items(sheet, invoice.Items);
        if (invoice.Adjustments.Count > 0)
        {
            sheet.Section("Điều chỉnh");
            sheet.Table([new("Nội dung", 48), new("Ngày", 24), new("Số tiền", 28, true, true)],
                invoice.Adjustments.Select(a => new string?[] { $"{a.Description}\n{Ui.Text("Lý do")}: {a.Reason}", $"{a.CreatedAt:dd/MM/yyyy}\n{a.CreatedBy}", Money.Format(a.Amount) }));
            sheet.Sum("Cộng các khoản", Money.Format(invoice.Subtotal));
            sheet.Sum("Điều chỉnh", Money.Format(invoice.AdjustmentTotal));
        }
        sheet.Sum("Tổng cộng", Money.Format(row.Total), true);
        if (row.Status != InvoiceDisplayStatus.Cancelled)
        {
            sheet.Sum("Đã trả", Money.Format(row.Paid), tone: row.Paid > 0 ? StatusTone.Success : StatusTone.Neutral);
            sheet.Sum("Còn phải trả", Money.Format(row.Outstanding), tone: row.Outstanding > 0 ? StatusTone.Danger : StatusTone.Neutral);
        }
        Words(sheet, row.Total);
        if (d.Payments.Count > 0)
        {
            sheet.Section("Các lần thu tiền");
            sheet.Table([new("Mã phiếu", 26), new("Thời gian", 24), new("Hình thức", 26), new("Số tiền", 24, true, true)],
                d.Payments.Select(p => new string?[] { p.Code + (p.Status == PaymentStatus.Voided ? $"\n{Ui.Text("Đã hủy")}" : ""), p.ReceivedAt.ToString("HH:mm dd/MM/yyyy"),
                    $"{Ui.Text(Labels.Of(p.Method))}\n{p.RecordedBy}", Money.Format(p.Amount) }));
        }
        if (!string.IsNullOrWhiteSpace(invoice.Note)) sheet.Note($"{Ui.Text("Ghi chú")}: {invoice.Note}");
        if (row.Outstanding > 0 && issuer.BankInfo is { Length: > 0 } bank) sheet.Note($"{Ui.Text("Chuyển khoản")}: {bank}");
        if (d.Activities.Count > 0)
        {
            sheet.Section("Lịch sử");
            sheet.Table([new("Lúc", 22), new("Người làm", 22), new("Nội dung", 56)], d.Activities.Take(8).Select(a => new string?[]
                { a.At.ToString("HH:mm dd/MM/yyyy"), a.Actor, a.Action + "\n" + a.Description + (string.IsNullOrWhiteSpace(a.Reason) ? "" : $". {Ui.Text("Lý do")}: {a.Reason}") }));
        }
        sheet.Done();
    }

    internal static StatusTone Tone(InvoiceRow row) => row.Status switch
    {
        InvoiceDisplayStatus.Paid => StatusTone.Success, InvoiceDisplayStatus.Cancelled or InvoiceDisplayStatus.Draft => StatusTone.Neutral,
        InvoiceDisplayStatus.Overdue => StatusTone.Danger, _ => StatusTone.Warning
    };

    private static void Items(SheetView sheet, IReadOnlyList<InvoiceItem> items)
    {
        void Fees(string title, IEnumerable<InvoiceItem> source)
        {
            var rows = source.ToArray();
            if (rows.Length == 0) return;
            sheet.Section(title);
            sheet.Table(FeeColumns, rows.Select(i => new string?[] { Under(i.Description, i.Detail, i.PriceSource),
                $"{Money.FormatNumber(i.Quantity)} {i.Unit}".Trim(), Money.Format(i.UnitPrice), Money.Format(i.Amount) }));
        }
        Fees("Tiền phòng", items.Where(i => i.Kind == InvoiceItemKind.Rent));
        var meters = items.Where(i => i.Kind is InvoiceItemKind.Electricity or InvoiceItemKind.Water).ToArray();
        sheet.Section("Điện nước");
        sheet.Table(MeterColumns, meters.Select(i =>
        {
            var read = i.MeterReadings();
            var carried = read is { Carried: > 0 } c ? $"{Ui.Text("gồm")} {c.Carried:N0} {Ui.Text("từ công tơ cũ")}" : null;
            return new string?[] { Under(Ui.Text(i.Kind == InvoiceItemKind.Electricity ? "Điện" : "Nước"), i.PriceSource), read?.Previous.ToString("N0") ?? "—", read?.Current.ToString("N0") ?? "—",
                Under($"{Money.FormatNumber(i.Quantity)} {i.Unit}", carried), Money.Format(i.UnitPrice), Money.Format(i.Amount) };
        }), "Kỳ này chưa có chỉ số điện nước.");
        Fees("Phí dịch vụ và khoản khác", items.Where(i => i.Kind is not (InvoiceItemKind.Rent or InvoiceItemKind.Electricity or InvoiceItemKind.Water)));
    }

    private static void Words(SheetView sheet, decimal total) { if (!Ui.English) sheet.Note($"Bằng chữ: {MoneyWords.Read(total)}."); }
    private static string Under(params string?[] lines) => string.Join('\n', lines.Where(l => !string.IsNullOrWhiteSpace(l)));
    private static string Place(string code, string name) => name == $"Phòng {code}" || name == code ? code : $"{code}, {name}";
    private static string Contact(InvoicePrintHeader issuer) => string.Join('\n', new[] { issuer.Address, string.Join("   ", new[] { issuer.Phone,
        string.IsNullOrWhiteSpace(issuer.TaxCode) ? null : $"MST {issuer.TaxCode}" }.Where(t => !string.IsNullOrWhiteSpace(t))) }.Where(t => !string.IsNullOrWhiteSpace(t)));
}
