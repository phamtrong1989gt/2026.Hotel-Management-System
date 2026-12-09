namespace App.Modules.PMS.Application;

/// <summary>Loại giao dịch ứng viên để module khác GẮN liên kết (VW-05, <see cref="IFolioTransactionView.ListLinkCandidatesAsync"/>): đền bù (R-13-02-23) hoặc hoàn tiền sau Check-out (R-13-03-23).</summary>
public enum EFolioLinkKind : byte
{
    /// <summary>Đền bù — <c>BindingCode</c> <c>COMPENSATION</c>, <c>Total</c> âm, chưa huỷ.</summary>
    Compensation = 0,

    /// <summary>Hoàn tiền sau Check-out — Payment <c>PaymentKind</c> Refund (2), <c>Total</c> dương, <c>PostMode</c> Adjustment (1), chưa huỷ.</summary>
    Refund = 1,
}
