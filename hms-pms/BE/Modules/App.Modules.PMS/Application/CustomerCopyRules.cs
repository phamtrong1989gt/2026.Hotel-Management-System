using App.Modules.PMS.Domain;

namespace App.Modules.PMS.Application;

/// <summary>
/// Quy tắc THUẦN của sao chép hồ sơ khách (F-03-08): mã kết quả, câu thông báo, tập cột được sao (R-03-08-18…21) và khoá so họ tên của tiêu chí trùng thứ ba (R-03-08-10).
/// Không chuỗi nào chứa giá trị cá nhân.
/// </summary>
public static class CustomerCopyRules
{
    /// <summary>Mã: chưa chọn khách.</summary>
    public const string CodeSelectionRequired = "SELECTION_REQUIRED";

    /// <summary>Mã: vượt CF-11 của đích.</summary>
    public const string CodeLimitExceeded = "LIMIT_EXCEEDED";

    /// <summary>Mã: nguồn không hợp lệ (trùng đích, Ngừng sử dụng, không tồn tại, mã khách không thuộc nguồn).</summary>
    public const string CodeSourceInvalid = "SOURCE_INVALID";

    /// <summary>Mã dòng: khách nguồn đã bị gộp.</summary>
    public const string CodeSourceMerged = "SOURCE_MERGED";

    /// <summary>Mã dòng: khách nguồn đã ẩn danh hoá.</summary>
    public const string CodeSourceAnonymized = "SOURCE_ANONYMIZED";

    /// <summary>Mã dòng: đã có ở khách sạn đích.</summary>
    public const string CodeAlreadyExists = "ALREADY_EXISTS";

    /// <summary>Mã dòng: cảnh báo trùng, người dùng không chọn «Vẫn tạo».</summary>
    public const string CodeDuplicateWarning = "DUPLICATE_WARNING";

    /// <summary>Mã dòng: lúc ghi kết quả khác Xem trước (Hợp lệ thành Cảnh báo trùng…).</summary>
    public const string CodeSkippedChanged = "SKIPPED_CHANGED";

    /// <summary>Mã dòng: lỗi ghi một khách.</summary>
    public const string CodeRowError = "ROW_ERROR";

    /// <summary>Câu: chưa chọn khách [AI-PROPOSED câu].</summary>
    public const string MsgSelectionRequired = "Hãy chọn ít nhất một khách";

    /// <summary>Câu: nguồn không hợp lệ [AI-PROPOSED câu].</summary>
    public const string MsgSourceInvalid = "Khách sạn nguồn hoặc khách đã chọn không hợp lệ";

    /// <summary>Độ dài tối đa của RequestId GỐC của lệnh sao chép (chừa «#mã khách nguồn» cho khoá kết quả từng dòng trong cột 64 ký tự).</summary>
    public const int RequestIdMaxLength = 53;

    /// <summary>Câu: RequestId gốc quá dài / chứa «#» [AI-PROPOSED câu].</summary>
    public const string MsgRequestIdInvalid = "Mã yêu cầu của lệnh sao chép tối đa 53 ký tự và không chứa «#»";

    /// <summary>Hàm làm gì: khoá <c>CommandRequest</c> của kết quả MỘT dòng = «gốc#mã khách nguồn» (A-129 mục 6).</summary>
    /// <param name="root">RequestId gốc.</param>
    /// <param name="sourceCustomerId">Khách nguồn.</param>
    /// <returns>Khoá dòng.</returns>
    public static string RowRequestId(string root, int sourceCustomerId) => $"{root}#{sourceCustomerId}";

