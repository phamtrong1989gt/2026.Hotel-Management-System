using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.TicketPriceForHour;

/// <summary>Bọc repository mốc: sau LẦN ĐẾM ĐẦU TIÊN (bước kiểm gom của lô xoá) thì chen thêm mốc, để lần đếm trong giao dịch của dòng thấy mốc mới.</summary>
public static class TicketPriceForHourRacingItemRepository
{
    /// <summary>Dựng bộ bọc.</summary>
    /// <param name="inner">Repository thật.</param>
    /// <param name="insert">Việc chen giữa chừng.</param>
    /// <returns>Repository đã bọc (chỉ hàm đếm).</returns>
    public static ITicketPriceForHourItemRepository Wrap(ITicketPriceForHourItemRepository inner, Action insert)
    {
        var calls = 0;
        var mock = new Mock<ITicketPriceForHourItemRepository>(MockBehavior.Strict);
        mock.Setup(x => x.CountByHeaderAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .Returns(async (IReadOnlyCollection<int> ids, CancellationToken ct) =>
            {
                var result = await inner.CountByHeaderAsync(ids, ct);
                if (calls++ == 0) insert();
                return result;
            });
        return mock.Object;
    }
}
