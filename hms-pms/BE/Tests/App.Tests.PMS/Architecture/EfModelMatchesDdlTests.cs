using System.Text;
using System.Text.RegularExpressions;
using App.Api.PMS.Persistence;
using App.Modules.PMS.Application;
using App.Tests.PMS.HotelScope;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// Gate «mô hình EF khớp DDL» (review kiến trúc K2-11): mọi thực thể của assembly PMS trong mô hình EF THẬT của <c>OperationalContext</c> phải có <c>_contracts/_architecture/sql-table/&lt;Bảng&gt;.sql</c>;
/// mỗi cột EF ánh xạ có trong DDL, khớp cho-phép-NULL, khớp HỌ KIỂU mà EF thực dùng (kể cả khi không khai; <c>decimal</c> so cả độ chính xác), và khi EF CÓ KHAI thì khớp độ dài chuỗi / độ chính xác / kiểu cột;
/// mỗi chỉ mục EF khai tên có trong DDL (cùng cờ UNIQUE, cùng cột, cùng điều kiện lọc <c>WHERE</c>).
/// Mô hình dựng bằng bộ cung cấp SQL Server (KHÔNG mở kết nối) để tên kiểu là kiểu thật. Lớp lệch này từng chỉ lộ ở môi trường cài mới (K2-1).
/// </summary>
public sealed class EfModelMatchesDdlTests
{
    /// <summary>Bảng được miễn tệp DDL: tên bảng → lý do. Hiện KHÔNG bảng nào.</summary>
    private static readonly IReadOnlyDictionary<string, string> ExemptTables = new Dictionary<string, string>();

    /// <summary>
    /// Cột chuỗi DDL khai <c>NOT NULL</c> nhưng cấu hình EF CHƯA khai <c>IsRequired</c> (module tắt nullable nên EF mặc định cho NULL) — nợ có sẵn lúc đặt gate (27/12/2026), không đổi hành vi nên chưa sửa.
    /// Danh sách CHỈ được ngắn đi: cột mới phải khai <c>IsRequired</c>; khai rồi mà còn nằm đây thì test đỏ. Chiều ngược (EF bắt buộc, DDL cho NULL) và kiểu giá trị KHÔNG được miễn.
    /// </summary>
    private static readonly HashSet<string> RequiredNotDeclared = new (string Table, string Columns)[]
    {
        ("AdvancedNote", "Code Name"),
        ("BatchOperation", "OperationType"),
        ("BookingStatus", "Code Name"),
        ("ChannelChange", "SourceEventCode"),
        ("CommandRequest", "ResultCode"),
        ("Complaint", "Description"),
        ("ComplaintCategory", "Code Name"),
        ("Customer", "FullName"),
        ("EInvoice", "AmountInWords BuyerName"),
        ("EInvoiceItem", "Description Unit"),
        ("EInvoiceProviderConfig", "ApiEndpoint ProviderCode SeriesSymbol TemplateNo"),
        ("EInvoiceProviderConfigValue", "KeyName"),
        ("EInvoiceProviderRef", "RefKey RefValue"),
        ("EInvoiceTaxLookupSource", "AddressPath Name NamePath Url"),
        ("Floor", "Code Name"),
        ("GuestClass", "Code Name"),
        ("Hotel", "Code Name SettingCheckInTime SettingCheckOutTime TaxCode"),
        ("NotificationBatchItem", "SourceEventId TriggerCode"),
        ("NotificationLog", "DedupKey TriggerCode"),
        ("NotificationRule", "TriggerCode"),
        ("NotificationScheduleState", "TriggerCode"),
        ("NotificationTemplate", "BodyTemplate Code Name"),
        ("Partner", "Code Name"),
        ("PartnerGroup", "Code Name"),
        ("Payment", "Code Name"),
        ("Product", "Code Name"),
        ("Reservation", "BookingReference OrdererFullName"),
        ("Room", "Code"),
        ("RoomBlock", "Reason"),
        ("RoomMoveHistory", "Reason"),
        ("RoomType", "Code Name"),
        ("Service", "Code Name"),
        ("ServiceType", "Code Name"),
        ("ShiftCashMovement", "Reason"),
        ("ShiftCloseRequest", "DifferenceReason"),
        ("ShiftDayCut", "EventId"),
        ("ShiftDefinition", "Name"),
        ("ShiftOpeningEdit", "EditReason"),
        ("StayDeclarationExport", "FormatCode"),
        ("StayDeclarationHistory", "Trigger"),
        ("StockCount", "Reason"),
        ("TicketPriceEALCheckIn", "Name"),
        ("TicketPriceForHour", "Name"),
        ("Transaction", "ServiceName"),
        ("TransactionItem", "ProductName"),
        ("Unit", "Code Name"),
        ("Warehouse", "Code Name"),
        ("Zone", "Code Name"),
    }.SelectMany(x => x.Columns.Split(' ').Select(c => x.Table + "." + c)).ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>Lệch HỌ KIỂU đã biết: <c>Bảng.Cột</c> → đúng câu «EF …, DDL …» đang lệch. Chỉ được ngắn đi.</summary>
    private static readonly IReadOnlyDictionary<string, string> TypeDebt = new Dictionary<string, string>
    {
    };

