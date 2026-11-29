using PTCore.Domain.SeedWork;

namespace App.Modules.PMS.Domain;

/// <summary>
/// Ghi chú nâng cao gắn phòng (MOD-02 · F08) — bảng nối thuần DO MODULE KHÁC SỞ HỮU (MOD-02); ở module AdvancedNote (#4) chỉ là mô hình CHỈ ĐỌC để đếm tham chiếu <c>RoomAdvancedNote.AdvancedNoteId</c>
/// (R-01-05-11, DC-12, luật B1–B2). KHÔNG có controller, dịch vụ, DTO ở đây (việc của MOD-02).
/// <para>KHÔNG có <c>Id</c>, KHÔNG có <c>HotelId</c>, KHÔNG có cột kiểm toán (BR-M02-013) ⇒ KHÔNG cài <c>IHotelScoped</c>, repository là repository thường; khoá chính GHÉP <c>(RoomId, AdvancedNoteId)</c> khai ở <c>RoomAdvancedNoteConfiguration</c>.
/// Đếm theo <see cref="AdvancedNoteId"/> sau khi đã xác nhận ghi chú thuộc khách sạn đang mở (ghi chú là danh mục theo khách sạn — A-97; nhãn chỉ gắn cho phòng cùng khách sạn). Cột theo <c>_architecture/sql-table/RoomAdvancedNote.sql</c>. Bảng KHÔNG có khoá ngoại vật lý (A-60).</para>
/// </summary>
public class RoomAdvancedNote : IAggregateRoot
{
    /// <summary>Phòng (MOD-02 — <c>Room.Id</c>) — một phần khoá chính ghép; không khoá ngoại.</summary>
    public int RoomId { get; set; }

    /// <summary>Ghi chú nâng cao (<see cref="AdvancedNote.Id"/>) — một phần khoá chính ghép; NOT NULL; không khoá ngoại. Cột được đếm bởi hàm tham chiếu DC-12 của AdvancedNote (chỉ mục <c>IX_RoomAdvancedNote_AdvancedNoteId</c>).</summary>
    public int AdvancedNoteId { get; set; }
}
