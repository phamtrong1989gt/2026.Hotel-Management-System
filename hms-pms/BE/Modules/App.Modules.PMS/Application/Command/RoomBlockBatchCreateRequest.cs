using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;
using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lô «Khoá phòng hàng loạt» (POST BatchCreate, quyền <c>RoomBlock/BatchCreate</c>; R-02-05-40 / 44): <c>SelectedIds</c> là ID PHÒNG; MỘT bộ giá trị (loại · lý do · ngày bắt đầu · ngày cuối dự kiến) áp cho MỌI phòng đã chọn,
/// kiểm theo ĐÚNG luật và thông điệp của F-02-06 (R-02-06-2…5) TRƯỚC khi chạm phòng nào. Dịch vụ GHÉP hash bộ giá trị vào <c>IdempotencyKey</c> (lessons #12).
/// <para>[Rule] Loại / ngày bắt đầu khai kiểu «chưa chọn» (<c>?</c> + <c>[Required]</c>) — lessons #13.</para>
/// </summary>
public class RoomBlockBatchCreateRequest : BatchActionRequest
{
    private string _reason = string.Empty;

    /// <summary>Loại khoá — bắt buộc (<c>OutOfOrder</c> / <c>OutOfService</c>).</summary>
    [Required(ErrorMessage = "Loại khoá không được để trống")]
    public ERoomBlockType? Type { get; set; }

    /// <summary>Lý do — bắt buộc, ≤ 500 ký tự, bỏ khoảng trắng đầu / cuối.</summary>
    [Required(ErrorMessage = "Lý do không được để trống")]
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự")]
    public string Reason
    {
        get => _reason;
        set => _reason = value?.Trim() ?? string.Empty;
    }

    /// <summary>Ngày bắt đầu — bắt buộc, không nhỏ hơn ngày hệ thống.</summary>
    [Required(ErrorMessage = "Ngày bắt đầu không được để trống")]
    public DateTime? StartDate { get; set; }

    /// <summary>Ngày cuối khoá dự kiến — bắt buộc khi <c>OutOfOrder</c>, trống khi <c>OutOfService</c>.</summary>
    public DateTime? PlannedEndDate { get; set; }
}
