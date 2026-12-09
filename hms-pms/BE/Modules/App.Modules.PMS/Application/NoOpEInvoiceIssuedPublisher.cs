namespace App.Modules.PMS.Application;

/// <summary>Bản KHÔNG làm gì của <see cref="IEInvoiceIssuedPublisher"/> — chờ outbox lõi (A-55, DEV CHỐT 3; backlog EInvoice).</summary>
public sealed class NoOpEInvoiceIssuedPublisher : IEInvoiceIssuedPublisher
{
    /// <inheritdoc />
    public Task PublishAsync(EInvoiceIssuedEvent issued, CancellationToken ct) => Task.CompletedTask;
}
