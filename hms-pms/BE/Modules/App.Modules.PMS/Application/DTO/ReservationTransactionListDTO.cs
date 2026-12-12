namespace App.Modules.PMS.Application.DTO;

/// <summary>Toàn bộ giao dịch của đơn (GET GetTransactions — B4): danh sách Folio và dòng giao dịch; giao diện tự nhóm Folio → trang và cộng tiền.</summary>
public class ReservationTransactionListDTO
{
    /// <summary>Đơn.</summary>
    public int ReservationId { get; set; }

    /// <summary>Sổ quỹ chung đứng đầu rồi mỗi phòng-đơn theo Id.</summary>
    public List<ReservationFolioDTO> Folios { get; set; } = [];

    /// <summary>Giao dịch, sắp Folio → trang → ngày hệ thống → Id.</summary>
    public List<ReservationTransactionDTO> Items { get; set; } = [];

    /// <summary>Đơn có nhiều giao dịch hơn trần đọc ⇒ danh sách bị cắt.</summary>
    public bool Truncated { get; set; }
}
