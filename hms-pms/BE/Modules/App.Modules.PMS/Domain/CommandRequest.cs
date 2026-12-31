using System.ComponentModel.DataAnnotations;
using App.Modules.PMS.Domain.HotelScope;
using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Khoá chống gửi trùng của lệnh ghi (DC-08, INV-19; MOD-02 · F-02-06 R-02-06-10 / 11) — bảng NỀN TẢNG của ứng dụng (<c>_architecture/sql-table/CommandRequest.sql</c>), không thuộc một module nghiệp vụ; tạo ở module #12 RoomBlock khi lệnh khoá / gia hạn cần.
/// Entity THEO KHÁCH SẠN (<see cref="HotelId"/>): cài <see cref="IHotelScoped"/>, repository kế thừa <c>HotelScopedRepository</c>; khoá chính TỔ HỢP (<see cref="HotelId"/>, <see cref="RequestId"/>) — KHÔNG cột <c>Id</c> (cùng khuôn <c>HotelServiceBinding</c>). Không khoá ngoại vật lý (A-60).
/// </summary>
/// <remarks>[Rule] CHỈ lưu kết quả Thành công (<see cref="ResultOk"/>) và <see cref="ResultErrState"/>; <c>ERR-BUSY</c>, <c>ERR-DAY</c> và mọi từ chối khác KHÔNG lưu để gửi lại cùng <see cref="RequestId"/> vẫn chạy được (R-02-06-11).</remarks>
public class CommandRequest : IAggregateRoot, IHotelScoped
{
    /// <summary>Kết quả Thành công (<see cref="ResultCode"/>).</summary>
    public const string ResultOk = "OK";

    /// <summary>Kết quả «xung đột trạng thái» (<see cref="ResultCode"/>).</summary>
    public const string ResultErrState = "ERR-STATE";

    /// <summary>Khách sạn (A-10) — thành phần thứ nhất của khoá chính; do repository có phạm vi đóng dấu từ ngữ cảnh (A-83).</summary>
    public int HotelId { get; set; }

    /// <summary>Mã ý định thao tác do giao diện sinh theo quy tắc của từng lệnh (≤ 64 ký tự, <c>varchar</c>) — thành phần thứ hai của khoá chính.</summary>
    [MaxLength(64)]
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Kết quả đã lưu: <see cref="ResultOk"/> hoặc <see cref="ResultErrState"/> (<c>CK_CommandRequest_ResultCode</c>).</summary>
    [MaxLength(20)]
    public string ResultCode { get; set; } = string.Empty;

    /// <summary>Mã nguyên nhân của <see cref="ResultErrState"/> (vd <c>OPEN_EXISTS</c>); trống khi Thành công.</summary>
    [MaxLength(50)]
    public string? ReasonCode { get; set; }

    /// <summary>Kết quả cũ trả lại khi gửi lại cùng <see cref="RequestId"/> (JSON của DTO kết quả, hoặc câu lỗi của <see cref="ResultErrState"/>).</summary>
    public string? ResultJson { get; set; }

    /// <summary>Cờ đã dùng (miễn kiểm lại ở luồng khác); lệnh khoá phòng luôn ghi <c>false</c>.</summary>
    public bool IsUsed { get; set; }

    /// <summary>Thời điểm ghi.</summary>
    public DateTime CreatedDate { get; set; }
}
