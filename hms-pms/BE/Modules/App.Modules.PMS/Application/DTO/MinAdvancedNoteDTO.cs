using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO rút gọn của ghi chú nâng cao (Id · Mã · Tên · Loại · Trạng thái — R-01-05-10, VW-10). Ghi chú nâng cao là danh mục THEO KHÁCH SẠN (A-97) nên KHÔNG còn gói <c>categoryData</c>; module Phòng nạp ô chọn bằng DTO riêng qua API có phạm vi
/// (<c>Room/SearchAdvancedNotes</c>, <c>RoomAdvancedNote/SearchNotes</c>). MOD-01 KHÔNG tự ẩn / hiện nhãn theo Loại.
/// Không mang cột kiểm toán — màn quản trị dùng <see cref="AdvancedNoteDTO"/>.
/// </summary>
public class MinAdvancedNoteDTO
{
    /// <summary>Khoá chính.</summary>
    public int Id { get; set; }

    /// <summary>Mã ghi chú nâng cao.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên ghi chú nâng cao.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Loại; <c>null</c> = «Chưa phân loại».</summary>
    public EAdvancedNoteType? Type { get; set; }

    /// <summary>Sử dụng (true) / Ngừng sử dụng (false).</summary>
    public bool Status { get; set; }
}
