namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    private sealed partial class PageSql
    {
        private void Audit(AuditQuery q)
        {
            From = "dbo.audit_entries x";
            Scope(null);
            Eq("x.entity_kind",q.Kind);
            if (!string.IsNullOrWhiteSpace(q.Actor)) Eq("x.actor",q.Actor);
            Dates("CAST(x.[at] AS date)",q.From,q.To);
            Fields("x.action,x.entity_label,x.description,x.actor,x.reason");
            Sort(("At","x.[at]"),("Actor","x.actor"),("Action","x.action"),("EntityLabel","x.entity_label"),("Description","x.description"));
            DefaultSort = "x.[at] DESC";
        }
    }
}
