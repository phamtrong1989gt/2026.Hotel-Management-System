namespace App.Modules.PMS.Application;

/// <summary>
/// Mã kết quả của các lệnh module hoá đơn điện tử (cột «Mã lỗi» của hai bảng «Ngoại lệ &amp; mã lỗi» F-09-04 / F-09-05; tên mã là đề xuất của đặc tả, chốt ở GĐ 6). «OK» / «ERR-DUP» / «ERR-STATE» của <see cref="CommandRequestGuard"/>.
/// </summary>
public static class EInvoiceCodes
{
    /// <summary>Hai lệnh đồng thời, không lưu theo <c>RequestId</c>.</summary>
    public const string ErrBusy = "ERR-BUSY";

    /// <summary>Thiếu trường bắt buộc.</summary>
    public const string Required = "REQUIRED";

    /// <summary>Quá độ dài.</summary>
    public const string Length = "LENGTH";

    /// <summary>Bản ghi không còn.</summary>
    public const string NotFound = "NOT_FOUND";

    /// <summary>Địa chỉ không phải <c>https://</c>.</summary>
    public const string EndpointNotHttps = "ENDPOINT_NOT_HTTPS";

    /// <summary>Địa chỉ chứa tên đăng nhập hoặc mật khẩu [AI-PROPOSED].</summary>
    public const string EndpointHasCredentials = "ENDPOINT_HAS_CREDENTIALS";

    /// <summary>Mã nhà cung cấp chưa có bộ chuyển đổi.</summary>
    public const string ProviderNotInstalled = "PROVIDER_NOT_INSTALLED";

    /// <summary>Thiếu khoá bắt buộc.</summary>
    public const string MissingRequiredKey = "MISSING_REQUIRED_KEY";

    /// <summary>Khoá không thuộc danh sách của bộ.</summary>
    public const string KeyNotAllowed = "KEY_NOT_ALLOWED";

    /// <summary>Khoá gửi hai lần [AI-PROPOSED].</summary>
    public const string KeyDuplicated = "KEY_DUPLICATED";

    /// <summary>Khoảng hiệu lực giao nhau.</summary>
    public const string EffectiveRangeOverlap = "EFFECTIVE_RANGE_OVERLAP";

    /// <summary>Hiệu lực đến không sau Hiệu lực từ.</summary>
    public const string EffectiveToInvalid = "EFFECTIVE_TO_INVALID";

    /// <summary>Sửa ô đã khoá.</summary>
    public const string FieldLocked = "FIELD_LOCKED";

    /// <summary>Cần xác nhận đóng dòng cũ (R-09-04-12) [AI-PROPOSED].</summary>
    public const string ConfirmCloseRequired = "CONFIRM_CLOSE_REQUIRED";

    /// <summary>Cần xác nhận xoá giá trị khoá (R-09-04-10) [AI-PROPOSED].</summary>
    public const string RemoveValueConfirmRequired = "REMOVE_VALUE_CONFIRM_REQUIRED";

    /// <summary>Không đọc được khoá đã lưu (khoá mã hoá của hệ thống sai hoặc thiếu) [AI-PROPOSED].</summary>
    public const string SecretUnreadable = "SECRET_UNREADABLE";

    /// <summary>Thiết lập ngoài miền.</summary>
    public const string OutOfRange = "OUT_OF_RANGE";

    /// <summary>Mức thuế ngoài miền.</summary>
    public const string TaxRateInvalid = "TAX_RATE_INVALID";

    /// <summary>Loại thuế suất ngoài enum.</summary>
    public const string TaxRateTypeInvalid = "TAX_RATE_TYPE_INVALID";

    /// <summary>Mức thuế đã ánh xạ.</summary>
    public const string DuplicateTaxRate = "DUPLICATE_TAX_RATE";

    /// <summary>Sai cặp mức thuế / loại.</summary>
    public const string PairMismatch = "PAIR_MISMATCH";

    /// <summary>Đổi mức thuế khi sửa.</summary>
    public const string TaxRateImmutable = "TAX_RATE_IMMUTABLE";

    /// <summary>Câu «Dữ liệu không tồn tại».</summary>
    public const string MsgNotFound = "Dữ liệu không tồn tại";

    /// <summary>Câu <c>ERR-DUP</c> (hai bảng lỗi).</summary>
    public const string MsgDuplicate = "Lệnh này đã được xử lý ở lần gửi trước, kết quả lần đó được giữ nguyên.";
}
