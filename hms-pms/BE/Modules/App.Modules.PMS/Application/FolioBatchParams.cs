using System.Text.Json;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Tham số chung của MỘT lô Folio (F-08-06 tiền phòng, M7 dịch vụ theo số phòng), lưu ở <see cref="BatchOperation.ParamsJson"/> để bản phát lại nói ĐÚNG khoản đã ghi (decisions #105).
/// CHỈ mã kỹ thuật: KHÔNG chứa ghi chú, tên khách hay số tiền.
/// </summary>
public sealed class FolioBatchParams
{
    /// <summary>Mã gán của loại tiền phòng lúc tạo lô (<c>ROOM_DAY</c>…); trống ở lô dịch vụ theo số phòng và lô tạo trước 2026-12-28.</summary>
    public string? BindingCode { get; set; }

    /// <summary>Các mã lượt đã chạy lô, theo thứ tự (mã gốc, rồi mã của từng lần Thử lại / Tiếp tục). Khoá con của dòng là «mã lượt#k.n», nên thiếu mã lượt thì không tìm lại được kết quả của dòng.</summary>
    public List<string> RunIds { get; set; } = [];

    /// <summary>Đọc tham số của lô; cột trống hoặc hỏng ⇒ bộ trống (lô cũ vẫn phát lại được theo mã gốc).</summary>
    /// <param name="json">Giá trị cột <c>ParamsJson</c>.</param>
    /// <returns>Tham số, không bao giờ null.</returns>
    public static FolioBatchParams Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new FolioBatchParams();
        try
        {
            return JsonSerializer.Deserialize<FolioBatchParams>(json) ?? new FolioBatchParams();
        }
        catch (JsonException)
        {
            return new FolioBatchParams();
        }
    }

    /// <summary>Thêm các mã lượt chưa có (không phân biệt hoa thường, như khoá ở CSDL), giữ thứ tự.</summary>
    /// <param name="runIds">Mã lượt cần có.</param>
    /// <returns>Chính bộ tham số này.</returns>
    public FolioBatchParams WithRuns(params string[] runIds)
    {
        foreach (var id in runIds)
        {
            if (!RunIds.Contains(id, StringComparer.OrdinalIgnoreCase))
                RunIds.Add(id);
        }

        return this;
    }

    /// <summary>Chuỗi JSON để lưu vào cột <c>ParamsJson</c>.</summary>
    /// <returns>JSON.</returns>
    public string Write() => JsonSerializer.Serialize(this);
}
