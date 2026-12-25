namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    private sealed partial class PageSql
    {
        private void Tickets(TicketQuery q)
        {
            From = """
                dbo.tickets x LEFT JOIN dbo.rooms r ON r.id=x.room_id LEFT JOIN dbo.properties p ON p.id=x.property_id
                LEFT JOIN dbo.users u ON u.id=x.assignee_user_id
                CROSS APPLY (SELECT CASE x.priority WHEN 'Urgent' THEN 3 WHEN 'High' THEN 2 WHEN 'Normal' THEN 1 ELSE 0 END AS urgency,
                    CASE WHEN x.status IN ('Resolved','Closed','Cancelled') THEN 1 ELSE 0 END AS closed) s
                """;
            Scope(q.PropertyId);
            Eq("x.priority",q.Priority);
            Eq("x.category",q.Category);
            Eq("x.assignee_user_id",q.AssigneeId);
            Eq("x.room_id",q.RoomId);
            if (q.Filter is "breached" or "unassigned" or "open") Add("s.closed=0");
            if (q.Filter=="breached") Add("x.sla_due_at<" + Param(now));
            if (q.Filter=="unassigned") Add("x.assignee_user_id IS NULL");
            if (q.Filter=="InProgress") Add("x.status IN ('Acknowledged','InProgress')");
            if (q.Filter is "New" or "Resolved" or "Closed" or "Cancelled" or "AwaitingParts") Eq("x.status",q.Filter);
            Fields("x.code,x.title,p.name,r.code,x.reporter_name,u.full_name,x.status,x.priority");
            Sort(("Code","x.code"),("Reported","x.reported_at"),("Sla","x.sla_due_at"),("SlaText","x.sla_due_at"),("Title","x.title"),
                ("Priority","s.urgency"),("Status","x.status"),("RoomCode","r.code"),("PropertyName","p.name"),("AssigneeName","u.full_name"));
            DefaultSort = $"s.closed,CASE WHEN s.closed=0 AND x.sla_due_at<{Param(now)} THEN 0 ELSE 1 END,s.urgency DESC,CASE WHEN s.closed=0 THEN x.sla_due_at END,x.updated_at DESC";
        }
    }
}
