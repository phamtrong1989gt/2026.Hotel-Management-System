namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Khối «Điều kiện trả phòng» trên thẻ Folio (M24; F-08-09 R-08-09-67, 68): số dư từng bill của Folio, <c>Balance</c> của đơn, trạng thái đủ tiền phòng và các vướng nếu Check-out (phòng-đơn đang ở, GATE-03) hoặc huỷ / NoShow (phòng-đơn Booked, GATE-04) NGAY BÂY GIỜ.
/// CHỈ ĐỌC, chỉ để tham khảo: Check-out thật chạy cổng từ đầu ở module Đặt phòng.
/// </summary>
public class FolioCheckoutConditionDTO
{
    /// <summary>Khối áp dụng: Folio phòng của phòng-đơn Booked hoặc Checkin; false cho MAIN và phòng-đơn nhóm Cuối.</summary>
    public bool Applicable { get; set; }

    /// <summary>Vì sao không áp dụng.</summary>
    public string? NotApplicableReason { get; set; }

    /// <summary>Cổng đã chạy: <c>GATE-03</c> (Check-out) hoặc <c>GATE-04</c> (huỷ / NoShow).</summary>
    public string Gate { get; set; } = string.Empty;

    /// <summary>Id phòng-đơn của Folio.</summary>
    public int ReservationRoomId { get; set; }

    /// <summary>Trạng thái phòng-đơn (<c>EReservationRoomStatus</c>).</summary>
    public byte RoomStatus { get; set; }

    /// <summary><c>Balance</c> của đơn (tổng mọi Folio).</summary>
    public decimal OrderBalance { get; set; }

    /// <summary>Số dư từng bill của Folio (không gồm trang 100). // R88-OK: các bill của MỘT Folio (tối đa CF-08 trang), tính toán để hiện khối, không phải danh sách con.</summary>
    public List<FolioBillDTO> Bills { get; set; } = [];

    /// <summary>Số bill của ĐƠN chưa được đọc vì vượt trần số trang (<c>MaxCheckoutBillPages</c> × 100); 0 = đã đọc hết. FE hiện «Còn [M] bill chưa hiện» khi &gt; 0.</summary>
    public int MoreBillCount { get; set; }

    /// <summary>Đã ghi đủ tiền phòng (GATE-03; luôn true với GATE-04).</summary>
    public bool RoomFeeEnough { get; set; }

    /// <summary>Các ngày (đêm) còn thiếu tiền phòng khi thuê ngày. // R88-OK: các đêm của MỘT phòng-đơn còn thiếu tiền phòng, tính toán.</summary>
    public List<DateTime> MissingNights { get; set; } = [];

    /// <summary>Các vướng (rỗng nếu đạt). // R88-OK: vướng tính toán của một lần kiểm, không phải danh sách con.</summary>
    public List<FolioGateIssueDTO> Issues { get; set; } = [];

    /// <summary>Có ít nhất một vướng mức <c>Block</c> (Check-out / huỷ sẽ bị chặn).</summary>
    public bool HasBlock { get; set; }

    /// <summary>Ngày hệ thống lúc kiểm.</summary>
    public DateTime? SystemDate { get; set; }
}
