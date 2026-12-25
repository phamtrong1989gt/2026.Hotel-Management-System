using System.Text.RegularExpressions;
using App.Modules.PMS.Domain;
using App.Modules.PMS.Persistence;
using PTCore.Common;
using PTCore.Modules.Category.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Quy tắc THUẦN của module khai báo lưu trú (#37) — không chạm CSDL, không trạng thái: mục còn thiếu, máy trạng thái K44, hạn khai báo, quá hạn, kiểm ô văn bản.
/// Mọi mốc giờ là giờ Việt Nam (UTC+7, <c>AppClock.Now</c> — R-07-01-11). NGOẠI LỆ (ĐỔI 2026-12-23, R-07-04-16): «bây giờ» để SO với hạn khai báo và với mốc Check-in (<c>ActualCheckInTime ?? CheckInTime</c>) là GIỜ NGHIỆP VỤ của ngày hệ thống
/// (<see cref="ReservationActualTimeRules.ActualNow"/>) — hàm ở đây nhận «bây giờ» làm tham số nên không tự đọc đồng hồ. Nguồn: F-07-01, F-07-03, F-07-04 (mã R-… ở từng hàm).
/// </summary>
public static class DeclarationRules
{
    /// <summary>Khoảng ngày tối đa của Làm mới dữ liệu và danh sách khách lưu trú (R-07-01-37, R-07-07-11).</summary>
    public const int MaxRangeDays = 31;

    /// <summary>Số hồ sơ tối đa mỗi lô xuất / mỗi lần chọn từng dòng (R-07-02-4).</summary>
    public const int MaxExportBatch = 500;

    /// <summary>Số hồ sơ tối đa mỗi lệnh Xác nhận / Báo lỗi / Thử lại / Khai báo lại (một trang — R-07-03-27).</summary>
    public const int MaxProcessIds = 100;

    /// <summary>Độ dài tối đa Ghi chú / Lý do (R-07-03-8, 12, 16).</summary>
    public const int TextMaxLength = 500;

    /// <summary>Độ dài tối đa ô tìm (R-07-01-39).</summary>
    public const int KeywordMaxLength = 100;

    /// <summary>Cỡ trang mặc định (DC-14).</summary>
    public const int DefaultPageSize = 50;

    /// <summary>Cỡ trang tối đa (DC-14).</summary>
    public const int MaxPageSize = 100;

    /// <summary>Lô «Đang tạo» quá số phút này coi là lỗi (R-07-02-17).</summary>
    public const int StaleCreatingMinutes = 15;

    /// <summary>Phòng-đơn vừa Check-in trong số phút này chưa tính «thiếu hồ sơ» (R-07-04-18, 23).</summary>
    public const int MissingRecordGraceMinutes = 15;

    /// <summary>Số dòng tối đa của Xuất Excel / In danh sách khách lưu trú (R-07-07-31).</summary>
    public const int GuestListMaxRows = 5000;

    /// <summary>Tên hiển thị của hồ sơ đã dọn dữ liệu cá nhân (R-07-01-36).</summary>
    public const string AnonymizedName = "ĐÃ ẨN DANH";

    /// <summary>Tiền tố ghi chú của hồ sơ Đã khai báo bị hoàn tác Check-in (R-07-01-32).</summary>
    public const string CancelNotePrefix = "Cần huỷ khai báo; ";

    /// <summary>Thông điệp chung: không tìm thấy.</summary>
    public const string MsgNotFound = "Dữ liệu không tồn tại";

    /// <summary>R-07-01-37.</summary>
    public const string MsgRangeTooLarge = "RANGE_TOO_LARGE: Khoảng ngày đến tối đa 31 ngày";

    /// <summary>R-07-01-37 [AI đề xuất].</summary>
    public const string MsgRangeRequired = "RANGE_REQUIRED: Chọn khoảng ngày đến (tối đa 31 ngày)";

    /// <summary>Ngày đầu sau ngày cuối.</summary>
    public const string MsgRangeInverted = "RANGE_INVERTED: Từ ngày không được sau Đến ngày";

    /// <summary>R-07-07-11.</summary>
    public const string MsgGuestRangeTooLarge = "RANGE_TOO_LARGE: Khoảng ngày tối đa 31 ngày";

    /// <summary>R-07-02-4.</summary>
    public const string MsgExportLimit = "EXPORT_LIMIT: Mỗi lần xuất tối đa 500 hồ sơ";

    /// <summary>R-07-02-5.</summary>
    public const string MsgNothingToExport = "NOTHING_TO_EXPORT: Không có hồ sơ đủ điều kiện để xuất";

    /// <summary>R-07-02-8.</summary>
    public const string MsgIdUnreadable = "Không đọc được số giấy tờ của khách";

    /// <summary>R-07-02-18.</summary>
    public const string MsgFileFailed = "Xuất file không thành công, các hồ sơ chuyển sang trạng thái Lỗi. Hãy thử lại sau.";

    /// <summary>R-07-02-17 [AI đề xuất].</summary>
    public const string MsgStaleBatch = "Lô xuất bị gián đoạn quá 15 phút";

    /// <summary>R-07-02-22.</summary>
    public const string MsgFileExpired = "FILE_EXPIRED: File đã hết hạn và đã bị xoá. Hãy xuất lại.";

    /// <summary>R-07-03-17.</summary>
    public const string MsgErrState = "Dữ liệu đã thay đổi, vui lòng tải lại rồi làm lại";

    /// <summary>Xuất tất cả: hồ sơ vừa được xuất ở lượt khác (decisions #23).</summary>
    public const string MsgExportedMeanwhile = "Hồ sơ đã được xuất trước đó; muốn xuất lại hãy chọn riêng dòng này";

    /// <summary>R-07-03-7.</summary>
    public const string MsgContentChanged = "Dữ liệu của khách đã thay đổi sau lần xuất file, hãy xuất lại";

    /// <summary>R-07-03-14.</summary>
    public const string MsgRedeclareChanged = "Hồ sơ đã thay đổi trạng thái, hãy tải lại rồi làm lại";

    /// <summary>R-07-03-14 [AI đề xuất].</summary>
    public const string MsgRedeclareNotAllowed = "Hồ sơ không khai báo lại được (hết hiệu lực, đã dọn dữ liệu, khách yêu cầu xoá hoặc Check-in đã bị hoàn tác)";

    /// <summary>R-07-03-13 [AI đề xuất].</summary>
    public const string MsgRetryNotAllowed = "Hồ sơ còn thiếu dữ liệu hoặc không còn ở trạng thái Lỗi";

    /// <summary>R-07-03-20.</summary>
    public const string MsgIdNumberInText = "ID_NUMBER_IN_TEXT: Không nhập số giấy tờ vào ô này";

    /// <summary>R-07-03-12, 16.</summary>
    public const string MsgReasonRequired = "REQUIRED: Lý do không được để trống";

    /// <summary>R-07-03-8, 12, 16.</summary>
    public const string MsgTextTooLong = "LENGTH: Tối đa 500 ký tự";

    /// <summary>R-07-03-27 [AI đề xuất].</summary>
    public const string MsgIdsRequired = "REQUIRED: Chọn ít nhất một hồ sơ";

    /// <summary>Vượt 100 hồ sơ mỗi lệnh (R-07-03-27).</summary>
    public const string MsgIdsTooMany = "TOO_MANY_IDS: Mỗi lần xử lý tối đa 100 hồ sơ";

    /// <summary>Mã: hồ sơ đang bị lệnh khác giữ khoá (A-130).</summary>
    public const string CodeBusy = "ERR-BUSY";

    /// <summary>Hồ sơ đang bị lệnh khác giữ khoá.</summary>
    public const string MsgBusy = "Hồ sơ đang được người khác xử lý, vui lòng thử lại";

    /// <summary>Mã kết quả: lần gửi trước CÙNG RequestId của lệnh Xuất đang chạy (A-130 mục 1).</summary>
    public const string CodeInProgress = "IN_PROGRESS";

    /// <summary>A-130 mục 1.</summary>
    public const string MsgExportInProgress = "IN_PROGRESS: Lần xuất trước với cùng yêu cầu đang được xử lý, vui lòng đợi rồi bấm lại";

    /// <summary>Trần số hồ sơ của «Xuất tất cả theo bộ lọc» [AI-PROPOSED] (10 lô 500).</summary>
    public const int MaxExportAll = 5000;

    /// <summary>Vượt trần Xuất tất cả theo bộ lọc [AI-PROPOSED].</summary>
    public const string MsgExportAllLimit = "EXPORT_ALL_LIMIT: Theo bộ lọc có quá 5.000 hồ sơ, hãy thu hẹp bộ lọc";

    /// <summary>Còn hạn mà file không có trên máy chủ đang xử lý yêu cầu (A-130 mục 2 — không đánh dấu đã xoá).</summary>
    public const string MsgFileNotOnServer = "FILE_NOT_ON_SERVER: File không có trên máy chủ này, vui lòng thử lại sau hoặc xuất lại";

    /// <summary>A-130 mục 4.</summary>
    public const string MsgInvalidCharacters = "Dữ liệu khách có ký tự không hợp lệ cho file khai báo, hãy sửa hồ sơ khách rồi xuất lại";

    /// <summary>Thời hạn chờ khoá hàng hồ sơ.</summary>
    public static readonly TimeSpan RowLockTimeout = TimeSpan.FromSeconds(5);

    /// <summary>R-07-07-31.</summary>
    public const string MsgGuestListTooMany = "TOO_MANY_ROWS: Kết quả vượt 5.000 dòng, hãy thu hẹp bộ lọc";

    /// <summary>R-07-07-31 [AI đề xuất].</summary>
    public const string MsgGuestListEmpty = "NO_ROWS: Không có dòng nào để xuất";

    /// <summary>R-07-07-34.</summary>
    public const string MsgLogFailed = "Không ghi được nhật ký thao tác, vui lòng thử lại.";

    private static readonly Regex _idNumberPattern = new(@"\d{9,}", RegexOptions.Compiled | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));

    /// <summary>
    /// Hàm làm gì: tính mã «mục còn thiếu» của bộ chuyển đổi mặc định (R-07-01-13) có áp miễn số giấy tờ theo tuổi (R-07-01-26).
    /// Tham số: <paramref name="facts"/> — dữ kiện khách; <paramref name="ageThreshold"/> — <c>NoIdAgeThreshold</c>. Trả về: chuỗi mã ngăn «;» hoặc <c>null</c> khi đủ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="facts">Dữ kiện khách.</param>
    /// <param name="ageThreshold">Ngưỡng tuổi miễn số giấy tờ.</param>
    /// <returns>Mã thiếu hoặc null.</returns>
    public static string? MissingCodes(DeclarationGuestFacts facts, int ageThreshold)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var codes = new List<string>();
        if (!facts.HasGuest)
        {
            codes.Add(StayDeclarationMissingCodes.NoGuest);
        }
        else
        {
            var hasNumber = !string.IsNullOrWhiteSpace(facts.IdentificationCard);
            if (!hasNumber)
            {
                if (!IsAgeExempt(facts.NoIdDocument, facts.IdentificationCard, facts.Birthday, facts.ArrivedAt, ageThreshold))
                    codes.Add(StayDeclarationMissingCodes.NoIdNumber);
            }
            else if (facts.IdentificationType is null)
            {
                codes.Add(StayDeclarationMissingCodes.NoIdType);
            }

            if (!facts.NationalityResolved)
                codes.Add(StayDeclarationMissingCodes.NationalityUnresolved);
        }

        if (facts.ArrivedAt is null)
            codes.Add(StayDeclarationMissingCodes.NoArrival);
        return codes.Count == 0 ? null : string.Join(';', codes);
    }

    /// <summary>
    /// Hàm làm gì: khách được miễn số giấy tờ theo tuổi (R-07-01-26): tick «Không có giấy tờ», CHƯA có số, có ngày sinh và tuổi tròn tại ngày đến nhỏ hơn ngưỡng.
    /// Tham số: cờ không giấy tờ; số giấy tờ; ngày sinh; giờ đến; ngưỡng. Trả về: true khi miễn. Tác dụng phụ: không.
    /// </summary>
    /// <param name="noIdDocument">Cờ «Không có giấy tờ».</param>
    /// <param name="card">Số giấy tờ.</param>
    /// <param name="birthday">Ngày sinh.</param>
    /// <param name="arrivedAt">Giờ đến.</param>
    /// <param name="ageThreshold">Ngưỡng tuổi.</param>
    /// <returns>Có được miễn.</returns>
    public static bool IsAgeExempt(bool noIdDocument, string? card, DateTime? birthday, DateTime? arrivedAt, int ageThreshold)
        => noIdDocument && string.IsNullOrWhiteSpace(card) && AgeOn(birthday, arrivedAt) is { } age && age < ageThreshold;

    /// <summary>
    /// Hàm làm gì: số năm tròn từ ngày sinh tới ngày của <paramref name="at"/>. Tham số: ngày sinh; mốc. Trả về: tuổi hoặc null khi thiếu một trong hai. Tác dụng phụ: không.
    /// </summary>
    /// <param name="birthday">Ngày sinh.</param>
    /// <param name="at">Mốc tính tuổi.</param>
    /// <returns>Tuổi tròn.</returns>
    public static int? AgeOn(DateTime? birthday, DateTime? at)
    {
        if (birthday is not { } born || at is not { } when) return null;
        var age = when.Year - born.Year;
        if (when.Date < born.Date.AddYears(age)) age--;
        return age;
    }

    /// <summary>
    /// Hàm làm gì: đánh giá trạng thái sau khi làm mới (K44 — R-07-01-19…22); một lần làm mới có thể đi qua hai trạng thái liên tiếp.
    /// Tham số: trạng thái hiện tại; dữ liệu đủ (<c>MissingCodes</c> rỗng); <c>ContentVersion</c>; <c>ExportedContentVersion</c>; <c>DeclaredContentVersion</c>.
    /// Trả về: các bước đổi theo thứ tự (rỗng = giữ nguyên). Tác dụng phụ: không.
    /// </summary>
    /// <param name="current">Trạng thái hiện tại.</param>
    /// <param name="complete">Dữ liệu đủ.</param>
    /// <param name="contentVersion">Phiên bản nội dung hiện tại.</param>
    /// <param name="exportedVersion">Phiên bản lúc xuất.</param>
    /// <param name="declaredVersion">Phiên bản lúc xác nhận.</param>
    /// <returns>Các bước đổi trạng thái.</returns>
    public static List<DeclarationStep> Evaluate(EStayDeclarationStatus current, bool complete, int contentVersion, int? exportedVersion, int? declaredVersion)
    {
        var steps = new List<DeclarationStep>();
        var status = current;
        void Move(EStayDeclarationStatus to) { steps.Add(new DeclarationStep(status, to)); status = to; }

        if (status == EStayDeclarationStatus.Declared && contentVersion > (declaredVersion ?? 0))
            Move(EStayDeclarationStatus.Incomplete);                     // R-07-01-21
        else if (status == EStayDeclarationStatus.Exported && contentVersion > (exportedVersion ?? 0))
            Move(EStayDeclarationStatus.Ready);                          // R-07-01-20
        else if (status == EStayDeclarationStatus.Error && !complete)
            Move(EStayDeclarationStatus.Incomplete);                     // R-07-01-22

        if (status == EStayDeclarationStatus.Incomplete && complete)
            Move(EStayDeclarationStatus.Ready);                          // R-07-01-19
        else if (status == EStayDeclarationStatus.Ready && !complete)
            Move(EStayDeclarationStatus.Incomplete);                     // R-07-01-19
        return steps;
    }

    /// <summary>
    /// Hàm làm gì: loại khách (R-07-01-15): 0 Việt Nam khi quốc tịch nội tệ (<c>IsMainCurrency</c>, A-15), 1 Nước ngoài, trống khi dòng thiếu khách hoặc không tra được quốc tịch.
    /// Tham số: mã khách; cờ nội tệ của quốc tịch (null = không tra được). Trả về: loại hoặc null. Tác dụng phụ: không.
    /// </summary>
    /// <param name="customerId">Mã khách.</param>
    /// <param name="isMainCurrency">Cờ nội tệ của quốc tịch.</param>
    /// <returns>Loại khách.</returns>
    public static byte? GuestKind(int? customerId, bool? isMainCurrency)
        => customerId is null || isMainCurrency is null ? null : isMainCurrency.Value ? (byte)0 : (byte)1;

    /// <summary>
    /// Hàm làm gì: hạn khai báo (R-07-04-4…7). Việt Nam: giờ của mốc ≤ giờ hạn trong ngày ⇒ ngày của mốc lúc giờ hạn, ngược lại hôm sau lúc giờ hạn sáng; nước ngoài: mốc + số giờ;
    /// dòng thiếu khách: hạn SỚM HƠN của hai cách. Tham số: mốc; loại khách; là dòng thiếu khách; cấu hình. Trả về: hạn hoặc null (chưa xác định). Tác dụng phụ: không.
    /// </summary>
    /// <param name="basis">Mốc tính hạn (<c>DeadlineBasisAt</c>).</param>
    /// <param name="guestKind">Loại khách.</param>
    /// <param name="noGuest">Là dòng thiếu khách.</param>
    /// <param name="settings">Cấu hình của khách sạn (hoặc mặc định).</param>
    /// <returns>Hạn khai báo.</returns>
    public static DateTime? Deadline(DateTime? basis, byte? guestKind, bool noGuest, DeclarationSettingValues settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (basis is not { } at) return null;
        var domestic = TimeOnly.FromDateTime(at) <= settings.DomesticCutoffTime
            ? at.Date + settings.DomesticCutoffTime.ToTimeSpan()
            : at.Date.AddDays(1) + settings.DomesticNextDayDeadlineTime.ToTimeSpan();
        var foreign = at.AddHours(settings.ForeignDeadlineHours);
        if (noGuest) return domestic < foreign ? domestic : foreign;
        return guestKind switch { 0 => domestic, 1 => foreign, _ => null };
    }

    /// <summary>
    /// Hàm làm gì: hồ sơ KHÔNG tính quá hạn theo R-07-04-11: khách tick «Không có giấy tờ», mã thiếu CHỈ có <c>THIEU_GIAY_TO</c> và phòng-đơn đã Checkout.
    /// Tham số: cờ không giấy tờ; mã thiếu; trạng thái phòng-đơn lúc truy vấn. Trả về: true khi miễn. Tác dụng phụ: không.
    /// </summary>
    /// <param name="noIdDocument">Cờ không giấy tờ.</param>
    /// <param name="missingCodes">Mã thiếu.</param>
    /// <param name="roomStatus">Trạng thái phòng-đơn.</param>
    /// <returns>Có miễn tính quá hạn.</returns>
    public static bool IsOverdueExempt(bool noIdDocument, string? missingCodes, EReservationRoomStatus? roomStatus)
    {
        var codes = StayDeclarationMissingCodes.Split(missingCodes);
        return noIdDocument && roomStatus == EReservationRoomStatus.Checkout && codes.Count == 1 && codes[0] == StayDeclarationMissingCodes.NoIdNumber;
    }

    /// <summary>
    /// Hàm làm gì: tình trạng hạn (R-07-04-9, 10, 13): 0 Quá hạn · 1 Còn hạn · 2 Chưa xác định; hồ sơ Đã khai báo hoặc được miễn (R-07-04-11) không bao giờ quá hạn.
    /// Tham số: trạng thái; hạn; miễn; giờ hiện tại. Trả về: tình trạng. Tác dụng phụ: không.
    /// </summary>
    /// <param name="status">Trạng thái hồ sơ.</param>
    /// <param name="deadline">Hạn.</param>
    /// <param name="exempt">Được miễn tính quá hạn.</param>
    /// <param name="now">Giờ hiện tại (UTC+7).</param>
    /// <returns>0 Quá hạn · 1 Còn hạn · 2 Chưa xác định.</returns>
    public static byte DeadlineState(EStayDeclarationStatus status, DateTime? deadline, bool exempt, DateTime now)
    {
        if (deadline is not { } due) return 2;
        if (status == EStayDeclarationStatus.Declared || exempt) return 1;
        return now > due ? (byte)0 : (byte)1;
    }

    /// <summary>
    /// Hàm làm gì: đủ điều kiện xuất file (R-07-02-3): Sẵn sàng / Đã xuất, đủ dữ liệu, còn hiệu lực, chưa dọn, không yêu cầu xoá, không Cần huỷ khai báo.
    /// Tham số: hồ sơ. Trả về: true khi xuất được. Tác dụng phụ: không.
    /// </summary>
    /// <param name="row">Hồ sơ.</param>
    /// <returns>Xuất được.</returns>
    public static bool CanExport(StayDeclaration row)
        => row.Status is EStayDeclarationStatus.Ready or EStayDeclarationStatus.Exported
           && !HasMissing(row) && !row.IsObsolete && !row.IsPersonalDataCleared && row.ErasureRequestedAt is null && row.CheckinRevertedAt is null;

    /// <summary>
    /// Hàm làm gì: đủ điều kiện «Xác nhận đã khai báo» (R-07-03-1, 7): Đã xuất, đủ dữ liệu, nội dung chưa đổi từ lần xuất.
    /// Tham số: hồ sơ. Trả về: true khi xác nhận được. Tác dụng phụ: không.
    /// </summary>
    /// <param name="row">Hồ sơ.</param>
    /// <returns>Xác nhận được.</returns>
    public static bool CanConfirm(StayDeclaration row)
        => row.Status == EStayDeclarationStatus.Exported && row.ExportedContentVersion == row.ContentVersion && !HasMissing(row);

    /// <summary>Hàm làm gì: đủ điều kiện «Báo lỗi» (R-07-03-2): Đã xuất. Tham số: hồ sơ. Trả về: true khi báo lỗi được. Tác dụng phụ: không.</summary>
    /// <param name="row">Hồ sơ.</param>
    /// <returns>Báo lỗi được.</returns>
    public static bool CanReportError(StayDeclaration row) => row.Status == EStayDeclarationStatus.Exported;

    /// <summary>Hàm làm gì: đủ điều kiện «Thử lại» (R-07-03-3): Lỗi và đủ dữ liệu. Tham số: hồ sơ. Trả về: true khi thử lại được. Tác dụng phụ: không.</summary>
    /// <param name="row">Hồ sơ.</param>
    /// <returns>Thử lại được.</returns>
    public static bool CanRetry(StayDeclaration row) => row.Status == EStayDeclarationStatus.Error && !HasMissing(row);

    /// <summary>
    /// Hàm làm gì: dòng khách trong phòng thuộc về người CHƯA TỪNG lưu trú (R-07-01-53, R-07-07-36 — review độc lập 2026-12-25 mục G-1): khách đã được gỡ khỏi phòng-đơn TRƯỚC khi phòng nhận phòng.
    /// Gỡ khách chỉ đặt giờ rời, KHÔNG xoá dòng (R-06-09); lúc nhận phòng chỉ dòng CHƯA có giờ rời được đóng dấu giờ vào = giờ nhận thực tế (R-06-05-19). Dữ liệu không có cột đánh dấu nên luật SUY từ
    /// bốn mốc và chỉ kết luận khi một khách đã ở thật KHÔNG thể tạo ra cùng hình dạng (nghi ngờ ⇒ giữ khách, thà thừa còn hơn sót người trong hồ sơ nộp công an):
    /// (0) dòng phải được LẬP trước giờ nhận phòng thực tế — dòng lập sau đó là khách vào thêm, luôn là khách đã ở; dòng có giờ vào ĐÚNG bằng giờ nhận thực tế là dòng được đóng dấu lúc nhận phòng ⇒ không bao giờ bỏ;
    /// (1) giờ vào TRƯỚC giờ nhận thực tế (phòng nhận đúng / muộn hơn dự kiến) và giờ rời (cắt tới phút) không muộn hơn giờ nhận thực tế;
    /// (2) giờ vào SAU giờ nhận thực tế (phòng nhận SỚM hơn dự kiến) và dòng không dài phút nào — gỡ trước giờ vào dự kiến thì giờ rời bị kẹp về đúng giờ vào.
    /// Phòng-đơn chưa có giờ nhận thực tế ⇒ không bỏ ai. Giới hạn đã biết: xem backlog Declaration 2026-12-25 (lễ tân nhập giờ nhận thực tế lùi về trước giờ gỡ khách; ngày hệ thống trễ).
    /// Tham số: giờ vào, giờ rời, giờ LẬP dòng (giờ thật) của khách; giờ nhận phòng thực tế của phòng-đơn. Trả về: true khi phải bỏ qua dòng khách. Tác dụng phụ: không.
    /// </summary>
    /// <param name="guestCheckIn">Giờ vào riêng của khách.</param>
    /// <param name="guestCheckOut">Giờ rời riêng của khách (trống = chưa rời).</param>
    /// <param name="lineCreatedAt">Giờ lập dòng khách trong phòng (giờ thật).</param>
    /// <param name="roomArrivedAt">Giờ nhận phòng THỰC TẾ của phòng-đơn (<c>ActualCheckInTime</c>; trống = chưa có).</param>
    /// <returns>Đã gỡ trước khi nhận phòng.</returns>
    public static bool LeftBeforeArrival(DateTime guestCheckIn, DateTime? guestCheckOut, DateTime lineCreatedAt, DateTime? roomArrivedAt)
    {
        if (guestCheckOut is not { } left || roomArrivedAt is not { } arrived || lineCreatedAt >= arrived)
            return false;
        return (guestCheckIn < arrived && ReservationActualTimeRules.Minute(left) <= arrived) || (guestCheckIn > arrived && left <= guestCheckIn);
    }

    /// <summary>Hàm làm gì: hồ sơ bị chặn «Khai báo lại» bất kể trạng thái (R-07-03-14). Tham số: hồ sơ. Trả về: true khi bị chặn. Tác dụng phụ: không.</summary>
    /// <param name="row">Hồ sơ.</param>
    /// <returns>Bị chặn.</returns>
    public static bool IsRedeclareBlocked(StayDeclaration row) => row.IsObsolete || row.IsPersonalDataCleared || row.CheckinRevertedAt is not null;

    /// <summary>Hàm làm gì: đủ điều kiện «Khai báo lại» (R-07-03-4, 14): Đã khai báo và không bị chặn. Tham số: hồ sơ. Trả về: true khi khai báo lại được. Tác dụng phụ: không.</summary>
    /// <param name="row">Hồ sơ.</param>
    /// <returns>Khai báo lại được.</returns>
    public static bool CanRedeclare(StayDeclaration row) => row.Status == EStayDeclarationStatus.Declared && !IsRedeclareBlocked(row);

    /// <summary>
    /// Hàm làm gì: câu loại dòng sai trạng thái ngay từ lúc gửi (không phải do người khác vừa đổi) — nêu đúng lý do.
    /// Tham số: việc định làm; trạng thái cần; trạng thái đang có. Trả về: câu. Tác dụng phụ: không.
    /// </summary>
    /// <param name="action">Việc (xác nhận, báo lỗi, khai báo lại).</param>
    /// <param name="required">Trạng thái cần.</param>
    /// <param name="actual">Trạng thái đang có.</param>
    /// <returns>Câu lý do.</returns>
    public static string MsgNotInStatus(string action, EStayDeclarationStatus required, EStayDeclarationStatus actual)
        => $"Chỉ {action} được hồ sơ {required.ToDisplayName()}; hồ sơ này đang {actual.ToDisplayName()}";

    private static bool HasMissing(StayDeclaration row) => StayDeclarationMissingCodes.Split(row.MissingCodes).Count > 0;

    /// <summary>
    /// Hàm làm gì: ô văn bản tự do có chuỗi từ 9 chữ số liên tiếp (nghi số giấy tờ — R-07-03-20). Tham số: chuỗi. Trả về: true khi có. Tác dụng phụ: không.
    /// </summary>
    /// <param name="text">Chuỗi người dùng nhập.</param>
    /// <returns>Có chuỗi số dài.</returns>
    public static bool ContainsIdNumber(string? text) => !string.IsNullOrEmpty(text) && _idNumberPattern.IsMatch(text);

    /// <summary>
    /// Hàm làm gì: nhãn cột «Loại giấy tờ» (R-07-01-41): «Không có giấy tờ» (+ «(dưới N tuổi)» khi được miễn) khi tick và chưa có số; ngược lại tên loại.
    /// Tham số: loại; cờ không giấy tờ; số; miễn tuổi; ngưỡng. Trả về: nhãn (trống khi chưa có loại). Tác dụng phụ: không.
    /// </summary>
    /// <param name="type">Loại giấy tờ.</param>
    /// <param name="noIdDocument">Cờ không giấy tờ.</param>
    /// <param name="card">Số giấy tờ.</param>
    /// <param name="exempt">Được miễn theo tuổi.</param>
    /// <param name="ageThreshold">Ngưỡng tuổi.</param>
    /// <returns>Nhãn loại giấy tờ.</returns>
    public static string IdentificationTypeName(EIdentificationType? type, bool noIdDocument, string? card, bool exempt, int ageThreshold)
    {
        if (noIdDocument && string.IsNullOrWhiteSpace(card))
            return exempt ? $"Không có giấy tờ (dưới {ageThreshold} tuổi)" : "Không có giấy tờ";
        return type?.ToDisplayName() ?? string.Empty;
    }

    /// <summary>
    /// Hàm làm gì: năm cột nội dung khai báo khác giá trị đã lưu (R-07-01-16: họ tên, quốc tịch, số giấy tờ NGUYÊN VĂN, loại, giờ đến) — không so <c>IdDocRevision</c>, phòng, ngày đi, cờ không giấy tờ.
    /// Tham số: hồ sơ đã lưu; năm giá trị mới. Trả về: true khi có cột đổi. Tác dụng phụ: không.
    /// </summary>
    /// <param name="row">Hồ sơ đã lưu.</param>
    /// <param name="fullName">Họ tên mới.</param>
    /// <param name="nationalityId">Quốc tịch mới.</param>
    /// <param name="card">Số giấy tờ mới.</param>
    /// <param name="type">Loại giấy tờ mới.</param>
    /// <param name="arrivedAt">Giờ đến mới.</param>
    /// <returns>Nội dung có đổi.</returns>
    public static bool ContentDiffers(StayDeclaration row, string? fullName, int? nationalityId, string? card, EIdentificationType? type, DateTime? arrivedAt)
    {
        ArgumentNullException.ThrowIfNull(row);
        return !string.Equals(row.FullName, fullName, StringComparison.Ordinal)
               || row.NationalityId != nationalityId
               || !string.Equals(row.IdentificationCard, card, StringComparison.Ordinal)
               || row.IdentificationType != type
               || row.ArrivedAt != arrivedAt;
    }

    /// <summary>
    /// Hàm làm gì: gỡ tiền tố «Cần huỷ khai báo; » khỏi ghi chú khi phòng-đơn quay lại tập Checkin / Checkout (R-07-01-9). Tham số: ghi chú. Trả về: ghi chú đã gỡ (trống ⇒ null). Tác dụng phụ: không.
    /// </summary>
    /// <param name="note">Ghi chú hiện tại.</param>
    /// <returns>Ghi chú sau khi gỡ.</returns>
    public static string? RemoveCancelPrefix(string? note)
    {
        if (string.IsNullOrEmpty(note)) return note;
        var cleaned = note.StartsWith(CancelNotePrefix, StringComparison.Ordinal) ? note[CancelNotePrefix.Length..] : note;
        return cleaned.Length == 0 ? null : cleaned;
    }

    /// <summary>
    /// Hàm làm gì: kiểm khoảng ngày (bắt buộc, đầu không sau cuối, tối đa <see cref="MaxRangeDays"/> ngày tính cả hai đầu). Tham số: từ ngày; đến ngày; thông điệp khi quá dài.
    /// Trả về: thông điệp lỗi hoặc null khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="from">Từ ngày.</param>
    /// <param name="to">Đến ngày.</param>
    /// <param name="tooLarge">Thông điệp khi vượt 31 ngày.</param>
    /// <returns>Thông điệp lỗi hoặc null.</returns>
    public static string? CheckRange(DateTime? from, DateTime? to, string tooLarge)
    {
        if (from is null || to is null) return MsgRangeRequired;
        if (from.Value.Date > to.Value.Date) return MsgRangeInverted;
        return (to.Value.Date - from.Value.Date).TotalDays + 1 > MaxRangeDays ? tooLarge : null;
    }

    /// <summary>
    /// Hàm làm gì: tham số tính hạn TẠI CSDL (A-130 mục 5): quốc tịch nội tệ ⇒ danh sách Việt Nam, quốc tịch còn lại (kể cả ngừng dùng) ⇒ danh sách nước ngoài, giờ hạn đổi ra phút trong ngày.
    /// Tham số: cấu hình; toàn bộ quốc tịch của lõi; giờ hiện tại. Trả về: tham số hạn. Tác dụng phụ: không.
    /// </summary>
    /// <param name="settings">Cấu hình khai báo.</param>
    /// <param name="nationalities">Quốc tịch của lõi.</param>
    /// <param name="now">Giờ hiện tại (UTC+7).</param>
    /// <returns>Tham số hạn.</returns>
    public static DeclarationDeadlineQuery DeadlineQuery(DeclarationSettingValues settings, IEnumerable<Nationality> nationalities, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var all = (nationalities ?? []).ToList();
        return new DeclarationDeadlineQuery
        {
            DomesticIds = all.Where(x => x.IsMainCurrency).Select(x => x.Id).ToList(),
            ForeignIds = all.Where(x => !x.IsMainCurrency).Select(x => x.Id).ToList(),
            CutoffMinutes = settings.DomesticCutoffTime.Hour * 60 + settings.DomesticCutoffTime.Minute,
            NextDayMinutes = settings.DomesticNextDayDeadlineTime.Hour * 60 + settings.DomesticNextDayDeadlineTime.Minute,
            ForeignHours = settings.ForeignDeadlineHours,
            Now = now,
        };
    }
}
