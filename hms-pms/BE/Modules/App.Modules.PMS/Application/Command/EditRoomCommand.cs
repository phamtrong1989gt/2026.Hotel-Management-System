using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh sửa phòng (PUT Edit). Khu vực · Tầng · Loại phòng ĐỔI ĐƯỢC khi sửa (R-02-05-5/9 — KHÁC <c>Floor.ZoneId</c> bất biến); đổi Khu vực ⇒ Tầng phải chọn lại (tầng gửi lên phải thuộc khu vực mới). <c>HotelId</c> và ba cột buồng phòng KHÔNG có trong lệnh (R-02-05-1/7).
/// <para>[Rule] Cờ / khoá ngoại khai kiểu «chưa chọn» (<c>int?</c> / <c>bool?</c> + <c>[Required]</c>) — client bỏ trường bị TỪ CHỐI đúng trường, không lặng lẽ tắt cờ / đổi khoá (lessons #13). <see cref="ConfirmWarnings"/> là cờ xác nhận cảnh báo mềm của GATE-08 (R-02-05-11): thiếu / <c>false</c> ⇒ có cảnh báo thì KHÔNG ghi.</para>
/// </summary>
public class EditRoomCommand
{
    private string _code = string.Empty;

    /// <summary>Id phòng cần sửa.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Id phòng không hợp lệ")]
    public int Id { get; set; }

    /// <summary>Khu vực — bắt buộc.</summary>
    [Required(ErrorMessage = "Khu vực không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Khu vực không hợp lệ")]
    public int? ZoneId { get; set; }

    /// <summary>Tầng — bắt buộc, thuộc <see cref="ZoneId"/>.</summary>
    [Required(ErrorMessage = "Tầng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Tầng không hợp lệ")]
    public int? FloorId { get; set; }

    /// <summary>Loại phòng — bắt buộc.</summary>
    [Required(ErrorMessage = "Loại phòng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Loại phòng không hợp lệ")]
    public int? RoomTypeId { get; set; }

    /// <summary>Số phòng — bắt buộc, ≤ 50; KHÔNG đổi được sau khi tạo — khác mã đang lưu ⇒ CODE_IMMUTABLE (R-02-05-13, dev 2026-12-09).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Thứ tự — bắt buộc, 0..9999.</summary>
    [Required(ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999")]
    [Range(0, 9999, ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999")]
    public int? Order { get; set; }

    /// <summary>Trạng thái — bắt buộc (lessons #13: không mặc định lặng lẽ).</summary>
    [Required(ErrorMessage = "Trạng thái không được để trống")]
    public bool? Status { get; set; }

    /// <summary>Người dùng đã xác nhận cảnh báo mềm của GATE-08 (đơn Booked giữ phòng…) — R-02-05-11; <c>null</c> / <c>false</c> = chưa xác nhận.</summary>
    public bool? ConfirmWarnings { get; set; }

    /// <summary>
    /// Mốc của phòng lúc người dùng mở hộp Sửa (<c>UpdatedDate</c>, chưa sửa lần nào thì <c>CreatedDate</c>) — lệch lúc lưu ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…» (<c>Field = ExpectedUpdatedDate</c>), KHÔNG ghi (A-140 C2 áp cho Room, review 2026-12-02).
    /// Giao diện gửi lại NGUYÊN chuỗi nhận từ máy chủ; <c>DateTime?</c> + <c>[Required]</c>: thiếu ⇒ từ chối (lessons #13, không mặc định).
    /// </summary>
    [Required(ErrorMessage = CatalogEditStamp.ExpectedRequiredMessage)]
    public DateTime? ExpectedUpdatedDate { get; set; }
}