    /// <summary>Lệch điều kiện lọc đã biết: tên chỉ mục → đúng câu «EF …, DDL …» đang lệch. Chỉ được ngắn đi.</summary>
    private static readonly IReadOnlyDictionary<string, string> FilterDebt = new Dictionary<string, string>
    {
        // Cột cho NULL, DDL không lọc (SQL Server coi các NULL bằng nhau — chặt hơn); EF tự thêm bộ lọc nên mô hình / SQLite của test cho nhiều dòng NULL.
        ["UX_EInvoiceReservation_EInvoiceId_ReservationId_FolioReservationRoomId_Page"] = "EF «folioreservationroomidisnotnull», DDL «»",
        ["UX_FolioPageInfo_HotelId_ReservationId_FolioReservationRoomId_Page"] = "EF «folioreservationroomidisnotnull», DDL «»",
        ["UX_NotificationRule_HotelId_TriggerCode_Channel"] = "EF «channelisnotnull», DDL «»",
        ["UX_StayDeclaration_HotelId_ReservationRoomId_CustomerId"] = "EF «customeridisnotnull», DDL «»",
    };

    private static readonly string DdlFolder = Path.Combine(RepoPaths.Contracts, "_architecture", "sql-table");

    [Fact]
    public void MoiCotVaChiMucEf_CoTrongDdl()
    {
        using var db = new ProbeOperationalContext(new DbContextOptionsBuilder<OperationalContext>()
            .UseSqlServer("Server=.;Database=khong-ket-noi;Integrated Security=true").Options);

        // Mô hình THIẾT KẾ: giữ đủ chú thích (kiểu cột khai tay, tên chỉ mục) — mô hình chạy đã rút gọn một phần.
        var model = Microsoft.EntityFrameworkCore.Infrastructure.AccessorExtensions.GetService<IDesignTimeModel>(db).Model;
        var module = typeof(PmsMappingProfile).Assembly;
        var problems = new List<string>();
        var tables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var unused = new HashSet<string>(RequiredNotDeclared, StringComparer.OrdinalIgnoreCase);
        var unusedTypeDebt = new Dictionary<string, string>(TypeDebt, StringComparer.OrdinalIgnoreCase);
        var unusedFilterDebt = new Dictionary<string, string>(FilterDebt, StringComparer.OrdinalIgnoreCase);
        int columns = 0, lengths = 0, precisions = 0, indexes = 0, filters = 0;

        foreach (var entity in model.GetEntityTypes().Where(x => x.ClrType.Assembly == module))
        {
            var table = entity.GetTableName();
            if (table is null) continue;   // kiểu chỉ đọc qua view / truy vấn: không có bảng để so
            if (ExemptTables.ContainsKey(table)) continue;

            var file = Path.Combine(DdlFolder, table + ".sql");
            if (!File.Exists(file))
            {
                problems.Add($"{entity.ClrType.Name}: không có tệp DDL {table}.sql");
                continue;
            }

            tables.Add(table);
            var ddl = Ddl.Parse(File.ReadAllText(file), table);
            var store = StoreObjectIdentifier.Table(table, entity.GetSchema());

            foreach (var property in entity.GetProperties())
            {
                var name = property.GetColumnName(store);
                if (name is null) continue;
                columns++;
                var where = $"{table}.{name}";
                if (!ddl.Columns.TryGetValue(name, out var column))
                {
                    problems.Add($"{where}: EF ánh xạ nhưng DDL không có cột");
                    continue;
                }

                var efNullable = property.IsColumnNullable(store);
                if (efNullable && !column.Nullable && !property.ClrType.IsValueType && unused.Remove(where)) { }
                else if (efNullable != column.Nullable)
                    problems.Add($"{where}: cho-phép-NULL lệch (EF {efNullable}, DDL {column.Nullable})");

                var used = property.GetRelationalTypeMapping().StoreType;
                var family = Family(used);
                if (family != Family(column.Type) || (family == "decimal" && Normalize(used.Replace("numeric", "decimal")) != Normalize(column.Type.Replace("numeric", "decimal"))))
                {
                    var actual = $"EF {Normalize(used)}, DDL {Normalize(column.Type)}";
                    if (!(unusedTypeDebt.TryGetValue(where, out var known) && known == actual && unusedTypeDebt.Remove(where)))
                        problems.Add($"{where}: họ kiểu lệch ({actual})");
                }

                var declaredType = property.FindAnnotation(RelationalAnnotationNames.ColumnType)?.Value as string;
                if (declaredType is not null && Normalize(declaredType) != Normalize(column.Type))
                    problems.Add($"{where}: kiểu lệch (EF {declaredType}, DDL {column.Type})");

                if (property.GetMaxLength() is { } maxLength)
                {
                    lengths++;
                    if (column.Arguments != maxLength.ToString(System.Globalization.CultureInfo.InvariantCulture))
                        problems.Add($"{where}: độ dài lệch (EF {maxLength}, DDL {column.Type})");
                }

                if (property.GetPrecision() is { } precision)
                {
                    precisions++;
                    var expected = property.GetScale() is { } scale ? $"{precision},{scale}" : $"{precision}";
                    if (column.Arguments != expected)
                        problems.Add($"{where}: độ chính xác lệch (EF {expected}, DDL {column.Type})");
                }
            }

            foreach (var index in entity.GetIndexes())
            {
                var name = index.GetDatabaseName();
                if (name is null) continue;
                indexes++;
                if (!ddl.Indexes.TryGetValue(name, out var found))
                {
                    problems.Add($"{table}: EF khai chỉ mục {name} nhưng DDL không có");
                    continue;
                }

                var efColumns = string.Join(",", index.Properties.Select(p => p.GetColumnName(store)));
                if (!string.Equals(efColumns, found.Columns, StringComparison.OrdinalIgnoreCase))
                    problems.Add($"{table}: chỉ mục {name} lệch cột (EF {efColumns}, DDL {found.Columns})");
                var efFilter = Filter(index.GetFilter());
                var ddlFilter = found.Filter;
                if (efFilter.Length > 0 || ddlFilter.Length > 0) filters++;
                // EF tự thêm «cột IS NOT NULL» cho chỉ mục duy nhất trên cột nó tưởng cho NULL: DDL khai cột NOT NULL thì điều kiện đó luôn đúng ⇒ cùng một chỉ mục.
                var automatic = ddlFilter.Length == 0 && efFilter.Length > 0
                    && efFilter.Split("and").All(part => part.EndsWith("isnotnull", StringComparison.Ordinal)
                        && ddl.Columns.Any(c => !c.Value.Nullable && part == c.Key.ToLowerInvariant() + "isnotnull"));
                if (efFilter != ddlFilter && !automatic)
                {
                    var actual = $"EF «{efFilter}», DDL «{ddlFilter}»";
                    if (!(unusedFilterDebt.TryGetValue(name, out var known) && known == actual && unusedFilterDebt.Remove(name)))
                        problems.Add($"{table}: chỉ mục {name} lệch điều kiện lọc ({actual})");
                }
                if (index.IsUnique != found.Unique)
                    problems.Add($"{table}: chỉ mục {name} lệch UNIQUE (EF {index.IsUnique}, DDL {found.Unique})");
            }
        }

        problems.AddRange(unusedTypeDebt.Keys.Concat(unusedFilterDebt.Keys).Select(x => $"{x}: không còn lệch như đã ghi — gỡ / sửa dòng trong TypeDebt / FilterDebt"));
        problems.AddRange(unused.Select(x => $"{x}: không còn lệch NOT NULL — gỡ khỏi RequiredNotDeclared"));
        problems.Should().BeEmpty("thêm / đổi cột phải sửa cả cấu hình EF lẫn tệp sql-table — lệch:\n" + string.Join("\n", problems));

        // Ngưỡng chống xanh giả (bộ quét / bộ đọc DDL rỗng thì đỏ).
        tables.Count.Should().BeGreaterThanOrEqualTo(MinTables);
        columns.Should().BeGreaterThanOrEqualTo(MinColumns);
        lengths.Should().BeGreaterThanOrEqualTo(MinLengths);
        precisions.Should().BeGreaterThanOrEqualTo(MinPrecisions);
        indexes.Should().BeGreaterThanOrEqualTo(MinIndexes);
        filters.Should().BeGreaterThanOrEqualTo(MinFilters);
    }

