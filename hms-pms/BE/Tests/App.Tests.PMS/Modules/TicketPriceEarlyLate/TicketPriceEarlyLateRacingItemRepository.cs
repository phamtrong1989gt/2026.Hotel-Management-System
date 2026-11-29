using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using Moq;

namespace App.Tests.PMS.Modules.TicketPriceEarlyLate;

/// <summary>
/// Dựng tình huống «mốc chen vào giữa bước kiểm gom và giao dịch xoá của một dòng» (R-04-03-46): lần đếm ĐẦU chạy thẳng repository thật, ngay sau đó chạy <c>insert</c> rồi các lần đếm sau thấy mốc mới.
/// </summary>
public static class TicketPriceEarlyLateRacingItemRepository
{
    /// <summary>Hàm làm gì: bọc repository thật, chỉ chuyển tiếp <c>CountByHeaderAsync</c> (hàm duy nhất đường xoá tiêu đề dùng). Tham số: <paramref name="inner"/>; <paramref name="insert"/> — chen sau lần đếm đầu. Trả về: bản bọc.</summary>
    /// <param name="inner">Repository thật.</param>
    /// <param name="insert">Việc chen vào.</param>
    /// <returns>Repository bọc.</returns>
    public static ITicketPriceEALCheckInItemRepository Wrap(ITicketPriceEALCheckInItemRepository inner, Action insert)
    {
        var calls = 0;
        var mock = new Mock<ITicketPriceEALCheckInItemRepository>(MockBehavior.Strict);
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
