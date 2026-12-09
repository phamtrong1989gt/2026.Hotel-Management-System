namespace App.Modules.PMS.Application.DTO;

/// <summary>Hộp chi tiết giao dịch CHỈ ĐỌC (M2; R-08-01-20): đủ cột, các dòng sản phẩm, <c>ShiftId</c>, người tạo, <c>CreatedDate</c> và giao dịch đối ứng khi có liên kết huỷ / điều chỉnh. Không có nút Lưu và Xoá.</summary>
public class FolioTransactionDetailDTO : FolioTransactionDTO
{
    /// <summary>Các dòng sản phẩm. // R88-OK: hộp chi tiết chỉ đọc cần đủ dòng <c>TransactionItem</c> của MỘT giao dịch (bán theo sản phẩm, vài dòng) — không phải danh sách con tăng theo thời gian.</summary>
    public List<FolioItemDTO> Items { get; set; } = [];

    /// <summary>Giao dịch đối ứng: đảo dấu của giao dịch gốc, gốc của giao dịch đảo dấu / điều chỉnh, giao dịch thay thế (R-08-04-42). // R88-OK: tối đa vài mã trỏ nhau.</summary>
    public List<int> RelatedIds { get; set; } = [];

    /// <summary>Hiện «Thay thế [mã cũ]» khi <c>ReferentType</c> là Replace; «Đã được thay bởi [mã mới]» ở giao dịch cũ.</summary>
    public int? ReplacedById { get; set; }

    /// <summary>Tên phòng-đơn của Folio (MAIN hoặc mã phòng).</summary>
    public string FolioName { get; set; } = string.Empty;

    /// <summary>Số lượng CÒN LẠI của giao dịch GỐC sau các dòng điều chỉnh còn hiệu lực (A-111 mục 6a); trống ở giao dịch không phải gốc doanh thu.</summary>
    public decimal? RemainingQuantity { get; set; }

    /// <summary>Thành tiền CÒN LẠI của giao dịch gốc sau các dòng điều chỉnh còn hiệu lực; trống khi không phải gốc doanh thu.</summary>
    public decimal? RemainingTotal { get; set; }

    /// <summary>Chiết khấu theo phần trăm ĐÃ ghi của giao dịch doanh thu (giá trị CŨ cho hộp M14 «Huỷ và ghi lại»; hộp phải gửi lại đủ — review đợt 2); trống ở giao dịch thanh toán.</summary>
    public decimal? DiscountRate { get; set; }

    /// <summary>Chiết khấu theo số tiền ĐÃ ghi của giao dịch doanh thu; trống ở giao dịch thanh toán.</summary>
    public decimal? DiscountPrice { get; set; }

    /// <summary>Mã lý do KHÔNG «Huỷ và ghi lại» được (R-08-04-31); trống = đủ điều kiện (máy chủ vẫn kiểm lại khi ghi).</summary>
    public string? ReplaceBlockCode { get; set; }

    /// <summary>Câu lý do và luồng thay thế tương ứng <see cref="ReplaceBlockCode"/>.</summary>
    public string? ReplaceBlockMessage { get; set; }
}
