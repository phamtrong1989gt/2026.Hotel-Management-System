using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh GIA HẠN khoá (POST ExtendRoomBlock, quyền <c>RoomBlock/Extend</c>; K79 — R-02-06-17…21). Chỉ khoá <c>OutOfOrder</c> chưa đóng. Lý do KẾ THỪA của khoá cũ (giao diện điền sẵn) nhưng sửa được và bắt buộc (R-02-06-18).
/// <para>[Rule] Id khoá và ngày mới khai kiểu «chưa chọn» (<c>int?</c> / <c>DateTime?</c> + <c>[Required]</c>) — lessons #13. <see cref="RequestId"/> theo NỘI DUNG gửi: bấm lại đúng nội dung thì giữ, nội dung khác thì mã khác (R-02-06-10).</para>
/// </summary>
public class ExtendRoomBlockCommand
{
    private string _reason = string.Empty;
    private string _requestId = string.Empty;

    /// <summary>Id khoá cần gia hạn (khoá <c>OutOfOrder</c> chưa đóng) — bắt buộc.</summary>
    [Required(ErrorMessage = "Khoá không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Khoá không hợp lệ")]
    public int? Id { get; set; }

    /// <summary>Lý do (kế thừa khoá cũ, sửa được) — bắt buộc, ≤ 500 ký tự, bỏ khoảng trắng đầu / cuối.</summary>
    [Required(ErrorMessage = "Lý do không được để trống")]
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự")]
    public string Reason
    {
        get => _reason;
        set => _reason = value?.Trim() ?? string.Empty;
    }

    /// <summary>Ngày cuối khoá dự kiến MỚI — bắt buộc; lớn hơn ngày cuối hiện tại và không nhỏ hơn ngày hệ thống (R-02-06-18).</summary>
    [Required(ErrorMessage = "Ngày cuối khoá dự kiến không được để trống")]
    public DateTime? NewPlannedEndDate { get; set; }

    /// <summary>Mã ý định thao tác (DC-08) — bắt buộc, ≤ 64 ký tự.</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId
    {
        get => _requestId;
        set => _requestId = value?.Trim() ?? string.Empty;
    }
}
