namespace App.Modules.PMS.Application.DTO;

/// <summary>Số tham chiếu của MỘT dòng trong lô đã chọn (chỉ dòng có tổng &gt; 0) — hộp đếm-trước của «Xoá hàng loạt» (<c>createGuardedBulkConfirm</c>, recipe B24): nêu tổng và số của từng dòng sẽ bị chặn IN_USE.</summary>
public class PartnerGroupBatchReferenceCountDTO
{
    /// <summary>Id nhóm.</summary>
    public int Id { get; set; }

    /// <summary>Mã nhóm.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên nhóm.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Tổng số bản ghi tham chiếu (mọi trạng thái, cả năm bảng).</summary>
    public int Count { get; set; }

    /// <summary>Phần của <see cref="Count"/> thuộc việc ĐANG MỞ: đơn đặt phòng đang mở (Booked / In-house); 0 khi không có (A-241, cảnh báo khi Ngừng sử dụng).</summary>
    public int OpenCount { get; set; }
}
