-- Payment — Hình thức thanh toán (nhãn tham khảo, D15, BR-M01-029) (MOD-01, M01-F07). Dùng chung, KHÔNG có HotelId (BR-M01-015, A-10).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F07_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất vĩnh viễn của Code và Name, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (BR-M01-002, BR-M01-004): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.Payment (
    Id            int            IDENTITY(1,1) NOT NULL,
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(200)  NOT NULL,
    Status        bit            NOT NULL CONSTRAINT DF_Payment_Status DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (dữ liệu nạp), A-59
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_Payment PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Payment_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Payment_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Payment_Code ON dbo.Payment (Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Payment_Name ON dbo.Payment (Name);

-- Dữ liệu khởi tạo (D88, XF-01 bước 1, CR-10; BR-M01-034, BR-M01-036, BR-M01-049): ba hình thức.
-- Mỗi dòng nạp MỘT lần: ghi SeedLedger cùng giao dịch với bản ghi. Thứ tự nạp quyết định Id tăng dần. Chạy lại / nâng cấp thêm dòng: script riêng ở scripts/sql (tra SeedLedger trước khi tạo).
INSERT INTO dbo.Payment (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'TIEN_MAT', N'Tiền mặt', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.Payment (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'CHUYEN_KHOAN', N'Chuyển khoản', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.Payment (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'THE', N'Thẻ', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Payment', N'TIEN_MAT', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Payment', N'CHUYEN_KHOAN', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Payment', N'THE', DATEADD(HOUR, 7, SYSUTCDATETIME()));
