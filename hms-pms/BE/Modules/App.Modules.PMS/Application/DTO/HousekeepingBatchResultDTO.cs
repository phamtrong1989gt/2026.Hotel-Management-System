namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Bảng kết quả GỘP mọi lô con của MỘT ý định (BatchUpdate / BatchRetry / BatchResume / GetBatch — F-05-03 R-05-03-19, -20): các lô, các dòng, tổng theo kết quả, ngày hệ thống hiện tại (để M4 nêu ngày mới).
/// <c>ResultJson</c> của <c>CommandRequest</c> chỉ lưu <see cref="RequestId"/> — phần còn lại dựng lại khi phát lại (ERR-DUP).
/// </summary>
public class HousekeepingBatchResultDTO : ICommandRequestResult
{
    /// <summary>Mã ý định gốc của lô.</summary>
    public string RequestId { get; set; } = string.Empty;

    /// <summary>OK · ERR-DUP (gửi lại cùng RequestId) · ERR-DAY · BATCH_STATE_INVALID.</summary>
    public string ResultCode { get; set; } = HousekeepingRules.CodeOk;

    /// <summary>Lần gửi lại cùng RequestId đã thành công trước đó.</summary>
    public bool IsDuplicate { get; set; }

    /// <summary>Ngày hệ thống hiện tại của khách sạn.</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>Các lô con, theo thứ tự.</summary>
    public List<HousekeepingBatchInfoDTO> Batches { get; set; } = [];

    /// <summary>Mọi dòng của mọi lô, sắp theo (lô, số dòng).</summary>
    public List<HousekeepingBatchItemDTO> Items { get; set; } = [];

    /// <summary>Số dòng Đã xử lý.</summary>
    public int ProcessedCount { get; set; }

    /// <summary>Số dòng Bỏ qua.</summary>
    public int SkippedCount { get; set; }

    /// <summary>Số dòng Lỗi.</summary>
    public int ErrorCount { get; set; }

    /// <summary>Số dòng Chưa xử lý.</summary>
    public int NotProcessedCount { get; set; }
}
