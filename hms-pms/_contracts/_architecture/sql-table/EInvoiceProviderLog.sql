-- EInvoiceProviderLog — Nhật ký gọi nhà cung cấp hoá đơn: mỗi lần ứng dụng gọi API của nhà cung cấp cho một hoá đơn ghi đúng một dòng, thành công hay lỗi (MOD-09, F06 tra cứu; ghi bởi F01 xem trước nháp, F02 ký và phát hành, F03 điều chỉnh, thay thế, huỷ).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F06_*.md (bảng Trường dữ liệu); BR-M09-004, BR-M09-013, BR-M09-015, BR-M09-134. Enum: Action = EInvoiceProviderLogAction (enums.md). Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể AUD2 (05_du-lieu.md): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. CHỈ GHI THÊM, KHÔNG BAO GIỜ sửa hay xoá (BR-M09-004). Không có ràng buộc duy nhất. Từ điển dữ liệu cũ chỉ có CreatedDate; CreatedUser, RequestId, AttemptNo, HotelId do SRS bổ sung [LỆCH: OQ-M09-020, còn mở].
-- Payload lưu NGUYÊN văn nội dung gửi và nhận, kể cả số giấy tờ người mua, khoá, mật khẩu, token khi có trong nội dung (D90, BR-M09-013) — KHÔNG mã hoá, KHÔNG che; giữ tới hết CF-09, chưa có tác vụ dọn hai cột này (BR-M09-015, OQ-M09-019, chờ pháp chế).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceProviderLog_Action, CK_EInvoiceProviderLog_AttemptNo, CK_EInvoiceProviderLog_RequestPayload; hai chỉ mục thường IX_EInvoiceProviderLog_*.
CREATE TABLE dbo.EInvoiceProviderLog (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của hoá đơn, bất biến (BR-M09-001)
    EInvoiceId                    int             NOT NULL, -- hoá đơn gọi nhà cung cấp (EInvoice); không khoá ngoại; Kiểm tra kết nối không gắn hoá đơn nên KHÔNG ghi dòng này (BR-M09-013, BR-M09-118)
    Action                        tinyint         NOT NULL, -- EInvoiceProviderLogAction: 0 Create, 1 Sign, 2 Send, 3 Cancel, 4 Adjust, 5 Replace, 6 Query, 7 PreviewDraft (xem trước hoá đơn nháp), 8 ViewIssued (xem hoá đơn đã phát hành); giá trị mới chỉ thêm ở cuối (CR-02)
    RequestId                     nvarchar(50)    NULL,     -- bằng EInvoice.IssueRequestId khi có (BR-M09-013, BR-M09-046); khác RequestId của DC-08
    AttemptNo                     int             NULL,     -- thứ tự lần gọi của hoá đơn, từ 1 (BR-M09-013)
    RequestPayload                nvarchar(max)   NULL,     -- nội dung gửi nguyên văn; để trống ở Action 7 và 8 (BR-M09-013, BR-M09-134)
    ResponsePayload               nvarchar(max)   NULL,     -- nội dung nhận nguyên văn; ở Action 7 và 8 chỉ có dòng tóm tắt, không có nội dung file (BR-M09-013, BR-M09-134)
    IsSuccess                     bit             NOT NULL, -- true là nhà cung cấp trả thành công (BR-M09-013)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm gọi, giờ Việt Nam UTC+7; chỉ ghi thêm
    CreatedUser                   int             NOT NULL, -- người bấm nút dẫn tới cuộc gọi; 0 = Hệ thống (A-59)
    CONSTRAINT PK_EInvoiceProviderLog PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceProviderLog_Action CHECK (Action IN (0, 1, 2, 3, 4, 5, 6, 7, 8)),
    CONSTRAINT CK_EInvoiceProviderLog_AttemptNo CHECK (AttemptNo IS NULL OR AttemptNo >= 1),
    CONSTRAINT CK_EInvoiceProviderLog_RequestPayload CHECK (Action NOT IN (7, 8) OR RequestPayload IS NULL) -- BR-M09-134: xem file không lưu nội dung gửi
);
CREATE NONCLUSTERED INDEX IX_EInvoiceProviderLog_EInvoiceId_CreatedDate ON dbo.EInvoiceProviderLog (EInvoiceId, CreatedDate); -- nhật ký của một hoá đơn; dòng log đầu tiên mang RequestId để tính hết hạn khoá chống trùng (BR-M09-086, BR-M09-122) ◐
CREATE NONCLUSTERED INDEX IX_EInvoiceProviderLog_HotelId_CreatedDate ON dbo.EInvoiceProviderLog (HotelId, CreatedDate); -- thẻ Nhật ký nhà cung cấp: bộ lọc khoảng ngày, Hành động, Kết quả theo khách sạn (M09-F06-VIEW_LOG) ◐
