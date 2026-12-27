using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>Bảng sao chép đã tính từ dữ liệu hiện tại: các ô, mã băm và dữ liệu đi kèm để hiển thị / ghi.</summary>
/// <param name="Cells">Toàn bảng, đã xếp trạng thái.</param>
/// <param name="Digest">Mã băm toàn bảng.</param>
/// <param name="Sources">Ô nguồn theo (loại phòng, ngày) — ô đích tạo mới chép cột gói giá (A-237).</param>
/// <param name="Targets">Ô đích hiện có theo (loại phòng, ngày).</param>
/// <param name="RoomTypes">Loại phòng của lệnh theo Id.</param>
/// <param name="SourceGroup">Nhóm nguồn.</param>
/// <param name="TargetGroup">Nhóm đích.</param>
/// <param name="TargetFrom">Ngày đầu khoảng đích.</param>
/// <param name="TargetTo">Ngày cuối khoảng đích.</param>
public sealed record DayPriceCopySheet(
    List<DayPriceCopyPlanCell> Cells,
    string Digest,
    IReadOnlyDictionary<(int RoomTypeId, DateTime Date), TicketPriceForDay> Sources,
    IReadOnlyDictionary<(int RoomTypeId, DateTime Date), TicketPriceForDay> Targets,
    IReadOnlyDictionary<int, RoomType> RoomTypes,
    PartnerGroup SourceGroup,
    PartnerGroup TargetGroup,
    DateTime TargetFrom,
    DateTime TargetTo);