    private const int MinTables = 80;
    private const int MinColumns = 1100;
    private const int MinLengths = 180;
    private const int MinPrecisions = 75;
    private const int MinIndexes = 190;

    private static string Family(string type) => Normalize(type).Split('(')[0].Replace("numeric", "decimal").Replace("timestamp", "rowversion");

    private static string Filter(string? filter)
        => Regex.Replace(filter ?? string.Empty, @"[\[\]\(\)\s;]", string.Empty).Replace("!=", "<>").ToLowerInvariant();

    private const int MinFilters = 55;

    private static string Normalize(string type) => type.Replace(" ", string.Empty).ToLowerInvariant();

    private sealed record Column(string Type, string? Arguments, bool Nullable);

    private sealed record Index(string Columns, bool Unique, string Filter);

    /// <summary>Bộ đọc DDL tối thiểu cho khuôn <c>sql-table</c>: một <c>CREATE TABLE</c> + các <c>CREATE INDEX</c>.</summary>
    private sealed record Ddl(IReadOnlyDictionary<string, Column> Columns, IReadOnlyDictionary<string, Index> Indexes)
    {
        public static Ddl Parse(string text, string table)
        {
            var sql = Regex.Replace(text, @"--[^\r\n]*", string.Empty);
            var columns = new Dictionary<string, Column>(StringComparer.OrdinalIgnoreCase);
            var indexes = new Dictionary<string, Index>(StringComparer.OrdinalIgnoreCase);

            var create = Regex.Match(sql, $@"CREATE\s+TABLE\s+(?:\[?dbo\]?\.)?\[?{table}\]?\s*\(", RegexOptions.IgnoreCase);
            create.Success.Should().BeTrue($"{table}.sql phải có CREATE TABLE {table}");

            foreach (var part in SplitTopLevel(sql, create.Index + create.Length))
            {
                var constraint = Regex.Match(part, @"^CONSTRAINT\s+\[?(\w+)\]?\s+(PRIMARY\s+KEY|UNIQUE)[^(]*\(([^)]*)\)", RegexOptions.IgnoreCase);
                if (constraint.Success) indexes[constraint.Groups[1].Value] = new Index(ColumnList(constraint.Groups[3].Value), true, string.Empty);
                if (Regex.IsMatch(part, @"^(CONSTRAINT|PRIMARY|UNIQUE|CHECK|FOREIGN)\b", RegexOptions.IgnoreCase)) continue;

                var column = Regex.Match(part, @"^\[?(\w+)\]?\s+\[?(\w+)\]?\s*(\(([^)]*)\))?(.*)$", RegexOptions.Singleline);
                if (!column.Success) continue;
                var type = column.Groups[2].Value + column.Groups[3].Value;
                var rest = column.Groups[5].Value;
                var nullable = !Regex.IsMatch(rest, @"\bNOT\s+NULL\b|\bIDENTITY\b|\bPRIMARY\s+KEY\b", RegexOptions.IgnoreCase)
                               && !column.Groups[2].Value.Equals("rowversion", StringComparison.OrdinalIgnoreCase);
                var arguments = column.Groups[3].Success ? column.Groups[4].Value.Replace(" ", string.Empty) : null;
                columns[column.Groups[1].Value] = new Column(type, arguments, nullable);
            }

            foreach (System.Text.RegularExpressions.Match index in Regex.Matches(sql, @"CREATE\s+(UNIQUE\s+)?(?:(?:NON)?CLUSTERED\s+)?INDEX\s+\[?(\w+)\]?\s+ON\s+[^(]+\(([^)]*)\)([^;]*)", RegexOptions.IgnoreCase))
                indexes[index.Groups[2].Value] = new Index(ColumnList(index.Groups[3].Value), index.Groups[1].Success,
                    Filter(Regex.Match(index.Groups[4].Value, @"\bWHERE\b(.*)$", RegexOptions.IgnoreCase | RegexOptions.Singleline).Groups[1].Value));

            return new Ddl(columns, indexes);
        }

        private static string ColumnList(string list)
            => string.Join(",", list.Split(',').Select(x => Regex.Replace(x.Trim(), @"\s+(ASC|DESC)$", string.Empty, RegexOptions.IgnoreCase).Trim('[', ']')));

        // Cắt thân CREATE TABLE theo dấu phẩy ở mức ngoài cùng (bỏ qua ngoặc lồng và chuỗi '...').
        private static IEnumerable<string> SplitTopLevel(string sql, int start)
        {
            var part = new StringBuilder();
            var depth = 0;
            var quoted = false;
            for (var i = start; i < sql.Length; i++)
            {
                var c = sql[i];
                if (c == '\'') quoted = !quoted;
                if (!quoted)
                {
                    if (c == '(') depth++;
                    else if (c == ')' && depth-- == 0) break;
                    else if (c == ',' && depth == 0)
                    {
                        yield return part.ToString().Trim();
                        part.Clear();
                        continue;
                    }
                }

                part.Append(c);
            }

            yield return part.ToString().Trim();
        }
    }
}
