using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// ĐIỂM NỐI HẸP phía Folio (MOD-08) cho ghi kho tự động K59 của MOD-12 (F-12-05; A-118 DEV CHỐT 2; A-08: interface do module tầng thấp công bố, cài ở module phụ thuộc, gọi qua DI).
/// <see cref="FolioService"/> gọi MỘT lần sau khi lưu một giao dịch có dòng sản phẩm (hoặc giao dịch đảo dấu), TRONG CÙNG giao dịch CSDL — thay EV-05 / EV-06 đồng bộ khi outbox / inbox của lõi chưa có (A-55).
/// Bên cài ném <see cref="FolioAbortException"/> (mã + câu) khi phải làm hỏng cả giao dịch ghi tiền (R-12-05-13); Folio KHÔNG đổi logic tiền, khoá, ca vì điểm nối này.
/// </summary>
public interface IFolioStockSink
{
    /// <summary>
    /// Hàm làm gì: khoá độc quyền (khoá tồn) — MỘT lần, theo Id TĂNG DẦN — các sản phẩm trong <paramref name="productIds"/> mà bên nhận có thể ghi dòng kho (R-12-05-16, R-12-05-19: TX-21 giữ khoá Product của MỌI sản phẩm
    /// bật kho thuộc giao dịch cũ và mới). Folio gọi SAU khoá Transaction và TRƯỚC lần ghi đầu; <see cref="OnTransactionInsertedAsync"/> chỉ ghi cho sản phẩm đã khoá ở đây (thiếu ⇒ lỗi lập trình, fail-closed).
    /// Tham số: <paramref name="productIds"/> — hợp sản phẩm của mọi dòng sắp chèn (kể cả dòng gốc sẽ đảo); <paramref name="timeout"/> — thời hạn chờ khoá của lệnh Folio; <paramref name="ct"/> — token huỷ.
    /// Trả về: không. Tác dụng phụ: giữ khoá hàng <c>Product</c> tới hết giao dịch; chờ quá hạn ⇒ <see cref="FolioAbortException"/> <c>ERR-BUSY</c>.
    /// </summary>
    /// <param name="productIds">Sản phẩm của các dòng sắp chèn.</param>
    /// <param name="timeout">Thời hạn chờ khoá.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tác vụ.</returns>
    Task LockProductsAsync(IReadOnlyCollection<int> productIds, TimeSpan timeout, CancellationToken ct);

    /// <summary>
    /// Hàm làm gì: nhận một giao dịch vừa ghi (đã có <c>Id</c>) cùng các dòng sản phẩm của nó (đã có <c>Id</c>). Tham số: <paramref name="row"/> — giao dịch (<c>ReferentType</c> 1 = đảo dấu ⇒ EV-06, khác ⇒ EV-05);
    /// <paramref name="items"/> — dòng sản phẩm của chính giao dịch đó (có thể rỗng với giao dịch đảo dấu); <paramref name="ct"/> — token huỷ.
    /// Trả về: không. Tác dụng phụ: có thể INSERT dòng <c>StockMovement</c> + phát EV-13 trong giao dịch đang mở; lỗi ⇒ ném (Folio hoàn cả giao dịch).
    /// </summary>
    /// <param name="row">Giao dịch vừa ghi.</param>
    /// <param name="items">Dòng sản phẩm của giao dịch.</param>
    /// <param name="ct">Token huỷ.</param>
    /// <returns>Tác vụ.</returns>
    Task OnTransactionInsertedAsync(Transaction row, IReadOnlyList<TransactionItem> items, CancellationToken ct);
}
