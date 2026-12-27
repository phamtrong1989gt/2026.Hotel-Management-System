using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật THUẦN của cập nhật buồng phòng K65 (F-05-03) — không chạm CSDL, không trạng thái; dịch vụ <see cref="HousekeepingService"/> và test hành vi / đột biến dùng chung.
/// Mã lỗi / câu chữ theo «Ngoại lệ &amp; mã lỗi» của F-05-03 (câu không có ở SRS đánh dấu [AI-PROPOSED]).
/// </summary>
public static class HousekeepingRules
{
    /// <summary>Tên đối tượng nhật ký của dòng đổi giá trị theo PHÒNG (R-05-03-35: ObjectType = chức năng, ObjectId = phòng).</summary>
    public const string LogObject = "Housekeeping";

    /// <summary>
    /// Hàm làm gì: Id nhật ký của dòng tóm tắt LÔ (R-05-03-35: lô ghi thêm MỘT dòng tóm tắt). Dòng này ghi dưới CÙNG đối tượng <see cref="LogObject"/> với dòng theo phòng — nút «Lịch sử» của màn Buồng phòng lọc đúng theo tên đối tượng đó
    /// (<c>historyObjectNames = [moduleName]</c>) nên lời hứa «xem kết quả ở Lịch sử» (UI-05-03-9) mới đúng; đối tượng «BatchOperation» là của MỌI module dùng bảng lô (vd Xoá dữ liệu khách) nên KHÔNG đưa vào phạm vi Lịch sử của màn.
    /// Id KHÔNG phải số: số lô trùng Id phòng thì lịch sử MỘT phòng (đối tượng Housekeeping + Id phòng) sẽ lẫn dòng tóm tắt của lô khác.
    /// Tham số: Id lô. Trả về: «BatchOperation:{Id lô}» (≤ 64 ký tự). Tác dụng phụ: không.
    /// </summary>
    /// <param name="batchId">Id lô.</param>
    /// <returns>Id nhật ký.</returns>
    public static string BatchLogId(int batchId) => "BatchOperation:" + batchId.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Hành động nhật ký của K65 (tệp luồng §3).</summary>
    public const string ActionUpdate = "UpdateHousekeeping";

    /// <summary>Độ dài tối đa của ghi chú buồng phòng sau khi cắt đầu cuối (R-05-03-7, cột <c>nvarchar(500)</c>).</summary>
    public const int NoteMaxLength = 500;

    /// <summary>Tiền tố loại thao tác của lô buồng phòng — <c>OperationType</c> = tiền tố + tên trạng thái đích (decisions #3).</summary>
    public const string OperationTypePrefix = "HousekeepingStatus.";

    /// <summary>Độ dài tối đa của <c>RequestId</c> lệnh lô (chừa chỗ cho hậu tố «#k» của lô con — decisions #5) [AI-PROPOSED].</summary>
    public const int BatchRequestIdMaxLength = 56;

    /// <summary>Số phòng tối đa của «Chọn tất cả theo bộ lọc» (decisions #11) [AI-PROPOSED].</summary>
    public const int SelectAllLimit = 1000;

    /// <summary>Số giây cộng thêm vào CF-31 khi chờ khoá hàng <c>Room</c> (R-05-03-10).</summary>
    public const int LockGraceSeconds = 5;

    /// <summary>Thành công.</summary>
    public const string CodeOk = "OK";

    /// <summary>Phòng không còn / ngoài tập hiển thị — «Dữ liệu không tồn tại».</summary>
    public const string CodeNotFound = "NOT_FOUND";

    /// <summary>Không có thay đổi (R-05-03-9) — cũng là lý do Bỏ qua của dòng lô.</summary>
    public const string CodeNoChange = "NO_CHANGE";

    /// <summary>Phòng đã ngừng sử dụng (R-05-03-6) — cũng là lý do Bỏ qua của dòng lô.</summary>
    public const string CodeRoomInactive = "ROOM_INACTIVE";

    /// <summary>Xung đột trạng thái (R-05-03-8).</summary>
    public const string CodeErrState = "ERR-STATE";

    /// <summary>Chờ khoá quá hạn (R-05-03-10).</summary>
    public const string CodeErrBusy = "ERR-BUSY";

    /// <summary>Ngày hệ thống đổi giữa chừng (R-05-03-18).</summary>
    public const string CodeErrDay = "ERR-DAY";

