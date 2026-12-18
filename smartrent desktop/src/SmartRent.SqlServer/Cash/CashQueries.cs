namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    private sealed partial class PageSql
    {
        private void Cash(CashQuery q)
        {
            From = """
                dbo.cash_entries x JOIN dbo.cash_categories k ON k.id=x.category_id
                LEFT JOIN dbo.properties p ON p.id=x.property_id LEFT JOIN dbo.rooms r ON r.id=x.room_id
                """;
            Scope(q.PropertyId);
            if (!q.IncludeVoided) Add("x.is_voided=0");
            Eq("x.direction",q.Direction);
            Eq("x.category_id",q.CategoryId);
            Dates("x.[date]",q.From,q.To);
            Fields("x.code,x.description,k.name,x.counterparty,p.name,r.code,x.reference,x.recorded_by,x.amount,CONVERT(char(10),x.[date],103)");
            Sort(("Amount","x.amount"),("Date","x.[date]"),("Category","k.name"),("CategoryName","k.name"),("Code","x.code"),
                ("RecordedBy","x.recorded_by"),("PropertyName","p.name"),("Direction","x.direction"),("Description","x.description"));
            DefaultSort = "x.[date] DESC";
        }
    }
}
