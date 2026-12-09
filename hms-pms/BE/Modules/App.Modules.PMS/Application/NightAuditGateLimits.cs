namespace App.Modules.PMS.Application;

/// <summary>Thời hạn của một lần chạy cổng (R-11-02-10, R-11-03-13): <paramref name="PerCheck"/> = CF-12 <c>Hotel.GateCheckTimeoutSeconds</c> (mặc định 15 giây); <paramref name="Total"/> = CF-31 <c>Hotel.GateRunTimeoutSeconds</c> (trống đọc là 60 giây).</summary>
/// <param name="PerCheck">Hạn mỗi kiểm.</param>
/// <param name="Total">Hạn cả lần chạy.</param>
public sealed record NightAuditGateLimits(TimeSpan PerCheck, TimeSpan Total)
{
    /// <summary>Hàm làm gì: đọc CF-12 / CF-31 của khách sạn (trống / không hợp lệ ⇒ mặc định của <see cref="HotelDefaults"/>; CF-31 không nhỏ hơn CF-12). Tham số: hai giá trị giây. Trả về: thời hạn. Tác dụng phụ: không.</summary>
    /// <param name="checkSeconds">CF-12.</param>
    /// <param name="runSeconds">CF-31.</param>
    /// <returns>Thời hạn.</returns>
    public static NightAuditGateLimits From(int? checkSeconds, int? runSeconds)
    {
        var perCheck = checkSeconds is > 0 ? checkSeconds.Value : HotelDefaults.GateCheckTimeoutSeconds;
        var total = runSeconds is > 0 ? runSeconds.Value : HotelDefaults.GateRunTimeoutSeconds;
        return new NightAuditGateLimits(TimeSpan.FromSeconds(perCheck), TimeSpan.FromSeconds(Math.Max(total, perCheck)));
    }
}