    /// <summary>Tiếp tục / Thử lại khi lô không ở trạng thái cho phép [AI-PROPOSED tên mã].</summary>
    public const string CodeBatchStateInvalid = "BATCH_STATE_INVALID";

    /// <summary>Bên nhận sự kiện từ chối (không có phòng / khác khách sạn) [AI-PROPOSED tên mã].</summary>
    public const string CodeHandlerFailed = "HANDLER_FAILED";

    /// <summary>Một dòng lô lỗi bất ngờ (lỗi CSDL / hạ tầng) — dòng Lỗi, Thử lại được, KHÔNG làm vỡ lô [AI-PROPOSED tên mã].</summary>
    public const string CodeRowFailed = "ERR-ROW";

    /// <summary>Lô đang được chạy ở một yêu cầu khác (gửi lại / thử lại song song) [AI-PROPOSED tên mã].</summary>
    public const string CodeBatchRunning = "BATCH_RUNNING";

    /// <summary>RequestId đã dùng cho lô của MODULE KHÁC (bảng lô dùng chung), hoặc cho NỘI DUNG khác lô buồng phòng đã lưu (đích / tập phòng khác) — máy chủ không ghi gì [AI-PROPOSED tên mã].</summary>
    public const string CodeRequestIdConflict = "REQUEST_ID_CONFLICT";

    /// <summary>Thử lại / Tiếp tục thiếu giá trị đang hiện của dòng [AI-PROPOSED tên mã].</summary>
    public const string CodeItemsIncomplete = "ITEMS_INCOMPLETE";

    /// <summary>Số phòng tối đa của MỘT lệnh lô (trần ở máy chủ; = trần «Chọn tất cả» — decisions #11) [AI-PROPOSED].</summary>
    public const int BatchItemsMax = 1000;

    /// <summary>Câu lô đang chạy ở yêu cầu khác [AI-PROPOSED].</summary>
    public const string MsgBatchRunning = "Lô đang được xử lý ở một yêu cầu khác. Hãy chờ ít phút rồi tải lại kết quả.";

    /// <summary>Câu RequestId đã dùng cho thao tác khác [AI-PROPOSED].</summary>
    public const string MsgRequestIdConflict = "Mã yêu cầu này đã dùng cho nội dung khác nên chưa ghi gì. Hãy đóng hộp rồi thử lại.";

    /// <summary>Câu thiếu giá trị đang hiện của dòng [AI-PROPOSED].</summary>
    public const string MsgItemsIncomplete = "Thiếu trạng thái đang hiện của một số dòng. Hãy tải lại kết quả lô rồi thử lại.";

    /// <summary>Câu vượt trần phòng của lệnh lô [AI-PROPOSED].</summary>
    public const string MsgItemsTooMany = "Mỗi lần đặt trạng thái tối đa 1000 phòng";

    /// <summary>Câu «Không có thay đổi».</summary>
    public const string MsgNoChange = "Không có thay đổi";

    /// <summary>Câu phòng ngừng sử dụng (R-05-03-6).</summary>
    public const string MsgRoomInactive = "Phòng đã ngừng sử dụng, không cập nhật được";

    /// <summary>Câu ERR-STATE (R-05-03-14).</summary>
    public const string MsgErrState = "Trạng thái buồng phòng đã bị thay đổi bởi người khác hoặc hệ thống. Hãy tải lại rồi cập nhật lại.";

    /// <summary>Câu ERR-BUSY (R-05-03-10).</summary>
    public const string MsgErrBusy = "Hệ thống đang đóng ngày, thử lại sau ít phút";

    /// <summary>Câu ERR-DAY [AI-PROPOSED].</summary>
    public const string MsgErrDay = "Ngày hệ thống đã thay đổi. Hãy xem ngày hệ thống mới rồi bấm Tiếp tục.";

    /// <summary>Câu BATCH_STATE_INVALID [AI-PROPOSED].</summary>
    public const string MsgBatchStateInvalid = "Lô không ở trạng thái cho phép thao tác này. Hãy tải lại kết quả.";

    /// <summary>Câu bắt buộc chọn trạng thái (R-05-03-4).</summary>
    public const string MsgStatusRequired = "Trạng thái buồng phòng không được để trống";

    /// <summary>Câu trạng thái ngoài 0..4 (R-05-03-4).</summary>
    public const string MsgStatusInvalid = "Trạng thái buồng phòng không hợp lệ";

    /// <summary>Câu ghi chú quá dài (R-05-03-7).</summary>
    public const string MsgNoteTooLong = "Ghi chú buồng phòng tối đa 500 ký tự";

