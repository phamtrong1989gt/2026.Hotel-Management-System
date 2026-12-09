namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả các lệnh ghi tiền của Folio (PostService · AdjustPartial · PostCompensation · PostDiscount · PostPayment · CancelTransaction): <c>ResultCode</c> = <c>OK</c> / <c>ERR-DUP</c> / <c>ERR-STATE</c>. Bản lưu ở <c>CommandRequest.ResultJson</c> là bản MỎNG (chỉ Id và số).</summary>
public class FolioPostResultDTO : ICommandRequestResult
{
    /// <inheritdoc />
    public bool IsDuplicate { get; set; }

    /// <inheritdoc />
    public string ResultCode { get; set; } = string.Empty;

    /// <summary>Mã các giao dịch vừa ghi (dòng mới; với lệnh huỷ: các giao dịch ĐẢO DẤU).</summary>
    public List<int> TransactionIds { get; set; } = [];

    /// <summary>Với lệnh huỷ: mã các giao dịch gốc đã huỷ.</summary>
    public List<int> CancelledIds { get; set; } = [];

    /// <summary>Số dư của bill đích SAU khi ghi (R-08-03-11) — để hộp đọc lại số dư khi LƯU &amp; THÊM MỚI.</summary>
    public decimal BillBalance { get; set; }

    /// <summary>Ngày hệ thống ghi vào giao dịch.</summary>
    public DateTime DateSystem { get; set; }

    /// <summary>Cảnh báo mềm (vd. số giảm vượt số khách còn nợ — R-08-02-43e).</summary>
    public List<string> Warnings { get; set; } = [];

    /// <summary>Mã các giao dịch GỐC làm cả lệnh bị từ chối (G4, A-111 mục 6c) — hộp huỷ / chuyển đánh dấu đỏ. Rỗng khi lệnh không bị từ chối vì giao dịch cụ thể.</summary>
    public List<int> BlockedIds { get; set; } = [];

    /// <summary>Huỷ và ghi lại: mã giao dịch MỚI (K18, R-08-04-42); <c>CancelledIds</c> mang mã giao dịch cũ.</summary>
    public int? ReplacementId { get; set; }

    /// <summary>ĐỢT 3 (F-08-06 R-08-06-17): số tiền tính LẠI lúc ghi khi dòng bị trả về «Cần xác nhận lại» (<c>CAN_XAC_NHAN_LAI</c>); trống ở mọi lệnh khác.</summary>
    public decimal? RecomputedTotal { get; set; }
}
