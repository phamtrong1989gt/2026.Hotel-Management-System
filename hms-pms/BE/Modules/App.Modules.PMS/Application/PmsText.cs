using System.Globalization;

namespace App.Modules.PMS.Application;

/// <summary>Tên gọi dùng chung đúng như đang hiện trên màn (A-238, K1-10) và dấu máy đọc được của dòng nhật ký.</summary>
public static class PmsText
{
    /// <summary>Sổ chung của đơn (màn Folio: «Sổ quỹ chung»).</summary>
    public const string MainFund = "Sổ quỹ chung";

    /// <summary>Như <see cref="MainFund"/>, đứng giữa câu.</summary>
    public const string MainFundInline = "sổ quỹ chung";

    /// <summary>Loại khoản thanh toán của Folio (0 thu · 1 cọc · 2 hoàn · 3 công nợ).</summary>
    public static string PaymentKind(byte? kind) => kind switch { 1 => "Đặt cọc", 2 => "Hoàn tiền", 3 => "Công nợ đối tác", _ => "Thu tiền" };

    /// <summary>Loại liên kết giao dịch (<c>ReferentType</c>).</summary>
    public static string ReferentType(byte? type) => type switch { 0 => "Bị huỷ", 1 => "Đảo dấu", 2 => "Điều chỉnh", 3 => "Thay thế", _ => "(trống)" };

    /// <summary>
    /// Dấu dòng phòng cuối cụm «phòng 101»: tab Lịch sử lọc theo phòng bằng dấu này (LIKE ở SQL) và không hiện nó. Chỉ dùng ký tự ASCII: collation <c>SQL_Latin1_General_CP1_CI_AS</c> của <c>adm.Log</c>
    /// coi ký tự lạ (như «⟦⟧») là RỖNG nên lọc phòng 12 sẽ khớp mọi dòng có «12», kể cả ngày tháng (SQLite của test không lộ lỗi này; canh bằng <c>ReservationLogSqlServerTests</c>).
    /// </summary>
    public static string RoomMark(int reservationRoomId) => "[#" + reservationRoomId.ToString(CultureInfo.InvariantCulture) + "]";

    /// <summary>Dấu giá trị CŨ của một dòng đổi vị trí giao dịch (<c>page</c> · <c>folio</c> · <c>use</c> · <c>room</c>) cho tab Lịch sử dựng lại vị trí.</summary>
    public static string PlaceMark(string key, int? oldValue) => "[" + key + "=" + oldValue?.ToString(CultureInfo.InvariantCulture) + "]";
}
