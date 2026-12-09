namespace App.Modules.PMS.Application.DTO;

/// <summary>Bảng kết quả Áp dụng sao chép (R-03-08-17). <c>ResultJson</c> lưu bản MỎNG (Id + mã), họ tên / số giấy tờ dựng lại khi phát lại.</summary>
public class CustomerCopyResultDTO : ICommandRequestResult
{
    /// <summary>Khách sạn nguồn.</summary>
    public int SourceHotelId { get; set; }

    /// <summary>Các dòng.</summary>
    public List<CustomerCopyResultRowDTO> Rows { get; set; } = [];

    /// <summary>Số Đã sao.</summary>
    public int CopiedCount { get; set; }

    /// <summary>Số Bỏ qua.</summary>
    public int SkippedCount { get; set; }

    /// <summary>Số Lỗi.</summary>
    public int ErrorCount { get; set; }

    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;
}
