using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Room;

/// <summary>
/// GATE kiến trúc chuẩn của module Phòng (R67 — «mỗi action đúng MỘT quyền»; A-90 mục 1 — BA controller trong một lượt): bảng quyền của <c>RoomController</c> (Index ×10 · Edit ×10 · Delete ×1 · Export ×1 = 22 endpoint, kể cả ImportTemplate / Import) và hai controller con.
/// Mỗi controller ≤ 25 endpoint (R35); hai controller con KHÔNG có quyền <c>Export</c> / menu riêng.
/// </summary>
public sealed class RoomControllersPermissionTests
{
    [Fact]
    public void BangQuyen_Room() => ControllerPermissionMap.AssertMatches(typeof(RoomController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                  // hàng chip trạng thái — đọc nông
        ["GetById"] = "Index",                // R67: GetById nhận Index HOẶC Detail
        ["GetNextOrder"] = "Index",           // Thứ tự điền sẵn theo tầng — đọc nông
        ["SearchZones"] = "Index",            // ô lọc / ô chọn Khu vực
        ["SearchFloors"] = "Index",           // ô chọn Tầng phụ thuộc Khu vực
        ["SearchRoomTypes"] = "Index",        // ô lọc / ô chọn Loại phòng
        ["SearchAdvancedNotes"] = "Index",    // ô chọn Ghi chú của hộp hàng loạt
        ["CountReferences"] = "Index",        // đếm tham chiếu — chỉ số đếm
        ["CountReferencesBatch"] = "Index",   // hộp B24 hàng loạt
        ["CheckGate"] = "Edit",               // xem trước GATE-08 — chạy kiểm cho thao tác GHI (đổi loại / ngừng sử dụng)
        ["Create"] = "Edit",
        ["Edit"] = "Edit",
        ["Delete"] = "Delete",
        ["PreviewRange"] = "Edit",            // Tạo theo dải — xem trước
        ["CreateRange"] = "Edit",
        ["BatchChangeRoomType"] = "Edit",     // hàng loạt: quyền hành động đơn (Edit)
        ["BatchAssignNote"] = "Edit",
        ["BatchDeactivate"] = "Edit",
        ["Export"] = "Export",                // R67 — quyền RIÊNG
        ["ImportTemplate"] = "Edit",          // khung không có quyền Import riêng — như Zone
        ["Import"] = "Edit",
    });

    [Fact]
    public void BangQuyen_RoomConnection() => ControllerPermissionMap.AssertMatches(typeof(RoomConnectionController), new()
    {
        ["GetByRoom"] = "Index",
        ["SearchRooms"] = "Index",
        ["Create"] = "Edit",
        ["Delete"] = "Delete",
    });

    [Fact]
    public void BangQuyen_RoomAdvancedNote() => ControllerPermissionMap.AssertMatches(typeof(RoomAdvancedNoteController), new()
    {
        ["GetByRoom"] = "Index",
        ["SearchNotes"] = "Index",
        ["Create"] = "Edit",
        ["Delete"] = "Delete",
    });
}
