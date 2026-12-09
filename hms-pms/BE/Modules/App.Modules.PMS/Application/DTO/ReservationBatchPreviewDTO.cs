using App.Modules.PMS.Application.Command;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả xem trước lô (M06-F11-PREVIEW): từng dòng + khối cảnh báo gộp MỘT lần cho cả lô (R-06-11-23). Không ghi gì.</summary>
public class ReservationBatchPreviewDTO
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đặt phòng (hộp lô nêu để xác nhận đúng việc — R-06-11-5).</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Loại thao tác.</summary>
    public EReservationBatchOperation OperationType { get; set; }

    /// <summary>Ngày hệ thống lúc xem trước (thành <c>ExpectedDate</c> khi xác nhận).</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Đã gán dịch vụ <c>CANCEL_FEE</c> (R-06-11-15).</summary>
    public bool HasCancelFeeBinding { get; set; }

    /// <summary>Lý do chung bắt buộc (R-06-11-13 / 11).</summary>
    public bool ReasonRequired { get; set; }

    /// <summary>Các dòng.</summary>
    public List<ReservationBatchPreviewRowDTO> Rows { get; set; } = [];

    /// <summary>Khối cảnh báo gộp (mỗi câu một lần).</summary>
    public List<string> Warnings { get; set; } = [];

    /// <summary>Số dòng chạy được (Hợp lệ + Cảnh báo).</summary>
    public int RunnableCount { get; set; }
}
