using System.Linq.Expressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Persistence.Base;

namespace App.Modules.PMS.Application;

/// <summary>
/// Điều kiện truy vấn khách chạy TRONG CSDL, dùng chung giữa danh sách, xuất, hộp cảnh báo trùng, Nhập Excel, CMD-04 và VW-09: tìm nhanh (R-03-03-40) và so trùng theo số giấy tờ / điện thoại chuẩn hoá (R-03-03-12/19/24).
/// Chỉ dựng biểu thức — việc LỌC THEO KHÁCH SẠN là của repository có phạm vi.
/// </summary>
public static class CustomerQueries
{
    /// <summary>
    /// Số điện thoại đang lưu sau khi bỏ ký tự phân cách (dịch được sang SQL <c>REPLACE</c>). Cột lưu nguyên văn nên có thể chứa tab, xuống dòng, dấu cách không ngắt (U+00A0, hay gặp khi dán từ bảng tính / trang web) —
    /// <see cref="CustomerRules.NormalizePhone"/> coi chúng là khoảng trắng thì câu truy vấn cũng phải bỏ.
    /// </summary>
    private static readonly Expression<Func<Customer, string>> _strippedPhone =
        x => x.Phone!.Replace(" ", "").Replace("\t", "").Replace("\r", "").Replace("\n", "").Replace("\u00A0", "").Replace(".", "").Replace("-", "").Replace("(", "").Replace(")", "");

    /// <summary>
    /// Hàm làm gì: điều kiện tìm gộp — HOẶC của bốn điều kiện cột (<see cref="ByName"/> · <see cref="ByEmail"/> · <see cref="ByIdentificationCard"/> · <see cref="ByPhone"/>).
    /// Tham số: <paramref name="keyword"/> — chuỗi nhập (khác trống); <paramref name="partialNumber"/> — số giấy tờ có được khớp «chứa» không. Trả về: biểu thức. Tác dụng phụ: không.
    /// </summary>
    /// <param name="keyword">Chuỗi nhập.</param>
    /// <param name="partialNumber">Quyền Customer/Detail.</param>
    /// <returns>Điều kiện.</returns>
    public static Expression<Func<Customer, bool>> QuickSearch(string keyword, bool partialNumber)
    {
        var predicate = Or(ByName(keyword), ByEmail(keyword));
        if (ByIdentificationCard(keyword, partialNumber) is { } card)
            predicate = Or(predicate, card);
        if (ByPhone(keyword) is { } phone)
            predicate = Or(predicate, phone);
        return predicate;
    }

    /// <summary>Hàm làm gì: họ tên CHỨA chuỗi nhập, không phân biệt hoa thường và dấu.</summary>
    /// <param name="keyword">Chuỗi nhập.</param>
    /// <returns>Điều kiện.</returns>
    public static Expression<Func<Customer, bool>> ByName(string keyword)
    {
        var text = keyword.Trim().ToLower();
        Expression<Func<Customer, bool>> predicate = x => x.FullName.ToLower().Contains(text);
        // SỬA 2026-12-05 (#110 A7 — B-7): họ tên tìm KHÔNG phân biệt dấu bằng bộ lọc SẴN CÓ của lõi (như ô tìm đối tác ReservationService.Lookup) — CSDL dev collation
        // SQL_Latin1_General_CP1_CI_AS phân biệt dấu ⇒ «Nguyen» không ra «Nguyễn». Giữ vế ToLower (CSDL thử SQLite: COLLATE không tham gia instr — xem AccentInsensitiveFilter).
        return AccentInsensitiveFilter.Contains<Customer>(keyword, x => x.FullName) is { } folded ? Or(predicate, folded) : predicate;
    }

    /// <summary>Hàm làm gì: email CHỨA chuỗi nhập, không phân biệt hoa thường.</summary>
    /// <param name="keyword">Chuỗi nhập.</param>
    /// <returns>Điều kiện.</returns>
    public static Expression<Func<Customer, bool>> ByEmail(string keyword)
    {
        var text = keyword.Trim().ToLower();
        return x => x.Email != null && x.Email.ToLower().Contains(text);
    }

