using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using PTCore.Host.Composition;

namespace App.Tests.PMS.Modules.CatalogStamp;

/// <summary>
/// Cấu hình JSON THẬT của MVC ở host (<c>AddAppMvc</c> — Newtonsoft, <c>DateTimeZoneHandling.Local</c>, bộ phân giải của lõi) cho test round-trip mốc khoá lạc quan của đợt A-140:
/// máy chủ trả <c>updatedDate</c> trong DTO ⇒ giao diện gửi lại NGUYÊN chuỗi ở <c>expectedUpdatedDate</c> ⇒ MVC giải mã thành <c>DateTime</c> ⇒ dịch vụ so theo tick phải KHỚP.
/// </summary>
public static class CatalogMvcJson
{
    /// <summary>Thiết lập Newtonsoft của MVC (dựng một lần).</summary>
    public static readonly JsonSerializerSettings Settings = new ServiceCollection()
        .AddLogging()
        .AddAppMvc(isDevelopment: false, projectParts: [])
        .BuildServiceProvider()
        .GetRequiredService<IOptions<Microsoft.AspNetCore.Mvc.MvcNewtonsoftJsonOptions>>().Value.SerializerSettings;

    /// <summary>Hàm làm gì: dựng JSON của DTO như máy chủ trả rồi lấy NGUYÊN chuỗi của một trường ngày (như giao diện nhận). Tham số: <paramref name="dto"/>, <paramref name="field"/> — tên camelCase. Trả về: chuỗi ngày trong JSON.</summary>
    /// <param name="dto">DTO trả về giao diện.</param>
    /// <param name="field">Tên trường camelCase.</param>
    /// <returns>Chuỗi ngày nguyên văn.</returns>
    public static string RawDate(object dto, string field)
    {
        var json = JsonConvert.SerializeObject(dto, Settings);
        var match = Regex.Match(json, $"\"{field}\":\"([^\"]+)\"");
        match.Success.Should().BeTrue($"JSON phải có {field}: {json}");
        return match.Groups[1].Value;
    }

    /// <summary>Hàm làm gì: giải mã thân lệnh như MVC. Tham số: <paramref name="json"/>. Trả về: lệnh.</summary>
    /// <typeparam name="T">Kiểu lệnh.</typeparam>
    /// <param name="json">Thân JSON.</param>
    /// <returns>Lệnh đã giải mã.</returns>
    public static T Read<T>(string json) => JsonConvert.DeserializeObject<T>(json, Settings)!;
}
