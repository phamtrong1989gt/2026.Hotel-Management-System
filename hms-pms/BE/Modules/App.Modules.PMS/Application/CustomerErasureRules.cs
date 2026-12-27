using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Quy tắc THUẦN của ẩn danh hoá (F-03-05) và gộp khách (F-03-07) — một nơi giữ: cách che bảy cột cá nhân, kiểm lý do, đồng ý «chặt nhất», mã lỗi, câu thông báo và chuỗi nhật ký.
/// KHÔNG chuỗi nào ở đây chứa giá trị cột cá nhân (R-03-05-18/19, R-03-07-23/31).
/// </summary>
public static class CustomerErasureRules
{
    /// <summary>Độ dài tối đa của lý do (R-03-05-3, R-03-07-6).</summary>
    public const int ReasonMaxLength = 500;

    /// <summary>Loại thao tác của lô ẩn danh hoá ở <c>BatchOperation.OperationType</c> (R-03-05-32, EP-16).</summary>
    public const string OperationAnonymize = "ANONYMIZE_CUSTOMER";

    /// <summary>Độ dài tối đa của <c>RequestId</c> GỐC của lệnh lô (chừa chỗ cho hậu tố «#k» trong cột 64 ký tự).</summary>
    public const int BatchRequestIdMaxLength = 58;

    /// <summary>Trần kỹ thuật số khách mỗi lệnh lô [AI-PROPOSED] — KHÔNG phải ERR-LIMIT của CF-10 (R-03-05-32).</summary>
    public const int BatchMaxCustomers = 5000;

    /// <summary>Số khách mỗi lần quét danh sách lô (R-03-05-31).</summary>
    public const int ScanPageSize = 50;

    /// <summary>Mã nguồn của vướng do chính chủ cổng trả (MOD-03).</summary>
    public const string OwnerSource = "MOD-03";

    /// <summary>Giây cộng thêm vào CF-31 cho thời hạn chờ khoá hàng khách (như Complaint) [AI-PROPOSED].</summary>
    public const int LockGraceSeconds = 5;

    /// <summary>Mã: chờ khoá hàng khách quá hạn — KHÔNG lưu theo RequestId (F-03-05 «ERR-BUSY»).</summary>
    public const string CodeBusy = "ERR-BUSY";

    /// <summary>Câu ERR-BUSY [AI-PROPOSED câu].</summary>
    public const string MsgBusy = "Hồ sơ khách đang được thao tác khác xử lý, vui lòng thử lại";

    /// <summary>Câu khi lô đang được một lần chạy khác giữ (A-129 mục 6) [AI-PROPOSED câu].</summary>
    public const string MsgBatchRunningElsewhere = "Lô đang được một lần chạy khác xử lý; bảng dưới là kết quả hiện có";

    /// <summary>Mã: thiếu / quá dài lý do.</summary>
    public const string CodeReasonRequired = "REASON_REQUIRED";

    /// <summary>Mã: lý do quá 500 ký tự (gộp khách — R-03-07-6).</summary>
    public const string CodeReasonTooLong = "REASON_TOO_LONG";

    /// <summary>Mã: GATE-11 còn vướng chặn.</summary>
    public const string CodeGateBlocked = "GATE_BLOCKED";

    /// <summary>Mã: khách đã ẩn danh hoá / đã gộp.</summary>
    public const string CodeCustomerLocked = "CUSTOMER_LOCKED";

    /// <summary>Mã: cặp hồ sơ gộp không hợp lệ.</summary>
    public const string CodeInvalidPair = "INVALID_PAIR";

    /// <summary>Mã: thiếu hồ sơ giữ / hồ sơ bị gộp.</summary>
    public const string CodeKeepRequired = "KEEP_REQUIRED";

    /// <summary>Mã: «Tạo trước ngày» không hợp lệ.</summary>
    public const string CodeCreatedBeforeInvalid = "CREATED_BEFORE_INVALID";

    /// <summary>Mã: bên đăng ký quá CF-31 (vướng CHẶN — R-03-07-8).</summary>
    public const string CodeTimeout = "QUA_THOI_GIAN";

    /// <summary>Mã: bên đăng ký ném lỗi (vướng CHẶN, fail-closed) [AI-PROPOSED].</summary>
    public const string CodeCheckFailed = "KIEM_TRA_LOI";

    /// <summary>Mã: một dòng của lô lỗi ghi (R-03-05 «BATCH_ROW_ERROR»).</summary>
    public const string CodeBatchRowError = "BATCH_ROW_ERROR";

    /// <summary>Câu: thiếu lý do ẩn danh hoá (R-03-05-3).</summary>
    public const string MsgAnonymizeReasonRequired = "Bạn phải nhập lý do ẩn danh hoá";

