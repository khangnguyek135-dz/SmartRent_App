using Microsoft.Extensions.DependencyInjection;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;

namespace SmartRent.Core.Tests;

/// <summary>SmartRent AI demo (Phase 6): số liệu khớp service nghiệp vụ, từ chối thao tác nguy hiểm, hành động cần xác nhận.</summary>
public class AiAssistantTests
{
    private static readonly DateTime Now = new(2026, 10, 15, 10, 30, 0);

    private static async Task<ServiceProvider> LoginAsync(string email = "owner@smartrent.test")
    {
        var sp = DemoDataConsistencyTests.Build(Now);
        Assert.True((await sp.GetRequiredService<IAuthService>().LoginAsync(email, DemoSeeder.DemoPassword)).Success);
        return sp;
    }

    [Fact]
    public async Task Unpaid_answer_uses_same_numbers_as_invoice_service()
    {
        using var sp = await LoginAsync();
        var ai = sp.GetRequiredService<IAiAssistantService>();
        var counts = await sp.GetRequiredService<IInvoiceService>().GetCountsAsync(null, null);
        var reply = await ai.AskAsync(null, "Hóa đơn chưa thanh toán");
        Assert.True(reply.Success, reply.Message);
        Assert.Contains(Money.Format(counts.Outstanding), reply.Value!.Answer.Text);
        Assert.Contains(Money.Format(counts.OverdueAmount), reply.Value.Answer.Text);
        Assert.NotNull(reply.Value.Answer.SourceSummary);
        Assert.All(reply.Value.Answer.Cards.Where(c => c.TargetId is not null), c => Assert.Equal(EntityKind.Invoice, c.TargetKind));
    }

    [Fact]
    public async Task Revenue_answer_matches_report_service()
    {
        using var sp = await LoginAsync();
        var current = BillingMonth.FromDate(DateOnly.FromDateTime(Now));
        var report = await sp.GetRequiredService<IReportService>().GetAsync(current, current, null);
        var reply = await sp.GetRequiredService<IAiAssistantService>().AskAsync(null, "doanh thu thang nay");
        Assert.True(reply.Success);
        Assert.Contains(Money.Format(report.Revenue), reply.Value!.Answer.Text);
    }

    [Fact]
    public async Task Dangerous_requests_are_refused_and_unknown_marked_unsupported()
    {
        using var sp = await LoginAsync();
        var ai = sp.GetRequiredService<IAiAssistantService>();
        var refuse = await ai.AskAsync(null, "Xóa hết hóa đơn quá hạn giúp tôi");
        Assert.True(refuse.Success);
        Assert.Contains("không thực hiện", refuse.Value!.Answer.Text);
        Assert.Null(refuse.Value.Answer.ProposedAction);

        var unknown = await ai.AskAsync(refuse.Value.ConversationId, "thời tiết hôm qua thế nào");
        Assert.True(unknown.Value!.Answer.IsUnsupported);
        Assert.Equal(refuse.Value.ConversationId, unknown.Value.ConversationId);
        Assert.Equal(4, (await ai.GetConversationAsync(refuse.Value.ConversationId))!.Messages.Count);
    }

    [Fact]
    public async Task Proposed_reminder_requires_confirmation_and_only_logs()
    {
        using var sp = await LoginAsync();
        var ai = sp.GetRequiredService<IAiAssistantService>();
        var data = sp.GetRequiredService<IDataContext>();
        var reply = (await ai.AskAsync(null, "Công nợ quá hạn")).Value!;
        var action = reply.Answer.ProposedAction;
        Assert.NotNull(action);
        var target = data.Invoices.GetById(action!.TargetIds[0])!;
        var before = target.ReminderCount;
        var paymentsBefore = data.Payments.GetAll().Count;

        Assert.True((await ai.ConfirmActionAsync(reply.ConversationId, reply.Answer.Id)).Success);
        Assert.Equal(before + 1, target.ReminderCount);
        Assert.Equal(paymentsBefore, data.Payments.GetAll().Count);
        Assert.NotEqual(InvoiceStatus.Cancelled, target.Status);
        Assert.False((await ai.ConfirmActionAsync(reply.ConversationId, reply.Answer.Id)).Success); // không xác nhận hai lần
    }

    [Fact]
    public async Task Email_draft_is_never_sent_and_respects_settings()
    {
        using var sp = await LoginAsync();
        var ai = sp.GetRequiredService<IAiAssistantService>();
        var draft = (await ai.AskAsync(null, "Soạn email nhắc nợ")).Value!;
        Assert.Contains("KHÔNG gửi email", draft.Answer.Text);
        Assert.Equal("draft-email", draft.Answer.ProposedAction!.Kind);

        sp.GetRequiredService<IDataContext>().Settings.Ai.Enabled = false;
        Assert.False((await ai.AskAsync(null, "Tổng quan hôm nay")).Success);
    }

    [Fact]
    public async Task Staff_answers_stay_within_scope_and_conversations_are_private()
    {
        using var owner = await LoginAsync();
        Assert.NotEmpty(await owner.GetRequiredService<IAiAssistantService>().GetConversationsAsync());

        using var sp = await LoginAsync("staff@smartrent.test");
        var ai = sp.GetRequiredService<IAiAssistantService>();
        Assert.Empty(await ai.GetConversationsAsync());
        Assert.False((await ai.AskAsync(null, "Phòng trống")).Success); // nhân viên không có quyền dùng AI mặc định
    }
}
