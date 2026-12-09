namespace App.Modules.PMS.Application;

/// <summary>Tra bộ chuyển đổi ĐÃ CÀI theo mã nhà cung cấp (DEV CHỐT 2). Không có ⇒ null ⇒ dịch vụ trả <c>PROVIDER_ADAPTER_MISSING</c> (fail-closed).</summary>
public interface IEInvoiceAdapterRegistry
{
    /// <summary>Hàm làm gì: tìm bộ chuyển đổi theo mã ĐÚNG CHỮ. Tham số: <paramref name="providerCode"/>. Trả về: bộ chuyển đổi hoặc null. Tác dụng phụ: không.</summary>
    /// <param name="providerCode">Mã nhà cung cấp.</param>
    /// <returns>Bộ chuyển đổi hoặc null.</returns>
    IEInvoiceAdapter? Find(string? providerCode);
}
