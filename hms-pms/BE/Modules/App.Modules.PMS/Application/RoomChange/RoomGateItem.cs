namespace App.Modules.PMS.Application.RoomChange;

/// <summary>Kết quả cổng GATE-08 của MỘT phòng: Id phòng, mức (<see cref="ERoomGateVerdict"/>) và thông điệp của bên đăng ký (rỗng khi Hợp lệ).</summary>
/// <param name="RoomId">Id phòng.</param>
/// <param name="Verdict">Mức Hợp lệ / Cảnh báo / Chặn.</param>
/// <param name="Message">Thông điệp của bên đăng ký (mã đặt phòng, khoảng ngày…); rỗng khi Hợp lệ.</param>
public sealed record RoomGateItem(int RoomId, ERoomGateVerdict Verdict, string? Message);
