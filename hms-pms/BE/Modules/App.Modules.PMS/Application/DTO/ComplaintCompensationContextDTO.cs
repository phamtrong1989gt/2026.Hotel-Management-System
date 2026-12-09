using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Ngữ cảnh mở hộp «Ghi đền bù» (M4; F-13-02 R-13-02-3…10, 13, 15): mốc so-sánh-rồi-ghi, dịch vụ gán <c>COMPENSATION</c>, ngày hệ thống (ngày mong đợi), phòng-đơn và bill của đơn (VW-22), giá trị mặc định;
/// <see cref="BlockCode"/> khác trống ⇒ không mở được hộp (giao diện hiện <see cref="BlockMessage"/>). Số dư chỉ để xem — trần thật do Folio kiểm dưới khoá.
/// </summary>
public class ComplaintCompensationContextDTO
{
    /// <summary>Mã khiếu nại.</summary>
    public int ComplaintId { get; set; }

    /// <summary>Trạng thái khiếu nại (mốc).</summary>
    public EComplaintStatus Status { get; set; }

    /// <summary>Mốc so-sánh-rồi-ghi (UpdatedDate, hoặc CreatedDate).</summary>
    public DateTime ExpectedUpdatedDate { get; set; }

    /// <summary><c>TransactionId</c> hiện tại (mốc).</summary>
    public int? TransactionId { get; set; }

    /// <summary>Đã gán dịch vụ <c>COMPENSATION</c> đang Sử dụng.</summary>
    public bool ServiceConfigured { get; set; }

    /// <summary>Tên dịch vụ đền bù.</summary>
    public string? ServiceName { get; set; }

    /// <summary>Giá mặc định của dịch vụ (chỉ khi lớn hơn 0 — R-13-02-13).</summary>
    public decimal? DefaultPrice { get; set; }

    /// <summary>Ngày hệ thống (VW-01) — gửi lại làm <c>ExpectedDate</c>.</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Đơn tự chuyển giao dịch về sổ quỹ chung (VW-04).</summary>
    public bool AutoMoveToMain { get; set; }

    // R88-OK: phòng-đơn của MỘT đơn (số phòng của đơn có trần nghiệp vụ), chỉ đọc
    /// <summary>Phòng-đơn của đơn (mọi trạng thái — chọn phòng liên quan; Folio chịu ghi chỉ lấy nhóm Giữ chỗ / Đang ở).</summary>
    public List<ComplaintRoomDTO> Rooms { get; set; } = [];

    // R88-OK: VW-22 một trang tối đa 100 bill của MỘT đơn
    /// <summary>Các bill có giao dịch hiệu lực của đơn (VW-22; trần 100 bill).</summary>
    public List<ComplaintBillDTO> Bills { get; set; } = [];

    /// <summary>Phòng liên quan mặc định (R-13-02-8).</summary>
    public int? DefaultUseReservationRoomId { get; set; }

    /// <summary>Folio mặc định (R-13-02-9; trống = sổ quỹ chung).</summary>
    public int? DefaultFolioReservationRoomId { get; set; }

    /// <summary>Trang mặc định (R-13-02-10).</summary>
    public int? DefaultPage { get; set; }

    /// <summary>Mã chặn mở hộp (COMPLAINT_CLOSED · COMPENSATION_EXISTS · COMPENSATION_NOT_CONFIGURED · RESERVATION_ENDED · RESERVATION_STATE_UNKNOWN); trống = mở được.</summary>
    public string? BlockCode { get; set; }

    /// <summary>Thông điệp chặn.</summary>
    public string? BlockMessage { get; set; }
}
