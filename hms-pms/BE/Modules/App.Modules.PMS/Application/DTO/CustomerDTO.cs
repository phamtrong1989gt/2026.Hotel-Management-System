using App.Modules.PMS.Domain;
using PTCore.Modules.Identity.Application.DTO;

namespace App.Modules.PMS.Application.DTO;

/// <summary>
/// Hồ sơ khách trả cho giao diện (danh sách, hộp thêm / sửa / chỉ đọc). Số giấy tờ hiện NGUYÊN VĂN, không che (R-03-03-20). Tên tra cứu và cờ trạng thái do dịch vụ gắn theo lô.
/// </summary>
public class CustomerDTO
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Khách sạn của hồ sơ.</summary>
    public int HotelId { get; set; }

    /// <summary>Tên khách sạn (cột «Khách sạn»).</summary>
    public string HotelName { get; set; } = string.Empty;

    /// <summary>Họ tên đang lưu.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Nhãn ở danh sách: họ tên, «ĐÃ ẨN DANH» hoặc «ĐÃ GỘP VÀO …» (R-03-03-35).</summary>
    public string ListName { get; set; } = string.Empty;

    /// <summary>Giới tính.</summary>
    public ESex Sex { get; set; }

    /// <summary>Quốc tịch.</summary>
    public int NationalityId { get; set; }

    /// <summary>Tên quốc tịch (kể cả quốc tịch đã ngừng dùng — R-03-03-8).</summary>
    public string NationalityName { get; set; } = string.Empty;

    /// <summary>Số giấy tờ đã chuẩn hoá. Bảng nhiều dòng (SearchPaged) trả dạng đã che (8 chấm + 4 ký tự cuối); <c>GetById</c> (quyền Detail, có nhật ký xem) trả đủ (R-03-03-20, A-237).</summary>
    public string? IdentificationCard { get; set; }

    /// <summary>Loại giấy tờ.</summary>
    public EIdentificationType? IdentificationType { get; set; }

    /// <summary>Điện thoại.</summary>
    public string? Phone { get; set; }

    /// <summary>Email.</summary>
    public string? Email { get; set; }

    /// <summary>Email đang lưu sai dạng — cảnh báo «Email cũ sai dạng, hãy sửa hoặc xoá» (R-03-03-15).</summary>
    public bool EmailInvalid { get; set; }

    /// <summary>Địa chỉ.</summary>
    public string? Address { get; set; }

    /// <summary>Ngày sinh.</summary>
    public DateTime? Birthday { get; set; }

    /// <summary>Hạng khách.</summary>
    public int? GuestClassId { get; set; }

    /// <summary>Tên hạng khách.</summary>
    public string GuestClassName { get; set; } = string.Empty;

    /// <summary>Nhân viên chăm sóc.</summary>
    public int? CareStaffId { get; set; }

    /// <summary>Tên hiển thị của nhân viên chăm sóc.</summary>
    public string CareStaffName { get; set; } = string.Empty;

    /// <summary>Ghi chú nội bộ (không công bố qua VW-09).</summary>
    public string? Note { get; set; }

    /// <summary>Đã ẩn danh hoá.</summary>
    public bool IsAnonymized { get; set; }

    /// <summary>Hồ sơ giữ khi đã bị gộp.</summary>
    public int? MergedIntoId { get; set; }

    /// <summary>true = khoá mọi thao tác ghi: hồ sơ ẩn danh / đã gộp, hoặc đang xem khách sạn khác (R-03-03-5/35).</summary>
    public bool IsReadOnly { get; set; }

    /// <summary>Đồng ý nhận email.</summary>
    public bool ConsentEmail { get; set; }

    /// <summary>Đồng ý nhận SMS.</summary>
    public bool ConsentSms { get; set; }

    /// <summary>Chỉ ở phản hồi Thêm: kênh CHƯA ghi được đồng ý sau khi đã thêm khách (R-03-03-29); rỗng = không lỗi.</summary>
    public List<ENotificationChannel> ConsentFailedChannels { get; set; } = [];

    /// <summary>Ngày tạo.</summary>
    public DateTime CreatedDate { get; set; }

    /// <summary>Người tạo.</summary>
    public int CreatedUser { get; set; }

    /// <summary>Người tạo (tên, ảnh).</summary>
    public MinApplicationUserDTO? CreatedUserObject { get; set; }

    /// <summary>Ngày sửa — mốc đồng thời của form sửa (giao diện gửi lại NGUYÊN VĂN).</summary>
    public DateTime? UpdatedDate { get; set; }

    /// <summary>Người sửa.</summary>
    public int? UpdatedUser { get; set; }

    /// <summary>Người sửa (tên, ảnh).</summary>
    public MinApplicationUserDTO? UpdatedUserObject { get; set; }
}
