using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Ca làm việc (MOD-10 · F-10-01…) — bảng DO MODULE KHÁC SỞ HỮU (module #26 Shift); ở module Danh mục ca (#25) chỉ là mô hình CHỈ ĐỌC TỐI THIỂU để ĐẾM <c>ShiftDefinitionId</c> (cột «Số ca làm việc đã chọn», hộp xác nhận <c>ConfirmUsed</c> — R-10-09-12 / 13; luật B1–B2).
/// KHÔNG có controller, dịch vụ, DTO ở đây; chức năng KHÔNG ghi cột nào của <c>Shift</c> (R-10-09-14). Entity THEO KHÁCH SẠN (<see cref="HotelId"/>): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>.
/// Chỉ ba cột cần thiết; module #26 sẽ bổ sung đủ cột theo <c>_architecture/sql-table/Shift.sql</c> và sở hữu bảng (không ghi đè phần đã có).
/// </summary>
public class Shift : IAggregateRoot, IHotelScoped
{
    /// <summary>Khoá chính (IDENTITY).</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn (A-10) — bất biến sau khi tạo (BR-M10-001).</summary>
    public int HotelId { get; set; }

    /// <summary>Ca định nghĩa chọn lúc Mở ca (<see cref="ShiftDefinition.Id"/>, cùng khách sạn); trống khi mở ca không chọn; bất biến sau Mở ca (BR-M10-113). Chỉ mục <c>IX_Shift_HotelId_ShiftDefinitionId</c> phục vụ đếm (DC-12).</summary>
    public int? ShiftDefinitionId { get; set; }
}
