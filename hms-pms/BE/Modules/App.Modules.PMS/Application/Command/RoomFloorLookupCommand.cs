using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tra ô chọn Tầng PHỤ THUỘC Khu vực (GET SearchFloors; R-02-05-5): chỉ tầng đang Sử dụng THUỘC khu vực đã chọn; chưa chọn khu vực ⇒ danh sách rỗng. Khi đổi khu vực FE xoá lựa chọn Tầng cũ.</summary>
public class RoomFloorLookupCommand
{
    /// <summary>Khu vực đã chọn; <c>null</c> ⇒ trả danh sách rỗng.</summary>
    public int? ZoneId { get; set; }

    /// <summary>Từ khoá tìm trong Mã / Tên tầng.</summary>
    [MaxLength(100, ErrorMessage = "Từ khoá tối đa 100 ký tự")]
    public string Key { get; set; } = string.Empty;

    /// <summary>Chỉ tầng đang Sử dụng (hộp Thêm / Sửa) hay mọi tầng (ô lọc danh sách). Mặc định <c>true</c>.</summary>
    public bool ActiveOnly { get; set; } = true;
}
