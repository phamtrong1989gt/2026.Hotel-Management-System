using System.Reflection;
using App.Modules.PMS.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// A-243 (B01): số giấy tờ của khách KHÔNG được nằm trên địa chỉ — nhật ký máy chủ web / proxy ghi cả chuỗi truy vấn. Ba lớp canh: (1) mọi API đọc bằng GET của phần mềm không nhận tham số tên số giấy tờ;
/// (2) API GET trả về dòng có số giấy tờ thì không nhận ô chữ tìm chung (từ khoá có thể là số giấy tờ); (3) các API tìm khách đã biết chỉ nhận qua THÂN lệnh POST.
/// Ngoại lệ có lý do: <see cref="AdvancedReads"/> — lõi chỉ nhận bộ lọc nâng cao ở GET; hai action đó TỪ CHỐI ô mang số giấy tờ (CustomerAdvancedFilterTests canh).
/// </summary>
public sealed class PersonalDataNotInUrlTests
{
    private static readonly string[] SensitiveNames = ["Identification", "IdentityNumber", "CardKeyword", "CardNumber", "Passport"];

    /// <summary>Tên tham số của ô chữ tìm chung.</summary>
    private static readonly string[] FreeTextNames = ["key", "keyword", "search", "term", "text", "q"];

    /// <summary>Đường GET được phép dùng lệnh tìm khách vì tự từ chối ô mang số giấy tờ.</summary>
    private static readonly string[] AdvancedReads = ["CustomerController.AdvancedSearchPaged", "CustomerController.AdvancedCount"];

    /// <summary>Ô chữ trả dòng có số giấy tờ (đã che) nhưng KHÔNG so số giấy tờ — chỉ họ tên / mã đặt phòng (StayDeclarationRepository.Search; ô ghi rõ «Tên / mã đặt»).</summary>
    private static readonly string[] FreeTextWithoutCard =
        ["DeclarationController.SearchPaged", "DeclarationController.SearchExportable", "DeclarationController.SearchProcessing", "DeclarationController.SearchOverdue"];

    /// <summary>API tìm khách bằng ô chữ chung — tên tham số không nói lên nội dung nên phải khai tay.</summary>
    private static readonly (Type Controller, string Action)[] GuestSearches =
    [
        (typeof(CustomerController), "SearchPaged"),
        (typeof(CustomerController), "Count"),
        (typeof(CustomerController), "FindDuplicates"),
        (typeof(ReservationController), "SearchCustomers"),
        (typeof(ReservationController), "SearchGuestCustomers"),
    ];

    [Fact]
    public void ApiGet_KhongNhanThamSoSoGiayTo()
    {
        var gets = Gets();
        gets.Count.Should().BeGreaterThan(100, "phải thật sự quét được các API đọc");

        var bad = gets.SelectMany(m => m.GetParameters().SelectMany(p => Names(p)).Where(IsSensitive).Select(n => $"{NameOf(m)}: {n}")).ToList();
        bad.Where(x => !AdvancedReads.Any(a => x.StartsWith(a + ":", StringComparison.Ordinal))).Should().BeEmpty("số giấy tờ phải đi trong thân lệnh POST");
        AdvancedReads.Should().OnlyContain(a => bad.Any(x => x.StartsWith(a + ":", StringComparison.Ordinal)), "ngoại lệ không còn dùng thì gỡ khỏi danh sách");
    }

    [Fact]
    public void ApiGet_TraDongCoSoGiayTo_KhongNhanOChuTimChung()
    {
        var rows = Gets().Where(m => RowType(m.ReturnType) is { } row && row.GetProperties().Any(p => IsSensitive(p.Name))).ToList();
        rows.Should().NotBeEmpty("phải thật sự nhận ra API trả dòng có số giấy tờ");

        var known = FreeTextWithoutCard.Append("CustomerController.AdvancedSearchPaged").ToList();   // AdvancedCount chỉ trả số đếm
        var found = rows.Where(m => m.GetParameters().SelectMany(p => Names(p)).Any(n => FreeTextNames.Contains(n, StringComparer.OrdinalIgnoreCase))).Select(NameOf).ToList();
        found.Should().BeEquivalentTo(known, "ô chữ tìm chung có thể mang số giấy tờ ⇒ dùng POST; ngoại lệ phải còn thật và có lý do");
    }

    [Fact]
    public void ApiTimKhach_ChiNhanQuaThanPost()
    {
        foreach (var (controller, action) in GuestSearches)
        {
            var methods = controller.GetMethods().Where(m => m.GetCustomAttributes<HttpMethodAttribute>(true).Any(a => a.Template == action)).ToList();
            var method = methods.Should().ContainSingle($"{controller.Name}/{action} chỉ có MỘT đường").Subject;
            method.GetCustomAttributes<HttpMethodAttribute>(true).SelectMany(a => a.HttpMethods).Should().Equal(["POST"], $"{controller.Name}/{action}");
            method.GetParameters().Where(p => p.GetCustomAttribute<FromQueryAttribute>() != null).Should().BeEmpty($"{controller.Name}/{action} không nhận gì trên địa chỉ");
            method.GetParameters().Should().ContainSingle(p => p.GetCustomAttribute<FromBodyAttribute>() != null);
        }
    }

    /// <summary>Mọi action đọc bằng GET của phần mềm.</summary>
    private static List<MethodInfo> Gets() => typeof(CustomerController).Assembly.GetTypes()
        .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
        .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance))
        .Where(m => m.GetCustomAttributes<HttpMethodAttribute>(true).Any(a => a.HttpMethods.Contains("GET")))
        .ToList();

    private static string NameOf(MethodInfo method) => $"{method.DeclaringType!.Name}.{method.Name}";

    private static bool IsSensitive(string name) => SensitiveNames.Any(s => name.Contains(s, StringComparison.OrdinalIgnoreCase));

    /// <summary>Kiểu dòng trong cùng của kiểu trả về (bóc Task, phong bì, danh sách).</summary>
    private static Type? RowType(Type type)
    {
        while (type.IsGenericType)
            type = type.GetGenericArguments()[0];
        return type.Namespace?.StartsWith("App.", StringComparison.Ordinal) == true ? type : null;
    }

    /// <summary>Tên tham số và tên thuộc tính của kiểu tham số (một tầng — lệnh tìm là kiểu phẳng).</summary>
    private static IEnumerable<string> Names(ParameterInfo parameter)
    {
        yield return parameter.Name ?? string.Empty;
        if (parameter.ParameterType.IsClass && parameter.ParameterType != typeof(string) && parameter.ParameterType.Namespace?.StartsWith("App.", StringComparison.Ordinal) == true)
            foreach (var property in parameter.ParameterType.GetProperties())
                yield return property.Name;
    }
}
