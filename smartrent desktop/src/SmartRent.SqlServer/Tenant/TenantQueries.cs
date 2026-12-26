namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    public IReadOnlyList<TenantOption> TenantOptions(int[] scope, bool fullScope)
    {
        var query = from t in Rows<Tenant>()
                    where !t.IsArchived
                    from last in (from o in Database.Set<Occupancy>()
                                  join r in Database.Set<Room>() on o.RoomId equals r.Id
                                  where o.TenantId == t.Id
                                  orderby o.CheckInDate descending, o.Id descending
                                  select new { r.PropertyId, r.Code, o.Status, o.RoomId }).Take(1).DefaultIfEmpty()
                    where last.Code == null ? fullScope || Database.Set<Contract>().Any(c => c.TenantId == t.Id && scope.Contains(c.PropertyId))
                        : scope.Contains(last.PropertyId)
                    orderby last.Status == OccupancyStatus.Active, t.FullName
                    select new TenantOption(t.Id, t.Code, t.FullName, t.Phone, t.Verification,
                        last.Code == null || last.Status != OccupancyStatus.Active, last.Status == OccupancyStatus.Active ? "Đang ở phòng " + last.Code : null,
                        last.Status == OccupancyStatus.Active ? (int?)last.RoomId : null);
        return query.ToList();
    }

    private sealed partial class PageSql
    {
        private void Tenants(TenantQuery q)
        {
            From = """
                dbo.tenants x
                OUTER APPLY (SELECT TOP 1 o.status,o.contract_id,r.property_id,r.code FROM dbo.occupancies o
                   JOIN dbo.rooms r ON o.room_id=r.id WHERE o.tenant_id=x.id ORDER BY o.check_in_date DESC,o.id DESC) a
                OUTER APPLY (SELECT TOP 1 c.property_id FROM dbo.contracts c WHERE c.tenant_id=x.id AND c.status='Draft' ORDER BY c.id) d
                LEFT JOIN dbo.properties p ON p.id=COALESCE(a.property_id,d.property_id)
                CROSS APPLY (SELECT CASE WHEN x.is_archived=1 THEN 'Archived' WHEN a.status='Active' THEN 'Staying'
                    WHEN a.status IS NULL THEN 'NeverAssigned' ELSE 'MovedOut' END AS residency) s
                """;
            Scope(q.PropertyId, "p.id");
            Eq("s.residency",q.Residency);
            Eq("x.verification",q.Verification);
            if (q.NeedsVerification) Add("x.verification<>'Verified' AND x.is_archived=0");
            if (q.DebtOnly) Add(Debt("tenant_id") + ">0");
            Fields("x.full_name,x.code,x.phone,x.email,a.code,p.name,x.verification,s.residency");
            const string last = "RIGHT(RTRIM(x.full_name),CHARINDEX(' ',REVERSE(RTRIM(x.full_name))+' ')-1)";
            Sort(("Room","a.code"),("RoomCode","a.code"),("Name",last),("FullName","x.full_name"),("Created","x.created_at"),
                ("Code","x.code"),("Phone","x.phone"),("PropertyName","p.name"),("Verification","x.verification"),
                ("Residency","s.residency"),("Outstanding",Debt("tenant_id")),
                ("ContractEnd","(SELECT MAX(end_date) FROM dbo.v_contract_versions WHERE contract_id=a.contract_id)"));
            DefaultSort = "CASE s.residency WHEN 'NeverAssigned' THEN 0 WHEN 'Staying' THEN 1 WHEN 'MovedOut' THEN 2 ELSE 3 END," + last;
        }
    }
}
