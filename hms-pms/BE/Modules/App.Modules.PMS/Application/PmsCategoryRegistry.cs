using App.Modules.PMS.Domain;
using PTCore.Application;

namespace App.Modules.PMS.Application;

/// <summary>
/// Registry danh mục của module PMS — tự dò thực thể gắn <c>[CategorySql]</c> trong namespace Domain và đưa vào gói <c>categoryData</c> (ô chọn / nhãn lưới ở module khác đọc từ kho cục bộ của trình duyệt, không gọi API).
/// Hiện có: <c>GuestClasses</c> (<c>MinGuestClassDTO</c>), <c>Units</c> (<c>MinUnitDTO</c>), <c>BookingStatuses</c> (<c>MinBookingStatusDTO</c>), <c>ComplaintCategories</c> (<c>MinComplaintCategoryDTO</c>), <c>Payments</c> (<c>MinPaymentDTO</c>). Entity mới của module chỉ cần gắn <c>[CategorySql]</c> + DTO + repository + khai ánh xạ — KHÔNG sửa lõi, KHÔNG sửa tệp này.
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
