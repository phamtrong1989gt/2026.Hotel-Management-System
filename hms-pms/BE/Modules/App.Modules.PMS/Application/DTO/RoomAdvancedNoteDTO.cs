using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application.DTO;

/// <summary>Một nhãn đã gắn cho phòng (F-02-08 M8): Mã, Tên, Loại (trống = «Chưa phân loại» — R-02-08-4) và Trạng thái hiện tại của nhãn (nhãn đã gắn rồi mới Ngừng sử dụng vẫn hiện — R-02-08-3).</summary>
public class RoomAdvancedNoteDTO
{
    /// <summary>Phòng.</summary>
    public int RoomId { get; set; }

    /// <summary>Nhãn.</summary>
    public int AdvancedNoteId { get; set; }

    /// <summary>Mã nhãn.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Tên nhãn.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Loại nhãn (<c>GuestFacing</c> / <c>InternalOnly</c> / trống) — MOD-02 KHÔNG suy diễn và KHÔNG ẩn theo loại (R-02-08-5).</summary>
    public EAdvancedNoteType? Type { get; set; }

    /// <summary>Nhãn đang Sử dụng (true) hay đã Ngừng sử dụng ở MOD-01 (false).</summary>
    public bool Status { get; set; }
}
