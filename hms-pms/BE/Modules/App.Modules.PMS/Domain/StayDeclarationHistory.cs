using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Lịch sử đổi trạng thái của hồ sơ khai báo lưu trú (MOD-07, module #37) — CHỈ GHI THÊM, không sửa, không xoá (BR-M07-002, R-07-01-23).
/// Entity THEO KHÁCH SẠN (<see cref="HotelId"/> = khách sạn của hồ sơ): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>.
/// Cột theo <c>_architecture/sql-table/StayDeclarationHistory.sql</c> (AUD2 — chỉ CreatedDate / CreatedUser); <see cref="Detail"/> CHỈ chứa mã, không họ tên / số giấy tờ (R-07-01-45).
/// </summary>
public class StayDeclarationHistory : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — bằng khách sạn của hồ sơ, bất biến.</summary>
    public int HotelId { get; set; }

    /// <summary>Hồ sơ khai báo vừa đổi (<see cref="StayDeclaration.Id"/>); không khoá ngoại vật lý (A-60).</summary>
    public int StayDeclarationId { get; set; }

    /// <summary>Trạng thái trước; trống khi hồ sơ mới tạo hoặc khi sự kiện không đổi trạng thái (EV-25, OBSOLETE…).</summary>
    public EStayDeclarationStatus? FromStatus { get; set; }

    /// <summary>Trạng thái sau (bằng trạng thái hiện tại khi sự kiện không đổi trạng thái).</summary>
    public EStayDeclarationStatus ToStatus { get; set; }

    /// <summary>Nguyên nhân đổi — mã của <c>StayDeclarationTriggers</c> (EV-xx, REFRESH, EXPORT, CONFIRM…); cột SQL là <c>[Trigger]</c>.</summary>
    [MaxLength(50)]
    public string Trigger { get; set; } = string.Empty;

    /// <summary>Lô xuất liên quan (chỉ ở dòng xuất file).</summary>
    public int? ExportId { get; set; }

    /// <summary>Chi tiết — CHỈ mã (mã thiếu, mã lỗi).</summary>
    [MaxLength(200)]
    public string? Detail { get; set; }

    /// <summary>Thời điểm ghi.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người thực hiện; 0 = Hệ thống (A-59).</summary>
    public int CreatedUser { get; set; }
}
