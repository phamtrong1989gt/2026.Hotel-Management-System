using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật CHÉO TRƯỜNG của loại dịch vụ (R-02-09-8…10) — MỘT chỗ duy nhất, dùng chung cho lệnh Thêm, lệnh Sửa (qua <see cref="IValidatableObject"/>, nên hộp Thêm / Sửa, gọi thẳng API VÀ lượt «Kiểm tra» của Nhập Excel — khung <c>ExcelImportService</c> chạy
/// <c>Validator.TryValidateObject</c> cả ở dryRun — cùng bắt) và cho dịch vụ (kiểm LẠI trước khi ghi, phòng người gọi trực tiếp không đi qua bước kiểm của lệnh). Cùng điều kiện với CHECK <c>CK_ServiceType_Nature</c> / <c>CK_ServiceType_PaymentKind</c> của bảng:
/// <c>Nature ∈ {0, 1}</c> và <c>(Nature = 1 AND PaymentKind ∈ {0..3}) OR (Nature = 0 AND PaymentKind IS NULL)</c>.
/// </summary>
public static class ServiceTypeRules
{
    /// <summary>Tên trường Bản chất — khoá lỗi để giao diện đặt thông báo dưới đúng ô.</summary>
    public const string NatureField = nameof(ServiceType.Nature);

    /// <summary>Tên trường Gắn phòng.</summary>
    public const string RequireRoomField = nameof(ServiceType.RequireRoom);

    /// <summary>Tên trường Loại thanh toán.</summary>
    public const string PaymentKindField = nameof(ServiceType.PaymentKind);

    /// <summary>Tên trường Trạng thái.</summary>
    public const string StatusField = nameof(ServiceType.Status);

    /// <summary>Câu báo khi Loại thanh toán thiếu / thừa / ngoài miền 0..3 — nguyên văn R-02-09-10 (PAYMENT_KIND_INVALID).</summary>
    public const string PaymentKindInvalid = "Loại thanh toán không hợp lệ";

    /// <summary>Câu báo khi Bản chất ngoài miền {0, 1} (R-02-09-8).</summary>
    public const string NatureInvalid = "Bản chất không hợp lệ";

    /// <summary>
    /// Hàm làm gì: kiểm Bản chất ∈ {0, 1} và luật chéo Bản chất ↔ Loại thanh toán (R-02-09-8 / 10): Thanh toán ⇒ Loại thanh toán BẮT BUỘC ∈ {0..3}; Doanh thu ⇒ Loại thanh toán PHẢI trống. Bản chất CHƯA chọn (<c>null</c>) thì không kiểm gì ở đây
    /// (lỗi «không được để trống» đã do <c>[Required]</c> của lệnh báo). Tham số: <paramref name="nature"/> — Bản chất (null = chưa chọn); <paramref name="paymentKind"/> — Loại thanh toán (null = trống).
    /// Trả về: các lỗi (rỗng = hợp lệ); mỗi lỗi mang đúng tên trường để FE đặt dưới đúng ô. Tác dụng phụ: không.
    /// </summary>
    /// <param name="nature">Bản chất (null = chưa chọn).</param>
    /// <param name="paymentKind">Loại thanh toán (null = trống).</param>
    /// <returns>Danh sách lỗi; rỗng = hợp lệ.</returns>
    public static IEnumerable<ValidationResult> Validate(EServiceTypeNature? nature, EServiceTypePaymentKind? paymentKind)
    {
        if (nature is null) yield break;

        if (!Enum.IsDefined(nature.Value))
        {
            yield return new ValidationResult(NatureInvalid, [NatureField]);
            yield break;
        }

        // Thanh toán: bắt buộc có Loại thanh toán và nằm trong 0..3; Doanh thu: phải trống (cùng điều kiện CK_ServiceType_PaymentKind).
        var valid = nature.Value == EServiceTypeNature.Payment
            ? paymentKind is { } kind && Enum.IsDefined(kind)
            : paymentKind is null;
        if (!valid)
            yield return new ValidationResult(PaymentKindInvalid, [PaymentKindField]);
    }
}