    /// <summary>
    /// Hàm làm gì: số giấy tờ khớp chuỗi nhập đã chuẩn hoá. <paramref name="partialNumber"/> (quyền Customer/Detail): từ 4 ký tự khớp chứa, dưới 4 khớp đủ.
    /// Không có quyền: chỉ khớp ĐỦ số hoặc ĐÚNG 4 ký tự cuối (phần bảng đang hiện) — không dò được số bằng cách gõ thêm từng ký tự (A-237).
    /// </summary>
    /// <param name="keyword">Chuỗi nhập.</param>
    /// <param name="partialNumber">Được khớp «chứa».</param>
    /// <returns>Điều kiện, hoặc null khi chuỗi nhập không còn gì sau chuẩn hoá.</returns>
    public static Expression<Func<Customer, bool>>? ByIdentificationCard(string keyword, bool partialNumber)
    {
        if (CustomerRules.NormalizeIdentificationCard(keyword) is not { } card)
            return null;
        if (partialNumber && card.Length >= 4)
            return x => x.IdentificationCard != null && x.IdentificationCard.Contains(card);
        if (!partialNumber && card.Length == 4)
            return x => x.IdentificationCard != null && x.IdentificationCard.EndsWith(card);
        return x => x.IdentificationCard == card;
    }

    /// <summary>Hàm làm gì: điện thoại CHỨA chuỗi nhập sau chuẩn hoá cả hai vế.</summary>
    /// <param name="keyword">Chuỗi nhập.</param>
    /// <returns>Điều kiện, hoặc null khi chuỗi nhập không có chữ số — chuỗi rỗng sau chuẩn hoá sẽ khớp mọi số.</returns>
    public static Expression<Func<Customer, bool>>? ByPhone(string keyword)
        => CustomerRules.NormalizePhone(keyword) is { } phone && phone.Any(char.IsAsciiDigit) ? PhoneContains(phone) : null;

    /// <summary>Hàm làm gì: khách có điện thoại cùng khoá chuẩn hoá <paramref name="phoneKey"/> (khớp đủ — R-03-03-12).</summary>
    /// <param name="phoneKey">Khoá từ <see cref="CustomerRules.NormalizePhone"/>.</param>
    /// <returns>Điều kiện.</returns>
    public static Expression<Func<Customer, bool>> PhoneEquals(string phoneKey)
    {
        var variants = CustomerRules.PhoneVariants(phoneKey);
        return OnStrippedPhone(stored => variants.Contains(stored));
    }

    /// <summary>
    /// Hàm làm gì: khách «đang tính là trùng» (chưa ẩn danh hoá, chưa gộp, khác <paramref name="excludeId"/>) khớp số giấy tờ HOẶC điện thoại (R-03-03-24).
    /// Tham số: <paramref name="cardKey"/> — số giấy tờ chuẩn hoá hoặc null; <paramref name="phoneKey"/> — khoá điện thoại hoặc null; <paramref name="excludeId"/> — hồ sơ đang sửa. Trả về: điều kiện, hoặc null khi không có gì để so.
    /// </summary>
    /// <param name="cardKey">Số giấy tờ.</param>
    /// <param name="phoneKey">Khoá điện thoại.</param>
    /// <param name="excludeId">Id loại trừ.</param>
    /// <returns>Điều kiện hoặc null.</returns>
    public static Expression<Func<Customer, bool>>? Duplicates(string? cardKey, string? phoneKey, int excludeId = 0)
    {
        Expression<Func<Customer, bool>>? match = cardKey is null ? null : x => x.IdentificationCard == cardKey;
        if (phoneKey is not null)
            match = match is null ? PhoneEquals(phoneKey) : Or(match, PhoneEquals(phoneKey));
        if (match is null)
            return null;
        return And(x => x.Id != excludeId && !x.IsAnonymized && x.MergedIntoId == null, match);
    }

    /// <summary>
    /// Hàm làm gì: tìm khách trùng của khách sạn của vai trò, Id nhỏ trước. Trả về: tối đa <paramref name="take"/> khách; rỗng khi không có gì để so. Tác dụng phụ: một lần đọc có phạm vi.
    /// </summary>
    /// <param name="repository">Repository khách (có phạm vi).</param>
    /// <param name="cardKey">Số giấy tờ.</param>
    /// <param name="phoneKey">Khoá điện thoại.</param>
    /// <param name="excludeId">Id loại trừ.</param>
    /// <param name="take">Trần số dòng.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <returns>Khách trùng.</returns>
    public static async Task<List<Customer>> FindDuplicatesAsync(ICustomerRepository repository, string? cardKey, string? phoneKey, int excludeId, int take, CancellationToken ct)
    {
        var predicate = Duplicates(cardKey, phoneKey, excludeId);
        if (predicate is null)
            return [];
        return await repository.SearchTopAsync(take, predicate, q => q.OrderBy(x => x.Id), cancellationToken: ct);
    }

