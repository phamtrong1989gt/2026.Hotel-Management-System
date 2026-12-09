namespace App.Modules.PMS.Application;

/// <summary>Bộ mã «mục còn thiếu» của bộ chuyển đổi định dạng mặc định (R-07-01-13) và nhãn hiển thị (R-07-01-41) — module #37. Các mã ngăn bằng dấu chấm phẩy trong <c>StayDeclaration.MissingCodes</c>.</summary>
public static class StayDeclarationMissingCodes
{
    /// <summary>Phòng-đơn chưa có khách (R-07-01-8).</summary>
    public const string NoGuest = "THIEU_KHACH";

    /// <summary>Thiếu số giấy tờ.</summary>
    public const string NoIdNumber = "THIEU_GIAY_TO";

    /// <summary>Có số mà thiếu loại giấy tờ.</summary>
    public const string NoIdType = "THIEU_LOAI_GIAY_TO";

    /// <summary>Không có giờ đến.</summary>
    public const string NoArrival = "THIEU_NGAY_DEN";

    /// <summary>Không tra được quốc tịch.</summary>
    public const string NationalityUnresolved = "QUOC_TICH_KHONG_TRA_DUOC";

    /// <summary>
    /// Hàm làm gì: tách chuỗi mã đã lưu thành danh sách mã. Tham số: <paramref name="codes"/> — chuỗi «A;B». Trả về: các mã (rỗng khi trống). Tác dụng phụ: không.
    /// </summary>
    /// <param name="codes">Chuỗi mã.</param>
    /// <returns>Danh sách mã.</returns>
    public static List<string> Split(string? codes)
        => string.IsNullOrWhiteSpace(codes) ? [] : codes.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    /// <summary>
    /// Hàm làm gì: nhãn tiếng Việt của một mã (R-07-01-41). Tham số: <paramref name="code"/> — mã. Trả về: nhãn (mã lạ ⇒ chính mã). Tác dụng phụ: không.
    /// </summary>
    /// <param name="code">Mã thiếu.</param>
    /// <returns>Nhãn.</returns>
    public static string Label(string code) => code switch
    {
        NoGuest => "Chưa có khách",
        NoIdNumber => "Thiếu giấy tờ",
        NoIdType => "Thiếu loại giấy tờ",
        NoArrival => "Thiếu ngày đến",
        NationalityUnresolved => "Không tra được quốc tịch",
        _ => code,
    };
}
