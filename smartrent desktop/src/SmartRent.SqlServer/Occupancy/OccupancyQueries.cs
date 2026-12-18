namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    private sealed partial class PageSql
    {
        private void Occupancies(OccupancyQuery q)
        {
            From = "dbo.occupancies x" + Location + " LEFT JOIN dbo.contracts c ON c.id=x.contract_id";
            Scope(q.PropertyId,"r.property_id");
            Eq("x.status",q.Status);
            if (q.MissingContract) Add("x.status='Active' AND (c.id IS NULL OR c.status NOT IN ('Active','Expired'))");
            Fields("t.full_name,t.phone,r.code,p.name,c.code,x.status");
            Sort(("CheckIn","x.check_in_date"),("CheckInDate","x.check_in_date"),("CheckOut","x.check_out_date"),
                ("CheckOutDate","x.check_out_date"),("Room","r.code"),("RoomCode","r.code"),("TenantName","t.full_name"),
                ("TenantPhone","t.phone"),("Status","x.status"),("ContractCode","c.code"),("PropertyName","p.name"),
                ("Outstanding",Debt("occupancy_id")));
            DefaultSort = "x.status,COALESCE(x.check_out_date,x.check_in_date) DESC";
        }
    }
}
