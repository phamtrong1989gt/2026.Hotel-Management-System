using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật thuần của module Nộp két và chi tiền mặt trong ca (MOD-10 · F-10-08; module #27): mã lỗi, thông điệp theo cột «Ngoại lệ &amp; mã lỗi» của tệp chức năng và các hàm kiểm / quyết định không chạm CSDL
/// (máy chủ kiểm lại độc lập giao diện TRƯỚC khoá — R-10-08-4…6, R-10-08-28). Dùng chung hằng của <see cref="ShiftRules"/> (ERR-BUSY, ERR-STATE, CA_CHUA_MO, trang 50 / 100) để hai module nói cùng một câu.
/// </summary>
public static class ShiftCashMovementRules
{
    /// <summary>Độ dài tối đa của Người nhận (R-10-08-6).</summary>
    public const int RecipientMaxLength = 200;

    /// <summary>Tên đối tượng ghi nhật ký (R-10-08-30: <c>ObjectType</c> = chức năng / khoản).</summary>
    public const string LogObject = "ShiftCashMovement";

    /// <summary>Mã: loại khoản ngoài 0, 1.</summary>
    public const string CodeTypeInvalid = "TYPE_INVALID";

    /// <summary>Mã: số tiền sai (R-10-08-4).</summary>
    public const string CodeAmountInvalid = "AMOUNT_INVALID";

    /// <summary>Mã: người nhận sai / gửi kèm khoản Chi (R-10-08-6).</summary>
    public const string CodeRecipientInvalid = "RECIPIENT_INVALID";

    /// <summary>Mã: lý do trống (bảng mã lỗi F-10-08).</summary>
    public const string CodeRequired = "REQUIRED";

    /// <summary>Mã: lý do / ghi chú quá 500 ký tự (bảng mã lỗi F-10-08).</summary>
    public const string CodeLength = "LENGTH";

    /// <summary>Mã: thiếu lý do huỷ (R-10-08-12).</summary>
    public const string CodeVoidReasonRequired = "VOID_REASON_REQUIRED";

    /// <summary>Mã: thiếu ghi chú xác nhận / từ chối (R-10-08-16).</summary>
    public const string CodeDecisionNoteRequired = "DECISION_NOTE_REQUIRED";

    /// <summary>Mã: ca đang chờ duyệt đóng (R-10-08-2).</summary>
    public const string CodePendingClose = "CA_CHO_DUYET";

    /// <summary>Mã: người xác nhận / từ chối trùng người chi (R-10-08-15).</summary>
    public const string CodeSameUser = "SAME_USER";

    /// <summary>Mã: huỷ khoản của ca người khác (R-10-08-12) [AI-PROPOSED].</summary>
    public const string CodeNotShiftOwner = "NOT_SHIFT_OWNER";

    /// <summary>Mã: khoản / ca không còn.</summary>
    public const string CodeNotFound = "NOT_FOUND";

    /// <summary>Mã: khoản / ca thuộc khách sạn khác (R-10-08-28) [AI-PROPOSED tên mã].</summary>
    public const string CodeHotelMismatch = "HOTEL_MISMATCH";

    /// <summary>Mã nguyên nhân ERR-STATE: ca không còn Open lúc khoá.</summary>
    public const string ReasonShiftChanged = "CA_DA_DOI";

    /// <summary>Mã nguyên nhân ERR-STATE: khoản đã huỷ / đã quyết định / Bị từ chối.</summary>
    public const string ReasonMovementChanged = "KHOAN_DA_DOI";

    /// <summary>Thông điệp số tiền sai (R-10-08-4).</summary>
    public const string MsgAmountInvalid = "Số tiền phải là số nguyên lớn hơn 0.";

    /// <summary>Thông điệp thiếu lý do (R-10-08-5).</summary>
    public const string MsgReasonRequired = "Vui lòng nhập lý do.";

    /// <summary>Thông điệp người nhận sai (R-10-08-6).</summary>
    public const string MsgRecipientInvalid = "Người nhận tối đa 200 ký tự.";

    /// <summary>Thông điệp loại khoản sai [AI-PROPOSED].</summary>
    public const string MsgTypeInvalid = "Loại khoản không hợp lệ.";

    /// <summary>Thông điệp ca chờ duyệt đóng (R-10-08-2).</summary>
    public const string MsgPendingClose = "Ca đang chờ duyệt đóng, chưa ghi được khoản này.";

    /// <summary>Thông điệp thiếu lý do huỷ (R-10-08-12).</summary>
    public const string MsgVoidReasonRequired = "Vui lòng nhập lý do huỷ.";

    /// <summary>Thông điệp thiếu ghi chú xác nhận / từ chối (R-10-08-16).</summary>
    public const string MsgDecisionNoteRequired = "Vui lòng nhập ghi chú.";

    /// <summary>Thông điệp người xác nhận trùng người chi (R-10-08-15).</summary>
    public const string MsgSameUser = "Người xác nhận phải khác người chi.";

    /// <summary>Thông điệp huỷ khoản của ca người khác (R-10-08-12) [AI-PROPOSED].</summary>
    public const string MsgNotShiftOwner = "Chỉ chủ ca được huỷ khoản của ca mình.";

    /// <summary>Thông điệp khoản / ca không còn hoặc khách sạn khác.</summary>
    public const string MsgNotFound = "Dữ liệu không tồn tại";

    /// <summary>Câu báo khoản Chi vượt hạn mức CF-19 (R-10-08-10).</summary>
    /// <param name="limit">Hạn mức CF-19.</param>
    /// <returns>Thông điệp hiển thị.</returns>
    public static string OverLimitMessage(decimal limit) => $"Khoản chi vượt hạn mức {ShiftRules.FormatMoney(limit)}, chờ người thứ hai xác nhận.";

    /// <summary>Hàm làm gì: kiểm số tiền là số nguyên đồng TỪ 1, tối đa 13 chữ số (R-10-08-4). Tham số: <paramref name="value"/> — giá trị nhập (null = thiếu). Trả về: <c>true</c> nếu hợp lệ. Tác dụng phụ: không.</summary>
    /// <param name="value">Số tiền.</param>
    /// <returns>Hợp lệ hay không.</returns>
    public static bool IsValidAmount(decimal? value) => value is { } v && v >= 1 && v <= ShiftRules.CashMax && v == decimal.Truncate(v);

    /// <summary>Hàm làm gì: khoản Chi có cần người thứ hai xác nhận không — số tiền LỚN HƠN hạn mức CF-19 (bằng thì không; hạn mức trống thì không bao giờ; Nộp két không áp — R-10-08-10). Trả về: <c>true</c> nếu cần. Tác dụng phụ: không.</summary>
    /// <param name="type">Loại khoản.</param>
    /// <param name="amount">Số tiền.</param>
    /// <param name="limit">Hạn mức CF-19 (null = chưa đặt).</param>
    /// <returns>Cần xác nhận hay không.</returns>
    public static bool NeedsApproval(EShiftCashMovementType type, decimal amount, decimal? limit)
        => type == EShiftCashMovementType.ChiTienMat && limit is { } l && amount > l;

    /// <summary>Hàm làm gì: khoản còn huỷ được không (R-10-08-12 / 14): chưa huỷ và không Bị từ chối. Trả về: <c>true</c> nếu được. Tác dụng phụ: không.</summary>
    /// <param name="movement">Khoản.</param>
    /// <returns>Huỷ được hay không.</returns>
    public static bool CanVoid(ShiftCashMovement movement) => !movement.IsVoided && movement.ApprovalStatus != EShiftCashApprovalStatus.Rejected;

    /// <summary>Hàm làm gì: khoản còn chờ quyết định không (R-10-08-16): khoản Chi, Chờ xác nhận, chưa huỷ. Trả về: <c>true</c> nếu còn. Tác dụng phụ: không.</summary>
    /// <param name="movement">Khoản.</param>
    /// <returns>Còn chờ hay không.</returns>
    public static bool IsPendingDecision(ShiftCashMovement movement)
        => movement.Type == EShiftCashMovementType.ChiTienMat && !movement.IsVoided && movement.ApprovalStatus == EShiftCashApprovalStatus.Pending;
}
