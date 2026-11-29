using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>Repository của <see cref="EInvoiceProviderConfigValue"/> (khoá riêng, THEO KHÁCH SẠN). Đọc cờ KHÔNG giải mã; đường ghi nạp theo dõi.</summary>
public interface IEInvoiceProviderConfigValueRepository : IEntityBaseRepository<EInvoiceProviderConfigValue>, IRoutedRepository<IEInvoiceProviderConfigValueRepository>
{
    /// <summary>Hàm làm gì: tên khoá + cờ đã đặt của một cấu hình. Tham số: <paramref name="providerConfigId"/> — cấu hình; <paramref name="ct"/> — token huỷ. Trả về: các khoá đã lưu (kể cả đã xoá giá trị). Tác dụng phụ: một lần đọc, không giải mã.</summary>
    /// <param name="providerConfigId">Cấu hình.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Trạng thái khoá.</returns>
    Task<List<EInvoiceProviderKeyState>> GetKeyStatesAsync(int providerConfigId, CancellationToken ct = default);

    /// <summary>Hàm làm gì: nạp THEO DÕI mọi dòng khoá của một cấu hình để sửa (giải mã trong bộ nhớ máy chủ). Tham số: <paramref name="providerConfigId"/> — cấu hình; <paramref name="ct"/> — token huỷ. Trả về: các dòng đang theo dõi. Tác dụng phụ: một lần đọc.</summary>
    /// <param name="providerConfigId">Cấu hình.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Dòng khoá.</returns>
    Task<List<EInvoiceProviderConfigValue>> GetTrackedByConfigAsync(int providerConfigId, CancellationToken ct = default);
}
