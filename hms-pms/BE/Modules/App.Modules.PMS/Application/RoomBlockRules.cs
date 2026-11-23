using System.Security.Cryptography;
using System.Text;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN của khoá phòng (MOD-02 · F-02-06) — không đọc CSDL, không đồng hồ máy (ngày hệ thống do người gọi truyền vào), nên test được từng ca (A-91 mục 7). Gồm:
/// (1) BA CỘT TÍNH RA <see cref="EffectiveFrom"/> · <see cref="EffectiveTo"/> · <see cref="IsOverdue"/> (R-02-06-22 / 23) — HỢP ĐỒNG cho MOD-05 / MOD-06, MOD-02 là chủ duy nhất của định nghĩa;
/// (2) ngày đóng khoá <see cref="CloseDate"/> (R-02-06-15) và ngày bắt đầu của khoá mới khi gia hạn <see cref="ExtendStartDate"/> (R-02-06-19);
/// (3) kiểm giá trị đầu vào của khoá (R-02-06-2…5) và của gia hạn (R-02-06-18) với ĐÚNG thông điệp của F-02-06; (4) hash bộ giá trị cho khoá idempotency của lô (lessons #12).
/// Mọi so sánh ngày THEO NGÀY (phần giờ bị bỏ — ô ngày chỉ NGÀY, UI-02-06-4).
/// </summary>
public static class RoomBlockRules
{
    /// <summary>Độ dài tối đa của lý do (R-02-06-3).</summary>
    public const int ReasonMaxLength = 500;

    /// <summary>Thông điệp: thiếu loại.</summary>
    public const string MsgTypeRequired = "Loại khoá không được để trống";

    /// <summary>Thông điệp: loại ngoài 0 / 1 (TYPE_INVALID).</summary>
    public const string MsgTypeInvalid = "Loại khoá không hợp lệ";

    /// <summary>Thông điệp: thiếu lý do (R-02-06-3).</summary>
    public const string MsgReasonRequired = "Lý do không được để trống";

    /// <summary>Thông điệp: lý do quá dài (R-02-06-3).</summary>
    public const string MsgReasonTooLong = "Lý do tối đa 500 ký tự";

    /// <summary>Thông điệp: thiếu ngày bắt đầu.</summary>
    public const string MsgStartRequired = "Ngày bắt đầu không được để trống";

    /// <summary>Thông điệp: ngày bắt đầu trước ngày hệ thống (R-02-06-4 — START_BEFORE_SYSTEM_DATE).</summary>
    public const string MsgStartBeforeSystemDate = "Ngày bắt đầu không được trước ngày hệ thống";

    /// <summary>Thông điệp: <c>OutOfOrder</c> thiếu ngày cuối dự kiến (R-02-06-5 — PLANNED_END_REQUIRED).</summary>
    public const string MsgPlannedEndRequired = "Khoá tạm thời phải có ngày cuối khoá dự kiến; khoá dài hạn không biết ngày cuối thì chọn OutOfService";

    /// <summary>Thông điệp: ngày cuối dự kiến trước ngày bắt đầu (R-02-06-5 — PLANNED_END_BEFORE_START).</summary>
    public const string MsgPlannedEndBeforeStart = "Ngày cuối khoá dự kiến không được trước ngày bắt đầu";

    /// <summary>Thông điệp: <c>OutOfService</c> mà có ngày cuối dự kiến (R-02-06-5 — PLANNED_END_NOT_ALLOWED; câu chữ [AI-PROPOSED]).</summary>
    public const string MsgPlannedEndNotAllowed = "Khoá dài hạn không có ngày cuối khoá dự kiến";

    /// <summary>Thông điệp: gia hạn thiếu ngày mới.</summary>
    public const string MsgNewEndRequired = "Ngày cuối khoá dự kiến không được để trống";

    /// <summary>Thông điệp: ngày mới không lớn hơn ngày cuối hiện tại (R-02-06-18 — NEW_END_INVALID; câu chữ [AI-PROPOSED]).</summary>
    public const string MsgNewEndNotAfterCurrent = "Ngày cuối khoá dự kiến mới phải lớn hơn ngày cuối hiện tại";

