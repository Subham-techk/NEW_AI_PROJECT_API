using System.Reflection;
using System.Text.Json;
using Application_Layer.Common;
using Application_Layer.Security;
using Business_Layer.Accounts;
using Business_Layer.Common;
using Business_Layer.Dispatch;
using Business_Layer.Fleet;
using Business_Layer.Masters;
using Business_Layer.Sales;
using Business_Layer.Security;
using Business_Layer.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Persistence_Layer.Configurations;

/// <summary>
/// Maps the TMS data records to their tables. All of them follow the same rules, so they are mapped by one
/// routine instead of 20 near-identical classes. The tables are created by Database/Scripts/003_TmsErp.sql,
/// which must be kept in step with these rules:
/// <list type="bullet">
/// <item>primary key (TenantId, Id); Id is the string made by the UI</item>
/// <item>text: NVARCHAR(n) NOT NULL (empty string, never NULL); n comes from <see cref="LengthOf"/></item>
/// <item>dates: DATE NULL; amounts and quantities: DECIMAL(18,4)</item>
/// <item>nested lists and objects (contacts, items, pod, advances, lines ...): JSON text in NVARCHAR(MAX)</item>
/// <item>"From" / "To" are stored as FromCity / ToCity</item>
/// <item>the document number or code is unique inside a company</item>
/// </list>
/// </summary>
internal static class ErpModel
{
    /// <summary>Shadow column filled by the database on insert; lists are returned newest first.</summary>
    public const string CreatedDate = "CreatedDate";

    private static readonly Dictionary<Type, string> Tables = new()
    {
        [typeof(Customer)] = "Customers",
        [typeof(Vendor)] = "Vendors",
        [typeof(Vehicle)] = "Vehicles",
        [typeof(Driver)] = "Drivers",
        [typeof(RouteMaster)] = "Routes",
        [typeof(Material)] = "Materials",
        [typeof(RateContract)] = "RateContracts",
        [typeof(TenantRole)] = "TenantRoles",
        [typeof(Quotation)] = "Quotations",
        [typeof(Booking)] = "Bookings",
        [typeof(LorryReceipt)] = "LorryReceipts",
        [typeof(Trip)] = "Trips",
        [typeof(FuelLog)] = "FuelLogs",
        [typeof(MaintenanceJob)] = "MaintenanceJobs",
        [typeof(Tyre)] = "Tyres",
        [typeof(FreightInvoice)] = "Invoices",
        [typeof(Receipt)] = "Receipts",
        [typeof(VendorPayment)] = "VendorPayments",
        [typeof(Settlement)] = "Settlements",
        [typeof(Voucher)] = "Vouchers"
    };

    private static readonly HashSet<string> LongText = new()
    {
        "Address", "PickupAddress", "DeliveryAddress", "Remarks", "Description", "Via", "Handling"
    };

    public static void Configure(ModelBuilder builder)
    {
        var map = typeof(ErpModel).GetMethod(nameof(Map), BindingFlags.NonPublic | BindingFlags.Static)!;

        foreach (var (type, table) in Tables)
            map.MakeGenericMethod(type).Invoke(null, new object[] { builder, table });
    }

    /// <summary>Column length of a text property: ids 50, long free text 500, everything else 200.</summary>
    public static int LengthOf(string propertyName)
    {
        if (propertyName.EndsWith("Id", StringComparison.Ordinal)) return RecordId.MaxLength;
        return LongText.Contains(propertyName) ? 500 : 200;
    }

    private static void Map<T>(ModelBuilder builder, string table) where T : ErpRecord
    {
        var entity = builder.Entity<T>();

        entity.ToTable(table);
        entity.HasKey(e => new { e.TenantId, e.Id });
        entity.Property<DateTime>(CreatedDate).HasDefaultValueSql("SYSUTCDATETIME()").ValueGeneratedOnAdd();

        foreach (var member in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (member.Name == nameof(ErpRecord.TenantId))
                continue;

            var property = entity.Property(member.PropertyType, member.Name);

            if (member.PropertyType == typeof(string))
            {
                property.HasMaxLength(LengthOf(member.Name)).IsRequired();
            }
            else if (member.PropertyType.IsClass)
            {
                // A nested list or object: kept as JSON text beside its parent.
                property
                    .HasConversion(
                        (ValueConverter)Activator.CreateInstance(typeof(JsonColumnConverter<>).MakeGenericType(member.PropertyType))!,
                        (ValueComparer)Activator.CreateInstance(typeof(JsonColumnComparer<>).MakeGenericType(member.PropertyType))!)
                    .HasColumnType("nvarchar(max)");
            }

            if (member.Name == "From") property.HasColumnName("FromCity");
            if (member.Name == "To") property.HasColumnName("ToCity");
        }

        if (ErpResources.Of<T>().NumberProperty is { } number)
        {
            entity.HasIndex(nameof(ErpRecord.TenantId), number)
                .IsUnique()
                .HasFilter($"[{number}] <> N''");
        }
    }
}

/// <summary>JSON written to the nested columns uses the same camelCase names as the API.</summary>
internal static class JsonColumn
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Write<TValue>(TValue value) => JsonSerializer.Serialize(value, Options);

    public static TValue Read<TValue>(string json) => JsonSerializer.Deserialize<TValue>(json, Options)!;
}

internal sealed class JsonColumnConverter<TValue> : ValueConverter<TValue, string>
{
    public JsonColumnConverter() : base(value => JsonColumn.Write(value), json => JsonColumn.Read<TValue>(json))
    {
    }
}

internal sealed class JsonColumnComparer<TValue> : ValueComparer<TValue>
{
    public JsonColumnComparer() : base(
        (left, right) => JsonColumn.Write(left) == JsonColumn.Write(right),
        value => JsonColumn.Write(value).GetHashCode(),
        value => JsonColumn.Read<TValue>(JsonColumn.Write(value)))
    {
    }
}

public class AlertReadConfiguration : IEntityTypeConfiguration<AlertRead>
{
    public void Configure(EntityTypeBuilder<AlertRead> builder)
    {
        builder.ToTable("AlertReads");
        builder.HasKey(a => new { a.UserId, a.AlertId });

        builder.Property(a => a.UserId).HasMaxLength(450);
        builder.Property(a => a.AlertId).HasMaxLength(200);
    }
}
