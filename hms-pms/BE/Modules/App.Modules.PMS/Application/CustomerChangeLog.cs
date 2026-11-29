using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using PTCore.Common;

namespace App.Modules.PMS.Application;

/// <summary>
/// Dựng chữ nhật ký của hồ sơ khách (R-03-03-58/61, R-03-04-13). Cột DỮ LIỆU CÁ NHÂN (họ tên, số giấy tờ, ngày sinh, điện thoại, email, địa chỉ, ghi chú) CHỈ ghi «Tên trường: đã đổi» — không giá trị cũ hay mới, vì <c>adm.Log</c> không xoá được.
/// Cột không phải cá nhân ghi «trường: cũ → mới» (A-67).
/// </summary>
public static class CustomerChangeLog
{
    private const string Changed = "đã đổi";

    /// <summary>
    /// Hàm làm gì: so hồ sơ đang lưu với lệnh sửa và dựng MỘT dòng cho mỗi trường đổi (so sau chuẩn hoá). Gọi TRƯỚC khi ánh xạ lệnh đè lên entity.
    /// Tham số: <paramref name="before"/> — hồ sơ cũ; <paramref name="after"/> — lệnh; <paramref name="nationality"/> / <paramref name="guestClass"/> — tên cũ và mới của hai danh mục (chỉ dùng khi đổi). Trả về: dòng nhật ký; rỗng = không đổi. Tác dụng phụ: không.
    /// </summary>
    /// <param name="before">Hồ sơ cũ.</param>
    /// <param name="after">Lệnh sửa.</param>
    /// <param name="nationality">Tên quốc tịch (cũ, mới).</param>
    /// <param name="guestClass">Tên hạng khách (cũ, mới).</param>
    /// <returns>Dòng nhật ký.</returns>
    public static List<string> EditLines(Customer before, EditCustomerCommand after, (string? Old, string? New) nationality, (string? Old, string? New) guestClass)
    {
        var lines = new List<string>();
        Personal(lines, "Họ tên", CustomerRules.NormalizeFullName(before.FullName) != after.FullName);
        if (before.Sex != after.Sex)
            lines.Add($"Giới tính: {before.Sex.ToDisplayName()} → {after.Sex!.Value.ToDisplayName()}");
        if (before.NationalityId != after.NationalityId)
            lines.Add($"Quốc tịch: {ChangeLogText.Quote(nationality.Old)} → {ChangeLogText.Quote(nationality.New)}");
        Personal(lines, "Số giấy tờ", CustomerRules.NormalizeIdentificationCard(before.IdentificationCard) != after.IdentificationCard);
        if (before.IdentificationType != after.IdentificationType)
            lines.Add($"Loại giấy tờ: {TypeText(before.IdentificationType)} → {TypeText(after.IdentificationType)}");
        Personal(lines, "Điện thoại", !Same(CustomerRules.BlankToNull(before.Phone), after.Phone));
        Personal(lines, "Email", !Same(CustomerRules.Clean(before.Email), after.Email));
        Personal(lines, "Địa chỉ", !Same(CustomerRules.Clean(before.Address), after.Address));
        Personal(lines, "Ngày sinh", before.Birthday?.Date != after.Birthday);
        if (before.GuestClassId != after.GuestClassId)
            lines.Add($"Hạng khách: {ChangeLogText.Quote(guestClass.Old)} → {ChangeLogText.Quote(guestClass.New)}");
        if (before.CareStaffId != after.CareStaffId)
            lines.Add($"Nhân viên chăm sóc: {StaffText(before.CareStaffId)} → {StaffText(after.CareStaffId)}");
        Personal(lines, "Ghi chú", !Same(CustomerRules.Clean(before.Note), after.Note));
        return lines;
    }

    /// <summary>
    /// Hàm làm gì: tên các cột thuộc NĂM trường định danh có đổi giá trị (so sau chuẩn hoá — R-03-03-33/34). Trả về: danh sách tên cột; rỗng = không tăng <c>IdDocRevision</c>. Tác dụng phụ: không.
    /// </summary>
    /// <param name="before">Hồ sơ cũ.</param>
    /// <param name="after">Lệnh sửa.</param>
    /// <returns>Tên cột đổi.</returns>
    public static List<string> IdentityFields(Customer before, EditCustomerCommand after)
    {
        var fields = new List<string>();
        if (CustomerRules.NormalizeIdentificationCard(before.IdentificationCard) != after.IdentificationCard)
            fields.Add(nameof(Customer.IdentificationCard));
        if (before.IdentificationType != after.IdentificationType)
            fields.Add(nameof(Customer.IdentificationType));
        if (CustomerRules.NormalizeFullName(before.FullName) != after.FullName)
            fields.Add(nameof(Customer.FullName));
        if (before.NationalityId != after.NationalityId)
            fields.Add(nameof(Customer.NationalityId));
        if (before.Birthday?.Date != after.Birthday)
            fields.Add(nameof(Customer.Birthday));
        return fields;
    }

    /// <summary>
    /// Hàm làm gì: nhật ký đồng ý — MỘT dòng mỗi trường đổi (<c>IsAllowed</c>, <c>ConsentSource</c>), kèm tên kênh; không email / điện thoại (R-03-04-13).
    /// </summary>
    /// <param name="channel">Kênh.</param>
    /// <param name="oldAllowed">Giá trị cũ.</param>
    /// <param name="newAllowed">Giá trị mới.</param>
    /// <param name="oldSource">Nguồn cũ.</param>
    /// <param name="newSource">Nguồn mới.</param>
    /// <returns>Dòng nhật ký.</returns>
    public static List<string> ConsentLines(ENotificationChannel channel, bool oldAllowed, bool newAllowed, EConsentSource? oldSource, EConsentSource? newSource)
    {
        var lines = new List<string>();
        if (oldAllowed != newAllowed)
            lines.Add($"IsAllowed ({channel.ToDisplayName()}): {Flag(oldAllowed)} → {Flag(newAllowed)}");
        if (oldSource != newSource)
            lines.Add($"ConsentSource ({channel.ToDisplayName()}): {SourceText(oldSource)} → {SourceText(newSource)}");
        return lines;
    }

    private static void Personal(List<string> lines, string label, bool changed)
    {
        if (changed)
            lines.Add($"{label}: {Changed}");
    }

    private static bool Same(string? left, string? right) => string.Equals(left, right, StringComparison.Ordinal);

    private static string Flag(bool value) => ChangeLogText.FlagText(value, "true", "false");

    private static string SourceText(EConsentSource? source) => source is { } value ? ConsentSourceCodes.ToCode(value) : ChangeLogText.Empty;

    private static string TypeText(EIdentificationType? type) => type is { } value ? value.ToDisplayName() : ChangeLogText.Empty;

    private static string StaffText(int? id) => id is { } value ? $"#{value}" : ChangeLogText.Empty;
}
