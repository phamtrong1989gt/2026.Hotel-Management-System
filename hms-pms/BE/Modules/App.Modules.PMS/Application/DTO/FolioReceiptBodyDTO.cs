namespace App.Modules.PMS.Application.DTO;

/// <summary>Phiếu thanh toán xem trước (R-08-07-3, 6…9): đầu phiếu, mỗi trang một phần (kèm thông tin khách riêng của trang), tổng của phạm vi in. KHÔNG phải hoá đơn: không mẫu số, ký hiệu, số hoá đơn; KHÔNG in số giấy tờ của khách (R-08-07-10).</summary>
public class FolioReceiptBodyDTO
{
    /// <summary>Tên phiếu «PHIẾU THANH TOÁN FOLIO».</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Dòng «Phiếu này không có giá trị hoá đơn».</summary>
    public string Disclaimer { get; set; } = string.Empty;

    /// <summary>Tên khách sạn.</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>Mã đặt phòng (<c>BookingReference</c>).</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>Người đặt.</summary>
    public string OrdererFullName { get; set; } = string.Empty;

    /// <summary>0 = MAIN; còn lại = Id phòng-đơn.</summary>
    public int FolioKey { get; set; }

    /// <summary>Nhãn Folio.</summary>
    public string FolioLabel { get; set; } = string.Empty;

    /// <summary>Mã phòng của phòng-đơn (trống ở MAIN hoặc phòng chưa gán).</summary>
    public string? RoomCode { get; set; }

    /// <summary>Giờ nhận phòng (thực tế nếu đã Check-in, ngược lại giờ đặt) — trống ở MAIN.</summary>
    public DateTime? CheckInTime { get; set; }

    /// <summary>Giờ trả phòng (thực tế nếu đã Check-out, ngược lại giờ đặt) — trống ở MAIN.</summary>
    public DateTime? CheckOutTime { get; set; }

    /// <summary>Trang in; trống = «Tất cả trang».</summary>
    public int? Page { get; set; }

    /// <summary>Ngày giờ in (máy chủ).</summary>
    public DateTime PrintedAt { get; set; }

    /// <summary>Folio chưa có giao dịch hiệu lực — khung hiện <see cref="EmptyMessage"/>, số còn lại 0 và nút IN PHIẾU khoá (R-08-07-17).</summary>
    public bool IsEmpty { get; set; }

    /// <summary>«Folio này chưa có giao dịch» khi <see cref="IsEmpty"/>.</summary>
    public string? EmptyMessage { get; set; }

    /// <summary>Mỗi trang một phần (một phần khi chọn một trang). // R88-OK: tối đa CF-08 (≤ 99) trang của MỘT Folio, dựng để in một lần.</summary>
    public List<FolioReceiptSectionDTO> Sections { get; set; } = [];

    /// <summary>Tổng tiền dịch vụ của phạm vi in (R-08-07-9).</summary>
    public decimal ServiceTotal { get; set; }

    /// <summary>Tổng đã thanh toán của phạm vi in (không gồm công nợ đối tác).</summary>
    public decimal PaidTotal { get; set; }

    /// <summary>Công nợ đối tác của phạm vi in (dòng riêng, không cộng vào đã thanh toán).</summary>
    public decimal ReceivableTotal { get; set; }

    /// <summary>Còn lại (<c>Balance</c>) = tổng <c>Total</c> của phạm vi in.</summary>
    public decimal Balance { get; set; }
}
