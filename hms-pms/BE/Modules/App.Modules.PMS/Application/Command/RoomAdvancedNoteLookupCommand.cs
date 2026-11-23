using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh tra ô chọn nhãn của hộp «Gắn ghi chú» (GET SearchNotes; F-02-08 M9): CHỈ nhãn đang Sử dụng (đọc qua VW-10) và CHƯA gắn cho phòng này; tìm theo Mã / Tên.</summary>
public class RoomAdvancedNoteLookupCommand
{
    /// <summary>Phòng đang mở — bắt buộc (để loại các nhãn đã gắn).</summary>
    [Required(ErrorMessage = "Phòng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Phòng không hợp lệ")]
    public int? RoomId { get; set; }

    /// <summary>Từ khoá tìm trong Mã / Tên nhãn.</summary>
    [MaxLength(100, ErrorMessage = "Từ khoá tối đa 100 ký tự")]
    public string Key { get; set; } = string.Empty;
}
