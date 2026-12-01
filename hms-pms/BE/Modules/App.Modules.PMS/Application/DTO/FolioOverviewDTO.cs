namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Màn Folio của MỘT đơn (M1; R-08-01-4…16): tiêu đề, sáu ô tổng hợp, bảng tổng theo loại dịch vụ, danh sách Folio của trang (10 Folio), ba bộ đếm công tắc dư nợ, thẻ Trang của Folio đang chọn, dải cảnh báo ngày hệ thống trễ.
/// Mọi số tính ra bằng truy vấn tổng hợp ở máy chủ, KHÔNG lưu, KHÔNG tải toàn bộ giao dịch về giao diện.
/// </summary>
public class FolioOverviewDTO
{
    /// <summary>Id đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã đặt phòng.</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Tên đặt phòng.</summary>
    public string? BookingName { get; set; }

    /// <summary>Người đặt.</summary>
    public string OrdererFullName { get; set; } = string.Empty;

    /// <summary>Công tắc tự chuyển sổ quỹ chung (<c>Reservation.AutoMoveToMain</c>, chỉ đọc — R-08-02-9).</summary>
    public bool AutoMoveToMain { get; set; }

    /// <summary>Tổng dư nợ = <c>Balance</c> của đơn (kể cả sổ quỹ chung).</summary>
    public decimal TotalBalance { get; set; }

    /// <summary>Tổng thanh toán (gồm công nợ đối tác, đã trừ hoàn tiền) = số âm của tổng <c>Total</c> giao dịch Payment.</summary>
    public decimal TotalPaid { get; set; }

    /// <summary>Tổng tiền phòng (ROOM_DAY, ROOM_HOUR, EAL_IN, EAL_OUT).</summary>
    public decimal TotalRoom { get; set; }

    /// <summary>Tổng phí huỷ phòng (CANCEL_FEE).</summary>
    public decimal TotalCancelFee { get; set; }

    /// <summary>Tổng đền bù (COMPENSATION).</summary>
    public decimal TotalCompensation { get; set; }

    /// <summary>Tổng dịch vụ sử dụng (Revenue còn lại, kể cả giảm giá âm).</summary>
    public decimal TotalService { get; set; }

    /// <summary>«Trong đó công nợ đối tác» = |tổng <c>Total</c> Receivable|.</summary>
    public decimal PartnerDebt { get; set; }

    /// <summary>Bảng tổng theo loại dịch vụ (mỗi loại có giao dịch một dòng).</summary>
    public List<FolioServiceTypeTotalDTO> ByServiceType { get; set; } = [];

    /// <summary>Tổng số Folio sau lọc (phân trang 10).</summary>
    public int FolioTotal { get; set; }

    /// <summary>Các thẻ Folio của trang hiện tại (sổ quỹ chung đứng đầu, rồi phòng-đơn theo mã tăng dần).</summary>
    public List<FolioCardDTO> Folios { get; set; } = [];

    /// <summary>Số Folio dư nợ bằng 0 (không phụ thuộc ô Tìm và bộ lọc trạng thái — R-08-01-6).</summary>
    public int CountZero { get; set; }

    /// <summary>Số Folio dư nợ nhỏ hơn 0.</summary>
    public int CountNegative { get; set; }

    /// <summary>Số Folio dư nợ lớn hơn 0.</summary>
    public int CountPositive { get; set; }

    /// <summary>Số bill của đơn đã có thông tin khách nhập tay (G5, A-111) — để mục «Xoá thông tin khách của đơn» khoá đúng khi bằng 0.</summary>
    public int BillsWithInfoCount { get; set; }

    /// <summary>Folio đang chọn (0 = MAIN) hoặc trống khi không còn Folio sau lọc.</summary>
    public int? SelectedFolioKey { get; set; }

    /// <summary>Thẻ Trang của Folio đang chọn: trang 1..MaxPage (mỗi bill) và trang 100 khi có.</summary>
    public List<FolioPageTabDTO> Pages { get; set; } = [];

    /// <summary>Số trang tối đa hiện hành (CF-08).</summary>
    public int MaxPage { get; set; }

    /// <summary>Ngày hệ thống D (VW-01); trống khi khách sạn chưa có.</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Số ngày ngày hệ thống trễ so với hôm nay khi từ 2 ngày trở lên (R-08-01-16); 0 = không hiện dải.</summary>
    public int DelayDays { get; set; }
}
