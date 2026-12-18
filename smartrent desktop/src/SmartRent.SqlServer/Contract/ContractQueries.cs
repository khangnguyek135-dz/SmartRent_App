namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    private sealed partial class PageSql
    {
        private void Contracts(ContractQuery q, int warningDays)
        {
            Scope(q.PropertyId,"r.property_id");
            if (q.Filter == "missing")
            {
                From = "dbo.occupancies x" + Location;
                Add("x.status='Active' AND NOT EXISTS (SELECT 1 FROM dbo.contracts c WHERE c.id=x.contract_id AND c.status IN ('Active','Expired'))");
                Fields("r.code,t.full_name,t.phone,p.name");
                DefaultSort = "r.code";
                return;
            }
            string today = Param(DateOnly.FromDateTime(now));
            From = "dbo.contracts x" + Location + $"""
                CROSS APPLY (SELECT TOP 1 end_date,monthly_rent FROM dbo.v_contract_versions
                    WHERE contract_id=x.id ORDER BY version_no DESC) v
                CROSS APPLY (SELECT CASE WHEN x.status<>'Active' THEN x.status WHEN v.end_date<{today} THEN 'Expired'
                    WHEN DATEDIFF(day,{today},v.end_date)<={Param(warningDays)} THEN 'ExpiringSoon' ELSE 'Active' END AS state) s
                """;
            if (q.Filter is not ("all" or "")) Eq("s.state",q.Filter);
            Fields("x.code,t.full_name,t.phone,r.code,p.name,s.state");
            const string start = "(SELECT MIN(start_date) FROM dbo.v_contract_versions WHERE contract_id=x.id)";
            Sort(("Code","x.code"),("Tenant","t.full_name"),("TenantName","t.full_name"),("RoomCode","r.code"),
                ("Start",start),("StartDate",start),("End","v.end_date"),("EndDate","v.end_date"),("Status","s.state"),
                ("Rent","v.monthly_rent"),("MonthlyRent","v.monthly_rent"),("PropertyName","p.name"));
            DefaultSort = """
                CASE WHEN s.state='ExpiringSoon' THEN 1 WHEN s.state='Expired' AND EXISTS
                    (SELECT 1 FROM dbo.occupancies o WHERE o.status='Active' AND o.tenant_id=x.tenant_id AND o.room_id=x.room_id)
                    THEN 2 WHEN s.state='Draft' THEN 3 WHEN s.state='Active' THEN 4 WHEN s.state='Expired' THEN 5 ELSE 6 END,
                v.end_date,r.code
                """;
        }
    }
}
