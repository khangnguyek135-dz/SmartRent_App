using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.SqlServer;

internal sealed class Workspace : Entity
{
    public int SchemaVersion { get; set; } = 1;
    public long Revision { get; set; }
    public DateTime SeededAt { get; set; }
    public AppSettings Settings { get; set; } = new();
    public Dictionary<UserRole, HashSet<Permission>> Permissions { get; set; } = [];
    public Dictionary<string, int> Counters { get; set; } = [];
}

internal sealed class RentalDb(string connection) : DbContext
{
    protected override void OnConfiguring(DbContextOptionsBuilder options) =>
        options.UseSqlServer(connection, sql => sql.CommandTimeout(60));

    private static readonly JsonSerializerOptions Json = new()
    {
        IgnoreReadOnlyProperties = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static string Encode<T>(T value) => JsonSerializer.Serialize(value, Json);
    private static T Decode<T>(string value) => JsonSerializer.Deserialize<T>(value, Json)!;

    // EF must also detect edits inside lists, e.g. a new invoice adjustment or contract version.
    private sealed class Document<T>() : ValueConverter<T, string>(v => Encode(v), s => Decode<T>(s));
    private sealed class DocumentComparer<T>() : ValueComparer<T>(
        (a,b) => Encode(a) == Encode(b), a => Encode(a).GetHashCode(), a => Decode<T>(Encode(a)));

    private static string Snake(string name) => Regex.Replace(name, "(?<!^)[A-Z]", "_$0").ToLowerInvariant();

    protected override void OnModelCreating(ModelBuilder model)
    {
        foreach (var (type, table) in SqlStore.Tables)
        {
            var entity = model.Entity(type);
            entity.ToTable(table, "dbo", t => t.UseSqlOutputClause(false));
            entity.HasKey("Id");
            entity.Property<int>("Id").ValueGeneratedNever();
            foreach (var field in type.GetProperties().Where(p => p.CanWrite))
            {
                var t = Nullable.GetUnderlyingType(field.PropertyType) ?? field.PropertyType;
                var document = t.IsClass && t != typeof(string) && t != typeof(byte[]);
                if (document) entity.Ignore(field.Name);
                var prop = entity.Property(field.PropertyType, field.Name).HasColumnName(Snake(field.Name));
                if (document)
                {
                    prop.HasConversion((ValueConverter)Activator.CreateInstance(typeof(Document<>).MakeGenericType(t))!);
                    prop.Metadata.SetValueComparer((ValueComparer)Activator.CreateInstance(typeof(DocumentComparer<>).MakeGenericType(t))!);
                    prop.HasColumnType("nvarchar(max)");
                }
                else if (t.IsEnum) prop.HasConversion<string>().HasMaxLength(64);
                else if (t == typeof(BillingMonth))
                    prop.HasConversion(new ValueConverter<BillingMonth, DateOnly>(m => m.FirstDay, d => BillingMonth.FromDate(d)));
                else if (t == typeof(decimal)) prop.HasPrecision(20, 4);
                else if (field.Name == "Code") prop.HasMaxLength(128);
            }

            entity.Property<DateTime>("CreatedAt").HasColumnName("created_at").HasDefaultValueSql("SYSDATETIME()");
            entity.Property<DateTime>("UpdatedAt").HasColumnName("updated_at").HasDefaultValueSql("SYSDATETIME()").IsConcurrencyToken();
            entity.HasIndex("UpdatedAt");

            // Audit and notifications keep historical IDs even after a domain entity is deleted.
            if (type == typeof(AuditEntry) || type == typeof(Notification)) continue;
            foreach (var field in type.GetProperties().Where(p => p.CanWrite))
            {
                Type? parent = field.Name switch
                {
                    "PropertyId" => typeof(Property),
                    "RoomId" => typeof(Room),
                    "FloorId" => typeof(Floor),
                    "TenantId" or "ReporterTenantId" => typeof(Tenant),
                    "UserId" or "ManagerUserId" or "AssigneeUserId" => typeof(AppUser),
                    "MeterId" => typeof(UtilityMeter),
                    "CategoryId" => typeof(CashCategory),
                    "ContractId" => typeof(Contract),
                    "OccupancyId" when type != typeof(Contract) => typeof(Occupancy),
                    "RelatedInvoiceId" => typeof(Invoice),
                    "RelatedPaymentId" => typeof(Payment),
                    "TicketId" => typeof(MaintenanceTicket),
                    _ => null
                };
                if (parent != null)
                    entity.HasOne(parent).WithMany().HasForeignKey(field.Name).OnDelete(DeleteBehavior.ClientNoAction);
            }
        }
        model.Entity<Workspace>().Property(x => x.Revision).IsConcurrencyToken();
        model.Entity<AppUser>().Property(x => x.Email).HasMaxLength(320);
        model.Entity<AppUser>().HasIndex(x => x.Email).IsUnique();
        model.Entity<Property>().HasIndex(x => x.Code).IsUnique();
        model.Entity<Room>().HasIndex(x => new { x.PropertyId, x.Code }).IsUnique();
        model.Entity<Tenant>().HasIndex(x => x.Code).IsUnique();
        model.Entity<Invoice>().HasIndex(x => x.Code).IsUnique();
        model.Entity<Payment>().HasIndex(x => x.Code).IsUnique();
        model.Entity<UtilityReading>().HasIndex(x => new { x.MeterId, x.Period }).IsUnique();
        model.Entity<BillingPeriod>().HasIndex(x => new { x.PropertyId, x.Period }).IsUnique();
    }
}


