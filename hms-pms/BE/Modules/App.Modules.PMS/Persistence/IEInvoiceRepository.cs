using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;
using System.Linq.Expressions;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="EInvoice"/> (THEO KHÁCH SẠN) — bảng của chức năng hoá đơn, ở module cấu hình CHỈ ĐỌC bằng hai hàm chiếu (không nạp cột người mua). Module hoá đơn dùng NGUYÊN repository này và thêm phần của nó khi sinh (luật B1–B2).
/// </summary>
public interface IEInvoiceRepository : IEntityBaseRepository<EInvoice>, IRoutedRepository<IEInvoiceRepository>
{
    /// <summary>Hàm làm gì: đếm hoá đơn theo từng cấu hình đã dùng (R-09-04-39). Tham số: <paramref name="providerConfigIds"/> — các cấu hình; <paramref name="ct"/> — token huỷ. Trả về: từ điển chỉ gồm cấu hình CÓ hoá đơn. Tác dụng phụ: một lần đọc; danh sách rỗng ⇒ không truy vấn.</summary>
    /// <param name="providerConfigIds">Các Id cấu hình.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số hoá đơn theo cấu hình.</returns>
    Task<Dictionary<int, int>> CountByProviderConfigAsync(IReadOnlyCollection<int> providerConfigIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm hoá đơn (MỌI trạng thái) theo người mua được chọn từ danh mục — <c>BuyerSourceType</c> + <c>BuyerSourceId</c> — bằng MỘT câu GROUP BY (R-03-02-20, R-03-03-36, dev 2026-12-09: xoá đối tác / khách không được làm mất người mua của hoá đơn đã lập).
    /// Tham số: <paramref name="buyerSourceType"/> — nguồn người mua (1 đối tác, 2 khách); <paramref name="buyerSourceIds"/> — các Id cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «Id → số hoá đơn» chỉ gồm Id CÓ hoá đơn. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="buyerSourceType">Nguồn người mua (<see cref="EInvoiceBuyerSourceType"/>).</param>
    /// <param name="buyerSourceIds">Các Id đối tác / khách cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số hoá đơn theo từng Id có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByBuyerAsync(EInvoiceBuyerSourceType buyerSourceType, IReadOnlyCollection<int> buyerSourceIds, CancellationToken ct = default);

    /// <summary>Hàm làm gì: hoá đơn đã ký chưa phát hành (<c>Status</c> Signed, <c>InvoiceNumber</c> trống) của khách sạn (R-09-04-14). Tham số: <paramref name="take"/> — số mã tối đa; <paramref name="ct"/> — token huỷ. Trả về: tổng và các mã đầu theo <c>Id</c>. Tác dụng phụ: tối đa hai lần đọc.</summary>
    /// <param name="take">Số mã tối đa.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Tổng và mã.</returns>
    Task<EInvoiceUnissuedSummary> GetSignedUnissuedAsync(int take, CancellationToken ct = default);

    /// <summary>Hàm làm gì: đếm hoá đơn theo trạng thái cho hàng chip (module #34). Tham số: <paramref name="predicate"/> — bộ lọc (không gồm trạng thái); <paramref name="ct"/> — token huỷ. Trả về: số theo trạng thái (chỉ trạng thái có hoá đơn). Tác dụng phụ: một lần đọc.</summary>
    /// <param name="predicate">Bộ lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số hoá đơn theo trạng thái.</returns>
    Task<Dictionary<EInvoiceStatus, int>> CountByStatusAsync(Expression<Func<EInvoice, bool>> predicate, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: NA-30 phần (a) / bộ lọc Kiểm Đóng ngày = 1 (F-09-06 R-09-06-47, 11; #35) — hoá đơn Signed / Issued / Adjusted ký trong khoảng NỬA MỞ (<paramref name="signedAfter"/>, <paramref name="signedUpTo"/>] có <c>TotalAmount</c> khác tổng giao dịch nguồn.
    /// Tham số: hai mốc (giờ UTC+7, so đủ thời điểm); token huỷ. Trả về: các dòng lệch (SignedAt, Id tăng). Tác dụng phụ: chỉ đọc (tổng tại CSDL).
    /// </summary>
    /// <param name="signedAfter">Mốc đầu (không tính).</param>
    /// <param name="signedUpTo">Mốc cuối (tính).</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Các hoá đơn lệch nguồn.</returns>
    Task<List<EInvoiceSourceMismatchRow>> GetSourceMismatchesAsync(DateTime signedAfter, DateTime signedUpTo, CancellationToken ct = default);
}
