namespace App.Modules.PMS.Application;

public interface IChannelOrderCleaner
{
    /// <summary>Làm trống dữ liệu khách của đơn đã trả phòng quá 30 ngày (R-16-06-12) — khách sạn của request. Trả số đơn đã dọn.</summary>
    Task<int> ClearExpiredAsync(CancellationToken ct = default);
}
