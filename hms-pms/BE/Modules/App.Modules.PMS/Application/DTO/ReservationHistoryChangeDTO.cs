namespace App.Modules.PMS.Application.DTO;

/// <summary>Một thay đổi «trường: cũ → mới» tách từ câu nhật ký.</summary>
public class ReservationHistoryChangeDTO
{
    /// <summary>Tên trường như nhật ký ghi (vd PartnerGroupId, RoomId, «giá 05/12/2026»).</summary>
    public string Field { get; set; } = string.Empty;

    /// <summary>Nhãn đọc được của trường (vd «Nhóm nguồn khách», «Phòng», «Giá đêm 05/12/2026»).</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Giá trị cũ (đã bỏ nháy; «(trống)» giữ nguyên).</summary>
    public string? OldValue { get; set; }

    /// <summary>Giá trị mới.</summary>
    public string? NewValue { get; set; }
}
