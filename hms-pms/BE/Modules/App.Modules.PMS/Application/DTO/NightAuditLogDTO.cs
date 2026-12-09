using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một dòng nhật ký đóng ngày (GET SearchPaged; F-11-04 M1; R-11-04-4…17). <see cref="HighWarningCount"/> tính từ phần mức <c>H</c> của <c>CheckSummary</c> (R-11-04-14); <see cref="HasCheckData"/> false ở dòng Close cũ và dòng không phải Close.</summary>
public class NightAuditLogDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Ngày (giờ 00:00:00).</summary>
    public DateTime Date { get; set; }

    /// <summary>Loại.</summary>
    public ENightAuditAction Action { get; set; }

    /// <summary>Người thực hiện (mã người dùng của lõi).</summary>
    public int UserId { get; set; }

    /// <summary>Tên người thực hiện (lõi); không tìm thấy ⇒ mã (R-11-04-6).</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>Thời gian ghi (UTC+7).</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Ghi chú / lý do.</summary>
    public string? Note { get; set; }

    /// <summary>Ngày trước khi sửa (chỉ dòng Sửa ngày hệ thống).</summary>
    public DateTime? PreviousDate { get; set; }

    /// <summary>Dòng Close có dữ liệu kiểm.</summary>
    public bool HasCheckData { get; set; }

    /// <summary>Số kiểm.</summary>
    public int? CheckCount { get; set; }

    /// <summary>Số cảnh báo ghi nhận.</summary>
    public int? WarningCount { get; set; }

    /// <summary>Số cảnh báo cao (tính ra).</summary>
    public int? HighWarningCount { get; set; }

    /// <summary>Thời gian kiểm (ms).</summary>
    public int? CheckDurationMs { get; set; }

    /// <summary>Số giao dịch niêm phong.</summary>
    public int? SealTransactionCount { get; set; }

    /// <summary>Doanh thu niêm phong (dấu lưu).</summary>
    public decimal? SealRevenue { get; set; }

    /// <summary>Thanh toán niêm phong (dấu lưu).</summary>
    public decimal? SealPayment { get; set; }

    /// <summary>Tiền mặt niêm phong (dấu lưu).</summary>
    public decimal? SealCash { get; set; }
}
