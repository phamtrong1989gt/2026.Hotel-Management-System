using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Common;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Ca định nghĩa (MOD-10 · F-10-09) — danh mục ca (Sáng · Chiều · Đêm …) của MỘT khách sạn: tên + khoảng giờ + thứ tự, dùng làm NHÃN và GỢI Ý theo giờ khi Mở ca (F-10-01); KHÔNG phải lịch phân ca (OQ-M10-044, R-10-09-3 / 23).
/// Entity THEO KHÁCH SẠN (A-10, A-84): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; KHÔNG <c>[CategorySql]</c> / cache danh mục. <c>HotelId</c> do máy chủ gán từ vai trò đang dùng (A-83), bất biến (R-10-09-2).
/// <para>Luồng chính: thêm / sửa (Tên duy nhất THEO KHÁCH SẠN không phân biệt hoa thường, tính cả Ngừng dùng — R-10-09-5; giờ HH:mm, khác nhau; Thứ tự 0..9999), Ngừng dùng / Dùng lại (KHÔNG xoá — R-10-09-3). Cột TÍNH RA khi đọc (KHÔNG lưu): <c>IsOvernight</c> (R-10-09-7), <c>UsedCount</c> (R-10-09-12).
/// <see cref="UpdatedDate"/> KHÔNG null: bằng <see cref="CreatedDate"/> khi tạo, đổi ở MỖI lần ghi — là mốc <c>ExpectedUpdatedDate</c> của khoá lạc quan (R-10-09-16).</para>
/// Phụ thuộc: <see cref="Shift"/> (chỉ đọc, để đếm <c>ShiftDefinitionId</c>). Nguồn DDL: <c>_architecture/sql-table/ShiftDefinition.sql</c>.
/// </summary>
public class ShiftDefinition : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY); cũng là «mã» tăng dần ở thứ tự mặc định cuối cùng (R-10-09-9).</summary>
    [SearchDefaultSort(order: 3, direction: "asc")]
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — repository đặt từ ngữ cảnh khi thêm (giá trị client gửi bị bỏ), bất biến sau khi tạo (R-10-09-2, BR-M10-107).</summary>
    public int HotelId { get; set; }

    /// <summary>Tên ca — bắt buộc, 1..100 ký tự sau khi bỏ khoảng trắng đầu / cuối; duy nhất THEO KHÁCH SẠN không phân biệt hoa thường, kể cả Ngừng dùng (R-10-09-4 / 5, BR-M10-108).</summary>
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Giờ bắt đầu — giờ Việt Nam UTC+7, 00:00..23:59, giây luôn 0 (cột <c>time(0)</c>; R-10-09-6, BR-M10-109). Khoảng giờ của ca là [<see cref="StartTime"/>, <see cref="EndTime"/>) (R-10-09-8).</summary>
    [SearchDefaultSort(order: 2, direction: "asc")]
    public TimeOnly StartTime { get; set; }

    /// <summary>Giờ kết thúc — khác <see cref="StartTime"/>; nhỏ hơn <see cref="StartTime"/> nghĩa là ca qua nửa đêm (R-10-09-6 / 7, BR-M10-109).</summary>
    public TimeOnly EndTime { get; set; }

    /// <summary>Trạng thái: <c>true</c> = Đang dùng (mặc định khi thêm), <c>false</c> = Ngừng dùng; CHỈ đổi bằng lệnh Ngừng dùng / Dùng lại (R-10-09-10, BR-M10-111).</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Thứ tự — số nguyên 0..9999, cho phép trùng giữa các ca; thứ tự sắp dùng chung của danh sách và ô chọn ca của Mở ca (R-10-09-9, BR-M10-110). Tên cột SQL là từ khoá T-SQL ⇒ <c>[Order]</c>.</summary>
    [SearchDefaultSort(order: 1, direction: "asc")]
    public int Order { get; set; }

    /// <summary>Ngày tạo (AUD4, A-59) — giờ Việt Nam UTC+7.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo (AUD4).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Thời điểm ghi gần nhất — KHÔNG null: bằng <see cref="CreatedDate"/> khi tạo, đổi ở mỗi lần sửa / ngừng dùng / dùng lại (R-10-09-16 / 18; lệch AUD4 dev đã duyệt).</summary>
    public DateTime UpdatedDate { get; set; }

    /// <summary>Người sửa gần nhất — trống cho tới lần ghi đầu tiên sau khi tạo (R-10-09-18).</summary>
    public int? UpdatedUser { get; set; }
}