    /// <summary>Câu: thiếu lý do gộp (R-03-07-6).</summary>
    public const string MsgMergeReasonRequired = "Bạn phải nhập lý do gộp khách";

    /// <summary>Câu: lý do quá dài [AI-PROPOSED câu].</summary>
    public const string MsgReasonTooLong = "Lý do tối đa 500 ký tự";

    /// <summary>Dòng đầu khi còn vướng chặn ở ẩn danh hoá (R-03-05 luồng chính bước 2).</summary>
    public const string MsgAnonymizeBlocked = "Không thể ẩn danh hoá khách vì còn vướng";

    /// <summary>Dòng đầu khi còn vướng chặn ở gộp khách [AI-PROPOSED câu].</summary>
    public const string MsgMergeBlocked = "Không thể gộp khách vì còn vướng";

    /// <summary>Cặp hồ sơ gộp không hợp lệ (R-03-07-4).</summary>
    public const string MsgInvalidPair = "Hai hồ sơ phải khác nhau, chưa ẩn danh hoá và chưa bị gộp";

    /// <summary>Hai hồ sơ khác khách sạn (R-03-07-2).</summary>
    public const string MsgHotelMismatch = "Hai hồ sơ phải cùng khách sạn";

    /// <summary>Thiếu hồ sơ [AI-PROPOSED câu].</summary>
    public const string MsgKeepRequired = "Hãy chọn đủ hai hồ sơ và hồ sơ giữ";

    /// <summary>«Tạo trước ngày» trống / sau hôm nay [AI-PROPOSED câu].</summary>
    public const string MsgCreatedBeforeInvalid = "«Tạo trước ngày» phải có và không sau ngày hôm nay";

    /// <summary>Chưa chọn khách [AI-PROPOSED câu].</summary>
    public const string MsgSelectionRequired = "Hãy chọn ít nhất một khách";

    /// <summary>Lô quá trần kỹ thuật [AI-PROPOSED câu].</summary>
    public const string MsgBatchTooLarge = "Mỗi lần ẩn danh hoá theo lô tối đa 5000 khách";

    /// <summary>Mã lô gốc quá dài / chứa «#» [AI-PROPOSED câu].</summary>
    public const string MsgBatchRequestIdInvalid = "Mã yêu cầu của lô tối đa 58 ký tự và không chứa «#»";

    /// <summary>Không thấy lô của mã yêu cầu [AI-PROPOSED câu].</summary>
    public const string MsgBatchNotFound = "Không tìm thấy lô ẩn danh hoá";

    /// <summary>Thông điệp vướng QUA_THOI_GIAN [AI-PROPOSED câu].</summary>
    public const string MsgTimeout = "Kiểm tra của module không trả lời kịp";

    /// <summary>Thông điệp vướng KIEM_TRA_LOI [AI-PROPOSED câu].</summary>
    public const string MsgCheckFailed = "Kiểm tra của module bị lỗi";

    /// <summary>Dòng nhật ký «Đã ẩn danh: không → có» (R-03-05-18, R-03-07-22b).</summary>
    public const string AnonymizedFlagLine = "Đã ẩn danh: không → có";

    /// <summary>
    /// Hàm làm gì: chuẩn hoá lý do (cắt khoảng trắng hai đầu). Tham số: <paramref name="reason"/> — chữ nhập. Trả về: lý do đã cắt (rỗng khi trống). Tác dụng phụ: không.
    /// </summary>
    /// <param name="reason">Chữ nhập.</param>
    /// <returns>Lý do đã cắt.</returns>
    public static string NormalizeReason(string? reason) => (reason ?? string.Empty).Trim();

    /// <summary>
    /// Hàm làm gì: kiểm lý do 1–500 ký tự SAU khi cắt (R-03-05-3, R-03-07-6). Tham số: <paramref name="reason"/> — lý do đã cắt; <paramref name="requiredMessage"/> — câu thiếu lý do của thao tác.
    /// Trả về: (mã, câu) khi sai, <c>null</c> khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="reason">Lý do đã cắt.</param>
    /// <param name="requiredMessage">Câu thiếu lý do.</param>
    /// <returns>Lỗi hoặc null.</returns>
    public static (string Code, string Message)? ValidateReason(string reason, string requiredMessage)
    {
        if (reason.Length == 0)
            return (CodeReasonRequired, requiredMessage);
        return reason.Length > ReasonMaxLength ? (CodeReasonTooLong, MsgReasonTooLong) : null;
    }