    /// <summary>Câu lô không có phòng [AI-PROPOSED].</summary>
    public const string MsgItemsRequired = "Chưa chọn phòng nào";

    /// <summary>Câu lô thiếu ngày hệ thống mong đợi [AI-PROPOSED].</summary>
    public const string MsgExpectedDateRequired = "Thiếu ngày hệ thống của lần xác nhận";

    /// <summary>Câu mã yêu cầu lô quá dài [AI-PROPOSED].</summary>
    public const string MsgBatchRequestIdTooLong = "Mã yêu cầu của lô tối đa 56 ký tự";

    /// <summary>Câu khách sạn chưa có ngày hệ thống.</summary>
    public const string MsgNoSystemDate = "Khách sạn chưa có ngày hệ thống";

    /// <summary>
    /// Hàm làm gì: chuẩn hoá ghi chú buồng phòng — cắt khoảng trắng và xuống dòng ở đầu / cuối; chỉ còn rỗng ⇒ <c>null</c> (R-05-03-7). Tham số: <paramref name="note"/> — chuỗi thô.
    /// Trả về: ghi chú đã chuẩn hoá hoặc null. Tác dụng phụ: không.
    /// </summary>
    /// <param name="note">Chuỗi thô.</param>
    /// <returns>Ghi chú đã chuẩn hoá.</returns>
    public static string? NormalizeNote(string? note)
    {
        var trimmed = note?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    /// <summary>Hàm làm gì: giá trị thuộc năm trạng thái đã khai (R-05-03-4). Tham số: giá trị. Trả về: hợp lệ hay không. Tác dụng phụ: không.</summary>
    /// <param name="status">Giá trị cần kiểm.</param>
    /// <returns>Hợp lệ hay không.</returns>
    public static bool IsValidStatus(EHousekeepingStatus? status) => status is { } value && Enum.IsDefined(value);

    /// <summary>
    /// Hàm làm gì: so dưới khoá TX-12 theo ĐÚNG thứ tự R-05-03-8 / 9 — trạng thái và ghi chú đều trùng ⇒ <see cref="HousekeepingDecision.NoChange"/> (kiểm TRƯỚC giá trị mong đợi: bấm lại sau khi mất phản hồi
    /// không nhận ERR-STATE); trạng thái chọn khác đang lưu mà đang lưu khác mong đợi ⇒ <see cref="HousekeepingDecision.ErrState"/>; còn lại ⇒ <see cref="HousekeepingDecision.Write"/> (chỉ đổi ghi chú thì không xét mong đợi).
    /// Tham số: trạng thái / ghi chú đang lưu, trạng thái / ghi chú (đã chuẩn hoá) người dùng chọn, giá trị mong đợi. Trả về: kết cục. Tác dụng phụ: không.
    /// </summary>
    /// <param name="currentStatus">Trạng thái đang lưu.</param>
    /// <param name="currentNote">Ghi chú đang lưu.</param>
    /// <param name="targetStatus">Trạng thái người dùng chọn.</param>
    /// <param name="targetNote">Ghi chú người dùng nhập (đã chuẩn hoá).</param>
    /// <param name="expectedStatus">Giá trị mong đợi (lúc mở hộp / nạp hàng).</param>
    /// <returns>Kết cục.</returns>
    public static HousekeepingDecision Decide(EHousekeepingStatus currentStatus, string? currentNote, EHousekeepingStatus targetStatus, string? targetNote, EHousekeepingStatus expectedStatus)
    {
        var statusChanges = targetStatus != currentStatus;
        var noteChanges = !string.Equals(NormalizeNote(currentNote), targetNote, StringComparison.Ordinal);
        if (!statusChanges && !noteChanges)
            return HousekeepingDecision.NoChange;
        if (statusChanges && currentStatus != expectedStatus)
            return HousekeepingDecision.ErrState;
        return HousekeepingDecision.Write;
    }

    /// <summary>
    /// Hàm làm gì: kết quả của MỘT dòng lô dưới khoá (R-05-03-17): phòng ngừng sử dụng ⇒ Bỏ qua <see cref="CodeRoomInactive"/>; đã ở đích ⇒ Bỏ qua <see cref="CodeNoChange"/>;
    /// đang lưu khác mong đợi (và khác đích) ⇒ Lỗi <see cref="CodeErrState"/>; còn lại ⇒ Đã xử lý. Tham số: phòng còn sử dụng, đang lưu, đích, mong đợi. Trả về: (kết quả, mã). Tác dụng phụ: không.
    /// </summary>
    /// <param name="roomActive">Phòng còn sử dụng.</param>
    /// <param name="currentStatus">Trạng thái đang lưu.</param>
    /// <param name="targetStatus">Trạng thái đích của lô.</param>
    /// <param name="expectedStatus">Giá trị mong đợi của dòng.</param>
    /// <returns>Kết quả và mã.</returns>
    public static (EBatchItemResult Result, string? Code) DecideBatchRow(bool roomActive, EHousekeepingStatus currentStatus, EHousekeepingStatus targetStatus, EHousekeepingStatus expectedStatus)
    {
        if (!roomActive)
            return (EBatchItemResult.Skipped, CodeRoomInactive);
        if (currentStatus == targetStatus)
            return (EBatchItemResult.Skipped, CodeNoChange);
        if (currentStatus != expectedStatus)
            return (EBatchItemResult.Error, CodeErrState);
        return (EBatchItemResult.Processed, null);
    }

    /// <summary>Hàm làm gì: loại thao tác của lô cho trạng thái đích (decisions #3). Tham số: đích. Trả về: chuỗi ≤ 50 ký tự. Tác dụng phụ: không.</summary>
    /// <param name="target">Trạng thái đích.</param>
    /// <returns>Loại thao tác.</returns>
    /// <remarks>[Rule] Mã hoá SỐ của enum («HousekeepingStatus.2») — đổi tên giá trị enum không làm hỏng lô đã lưu (review #30 minor).</remarks>
    public static string OperationTypeFor(EHousekeepingStatus target)
        => OperationTypePrefix + ((byte)target).ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// Hàm làm gì: đọc lại trạng thái đích từ loại thao tác của lô (decisions #3). Nhận hậu tố SỐ (bản hiện hành) hoặc ĐÚNG tên enum (lô cũ đã lưu theo tên) — không nhận chuỗi lạ / tổ hợp «A, B».
    /// Tham số: loại thao tác; đích đọc được. Trả về: có phải lô buồng phòng hợp lệ không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="operationType">Loại thao tác.</param>
    /// <param name="target">Trạng thái đích đọc được.</param>
    /// <returns>Đọc được hay không.</returns>
    public static bool TryParseTarget(string? operationType, out EHousekeepingStatus target)
    {
        target = default;
        if (operationType is null || !operationType.StartsWith(OperationTypePrefix, StringComparison.Ordinal))
            return false;
        var suffix = operationType[OperationTypePrefix.Length..];
        if (suffix.Length is > 0 and <= 3 && suffix.All(char.IsAsciiDigit))
        {
            target = (EHousekeepingStatus)byte.Parse(suffix, System.Globalization.CultureInfo.InvariantCulture);
            return Enum.IsDefined(target);
        }
        return Enum.GetNames<EHousekeepingStatus>().Contains(suffix, StringComparer.Ordinal) && Enum.TryParse(suffix, ignoreCase: false, out target);
    }

    /// <summary>Hàm làm gì: lô thuộc module Buồng phòng (bảng lô DÙNG CHUNG — lô của module khác bị bỏ qua / không lộ, review #30 mục 3). Tham số: loại thao tác. Trả về: có phải không. Tác dụng phụ: không.</summary>
    /// <param name="operationType">Loại thao tác của lô.</param>
    /// <returns>Là lô buồng phòng.</returns>
    public static bool IsHousekeepingOperation(string? operationType) => TryParseTarget(operationType, out _);

    /// <summary>
    /// Hàm làm gì: lô «Đang chạy» đã KẸT (yêu cầu chạy nó đã chết): nhịp gần nhất (<c>UpdatedDate</c>, trống ⇒ <c>CreatedDate</c>) cũ hơn 2 × (CF-31 + 5 giây) — mỗi dòng ghi nhịp và chờ khoá tối đa CF-31 + 5 giây
    /// nên lô còn sống không bao giờ quá hạn này [AI-PROPOSED hệ số 2; điều phối chốt Q2]. Tham số: trạng thái lô, nhịp gần nhất, giờ hiện tại, thời hạn khoá. Trả về: kẹt hay không. Tác dụng phụ: không.
    /// </summary>
    /// <param name="status">Trạng thái lô.</param>
    /// <param name="lastBeat">Nhịp gần nhất.</param>
    /// <param name="now">Giờ hiện tại.</param>
    /// <param name="lockTimeout">Thời hạn chờ khoá (CF-31 + 5 giây).</param>
    /// <returns>Kẹt hay không.</returns>
    public static bool IsStaleRunning(EBatchStatus status, DateTime lastBeat, DateTime now, TimeSpan lockTimeout)
        => status == EBatchStatus.Running && now - lastBeat > lockTimeout * 2;

    /// <summary>Hàm làm gì: mã chống lặp XÁC ĐỊNH của lô con thứ <paramref name="index"/> (1-based) của một ý định (R-05-03-20; decisions #5). Tham số: mã gốc, số thứ tự lô. Trả về: mã. Tác dụng phụ: không.</summary>
    /// <param name="rootRequestId">Mã ý định gốc.</param>
    /// <param name="index">Số thứ tự lô (từ 1).</param>
    /// <returns>Mã của lô con.</returns>
    public static string SubRequestId(string rootRequestId, int index) => index <= 1 ? rootRequestId : rootRequestId + "#" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// Hàm làm gì: trạng thái cuối của lô theo kết quả các dòng (SM-09): còn dòng «Chưa xử lý (ERR-DAY)» ⇒ Dừng do ERR-DAY; có dòng Lỗi ⇒ Hoàn tất có lỗi; còn lại ⇒ Hoàn tất.
    /// Tham số: các dòng. Trả về: trạng thái. Tác dụng phụ: không.
    /// </summary>
    /// <param name="items">Các dòng của lô.</param>
    /// <returns>Trạng thái cuối.</returns>
    public static EBatchStatus FinalStatus(IEnumerable<BatchOperationItem> items)
    {
        var list = items.ToList();
        if (list.Any(x => x.Result == EBatchItemResult.NotProcessed && x.ResultCode == CodeErrDay))
            return EBatchStatus.StoppedByDayError;
        return list.Any(x => x.Result == EBatchItemResult.Error) ? EBatchStatus.CompletedWithErrors : EBatchStatus.Completed;
    }

    /// <summary>Hàm làm gì: thời hạn chờ khoá hàng Room = CF-31 + 5 giây (R-05-03-10). Tham số: CF-31 (giây), trống ⇒ mặc định. Trả về: thời hạn. Tác dụng phụ: không.</summary>
    /// <param name="gateRunTimeoutSeconds">CF-31 của khách sạn.</param>
    /// <returns>Thời hạn chờ.</returns>
    public static TimeSpan LockTimeout(int? gateRunTimeoutSeconds) => TimeSpan.FromSeconds((gateRunTimeoutSeconds ?? HotelDefaults.GateRunTimeoutSeconds) + LockGraceSeconds);

    /// <summary>Hàm làm gì: dòng nhật ký đổi trạng thái «HousekeepingStatus: cũ → mới» (R-05-03-35 / 36). Tham số: tiền tố (hành động / nguồn), mã phòng, cũ, mới. Trả về: dòng. Tác dụng phụ: không.</summary>
    /// <param name="prefix">Tiền tố (vd <c>UpdateHousekeeping</c> hoặc nguồn sự kiện).</param>
    /// <param name="roomCode">Mã phòng.</param>
    /// <param name="oldStatus">Trạng thái cũ.</param>
    /// <param name="newStatus">Trạng thái mới.</param>
    /// <returns>Dòng nhật ký.</returns>
    public static string StatusLogLine(string prefix, string roomCode, EHousekeepingStatus oldStatus, EHousekeepingStatus newStatus)
        => $"{prefix}: phòng {roomCode}: Trạng thái buồng phòng: {oldStatus.ToDisplayName()} → {newStatus.ToDisplayName()}";

    /// <summary>Hàm làm gì: dòng nhật ký đổi ghi chú «HousekeepingNote: cũ → mới» (R-05-03-37 — cột thường, không ẩn). Tham số: tiền tố, mã phòng, cũ, mới. Trả về: dòng. Tác dụng phụ: không.</summary>
    /// <param name="prefix">Tiền tố.</param>
    /// <param name="roomCode">Mã phòng.</param>
    /// <param name="oldNote">Ghi chú cũ.</param>
    /// <param name="newNote">Ghi chú mới.</param>
    /// <returns>Dòng nhật ký.</returns>
    public static string NoteLogLine(string prefix, string roomCode, string? oldNote, string? newNote)
        => $"{prefix}: phòng {roomCode}: Ghi chú buồng phòng: {ChangeLogText.Quote(oldNote, NoteMaxLength)} → {ChangeLogText.Quote(newNote, NoteMaxLength)}";
}
