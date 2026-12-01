using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Truy vấn Phiếu thanh toán Folio (GET ReceiptView; F-08-07 R-08-07-1…17, M20): danh sách Folio của đơn kèm trang có giao dịch; khi có <see cref="FolioKey"/> thì kèm phiếu xem trước. CHỈ ĐỌC.</summary>
public class FolioReceiptQuery
{
    /// <summary>Id đơn.</summary>
    [Required(ErrorMessage = "Vui lòng chọn đơn")]
    public int ReservationId { get; set; }

    /// <summary>Folio cần dựng phiếu: 0 = sổ quỹ chung (MAIN), còn lại = Id phòng-đơn; trống = chỉ trả danh sách Folio (R-08-07-4).</summary>
    public int? FolioKey { get; set; }

    /// <summary>Trang cần in; trống = «Tất cả trang» (R-08-07-4). Trang không có giao dịch hiệu lực hoặc 100 bị từ chối.</summary>
    public int? Page { get; set; }
}
