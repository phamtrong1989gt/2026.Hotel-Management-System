namespace App.Modules.PMS.Application;

/// <summary>Cài đặt <see cref="IEInvoiceAdapterRegistry"/> trên mọi <see cref="IEInvoiceAdapter"/> đã đăng ký DI (hiện chỉ bộ giả lập — DEV CHỐT 2).</summary>
public sealed class EInvoiceAdapterRegistry : IEInvoiceAdapterRegistry
{
    private readonly IReadOnlyList<IEInvoiceAdapter> _adapters;

    /// <summary>Hàm làm gì: dựng bảng tra. Tham số: <paramref name="adapters"/> — bộ chuyển đổi đã đăng ký. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="adapters">Bộ chuyển đổi.</param>
    public EInvoiceAdapterRegistry(IEnumerable<IEInvoiceAdapter> adapters)
    {
        _adapters = adapters.ToList();
    }

    /// <inheritdoc />
    public IEInvoiceAdapter? Find(string? providerCode)
        => string.IsNullOrEmpty(providerCode) ? null : _adapters.FirstOrDefault(x => string.Equals(x.ProviderCode, providerCode, StringComparison.Ordinal));
}
