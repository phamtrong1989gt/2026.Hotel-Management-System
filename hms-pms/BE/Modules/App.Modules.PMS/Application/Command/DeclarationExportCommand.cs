using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh Xác nhận xuất file khai báo (K45 — R-07-02-4, 19, 20): chọn từng dòng (<see cref="Ids"/>, ≤ 500) HOẶC <see cref="SelectAllByFilter"/> = true cùng bộ lọc của lưới.
/// <see cref="RequestId"/> sinh MỘT lần khi mở hộp xác nhận (DC-08). Cờ là <c>bool?</c> và kiểm tường minh (lessons #13).
/// </summary>
public class DeclarationExportCommand
{
    /// <summary>Hồ sơ chọn từng dòng.</summary>
    public List<int> Ids { get; set; } = [];

    /// <summary>Xuất tất cả hồ sơ đủ điều kiện theo bộ lọc (cắt lô 500).</summary>
    public bool? SelectAllByFilter { get; set; }

    /// <summary>Bộ lọc: từ ngày đến.</summary>
    public DateTime? ArrivalDateFrom { get; set; }

    /// <summary>Bộ lọc: đến ngày đến.</summary>
    public DateTime? ArrivalDateTo { get; set; }

    /// <summary>Bộ lọc: loại khách (0 Việt Nam · 1 Nước ngoài).</summary>
    public byte? GuestKind { get; set; }

    /// <summary>Bộ lọc: chuỗi tìm.</summary>
    [MaxLength(100, ErrorMessage = "Ô tìm tối đa 100 ký tự")]
    public string? Keyword { get; set; }

    /// <summary>Bộ lọc: chỉ hồ sơ Cần huỷ khai báo (lưới đang bật nút này).</summary>
    public bool? OnlyCheckinReverted { get; set; }

    /// <summary>Bộ lọc: chỉ hồ sơ quá hạn (lưới đang bật nút này).</summary>
    public bool? OverdueOnly { get; set; }

    /// <summary>Bộ lọc: mã lô xuất (lưới đang xem hồ sơ trong một lô).</summary>
    public int? ExportId { get; set; }

    /// <summary>Mã ý định (≤ 64) — chống gửi trùng.</summary>
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string? RequestId { get; set; }
}
