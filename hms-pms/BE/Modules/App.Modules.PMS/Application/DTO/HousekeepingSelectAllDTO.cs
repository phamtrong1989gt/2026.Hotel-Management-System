namespace App.Modules.PMS.Application.DTO;

/// <summary>Kết quả «Chọn tất cả theo bộ lọc» (GET SelectAll — R-05-03-16, decisions #11): tối đa 1000 phòng + cờ «bị cắt» để giao diện cảnh báo (review #30 mục 7).</summary>
public class HousekeepingSelectAllDTO
{
    /// <summary>Các phòng (Id + mã + trạng thái đang lưu), theo Mã tăng dần.</summary>
    // R88-OK: danh sách lựa chọn tính sẵn cho hộp lô, không phải bản ghi con 1-N có API riêng.
    public List<HousekeepingSelectionDTO> Rooms { get; set; } = [];

    /// <summary>Có hơn 1000 phòng khớp bộ lọc ⇒ danh sách đã bị cắt.</summary>
    public bool Truncated { get; set; }
}
