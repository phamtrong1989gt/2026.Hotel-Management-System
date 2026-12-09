namespace App.Modules.PMS.Application;

/// <summary>Mã lỗi của hồ sơ khai báo (<c>StayDeclaration.ErrorCode</c>; EStayDeclarationErrorCode — CHECK của DDL) — module #37.</summary>
public static class StayDeclarationErrorCodes
{
    /// <summary>Không đọc được số giấy tờ của khách khi xuất (R-07-02-8).</summary>
    public const string IdUnreadable = "KHONG_DOC_DUOC_GIAY_TO";

    /// <summary>Lỗi dựng / ghi file (R-07-02-18).</summary>
    public const string FileFailed = "LOI_TAO_FILE";

    /// <summary>Cổng từ chối — Lễ tân báo lỗi (R-07-03-12).</summary>
    public const string PortalRejected = "CONG_TU_CHOI";

    /// <summary>
    /// Mã CHI TIẾT (ghi ở <c>StayDeclarationHistory.Detail</c>): dữ liệu có ký tự không hợp lệ XML (A-130 mục 4). Cột <c>StayDeclaration.ErrorCode</c> bị CHECK của DDL giới hạn ba mã nên hồ sơ mang
    /// <see cref="FileFailed"/> kèm câu riêng — mở rộng CHECK cần script SQL (backlog).
    /// </summary>
    public const string InvalidCharacters = "KY_TU_KHONG_HOP_LE";
}
