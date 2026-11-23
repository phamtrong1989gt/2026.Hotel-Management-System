using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Một khoá phòng (SearchPaged / Export / kết quả Đóng; R-02-06-28). Ba cột <see cref="EffectiveFrom"/> · <see cref="EffectiveTo"/> · <see cref="IsOverdue"/> + <see cref="State"/> là cột TÍNH RA khi đọc (KHÔNG lưu — R-02-06-22 / 23) bằng <c>RoomBlockRules</c>
/// và là HỢP ĐỒNG cho MOD-05 / MOD-06 (MOD-02 là chủ duy nhất của định nghĩa). Không có <c>HotelId</c> (suy từ vai trò).
/// </summary>
public class RoomBlockDTO
{
    /// <summary>Id khoá.</summary>
    public int Id { get; set; }

    /// <summary>Phòng bị khoá.</summary>
    public int RoomId { get; set; }

    /// <summary>Loại khoá.</summary>
    public ERoomBlockType Type { get; set; }

    /// <summary>Lý do.</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>Ngày bắt đầu (00:00).</summary>
    public DateTime StartDate { get; set; }

    /// <summary>Ngày cuối khoá dự kiến — chỉ có ở <c>OutOfOrder</c>.</summary>
    public DateTime? PlannedEndDate { get; set; }

    /// <summary>Ngày cuối khoá thực tế — trống = đang hiệu lực.</summary>
    public DateTime? ActualEndDate { get; set; }

    /// <summary>TÍNH RA: <see cref="ERoomBlockState.Closed"/> khi đã có <see cref="ActualEndDate"/>, ngược lại <see cref="ERoomBlockState.Open"/> (nuôi cột Trạng thái + chip).</summary>
    public ERoomBlockState State { get; set; }

    /// <summary>TÍNH RA (R-02-06-22): ngày của <see cref="StartDate"/>.</summary>
    public DateTime EffectiveFrom { get; set; }

    /// <summary>TÍNH RA (R-02-06-22): đầu mút NỬA MỞ — ngày đầu tiên khoá không còn hiệu lực; trống = hiệu lực tới khi đóng.</summary>
    public DateTime? EffectiveTo { get; set; }

    /// <summary>TÍNH RA (R-02-06-23): chưa đóng và ngày cuối dự kiến đã qua (nhãn «Quá hạn dự kiến»); khoá vẫn hiệu lực tới khi đóng.</summary>
    public bool IsOverdue { get; set; }

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo — với khoá do GIA HẠN là người gia hạn (R-02-06-21).</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người tạo (tên hiển thị).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Ngày đóng khoá (trống tới khi đóng).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người đóng khoá.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Người đóng khoá (tên hiển thị).</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }
}
