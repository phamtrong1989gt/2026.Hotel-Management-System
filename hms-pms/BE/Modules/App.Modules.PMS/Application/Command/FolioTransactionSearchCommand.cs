using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đọc bảng giao dịch của MỘT Folio và MỘT trang (GET SearchTransactions; R-08-01-10, 11): phân trang, lọc và đếm ở máy chủ, 50 dòng mỗi trang (tối đa 100); KHÔNG có truy vấn trả toàn bộ giao dịch của đơn.</summary>
public class FolioTransactionSearchCommand : BaseSearchPagedCommand
{
    /// <summary>Id đơn (bắt buộc).</summary>
    public int ReservationId { get; set; }

    /// <summary>Folio: 0 = sổ quỹ chung (MAIN), số khác = Id phòng-đơn.</summary>
    public int FolioKey { get; set; }

    /// <summary>Trang (bill) 1..100 (mặc định 1).</summary>
    public int? Page { get; set; }

    /// <summary>Lọc theo phòng-đơn phát sinh.</summary>
    public int? UseReservationRoomId { get; set; }

    /// <summary>Lọc theo dịch vụ.</summary>
    public int? ServiceId { get; set; }

    /// <summary>Từ ngày hệ thống (gồm cả đầu).</summary>
    public DateTime? DateFrom { get; set; }

    /// <summary>Đến ngày hệ thống (gồm cả đầu).</summary>
    public DateTime? DateTo { get; set; }
}
