namespace App.Modules.PMS.Application.DTO;

/// <summary>Một thẻ Folio của đơn (R-08-01-4): sổ quỹ chung (<c>FolioKey</c> 0, nhãn MAIN) hoặc một phòng-đơn; <c>Balance</c> tính ra từ giao dịch, không lưu (R-08-01-7).</summary>
public class FolioCardDTO
{
    /// <summary>0 = sổ quỹ chung (MAIN), số khác = Id phòng-đơn (mã Folio).</summary>
    public int FolioKey { get; set; }

    /// <summary>Mã Folio hiện ở thẻ: MAIN hoặc Id phòng-đơn.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Mã phòng; trống ở MAIN và khi phòng-đơn chưa gán phòng.</summary>
    public string? RoomCode { get; set; }

    /// <summary>Trạng thái phòng-đơn (<c>EReservationRoomStatus</c>); trống ở MAIN.</summary>
    public byte? RoomStatus { get; set; }

    /// <summary>Số dư (DN): dương khách còn nợ, âm khách thừa tiền, 0 sạch.</summary>
    public decimal Balance { get; set; }

    /// <summary>Folio đã đóng sổ (R-08-01-38) — nút ghi khoá.</summary>
    public bool IsClosed { get; set; }

    /// <summary>Tiền dịch vụ trừ tiền đã trả ĐÍNH phòng này (dương = còn thiếu, âm = thu thừa; sổ quỹ chung = 0) — mặc định của ô «Trả cho phòng» (R-08-03-41).</summary>
    public decimal RoomDue { get; set; }
}
