using App.Modules.PMS.Application.DTO;
using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Luật người mua theo NĐ 254/2026 (quyết định EInvoice #38), THUẦN — dùng cả khi lưu nháp và khi ký. Tên người mua kiểm ở dịch vụ (đã có sẵn).
/// Cá nhân: địa chỉ + số định danh; khách nước ngoài (giấy tờ Hộ chiếu): hộ chiếu + quốc tịch, địa chỉ không bắt buộc. Đơn vị: địa chỉ + mã số thuế hoặc mã đơn vị ngân sách.
/// Người tiêu dùng: không nhập gì.
/// </summary>
public static class EInvoiceBuyerRules
{
    /// <summary>Hàm làm gì: chuẩn hoá người mua theo kiểu — bỏ trường kiểu đó không dùng; người tiêu dùng ghi tên cố định, mọi trường khác trống. Tác dụng phụ: sửa <paramref name="buyer"/>.</summary>
    /// <param name="buyer">Người mua.</param>
    public static void Normalize(EInvoiceBuyerDTO buyer)
    {
        switch (buyer.Kind)
        {
            case EInvoiceBuyerKind.Consumer:
                buyer.SourceType = EInvoiceBuyerSourceType.Manual;
                buyer.SourceId = null;
                buyer.Name = EInvoiceRules.ConsumerBuyerName;
                buyer.TaxCode = null;
                buyer.Address = null;
                buyer.IdCard = null;
                buyer.IdType = null;
                buyer.BudgetUnitCode = null;
                buyer.Email = null;
                buyer.NationalityId = null;
                break;
            case EInvoiceBuyerKind.Individual:
                buyer.TaxCode = null;
                buyer.BudgetUnitCode = null;
                if (buyer.IdType != EInvoiceBuyerIdType.Passport)
                {
                    buyer.IdType = buyer.IdCard is null ? null : EInvoiceBuyerIdType.CitizenId;
                    buyer.NationalityId = null;
                }
                break;
            case EInvoiceBuyerKind.Organization:
                buyer.IdCard = null;
                buyer.IdType = null;
                buyer.NationalityId = null;
                break;
        }
    }

    /// <summary>Hàm làm gì: các vướng Chặn theo kiểu người mua. <paramref name="foreigner"/> = người dùng chọn giấy tờ Hộ chiếu (kể cả khi chưa gõ số). Trả về: vướng. Tác dụng phụ: không.</summary>
    /// <param name="kind">Kiểu (null = chưa chọn).</param>
    /// <param name="source">Nguồn.</param>
    /// <param name="taxCode">Mã số thuế.</param>
    /// <param name="address">Địa chỉ.</param>
    /// <param name="idCard">Số giấy tờ.</param>
    /// <param name="foreigner">Khách nước ngoài.</param>
    /// <param name="budgetUnitCode">Mã đơn vị ngân sách.</param>
    /// <param name="nationalityId">Quốc tịch.</param>
    /// <returns>Vướng.</returns>
    public static List<EInvoiceIssueDTO> Check(EInvoiceBuyerKind? kind, EInvoiceBuyerSourceType source, string? taxCode, string? address, string? idCard, bool foreigner, string? budgetUnitCode, int? nationalityId)
    {
        var issues = new List<EInvoiceIssueDTO>();
        if (kind is null)
        {
            issues.Add(Block(EInvoiceRules.CodeBuyerKindMissing, EInvoiceRules.MsgBuyerKindRequired));
            return issues;
        }
        if (source == EInvoiceBuyerSourceType.Partner && kind != EInvoiceBuyerKind.Organization)
            issues.Add(Block(EInvoiceRules.CodeBuyerInfoMissing, EInvoiceRules.MsgPartnerMustBeOrganization));
        if (kind == EInvoiceBuyerKind.Individual)
        {
            if (foreigner)
            {
                if (string.IsNullOrWhiteSpace(idCard))
                    issues.Add(Block(EInvoiceRules.CodeBuyerInfoMissing, EInvoiceRules.MsgForeignerPassport));
                if (nationalityId is null)
                    issues.Add(Block(EInvoiceRules.CodeBuyerInfoMissing, EInvoiceRules.MsgForeignerNationality));
            }
            else
            {
                if (string.IsNullOrWhiteSpace(address))
                    issues.Add(Block(EInvoiceRules.CodeBuyerInfoMissing, EInvoiceRules.MsgIndividualAddress));
                if (string.IsNullOrWhiteSpace(idCard))
                    issues.Add(Block(EInvoiceRules.CodeBuyerInfoMissing, EInvoiceRules.MsgIndividualId));
            }
        }
        else if (kind == EInvoiceBuyerKind.Organization)
        {
            if (string.IsNullOrWhiteSpace(address))
                issues.Add(Block(EInvoiceRules.CodeBuyerInfoMissing, EInvoiceRules.MsgOrganizationAddress));
            if (string.IsNullOrWhiteSpace(taxCode) && string.IsNullOrWhiteSpace(budgetUnitCode))
                issues.Add(Block(EInvoiceRules.CodeBuyerInfoMissing, EInvoiceRules.MsgOrganizationIdentity));
        }
        return issues;
    }

    /// <summary>Một vướng Chặn.</summary>
    private static EInvoiceIssueDTO Block(string code, string message) => new() { Code = code, Message = message, Level = EInvoiceIssueLevel.Block };
}
