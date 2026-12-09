using System.Globalization;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Extensions.Options;

namespace App.Modules.PMS.Application;

/// <summary>
/// Kho tệp tạm nhập khách trên đĩa (khuôn <see cref="DeclarationTempFileStore"/> của #37, A-130 mục 2): thư mục quyền CHỈ tiến trình (ACL Windows / 0700 Unix), một thư mục con mỗi khách sạn,
/// tệp kèm <c>.expires</c> (dòng 1 = mốc hết hạn; dòng 2 = người tải lên, tuỳ chọn); tệp hết hạn coi như không còn khi đọc và bị <see cref="ReservationGuestImportFileSweeper"/> dọn.
/// Trần số tệp còn hạn MỖI khách sạn (<see cref="ReservationGuestImportFileOptions.MaxFilesPerHotel"/>); tải tệp mới thì xoá tệp cũ CÙNG người, CÙNG đơn chưa áp dụng (review R3 minor, A-146).
/// RÀNG BUỘC TRIỂN KHAI: kho nằm trên đĩa của MỘT máy — chạy nhiều máy BE thì <c>Root</c> phải là thư mục dùng chung (xem <see cref="ReservationGuestImportFileOptions"/>).
/// </summary>
public sealed class ReservationGuestImportFileStore : IReservationGuestImportFileStore
{
    /// <summary>Đuôi tệp mốc hết hạn.</summary>
    public const string ExpiresSuffix = ".expires";

    /// <summary>Tệp không có mốc quá tuổi này thì dọn (CF-15 tối đa 72 giờ + 1).</summary>
    public static readonly TimeSpan OrphanMaxAge = TimeSpan.FromHours(73);

    private readonly string _root;
    private readonly int _maxFilesPerHotel;
    private readonly object _gate = new();
    private readonly object _write = new();
    private bool _rootReady;

    /// <summary>Hàm làm gì: khởi tạo từ cấu hình (trống ⇒ thư mục mặc định).</summary>
    /// <param name="options">Cấu hình.</param>
    public ReservationGuestImportFileStore(IOptions<ReservationGuestImportFileOptions> options)
        : this(string.IsNullOrWhiteSpace(options?.Value.Root) ? ReservationGuestImportFileOptions.DefaultRoot() : options.Value.Root!,
            options?.Value.MaxFilesPerHotel ?? ReservationGuestImportFileOptions.DefaultMaxFilesPerHotel)
    {
    }

    /// <summary>Hàm làm gì: khởi tạo với thư mục gốc cho trước (test).</summary>
    /// <param name="root">Thư mục gốc.</param>
    /// <param name="maxFilesPerHotel">Trần tệp còn hạn mỗi khách sạn (≥ 1).</param>
    public ReservationGuestImportFileStore(string root, int maxFilesPerHotel = ReservationGuestImportFileOptions.DefaultMaxFilesPerHotel)
    {
        _root = Path.GetFullPath(root);
        _maxFilesPerHotel = Math.Max(1, maxFilesPerHotel);
    }

    /// <summary>Thư mục gốc.</summary>
    public string Root => _root;

    /// <inheritdoc />
    public Task<bool> SaveAsync(int hotelId, string fileKey, byte[] content, DateTime expiresAt, string? owner, DateTime now, CancellationToken ct = default)
    {
        var path = PathOf(hotelId, fileKey);
        EnsureRoot();
        ct.ThrowIfCancellationRequested();
        lock (_write)   // đếm trần + ghi là MỘT bước trên máy này (tệp ≤ 2 MB nên ghi đồng bộ trong khoá)
        {
            var folder = Path.GetDirectoryName(path)!;
            if (CountLive(folder, now) >= _maxFilesPerHotel)
                return Task.FromResult(false);   // trần theo khách sạn — tránh một người dùng làm đầy đĩa (review R3 minor)
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(path, content);
            var marker = expiresAt.Ticks.ToString(CultureInfo.InvariantCulture) + (string.IsNullOrEmpty(owner) ? string.Empty : "\n" + owner);
            File.WriteAllText(path + ExpiresSuffix, marker);
            return Task.FromResult(true);
        }
    }

    /// <inheritdoc />
    public async Task<byte[]?> ReadAsync(int hotelId, string fileKey, DateTime now, CancellationToken ct = default)
    {
        var path = PathOf(hotelId, fileKey);
        if (!File.Exists(path))
            return null;
        var marker = path + ExpiresSuffix;
        if (File.Exists(marker) && ReadMarker(await File.ReadAllTextAsync(marker, ct)).Ticks is { } ticks && now.Ticks >= ticks)
            return null;   // hết CF-15 — coi như đã xoá (R-06-13-25 TEP_DA_XOA)
        return await File.ReadAllBytesAsync(path, ct);
    }

