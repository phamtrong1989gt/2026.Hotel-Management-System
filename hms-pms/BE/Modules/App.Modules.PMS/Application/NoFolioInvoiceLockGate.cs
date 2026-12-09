namespace App.Modules.PMS.Application;

/// <summary>
/// Bản mặc định «không vướng» của <see cref="IFolioInvoiceLockGate"/> (DEV CHỐT 2a của #35): đăng ký <c>TryAddScoped</c> phía Folio để Folio chạy được khi chưa có MOD-09;
/// MOD-09 đăng ký <see cref="EInvoiceFolioLockGateCheck"/> bằng <c>AddScoped</c> (bản đăng ký sau cùng thắng). Không đọc, không ghi.
/// </summary>
public sealed class NoFolioInvoiceLockGate : IFolioInvoiceLockGate
{
    /// <inheritdoc />
    public Task<IReadOnlyList<FolioInvoiceLockIssue>> CheckTransactionsAsync(FolioInvoiceLockOperation operation, IReadOnlyCollection<FolioInvoiceLockTransaction> transactions, FolioInvoiceBill? target, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<FolioInvoiceLockIssue>>([]);

    /// <inheritdoc />
    public Task<FolioInvoiceLockIssue?> CheckPostAsync(FolioInvoiceBill target, CancellationToken ct = default)
        => Task.FromResult<FolioInvoiceLockIssue?>(null);
}
