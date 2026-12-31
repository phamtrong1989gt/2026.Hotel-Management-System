namespace App.Modules.PMS.Application.HotelLink;

/// <summary>Kết quả một lệnh Hotel Link. Bộ gọi không ném lỗi ra ngoài (trừ huỷ): hỏng thì <see cref="Error"/> nêu loại.</summary>
public sealed record HotelLinkResult<T>
{
    public T? Data { get; init; }

    public HotelLinkErrorKind? Error { get; init; }

    /// <summary>Lý do (câu của Hotel Link hoặc mô tả kỹ thuật) — ĐÃ che.</summary>
    public string? Message { get; init; }

    /// <summary>Lỗi do tài khoản API chung của máy chủ bị từ chối (không phải khoá của khách sạn).</summary>
    public bool AccountRejected { get; init; }

    /// <summary>Hotel Link có trả lời lệnh và nói <c>result = false</c>.</summary>
    public bool Refused { get; init; }

    /// <summary>Thân gửi đi, ĐÃ che — để ghi nhật ký.</summary>
    public string? RequestPayload { get; init; }

    /// <summary>Thân nhận về, ĐÃ che — để ghi nhật ký.</summary>
    public string? ResponsePayload { get; init; }

    public bool Ok => Error is null;
}
