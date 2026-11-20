-- NightAuditLog — Nhật ký đóng ngày: dòng Đóng ngày, Mở lại ngày, Sửa ngày hệ thống (MOD-11, F02, F03, F04, F05). CHỈ GHI THÊM: không sửa, không xoá qua ứng dụng (INV-01, BR-M11-005).
-- Nguồn: doc/modules/MOD-11_dong-ngay/05_du-lieu.md (kể cả đoạn cột kết quả kiểm và niêm phong, hợp đồng 0.4.10, 0.4.40) và 04_F02..F05_*.md (bảng Trường dữ liệu). Quy ước chung: A-10, A-59, A-60 (decisions.md).
-- Biến thể AUD2: chỉ CreatedDate (giờ Việt Nam UTC+7) và UserId (người thực hiện, mã người dùng của core); KHÔNG có CreatedUser, UpdatedDate, UpdatedUser, Status (OQ-M11-006, BR-M11-051). Không có ràng buộc duy nhất: một ngày có thể có nhiều dòng sau nhiều lần đóng và mở lại.
-- Action: ENightAuditAction (enums.md). Dòng mới nhất của khách sạn là dòng có Id lớn nhất của HotelId đó (BR-M11-033, BR-M11-099). Cột kết quả kiểm và niêm phong chỉ ghi ở dòng Close, trong cùng TX-08; HighWarningCount KHÔNG phải cột (tính từ CheckSummary, OQ-M11-018).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK): CK_NightAuditLog_Date, CK_NightAuditLog_Action, CK_NightAuditLog_Note, CK_NightAuditLog_PreviousDate, CK_NightAuditLog_CloseOnlyColumns, CK_NightAuditLog_SealTransactionCount; hai chỉ mục thường IX_NightAuditLog_HotelId_Id và IX_NightAuditLog_HotelId_Date cho các truy vấn BR-M11-033, BR-M11-054, BR-M11-099.
CREATE TABLE dbo.NightAuditLog (
    Id                    int             IDENTITY(1,1) NOT NULL, -- thứ tự dòng mới nhất theo Id (BR-M11-033)
    HotelId               int             NOT NULL, -- khách sạn (A-10); bất biến sau khi ghi
    Date                  datetime2       NOT NULL, -- ngày được thao tác, giờ 00:00:00 (BR-M11-003): Close = ngày vừa đóng; Reopen = ngày được mở lại (OQ-M11-002); SetDate = ngày mới N
    Action                tinyint         NOT NULL, -- ENightAuditAction: 0 Close (Đóng ngày), 1 Reopen (Mở lại ngày), 2 SetDate (Sửa ngày hệ thống); giá trị mới chỉ thêm ở cuối (CR-02)
    UserId                int             NOT NULL, -- mã người dùng của core (người bấm xác nhận); thay cho CreatedUser (AUD2)
    CreatedDate           datetime2       NOT NULL, -- thời điểm ghi, giờ Việt Nam UTC+7 (BR-M11-006)
    Note                  nvarchar(500)   NULL,     -- Close: tuỳ chọn; Reopen và SetDate: lý do bắt buộc (BR-M11-035, BR-M11-069)
    PreviousDate          date            NULL,     -- ngày hệ thống trước khi sửa; CHỈ dòng SetDate có giá trị (mục 2.3 hợp đồng, BR-M11-071)
    CheckCount            int             NULL,     -- chỉ dòng Close: số dòng kết quả kiểm đã chạy, theo cặp (mã kiểm, module) (BR-M11-085)
    WarningCount          int             NULL,     -- chỉ dòng Close: tổng số vướng Cảnh báo cần lý do, Cảnh báo và Cảnh báo cao của lần chạy có hiệu lực trong TX-08
    CheckSummary          nvarchar(max)   NULL,     -- chỉ dòng Close: các phần ngăn bằng ';', mỗi phần 'mã kiểm:mức:số vướng:số vướng theo người:lý do' (mức R, W, H; BR-M11-085)
    CheckDurationMs       int             NULL,     -- chỉ dòng Close: thời gian chạy mọi kiểm trong TX-08, mili giây
    SealTransactionCount  int             NULL,     -- chỉ dòng Close: số giao dịch có DateSystem bằng ngày vừa đóng, kể cả đảo dấu ở trang 100; không âm (BR-M11-086)
    SealRevenue           decimal(15,2)   NULL,     -- chỉ dòng Close: tổng Total của giao dịch Nature Revenue; giữ dấu lưu theo DC-09 (thường dương)
    SealPayment           decimal(15,2)   NULL,     -- chỉ dòng Close: tổng Total của giao dịch có Nature là thanh toán; giữ dấu lưu theo DC-09 (thường âm)
    SealCash              decimal(15,2)   NULL,     -- chỉ dòng Close: tổng Total của giao dịch IsCash true; số ròng, giữ dấu lưu (thường âm)
    CONSTRAINT PK_NightAuditLog PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_NightAuditLog_Date CHECK (Date = CAST(CAST(Date AS date) AS datetime2)),
    CONSTRAINT CK_NightAuditLog_Action CHECK (Action IN (0, 1, 2)),
    CONSTRAINT CK_NightAuditLog_Note CHECK (Action = 0 OR (Note IS NOT NULL AND LEN(LTRIM(RTRIM(Note))) > 0)),
    CONSTRAINT CK_NightAuditLog_PreviousDate CHECK ((Action = 2 AND PreviousDate IS NOT NULL) OR (Action <> 2 AND PreviousDate IS NULL)),
    CONSTRAINT CK_NightAuditLog_CloseOnlyColumns CHECK (Action = 0 OR (CheckCount IS NULL AND WarningCount IS NULL AND CheckSummary IS NULL AND CheckDurationMs IS NULL AND SealTransactionCount IS NULL AND SealRevenue IS NULL AND SealPayment IS NULL AND SealCash IS NULL)),
    CONSTRAINT CK_NightAuditLog_SealTransactionCount CHECK (SealTransactionCount IS NULL OR SealTransactionCount >= 0)
);
CREATE NONCLUSTERED INDEX IX_NightAuditLog_HotelId_Id ON dbo.NightAuditLog (HotelId, Id);
CREATE NONCLUSTERED INDEX IX_NightAuditLog_HotelId_Date ON dbo.NightAuditLog (HotelId, Date);
