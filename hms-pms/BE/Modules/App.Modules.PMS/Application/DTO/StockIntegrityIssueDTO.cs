using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một vướng của tab Kiểm toàn vẹn kho M7 / hộp M8 (F-12-05 R-12-05-39) — tính khi xem, không lưu.</summary>
public class StockIntegrityIssueDTO
{
    /// <summary>Mã kiểm (NA-21 · NA-27 · NA-28 · NA-29).</summary>
    public string CheckCode { get; set; } = string.Empty;

    /// <summary>Mã vướng.</summary>
    public string IssueCode { get; set; } = string.Empty;

    /// <summary>Mức khi Đóng ngày (<c>NightAuditIssueLevel</c>: 2 Cảnh báo cần lý do · 3 Cảnh báo).</summary>
    public byte Level { get; set; }

    /// <summary>Thông điệp.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Ngày của đối tượng vướng.</summary>
    public DateTime? Date { get; set; }

    /// <summary>Sản phẩm.</summary>
    public int? ProductId { get; set; }

    /// <summary>Tên sản phẩm.</summary>
    public string? ProductName { get; set; }

    /// <summary>Mã đối tượng (dòng kho / phiếu / giao dịch).</summary>
    public int? ObjectId { get; set; }

    /// <summary>Người thực hiện — <c>ActorUser</c> của vướng (null = «Không xác định»; 0 = Hệ thống). Tên khoá theo quy ước ánh xạ người dùng của lõi (<c>UserId</c> → <see cref="UserObject"/>).</summary>
    public int? UserId { get; set; }

    /// <summary>Người thực hiện (tên).</summary>
    public MinApplicationUserDTO? UserObject { get; set; }

    /// <summary>Thời điểm ghi.</summary>
    public DateTime? ActedAt { get; set; }

    /// <summary>Đường dẫn mở chỗ sửa.</summary>
    public string? FixLink { get; set; }
}
