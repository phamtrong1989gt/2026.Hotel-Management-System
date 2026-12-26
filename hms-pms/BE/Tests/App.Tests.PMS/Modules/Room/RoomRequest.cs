using App.Modules.PMS.Application;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Application.DTO;
using PTCore.Domain.Core;
using App.Modules.PMS.Application.HotelScope;
using App.Modules.PMS.Application.Import;
using App.Tests.PMS.HotelScope;
using Microsoft.Extensions.Logging;

namespace App.Tests.PMS.Modules.Room;

/// <summary>Gói MỘT yêu cầu của giàn test Phòng: DbContext + ngữ cảnh khách sạn + ba dịch vụ + bộ nhập Excel + bộ ghi sự kiện EV-31 + log của dịch vụ Phòng + bộ đếm tham chiếu bọc (đếm số lần gọi).</summary>
public sealed record RoomRequest(
    ProbeOperationalContext Db,
    HotelContext Hotel,
    RoomService Service,
    RoomConnectionService Connection,
    RoomAdvancedNoteService Note,
    RoomImportService Import,
    RecordingEventPublisher Events,
    ListLogger<RoomService> ServiceLog,
    CountingRoomReferenceCounter ReferenceCounter)
{
    /// <summary>Khoá tồn GIẢ của request: ghi lại lời gọi + thứ tự với cổng giả (đề bài «tồn phòng» 2026-12-26).</summary>
    public App.Tests.PMS.Modules.RoomChange.RecordingRoomStockLock Locks { get; init; } = null!;

    /// <summary>Các dòng log mức Cảnh báo trở lên của dịch vụ (để in kèm khi test đỏ).</summary>
    public string Errors => string.Join(" | ", ServiceLog.Entries.Where(e => e.Level >= LogLevel.Warning).Select(e => e.Message + (e.Exception is null ? "" : " // " + e.Exception.GetType().Name + ": " + e.Exception.Message)));

    /// <summary>Hàm làm gì: gọi Sửa như giao diện — gửi lại mốc ĐANG lưu (<c>UpdatedDate ?? CreatedDate</c>) khi lệnh chưa gán <c>ExpectedUpdatedDate</c> (A-140 C2, review Room 2026-12-02). Test lệch mốc gán tường minh nên không đi qua đây. Trả về: phản hồi Sửa.</summary>
    /// <param name="model">Lệnh sửa.</param>
    /// <returns>Phản hồi Sửa.</returns>
    public Task<APIResponse<RoomDTO>> EditStamped(EditRoomCommand model)
    {
        model.ExpectedUpdatedDate ??= App.Tests.PMS.Modules.Zone.EditStampReader.Of<App.Modules.PMS.Domain.Room>(Db, model.Id);
        return Service.Edit(model);
    }
}
