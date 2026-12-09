using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh thêm phòng (POST Create). Tập trường = cột nghiệp vụ của <c>Room</c>, bỏ khoá chính, <c>HotelId</c> (máy chủ gán từ vai trò — R-02-05-1, A-83), ba cột buồng phòng (MOD-05 sở hữu — R-02-05-7: luôn <c>Dirty</c> khi tạo) và 4 cột kiểm toán (máy chủ điền — R-02-05-44).
/// <para>[Rule] Mã được BỎ KHOẢNG TRẮNG ĐẦU / CUỐI ngay khi gán (R-02-05-2). Ba khoá ngoại và <see cref="Order"/> khai kiểu <c>int?</c> + <c>[Required]</c> (không âm thầm 0 khi client bỏ trường — decisions Floor #17). Thứ tự điền sẵn qua <c>GetNextOrder</c> (R-02-05-8).</para>
/// <para>[Rule] KHÔNG nhận <c>Status</c> từ client: phòng mới LUÔN Sử dụng (R-02-05-7; decisions #29 chốt 2026-12-02) — JSON có <c>status</c> thì bị bỏ qua; phòng Ngừng sử dụng chỉ có qua Sửa / hàng loạt.</para>
/// </summary>
public class CreateRoomCommand
{
    private string _code = string.Empty;

    /// <summary>Khu vực — BẮT BUỘC, loại <c>Hotel</c>, đang Sử dụng, cùng khách sạn (R-02-05-5).</summary>
    [Required(ErrorMessage = "Khu vực không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Khu vực không hợp lệ")]
    public int? ZoneId { get; set; }

    /// <summary>Tầng — BẮT BUỘC, thuộc <see cref="ZoneId"/>, đang Sử dụng (R-02-05-5).</summary>
    [Required(ErrorMessage = "Tầng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Tầng không hợp lệ")]
    public int? FloorId { get; set; }

    /// <summary>Loại phòng — BẮT BUỘC, cùng khách sạn, đang Sử dụng (R-02-05-5).</summary>
    [Required(ErrorMessage = "Loại phòng không được để trống")]
    [Range(1, int.MaxValue, ErrorMessage = "Loại phòng không hợp lệ")]
    public int? RoomTypeId { get; set; }

    /// <summary>Số phòng — bắt buộc, ≤ 50 (sau khi cắt khoảng trắng); duy nhất THEO KHÁCH SẠN, không phân biệt hoa thường, kể cả phòng Ngừng sử dụng (R-02-05-2/3/4).</summary>
    [Required(ErrorMessage = "Mã không được để trống")]
    [MaxLength(50, ErrorMessage = "Mã tối đa 50 ký tự")]
    public string Code
    {
        get => _code;
        set => _code = value?.Trim() ?? string.Empty;
    }

    /// <summary>Thứ tự — BẮT BUỘC, số nguyên 0..9999, không bắt buộc duy nhất (R-02-05-8).</summary>
    [Required(ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999")]
    [Range(0, 9999, ErrorMessage = "Thứ tự phải là số nguyên từ 0 đến 9999")]
    public int? Order { get; set; }
}
