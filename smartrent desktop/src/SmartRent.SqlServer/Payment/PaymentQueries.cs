namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    private sealed partial class PageSql
    {
        private void Payments(PaymentQuery q)
        {
            From = """
                dbo.payments x JOIN dbo.tenants t ON t.id=x.tenant_id LEFT JOIN dbo.rooms r ON r.id=x.room_id
                LEFT JOIN dbo.properties p ON p.id=x.property_id
                OUTER APPLY (SELECT STRING_AGG(CAST(i.code AS nvarchar(max)),', ') AS codes FROM dbo.v_payment_allocations a
                    JOIN dbo.invoices i ON i.id=a.invoice_id WHERE a.payment_id=x.id) z
                """;
            Scope(q.PropertyId);
            Eq("x.method",q.Method);
            Dates("CAST(x.received_at AS date)",q.From,q.To);
            if (q.Filter is "Completed" or "Voided") Eq("x.status",q.Filter);
            if (q.Filter=="cash") Add("x.status='Completed' AND x.method<>'DepositOffset'");
            if (q.Filter=="offset") Add("x.method='DepositOffset'");
            Fields("x.code,t.full_name,r.code,p.name,x.reference,x.recorded_by,x.amount,x.method,x.status,z.codes");
            Sort(("Amount","x.amount"),("Date","x.received_at"),("ReceivedAt","x.received_at"),("Tenant","t.full_name"),("TenantName","t.full_name"),
                ("Code","x.code"),("RoomCode","r.code"),("RecordedBy","x.recorded_by"),("Method","x.method"),("Status","x.status"),("InvoiceCodes","z.codes"));
            DefaultSort = "x.received_at DESC";
        }
    }
}