    /// <summary>Thông điệp: ngày mới trước ngày hệ thống (R-02-06-18 — NEW_END_INVALID; câu chữ [AI-PROPOSED]).</summary>
    public const string MsgNewEndBeforeSystemDate = "Ngày cuối khoá dự kiến mới không được trước ngày hệ thống";

    /// <summary>Tên trường: loại.</summary>
    public const string FieldType = "Type";

    /// <summary>Tên trường: lý do.</summary>
    public const string FieldReason = "Reason";

    /// <summary>Tên trường: ngày bắt đầu.</summary>
    public const string FieldStartDate = "StartDate";

    /// <summary>Tên trường: ngày cuối dự kiến của khoá.</summary>
    public const string FieldPlannedEndDate = "PlannedEndDate";

    /// <summary>Tên trường: ngày cuối dự kiến MỚI của gia hạn.</summary>
    public const string FieldNewPlannedEndDate = "NewPlannedEndDate";

    /// <summary>
    /// Hàm làm gì: <c>EffectiveFrom</c> — ngày của <paramref name="startDate"/> (R-02-06-22). Tham số: ngày bắt đầu. Trả về: ngày 00:00. Tác dụng phụ: không.
    /// </summary>
    /// <param name="startDate">Ngày bắt đầu khoá.</param>
    /// <returns>Ngày hiệu lực đầu (00:00).</returns>
    public static DateTime EffectiveFrom(DateTime startDate) => startDate.Date;

    /// <summary>
    /// Hàm làm gì: <c>EffectiveTo</c> — đầu mút NỬA MỞ (ngày đầu tiên khoá không còn hiệu lực; R-02-06-22): đã đóng ⇒ ngày của <paramref name="actualEndDate"/>; chưa đóng và ngày cuối dự kiến CHƯA QUA (không nhỏ hơn ngày hệ thống) ⇒ ngày LIỀN SAU <paramref name="plannedEndDate"/>;
    /// chưa đóng và ngày cuối dự kiến trống hoặc đã qua ⇒ trống (hiệu lực tới khi đóng). Tham số: ngày cuối dự kiến, ngày đóng thực tế, ngày hệ thống. Trả về: ngày hoặc <c>null</c>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="plannedEndDate">Ngày cuối khoá dự kiến.</param>
    /// <param name="actualEndDate">Ngày đóng thực tế.</param>
    /// <param name="systemDate">Ngày hệ thống của khách sạn.</param>
    /// <returns>Đầu mút nửa mở hoặc null.</returns>
    public static DateTime? EffectiveTo(DateTime? plannedEndDate, DateTime? actualEndDate, DateTime systemDate)
    {
        if (actualEndDate is { } actual)
            return actual.Date;
        if (plannedEndDate is { } planned && planned.Date >= systemDate.Date)
            return planned.Date.AddDays(1);
        return null;
    }

    /// <summary>
    /// Hàm làm gì: <c>IsOverdue</c> — chưa đóng và ngày cuối dự kiến có giá trị NHỎ HƠN ngày hệ thống (R-02-06-23); khoá vẫn hiệu lực tới khi đóng. Tham số: như <see cref="EffectiveTo"/>. Trả về: <c>true</c> khi quá hạn dự kiến. Tác dụng phụ: không.
    /// </summary>
    /// <param name="plannedEndDate">Ngày cuối khoá dự kiến.</param>
    /// <param name="actualEndDate">Ngày đóng thực tế.</param>
    /// <param name="systemDate">Ngày hệ thống của khách sạn.</param>
    /// <returns>Quá hạn dự kiến hay không.</returns>
    public static bool IsOverdue(DateTime? plannedEndDate, DateTime? actualEndDate, DateTime systemDate)
        => actualEndDate is null && plannedEndDate is { } planned && planned.Date < systemDate.Date;

