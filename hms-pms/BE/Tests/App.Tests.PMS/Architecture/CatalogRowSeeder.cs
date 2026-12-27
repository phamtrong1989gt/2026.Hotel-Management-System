using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace App.Tests.PMS.Architecture;

/// <summary>Gieo một dòng bằng SQL thô theo mô hình EF: cột bắt buộc nhận giá trị mặc định theo kiểu, <c>HotelId</c> = 1, cột nêu trong <c>values</c> nhận đúng giá trị đó.</summary>
internal sealed class CatalogRowSeeder(Microsoft.EntityFrameworkCore.DbContext db, SqliteConnection connection)
{
    /// <summary>Hàm làm gì: chèn một dòng vào bảng của thực thể tên <paramref name="table"/>. Trả về: không. Tác dụng phụ: ghi CSDL thử.</summary>
    /// <param name="table">Tên bảng.</param>
    /// <param name="values">Cột → giá trị đặt tay.</param>
    public void Insert(string table, Dictionary<string, object> values)
    {
        var entity = db.Model.GetEntityTypes().Single(e => e.GetTableName() == table);
        var store = StoreObjectIdentifier.Table(table, entity.GetSchema());
        using var command = connection.CreateCommand();
        var columns = new List<string>();
        foreach (var property in entity.GetProperties())
        {
            var name = property.GetColumnName(store)!;
            object value;
            if (values.TryGetValue(name, out var given)) value = given;
            else if (name == "HotelId") value = 1;
            else if (property.IsNullable || (property.IsPrimaryKey() && property.ValueGenerated == ValueGenerated.OnAdd)) continue;
            else value = Default(property.ClrType);
            columns.Add($"\"{name}\"");
            command.Parameters.AddWithValue("$p" + (columns.Count - 1), value);
        }

        values.Keys.Where(k => !columns.Contains($"\"{k}\"")).Should().BeEmpty($"bảng {table} không có cột đặt tay — ca thử sai");
        command.CommandText = $"INSERT INTO \"{table}\" ({string.Join(", ", columns)}) VALUES ({string.Join(", ", columns.Select((_, i) => "$p" + i))})";
        command.ExecuteNonQuery();
    }

    private static object Default(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(string)) return "x";
        if (type == typeof(DateTime)) return "2026-01-01 00:00:00";
        if (type == typeof(DateOnly)) return "2026-01-01";
        if (type == typeof(TimeSpan) || type == typeof(TimeOnly)) return "00:00:00";
        if (type == typeof(Guid)) return Guid.Empty.ToString();
        if (type == typeof(byte[])) return new byte[] { 0 };
        return 0;
    }
}
