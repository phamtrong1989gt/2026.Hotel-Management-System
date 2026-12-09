using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh nhiều hồ sơ của F-07-03 — dùng chung cho Xác nhận (K46: <see cref="Text"/> = Ghi chú, tuỳ chọn), Báo lỗi (K47) và Khai báo lại (K49: <see cref="Text"/> = Lý do, bắt buộc), Thử lại (K48: bỏ qua <see cref="Text"/>).
/// <see cref="RequestId"/> sinh MỘT lần cho mỗi ý định (R-07-03-19). Cờ là <c>bool?</c> (lessons #13).
/// </summary>
public class DeclarationProcessCommand
{
    /// <summary>Hồ sơ đã chọn (1…100 — R-07-03-27).</summary>
    public List<int> Ids { get; set; } = [];

    /// <summary>Ghi chú / Lý do (≤ 500; KHÔNG nhập số giấy tờ — R-07-03-20).</summary>
    [MaxLength(500, ErrorMessage = "Tối đa 500 ký tự")]
    public string? Text { get; set; }

    /// <summary>Người dùng xác nhận «Đây không phải số giấy tờ» khi ô có chuỗi ≥ 9 chữ số.</summary>
    public bool? NotIdNumberConfirmed { get; set; }

    /// <summary>Mã ý định (≤ 64) — chống gửi trùng.</summary>
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string? RequestId { get; set; }
}