    /// <summary>Hàm làm gì: đọc kết quả dòng đã lưu; JSON hỏng / trống ⇒ null (chạy lại dòng). Tham số: <paramref name="json"/> — ResultJson.</summary>
    /// <param name="json">ResultJson đã lưu.</param>
    /// <returns>Dòng kết quả hoặc null.</returns>
    public static DTO.CustomerCopyResultRowDTO? ParseRow(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;
        try
        {
            var row = System.Text.Json.JsonSerializer.Deserialize<DTO.CustomerCopyResultRowDTO>(json, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return row is { SourceCustomerId: > 0 } ? row : null;
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

    /// <summary>Số khách trùng tối đa mỗi dòng Xem trước [AI-PROPOSED trần, như hộp cảnh báo trùng của F-03-03].</summary>
    public const int MaxDuplicates = 100;

    /// <summary>Hàm làm gì: câu vượt trần (R-03-08-6).</summary>
    /// <param name="limit">CF-11 của đích.</param>
    /// <returns>Câu báo.</returns>
    public static string LimitMessage(int limit) => $"Chỉ chọn tối đa {limit} khách mỗi lần";

    /// <summary>Hàm làm gì: khoá so họ tên của tiêu chí trùng thứ ba — cắt, gộp khoảng trắng, không phân biệt hoa thường (R-03-08-10).</summary>
    /// <param name="fullName">Họ tên.</param>
    /// <returns>Khoá so.</returns>
    public static string NameKey(string? fullName) => CustomerRules.NormalizeFullName(fullName).ToUpperInvariant();

    /// <summary>
    /// Hàm làm gì: dựng hồ sơ MỚI ở khách sạn đích từ khách nguồn — CHỈ mười cột của R-03-08-18 (họ tên, giới tính, ngày sinh, quốc tịch, hạng khách đã ánh xạ, số + loại giấy tờ đi cùng nhau, điện thoại, email, địa chỉ);
    /// KHÔNG <c>Note</c>, <c>CareStaffId</c>, <c>IdDocRevision</c>, <c>IsAnonymized</c>, <c>MergedIntoId</c>, cột kiểm toán của nguồn (R-03-08-20/21). <c>HotelId</c> do ngữ cảnh đích gán khi lưu.
    /// Tham số: <paramref name="source"/> — khách nguồn; <paramref name="targetGuestClassId"/> — hạng ở đích (null khi không ánh xạ được); <paramref name="now"/> / <paramref name="userId"/> — mốc tạo.
    /// Trả về: thực thể mới. Tác dụng phụ: không.
    /// </summary>
    /// <param name="source">Khách nguồn.</param>
    /// <param name="targetGuestClassId">Hạng ở đích.</param>
    /// <param name="now">Thời điểm sao.</param>
    /// <param name="userId">Người sao.</param>
    /// <returns>Hồ sơ mới.</returns>
    public static Customer BuildCopy(Customer source, int? targetGuestClassId, DateTime now, int userId)
    {
        var card = CustomerRules.NormalizeIdentificationCard(source.IdentificationCard);
        return new Customer
        {
            FullName = source.FullName,
            Sex = source.Sex,
            Birthday = source.Birthday,
            NationalityId = source.NationalityId,
            GuestClassId = targetGuestClassId,
            IdentificationCard = card,
            IdentificationType = card is null ? null : source.IdentificationType,   // R-03-08-19: số và loại đi cùng nhau
            Phone = source.Phone,
            Email = source.Email,
            Address = source.Address,
            IsAnonymized = false,
            IdDocRevision = 0,
            MergedIntoId = null,
            CreatedDate = now,
            CreatedUser = userId,
        };
    }

    /// <summary>Hàm làm gì: dòng nhật ký K69 — khách sạn / mã nguồn, khách sạn / mã đích; KHÔNG số giấy tờ hay giá trị cá nhân (R-03-08-23).</summary>
    /// <param name="sourceHotelId">Khách sạn nguồn.</param>
    /// <param name="sourceCustomerId">Khách nguồn.</param>
    /// <param name="targetHotelId">Khách sạn đích.</param>
    /// <param name="targetCustomerId">Khách đích.</param>
    /// <returns>Dòng nhật ký.</returns>
    public static string CopyLogLine(int sourceHotelId, int sourceCustomerId, int targetHotelId, int targetCustomerId)
        => $"CopyCustomer: thêm khách bằng sao chép từ khách sạn #{sourceHotelId} khách #{sourceCustomerId} sang khách sạn #{targetHotelId} khách #{targetCustomerId}";
}
