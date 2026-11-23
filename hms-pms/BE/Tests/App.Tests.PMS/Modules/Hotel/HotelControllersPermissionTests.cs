using App.Modules.PMS.Controllers;
using PTCore.Tests.Modules.Identity;

namespace App.Tests.PMS.Modules.Hotel;

/// <summary>
/// Khóa QUY HOẠCH QUYỀN (R67 / R73) của <see cref="HotelController"/> (PRD Hotel §7, api.yaml): đọc [AuthorizePermission] bằng reflection rồi đọ với bảng đã chốt — Index = SearchPaged · Count · CountReferences · SearchDepartments · Detail = GetById · GetDefaultRateOptions
/// · Edit = Edit · Export = Export (RIÊNG) · Create = CreateHotel (quyền RIÊNG khai tường minh — GAP G1: bảng R67 ép action tên <c>Create</c> về <c>Edit</c>) · ChannelSync = ChannelSync (nhạy cảm, tách người làm; <c>default: deny</c> chưa biểu diễn được — GAP G3).
/// KHÔNG Delete / Import / hàng loạt (R-02-01-36). Thêm endpoint mà quên khai hoặc khai sai mức → đỏ ở test, không đợi review. Đường ghi hẹp H1b KHÔNG tự kiểm quyền người gọi (CHECKLIST điều 2) nên mức <c>Create</c> của <c>CreateHotel</c> là rào bảo vệ DUY NHẤT.
/// </summary>
public sealed class HotelControllersPermissionTests
{
    /// <summary>Đọ toàn bộ endpoint của <see cref="HotelController"/> với bảng quyền (không thừa, không thiếu, đúng mức, không endpoint nào ẩn danh).</summary>
    [Fact]
    public void BangQuyen_Hotel() => ControllerPermissionMap.AssertMatches(typeof(HotelController), new()
    {
        ["SearchPaged"] = "Index",
        ["Count"] = "Index",                  // hàng chip trạng thái — đọc nông (PRD 5.2)
        ["CountReferences"] = "Index",        // DC-12 đếm tham chiếu — đọc nông, chỉ số đếm (dev xác nhận Q4)
        ["SearchDepartments"] = "Index",      // danh bạ đơn vị cho ô «Đơn vị / Mã» — đọc nông (dev xác nhận Q4)
        ["GetById"] = "Detail",
        ["GetDefaultRateOptions"] = "Detail", // cùng nhịp mở hộp với GetById (dev xác nhận Q4)
        ["Edit"] = "Edit",
        ["CreateHotel"] = "Create",           // quyền RIÊNG Hotel/Create (GAP G1): K77 ghi nhiều bảng cho khách sạn MỚI
        ["ChannelSync"] = "ChannelSync",      // hành động NHẠY CẢM tách quyền (R-02-01-44; GAP G3)
        ["Export"] = "Export",                // R67: quyền riêng (R-02-01-51)
    });
}
