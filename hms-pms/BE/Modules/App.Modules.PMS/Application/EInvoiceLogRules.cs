namespace App.Modules.PMS.Application;

/// <summary>Hằng số và câu chữ của tra cứu hoá đơn (F-09-06 «Ngoại lệ & mã lỗi»; câu [AI đề xuất] của tệp chức năng giữ nguyên văn).</summary>
public static class EInvoiceLogRules
{
    /// <summary>Cỡ trang mặc định (DC-14).</summary>
    public const int DefaultPageSize = 20;

    /// <summary>Cỡ trang tối đa (10 / 20 / 50 — DC-14).</summary>
    public const int MaxPageSize = 50;

    /// <summary>Số ký tự tối đa của mỗi phần payload trả về (R-09-06-24).</summary>
    public const int PayloadMaxChars = 20000;

    /// <summary>Thời hạn lưu khi khách sạn chưa có dòng <c>EInvoiceSetting</c> (R-09-06-9).</summary>
    public const int DefaultRetentionYears = 10;

    /// <summary>Tính chất giao dịch doanh thu (<c>Transaction.Nature</c> 0 — R-09-06-28).</summary>
    public const byte NatureRevenue = 0;

    /// <summary>Hành động ghi nhật ký lõi khi xem payload (R-09-06-25).</summary>
    public const string LogActionViewPayload = "ViewProviderPayload";

    /// <summary>Mã: không tìm thấy / khách sạn khác.</summary>
    public const string CodeNotFound = "NOT_FOUND";

    /// <summary>Mã: khoảng ngày sai.</summary>
    public const string CodeDateRange = "DATE_RANGE_INVALID";

    /// <summary>Mã: thiếu mã tra cứu ở M5.</summary>
    public const string CodeRequired = "REQUIRED";

    /// <summary>Mã: dòng log không có payload.</summary>
    public const string CodeNoPayload = "NO_PAYLOAD";

    /// <summary>Câu NOT_FOUND (không lộ dữ liệu khách sạn khác — R-09-06-1).</summary>
    public const string MsgNotFound = "Dữ liệu không tồn tại";

    /// <summary>Câu DATE_RANGE_INVALID.</summary>
    public const string MsgDateRange = "Từ ngày không được lớn hơn Đến ngày.";

    /// <summary>Câu REQUIRED của M5.</summary>
    public const string MsgLockRequired = "Nhập mã đặt phòng hoặc mã giao dịch";

    /// <summary>Câu M5 không thấy bill.</summary>
    public const string MsgLockNotFound = "Không tìm thấy bill nào";

    /// <summary>Câu M5 giao dịch đã huỷ (trang 100).</summary>
    public const string MsgTransactionCancelled = "Giao dịch đã huỷ, không thuộc bill nào";

    /// <summary>Câu NO_PAYLOAD.</summary>
    public const string MsgNoPayload = "Dòng nhật ký này không có nội dung gửi và nhận";

    /// <summary>Nhãn hoá đơn Adjusted (R-09-06-20).</summary>
    public const string MsgTechnicalSupport = "Cần hỗ trợ kỹ thuật: hoá đơn đã được điều chỉnh không thay thế hay huỷ được trong phần mềm.";

    /// <summary>Cảnh báo FAST thiếu mã tra cứu (R-09-06-18).</summary>
    public const string MsgFastLookupMissing = "Nhà cung cấp FAST không trả mã tra cứu của hoá đơn, không xem được file trong phần mềm, hãy xem trên cổng nhà cung cấp";

    /// <summary>Mã bước lịch sử: lập nháp (R-09-06-15; FE dịch).</summary>
    public const string StepCreated = "Created";

    /// <summary>Mã bước lịch sử: ký.</summary>
    public const string StepSigned = "Signed";

    /// <summary>Mã bước lịch sử: phát hành.</summary>
    public const string StepIssued = "Issued";

    /// <summary>Mã bước lịch sử: huỷ.</summary>
    public const string StepCancelled = "Cancelled";

    /// <summary>Tên người: mã 0 = Hệ thống (A-59, R-09-06-12).</summary>
    public const string SystemUser = "Hệ thống";

    /// <summary>Hàm làm gì: cắt chuỗi ở <see cref="PayloadMaxChars"/> ký tự đầu. Tham số: chuỗi. Trả về: (chuỗi đã cắt, có cắt không). Tác dụng phụ: không.</summary>
    /// <param name="value">Nội dung.</param>
    /// <returns>Nội dung đã cắt và cờ cắt.</returns>
    public static (string? Text, bool Truncated) Truncate(string? value)
        => value is { Length: > PayloadMaxChars } ? (value[..PayloadMaxChars], true) : (value, false);
}
