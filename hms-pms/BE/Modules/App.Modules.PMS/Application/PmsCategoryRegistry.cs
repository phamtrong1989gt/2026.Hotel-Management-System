using App.Modules.PMS.Domain;
using PTCore.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Registry danh mục của module PMS — tự dò thực thể gắn <c>[CategorySql]</c> trong namespace Domain và đưa vào gói <c>categoryData</c> (ô chọn / nhãn lưới ở module khác đọc từ kho cục bộ của trình duyệt, không gọi API).
/// Hiện KHÔNG có entity <c>[CategorySql]</c> (sáu danh mục MOD-01 đã theo khách sạn — A-97); registry vẫn nạp các enum <c>[CategoryEnum]</c>. Entity DÙNG CHUNG mới của module cần gắn <c>[CategorySql]</c> + DTO + repository + khai ánh xạ + đăng ký <c>AddOperationalCategoryCache&lt;T&gt;</c>
/// ở <c>PmsModule</c>, dịch vụ vá cache sau mỗi lần ghi (gate <c>CatalogMutationCacheContractTests</c>) — KHÔNG sửa lõi, KHÔNG sửa tệp này; entity THEO KHÁCH SẠN KHÔNG được gắn / đăng ký cache (A-84 mục 4).
/// </summary>
public sealed class PmsCategoryRegistry : ModuleCategoryRegistryBase
{
    /// <summary>
    /// Hàm làm gì: khởi tạo registry. Tham số: <paramref name="serviceProvider"/> — DI cho bộ dò thực thể. Trả về: không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="serviceProvider">Bộ cung cấp dịch vụ DI.</param>
    public PmsCategoryRegistry(IServiceProvider serviceProvider) : base(serviceProvider) { }

    /// <summary>Namespace bộ dò quét — lấy từ TYPE thật của Domain (không chuỗi cứng, bài học 11.149h).</summary>
    protected override string Namespace => typeof(GuestClass).Namespace!;
}
