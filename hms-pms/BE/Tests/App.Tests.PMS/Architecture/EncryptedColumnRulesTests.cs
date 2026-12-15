using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Tests.PMS.HotelScope;
using Mapster;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PTCore.Application.Mapping;
using PTCore.Domain.Core;
using PTCore.Host.Persistence;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// Gate cột mã hoá (<c>core-utilities.yaml → utilities.EncryptedColumn</c>; lõi gọi tên <c>EncryptedColumnRulesTests</c>) cho module của PMS — năm kiểm:
/// (1) nhãn chỉ trên <c>string</c>; (2) model EF THẬT gắn bộ chuyển đổi của lõi + <c>varbinary(n)</c> đúng độ dài + cho trống + tên cột <c>…Enc</c> khớp DDL; (3) cột <c>…Enc varbinary</c> của DDL đã có model thì thuộc tính phải mang nhãn;
/// (4) DTO của chính thực thể không khai thuộc tính trùng tên thuộc tính mã hoá; (5) ánh xạ thực thể → DTO không lộ giá trị.
/// </summary>
public sealed class EncryptedColumnRulesTests
{
    private const string Sentinel = "SENTINEL-bi-mat-khong-duoc-lo";

    private static readonly Assembly Module = typeof(PmsMappingProfile).Assembly;

    private static IReadOnlyList<(Type Entity, PropertyInfo Property, int Bytes)> Encrypted()
        => Module.GetTypes().SelectMany(type => type.GetProperties().Select(p => (type, p, attribute: p.GetCustomAttribute<EncryptedColumnAttribute>())))
            .Where(x => x.attribute is not null)
            .Select(x => (x.type, x.p, x.attribute!.ColumnBytes))
            .ToList();

    [Fact]
    public void NhanChiTrenThuocTinhString_VaBoQuetKhongRong()
    {
        var found = Encrypted();

        found.Select(x => $"{x.Entity.Name}.{x.Property.Name}:{x.Bytes}").Should().Contain(
            ["EInvoiceProviderConfig.ApiSecret:3072", "EInvoiceProviderConfigValue.Value:6144", "EInvoiceTaxLookupSource.Headers:8000"], "bộ quét ra thiếu nghĩa là xanh giả");
        found.Should().OnlyContain(x => x.Property.PropertyType == typeof(string));
    }

    [Fact]
    public void ModelEfThat_GanBoChuyenDoi_Varbinary_ChoTrong_KhopDdl()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(connection).Options);

        foreach (var (entity, property, bytes) in Encrypted())
        {
            var mapped = db.Model.FindEntityType(entity)!.FindProperty(property.Name)!;
            var column = property.GetCustomAttribute<ColumnAttribute>()?.Name;

            mapped.GetValueConverter().Should().BeOfType<EncryptedStringConverter>($"{entity.Name}.{property.Name}");
            mapped.GetColumnType().Should().Be($"varbinary({bytes})");
            mapped.IsNullable.Should().BeTrue();
            column.Should().Be(property.Name + "Enc");
            mapped.GetColumnName().Should().Be(column);

            var ddl = File.ReadAllText(Path.Combine(RepoPaths.Contracts, "_architecture", "sql-table", db.Model.FindEntityType(entity)!.GetTableName() + ".sql"));
            Regex.IsMatch(ddl, $@"^\s*{column}\s+varbinary\({bytes}\)", RegexOptions.Multiline).Should().BeTrue($"DDL phải khai {column} varbinary({bytes})");
        }
    }

    [Fact]
    public void CotEncCuaDdlDaCoModel_PhaiMangNhan()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        using var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>().UseSqlite(connection).Options);
        var column = new Regex(@"^\s*(\w+Enc)\s+varbinary\(", RegexOptions.Multiline);
        var checkedColumns = 0;

        foreach (var entity in db.Model.GetEntityTypes().Where(x => x.ClrType.Assembly == Module))
        {
            var file = Path.Combine(RepoPaths.Contracts, "_architecture", "sql-table", entity.GetTableName() + ".sql");
            if (!File.Exists(file)) continue;
            foreach (System.Text.RegularExpressions.Match match in column.Matches(File.ReadAllText(file)))
            {
                checkedColumns++;
                var name = match.Groups[1].Value[..^3];
                var property = entity.ClrType.GetProperty(name);
                property.Should().NotBeNull($"{entity.ClrType.Name}: cột {match.Groups[1].Value} ⇒ thuộc tính {name} (không tự viết byte[] *Enc)");
                property!.GetCustomAttribute<EncryptedColumnAttribute>().Should().NotBeNull($"{entity.ClrType.Name}.{name}");
            }
        }

        checkedColumns.Should().BeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public void DtoCuaThucThe_KhongKhaiThuocTinhTrungTenCotMaHoa()
    {
        var offenders = Encrypted().SelectMany(x => DtosOf(x.Entity)
            .Where(dto => dto.GetProperty(x.Property.Name) is not null)
            .Select(dto => $"{dto.Name}.{x.Property.Name}")).ToList();

        offenders.Should().BeEmpty("DTO trả ra API không được mang giá trị cột mã hoá");
        DtosOf(Encrypted()[0].Entity).Should().NotBeEmpty("bộ quét DTO ra rỗng nghĩa là xanh giả");
    }

    [Fact]
    public void AnhXaThucTheSangDto_KhongLoGiaTri()
    {
        var registered = PTCoreMapping.CreateConfig(new PmsMappingProfile());
        var mappedPairs = 0;

        foreach (var group in Encrypted().GroupBy(x => x.Entity))
        {
            var source = Activator.CreateInstance(group.Key)!;
            foreach (var item in group)
                item.Property.SetValue(source, Sentinel);

            // Mọi ánh xạ ĐÃ KHAI của phần mềm xuất phát từ thực thể này.
            foreach (var pair in registered.RuleMap.Keys.Where(x => x.Source == group.Key).ToList())
                Assert(source.Adapt(group.Key, pair.Destination, registered), pair.Destination);

            // Và ánh xạ theo TÊN mặc định sang mọi DTO của thực thể (điều sẽ xảy ra nếu ai đó khai thêm một dòng NewConfig).
            foreach (var dto in DtosOf(group.Key).Where(x => !x.IsAbstract && x.GetConstructor(Type.EmptyTypes) is not null))
            {
                var byName = new TypeAdapterConfig();
                byName.NewConfig(group.Key, dto);
                Assert(source.Adapt(group.Key, dto, byName), dto);
            }

            void Assert(object? result, Type destination)
            {
                mappedPairs++;
                JsonSerializer.Serialize(result, destination).Should().NotContain(Sentinel, $"{group.Key.Name} → {destination.Name}");
            }
        }

        mappedPairs.Should().BeGreaterThan(0);
    }

    // DTO «của» thực thể: tên chứa tiền tố chung của thực thể (bỏ đuôi ConfigValue / Config), gồm cả bản Min…DTO.
    private static List<Type> DtosOf(Type entity)
    {
        var stem = Regex.Replace(entity.Name, "(ConfigValue|Config|Value)$", string.Empty);
        return Module.GetTypes()
            .Where(t => t.IsClass && t.Namespace == "App.Modules.PMS.Application.DTO" && t.Name.Contains(stem, StringComparison.Ordinal))
            .ToList();
    }
}
