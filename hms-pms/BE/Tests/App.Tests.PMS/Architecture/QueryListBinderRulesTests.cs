using System.Reflection;
using Microsoft.AspNetCore.Mvc;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// Cổng «ô lọc chọn nhiều nhận đúng danh sách» cho PHẦN MỀM PMS (sự cố 2026-12-04, Reservation decisions #94.7):
/// lưới lõi nối mảng ô lọc thành «a,b» (<c>convertArrayParamsToString</c>). Thuộc tính <c>List&lt;T&gt;</c> của lệnh nhận qua <c>[FromQuery]</c>
/// mà THIẾU <c>[ModelBinder(CommaSeparated…Binder)]</c> thì ASP.NET đọc «2,4» như cờ OR của enum ⇒ 400 «Giá trị của trường status không hợp lệ»
/// hoặc (tệ hơn) lọc SAI không báo («1,2» ⇒ 3). Lõi có cổng tương tự ở dự án đầu tiên nhưng KHÔNG chạy trong App.Tests.PMS.
/// Dò TỰ ĐỘNG mọi action của controller trong module — module sau thêm lệnh tìm có List&lt;&gt; là được canh ngay.
/// </summary>
public sealed class QueryListBinderRulesTests
{
    private static Assembly ModuleAssembly => typeof(App.Modules.PMS.PmsModule).Assembly;

    /// <summary>Hàm làm gì: phần tử danh sách là giá trị ĐƠN (enum, số, chuỗi, Guid) — loại lưới lõi nối «a,b». Danh sách ĐỐI TƯỢNG (vd dòng sản phẩm `products[0].x`) bind theo chỉ số, không cần bộ ghép nối phẩy. Tham số: <paramref name="type"/> — kiểu phần tử. Trả về: true nếu là giá trị đơn.</summary>
    /// <param name="type">Kiểu phần tử của List.</param>
    /// <returns>true nếu cần bộ ghép nối phẩy.</returns>
    private static bool IsScalar(Type type)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        return t.IsEnum || t.IsPrimitive || t == typeof(string) || t == typeof(Guid) || t == typeof(decimal);
    }

    /// <summary>Hàm làm gì: mọi thuộc tính <c>List&lt;&gt;</c> (công khai, ghi được) của kiểu tham số nhận qua <c>[FromQuery]</c> ở các action controller của module. Trả về: (lệnh, thuộc tính). Tác dụng phụ: không.</summary>
    /// <returns>Cặp (kiểu lệnh, thuộc tính danh sách).</returns>
    private static List<(Type Command, PropertyInfo Property)> QueryListProperties()
    {
        var controllers = ModuleAssembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t));
        var commands = controllers
            .SelectMany(c => c.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .SelectMany(m => m.GetParameters())
            .Where(p => p.GetCustomAttribute<FromQueryAttribute>() is not null && p.ParameterType.IsClass && p.ParameterType != typeof(string))
            .Select(p => p.ParameterType)
            .Distinct();
        return commands
            .SelectMany(t => t.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(p => p.CanWrite && p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(List<>) && IsScalar(p.PropertyType.GetGenericArguments()[0]))
                .Select(p => (t, p)))
            .ToList();
    }

    /// <summary>Hàm làm gì: mọi List&lt;&gt; nhận qua query PHẢI gắn ModelBinder (bộ ghép danh sách nối phẩy của lõi). Trả về: không (xUnit).</summary>
    [Fact]
    public void DanhSachNhanQuaQuery_PhaiGanBoGhepNoiPhay()
    {
        var missing = QueryListProperties()
            .Where(x => x.Property.GetCustomAttribute<ModelBinderAttribute>()?.BinderType is null)
            .Select(x => $"{x.Command.Name}.{x.Property.Name}")
            .ToList();
        Assert.True(missing.Count == 0,
            "Thiếu [ModelBinder(BinderType = typeof(CommaSeparated…Binder))] (và [JsonConverter(typeof(CommaSeparatedListJsonConverter))] nếu lệnh cũng đi qua body) ở: "
            + string.Join(", ", missing));
    }

    /// <summary>Hàm làm gì: chống cổng mù — phép dò PHẢI thấy các thuộc tính đã biết (Reservation / Declaration / EInvoice Status). Trả về: không (xUnit).</summary>
    [Fact]
    public void PhepDo_ThayCacLenhTimDaBiet()
    {
        var found = QueryListProperties().Select(x => $"{x.Command.Name}.{x.Property.Name}").ToHashSet();
        Assert.Contains("ReservationSearchPagedCommand.Status", found);
        Assert.Contains("DeclarationSearchCommand.Status", found);
        Assert.Contains("EInvoiceSearchPagedCommand.Status", found);
    }
}
