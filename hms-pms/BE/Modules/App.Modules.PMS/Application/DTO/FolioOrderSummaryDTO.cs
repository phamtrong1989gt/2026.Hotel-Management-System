namespace App.Modules.PMS.Application.DTO;

/// <summary>Phần Folio của MỘT dòng danh sách đơn (màn Folio của route <c>folio</c>).</summary>
public class FolioOrderSummaryDTO
{
    /// <summary>Id đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Mã các phòng đã gán của phòng-đơn còn hiệu lực (đơn đã huỷ hết ⇒ của mọi phòng-đơn), xếp theo mã; phòng-đơn chưa gán số phòng không có mặt; hai phòng-đơn cùng một phòng chỉ ghi mã một lần.</summary>
    // R88-OK: phòng-đơn của MỘT đơn — số lượng do một đơn đặt, không phải con 1-N tăng theo thời gian.
    public List<string> RoomCodes { get; set; } = [];

    /// <summary>Số phòng-đơn CHƯA gán số phòng trong cùng tập với <see cref="RoomCodes"/> — không suy được từ số phòng trừ số mã (mã đã gộp trùng).</summary>
    public int UnassignedRooms { get; set; }

    /// <summary>Số Folio còn nợ khi số dư gộp cả đơn KHÔNG nói đủ (có Folio thừa bù trừ); 0 = số dư gộp đã nói đúng.</summary>
    public int HiddenOwingCount { get; set; }

    /// <summary>Tổng tiền còn nợ của các Folio đó; 0 khi <see cref="HiddenOwingCount"/> = 0.</summary>
    public decimal HiddenOwingAmount { get; set; }
}
