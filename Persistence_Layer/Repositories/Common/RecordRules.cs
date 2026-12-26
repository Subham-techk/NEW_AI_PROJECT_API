using System.Text.Json;
using Business_Layer.Accounts;
using Business_Layer.Common;
using Business_Layer.Dispatch;
using Business_Layer.Fleet;
using Business_Layer.Masters;
using Business_Layer.Sales;
using Business_Layer.Security;
using Persistence_Layer;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Persistence_Layer.Repositories.Common;

/// <summary>Small checks every data service (customers, trips, invoices ...) runs before it saves a record.</summary>
internal static class RecordRules
{
    /// <summary>
    /// Makes the record safe to store: missing text becomes "" and missing lists become empty.
    /// Returns a message when a text is longer than its column, otherwise null.
    /// </summary>
    public static string? Clean(AppDbContext db, ErpRecord record)
    {
        var columns = db.Model.FindEntityType(record.GetType())!.GetProperties();

        foreach (var column in columns)
        {
            var property = column.PropertyInfo;
            if (property is null || column.IsNullable)
                continue;

            var value = property.GetValue(record);

            if (column.ClrType == typeof(string))
            {
                var text = (string?)value;
                var maxLength = column.GetMaxLength();

                if (text is null)
                    property.SetValue(record, "");
                else if (maxLength is not null && text.Length > maxLength)
                    return $"'{JsonNamingPolicy.CamelCase.ConvertName(property.Name)}' is too long (at most {maxLength} characters).";
            }
            else if (value is null && column.ClrType.IsClass)
            {
                // A list or nested object the UI did not send: store it empty.
                property.SetValue(record, Activator.CreateInstance(column.ClrType));
            }
        }

        return null;
    }

    /// <summary>True when SQL Server refused the row because of a unique index or the primary key (errors 2601 / 2627).</summary>
    public static bool IsDuplicateKey(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: 2601 or 2627 };
}
