using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Cấu hình khai báo lưu trú của MỘT khách sạn (MOD-07 · F-07-05, module #36): hạn khai báo (CF-04), giờ giữ file xuất, năm lưu hồ sơ (CF-25), ngưỡng tuổi không cần số giấy tờ (CF-47), bộ chuyển đổi định dạng.
/// Mỗi khách sạn TỐI ĐA một hàng (<c>UX_StayDeclarationSetting_HotelId</c>); chưa có hàng nghĩa là dùng mặc định; hàng tạo ở lần Lưu đầu; không có thao tác xoá (R-07-05-3).
/// Entity THEO KHÁCH SẠN (<see cref="HotelId"/>): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>. Cột theo <c>_architecture/sql-table/StayDeclarationSetting.sql</c>; không khoá ngoại vật lý (A-60).
/// </summary>
/// <remarks>[Rule] KHÔNG khai giá trị mặc định ở cấu hình EF: 0 là giá trị hợp lệ của <see cref="NoIdAgeThreshold"/> (R-07-05-8) nên EF không được thay bằng <c>DEFAULT</c> của cột.</remarks>
public class StayDeclarationSetting : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — do repository có phạm vi đóng dấu từ ngữ cảnh (A-83), bất biến sau khi tạo (R-07-05-2).</summary>
    public int HotelId { get; set; }

    /// <summary>Giờ hạn trong ngày của khách trong nước, giây 0 (R-07-05-4).</summary>
    public TimeOnly DomesticCutoffTime { get; set; }

    /// <summary>Giờ hạn sáng hôm sau của khách trong nước đến sau giờ hạn trong ngày; PHẢI sớm hơn <see cref="DomesticCutoffTime"/> (R-07-05-9).</summary>
    public TimeOnly DomesticNextDayDeadlineTime { get; set; }

    /// <summary>Số giờ hạn của khách nước ngoài tính từ giờ Check-in thực: 1..72 (R-07-05-5).</summary>
    public int ForeignDeadlineHours { get; set; }

    /// <summary>Số giờ giữ file xuất: 1..24 (R-07-05-6).</summary>
    public int ExportFileRetentionHours { get; set; }

    /// <summary>Số năm lưu hồ sơ khai báo: 1..30 (R-07-05-7).</summary>
    public int RecordRetentionYears { get; set; }

    /// <summary>Ngưỡng tuổi không cần số giấy tờ: 0..18, 0 = không miễn khách nào (R-07-05-8).</summary>
    public int NoIdAgeThreshold { get; set; }

    /// <summary>Mã bộ chuyển đổi định dạng file xuất đã cài; <c>null</c> = bộ mặc định chạy thử (R-07-05-10).</summary>
    [MaxLength(50)]
    public string? FormatCode { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4, A-59) — 0 = Hệ thống.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Ngày sửa gần nhất.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất.</summary>
    public int? UpdatedUser { get; set; }
}
