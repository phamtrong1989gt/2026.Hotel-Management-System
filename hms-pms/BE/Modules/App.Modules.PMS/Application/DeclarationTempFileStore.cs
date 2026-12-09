using System.Globalization;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Extensions.Options;

namespace App.Modules.PMS.Application;

/// <summary>
/// Bản mặc định của <see cref="IDeclarationFileStore"/> (A-130 mục 2): thư mục cấu hình được (<see cref="DeclarationFileStoreOptions"/>; mặc định ngoài thư mục tạm dùng chung), tạo với quyền CHỈ tài khoản chạy tiến trình
/// (Unix 0700; Windows ACL chỉ người dùng hiện tại, không kế thừa). Mỗi file kèm tệp <c>.expires</c> ghi hạn giữ (ticks) để <see cref="PurgeExpired"/> dọn không cần CSDL. Tên file chỉ gồm ký tự an toàn.
/// </summary>
public sealed class DeclarationTempFileStore : IDeclarationFileStore
{
    /// <summary>Đuôi tệp hạn giữ.</summary>
    public const string ExpiresSuffix = ".expires";

    /// <summary>File không có tệp hạn: dọn khi cũ hơn giới hạn tối đa của cấu hình (24 giờ — R-07-02-15) cộng một giờ.</summary>
    public static readonly TimeSpan OrphanMaxAge = TimeSpan.FromHours(25);

    private readonly string _root;
    private readonly object _gate = new();
    private bool _rootReady;

    /// <summary>Hàm làm gì: dựng kho theo cấu hình. Tham số: <paramref name="options"/> — cấu hình. Trả về: không. Tác dụng phụ: không (thư mục tạo khi ghi).</summary>
    /// <param name="options">Cấu hình kho tệp.</param>
    public DeclarationTempFileStore(IOptions<DeclarationFileStoreOptions> options)
        : this(string.IsNullOrWhiteSpace(options?.Value.Root) ? DeclarationFileStoreOptions.DefaultRoot() : options.Value.Root!)
    {
    }

    /// <summary>Hàm làm gì: dựng kho trên thư mục chỉ định (test). Tham số: <paramref name="root"/> — thư mục gốc. Trả về: không. Tác dụng phụ: không.</summary>
    /// <param name="root">Thư mục gốc.</param>
    public DeclarationTempFileStore(string root)
    {
        _root = Path.GetFullPath(root);
    }

    /// <summary>Thư mục gốc đang dùng.</summary>
    public string Root => _root;

    /// <inheritdoc />
    public async Task SaveAsync(int hotelId, string fileName, byte[] content, DateTime expiresAt, CancellationToken ct = default)
    {
        var path = PathOf(hotelId, fileName);
        EnsureRoot();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, content, ct);
        await File.WriteAllTextAsync(path + ExpiresSuffix, expiresAt.Ticks.ToString(CultureInfo.InvariantCulture), ct);
    }

    /// <inheritdoc />
    public async Task<byte[]?> ReadAsync(int hotelId, string fileName, CancellationToken ct = default)
    {
        var path = PathOf(hotelId, fileName);
        return File.Exists(path) ? await File.ReadAllBytesAsync(path, ct) : null;
    }

    /// <inheritdoc />
    public bool Delete(int hotelId, string fileName)
    {
        var path = PathOf(hotelId, fileName);
        var existed = File.Exists(path);
        if (existed) File.Delete(path);
        if (File.Exists(path + ExpiresSuffix)) File.Delete(path + ExpiresSuffix);
        return existed;
    }

    /// <inheritdoc />
    /// <remarks>[Rule] Hạn đọc từ tệp <c>.expires</c>; không có tệp hạn ⇒ dùng tuổi file (quá <see cref="OrphanMaxAge"/>). Lỗi từng file chỉ bỏ qua file đó.</remarks>
    public int PurgeExpired(DateTime now)
    {
        if (!Directory.Exists(_root)) return 0;
        var removed = 0;
        foreach (var file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
        {
            if (file.EndsWith(ExpiresSuffix, StringComparison.Ordinal)) continue;
            try
            {
                var marker = file + ExpiresSuffix;
                var expired = File.Exists(marker) && long.TryParse(File.ReadAllText(marker), NumberStyles.Integer, CultureInfo.InvariantCulture, out var ticks)
                    ? now.Ticks >= ticks
                    : DateTime.UtcNow - File.GetLastWriteTimeUtc(file) > OrphanMaxAge;
                if (!expired) continue;
                File.Delete(file);
                if (File.Exists(marker)) File.Delete(marker);
                removed++;
            }
            catch (IOException) { /* file đang mở — lần quét sau */ }
            catch (UnauthorizedAccessException) { /* không có quyền — lần quét sau */ }
        }

        return removed;
    }

    /// <summary>Hàm làm gì: tạo thư mục gốc MỘT lần với quyền chỉ tiến trình. Trả về: không. Tác dụng phụ: tạo thư mục, đặt quyền.</summary>
    private void EnsureRoot()
    {
        if (_rootReady) return;
        lock (_gate)
        {
            if (_rootReady) return;
            if (OperatingSystem.IsWindows())
            {
                Directory.CreateDirectory(_root);
                RestrictWindows(_root);
            }
            else
            {
                Directory.CreateDirectory(_root, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                File.SetUnixFileMode(_root, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }

            _rootReady = true;
        }
    }

    /// <summary>Hàm làm gì: ACL chỉ người dùng hiện tại (bỏ kế thừa) trên Windows. Tham số: thư mục. Trả về: không. Tác dụng phụ: đổi ACL.</summary>
    /// <param name="path">Thư mục.</param>
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static void RestrictWindows(string path)
    {
        var user = WindowsIdentity.GetCurrent().User;
        if (user is null) return;
        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        new DirectoryInfo(path).SetAccessControl(security);
    }

    /// <summary>Hàm làm gì: đường dẫn tệp của khách sạn; tên chứa ký tự ngoài [A-Za-z0-9_.-] ⇒ ném. Tham số: khách sạn; tên file. Trả về: đường dẫn tuyệt đối. Tác dụng phụ: không.</summary>
    /// <param name="hotelId">Khách sạn.</param>
    /// <param name="fileName">Tên file.</param>
    /// <returns>Đường dẫn.</returns>
    private string PathOf(int hotelId, string fileName)
    {
        if (string.IsNullOrEmpty(fileName) || fileName.Contains("..", StringComparison.Ordinal) || fileName.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.')))
            throw new ArgumentException("Tên file khai báo không hợp lệ", nameof(fileName));
        return Path.Combine(_root, hotelId.ToString(CultureInfo.InvariantCulture), fileName);
    }
}
