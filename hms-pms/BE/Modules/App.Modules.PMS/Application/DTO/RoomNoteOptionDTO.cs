using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một ghi chú nâng cao ĐANG Sử dụng cho hộp hàng loạt «Gán ghi chú» (R-02-05-38; danh mục dùng chung MOD-01, không lọc khách sạn).</summary>
public class RoomNoteOptionDTO
{
    /// <summary>Id ghi chú.</summary>
    public int Id { get; set; }

    /// <summary>Mã ghi chú.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên ghi chú.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Loại (trống = «Chưa phân loại»).</summary>
    public EAdvancedNoteType? Type { get; set; }

    /// <summary>Chữ hiển thị «Mã - Tên».</summary>
    public string DisplayName { get; set; } = string.Empty;
}
