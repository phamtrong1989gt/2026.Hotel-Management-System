using System.Collections;
using App.Modules.PMS.Application;
using PTCore.Domain.Core;

namespace App.Tests.PMS.Architecture;

/// <summary>
/// A-241 (K1-9): hộp cảnh báo Ngừng sử dụng phải nêu phần ĐANG MỞ của số tham chiếu. Mỗi danh mục gieo ĐỦ mọi trạng thái, trạng thái <c>s</c> có 2^s bản ghi (chọn nhầm trạng thái là lệch số), cộng bản ghi của khách sạn khác,
/// rồi so <c>OpenCount</c> ở cả hai hàm đếm: một bản ghi (hộp Sửa) và theo lô (ngừng hàng loạt).
/// </summary>
public sealed class CatalogOpenUsageTests
{
    private const int Id = 100;

    private static readonly IReadOnlyDictionary<string, Type> Services = new Dictionary<string, Type>
    {
        ["Payment"] = typeof(IPaymentService), ["BookingStatus"] = typeof(IBookingStatusService), ["Partner"] = typeof(IPartnerService), ["PartnerGroup"] = typeof(IPartnerGroupService),
        ["Product"] = typeof(IProductService), ["ComplaintCategory"] = typeof(IComplaintCategoryService),
    };

    /// <summary>Trạng thái 0…<paramref name="count"/> - 1, trạng thái s lặp 2^s lần.</summary>
    private static IEnumerable<int> Statuses(int count) => Enumerable.Range(0, count).SelectMany(s => Enumerable.Repeat(s, 1 << s));

    /// <summary>Gieo bản ghi tham chiếu: đơn No-show 0 · Booked 1 · Cancelled 2 · In-house 3 · Checked out 4; khiếu nại Mới 0 · Xong 1 · Đang xử lý 2; phiếu kiểm kê Nháp 0 · Chờ duyệt 1 · Đã ghi 2 · Từ chối 3.</summary>
    private static void Seed(CatalogRowSeeder seeder, string catalog, bool active)
    {
        seeder.Insert(catalog, new() { ["Id"] = Id, ["Status"] = active ? 1 : 0 });
        switch (catalog)
        {
            case "ComplaintCategory":
                foreach (var status in Statuses(3)) seeder.Insert("Complaint", new() { ["ComplaintCategoryId"] = Id, ["Status"] = status });
                seeder.Insert("Complaint", new() { ["ComplaintCategoryId"] = Id, ["Status"] = 0, ["HotelId"] = 2 });
                break;
            case "Product":
                foreach (var (hotel, first, orders, counts) in new[] { (1, 0, Enumerable.Range(0, 5), Enumerable.Range(0, 4)), (2, 50, [1, 3], [0, 1]) })   // khách sạn 2: chỉ việc đang mở, không được đếm lẫn
                {
                    foreach (var status in orders)
                    {
                        seeder.Insert("Reservation", new() { ["Id"] = 200 + first + status, ["Status"] = status, ["BookingReference"] = $"R{hotel}{status}", ["HotelId"] = hotel });
                        seeder.Insert("Transaction", new() { ["Id"] = 300 + first + status, ["ReservationId"] = 200 + first + status, ["HotelId"] = hotel });
                        for (var i = 0; i < 1 << status; i++) seeder.Insert("TransactionItem", new() { ["ProductId"] = Id, ["TransactionId"] = 300 + first + status, ["HotelId"] = hotel });
                    }
                    foreach (var status in counts)
                    {
                        for (var i = 0; i < 1 << status; i++)   // một phiếu chỉ có MỘT dòng mỗi sản phẩm ⇒ nhiều phiếu
                        {
                            var countId = 400 + hotel * 100 + (1 << status) + i;
                            seeder.Insert("StockCount", new() { ["Id"] = countId, ["Status"] = status, ["HotelId"] = hotel });
                            seeder.Insert("StockCountLine", new() { ["ProductId"] = Id, ["StockCountId"] = countId, ["HotelId"] = hotel });
                        }
                    }
                }
                seeder.Insert("StockMovement", new() { ["ProductId"] = Id });
                break;
            default:
                foreach (var (status, index) in Statuses(5).Select((status, index) => (status, index))) seeder.Insert("Reservation", new() { [catalog + "Id"] = Id, ["Status"] = status, ["BookingReference"] = "R" + index });
                seeder.Insert("Reservation", new() { [catalog + "Id"] = Id, ["Status"] = 1, ["BookingReference"] = "R99", ["HotelId"] = 2 });
                break;
        }
    }

    private static async Task<List<string>> CountAsync(string catalog, bool batch, bool active = true)
    {
        var response = batch
            ? await CatalogServiceProbe.CallAsync(Services[catalog], "CountReferencesBatch", [typeof(BatchActionRequest), typeof(CancellationToken)], [new BatchActionRequest { SelectedIds = [Id] }, CancellationToken.None], s => Seed(s, catalog, active))
            : await CatalogServiceProbe.CallAsync(Services[catalog], "CountReferences", [typeof(int), typeof(CancellationToken)], [Id, CancellationToken.None], s => Seed(s, catalog, active));
        ((bool)response.GetType().GetProperty("Status")!.GetValue(response)!).Should().BeTrue((string?)response.GetType().GetProperty("Message")!.GetValue(response));
        return ((IEnumerable)response.GetType().GetProperty("Data")!.GetValue(response)!).Cast<object>()
            .Select(x => $"{x.GetType().GetProperty(batch ? "Id" : "TableName")!.GetValue(x)}:{x.GetType().GetProperty("Count")!.GetValue(x)}/{x.GetType().GetProperty("OpenCount")!.GetValue(x)}").ToList();
    }

    [Theory]
    [InlineData("Payment", "Reservation:31/10")]
    [InlineData("BookingStatus", "Reservation:31/10")]
    [InlineData("Partner", "Reservation:31/10")]
    [InlineData("PartnerGroup", "Reservation:31/10")]
    [InlineData("ComplaintCategory", "Complaint:7/5")]
    [InlineData("Product", "TransactionItem:31/10", "StockMovement:1/0", "StockCountLine:15/3")]
    public async Task HopSua_DemPhanDangMo_TrongKhachSan(string catalog, params string[] expected)
        => (await CountAsync(catalog, batch: false)).Should().Equal(expected);

    [Theory]
    [InlineData("Payment", "100:31/10")]
    [InlineData("BookingStatus", "100:31/10")]
    [InlineData("Partner", "100:31/10")]
    [InlineData("PartnerGroup", "100:31/10")]
    [InlineData("ComplaintCategory", "100:7/5")]
    [InlineData("Product", "100:47/13")]
    public async Task NgungHangLoat_DemPhanDangMo_TungDong(string catalog, string expected)
        => (await CountAsync(catalog, batch: true)).Should().Equal(expected);

    /// <summary>Hai danh mục này dùng chung hàm đếm theo lô với Xoá nên dòng đã Ngừng vẫn được trả, nhưng không còn gì để cảnh báo.</summary>
    [Theory]
    [InlineData("Partner")]
    [InlineData("PartnerGroup")]
    public async Task NgungHangLoat_DongDaNgung_KhongTinhDangMo(string catalog)
        => (await CountAsync(catalog, batch: true, active: false)).Should().Equal("100:31/0");
}