    /// <inheritdoc />
    public bool Delete(int hotelId, string fileKey)
    {
        var path = PathOf(hotelId, fileKey);
        var existed = File.Exists(path);
        if (existed)
            File.Delete(path);
        if (File.Exists(path + ExpiresSuffix))
            File.Delete(path + ExpiresSuffix);
        return existed;
    }

    /// <inheritdoc />
    public int DeleteSuperseded(int hotelId, string keyPrefix, string owner, IReadOnlyCollection<string> keep)
    {
        var folder = Path.Combine(_root, hotelId.ToString(CultureInfo.InvariantCulture));
        if (string.IsNullOrEmpty(keyPrefix) || string.IsNullOrEmpty(owner) || !Directory.Exists(folder))
            return 0;
        var removed = 0;
        foreach (var file in Directory.EnumerateFiles(folder, keyPrefix + "*", SearchOption.TopDirectoryOnly))
        {
            var name = Path.GetFileName(file);
            if (name.EndsWith(ExpiresSuffix, StringComparison.Ordinal) || !ReservationBatchRules.IsValidFileKey(name) || keep.Contains(name))
                continue;
            try
            {
                var marker = file + ExpiresSuffix;
                if (!File.Exists(marker) || !string.Equals(ReadMarker(File.ReadAllText(marker)).Owner, owner, StringComparison.Ordinal))
                    continue;   // tệp của người khác (hộp đang mở ở máy khác) — không đụng
                File.Delete(file);
                File.Delete(marker);
                removed++;
            }
            catch (IOException) { /* tệp đang mở — tác vụ dọn xoá khi hết hạn */ }
            catch (UnauthorizedAccessException) { /* như trên */ }
        }
        return removed;
    }

    /// <inheritdoc />
    public int PurgeExpired(DateTime now)
    {
        if (!Directory.Exists(_root))
            return 0;
        var removed = 0;
        foreach (var file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
        {
            if (file.EndsWith(ExpiresSuffix, StringComparison.Ordinal))
                continue;
            try
            {
                var marker = file + ExpiresSuffix;
                if (!IsExpired(file, marker, now))
                    continue;
                File.Delete(file);
                if (File.Exists(marker))
                    File.Delete(marker);
                removed++;
            }
            catch (IOException) { /* tệp đang mở — lượt sau */ }
            catch (UnauthorizedAccessException) { /* không có quyền — lượt sau */ }
        }
        return removed;
    }

    /// <summary>Số tệp còn hạn trong thư mục của một khách sạn.</summary>
    private static int CountLive(string folder, DateTime now)
    {
        if (!Directory.Exists(folder))
            return 0;
        var live = 0;
        foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.TopDirectoryOnly))
        {
            if (file.EndsWith(ExpiresSuffix, StringComparison.Ordinal))
                continue;
            try
            {
                if (!IsExpired(file, file + ExpiresSuffix, now))
                    live++;
            }
            catch (IOException) { live++; }
            catch (UnauthorizedAccessException) { live++; }
        }
        return live;
    }

    /// <summary>Hết hạn theo mốc; tệp không mốc (mồ côi) quá <see cref="OrphanMaxAge"/>.</summary>
    private static bool IsExpired(string file, string marker, DateTime now)
        => File.Exists(marker) && ReadMarker(File.ReadAllText(marker)).Ticks is { } ticks
            ? now.Ticks >= ticks
            : DateTime.UtcNow - File.GetLastWriteTimeUtc(file) > OrphanMaxAge;

    /// <summary>Đọc tệp mốc: dòng 1 = ticks hết hạn, dòng 2 = người tải lên (tệp mốc cũ chỉ có dòng 1).</summary>
    private static (long? Ticks, string? Owner) ReadMarker(string text)
    {
        var parts = text.Split('\n', 2);
        long? ticks = long.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var t) ? t : null;
        return (ticks, parts.Length > 1 ? parts[1].Trim() : null);
    }

    private void EnsureRoot()
    {
        if (_rootReady)
            return;
        lock (_gate)
        {
            if (_rootReady)
                return;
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

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static void RestrictWindows(string path)
    {
        var user = WindowsIdentity.GetCurrent().User;
        if (user is null)
            return;
        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.FullControl,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        new DirectoryInfo(path).SetAccessControl(security);
    }

    private string PathOf(int hotelId, string fileKey)
    {
        if (!ReservationBatchRules.IsValidFileKey(fileKey))
            throw new ArgumentException("Khoá tệp nhập khách không hợp lệ", nameof(fileKey));
        return Path.Combine(_root, hotelId.ToString(CultureInfo.InvariantCulture), fileKey);
    }
}
