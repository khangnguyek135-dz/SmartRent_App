namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    private sealed partial class PageSql
    {
        private void Rooms(RoomQuery q)
        {
            From = """
                dbo.rooms x JOIN dbo.properties p ON x.property_id=p.id
                LEFT JOIN dbo.floors f ON x.floor_id=f.id
                OUTER APPLY (SELECT TOP 1 t.full_name,t.phone FROM dbo.occupancies o JOIN dbo.tenants t ON o.tenant_id=t.id
                             WHERE o.room_id=x.id AND o.status='Active' ORDER BY o.id) a
                """;
            Scope(q.PropertyId);
            if (q.PropertyId == null) Add("p.status<>'Archived'");
            Eq("x.floor_id", q.FloorId);
            Eq("x.type", q.Type);
            Eq("x.status", q.Status);
            const string reserved = "EXISTS (SELECT 1 FROM dbo.reservations v WHERE v.room_id=x.id AND v.status='Active')";
            if (q.ReservedOnly) Add(reserved);
            if (q.ExcludeReserved) Add("NOT " + reserved);
            Fields("""
                x.code,x.name,p.name,a.full_name,a.phone,x.type,f.name,x.monthly_rent,x.status,
                CASE x.type WHEN 'Boarding' THEN N'Phòng trọ' WHEN 'Single' THEN N'Phòng đơn' WHEN 'Double' THEN N'Phòng đôi'
                    WHEN 'Apartment' THEN N'Căn hộ' ELSE x.type END,
                CASE x.status WHEN 'Available' THEN N'Còn trống' WHEN 'Occupied' THEN N'Đang thuê'
                    WHEN 'Maintenance' THEN N'Bảo trì' ELSE N'Tạm ẩn' END
                """);
            Sort(("Rent","x.monthly_rent"),("MonthlyRent","x.monthly_rent"),("Area","x.area"),("Status","x.status"),
                ("Outstanding",Debt("room_id")),("Tenant","a.full_name"),("TenantName","a.full_name"),("Code","x.code"),
                ("PropertyName","p.name"),("FloorName","f.name"),("Type","x.type"));
            DefaultSort = "p.name, f.level, x.code";
        }
    }
}