    /// <summary>
    /// Hàm làm gì: khách đang tính trùng CẢ số giấy tờ và quốc tịch, Id nhỏ nhất (R-03-03-26/46). Trả về: khách hoặc null (không có số giấy tờ ⇒ null). Tác dụng phụ: một lần đọc có phạm vi.
    /// </summary>
    /// <param name="repository">Repository khách (có phạm vi).</param>
    /// <param name="cardKey">Số giấy tờ chuẩn hoá.</param>
    /// <param name="nationalityId">Quốc tịch.</param>
    /// <param name="ct">Mã thông báo huỷ.</param>
    /// <param name="excludeId">Hồ sơ đang SỬA (loại trừ chính nó — A-142); 0 = Thêm / CMD-04.</param>
    /// <returns>Khách hoặc null.</returns>
    public static async Task<Customer?> FindSameDocumentAsync(ICustomerRepository repository, string? cardKey, int nationalityId, CancellationToken ct, int excludeId = 0)
    {
        if (cardKey is null)
            return null;
        var rows = await repository.SearchTopAsync(
            1,
            x => x.IdentificationCard == cardKey && x.NationalityId == nationalityId && !x.IsAnonymized && x.MergedIntoId == null && x.Id != excludeId,
            q => q.OrderBy(x => x.Id),
            cancellationToken: ct);
        return rows.Count == 0 ? null : rows[0];
    }

    /// <summary>Hàm làm gì: nối hai điều kiện bằng VÀ (dùng chung một tham số).</summary>
    /// <param name="left">Vế trái.</param>
    /// <param name="right">Vế phải.</param>
    /// <returns>Điều kiện.</returns>
    public static Expression<Func<Customer, bool>> And(Expression<Func<Customer, bool>> left, Expression<Func<Customer, bool>> right)
        => Expression.Lambda<Func<Customer, bool>>(Expression.AndAlso(left.Body, Rebind(right.Body, right.Parameters[0], left.Parameters[0])), left.Parameters[0]);

    private static Expression<Func<Customer, bool>> Or(Expression<Func<Customer, bool>> left, Expression<Func<Customer, bool>> right)
        => Expression.Lambda<Func<Customer, bool>>(Expression.OrElse(left.Body, Rebind(right.Body, right.Parameters[0], left.Parameters[0])), left.Parameters[0]);

    /// <summary>
    /// «Chuẩn hoá điện thoại đang lưu rồi khớp chứa»: số lưu dạng <c>+84…</c> / <c>84…</c> (11 chữ số) được so như dạng <c>0…</c> (R-03-03-12/40).
    /// </summary>
    private static Expression<Func<Customer, bool>> PhoneContains(string key)
    {
        var tail = key.StartsWith('0') ? key[1..] : null;
        var plus = "+84" + tail;
        var bare = "84" + tail;
        var matchesPrefixZero = tail is not null;
        return OnStrippedPhone(stored =>
            stored.StartsWith("+84")
                ? (matchesPrefixZero && stored.StartsWith(plus)) || stored.Substring(3).Contains(key)
                : stored.Length == 11 && stored.StartsWith("84")
                    ? (matchesPrefixZero && stored.StartsWith(bare)) || stored.Substring(2).Contains(key)
                    : stored.Contains(key));
    }

    private static Expression<Func<Customer, bool>> OnStrippedPhone(Expression<Func<string, bool>> test)
    {
        var parameter = _strippedPhone.Parameters[0];
        var notNull = Expression.NotEqual(Expression.Property(parameter, nameof(Customer.Phone)), Expression.Constant(null, typeof(string)));
        var body = Rebind(test.Body, test.Parameters[0], _strippedPhone.Body);
        return Expression.Lambda<Func<Customer, bool>>(Expression.AndAlso(notNull, body), parameter);
    }

    private static Expression Rebind(Expression body, ParameterExpression from, Expression to) => new Replacer(from, to).Visit(body);

    private sealed class Replacer : ExpressionVisitor
    {
        private readonly ParameterExpression _from;
        private readonly Expression _to;

        public Replacer(ParameterExpression from, Expression to)
        {
            _from = from;
            _to = to;
        }

        protected override Expression VisitParameter(ParameterExpression node) => node == _from ? _to : base.VisitParameter(node);
    }
}
