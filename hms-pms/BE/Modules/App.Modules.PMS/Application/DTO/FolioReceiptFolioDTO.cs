namespace App.Modules.PMS.Application.DTO;

/// <summary>Một Folio trong ô chọn của hộp Phiếu thanh toán (R-08-07-4): nhãn «FOLIO [mã] - [mã phòng hoặc MAIN]», trạng thái phòng-đơn (để tô màu) và các trang có giao dịch hiệu lực (KHÔNG có trang 100).</summary>
public class FolioReceiptFolioDTO
{
    /// <summary>0 = sổ quỹ chung (MAIN); còn lại = Id phòng-đơn.</summary>
    public int FolioKey { get; set; }

    /// <summary>Nhãn hiện ở ô chọn.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Trạng thái phòng-đơn (<c>EReservationRoomStatus</c>); trống ở MAIN.</summary>
    public byte? RoomStatus { get; set; }

    /// <summary>Các trang có giao dịch hiệu lực, tăng dần. // R88-OK: tối đa CF-08 (≤ 99) số trang của MỘT Folio.</summary>
    public List<int> Pages { get; set; } = [];
}
