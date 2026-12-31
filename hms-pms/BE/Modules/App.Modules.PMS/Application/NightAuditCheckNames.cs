namespace App.Modules.PMS.Application;

/// <summary>
/// Tên đọc được của từng mã kiểm Night Audit (<c>NA-nn</c>) và của mức vướng (<c>H</c> · <c>R</c> · <c>W</c>) cho báo cáo (F-15-08 khối (g)): màn và bản in không hiện mã kỹ thuật.
/// Cùng chữ với mục <c>night-audit.checkName</c> và <c>night-audit.level</c> của FE (<c>FE/.../night-audit/i18n/vi.json</c>) — có test canh hai bên khớp nhau.
/// </summary>
public static class NightAuditCheckNames
{
    private static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        ["NA-01"] = "Ngày hệ thống so với ngày đồng hồ",
        ["NA-02"] = "Phòng đến hạn trả chưa Check-out",
        ["NA-03"] = "Khách chưa đến còn Booked",
        ["NA-04"] = "Giữ phòng quá hạn",
        ["NA-05"] = "Hồ sơ khai báo lưu trú quá hạn",
        ["NA-06"] = "Phòng chưa có tiền phòng của ngày",
        ["NA-07"] = "Đơn đã kết thúc còn số dư",
        ["NA-08"] = "Ca của người khác còn mở",
        ["NA-09"] = "Kiểm bị lỗi",
        ["NA-10"] = "Kiểm quá thời gian",
        ["NA-11"] = "Tiền mặt không gắn ca",
        ["NA-12"] = "Giao dịch gắn sai ca",
        ["NA-13"] = "Số liệu của ca đã đóng",
        ["NA-14"] = "Ca của bạn còn mở",
        ["NA-15"] = "Tiền phòng ghi trùng",
        ["NA-16"] = "Giao dịch sai số tiền",
        ["NA-17"] = "Cặp giao dịch huỷ không cân",
        ["NA-18"] = "Giao dịch tham chiếu sai",
        ["NA-19"] = "Phòng đã kết thúc còn số dư, thiếu tiền",
        ["NA-20"] = "Đơn cũ có giao dịch, còn số dư",
        ["NA-21"] = "Giao dịch ghi sai ngày",
        ["NA-22"] = "Tiền phòng lệch giá đã chốt",
        ["NA-23"] = "Công nợ đối tác lệch",
        ["NA-24"] = "Chưa gán dịch vụ tiền phòng",
        ["NA-25"] = "Trùng hoặc xung đột phòng",
        ["NA-26"] = "Trạng thái đơn lệch phòng",
        ["NA-27"] = "Phiếu kiểm kê treo",
        ["NA-28"] = "Tồn kho âm",
        ["NA-29"] = "Kho lệch giao dịch bán",
        ["NA-31"] = "Khách chưa có hồ sơ khai báo lưu trú",
        ["NA-32"] = "Đủ bộ kiểm của các nghiệp vụ",
        ["NA-33"] = "Sự kiện hệ thống chưa chuyển",
        ["NA-34"] = "Số liệu ngày đã đóng bị đổi",
        ["NA-35"] = "Khoá phòng quá hạn",
        ["NA-37"] = "Ngày hệ thống bị trễ",
    };

    /// <summary>Mọi cặp (mã kiểm, tên) — để test đối chiếu với FE.</summary>
    public static IReadOnlyDictionary<string, string> All => Names;

    /// <summary>Hàm làm gì: tên đọc được của một mã kiểm. Tham số: <paramref name="checkCode"/> — mã <c>NA-nn</c>. Trả về: tên; mã chưa có tên ⇒ chính mã (không để trống). Tác dụng phụ: không.</summary>
    /// <param name="checkCode">Mã kiểm.</param>
    /// <returns>Tên đọc được.</returns>
    public static string Name(string checkCode) => Names.GetValueOrDefault(checkCode, checkCode);

    /// <summary>Hàm làm gì: chữ của mức vướng (<c>H</c> · <c>R</c> · <c>W</c>). Tham số: <paramref name="level"/>. Trả về: «Cảnh báo cao» · «Cảnh báo cần lý do» · «Cảnh báo»; mức lạ ⇒ «Khác». Tác dụng phụ: không.</summary>
    /// <param name="level">Mức.</param>
    /// <returns>Chữ của mức.</returns>
    public static string LevelLabel(string level) => level switch { "H" => "Cảnh báo cao", "R" => "Cảnh báo cần lý do", "W" => "Cảnh báo", _ => "Khác" };
}
