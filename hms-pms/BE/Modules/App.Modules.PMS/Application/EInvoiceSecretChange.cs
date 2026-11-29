namespace App.Modules.PMS.Application;

/// <summary>
/// Thay đổi của một giá trị bí mật. <see cref="NewValue"/> chỉ có khi <see cref="Action"/> = Replace; <see cref="ToString"/> KHÔNG in giá trị (tránh lọt vào log khi ai đó in đối tượng).
/// </summary>
public sealed class EInvoiceSecretChange
{
    private EInvoiceSecretChange(string name, EInvoiceSecretAction action, string? newValue)
    {
        Name = name;
        Action = action;
        NewValue = newValue;
    }

    /// <summary>Tên giá trị: <c>ApiSecret</c> hoặc tên khoá riêng.</summary>
    public string Name { get; }

    /// <summary>Việc làm.</summary>
    public EInvoiceSecretAction Action { get; }

    /// <summary>Giá trị mới (đã bỏ khoảng trắng) khi thay; còn lại <c>null</c>.</summary>
    public string? NewValue { get; }

    /// <summary>Giữ nguyên.</summary>
    /// <param name="name">Tên.</param>
    /// <returns>Thay đổi «giữ».</returns>
    public static EInvoiceSecretChange Keep(string name) => new(name, EInvoiceSecretAction.Keep, null);

    /// <summary>Thay giá trị.</summary>
    /// <param name="name">Tên.</param>
    /// <param name="value">Giá trị mới.</param>
    /// <returns>Thay đổi «thay».</returns>
    public static EInvoiceSecretChange Replace(string name, string value) => new(name, EInvoiceSecretAction.Replace, value);

    /// <summary>Xoá giá trị.</summary>
    /// <param name="name">Tên.</param>
    /// <returns>Thay đổi «xoá».</returns>
    public static EInvoiceSecretChange Clear(string name) => new(name, EInvoiceSecretAction.Clear, null);

    /// <summary>Chỉ tên và việc làm.</summary>
    /// <returns>Chuỗi không chứa giá trị.</returns>
    public override string ToString() => $"{Name}: {Action}";
}
