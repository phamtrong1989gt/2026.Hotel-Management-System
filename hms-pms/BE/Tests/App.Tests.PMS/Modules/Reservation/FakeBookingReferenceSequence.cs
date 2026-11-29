using App.Modules.PMS.Persistence;

namespace App.Tests.PMS.Modules.Reservation;

/// <summary>Bộ cấp số GIẢ: đếm từ MAX phần số của mã trong bảng (như bản thật nhưng không khoá ứng dụng); ghi lại số lần gọi để chứng minh «lỗi giao dịch không tiêu số».</summary>
public sealed class FakeBookingReferenceSequence : IBookingReferenceSequence
{
    private readonly Func<int, int> _max;

    public FakeBookingReferenceSequence(Func<int, int> max) => _max = max;

    public int Calls { get; private set; }

    public Task<int> NextAsync(int year, TimeSpan timeout, CancellationToken ct = default)
    {
        Calls++;
        return Task.FromResult(_max(year) + 1);
    }
}
