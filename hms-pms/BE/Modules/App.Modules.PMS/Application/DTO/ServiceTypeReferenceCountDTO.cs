namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Số tham chiếu tới một loại dịch vụ theo TỪNG bảng (GET CountReferences) — cho khoá ba thuộc tính khi mở hộp Sửa (R-02-09-12), hộp xác nhận xoá (M3 — R-02-09-19) và cảnh báo / chặn ngừng sử dụng (M4 — R-02-09-16/17) (DC-12).
/// Hiện có MỘT bảng: <c>Service</c> (<c>ServiceTypeId</c>, kể cả dịch vụ đã Ngừng sử dụng); thêm bảng tham chiếu khác về sau (vd <c>Transaction</c> của MOD-08) không đổi giao diện. Danh sách tham chiếu logic chưa chốt nơi giữ [NEEDS CONFIRMATION: QP-5].
/// </summary>
public class ServiceTypeReferenceCountDTO
{
    /// <summary>Tên bảng đang tham chiếu (<c>Service</c>).</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Số bản ghi của bảng đó đang trỏ tới loại dịch vụ (mọi dịch vụ, kể cả đã Ngừng sử dụng) — FE cộng các dòng ra tổng N.</summary>
    public int Count { get; set; }

    /// <summary>Số bản ghi ĐANG Sử dụng (<c>Status</c> = true) trong <see cref="Count"/> — nuôi luật chặn Ngừng sử dụng (R-02-09-16) và nhãn «còn N dịch vụ đang Sử dụng» [AI-PROPOSED].</summary>
    public int ActiveCount { get; set; }
}