    /// <summary>
    /// Hàm làm gì: CHE bảy cột cá nhân và đặt <c>IsAnonymized</c> (R-03-05-12/13, R-03-07-14). GIỮ <c>IdentificationType</c>, <c>Sex</c>, <c>NationalityId</c>, <c>GuestClassId</c>, <c>CareStaffId</c>, <c>IdDocRevision</c>, <c>HotelId</c> (R-03-05-14, R-03-07-15/16).
    /// Tham số: <paramref name="customer"/> — hồ sơ đang theo dõi. Trả về: không. Tác dụng phụ: đổi entity tại chỗ (không hoàn tác được — R-03-05-17).
    /// </summary>
    /// <param name="customer">Hồ sơ.</param>
    public static void Mask(Customer customer)
    {
        customer.FullName = CustomerRules.AnonymizedLabel;
        customer.IdentificationCard = null;
        customer.Birthday = null;
        customer.Phone = null;
        customer.Email = null;
        customer.Address = null;
        customer.Note = null;
        customer.IsAnonymized = true;
    }

    /// <summary>
    /// Hàm làm gì: giá trị đồng ý «chặt nhất» của một kênh khi gộp (R-03-07-19): true CHỈ khi cả hai hồ sơ có dòng của kênh và cùng true. Tham số: <paramref name="keep"/> / <paramref name="merged"/> — <c>IsAllowed</c> của hai hồ sơ (null = thiếu dòng).
    /// Trả về: giá trị của hồ sơ giữ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="keep">Đồng ý của hồ sơ giữ (null = thiếu dòng).</param>
    /// <param name="merged">Đồng ý của hồ sơ bị gộp (null = thiếu dòng).</param>
    /// <returns>Giá trị chặt nhất.</returns>
    public static bool StrictestConsent(bool? keep, bool? merged) => keep == true && merged == true;

    /// <summary>Hàm làm gì: mã yêu cầu của lô thứ <paramref name="k"/> (1-based) = «gốc#k» (R-03-05-34).</summary>
    /// <param name="root">Mã yêu cầu gốc.</param>
    /// <param name="k">Số thứ tự lô.</param>
    /// <returns>Mã yêu cầu của lô.</returns>
    public static string SubRequestId(string root, int k) => $"{root}#{k}";

    /// <summary>Hàm làm gì: dòng nhật ký hành động K71 kèm lý do (R-03-05-18) — KHÔNG giá trị cột cá nhân.</summary>
    /// <param name="reason">Lý do đã cắt.</param>
    /// <returns>Dòng nhật ký.</returns>
    public static string AnonymizeLogLine(string reason) => $"AnonymizeCustomer: ẩn danh hoá khách — lý do: {reason}";

    /// <summary>Hàm làm gì: dòng nhật ký hành động K72 ở hồ sơ bị gộp, kèm lý do (R-03-07-22d).</summary>
    /// <param name="keepId">Hồ sơ giữ.</param>
    /// <param name="reason">Lý do đã cắt.</param>
    /// <returns>Dòng nhật ký.</returns>
    public static string MergeLogLine(int keepId, string reason) => $"MergeCustomer: gộp vào khách #{keepId} — lý do: {reason}";

    /// <summary>Hàm làm gì: dòng nhật ký K72 ở hồ sơ giữ (không giá trị cá nhân).</summary>
    /// <param name="mergedId">Hồ sơ bị gộp.</param>
    /// <returns>Dòng nhật ký.</returns>
    public static string MergeKeeperLogLine(int mergedId) => $"MergeCustomer: nhận gộp từ khách #{mergedId}";

    /// <summary>Hàm làm gì: dòng «MergedIntoId: (trống) → K» (R-03-07-22a).</summary>
    /// <param name="keepId">Hồ sơ giữ.</param>
    /// <returns>Dòng nhật ký.</returns>
    public static string MergedIntoLine(int keepId) => $"Gộp vào khách: (trống) → {keepId}";

    /// <summary>Hàm làm gì: dòng nhật ký «dòng đồng ý của hồ sơ bị gộp đã xoá» — giá trị đã xoá → trống (R-03-07-22c).</summary>
    /// <param name="channel">Kênh.</param>
    /// <param name="oldAllowed">Giá trị đã xoá.</param>
    /// <returns>Dòng nhật ký.</returns>
    public static string ConsentDeletedLine(ENotificationChannel channel, bool oldAllowed)
        => $"Đồng ý nhận thông báo ({channel.ToDisplayName()}): {ChangeLogText.FlagText(oldAllowed, "có", "không")} → {ChangeLogText.Empty}";

    /// <summary>Hàm làm gì: dòng nhật ký lô (đối tượng BatchOperation) — số dòng theo kết quả + lý do (R-03-05-35).</summary>
    /// <param name="processed">Đã xử lý.</param>
    /// <param name="skipped">Bỏ qua.</param>
    /// <param name="errors">Lỗi.</param>
    /// <param name="reason">Lý do.</param>
    /// <returns>Dòng nhật ký.</returns>
    public static string BatchLogLine(int processed, int skipped, int errors, string reason)
        => $"AnonymizeCustomer (lô): {processed} đã xử lý, {skipped} bỏ qua, {errors} lỗi — lý do: {reason}";
}
