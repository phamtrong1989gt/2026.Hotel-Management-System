using PTCore.Domain.Core;

namespace App.Modules.PMS.Application.Command;

/// <summary>Lệnh đọc màn Folio của MỘT đơn (GET GetFolio; R-08-01-4…8, 13, 14): danh sách Folio phân trang 10, ô Tìm, bộ lọc trạng thái phòng, ba công tắc dư nợ, Folio đang chọn.</summary>
public class FolioOverviewQuery : BaseSearchPagedCommand
{
    /// <summary>Id đơn (bắt buộc).</summary>
    public int ReservationId { get; set; }

    /// <summary>Ô Tìm (≤ 50 ký tự, không phân biệt hoa thường; khớp mã Folio và mã phòng) — R-08-01-5.</summary>
    public string? Search { get; set; }

    /// <summary>Lọc theo trạng thái phòng-đơn (<c>EReservationRoomStatus</c>); trống = tất cả.</summary>
    public byte? RoomStatus { get; set; }

    /// <summary>Công tắc «Dư nợ bằng 0» (mặc định bật) — R-08-01-6.</summary>
    public bool ShowZero { get; set; } = true;

    /// <summary>Công tắc «Dư nợ nhỏ hơn 0» (mặc định bật).</summary>
    public bool ShowNegative { get; set; } = true;

    /// <summary>Công tắc «Dư nợ lớn hơn 0» (mặc định bật).</summary>
    public bool ShowPositive { get; set; } = true;

    /// <summary>Folio đang chọn: 0 = sổ quỹ chung (MAIN), số khác = Id phòng-đơn, trống = Folio đầu tiên sau lọc.</summary>
    public int? FolioKey { get; set; }
}
