/* =====================================================================
   schema.current.sql — Property Management System: SCHEMA HIEN HANH cua 7 bang nghiep vu (schema dbo)
   TEP SINH TU DONG tu _contracts/_architecture/sql-table/<Bang>.sql bang scripts/sql-table/build-install-script.mjs — KHONG sua tay; sua tep bang roi chay lai.
   - KHONG tao FOREIGN KEY (khoa ngoai ngam dinh). Chay MOT LAN tren DB MOI, collation khuyen nghi Vietnamese_100_CI_AS:
       sqlcmd -S <server> -d <db> -E -C -I -b -f 65001 -i schema.current.sql
   - Toan bo DDL nam trong MOT transaction voi XACT_ABORT ON.
   ===================================================================== */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO
-- Guard: chi chay 1 lan. Da co bang thi dung han.
IF OBJECT_ID(N'dbo.SeedLedger', N'U') IS NOT NULL OR OBJECT_ID(N'dbo.GuestClass', N'U') IS NOT NULL
BEGIN
    RAISERROR(N'Schema Property Management System da ton tai: dung. Thay doi ve sau viet script migration rieng.', 16, 1);
    SET NOEXEC ON;
END;
IF CONVERT(sysname, DATABASEPROPERTYEX(DB_NAME(), 'Collation')) NOT LIKE N'Vietnamese%'
    PRINT N'Canh bao: collation DB khong phai Vietnamese_100_*.';
GO
BEGIN TRANSACTION;

-- SeedLedger — sổ dữ liệu khởi tạo đã nạp (MOD-01, BR-M01-049). Bảng NỘI BỘ: không màn hình, không khung nhìn, không HotelId, không bốn cột kiểm toán.
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md. Ghi một dòng cho MỖI dòng khởi tạo đã nạp (cùng giao dịch với bản ghi); dòng đã có KHÔNG bao giờ nạp lại, dù bản ghi đã bị xoá hoặc đổi Code và Name.
-- CatalogTable: chỉ bốn danh mục có dữ liệu khởi tạo ở PMS (Nationality do SSO đồng bộ nên KHÔNG nạp và không có dòng ở đây — A-58).
-- Khoá chính (CatalogTable, SeedKey) so sánh KHÔNG phân biệt hoa thường theo collation CSDL (BR-M01-049, INV-10).
CREATE TABLE dbo.SeedLedger (
    CatalogTable  nvarchar(50)   NOT NULL,
    SeedKey       nvarchar(50)   NOT NULL,   -- Code của dòng khởi tạo
    SeededAt      datetime2      NOT NULL,
    CONSTRAINT PK_SeedLedger PRIMARY KEY CLUSTERED (CatalogTable, SeedKey),
    CONSTRAINT CK_SeedLedger_CatalogTable CHECK (CatalogTable IN (N'GuestClass', N'Unit', N'BookingStatus', N'Payment'))
);

