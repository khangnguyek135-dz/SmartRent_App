namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    private sealed partial class PageSql
    {
        private void Invoices(InvoiceQuery q)
        {
            From = "dbo.invoices x JOIN dbo.v_invoice_balances b ON b.id=x.id JOIN dbo.properties p ON p.id=x.property_id " +
                $"CROSS APPLY (SELECT CASE WHEN x.status<>'Issued' THEN x.status WHEN b.outstanding=0 THEN 'Paid' WHEN x.due_date<{Param(DateOnly.FromDateTime(now))} THEN 'Overdue' WHEN b.paid>0 THEN 'PartiallyPaid' ELSE 'Pending' END AS state) s";
            Scope(q.PropertyId);
            Add("x.status<>'Draft'");
            Eq("x.tenant_id",q.TenantId);
            Eq("x.period",q.Period?.FirstDay);
            if (q.Filter == "unpaid") Add("b.outstanding>0");
            else if (q.Filter is not ("all" or "")) Eq("s.state",q.Filter);
            Fields("x.code,b.room_code,b.full_name,p.name,s.state,CONVERT(varchar(7),x.period,120),RIGHT(CONVERT(char(10),x.period,103),7),b.total");
            Sort(("Due","x.due_date"),("DueDate","x.due_date"),("Total","b.total"),("Paid","b.paid"),("Status","s.state"),
                ("Tenant","b.full_name"),("TenantName","b.full_name"),("Outstanding","b.outstanding"),("Period","x.period"),
                ("RoomCode","b.room_code"),("Code","x.code"),("PropertyName","p.name"));
            DefaultSort = "CASE WHEN s.state='Overdue' THEN 0 ELSE 1 END,x.period DESC,x.due_date,b.room_code";
        }
    }
}
