using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh KHOÁ PHÒNG (POST CreateRoomBlock, quyền <c>RoomBlock/Create</c>; K78 — R-02-06-2…5, 9…11, 25). KHÔNG có <c>HotelId</c> (suy từ vai trò, A-83; sao từ phòng lúc ghi — R-02-06-1) và KHÔNG có cột kiểm toán / <c>ActualEndDate</c>.
/// <para>[Rule] Phòng / loại / ngày bắt đầu khai kiểu «chưa chọn» (<c>int?</c> / <c>ERoomBlockType?</c> / <c>DateTime?</c> + <c>[Required]</c>) — client bỏ trường bị TỪ CHỐI đúng trường, không lặng lẽ khoá loại <c>OutOfOrder</c> (lessons #13).
/// <see cref="RequestId"/> do giao diện sinh theo NỘI DUNG gửi: bấm lại đúng nội dung thì giữ, nội dung khác thì mã khác (R-02-06-10). Ô ngày chỉ NGÀY: dịch vụ cắt về 00:00 và so sánh theo ngày.</para>
/// </summary>
public class CreateRoomBlockCommand
{
    private string _reason = string.Empty;
    private string _requestId = string.Empty;

    /// <summary>Phòng cần khoá — bắt buộc, cùng khách sạn (RequireSameHotelAsync; khác ⇒ 403).</summary>
    [Required(ErrorMessage = "Phòng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Phòng không hợp lệ")]
    public int? RoomId { get; set; }

    /// <summary>Loại khoá — bắt buộc, chỉ 0 (<c>OutOfOrder</c>) hoặc 1 (<c>OutOfService</c>) (R-02-06-2).</summary>
    [Required(ErrorMessage = "Loại khoá không được để trống")]
    public ERoomBlockType? Type { get; set; }

    /// <summary>Lý do — bắt buộc, ≤ 500 ký tự, bỏ khoảng trắng đầu / cuối (R-02-06-3).</summary>
    [Required(ErrorMessage = "Lý do không được để trống")]
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự")]
    public string Reason
    {
        get => _reason;
        set => _reason = value?.Trim() ?? string.Empty;
    }

    /// <summary>Ngày bắt đầu — bắt buộc, không nhỏ hơn ngày hệ thống (R-02-06-4).</summary>
    [Required(ErrorMessage = "Ngày bắt đầu không được để trống")]
    public DateTime? StartDate { get; set; }

    /// <summary>Ngày cuối khoá dự kiến — BẮT BUỘC khi <c>OutOfOrder</c>, phải trống khi <c>OutOfService</c> (R-02-06-5).</summary>
    public DateTime? PlannedEndDate { get; set; }

    /// <summary>Mã ý định thao tác (DC-08) — bắt buộc, ≤ 64 ký tự; đã Thành công ⇒ trả kết quả cũ, không ghi lần hai (R-02-06-10 / 11).</summary>
    [Required(ErrorMessage = "Mã yêu cầu không được để trống")]
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string RequestId
    {
        get => _requestId;
        set => _requestId = value?.Trim() ?? string.Empty;
    }
}
