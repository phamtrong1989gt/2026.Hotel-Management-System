namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Giữ mã thông báo trong tiến trình, dùng chung mọi khách sạn; chỉ MỘT luồng xin tại một thời điểm (R-16-01-16). Đăng ký singleton.</summary>
public sealed class HotelLinkTokenCache
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private HotelLinkToken? _token;

    public async Task<HotelLinkResult<HotelLinkToken>> GetAsync(DateTime now, Func<CancellationToken, Task<HotelLinkResult<HotelLinkToken>>> fetch, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            if (_token is { } current && now < current.RefreshAt)
                return new HotelLinkResult<HotelLinkToken> { Data = current };

            var fetched = await fetch(ct);
            _token = fetched.Ok ? fetched.Data : null;
            return fetched;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Bỏ mã bị từ chối; mã đã được luồng khác thay thì giữ nguyên.</summary>
    public void Invalidate(HotelLinkToken rejected)
        => Interlocked.CompareExchange(ref _token, null, rejected);
}
