namespace App.Modules.PMS.Application.DTO;

/// <summary>Phiếu thanh toán đưa cho khách (R-08-07-3, 6…9): đầu phiếu, mỗi trang một phần (kèm thông tin khách riêng của trang), tổng của phạm vi in. MỌI con số không âm; bản in và khung xem trước dùng chung thân này. KHÔNG phải hoá đơn: không mẫu số, ký hiệu, số hoá đơn; KHÔNG in số giấy tờ của khách (R-08-07-10).</summary>
public class FolioReceiptBodyDTO
{
    /// <summary>Tên phiếu «PHIẾU THANH TOÁN».</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Dòng «Phiếu này không có giá trị hoá đơn».</summary>
    public string Disclaimer { get; set; } = string.Empty;

    /// <summary>Tên khách sạn.</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>Mã đặt phòng (<c>BookingReference</c>).</summary>
    public string BookingReference { get; set; } = string.Empty;

    /// <summary>«Khách hàng»: tên người nhận đã nhập của bill khi in MỘT trang; chưa nhập hoặc in nhiều trang thì là người đặt (R-08-07-6).</summary>
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>Người đặt; phiếu chỉ in thêm dòng này khi khác <see cref="CustomerName"/>.</summary>
    public string OrdererFullName { get; set; } = string.Empty;

    /// <summary>0 = MAIN; còn lại = Id phòng-đơn.</summary>
    public int FolioKey { get; set; }

    /// <summary>Mã phòng của phòng-đơn (trống ở MAIN hoặc phòng chưa gán).</summary>
    public string? RoomCode { get; set; }

    /// <summary>Giờ nhận phòng (thực tế nếu đã Check-in, ngược lại giờ đặt) — trống ở MAIN.</summary>
    public DateTime? CheckInTime { get; set; }

    /// <summary>Giờ trả phòng (thực tế nếu đã Check-out, ngược lại giờ đặt) — trống ở MAIN.</summary>
    public DateTime? CheckOutTime { get; set; }

    /// <summary>Trang in; trống = «Tất cả trang».</summary>
    public int? Page { get; set; }

    /// <summary>Chọn MỘT trang mà Folio còn trang khác: phiếu ghi thêm dòng «Trang» để khách biết đây chưa phải cả phiếu.</summary>
    public bool IsPartial { get; set; }

    /// <summary>Ngày giờ in (máy chủ).</summary>
    public DateTime PrintedAt { get; set; }

    /// <summary>Folio chưa có giao dịch hiệu lực — khung hiện <see cref="EmptyMessage"/> và nút IN PHIẾU khoá (R-08-07-17).</summary>
    public bool IsEmpty { get; set; }

    /// <summary>«Folio này chưa có giao dịch» khi <see cref="IsEmpty"/>.</summary>
    public string? EmptyMessage { get; set; }

    /// <summary>Mỗi trang một phần (một phần khi chọn một trang). // R88-OK: tối đa CF-08 (≤ 99) trang của MỘT Folio, dựng để in một lần.</summary>
    public List<FolioReceiptSectionDTO> Sections { get; set; } = [];

    /// <summary>Phần tổng của phạm vi in, đúng thứ tự in (R-08-07-9); dòng bằng 0 đã bỏ, trừ «Còn phải trả». // R88-OK: tối đa tám dòng.</summary>
    public List<FolioReceiptTotalDTO> Totals { get; set; } = [];

    /// <summary>Phí phục vụ đã nằm trong «Thành tiền» của các dòng dịch vụ.</summary>
    public decimal ServiceFeeAmount { get; set; }

    /// <summary>Thuế đã nằm trong «Thành tiền» của các dòng dịch vụ.</summary>
    public decimal TaxAmount { get; set; }
}
