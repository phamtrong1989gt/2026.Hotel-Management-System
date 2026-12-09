using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Hồ sơ kèm hạn khai báo tính TẠI CSDL (A-130 mục 5): hạn kiểu Việt Nam, hạn kiểu nước ngoài, loại (0 Việt Nam · 1 Nước ngoài · 2 Chưa có khách · 3 Chưa xác định), hạn áp dụng, diện miễn quá hạn (R-07-04-11).
/// Lớp chiếu của truy vấn EF — chỉ dùng trong <see cref="StayDeclarationRepository"/> và kết quả trả về.
/// </summary>
public sealed class StayDeclarationDeadlineRow
{
    /// <summary>Hồ sơ.</summary>
    public StayDeclaration Row { get; set; } = null!;

    /// <summary>Hạn theo quy tắc khách Việt Nam (R-07-04-4).</summary>
    public DateTime? Domestic { get; set; }

    /// <summary>Hạn theo quy tắc khách nước ngoài (R-07-04-5).</summary>
    public DateTime? Foreign { get; set; }

    /// <summary>0 Việt Nam · 1 Nước ngoài · 2 Chưa có khách · 3 Chưa xác định (quốc tịch không tra được).</summary>
    public int Kind { get; set; }

    /// <summary>Hạn áp dụng (trống = chưa xác định).</summary>
    public DateTime? Deadline { get; set; }

    /// <summary>Diện không tính quá hạn (R-07-04-11).</summary>
    public bool Exempt { get; set; }
}
