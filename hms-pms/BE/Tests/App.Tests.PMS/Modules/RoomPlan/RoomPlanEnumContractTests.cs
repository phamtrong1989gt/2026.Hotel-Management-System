using App.Modules.PMS.Domain;

namespace App.Tests.PMS.Modules.RoomPlan;

/// <summary>A-238 (K6-22): hai enum Sơ đồ phòng không được có thành viên TRÙNG TÊN mà KHÁC SỐ; số của cả hai là hợp đồng JSON với giao diện nên khoá tại đây.</summary>
public sealed class RoomPlanEnumContractTests
{
    [Fact]
    public void ThanhVienTrungTen_PhaiCungSo()
    {
        var display = Enum.GetValues<ERoomPlanDisplayStatus>().ToDictionary(x => x.ToString(), x => (byte)x);

        Enum.GetValues<ERoomPlanStatus>()
            .Where(x => display.TryGetValue(x.ToString(), out var number) && number != (byte)x)
            .Should().BeEmpty("cùng tên khác số ⇒ ép nhầm giữa hai enum ra màu sai mà không lỗi biên dịch — đổi tên thành viên enum nền");
    }

    [Fact]
    public void SoCuaHaiEnum_GiuNguyenNhuGiaoDienDangDung()
    {
        Enum.GetValues<ERoomPlanStatus>().Select(x => $"{x}={(byte)x}").Should().Equal("Vacant=0", "InHouse=1", "Booked=2", "Blocked=3", "Departing=4");
        Enum.GetValues<ERoomPlanDisplayStatus>().Select(x => $"{x}={(byte)x}").Should().Equal(
            "OutOfOrder=0", "DueOut=1", "Occupied=2", "Reserved=3", "Dirty=4", "Cleaning=5", "Clean=6", "Inspected=7", "DoNotDisturb=8");
    }
}
