namespace App.Modules.PMS.Domain;

/// <summary>
/// Danh mục CỐ ĐỊNH bảy mã cấu hình của <see cref="HotelServiceBinding"/> (EBindingCode — R-02-12-2, BR-M02-078/090): mã mới CHỈ thêm ở cuối, không đổi tên, không bỏ mã cũ. Thứ tự trong <see cref="All"/> là thứ tự dòng của bảng (R-02-12-19).
/// <c>DEPOSIT</c> (thêm CUỐI 2026-12-03 theo dev — F-02-12 R-02-12-20) có luật dịch vụ hợp lệ RIÊNG (<see cref="IsPaymentCode"/>); sáu mã cũ giữ nguyên luật R-02-12-4.
/// Giá trị chữ lưu thẳng ở cột <c>BindingCode varchar(20)</c> (CHECK của DDL); không dùng enum số vì DDL lưu chữ.
/// </summary>
public static class HotelServiceBindingCodes
{
    /// <summary>Tiền phòng theo ngày — mã DUY NHẤT bắt buộc ở kiểm tra sẵn sàng (R-02-12-11).</summary>
    public const string RoomDay = "ROOM_DAY";

    /// <summary>Tiền phòng theo giờ.</summary>
    public const string RoomHour = "ROOM_HOUR";

    /// <summary>Phụ phí đến sớm.</summary>
    public const string EarlyArrival = "EAL_IN";

    /// <summary>Phụ phí về muộn.</summary>
    public const string LateDeparture = "EAL_OUT";

    /// <summary>Phí huỷ phòng — dịch vụ gán phải <c>IsNET</c> (R-02-12-7).</summary>
    public const string CancelFee = "CANCEL_FEE";

    /// <summary>Đền bù cho khách — dịch vụ gán phải <c>IsNET</c> (R-02-12-7).</summary>
    public const string Compensation = "COMPENSATION";

    /// <summary>Đặt cọc — dịch vụ chọn SẴN ở ô «Phương thức cọc» của form Tạo đơn (F-06-02 R-06-02-36). Dịch vụ gán phải thuộc loại Payment + PaymentKind Deposit, đang Sử dụng (R-02-12-20); KHÔNG ghi vào <c>Transaction.BindingCode</c>.</summary>
    public const string Deposit = "DEPOSIT";

    /// <summary>Bảy mã theo thứ tự dòng cố định của bảng (mã mới thêm CUỐI — CR-02).</summary>
    public static readonly IReadOnlyList<string> All = [RoomDay, RoomHour, EarlyArrival, LateDeparture, CancelFee, Compensation, Deposit];

    /// <summary>
    /// Hàm làm gì: kiểm mã có thuộc bảy mã cố định không (so khớp CHÍNH XÁC, phân biệt hoa thường — mã là hằng).
    /// Tham số: <paramref name="code"/> — mã cần kiểm. Trả về: true khi hợp lệ. Tác dụng phụ: không.
    /// </summary>
    /// <param name="code">Mã cấu hình.</param>
    /// <returns>true nếu thuộc danh mục.</returns>
    public static bool IsValid(string? code) => code != null && All.Contains(code);

    /// <summary>
    /// Hàm làm gì: cho biết mã có đòi dịch vụ gán phải <c>IsNET</c> (CANCEL_FEE, COMPENSATION — R-02-12-7).
    /// Tham số: <paramref name="code"/> — mã cấu hình. Trả về: true khi đòi IsNET. Tác dụng phụ: không.
    /// </summary>
    /// <param name="code">Mã cấu hình.</param>
    /// <returns>true nếu mã đòi IsNET.</returns>
    public static bool RequiresNet(string? code) => code is CancelFee or Compensation;

    /// <summary>
    /// Hàm làm gì: cho biết mã dùng luật dịch vụ hợp lệ của dịch vụ THANH TOÁN (loại <c>Nature</c> Payment + <c>PaymentKind</c> Deposit, đang Sử dụng — R-02-12-20) thay cho luật Revenue + RequireRoom của sáu mã cũ (R-02-12-4).
    /// Tham số: <paramref name="code"/> — mã cấu hình. Trả về: true với <c>DEPOSIT</c>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="code">Mã cấu hình.</param>
    /// <returns>true nếu mã dùng luật dịch vụ đặt cọc.</returns>
    public static bool IsPaymentCode(string? code) => code is Deposit;
}
