using System.Linq.Expressions;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dựng điều kiện lọc DANH SÁCH khách từ lệnh tìm — dùng chung cho lưới (SearchPaged) và Xuất Excel nên «theo bộ lọc» cho đúng tập dòng đang thấy (R-03-03-40/41/62).
/// </summary>
public static class CustomerListFilter
{
    /// <summary>Câu báo khi ô có thể mang số giấy tờ đi cùng bộ lọc nâng cao.</summary>
    public const string AdvancedWithCardMessage = "Bộ lọc nâng cao không dùng chung với ô Số giấy tờ. Xoá ô Số giấy tờ hoặc bỏ bộ lọc nâng cao.";

    /// <summary>
    /// Hàm làm gì: chốt của hai đường đọc bằng GET dành cho bộ lọc nâng cao (A-243) — ô có thể mang số giấy tờ thì từ chối, để không ai dùng đường này mà đưa số giấy tờ lên địa chỉ.
    /// Tham số: <paramref name="command"/> — lệnh tìm. Trả về: câu lỗi, hoặc null khi được chạy. Tác dụng phụ: không.
    /// </summary>
    /// <param name="command">Lệnh tìm.</param>
    /// <returns>Câu lỗi hoặc null.</returns>
    public static string? AdvancedQueryError(CustomerSearchPagedCommand command)
        => string.IsNullOrWhiteSpace(command.CardKeyword) && string.IsNullOrWhiteSpace(command.Keyword) ? null : AdvancedWithCardMessage;

    /// <summary>
    /// Hàm làm gì: ghép bộ lọc cột (họ tên, điện thoại, email, số giấy tờ, nhân viên chăm sóc, hạng khách, quốc tịch, giới tính), ô tìm gộp và hai bộ lọc đồng ý (kênh chưa có dòng = không đồng ý — R-03-04-4).
    /// Tham số: <paramref name="command"/> — lệnh tìm; <paramref name="consents"/> — repository đồng ý; <paramref name="crossHotelId"/> — khách sạn đang đọc chéo, null = khách sạn của vai trò; <paramref name="ct"/> — token huỷ; <paramref name="partialNumber"/> — quyền Customer/Detail (lọc số giấy tờ kiểu «chứa»).
    /// Trả về: biểu thức lọc (KHÔNG gồm lọc khách sạn — việc của repository). Tác dụng phụ: tối đa hai lần đọc bảng đồng ý.
    /// </summary>
    /// <param name="command">Lệnh tìm.</param>
    /// <param name="consents">Repository đồng ý.</param>
    /// <param name="crossHotelId">Khách sạn đọc chéo.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <param name="partialNumber">Được lọc số giấy tờ kiểu «chứa».</param>
    /// <returns>Điều kiện.</returns>
    public static async Task<Expression<Func<Customer, bool>>> BuildAsync(CustomerSearchPagedCommand command, ICustomerChannelConsentRepository consents, int? crossHotelId, bool partialNumber, CancellationToken ct)
    {
        var predicate = SearchBuilder.BuildPredicate<Customer, CustomerSearchPagedCommand>(command);
        // Mỗi ô lọc cột một điều kiện (ghép VÀ). Chuỗi không còn gì sau chuẩn hoá (vd chữ cái ở ô Điện thoại) ⇒ không khách nào khớp — KHÔNG được coi là «không lọc».
        if (!string.IsNullOrWhiteSpace(command.NameKeyword))
            predicate = CustomerQueries.And(predicate, CustomerQueries.ByName(command.NameKeyword));
        if (!string.IsNullOrWhiteSpace(command.PhoneKeyword))
            predicate = CustomerQueries.And(predicate, CustomerQueries.ByPhone(command.PhoneKeyword) ?? (x => false));
        if (!string.IsNullOrWhiteSpace(command.EmailKeyword))
            predicate = CustomerQueries.And(predicate, CustomerQueries.ByEmail(command.EmailKeyword));
        if (!string.IsNullOrWhiteSpace(command.CardKeyword))
            predicate = CustomerQueries.And(predicate, CustomerQueries.ByIdentificationCard(command.CardKeyword, partialNumber) ?? (x => false));
        if (!string.IsNullOrWhiteSpace(command.Keyword))
            predicate = CustomerQueries.And(predicate, CustomerQueries.QuickSearch(command.Keyword, partialNumber));
        if (command.ExcludeReadOnly == true)
            predicate = CustomerQueries.And(predicate, x => !x.IsAnonymized && x.MergedIntoId == null);   // R-03-07-2/4: ô tìm hồ sơ còn lại của hộp gộp

        (bool? Wanted, ENotificationChannel Channel)[] filters = [(command.ConsentEmail, ENotificationChannel.Email), (command.ConsentSms, ENotificationChannel.Sms)];
        foreach (var (wanted, channel) in filters)
        {
            if (wanted is not { } allowed)
                continue;
            var ids = await AllowedCustomerIdsAsync(consents, channel, crossHotelId, ct);
            predicate = CustomerQueries.And(predicate, allowed ? x => ids.Contains(x.Id) : x => !ids.Contains(x.Id));
        }
        return predicate;
    }

    private static async Task<List<int>> AllowedCustomerIdsAsync(ICustomerChannelConsentRepository consents, ENotificationChannel channel, int? crossHotelId, CancellationToken ct)
    {
        if (crossHotelId is { } hotelId)
            return (await consents.GetAllFromHotelAsync(hotelId, x => x.Channel == channel && x.IsAllowed, ct)).Select(x => x.CustomerId).ToList();   // CHỈ ĐỌC
        return await consents.SearchAsync(x => x.Channel == channel && x.IsAllowed, select: x => x.CustomerId, cancellationToken: ct);
    }
}
