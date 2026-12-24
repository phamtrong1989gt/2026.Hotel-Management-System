namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả lô của Folio (F-08-06 K14 và M7 K13; DC-13, SM-09): bảng từng dòng + dải tóm tắt. <c>ResultCode</c> = <c>OK</c> (lô vừa chạy) · <c>ERR-DUP</c> (gửi lại lô đã xong — bảng cũ) · <c>ERR-DAY</c> (lô dừng do đổi ngày, Status vẫn true)
/// · <c>BATCH_RUNNING</c> · mã từ chối hình dạng. Kết quả lô nằm ở <c>BatchOperation</c> / <c>BatchOperationItem</c>, KHÔNG lưu ở <c>CommandRequest</c> (mỗi DÒNG có khoá con «RequestId#k.n» riêng).
/// </summary>
public class FolioBatchResultDTO : ICommandRequestResult
{
    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = string.Empty;

    /// <summary>Mã chống lặp GỐC của lô (để Thử lại / Tiếp tục).</summary>
    public string? BatchRequestId { get; set; }

    /// <summary>Trạng thái gộp (SM-09): 1 Đang chạy · 2 Hoàn tất · 3 Hoàn tất có lỗi · 4 Dừng do ERR-DAY; xem trước = 0.</summary>
    public byte Status { get; set; }

    /// <summary>Ngày hệ thống của lô.</summary>
    public DateTime? ExpectedDate { get; set; }

    /// <summary>Số lô con.</summary>
    public int BatchCount { get; set; }

    /// <summary>Các dòng.</summary>
    public List<FolioBatchRowDTO> Rows { get; set; } = [];

    /// <summary>Đã ghi / hợp lệ (xem trước).</summary>
    public int CountProcessed { get; set; }

    /// <summary>Bỏ qua (trùng, cần xác nhận lại).</summary>
    public int CountSkipped { get; set; }

    /// <summary>Lỗi / Chặn (xem trước).</summary>
    public int CountError { get; set; }

    /// <summary>Chưa xử lý (ERR-DAY).</summary>
    public int CountNotProcessed { get; set; }

    /// <summary>Tổng tiền đã ghi của mọi dòng Đã xử lý trong lô, kể cả dòng xong ở lượt trước và bản phát lại ERR-DUP (kết quả); hoặc tạm tính của dòng hợp lệ (xem trước).</summary>
    public decimal Total { get; set; }
}