-- GuestClass — Hạng khách (MOD-01, M01-F02). Dùng chung, KHÔNG có HotelId (BR-M01-015, A-10).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất vĩnh viễn của Code và Name, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (BR-M01-002, BR-M01-004): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.GuestClass (
    Id            int            IDENTITY(1,1) NOT NULL,
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(200)  NOT NULL,
    Note          nvarchar(2000) NULL,   -- BR-M01-019
    IsHighlighted bit            NOT NULL CONSTRAINT DF_GuestClass_IsHighlighted DEFAULT (0),   -- cờ nổi bật, công bố qua VW-10 (BR-M01-021)
    Status        bit            NOT NULL CONSTRAINT DF_GuestClass_Status DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (dữ liệu nạp), A-59
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_GuestClass PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_GuestClass_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_GuestClass_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_GuestClass_Code ON dbo.GuestClass (Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_GuestClass_Name ON dbo.GuestClass (Name);

-- Dữ liệu khởi tạo (D88, XF-01 bước 1, CR-10; BR-M01-034, BR-M01-036, BR-M01-049): ba hạng, BR-M01-046.
-- Mỗi dòng nạp MỘT lần: ghi SeedLedger cùng giao dịch với bản ghi. Thứ tự nạp quyết định Id tăng dần. Chạy lại / nâng cấp thêm dòng: script riêng ở scripts/sql (tra SeedLedger trước khi tạo).
INSERT INTO dbo.GuestClass (Code, Name, IsHighlighted, Status, CreatedDate, CreatedUser) VALUES (N'THUONG', N'Thường', 0, 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.GuestClass (Code, Name, IsHighlighted, Status, CreatedDate, CreatedUser) VALUES (N'VIP', N'VIP', 1, 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.GuestClass (Code, Name, IsHighlighted, Status, CreatedDate, CreatedUser) VALUES (N'VVIP', N'VVIP', 1, 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'GuestClass', N'THUONG', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'GuestClass', N'VIP', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'GuestClass', N'VVIP', DATEADD(HOUR, 7, SYSUTCDATETIME()));

-- Unit — Đơn vị tính (MOD-01, M01-F03). Dùng chung, KHÔNG có HotelId (BR-M01-015, A-10).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F03_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất vĩnh viễn của Code và Name, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (BR-M01-002, BR-M01-004): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.Unit (
    Id            int            IDENTITY(1,1) NOT NULL,
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(100)  NOT NULL,
    Status        bit            NOT NULL CONSTRAINT DF_Unit_Status DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (dữ liệu nạp), A-59
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_Unit PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Unit_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Unit_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Unit_Code ON dbo.Unit (Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Unit_Name ON dbo.Unit (Name);

-- Dữ liệu khởi tạo (D88, XF-01 bước 1, CR-10; BR-M01-034, BR-M01-036, BR-M01-049): sáu đơn vị.
-- Mỗi dòng nạp MỘT lần: ghi SeedLedger cùng giao dịch với bản ghi. Thứ tự nạp quyết định Id tăng dần. Chạy lại / nâng cấp thêm dòng: script riêng ở scripts/sql (tra SeedLedger trước khi tạo).
INSERT INTO dbo.Unit (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'CAI', N'Cái', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.Unit (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'CHAI', N'Chai', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.Unit (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'LON', N'Lon', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.Unit (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'DEM', N'Đêm', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.Unit (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'GIO', N'Giờ', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.Unit (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'PHAN', N'Phần', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'CAI', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'CHAI', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'LON', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'DEM', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'GIO', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'Unit', N'PHAN', DATEADD(HOUR, 7, SYSUTCDATETIME()));

-- BookingStatus — Nguồn đặt phòng (nhãn tham khảo, không điều khiển logic, BR-M01-024) (MOD-01, M01-F04). Dùng chung, KHÔNG có HotelId (BR-M01-015, A-10).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất vĩnh viễn của Code và Name, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (BR-M01-002, BR-M01-004): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.BookingStatus (
    Id            int            IDENTITY(1,1) NOT NULL,
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(200)  NOT NULL,
    Status        bit            NOT NULL CONSTRAINT DF_BookingStatus_Status DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (dữ liệu nạp), A-59
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_BookingStatus PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_BookingStatus_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_BookingStatus_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_BookingStatus_Code ON dbo.BookingStatus (Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_BookingStatus_Name ON dbo.BookingStatus (Name);

-- Dữ liệu khởi tạo (D88, XF-01 bước 1, CR-10; BR-M01-034, BR-M01-036, BR-M01-049): bốn nguồn.
-- Mỗi dòng nạp MỘT lần: ghi SeedLedger cùng giao dịch với bản ghi. Thứ tự nạp quyết định Id tăng dần. Chạy lại / nâng cấp thêm dòng: script riêng ở scripts/sql (tra SeedLedger trước khi tạo).
INSERT INTO dbo.BookingStatus (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'TRUC_TIEP', N'Trực tiếp', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.BookingStatus (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'DIEN_THOAI', N'Điện thoại', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.BookingStatus (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'WEBSITE', N'Website', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.BookingStatus (Code, Name, Status, CreatedDate, CreatedUser) VALUES (N'OTA', N'OTA', 1, DATEADD(HOUR, 7, SYSUTCDATETIME()), 0);
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'BookingStatus', N'TRUC_TIEP', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'BookingStatus', N'DIEN_THOAI', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'BookingStatus', N'WEBSITE', DATEADD(HOUR, 7, SYSUTCDATETIME()));
INSERT INTO dbo.SeedLedger (CatalogTable, SeedKey, SeededAt) VALUES (N'BookingStatus', N'OTA', DATEADD(HOUR, 7, SYSUTCDATETIME()));

-- AdvancedNote — Ghi chú nâng cao (MOD-01, M01-F05). Dùng chung, KHÔNG có HotelId (BR-M01-015, A-10).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F05_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất vĩnh viễn của Code và Name, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (BR-M01-002, BR-M01-004): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.AdvancedNote (
    Id            int            IDENTITY(1,1) NOT NULL,
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(200)  NOT NULL,
    Type          tinyint        NULL,   -- EAdvancedNoteType (enums.md): trống; 0 GuestFacing; 1 InternalOnly (BR-M01-026)
    Status        bit            NOT NULL CONSTRAINT DF_AdvancedNote_Status DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (dữ liệu nạp), A-59
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_AdvancedNote PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_AdvancedNote_Type CHECK (Type IS NULL OR Type IN (0, 1)),
    CONSTRAINT CK_AdvancedNote_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_AdvancedNote_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_AdvancedNote_Code ON dbo.AdvancedNote (Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_AdvancedNote_Name ON dbo.AdvancedNote (Name);

-- Không có dữ liệu khởi tạo (quản trị viên tự tạo).

-- ComplaintCategory — Loại khiếu nại (MOD-01, M01-F06). Dùng chung, KHÔNG có HotelId (BR-M01-015, A-10).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F06_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất vĩnh viễn của Code và Name, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng (BR-M01-002, BR-M01-004): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.ComplaintCategory (
    Id            int            IDENTITY(1,1) NOT NULL,
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(200)  NOT NULL,
    Status        bit            NOT NULL CONSTRAINT DF_ComplaintCategory_Status DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (dữ liệu nạp), A-59
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_ComplaintCategory PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ComplaintCategory_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_ComplaintCategory_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ComplaintCategory_Code ON dbo.ComplaintCategory (Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_ComplaintCategory_Name ON dbo.ComplaintCategory (Name);

-- Không có dữ liệu khởi tạo (BR-M01-041: chưa có loại Sử dụng thì MOD-13 chưa ghi được khiếu nại).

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

COMMIT TRANSACTION;
GO
SET NOEXEC OFF;
GO
