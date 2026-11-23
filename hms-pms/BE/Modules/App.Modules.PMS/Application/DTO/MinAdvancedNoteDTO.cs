using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// DTO rút gọn của ghi chú nâng cao cho gói <c>categoryData.AdvancedNotes</c> (<c>[CategorySql(DtoTypeName = "MinAdvancedNoteDTO")]</c>) — ô chọn ghi chú nâng cao ở module khác (gắn nhãn cho phòng — MOD-02 F08; R-01-05-7, R-01-05-10, VW-10).
/// Gói giữ MỌI bản ghi, kể cả Ngừng sử dụng, để dữ liệu lịch sử vẫn tra được tên; bên dùng tự ẩn <see cref="Status"/> = false khỏi ô chọn GẮN MỚI (BR-M02-053). <see cref="Type"/> đi kèm vì MOD-01 «chỉ lưu và công bố Type» (R-01-05-10); MOD-01 KHÔNG tự ẩn / hiện nhãn theo Loại.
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
