using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Cấu hình kết nối kênh bán (MOD-16) — chỉ trong khách sạn của request. Một dòng mỗi khách sạn.</summary>
public interface IChannelConnectionRepository : IEntityBaseRepository<ChannelConnection>, IRoutedRepository<IChannelConnectionRepository>
{
    /// <summary>Cấu hình của khách sạn đang mở, không đọc khoá; chưa lưu lần nào ⇒ <c>null</c>.</summary>
    Task<ChannelConnectionRow?> GetRowAsync(CancellationToken ct = default);

    /// <summary>Dòng ĐANG THEO DÕI để sửa mà không giải mã khoá — chỉ sửa cột thường rồi lưu; đổi khoá bằng <see cref="OverwriteAuthKey"/>.</summary>
    Task<ChannelConnection?> LoadForWriteAsync(CancellationToken ct = default);

    void OverwriteAuthKey(ChannelConnection entity, string authKey);

    /// <summary>Đọc (giải mã) khoá đã lưu; lỗi khoá chủ ⇒ ném.</summary>
    Task<string?> ReadAuthKeyAsync(CancellationToken ct = default);

    /// <summary>«BookingStatusId → số cấu hình đang dùng» (DC-12, R-16-02-9).</summary>
    Task<Dictionary<int, int>> CountByBookingStatusAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

    Task<Dictionary<int, int>> CountByPartnerAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

    Task<Dictionary<int, int>> CountByPaymentAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);
}
