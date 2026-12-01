namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Hộp Phiếu thanh toán Folio (M20; F-08-07 R-08-07-1…17): danh sách Folio của đơn (sổ quỹ chung MAIN luôn có) kèm các trang CÓ giao dịch hiệu lực, và — khi đã chọn Folio — phiếu xem trước. CHỈ ĐỌC; số liệu là bản đọc lúc xem (R-08-07-2).
/// </summary>
public class FolioReceiptDTO
{
    /// <summary>Các Folio của đơn để chọn (MAIN đứng đầu rồi phòng-đơn theo Id). // R88-OK: danh sách TÍNH TOÁN các Folio của MỘT đơn (một dòng mỗi phòng-đơn), không phải danh sách con tăng theo thời gian.</summary>
    public List<FolioReceiptFolioDTO> Folios { get; set; } = [];

    /// <summary>Phiếu xem trước của Folio / trang đã chọn; trống khi chưa chọn Folio (nút IN PHIẾU khoá — R-08-07-4).</summary>
    public FolioReceiptBodyDTO? Body { get; set; }
}
