namespace App.Modules.PMS.Application;

/// <summary>
/// Cấu hình kho tệp tạm nhập khách (mục <c>Reservation:GuestImportFiles</c>; khuôn <see cref="DeclarationFileStoreOptions"/> — A-130 mục 2: thư mục cấu hình được, mặc định NGOÀI /tmp).
/// RÀNG BUỘC TRIỂN KHAI (review R3, A-146): kho là thư mục trên đĩa — chạy MỘT máy BE, HOẶC đặt <see cref="Root"/> là thư mục DÙNG CHUNG mà mọi máy BE cùng đọc / ghi
/// (tải lên ở máy A, Xem trước / Áp dụng / Thử lại ở máy B phải thấy cùng tệp; không thì nhận «File nhập đã hết hạn lưu»). Không đổi kiến trúc kho (decisions Reservation, dòng A-146).
/// </summary>
public sealed class ReservationGuestImportFileOptions
{
    /// <summary>Tên mục cấu hình.</summary>
    public const string Section = "Reservation:GuestImportFiles";

    /// <summary>Trần mặc định số tệp còn hạn mỗi khách sạn [AI-PROPOSED: 200 × ≤ 2 MB ≈ 400 MB].</summary>
    public const int DefaultMaxFilesPerHotel = 200;

    /// <summary>Thư mục gốc (trống = <see cref="DefaultRoot"/>). Nhiều máy BE ⇒ thư mục dùng chung.</summary>
    public string? Root { get; set; }

    /// <summary>Chu kỳ dọn tệp hết hạn (phút, ≥ 1).</summary>
    public int SweepMinutes { get; set; } = 10;

    /// <summary>Trần số tệp còn hạn mỗi khách sạn (≥ 1); đủ trần ⇒ tải lên bị từ chối KHO_TEP_DAY.</summary>
    public int MaxFilesPerHotel { get; set; } = DefaultMaxFilesPerHotel;

    /// <summary>Thư mục mặc định: LocalApplicationData/pms/guest-import-files (không có thì App_Data dưới thư mục chạy).</summary>
    /// <returns>Đường dẫn.</returns>
    public static string DefaultRoot()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return string.IsNullOrWhiteSpace(local)
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "guest-import-files")
            : Path.Combine(local, "pms", "guest-import-files");
    }
}
