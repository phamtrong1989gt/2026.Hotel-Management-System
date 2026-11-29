using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="PartnerReceipt"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — bảng của MOD-08; ở module Dịch vụ CHỈ ĐỌC để đếm <c>PartnerReceipt.ServiceId</c> (DC-12 — R-02-10-26/37).
/// Không có dịch vụ / controller đi kèm ở đây; module Phiếu thu đối tác dùng NGUYÊN repository này (không ghi đè phần đã có).
/// </summary>
public interface IPartnerReceiptRepository : IEntityBaseRepository<PartnerReceipt>, IRoutedRepository<IPartnerReceiptRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm phiếu thu đối tác theo từng dịch vụ bằng MỘT câu GROUP BY (nền của đếm tham chiếu DC-12 của Dịch vụ), CHỈ trong khách sạn của request (repository có phạm vi).
    /// Tham số: <paramref name="serviceIds"/> — các Id dịch vụ cần đếm; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «ServiceId → số phiếu thu» chỉ gồm dịch vụ CÓ phiếu. Tác dụng phụ: một lần đọc CSDL, không ghi; ngữ cảnh khách sạn rỗng ⇒ <c>HotelContextRequiredException</c> (fail-closed).
    /// </summary>
    /// <param name="serviceIds">Các Id dịch vụ cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số phiếu thu theo từng Id dịch vụ có tham chiếu.</returns>
    Task<Dictionary<int, int>> CountByServiceAsync(IReadOnlyCollection<int> serviceIds, CancellationToken ct = default);

    /// <summary>
    /// Hàm làm gì: đếm phiếu thu công nợ theo từng đối tác bằng MỘT câu GROUP BY trên <c>PartnerId</c> (module Partner #19 — đếm tham chiếu khi xoá đối tác, DC-12; chỉ mục <c>IX_PartnerReceipt_PartnerId</c>).
    /// Tham số: <paramref name="partnerIds"/> — Id đối tác; <paramref name="ct"/> — token huỷ. Trả về: «PartnerId → số phiếu» chỉ gồm đối tác CÓ phiếu. Tác dụng phụ: một lần đọc; ngữ cảnh khách sạn rỗng ⇒ ném (fail-closed).
    /// </summary>
    /// <param name="partnerIds">Các Id đối tác cần đếm.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số phiếu thu theo từng đối tác.</returns>
    Task<Dictionary<int, int>> CountByPartnerAsync(IReadOnlyCollection<int> partnerIds, CancellationToken ct = default);
}
