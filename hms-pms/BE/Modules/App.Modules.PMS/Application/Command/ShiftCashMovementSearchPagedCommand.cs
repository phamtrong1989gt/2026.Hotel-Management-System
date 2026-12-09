using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tìm kiếm phân trang bảng «Khoản của ca» (GET SearchPaged; M1 tab 1; R-10-08-24 / 26): CHỈ khoản của ca chưa đóng của chính người dùng (máy chủ tự xác định ca, KHÔNG nhận <c>ShiftId</c> / <c>HotelId</c>).</summary>
public class ShiftCashMovementSearchPagedCommand : BaseSearchPagedCommand
{
    /// <summary>Lọc loại (0 Nộp két · 1 Chi tiền mặt); trống = tất cả.</summary>
    public byte? Type { get; set; }

    /// <summary>Lọc trạng thái xác nhận (0 Chờ · 1 Đã xác nhận · 2 Bị từ chối); trống = tất cả.</summary>
    public byte? ApprovalStatus { get; set; }

    /// <summary>Giờ ghi từ ngày (gồm đầu mút).</summary>
    public DateOnly? CreatedDateFrom { get; set; }

    /// <summary>Giờ ghi đến ngày (gồm đầu mút).</summary>
    public DateOnly? CreatedDateTo { get; set; }
}
