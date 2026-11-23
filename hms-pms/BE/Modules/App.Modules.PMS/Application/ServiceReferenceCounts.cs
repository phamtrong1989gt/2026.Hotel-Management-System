using App.Modules.PMS.Application.DTO;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kết quả đếm tham chiếu DC-12 của một LÔ dịch vụ (R-02-10-35/36/37): giao dịch (<c>Transaction.ServiceId</c>) + phiếu thu đối tác (<c>PartnerReceipt.ServiceId</c>) + dòng gán cấu hình (<c>HotelServiceBinding</c>, kèm mã đang giữ).
/// <c>ProductsService</c> KHÔNG tính (R-02-10-37 — dịch vụ chỉ còn liên kết sản phẩm vẫn xoá được). Số của mọi bảng đều CHỈ trong khách sạn của request (repository có phạm vi).
/// </summary>
internal sealed class ServiceReferenceCounts
{
    /// <summary>Tên bảng giao dịch trong kết quả đếm.</summary>
    public const string TableTransaction = "Transaction";

    /// <summary>Tên bảng phiếu thu đối tác trong kết quả đếm.</summary>
    public const string TableReceipt = "PartnerReceipt";

    /// <summary>Tên bảng gán cấu hình trong kết quả đếm.</summary>
    public const string TableBinding = "HotelServiceBinding";

    private readonly Dictionary<int, int> _transactions;
    private readonly Dictionary<int, int> _receipts;
    private readonly Dictionary<int, string> _bindings;

    /// <summary>
    /// Hàm làm gì: gom ba kết quả đếm thành một đối tượng tra theo Id dịch vụ.
    /// Tham số: <paramref name="transactions"/> — «ServiceId → số giao dịch»; <paramref name="receipts"/> — «ServiceId → số phiếu thu»; <paramref name="bindings"/> — «ServiceId → mã cấu hình đang giữ». Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="transactions">Số giao dịch theo dịch vụ.</param>
    /// <param name="receipts">Số phiếu thu đối tác theo dịch vụ.</param>
    /// <param name="bindings">Mã cấu hình đang giữ theo dịch vụ.</param>
    public ServiceReferenceCounts(Dictionary<int, int> transactions, Dictionary<int, int> receipts, Dictionary<int, string> bindings)
    {
        _transactions = transactions;
        _receipts = receipts;
        _bindings = bindings;
    }

    /// <summary>Số giao dịch của dịch vụ.</summary>
    /// <param name="serviceId">Id dịch vụ.</param>
    /// <returns>Số giao dịch.</returns>
    public int Transactions(int serviceId) => _transactions.GetValueOrDefault(serviceId);

    /// <summary>Số phiếu thu đối tác của dịch vụ.</summary>
    /// <param name="serviceId">Id dịch vụ.</param>
    /// <returns>Số phiếu thu.</returns>
    public int Receipts(int serviceId) => _receipts.GetValueOrDefault(serviceId);

    /// <summary>Mã cấu hình đang giữ dịch vụ (null = không gán).</summary>
    /// <param name="serviceId">Id dịch vụ.</param>
    /// <returns>Mã cấu hình hoặc null.</returns>
    public string? BindingCode(int serviceId) => _bindings.GetValueOrDefault(serviceId);

    /// <summary>Số tham chiếu CHẶN Ngừng sử dụng: dòng gán cấu hình (0 hoặc 1 — mỗi dịch vụ gán tối đa một mã).</summary>
    /// <param name="serviceId">Id dịch vụ.</param>
    /// <returns>1 nếu đang gán, ngược lại 0.</returns>
    public int Blocking(int serviceId) => _bindings.ContainsKey(serviceId) ? 1 : 0;

    /// <summary>Tổng số bản ghi tham chiếu (giao dịch + phiếu thu + dòng gán) — dùng cho IN_USE và khoá <c>IsCash</c>.</summary>
    /// <param name="serviceId">Id dịch vụ.</param>
    /// <returns>Tổng số tham chiếu.</returns>
    public int Total(int serviceId) => Transactions(serviceId) + Receipts(serviceId) + Blocking(serviceId);

    /// <summary>
    /// Hàm làm gì: dựng danh sách «bảng → số» của MỘT dịch vụ, chỉ bảng có tổng &gt; 0, theo thứ tự Transaction, PartnerReceipt, HotelServiceBinding (cho <c>CountReferences</c>).
    /// Tham số: <paramref name="serviceId"/> — Id dịch vụ. Trả về: danh sách DTO. Tác dụng phụ: không.
    /// </summary>
    /// <param name="serviceId">Id dịch vụ.</param>
    /// <returns>Các bảng có tham chiếu.</returns>
    public List<ServiceReferenceCountDTO> ToItems(int serviceId)
    {
        var items = new List<ServiceReferenceCountDTO>();
        if (Transactions(serviceId) > 0)
            items.Add(new ServiceReferenceCountDTO { TableName = TableTransaction, Count = Transactions(serviceId) });
        if (Receipts(serviceId) > 0)
            items.Add(new ServiceReferenceCountDTO { TableName = TableReceipt, Count = Receipts(serviceId) });
        if (Blocking(serviceId) > 0)
            items.Add(new ServiceReferenceCountDTO { TableName = TableBinding, Count = 1, ActiveCount = 1, BindingCode = BindingCode(serviceId) });
        return items;
    }
}
