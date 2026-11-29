using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Các LUẬT THUẦN (không CSDL, không DI) của đối tác (MOD-03 · F-03-02) dùng chung cho dịch vụ, bộ nhập Excel và module khác: mã đối tác mặc định «Khách lẻ» (R-03-02-22), định dạng email (R-03-02-12),
/// chuẩn hoá ô chữ tuỳ chọn và các câu báo của đặc tả.
/// <para>Module #20 Customer («Tạo đối tác từ khách này», R-03-03-56) kiểm <see cref="IsDefaultCode"/> TRƯỚC rồi ghi bằng đường Thêm DUY NHẤT <see cref="IPartnerService"/> (<c>Create</c>) — để việc tạo từ khách không bao giờ đặt đối tác mặc định.</para>
/// </summary>
public static class PartnerRules
{
    /// <summary>Mã của đối tác mặc định «Khách lẻ» (R-03-02-22) — so không phân biệt hoa thường, sau khi cắt khoảng trắng.</summary>
    public const string DefaultCode = "KHACH_LE";

    /// <summary>Câu báo ô bắt buộc để trống (REQUIRED).</summary>
    public const string RequiredMessage = "Bắt buộc nhập";

    /// <summary>Câu báo trùng Mã trong khách sạn (DUPLICATE — R-03-02-5).</summary>
    public const string DuplicateCodeMessage = "Mã đã tồn tại";

    /// <summary>Câu báo email sai dạng (EMAIL_INVALID — R-03-02-12).</summary>
    public const string EmailInvalidMessage = "Email không hợp lệ";

    /// <summary>Câu báo nhóm nguồn khách không tồn tại / đã Ngừng sử dụng (GROUP_INVALID — R-03-02-3) [AI-PROPOSED câu chữ].</summary>
    public const string GroupInvalidMessage = "Nhóm nguồn khách không hợp lệ";

    /// <summary>Câu báo khi tắt Trạng thái đối tác mặc định (DEFAULT_PROTECTED — R-03-02-24).</summary>
    public const string DefaultCannotDeactivateMessage = "Đối tác mặc định không ngừng sử dụng được";

    /// <summary>Câu báo khi xoá đối tác mặc định (DEFAULT_PROTECTED — R-03-02-24) [AI-PROPOSED câu chữ].</summary>
    public const string DefaultCannotDeleteMessage = "Đối tác mặc định không xoá được";

    /// <summary>Hàm làm gì: dựng câu chặn xoá khi còn tham chiếu (IN_USE — R-03-02-20). Tham số: <paramref name="count"/> — số bản ghi tham chiếu. Trả về: câu báo. Tác dụng phụ: không.</summary>
    /// <param name="count">Số bản ghi đang tham chiếu.</param>
    /// <returns>Câu "Không thể xoá vì đã có N bản ghi khác sử dụng".</returns>
    public static string InUseMessage(int count) => $"Không thể xoá vì đã có {count} bản ghi khác sử dụng";

    /// <summary>Hàm làm gì: mã có phải mã đối tác mặc định không — «KHACH_LE» không phân biệt hoa thường, bỏ khoảng trắng đầu cuối (R-03-02-22). Trả về: true khi đúng. Tác dụng phụ: không.</summary>
    /// <param name="code">Mã đối tác.</param>
    /// <returns>true khi là mã mặc định.</returns>
    public static bool IsDefaultCode(string? code) => string.Equals(code?.Trim(), DefaultCode, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Hàm làm gì: email có chấp nhận được không (R-03-02-12) — trống = hợp lệ (ô tuỳ chọn); có nhập thì theo <see cref="EmailRules"/> của lõi (luật dùng chung cho Email của đối tác và khách; chặt hơn chữ của R-03-02-12: chỉ ASCII, phần trước @ ≤ 64, đuôi miền ≥ 2 ký tự).
    /// Trả về: true khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="email">Email.</param>
    /// <returns>true khi trống hoặc đúng dạng.</returns>
    public static bool IsEmailAcceptable(string? email) => string.IsNullOrWhiteSpace(email) || EmailRules.IsValid(email);

    /// <summary>Hàm làm gì: chuẩn hoá ô chữ tuỳ chọn — cắt khoảng trắng đầu cuối, rỗng ⇒ <c>null</c> (lưu NULL). Trả về: giá trị đã chuẩn hoá. Tác dụng phụ: không.</summary>
    /// <param name="value">Giá trị nhập.</param>
    /// <returns>Chuỗi đã cắt hoặc <c>null</c>.</returns>
    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
