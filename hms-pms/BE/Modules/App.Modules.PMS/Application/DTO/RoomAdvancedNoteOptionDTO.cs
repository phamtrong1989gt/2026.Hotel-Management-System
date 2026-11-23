using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một nhãn của ô chọn «Gắn ghi chú» (F-02-08 M9): nhãn ĐANG Sử dụng chưa gắn cho phòng; <c>DisplayName</c> = «Mã - Tên».</summary>
public class RoomAdvancedNoteOptionDTO
{
    /// <summary>Id nhãn.</summary>
    public int Id { get; set; }

    /// <summary>Mã nhãn.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên nhãn.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Loại nhãn (trống = «Chưa phân loại»).</summary>
    public EAdvancedNoteType? Type { get; set; }

    /// <summary>Chữ hiển thị «Mã - Tên».</summary>
    public string DisplayName { get; set; } = string.Empty;
}
