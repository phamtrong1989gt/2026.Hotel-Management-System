using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng của bảng kết quả lô ẩn danh hoá (R-03-05-33). Không dữ liệu cá nhân (giao diện tự ghép họ tên từ danh sách đã có).</summary>
public class CustomerAnonymizeBatchItemDTO
{
    /// <summary>Lô.</summary>
    public int BatchId { get; set; }

    /// <summary>Mã yêu cầu của lô (gốc#k).</summary>
    public string BatchRequestId { get; set; } = string.Empty;

    /// <summary>Trạng thái lô (SM-09).</summary>
    public EBatchStatus BatchStatus { get; set; }

    /// <summary>Số thứ tự dòng trong lô.</summary>
    public int ItemNo { get; set; }

    /// <summary>Khách.</summary>
    public int CustomerId { get; set; }

    /// <summary>Kết quả dòng.</summary>
    public EBatchItemResult Result { get; set; }

    /// <summary>Tên kết quả.</summary>
    public string ResultName { get; set; } = string.Empty;

    /// <summary>Mã vướng / lỗi (Bỏ qua, Lỗi).</summary>
    public string? ResultCode { get; set; }
}
