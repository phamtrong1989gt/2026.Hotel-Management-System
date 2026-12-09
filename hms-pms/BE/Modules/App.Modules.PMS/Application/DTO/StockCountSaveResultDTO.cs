using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Kết quả MỌI lệnh ghi phiếu kiểm kê (<see cref="ICommandRequestResult"/>, DC-08). Chỉ chứa Id + trường nghiệp vụ (bản lưu ở <c>CommandRequest.ResultJson</c> không có tên người dùng);
/// <see cref="UpdatedDate"/> là mốc mới cho lệnh kế tiếp (R-12-04-35).
/// </summary>
public class StockCountSaveResultDTO : ICommandRequestResult
{
    /// <summary>Số phiếu.</summary>
    public int Id { get; set; }

    /// <summary>Trạng thái phiếu sau lệnh.</summary>
    public EStockCountStatus? Status { get; set; }

    /// <summary>Mốc sửa mới.</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = CommandRequestGuard.CodeOk;

    /// <summary>Ngày hệ thống mới (ERR-DAY) hoặc ngày đã ghi.</summary>
    public DateTime? SystemDate { get; set; }

    /// <summary>K61 chuyển phiếu sang Chờ duyệt (R-12-04-23).</summary>
    public bool MovedToPending { get; set; }

    /// <summary>Số dòng vừa thêm (AddLine / AddAllLines / Create có sản phẩm).</summary>
    public int AddedCount { get; set; }

    /// <summary>Số dòng Đã ghi trong lần chạy này.</summary>
    public int PostedCount { get; set; }

    /// <summary>Số dòng Khớp trong lần chạy này.</summary>
    public int MatchedCount { get; set; }

    /// <summary>Số dòng Tồn đã đổi trong lần chạy này.</summary>
    public int StockChangedCount { get; set; }

    /// <summary>Số dòng Bỏ qua trong lần chạy này.</summary>
    public int SkippedCount { get; set; }

    /// <summary>Số dòng còn Chưa ghi (lệch vượt giới hạn / lỗi) trong lần chạy này.</summary>
    public int NotPostedCount { get; set; }

    /// <summary>Số dòng KHÔNG ghi vì số đếm / tồn lúc bắt đầu đếm / đơn giá đổi trong lúc ghi (A-139 (2)) — người dùng tải lại rồi ghi lại.</summary>
    public int NeedsReviewCount { get; set; }

    /// <summary>Kết quả / lỗi từng dòng.</summary>
    public List<StockCountLineResultDTO> Lines { get; set; } = [];
}
