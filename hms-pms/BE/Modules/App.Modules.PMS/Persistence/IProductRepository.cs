using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using PTCore.Persistence.Base;
using PTCore.Persistence.Sources;

namespace App.Modules.PMS.Persistence;

/// <summary>
/// Repository của <see cref="Product"/> (entity THEO KHÁCH SẠN — kế thừa <c>HotelScopedRepository</c>) — module Sản phẩm (F-02-11) là chủ; module MeasureUnit chỉ gọi <c>CountAsync</c> để đếm <c>Product.UnitId</c> trong khách sạn của request (đơn vị tính cũng theo khách sạn — A-97).
/// Mọi hàm chuẩn của <see cref="IEntityBaseRepository{T}"/> có sẵn.
/// </summary>
public interface IProductRepository : IEntityBaseRepository<Product>, IRoutedRepository<IProductRepository>
{
    /// <summary>
    /// Hàm làm gì: đếm sản phẩm theo từng giá trị <c>Status</c> bằng MỘT câu GROUP BY (hàng chip trạng thái), CHỈ trong khách sạn của request. Tham số: <paramref name="predicate"/> — điều kiện lọc của danh sách; <paramref name="ct"/> — token huỷ.
    /// Trả về: từ điển «Status → số sản phẩm» chỉ gồm nhóm có dòng. Tác dụng phụ: một lần đọc CSDL, không ghi.
    /// </summary>
    /// <param name="predicate">Điều kiện lọc.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Số sản phẩm theo trạng thái.</returns>
    Task<Dictionary<bool, int>> CountByStatusAsync(Expression<Func<Product, bool>> predicate, CancellationToken ct = default);
}
