namespace App.Modules.PMS.Application;

/// <summary>Kết quả MỘT lần làm mới một nhóm phòng-đơn (R-07-01-38): số hồ sơ mới, số hồ sơ cập nhật, số hồ sơ chuyển hết hiệu lực.</summary>
/// <param name="Created">Hồ sơ mới.</param>
/// <param name="Updated">Hồ sơ có cột / trạng thái đổi.</param>
/// <param name="Obsoleted">Hồ sơ chuyển <c>IsObsolete</c> true.</param>
public sealed record DeclarationRefreshOutcome(int Created, int Updated, int Obsoleted)
{
    /// <summary>Không có gì đổi.</summary>
    public static DeclarationRefreshOutcome None { get; } = new(0, 0, 0);

    /// <summary>
    /// Hàm làm gì: cộng hai kết quả. Tham số: <paramref name="other"/> — kết quả khác. Trả về: tổng. Tác dụng phụ: không.
    /// </summary>
    /// <param name="other">Kết quả cộng thêm.</param>
    /// <returns>Tổng hai kết quả.</returns>
    public DeclarationRefreshOutcome Add(DeclarationRefreshOutcome other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return new(Created + other.Created, Updated + other.Updated, Obsoleted + other.Obsoleted);
    }
}
