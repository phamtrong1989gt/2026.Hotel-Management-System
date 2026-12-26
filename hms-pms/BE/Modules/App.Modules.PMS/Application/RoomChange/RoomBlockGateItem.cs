namespace App.Modules.PMS.Application.RoomChange;

/// <summary>
/// Kết quả GATE-08 của MỘT phòng cho lệnh khoá (R-02-06-13): <see cref="ERoomGateVerdict.Valid"/> / <see cref="ERoomGateVerdict.Warning"/> (kèm <paramref name="Orders"/> — đơn Booked trùng khoảng ngày khoá, hoặc phòng-đơn Checkin có khoá bắt đầu từ ngày trả —
/// và <paramref name="Notes"/> — ghi chú thiếu tồn theo loại phòng) / <see cref="ERoomGateVerdict.Blocked"/> (kèm thông điệp của bên đăng ký nguyên văn).
/// </summary>
/// <param name="RoomId">Phòng.</param>
/// <param name="Verdict">Mức: Hợp lệ / Cảnh báo / Chặn.</param>
/// <param name="Message">Thông điệp của bên đăng ký (Chặn: lý do chặn; Cảnh báo: câu nêu thêm, vd ngày khách trả); có thể trống.</param>
/// <param name="Orders">Các đơn trùng của mức Cảnh báo (rỗng khi không có).</param>
/// <param name="Notes">Ghi chú Cảnh báo KHÔNG gắn đơn nào (đề bài «tồn phòng» 2026-12-26, R-06-03-18 mục d: «Sau khi khoá, loại phòng … thiếu … phòng từ ngày … cho các đơn đã đặt»); rỗng / trống khi không có.</param>
public sealed record RoomBlockGateItem(int RoomId, ERoomGateVerdict Verdict, string? Message, IReadOnlyList<RoomBlockOrderWarning>? Orders = null, IReadOnlyList<string>? Notes = null);
