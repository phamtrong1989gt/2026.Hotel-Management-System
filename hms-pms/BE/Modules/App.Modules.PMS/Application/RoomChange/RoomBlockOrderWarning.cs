namespace App.Modules.PMS.Application.RoomChange;

/// <summary>
/// MỘT đơn đặt phòng mà GATE-08 báo trùng với khoá phòng mới (R-02-06-13): mã đặt phòng và khoảng ngày trùng — dòng của hộp cảnh báo M5. Bên đăng ký (MOD-06 #28) cung cấp.
/// </summary>
/// <param name="ReservationCode">Mã đặt phòng.</param>
/// <param name="FromDate">Ngày đầu của khoảng trùng.</param>
/// <param name="ToDate">Ngày cuối của khoảng trùng.</param>
/// <param name="Message">Câu cảnh báo RIÊNG của dòng này (vd «Phòng R101 có đơn BK1 từ … đến … trùng với thời gian khoá», «… dự kiến trả ngày …»); trống ⇒ dùng câu chung của <see cref="RoomBlockGateItem.Message"/>.</param>
/// <param name="IsDeparting">Đơn của khách ĐANG Ở, trả phòng trước khi khoá bắt đầu (hoặc quá hạn trả) ⇒ KHÔNG trùng thời gian khoá, chỉ nhắc ngày trả; <c>false</c> = đơn đặt trước trùng thời gian khoá, cần xếp lại phòng.</param>
public sealed record RoomBlockOrderWarning(string ReservationCode, DateTime FromDate, DateTime ToDate, string? Message = null, bool IsDeparting = false);
