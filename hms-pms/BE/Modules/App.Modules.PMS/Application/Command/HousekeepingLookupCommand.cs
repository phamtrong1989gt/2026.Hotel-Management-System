using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh tra danh sách chọn của ô lọc lưới buồng phòng (GET SearchZones · SearchFloors · SearchRoomTypes — decisions #25): từ khoá chứa trong Mã / Tên, trống = tất cả, tối đa 200 mục;
/// gồm cả mục đã Ngừng sử dụng (ô LỌC). <see cref="ZoneId"/> chỉ <c>SearchFloors</c> đọc.
/// </summary>
public class HousekeepingLookupCommand
{
    /// <summary>Từ khoá tìm trong Mã / Tên.</summary>
    [MaxLength(100, ErrorMessage = "Từ khoá tối đa 100 ký tự")]
    public string Key { get; set; } = string.Empty;

    /// <summary>Thu hẹp danh sách Tầng theo khu vực đang lọc; null = mọi khu vực loại Hotel.</summary>
    public int? ZoneId { get; set; }
}
