using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Liên kết sản phẩm ↔ dịch vụ (MOD-02 · F-02-11; DDL <c>sql-table/ProductsService.sql</c>) — bảng DO MODULE KHÁC SỞ HỮU (chủ chức năng F-02-11 sinh sau); ở module Dịch vụ chỉ dùng để ĐẾM (khoá <c>BillType</c>, nhãn «Chưa gắn sản phẩm» — R-02-10-19/20)
/// và XOÁ các dòng của dịch vụ khi xoá thật (R-02-10-37). KHÔNG controller, dịch vụ, DTO ở đây. Khoá chính TỔ HỢP <c>(ProductId, ServiceId)</c>, KHÔNG <c>Id</c>, KHÔNG <c>HotelId</c> (cách ly qua dịch vụ cha đã nạp bằng repository có phạm vi) ⇒ repository thường.
/// </summary>
public class ProductsService : IAggregateRoot
{
    /// <summary>Sản phẩm (thành phần khoá chính) — không khoá ngoại.</summary>
    public int ProductId { get; set; }

    /// <summary>Dịch vụ (thành phần khoá chính) — chỉ mục <c>IX_ProductsService_ServiceId</c> phục vụ đếm / xoá theo dịch vụ.</summary>
    public int ServiceId { get; set; }
}