    /// <summary>
    /// Hàm làm gì: trạng thái lọc / chip — <see cref="ERoomBlockState.Closed"/> khi đã có ngày đóng, ngược lại <see cref="ERoomBlockState.Open"/>. Tham số: ngày đóng thực tế. Trả về: trạng thái. Tác dụng phụ: không.
    /// </summary>
    /// <param name="actualEndDate">Ngày đóng thực tế.</param>
    /// <returns>Đang hiệu lực / Đã đóng.</returns>
    public static ERoomBlockState StateOf(DateTime? actualEndDate) => actualEndDate is null ? ERoomBlockState.Open : ERoomBlockState.Closed;

    /// <summary>
    /// Hàm làm gì: <c>ActualEndDate</c> khi ĐÓNG khoá = ngày LỚN HƠN trong hai ngày — ngày hệ thống lúc đóng và ngày của <paramref name="startDate"/> (R-02-06-15): khoá chưa bắt đầu đóng ⇒ bằng ngày bắt đầu (hiệu lực rỗng); không bao giờ nhỏ hơn ngày bắt đầu.
    /// Tham số: ngày bắt đầu khoá, ngày hệ thống. Trả về: ngày 00:00. Tác dụng phụ: không.
    /// </summary>
    /// <param name="startDate">Ngày bắt đầu khoá.</param>
    /// <param name="systemDate">Ngày hệ thống của khách sạn.</param>
    /// <returns>Ngày đóng.</returns>
    public static DateTime CloseDate(DateTime startDate, DateTime systemDate) => startDate.Date > systemDate.Date ? startDate.Date : systemDate.Date;

    /// <summary>
    /// Hàm làm gì: ngày bắt đầu của khoá MỚI khi gia hạn — ngày hệ thống; khoá cũ CHƯA bắt đầu thì giữ ngày bắt đầu của khoá cũ để phòng không bị khoá sớm (R-02-06-19). Tham số: ngày bắt đầu khoá cũ, ngày hệ thống. Trả về: ngày 00:00. Tác dụng phụ: không.
    /// </summary>
    /// <param name="oldStartDate">Ngày bắt đầu của khoá cũ.</param>
    /// <param name="systemDate">Ngày hệ thống của khách sạn.</param>
    /// <returns>Ngày bắt đầu của khoá mới.</returns>
    public static DateTime ExtendStartDate(DateTime oldStartDate, DateTime systemDate) => CloseDate(oldStartDate, systemDate);

    /// <summary>
    /// Hàm làm gì: kiểm bộ giá trị của khoá MỚI theo ĐÚNG luật và thông điệp của F-02-06 (R-02-06-2…5) — dùng chung cho K78, K79 phần dựng khoá và khoá hàng loạt (R-02-05-40). Thứ tự: loại → lý do → ngày bắt đầu → ngày cuối dự kiến.
    /// Tham số: loại, lý do (đã bỏ khoảng trắng đầu / cuối), ngày bắt đầu, ngày cuối dự kiến, ngày hệ thống. Trả về: lỗi đầu tiên hoặc <c>null</c> khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="type">Loại khoá.</param>
    /// <param name="reason">Lý do.</param>
    /// <param name="startDate">Ngày bắt đầu.</param>
    /// <param name="plannedEndDate">Ngày cuối khoá dự kiến.</param>
    /// <param name="systemDate">Ngày hệ thống của khách sạn.</param>
    /// <returns>Lỗi đầu tiên hoặc null.</returns>
    public static RoomBlockInputError? ValidateNew(ERoomBlockType? type, string? reason, DateTime? startDate, DateTime? plannedEndDate, DateTime systemDate)
    {
        if (type is null)
            return new RoomBlockInputError(FieldType, MsgTypeRequired);
        if (!Enum.IsDefined(type.Value))
            return new RoomBlockInputError(FieldType, MsgTypeInvalid);
        var reasonError = ValidateReason(reason);
        if (reasonError is not null)
            return reasonError;
        if (startDate is null)
            return new RoomBlockInputError(FieldStartDate, MsgStartRequired);
        if (startDate.Value.Date < systemDate.Date)
            return new RoomBlockInputError(FieldStartDate, MsgStartBeforeSystemDate);
        if (type.Value == ERoomBlockType.OutOfOrder)
        {
            if (plannedEndDate is null)
                return new RoomBlockInputError(FieldPlannedEndDate, MsgPlannedEndRequired);
            if (plannedEndDate.Value.Date < startDate.Value.Date)
                return new RoomBlockInputError(FieldPlannedEndDate, MsgPlannedEndBeforeStart);
        }
        else if (plannedEndDate is not null)
        {
            return new RoomBlockInputError(FieldPlannedEndDate, MsgPlannedEndNotAllowed);
        }

        return null;
    }

