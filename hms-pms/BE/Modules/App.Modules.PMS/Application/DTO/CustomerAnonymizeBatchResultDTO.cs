namespace App.Modules.PMS.Application.DTO;

/// <summary>Bảng kết quả lô ẩn danh hoá (R-03-05-33/34). Kết quả từng dòng nằm ở <c>BatchOperationItem</c>; <c>CommandRequest</c> chỉ lưu dấu OK của lệnh gốc.</summary>
public class CustomerAnonymizeBatchResultDTO : ICommandRequestResult
{
    /// <summary>Mã yêu cầu gốc.</summary>
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Các dòng.</summary>
    public List<CustomerAnonymizeBatchItemDTO> Items { get; set; } = [];

    /// <summary>Số dòng Đã xử lý.</summary>
    public int ProcessedCount { get; set; }

    /// <summary>Số dòng Bỏ qua.</summary>
    public int SkippedCount { get; set; }

    /// <summary>Số dòng Lỗi.</summary>
    public int ErrorCount { get; set; }

    /// <summary><c>true</c> = có lô đang được một lần chạy KHÁC giữ (A-129 mục 6): lần này không ghi thêm dòng của lô đó; bảng là kết quả hiện có.</summary>
    public bool RunningElsewhere { get; set; }

    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
