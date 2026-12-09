using System.ComponentModel.DataAnnotations;

namespace App.Modules.PMS.Application.Command;

/// <summary>
/// Lệnh SỬA GIÁ THEO ĐÊM của nhiều phòng-đơn trong MỘT đơn (POST PreviewRoomPrices / EditRoomPrices; quyền <c>EditRoomPrice</c> = M06-F04-EDIT_ROOM_PRICE, nhạy cảm;
/// F-06-04 R-06-04-17 ĐỔI 2026-12-03 theo dev — UI-06-01-14). CÙNG thân cho Xem trước (bỏ qua <see cref="RequestId"/> / <see cref="Reason"/>) và Lưu.
/// Mỗi đêm: <c>price</c> có giá trị ⇒ giá nhập tay (luôn đã gồm thuế phí — IsNET, IsManual); <c>price</c> null ⇒ «tra lại bảng giá» (VW-08 theo nhóm nguồn khách hiện tại của đơn, IsManual = false).
/// </summary>
public class EditRoomPricesCommand
{
    /// <summary>Đơn (mọi phòng-đơn trong <see cref="Items"/> PHẢI thuộc đơn này).</summary>
    public int ReservationId { get; set; }

    /// <summary>Các phòng-đơn và đêm đổi giá (1..<c>ReservationPriceGridRules.MaxRooms</c> phòng-đơn, tổng ≤ <c>ReservationPriceGridRules.MaxCells</c> đêm).</summary>
    public List<EditRoomPricesItem> Items { get; set; } = [];

    /// <summary>Lý do đổi giá — MỘT lý do cho cả lần lưu (bắt buộc khi Lưu, ≤ 500; Xem trước bỏ qua).</summary>
    public string? Reason { get; set; }

    /// <summary>Ngày hệ thống lúc mở chế độ Sửa giá (<c>yyyy-MM-dd</c>; lệch ⇒ <c>ERR-DAY</c>; bắt buộc khi Lưu).</summary>
    public string? ExpectedDate { get; set; }

    /// <summary>Mã chống gửi trùng của ý định (DC-08; bắt buộc khi Lưu, Xem trước bỏ qua): sinh khi mở hộp «Lưu giá theo đêm», giữ khi bấm lại.</summary>
    [MaxLength(64, ErrorMessage = "Mã yêu cầu tối đa 64 ký tự")]
    public string? RequestId { get; set; }
}
