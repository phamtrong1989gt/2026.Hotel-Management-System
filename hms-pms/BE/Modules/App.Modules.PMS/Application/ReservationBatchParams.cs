using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Tham số chung của MỘT lô MOD-06, lưu ở <c>BatchOperation.ParamsJson</c> (A-137 mục 3) để Thử lại / Tiếp tục không bắt nhập lại.
/// KHÔNG chứa họ tên, số giấy tờ, ngày sinh hay nội dung dòng tệp (R-06-13-19, R-06-11-36) — lô nhập chỉ giữ khoá tệp tạm + chính sách.
/// </summary>
public sealed class ReservationBatchParams
{
    /// <summary>Giờ rời thực chung (Check-out).</summary>
    public DateTime? ActualCheckOutTime { get; set; }

    /// <summary>Giờ nhận thực tế chung (Check-in lô — decisions #101).</summary>
    public DateTime? ActualCheckInTime { get; set; }

    /// <summary>Lý do sửa giờ rời thực.</summary>
    public string? ActualCheckOutChangeReason { get; set; }

    /// <summary>Lý do chung (Huỷ / NoShow; rời sớm / rút ngày trả).</summary>
    public string? Reason { get; set; }

    /// <summary>Ngày trả mới (Đổi ngày trả).</summary>
    public DateTime? NewCheckOutDate { get; set; }

    /// <summary>Phí huỷ nhập theo phòng-đơn (Huỷ / NoShow).</summary>
    public Dictionary<int, decimal> Fees { get; set; } = [];

    /// <summary>Dòng «Thêm nhiều phòng» đã TRẢI theo số lượng — phần tử thứ i là dòng lô <c>ItemNo</c> = i + 1.</summary>
    public List<ReservationBatchAddRoomLine> AddRoomLines { get; set; } = [];

    /// <summary>Phòng gán theo phòng-đơn (Xếp phòng tự động).</summary>
    public Dictionary<int, int> Assignments { get; set; } = [];

    /// <summary>Phòng-đơn có cảnh báo mềm ĐÃ được xác nhận (dòng phát sinh cảnh báo MỚI lúc chạy ⇒ CAN_XAC_NHAN_LAI — R-06-11-31).</summary>
    public List<int> AcknowledgedRooms { get; set; } = [];

    /// <summary>Chính sách trùng (Nhập danh sách khách).</summary>
    public ECustomerDuplicatePolicy? DuplicatePolicy { get; set; }

    /// <summary>Khoá tệp tạm (Nhập danh sách khách).</summary>
    public string? FileKey { get; set; }

    /// <summary>Trạng thái phòng-đơn đọc lúc xác nhận (Nhập danh sách khách — <c>ExpectedStatus</c>, R-06-13-24).</summary>
    public Dictionary<int, EReservationRoomStatus> ExpectedStatuses { get; set; } = [];
}
