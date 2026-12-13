namespace App.Modules.PMS.Application;

/// <summary>
/// Câu thông báo máy chủ của giá theo ngày — nguyên văn bảng «Ngoại lệ &amp; mã lỗi» của F-04-01; câu nguồn không có chữ ghi [AI-PROPOSED] (PRD §6).
/// </summary>
public static class DayPriceMessages
{
    /// <summary>SEARCH_INCOMPLETE — thiếu loại phòng.</summary>
    public const string NoRoomType = "Bạn chưa chọn loại phòng nào";

    /// <summary>SEARCH_INCOMPLETE — thiếu nhóm nguồn khách.</summary>
    public const string NoPartnerGroup = "Bạn chưa chọn nhóm đối tác";

    /// <summary>SEARCH_INCOMPLETE — thiếu khoảng ngày.</summary>
    public const string NoDateRange = "Bạn chưa chọn khoảng ngày";

    /// <summary>DATE_RANGE_INVALID.</summary>
    public const string DateRangeInvalid = "Ngày bắt đầu không thể lớn hơn ngày kết thúc";

    /// <summary>RANGE_TOO_LARGE (R-04-01-15).</summary>
    public const string RangeTooLarge = "Khoảng ngày tối đa 92 ngày";

    /// <summary>RANGE_TOO_LARGE_720 (R-04-01-43).</summary>
    public const string LookupRangeTooLarge = "Khoảng ngày tối đa 720 ngày";

    /// <summary>PRICE_INVALID (R-04-01-8).</summary>
    public const string PriceInvalid = "Giá phải là số nguyên đồng từ 0 đến 9,999,999,999,999";

    /// <summary>NO_CHANGE (R-04-01-23, 36).</summary>
    public const string NoChange = "Không có dữ liệu thay đổi, không cần cập nhật";

    /// <summary>PRICE_CHANGED (R-04-01-25).</summary>
    public const string PriceChanged = "Giá của một số ô đã đổi sau lúc tìm kiếm, hãy tìm kiếm lại";

    /// <summary>CONTEXT_MISMATCH (R-04-01-19) [AI-PROPOSED câu chữ].</summary>
    public const string ContextMismatch = "Dữ liệu gửi lên không khớp lần tìm kiếm gần nhất, hãy tìm kiếm lại";

    /// <summary>REF_INVALID (R-04-01-2) [AI-PROPOSED câu chữ].</summary>
    public const string ReferenceInvalid = "Loại phòng hoặc nhóm đối tác không tồn tại";

    /// <summary>ROOM_TYPE_INACTIVE của Áp dụng / Xoá giá (R-04-01-51) [AI-PROPOSED câu chữ] — {0} = mã các loại phòng đã ngừng, ngăn bằng dấu phẩy.</summary>
    public const string RoomTypeStoppedGridFormat = "Loại phòng {0} đã ngừng sử dụng nên không thực hiện được, chưa có giá nào thay đổi. Hãy chọn lại loại phòng rồi tìm kiếm lại";

    /// <summary>ROOM_TYPE_INACTIVE của Xem trước / Áp dụng sao chép (R-04-01-51) [AI-PROPOSED câu chữ] — {0} như trên.</summary>
    public const string RoomTypeStoppedCopyFormat = "Loại phòng {0} đã ngừng sử dụng nên không thực hiện được, chưa có giá nào thay đổi. Hãy chọn lại loại phòng rồi xem trước lại";

    /// <summary>NO_WEEKDAY (R-04-01-27).</summary>
    public const string NoWeekday = "Bạn chưa chọn thứ trong tuần";

    /// <summary>NOTHING_TO_DELETE (R-04-01-27).</summary>
    public const string NothingToDelete = "Không có ô giá nào để xoá";

    /// <summary>IN_USE (R-04-01-28) — {0} = tổng số bản ghi, {1} = «bảng: số» ngăn bằng dấu phẩy.</summary>
    public const string InUseFormat = "Không thể xoá vì còn {0} bản ghi tham chiếu ({1})";

    /// <summary>COPY_INCOMPLETE — thiếu nhóm nguồn.</summary>
    public const string CopyNoSourceGroup = "Bạn chưa chọn nhóm đối tác để chép từ";

    /// <summary>COPY_INCOMPLETE — thiếu nhóm đích.</summary>
    public const string CopyNoTargetGroup = "Bạn chưa chọn nhóm đối tác để chép đến";

    /// <summary>COPY_INCOMPLETE — thiếu khoảng ngày nguồn.</summary>
    public const string CopyNoSourceRange = "Bạn chưa chọn khoảng ngày nguồn";

    /// <summary>COPY_INCOMPLETE — thiếu ngày đầu khoảng đích.</summary>
    public const string CopyNoTargetFrom = "Bạn chưa chọn ngày bắt đầu khoảng đích";

    /// <summary>COPY_INCOMPLETE — thiếu giá trị điều chỉnh.</summary>
    public const string CopyNoAdjustValue = "Bạn chưa nhập giá trị điều chỉnh";

    /// <summary>COPY_DATES_DIFFER (R-04-01-30) — khoảng đích không trùng khoảng nguồn [AI-PROPOSED].</summary>
    public const string CopyDatesMustMatch = "Khoảng ngày đích phải trùng khoảng ngày nguồn";

    /// <summary>COPY_SAME_TARGET (R-04-01-30).</summary>
    public const string CopySameTarget = "Nguồn và đích trùng nhau";

    /// <summary>ADJUST_INVALID — phần trăm.</summary>
    public const string AdjustPercentInvalid = "Phần trăm điều chỉnh từ 0 đến 1000, tối đa hai chữ số thập phân";

    /// <summary>ADJUST_INVALID — số tiền.</summary>
    public const string AdjustAmountInvalid = "Số tiền điều chỉnh phải là số nguyên đồng từ 0 đến 9,999,999,999,999";

    /// <summary>Lựa chọn điều chỉnh thiếu / ngoài miền [AI-PROPOSED].</summary>
    public const string AdjustChoiceInvalid = "Lựa chọn điều chỉnh không hợp lệ";

    /// <summary>Nhóm của lệnh sao chép đã Ngừng sử dụng (R-04-01-30) [AI-PROPOSED câu chữ].</summary>
    public const string CopyGroupInactive = "Nhóm đối tác đã ngừng sử dụng";

    /// <summary>Còn ô lỗi khi Áp dụng sao chép (R-04-01-32) [AI-PROPOSED câu chữ] — {0} = số ô lỗi.</summary>
    public const string CopyHasErrorsFormat = "Còn {0} ô lỗi, hãy sửa giá trị điều chỉnh";

    /// <summary>PREVIEW_STALE (R-04-01-37).</summary>
    public const string PreviewStale = "Dữ liệu giá đã thay đổi sau lúc xem trước, hãy xem trước lại";
}