    /// <summary>
    /// Hàm làm gì: kiểm giá trị của lệnh GIA HẠN (R-02-06-18): lý do bắt buộc ≤ 500; ngày mới bắt buộc, PHẢI lớn hơn ngày cuối dự kiến hiện tại (khi có) và không nhỏ hơn ngày hệ thống.
    /// Tham số: lý do, ngày cuối mới, ngày cuối dự kiến hiện tại của khoá cũ, ngày hệ thống. Trả về: lỗi đầu tiên hoặc <c>null</c>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="reason">Lý do (kế thừa, sửa được).</param>
    /// <param name="newPlannedEndDate">Ngày cuối dự kiến mới.</param>
    /// <param name="currentPlannedEndDate">Ngày cuối dự kiến hiện tại.</param>
    /// <param name="systemDate">Ngày hệ thống của khách sạn.</param>
    /// <returns>Lỗi đầu tiên hoặc null.</returns>
    public static RoomBlockInputError? ValidateExtend(string? reason, DateTime? newPlannedEndDate, DateTime? currentPlannedEndDate, DateTime systemDate)
    {
        var reasonError = ValidateReason(reason);
        if (reasonError is not null)
            return reasonError;
        if (newPlannedEndDate is null)
            return new RoomBlockInputError(FieldNewPlannedEndDate, MsgNewEndRequired);
        if (currentPlannedEndDate is { } current && newPlannedEndDate.Value.Date <= current.Date)
            return new RoomBlockInputError(FieldNewPlannedEndDate, MsgNewEndNotAfterCurrent);
        if (newPlannedEndDate.Value.Date < systemDate.Date)
            return new RoomBlockInputError(FieldNewPlannedEndDate, MsgNewEndBeforeSystemDate);
        return null;
    }

    /// <summary>
    /// Hàm làm gì: hash NGẮN (16 ký tự hex) của bộ giá trị khoá hàng loạt — phần GHÉP vào khoá idempotency của lô để «cùng khoá + giá trị khác» KHÔNG bị phát lại kết quả cũ (lessons #12). Tham số: loại, lý do, ngày bắt đầu, ngày cuối dự kiến.
    /// Trả về: chuỗi hex (xác định, không phụ thuộc văn hoá). Tác dụng phụ: không.
    /// </summary>
    /// <param name="type">Loại khoá.</param>
    /// <param name="reason">Lý do.</param>
    /// <param name="startDate">Ngày bắt đầu.</param>
    /// <param name="plannedEndDate">Ngày cuối dự kiến.</param>
    /// <returns>Hash 16 ký tự hex.</returns>
    public static string BatchValueHash(ERoomBlockType type, string reason, DateTime startDate, DateTime? plannedEndDate)
    {
        var text = string.Join('|', (int)type, reason, startDate.Date.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture), plannedEndDate?.Date.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
    }

    private static RoomBlockInputError? ValidateReason(string? reason)
    {
        var text = reason?.Trim() ?? string.Empty;
        if (text.Length == 0)
            return new RoomBlockInputError(FieldReason, MsgReasonRequired);
        if (text.Length > ReasonMaxLength)
            return new RoomBlockInputError(FieldReason, MsgReasonTooLong);
        return null;
    }
}
