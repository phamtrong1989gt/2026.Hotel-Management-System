/* =====================================================================
   schema.current.sql — Property Management System: SCHEMA HIEN HANH cua 94 bang nghiep vu (schema dbo)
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

-- Dev chốt 2026-11-26: sáu danh mục MOD-01 theo KHÁCH SẠN nên script cài đặt KHÔNG còn nạp dòng khởi tạo (chưa có khách sạn) ⇒ KHÔNG ghi sổ ở đây.
-- «Khách sạn mới tự tạo danh mục mặc định» làm SAU; lượt đó quyết DDL bảng này (đề xuất: thêm HotelId, khoá chính (HotelId, CatalogTable, SeedKey) — khoá hiện tại chỉ đủ cho một khách sạn).

-- GuestClass — Hạng khách (MOD-01, M01-F02). Theo khách sạn: HotelId bắt buộc, bất biến sau khi tạo, không khoá ngoại (dev chốt 2026-11-26, thay BR-M01-015 và phần danh mục của A-10; A-60).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất theo khách sạn, vĩnh viễn, tính cả Ngừng sử dụng: (HotelId, Code), (HotelId, Name), không phân biệt hoa thường (BR-M01-002, BR-M01-004; phạm vi duy nhất đổi thành theo khách sạn: dev chốt 2026-11-26): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.GuestClass (
    Id            int            IDENTITY(1,1) NOT NULL,
    HotelId       int            NOT NULL,   -- khách sạn (dev chốt 2026-11-26); bắt buộc, bất biến sau khi tạo, không khoá ngoại (A-60)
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
CREATE UNIQUE NONCLUSTERED INDEX UX_GuestClass_HotelId_Code ON dbo.GuestClass (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_GuestClass_HotelId_Name ON dbo.GuestClass (HotelId, Name);

-- KHÔNG có dữ liệu khởi tạo ở tệp này: lúc cài đặt chưa có khách sạn nên không biết HotelId (dev chốt 2026-11-26). Khách sạn MỚI được nạp danh mục chuẩn khi tạo (A-107): HotelDefaultsHotelCreatedHandler + HotelStandardCatalog.GuestClasses (8 dòng — danh sách đầy đủ ở mã).
-- Các dòng khởi tạo của SRS (D88; BR-M01-046) dưới đây là PHẦN ĐẦU của bộ chuẩn A-107, theo thứ tự nạp; cả ba dòng Status = 1, Note trống:
--   1. Code THUONG, Name "Thường", IsHighlighted 0
--   2. Code VIP,    Name "VIP",    IsHighlighted 1
--   3. Code VVIP,   Name "VVIP",   IsHighlighted 1

-- Unit — Đơn vị tính (MOD-01, M01-F03). Theo khách sạn: HotelId bắt buộc, bất biến sau khi tạo, không khoá ngoại (dev chốt 2026-11-26, thay BR-M01-015 và phần danh mục của A-10; A-60).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F03_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất theo khách sạn, vĩnh viễn, tính cả Ngừng sử dụng: (HotelId, Code), (HotelId, Name), không phân biệt hoa thường (BR-M01-002, BR-M01-004; phạm vi duy nhất đổi thành theo khách sạn: dev chốt 2026-11-26): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.Unit (
    Id            int            IDENTITY(1,1) NOT NULL,
    HotelId       int            NOT NULL,   -- khách sạn (dev chốt 2026-11-26); bắt buộc, bất biến sau khi tạo, không khoá ngoại (A-60)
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
CREATE UNIQUE NONCLUSTERED INDEX UX_Unit_HotelId_Code ON dbo.Unit (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Unit_HotelId_Name ON dbo.Unit (HotelId, Name);

-- KHÔNG có dữ liệu khởi tạo ở tệp này: lúc cài đặt chưa có khách sạn nên không biết HotelId (dev chốt 2026-11-26). Khách sạn MỚI được nạp danh mục chuẩn khi tạo (A-107): HotelDefaultsHotelCreatedHandler + HotelStandardCatalog.Units (19 dòng — danh sách đầy đủ ở mã).
-- Các dòng khởi tạo của SRS (D88; BR-M01-034, 06_tich-hop.md) dưới đây là PHẦN ĐẦU của bộ chuẩn A-107, theo thứ tự nạp; cả sáu dòng Status = 1:
--   1. Code CAI,  Name "Cái"
--   2. Code CHAI, Name "Chai"
--   3. Code LON,  Name "Lon"
--   4. Code DEM,  Name "Đêm"
--   5. Code GIO,  Name "Giờ"
--   6. Code PHAN, Name "Phần"

-- BookingStatus — Nguồn đặt phòng (nhãn tham khảo, không điều khiển logic, BR-M01-024) (MOD-01, M01-F04). Theo khách sạn: HotelId bắt buộc, bất biến sau khi tạo, không khoá ngoại (dev chốt 2026-11-26, thay BR-M01-015 và phần danh mục của A-10; A-60).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất theo khách sạn, vĩnh viễn, tính cả Ngừng sử dụng: (HotelId, Code), (HotelId, Name), không phân biệt hoa thường (BR-M01-002, BR-M01-004; phạm vi duy nhất đổi thành theo khách sạn: dev chốt 2026-11-26): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.BookingStatus (
    Id            int            IDENTITY(1,1) NOT NULL,
    HotelId       int            NOT NULL,   -- khách sạn (dev chốt 2026-11-26); bắt buộc, bất biến sau khi tạo, không khoá ngoại (A-60)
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
CREATE UNIQUE NONCLUSTERED INDEX UX_BookingStatus_HotelId_Code ON dbo.BookingStatus (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_BookingStatus_HotelId_Name ON dbo.BookingStatus (HotelId, Name);

-- KHÔNG có dữ liệu khởi tạo ở tệp này: lúc cài đặt chưa có khách sạn nên không biết HotelId (dev chốt 2026-11-26). Khách sạn MỚI được nạp danh mục chuẩn khi tạo (A-107): HotelDefaultsHotelCreatedHandler + HotelStandardCatalog.BookingSources (14 dòng — danh sách đầy đủ ở mã).
-- Các dòng khởi tạo của SRS (D88; BR-M01-034, 06_tich-hop.md) dưới đây là PHẦN ĐẦU của bộ chuẩn A-107, theo thứ tự nạp; cả bốn dòng Status = 1:
--   1. Code TRUC_TIEP,  Name "Trực tiếp"
--   2. Code DIEN_THOAI, Name "Điện thoại"
--   3. Code WEBSITE,    Name "Website"
--   4. Code OTA,        Name "OTA"

-- AdvancedNote — Ghi chú nâng cao (MOD-01, M01-F05). Theo khách sạn: HotelId bắt buộc, bất biến sau khi tạo, không khoá ngoại (dev chốt 2026-11-26, thay BR-M01-015 và phần danh mục của A-10; A-60).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F05_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất theo khách sạn, vĩnh viễn, tính cả Ngừng sử dụng: (HotelId, Code), (HotelId, Name), không phân biệt hoa thường (BR-M01-002, BR-M01-004; phạm vi duy nhất đổi thành theo khách sạn: dev chốt 2026-11-26): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.AdvancedNote (
    Id            int            IDENTITY(1,1) NOT NULL,
    HotelId       int            NOT NULL,   -- khách sạn (dev chốt 2026-11-26); bắt buộc, bất biến sau khi tạo, không khoá ngoại (A-60)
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
CREATE UNIQUE NONCLUSTERED INDEX UX_AdvancedNote_HotelId_Code ON dbo.AdvancedNote (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_AdvancedNote_HotelId_Name ON dbo.AdvancedNote (HotelId, Name);

-- Không có dữ liệu khởi tạo (quản trị viên tự tạo).

-- ComplaintCategory — Loại khiếu nại (MOD-01, M01-F06). Theo khách sạn: HotelId bắt buộc, bất biến sau khi tạo, không khoá ngoại (dev chốt 2026-11-26, thay BR-M01-015 và phần danh mục của A-10; A-60).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F06_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất theo khách sạn, vĩnh viễn, tính cả Ngừng sử dụng: (HotelId, Code), (HotelId, Name), không phân biệt hoa thường (BR-M01-002, BR-M01-004; phạm vi duy nhất đổi thành theo khách sạn: dev chốt 2026-11-26): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.ComplaintCategory (
    Id            int            IDENTITY(1,1) NOT NULL,
    HotelId       int            NOT NULL,   -- khách sạn (dev chốt 2026-11-26); bắt buộc, bất biến sau khi tạo, không khoá ngoại (A-60)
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
CREATE UNIQUE NONCLUSTERED INDEX UX_ComplaintCategory_HotelId_Code ON dbo.ComplaintCategory (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_ComplaintCategory_HotelId_Name ON dbo.ComplaintCategory (HotelId, Name);

-- Không có dữ liệu khởi tạo (BR-M01-041: chưa có loại Sử dụng thì MOD-13 chưa ghi được khiếu nại).

-- Payment — Hình thức thanh toán (nhãn tham khảo, D15, BR-M01-029) (MOD-01, M01-F07). Theo khách sạn: HotelId bắt buộc, bất biến sau khi tạo, không khoá ngoại (dev chốt 2026-11-26, thay BR-M01-015 và phần danh mục của A-10; A-60).
-- Nguồn: doc/modules/MOD-01_danh-muc-dung-chung/05_du-lieu.md và 04_F07_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất theo khách sạn, vĩnh viễn, tính cả Ngừng sử dụng: (HotelId, Code), (HotelId, Name), không phân biệt hoa thường (BR-M01-002, BR-M01-004; phạm vi duy nhất đổi thành theo khách sạn: dev chốt 2026-11-26): chỉ mục duy nhất THƯỜNG, không lọc theo Status; so hoa thường theo collation CSDL (_config.json).
-- Máy chủ vẫn bỏ khoảng trắng đầu/cuối và kiểm tập ký tự của Code (BR-M01-047, BR-M01-048); CHECK dưới đây chỉ là lưới an toàn.
CREATE TABLE dbo.Payment (
    Id            int            IDENTITY(1,1) NOT NULL,
    HotelId       int            NOT NULL,   -- khách sạn (dev chốt 2026-11-26); bắt buộc, bất biến sau khi tạo, không khoá ngoại (A-60)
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
CREATE UNIQUE NONCLUSTERED INDEX UX_Payment_HotelId_Code ON dbo.Payment (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Payment_HotelId_Name ON dbo.Payment (HotelId, Name);

-- KHÔNG có dữ liệu khởi tạo ở tệp này: lúc cài đặt chưa có khách sạn nên không biết HotelId (dev chốt 2026-11-26). Khách sạn MỚI được nạp danh mục chuẩn khi tạo (A-107): HotelDefaultsHotelCreatedHandler + HotelStandardCatalog.PaymentMethods (8 dòng — danh sách đầy đủ ở mã).
-- Các dòng khởi tạo của SRS (D88; BR-M01-034, 06_tich-hop.md) dưới đây là PHẦN ĐẦU của bộ chuẩn A-107, theo thứ tự nạp; cả ba dòng Status = 1:
--   1. Code TIEN_MAT,     Name "Tiền mặt"
--   2. Code CHUYEN_KHOAN, Name "Chuyển khoản"
--   3. Code THE,          Name "Thẻ"

-- Hotel — Khách sạn (MOD-02, F01).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- KHÔNG có HotelId, KHÔNG có cột múi giờ, KHÔNG có thao tác xoá (GAP-35). Code = mã Department (hiển thị / nhập liệu); khách sạn ↔ đơn vị nối bằng `DepartmentMappingId` = `adm.Department.Id`, không khoá ngoại (A-83, thay A-57 mục 1); HotelId của request SUY từ đây; Code và Name duy nhất toàn hệ thống, vĩnh viễn (BR-M02-005..008).
-- Tham số vận hành (13 cột): khoảng giá trị còn [CẦN XÁC NHẬN] (OQ-M02-027, OQ-M02-037, OQ-M02-035) nên KHÔNG đặt CHECK khoảng ở DB; máy chủ kiểm (BR-M02-091, BR-M02-093, BR-M02-151). Khoảng theo SRS ghi cạnh từng cột.
-- Cột "trống đọc là X" theo SRS (CR-01) cho phép NULL và có DEFAULT; DefaultTaxRate / DefaultServiceCharge do mã đặt khi tạo khách sạn (10 và 5), nên không có DEFAULT ở DB.
CREATE TABLE dbo.Hotel (
    Id                            int             IDENTITY(1,1) NOT NULL,
    Code                          nvarchar(50)    NOT NULL, -- = mã Department (A-57)
    DepartmentMappingId           int             NOT NULL, -- Id của Department ở lõi (adm.Department.Id), KHÔNG khoá ngoại; mỗi đơn vị gắn đúng một khách sạn; HotelId của request suy từ cột này (A-83)
    Name                          nvarchar(200)   NOT NULL,
    TaxCode                       nvarchar(50)    NOT NULL,
    Address                       nvarchar(1000)  NULL,
    Phone                         nvarchar(20)    NULL,
    Email                         nvarchar(100)   NULL,
    Fax                           nvarchar(100)   NULL,
    CompanyName                   nvarchar(200)   NULL,
    CompanyReportTitle1           nvarchar(200)   NULL,
    CompanyReportTitle2           nvarchar(200)   NULL,
    Logo                          nvarchar(200)   NULL, -- CŨ (đường dẫn tệp): form KHÔNG còn nhập, giữ nguyên giá trị đã có để hợp đồng API cũ vẫn đọc được; ảnh logo mới nằm ở LogoImage (OQ-M02-009 đóng 2026-12-21)
    LogoImage                     nvarchar(max)   NULL, -- ảnh logo nhúng `data:image/png;base64,…` hoặc `data:image/jpeg;base64,…` (≤ 100.000 ký tự ≈ 75 KB; chữ ký tệp PNG / JPEG khớp loại); trống = không có logo. Máy chủ kiểm khi lưu (R-02-01-9), KHÔNG CHECK ở DB. Danh sách KHÔNG đọc cột này. Thêm bằng scripts/sql/2026-12-21_hotel-logo-image.sql (dev chốt 2026-12-21)
    SettingCheckInTime            varchar(10)     NOT NULL, -- HH:mm 24 giờ, giờ chuẩn nhận phòng (CF-07), không có mặc định
    SettingCheckOutTime           varchar(10)     NOT NULL, -- HH:mm 24 giờ, giờ chuẩn trả phòng (CF-07), không có mặc định
    MinutesBlock                  int             NOT NULL CONSTRAINT DF_Hotel_MinutesBlock DEFAULT (10), -- phút ân hạn 0..60 (BR-M02-018)
    MaxRoomsPerReservation        int             NOT NULL CONSTRAINT DF_Hotel_MaxRoomsPerReservation DEFAULT (100), -- CF-10: 1..500
    BatchChunkSize                int             NOT NULL CONSTRAINT DF_Hotel_BatchChunkSize DEFAULT (50), -- CF-11: 10..100
    GateCheckTimeoutSeconds       int             NOT NULL CONSTRAINT DF_Hotel_GateCheckTimeoutSeconds DEFAULT (15), -- CF-12: 5..120 giây
    GuestImportFileRetentionHours int             NOT NULL CONSTRAINT DF_Hotel_GuestImportFileRetentionHours DEFAULT (24), -- CF-15: 1..72 giờ
    OverbookingLimit              int             NULL, -- CF-16: 0..9999; trống = không giới hạn, 0 = không cho đặt vượt tồn
    CleaningBufferMinutes         int             NOT NULL CONSTRAINT DF_Hotel_CleaningBufferMinutes DEFAULT (0), -- CF-17: 0..240 phút
    ResetHousekeepingOnDayClose   bit             NOT NULL CONSTRAINT DF_Hotel_ResetHousekeepingOnDayClose DEFAULT (1), -- CF-27: mặc định Bật (D93)
    CompensationRequiresComplaint bit             NULL CONSTRAINT DF_Hotel_CompensationRequiresComplaint DEFAULT (0), -- CF-29: trống đọc là Tắt
    ReopenDayWithinHours          int             NULL CONSTRAINT DF_Hotel_ReopenDayWithinHours DEFAULT (0), -- CF-30: 0..8760 giờ; 0 = không cho Mở lại ngày; trống = không giới hạn
    GateRunTimeoutSeconds         int             NULL CONSTRAINT DF_Hotel_GateRunTimeoutSeconds DEFAULT (60), -- CF-31: 5..295 giây, không nhỏ hơn CF-12; trống đọc là 60
    DataScanMaxDays               int             NULL CONSTRAINT DF_Hotel_DataScanMaxDays DEFAULT (31), -- CF-32: 1..366 ngày; trống đọc là 31
    CheckInUndoWithinMinutes      int             NULL CONSTRAINT DF_Hotel_CheckInUndoWithinMinutes DEFAULT (15), -- CF-48: 1..1440 phút; trống đọc là 15
    BookingTerms                  nvarchar(2000)  NULL, -- CF-49: trống = không in
    ReservationRetentionYears     int             NULL CONSTRAINT DF_Hotel_ReservationRetentionYears DEFAULT (10), -- CF-28: 1..50 năm; trống đọc là 10 (BR-M02-155)
    ChannelSyncEnabled            bit             NULL CONSTRAINT DF_Hotel_ChannelSyncEnabled DEFAULT (0), -- CF-33: chỉ đổi bằng M02-F01-SETTING_EDIT; trống đọc là Tắt
    ChannelSyncChangedAt          datetime2       NULL, -- giờ Việt Nam của lần đổi ChannelSyncEnabled gần nhất; hệ thống ghi
    DefaultServiceCharge          decimal(5,3)    NULL, -- CF-42: phần trăm 0..100; thuộc mức Sử dụng của TaxAndServiceCharge cùng khách sạn (BR-M02-136)
    DefaultTaxRate                decimal(5,3)    NULL, -- CF-42: chỉ 0, 5, 8, 10 (D92, BR-M02-163)
    Status                        bit             NOT NULL CONSTRAINT DF_Hotel_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Hotel PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Hotel_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Hotel_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Hotel_CheckInTime CHECK (SettingCheckInTime LIKE '[0-2][0-9]:[0-5][0-9]' AND LEFT(SettingCheckInTime, 2) <= '23'),
    CONSTRAINT CK_Hotel_CheckOutTime CHECK (SettingCheckOutTime LIKE '[0-2][0-9]:[0-5][0-9]' AND LEFT(SettingCheckOutTime, 2) <= '23'),
    CONSTRAINT CK_Hotel_MinutesBlock CHECK (MinutesBlock BETWEEN 0 AND 60),
    CONSTRAINT CK_Hotel_DefaultTaxRate CHECK (DefaultTaxRate IS NULL OR DefaultTaxRate IN (0, 5, 8, 10)),
    CONSTRAINT CK_Hotel_DefaultServiceCharge CHECK (DefaultServiceCharge IS NULL OR DefaultServiceCharge BETWEEN 0 AND 100)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Hotel_Code ON dbo.Hotel (Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Hotel_DepartmentMappingId ON dbo.Hotel (DepartmentMappingId);
CREATE UNIQUE NONCLUSTERED INDEX UX_Hotel_Name ON dbo.Hotel (Name);

-- Zone — Khu vực (MOD-02, F02).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất theo khách sạn, vĩnh viễn, tính cả Ngừng sử dụng: (HotelId, Code), (HotelId, Name). Type: EZoneType (enums.md); chỉ Type 0 (Hotel) hiện trên sơ đồ phòng.
CREATE TABLE dbo.Zone (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    Type                          tinyint         NOT NULL CONSTRAINT DF_Zone_Type DEFAULT (3), -- EZoneType: 0 Hotel, 1 Kitchen, 2 SPA, 3 Other
    Status                        bit             NOT NULL CONSTRAINT DF_Zone_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Zone PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Zone_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Zone_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Zone_Type CHECK (Type IN (0, 1, 2, 3))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Zone_HotelId_Code ON dbo.Zone (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Zone_HotelId_Name ON dbo.Zone (HotelId, Name);

-- Floor — Tầng (MOD-02, F03).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F03_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Name duy nhất theo (HotelId, ZoneId) (INV-10, BR-M02-095); Code duy nhất theo HotelId (OQ-M02-028). Không có Type. ZoneId cùng HotelId (kiểm ở máy chủ, BR-M02-003).
CREATE TABLE dbo.Floor (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    ZoneId                        int             NOT NULL, -- tham chiếu Zone cùng khách sạn (không khoá ngoại)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    [Order]                       int             NOT NULL, -- 0..9999, không bắt buộc duy nhất
    Status                        bit             NOT NULL CONSTRAINT DF_Floor_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Floor PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Floor_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Floor_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Floor_Order CHECK ([Order] BETWEEN 0 AND 9999)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Floor_HotelId_Code ON dbo.Floor (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Floor_HotelId_ZoneId_Name ON dbo.Floor (HotelId, ZoneId, Name);
CREATE NONCLUSTERED INDEX IX_Floor_ZoneId ON dbo.Floor (ZoneId);

-- RoomType — Loại phòng (MOD-02, F04).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Không có cột mã loại phòng của kênh bán: ánh xạ nằm ở bảng riêng của module kết nối kênh bán (D54, OQ-M02-039).
CREATE TABLE dbo.RoomType (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    GuestNumber                   int             NOT NULL CONSTRAINT DF_RoomType_GuestNumber DEFAULT (2), -- sức chứa mặc định 1..20 (BR-M02-030)
    [Order]                       int             NOT NULL, -- 0..9999
    Status                        bit             NOT NULL CONSTRAINT DF_RoomType_Status DEFAULT (1),
    IsNonLodging                  bit             NOT NULL CONSTRAINT DF_RoomType_IsNonLodging DEFAULT (0), -- Không lưu trú (hội trường, phòng họp): Check-in không bắt khách, không khai báo (A-186)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_RoomType PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_RoomType_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_RoomType_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_RoomType_GuestNumber CHECK (GuestNumber BETWEEN 1 AND 20),
    CONSTRAINT CK_RoomType_Order CHECK ([Order] BETWEEN 0 AND 9999)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_RoomType_HotelId_Code ON dbo.RoomType (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_RoomType_HotelId_Name ON dbo.RoomType (HotelId, Name);

-- Room — Phòng (MOD-02, F05).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F05_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- KHÔNG có Name (BR-M02-006 không áp dụng). Code là số phòng, duy nhất theo (HotelId, Code), vĩnh viễn.
-- HousekeepingStatus, HousekeepingNote, HousekeepingUpdatedAt do MOD-05 ghi sau khi tạo phòng (BR-M02-035); MOD-02 chỉ đặt 0 khi tạo. EHousekeepingStatus (enums.md). Được Complaint.RoomId tham chiếu (BR-M02-159).
CREATE TABLE dbo.Room (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    ZoneId                        int             NOT NULL, -- khu vực Type 0 (Hotel), cùng khách sạn
    FloorId                       int             NOT NULL, -- tầng thuộc ZoneId
    RoomTypeId                    int             NOT NULL, -- loại phòng cùng khách sạn
    Code                          nvarchar(50)    NOT NULL,
    HousekeepingStatus            tinyint         NOT NULL CONSTRAINT DF_Room_HousekeepingStatus DEFAULT (0), -- EHousekeepingStatus: 0 Dirty, 1 Cleaning, 2 Clean, 3 Inspected, 4 DoNotDisturb
    HousekeepingNote              nvarchar(500)   NULL,
    HousekeepingUpdatedAt         datetime2       NULL, -- thời điểm cập nhật buồng phòng gần nhất (MOD-05 ghi), công bố qua VW-07
    [Order]                       int             NOT NULL, -- 0..9999
    Status                        bit             NOT NULL CONSTRAINT DF_Room_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Room PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Room_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Room_HousekeepingStatus CHECK (HousekeepingStatus BETWEEN 0 AND 4),
    CONSTRAINT CK_Room_Order CHECK ([Order] BETWEEN 0 AND 9999)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Room_HotelId_Code ON dbo.Room (HotelId, Code);
CREATE NONCLUSTERED INDEX IX_Room_ZoneId ON dbo.Room (ZoneId);
CREATE NONCLUSTERED INDEX IX_Room_FloorId ON dbo.Room (FloorId);
CREATE NONCLUSTERED INDEX IX_Room_RoomTypeId ON dbo.Room (RoomTypeId);

-- RoomBlock — Khoá phòng (MOD-02, F06).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F06_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Chỉ thêm và đóng (BR-M02-042, BR-M02-107): không xoá. HotelId sao từ Room lúc ghi, không đổi (BR-M02-047). Có đủ bốn cột kiểm toán (OQ-M02-011, D89).
-- Một phòng KHÔNG có hai khoá cùng Type đang hiệu lực: chỉ mục duy nhất LỌC theo ActualEndDate trống (GAP-34, CMD-05) — đây là ngoại lệ có chủ đích của quy ước "không lọc" ở A-60.
-- EffectiveFrom, EffectiveTo, IsOverdue là cột TÍNH RA, không lưu (BR-M02-044). RequestId (DC-08) lưu ở CommandRequest của nền tảng, không phải cột của RoomBlock (xem Q-53).
CREATE TABLE dbo.RoomBlock (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    RoomId                        int             NOT NULL, -- phòng cùng khách sạn
    Type                          tinyint         NOT NULL, -- ERoomBlockType: 0 OutOfOrder (hỏng tạm thời), 1 OutOfService (ngừng phục vụ dài hạn)
    Reason                        nvarchar(500)   NOT NULL,
    StartDate                     datetime2       NOT NULL, -- nghiệp vụ so sánh theo ngày; không nhỏ hơn ngày hệ thống khi tạo
    PlannedEndDate                datetime2       NULL, -- ngày cuối khoá dự kiến: bắt buộc khi Type 0 (D92), trống khi Type 1
    ActualEndDate                 datetime2       NULL, -- hệ thống ghi khi đóng; trống = đang hiệu lực (BR-M02-043)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_RoomBlock PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_RoomBlock_Type CHECK (Type IN (0, 1)),
    CONSTRAINT CK_RoomBlock_Reason CHECK (LEN(Reason) > 0 AND Reason = LTRIM(RTRIM(Reason))),
    CONSTRAINT CK_RoomBlock_PlannedEnd CHECK ((Type = 0 AND PlannedEndDate IS NOT NULL AND CAST(PlannedEndDate AS date) >= CAST(StartDate AS date)) OR (Type = 1 AND PlannedEndDate IS NULL)),
    CONSTRAINT CK_RoomBlock_ActualEnd CHECK (ActualEndDate IS NULL OR CAST(ActualEndDate AS date) >= CAST(StartDate AS date))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_RoomBlock_RoomId_Type_Open ON dbo.RoomBlock (RoomId, Type) WHERE ActualEndDate IS NULL;
CREATE NONCLUSTERED INDEX IX_RoomBlock_RoomId ON dbo.RoomBlock (RoomId);
CREATE NONCLUSTERED INDEX IX_RoomBlock_HotelId_StartDate ON dbo.RoomBlock (HotelId, StartDate);

-- RoomConnection — Phòng thông nhau (MOD-02, F07).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F07_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Bảng nối thuần, không định hướng: KHÔNG có Id, HotelId, cột kiểm toán (BR-M02-013). Mỗi cặp một dòng, ghi cặp có RoomId nhỏ hơn đứng trước (BR-M02-049); CHECK chặn cả cặp ngược lẫn tự nối với chính mình (BR-M02-050, INV-16).
-- Hai phòng cùng khách sạn: máy chủ kiểm (BR-M02-003). Xoá phòng thì xoá các dòng của nó (BR-M02-011).
CREATE TABLE dbo.RoomConnection (
    RoomId                        int             NOT NULL,
    ConnectedRoomId               int             NOT NULL,
    CONSTRAINT PK_RoomConnection PRIMARY KEY CLUSTERED (RoomId, ConnectedRoomId),
    CONSTRAINT CK_RoomConnection_Order CHECK (RoomId < ConnectedRoomId)
);
CREATE NONCLUSTERED INDEX IX_RoomConnection_ConnectedRoomId ON dbo.RoomConnection (ConnectedRoomId);

-- RoomAdvancedNote — Ghi chú nâng cao gắn phòng (MOD-02, F08).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F08_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Bảng nối thuần: KHÔNG có Id, HotelId, cột kiểm toán (BR-M02-013). AdvancedNoteId thuộc bảng AdvancedNote của MOD-01; chỉ nhãn Sử dụng được gán (BR-M02-053). Công bố qua VW-07.
CREATE TABLE dbo.RoomAdvancedNote (
    RoomId                        int             NOT NULL,
    AdvancedNoteId                int             NOT NULL,
    CONSTRAINT PK_RoomAdvancedNote PRIMARY KEY CLUSTERED (RoomId, AdvancedNoteId)
);
CREATE NONCLUSTERED INDEX IX_RoomAdvancedNote_AdvancedNoteId ON dbo.RoomAdvancedNote (AdvancedNoteId);

-- ServiceType — Loại dịch vụ (MOD-02, F09).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F09_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Nature: EServiceNature; PaymentKind: EPaymentKind, chỉ có khi Nature = 1 (Payment), trống khi Nature = 0 (BR-M02-057, BR-M02-058).
CREATE TABLE dbo.ServiceType (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    Nature                        tinyint         NOT NULL, -- EServiceNature: 0 Revenue (dịch vụ khách dùng), 1 Payment (thanh toán)
    RequireRoom                   bit             NOT NULL, -- điền sẵn false khi Nature = 1
    PaymentKind                   tinyint         NULL, -- EPaymentKind: 0 Payment, 1 Deposit, 2 Refund, 3 Receivable
    Status                        bit             NOT NULL CONSTRAINT DF_ServiceType_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ServiceType PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ServiceType_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_ServiceType_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_ServiceType_Nature CHECK (Nature IN (0, 1)),
    CONSTRAINT CK_ServiceType_PaymentKind CHECK ((Nature = 1 AND PaymentKind IN (0, 1, 2, 3)) OR (Nature = 0 AND PaymentKind IS NULL))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ServiceType_HotelId_Code ON dbo.ServiceType (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_ServiceType_HotelId_Name ON dbo.ServiceType (HotelId, Name);

-- Service — Dịch vụ (MOD-02, F10).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F10_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- KHÔNG có cờ dùng kho (chuyển sang Product.UseWarehouse, BR-M02-068). Dịch vụ thuộc loại Nature 1 (Payment): UnitId trống, Price, TaxRate, ServiceCharge = 0, IsNET, IsAllowEditPrice, IsDiscountTrans = false (BR-M02-154) — ràng buộc theo loại cha do máy chủ kiểm (cần đọc ServiceType).
-- IsCash không có mặc định (D92, BR-M02-162): nhập bắt buộc khi thêm. TaxRate tự do 0..100, tối đa 2 chữ số thập phân (dev 2026-11-22 nới D92 / BR-M02-163 CHO RIÊNG Service; Hotel.DefaultTaxRate và TaxAndServiceCharge vẫn 0, 5, 8, 10). WarehouseId trống = Kho chính (BR-M02-166). ValidFrom / ValidTo chỉ cho dịch vụ giảm giá (BR-M02-165).
CREATE TABLE dbo.Service (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    ServiceTypeId                 int             NOT NULL, -- loại dịch vụ cùng khách sạn; không đổi khi sửa
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    UnitId                        int             NULL, -- tham chiếu Unit của MOD-01; trống ở dịch vụ Nature 1
    Price                         decimal(15,2)   NOT NULL CONSTRAINT DF_Service_Price DEFAULT (0), -- giá niêm yết 0..9,999,999,999,999
    TaxRate                       decimal(5,2)    NOT NULL CONSTRAINT DF_Service_TaxRate DEFAULT (0), -- 0..100, tự do (dev 2026-11-22)
    ServiceCharge                 decimal(5,2)    NOT NULL CONSTRAINT DF_Service_ServiceCharge DEFAULT (0), -- 0..100
    IsNET                         bit             NOT NULL CONSTRAINT DF_Service_IsNET DEFAULT (0), -- true = giá nhập đã gồm thuế và phí
    BillType                      tinyint         NOT NULL CONSTRAINT DF_Service_BillType DEFAULT (0), -- EBillType: 0 Default, 1 BillItems (ghi theo từng sản phẩm)
    IsAllowEditPrice              bit             NOT NULL CONSTRAINT DF_Service_IsAllowEditPrice DEFAULT (0),
    IsDiscountTrans               bit             NOT NULL CONSTRAINT DF_Service_IsDiscountTrans DEFAULT (0), -- dịch vụ giảm giá toàn đơn
    IsCash                        bit             NOT NULL, -- tiền mặt (gắn ca, INV-18); không có mặc định (D92)
    RequirePaymentRef             bit             NOT NULL CONSTRAINT DF_Service_RequirePaymentRef DEFAULT (0), -- bắt buộc PaymentRef khi MOD-08 ghi (D88, BR-M02-143)
    WarehouseId                   int             NULL, -- tham chiếu Warehouse; chỉ khi BillType = 1; trống = Kho chính
    ValidFrom                     date            NULL, -- chỉ khi IsDiscountTrans
    ValidTo                       date            NULL, -- chỉ khi IsDiscountTrans; không nhỏ hơn ValidFrom
    Status                        bit             NOT NULL CONSTRAINT DF_Service_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Service PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Service_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Service_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Service_Price CHECK (Price >= 0),
    CONSTRAINT CK_Service_TaxRate CHECK (TaxRate BETWEEN 0 AND 100),
    CONSTRAINT CK_Service_ServiceCharge CHECK (ServiceCharge BETWEEN 0 AND 100),
    CONSTRAINT CK_Service_BillType CHECK (BillType IN (0, 1)),
    CONSTRAINT CK_Service_DiscountBill CHECK (NOT (IsDiscountTrans = 1 AND BillType = 1)),
    CONSTRAINT CK_Service_Warehouse CHECK (WarehouseId IS NULL OR BillType = 1),
    CONSTRAINT CK_Service_Valid CHECK ((ValidFrom IS NULL AND ValidTo IS NULL) OR (IsDiscountTrans = 1 AND (ValidFrom IS NULL OR ValidTo IS NULL OR ValidTo >= ValidFrom)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Service_HotelId_Code ON dbo.Service (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Service_HotelId_Name ON dbo.Service (HotelId, Name);
CREATE NONCLUSTERED INDEX IX_Service_ServiceTypeId ON dbo.Service (ServiceTypeId);
CREATE NONCLUSTERED INDEX IX_Service_UnitId ON dbo.Service (UnitId);
CREATE NONCLUSTERED INDEX IX_Service_WarehouseId ON dbo.Service (WarehouseId);

-- Product — Sản phẩm (MOD-02, F11).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F11_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Xoá chỉ là Ngừng sử dụng (OQ-M02-001); Status là cột thêm mới [LỆCH: OQ-M02-001]. UseWarehouse không có mặc định (D92, BR-M02-164): nhập bắt buộc khi thêm. UnitId khoá khi còn StockMovement / TransactionItem (BR-M02-157, máy chủ kiểm).
CREATE TABLE dbo.Product (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    UnitId                        int             NOT NULL, -- tham chiếu Unit của MOD-01
    Price                         decimal(15,2)   NOT NULL, -- giá bán 0..9,999,999,999,999 (0 được phép: hàng tặng)
    ImportPrice                   decimal(15,2)   NOT NULL, -- giá nhập tham khảo
    MinimumInventory              decimal(10,2)   NULL, -- ngưỡng cảnh báo tồn tối thiểu
    MaximumInventory              decimal(10,2)   NULL, -- ngưỡng tồn tối đa
    UseWarehouse                  bit             NOT NULL, -- true = MOD-12 theo dõi tồn kho; không có mặc định
    Status                        bit             NOT NULL CONSTRAINT DF_Product_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Product PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Product_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Product_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Product_Price CHECK (Price >= 0 AND ImportPrice >= 0),
    CONSTRAINT CK_Product_Inventory CHECK ((MinimumInventory IS NULL OR MinimumInventory >= 0) AND (MaximumInventory IS NULL OR MaximumInventory >= 0) AND (MinimumInventory IS NULL OR MaximumInventory IS NULL OR MinimumInventory <= MaximumInventory))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Product_HotelId_Code ON dbo.Product (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Product_HotelId_Name ON dbo.Product (HotelId, Name);
CREATE NONCLUSTERED INDEX IX_Product_UnitId ON dbo.Product (UnitId);

-- ProductsService — Liên kết sản phẩm với dịch vụ (MOD-02, F11).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F11_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Bảng nối thuần: KHÔNG có Id, HotelId, cột kiểm toán. Sản phẩm phải gắn ít nhất một dịch vụ BillType 1 đang Sử dụng cùng khách sạn (BR-M02-073, máy chủ kiểm). Công bố qua VW-07. Xoá sản phẩm hoặc dịch vụ thì xoá các dòng của nó (BR-M02-011).
CREATE TABLE dbo.ProductsService (
    ProductId                     int             NOT NULL,
    ServiceId                     int             NOT NULL,
    CONSTRAINT PK_ProductsService PRIMARY KEY CLUSTERED (ProductId, ServiceId)
);
CREATE NONCLUSTERED INDEX IX_ProductsService_ServiceId ON dbo.ProductsService (ServiceId);

-- TaxAndServiceCharge — Thuế và phí dịch vụ (MOD-02, F13).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F13_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- KHÔNG có Code, Name, không có khoá ngoại từ Service. Duy nhất (HotelId, Type, Percentage) (OQ-M02-008). Mức đang là mặc định của khách sạn (Hotel.DefaultTaxRate / DefaultServiceCharge) không xoá, không ngừng, không đổi Type hay Percentage (BR-M02-138, máy chủ kiểm). Độ chính xác của phí dịch vụ: OQ-M02-005.
CREATE TABLE dbo.TaxAndServiceCharge (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Type                          tinyint         NOT NULL, -- ETaxServiceChargeType: 0 Tax, 1 ServiceCharge
    Percentage                    decimal(5,3)    NOT NULL, -- Tax chỉ 0, 5, 8, 10 (D92); ServiceCharge 0..100
    Status                        bit             NOT NULL CONSTRAINT DF_TaxAndServiceCharge_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_TaxAndServiceCharge PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TaxAndServiceCharge_Type CHECK (Type IN (0, 1)),
    CONSTRAINT CK_TaxAndServiceCharge_Percentage CHECK ((Type = 0 AND Percentage IN (0, 5, 8, 10)) OR (Type = 1 AND Percentage BETWEEN 0 AND 100))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TaxAndServiceCharge_HotelId_Type_Percentage ON dbo.TaxAndServiceCharge (HotelId, Type, Percentage);

-- HotelServiceBinding — Gán dịch vụ cấu hình (MOD-02, F12).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F12_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Thay bốn cột *ServiceId cũ của Hotel (CF-01). BindingCode là danh mục cố định bảy mã (EBindingCode; DEPOSIT thêm cuối 2026-12-03 — scripts/sql/2026-12-03_hsb-binding-deposit.sql), mã mới chỉ thêm ở cuối (CR-02, BR-M02-078, BR-M02-090). Mỗi dịch vụ gán tối đa một mã (BR-M02-147): duy nhất (HotelId, ServiceId). Có đủ bốn cột kiểm toán (OQ-M02-011, D89).
CREATE TABLE dbo.HotelServiceBinding (
    HotelId                       int             NOT NULL,
    BindingCode                   varchar(20)     NOT NULL, -- ROOM_DAY, ROOM_HOUR, EAL_IN, EAL_OUT, CANCEL_FEE, COMPENSATION, DEPOSIT
    ServiceId                     int             NOT NULL, -- dịch vụ Revenue, RequireRoom, BillType 0 (BR-M02-148); CANCEL_FEE, COMPENSATION thêm IsNET; DEPOSIT: dịch vụ Payment + PaymentKind Deposit (R-02-12-20) (máy chủ kiểm)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_HotelServiceBinding PRIMARY KEY CLUSTERED (HotelId, BindingCode),
    CONSTRAINT CK_HotelServiceBinding_BindingCode CHECK (BindingCode IN ('ROOM_DAY', 'ROOM_HOUR', 'EAL_IN', 'EAL_OUT', 'CANCEL_FEE', 'COMPENSATION', 'DEPOSIT'))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_HotelServiceBinding_HotelId_ServiceId ON dbo.HotelServiceBinding (HotelId, ServiceId);

-- Warehouse — Danh mục kho (MOD-02, F16).
-- Nguồn: doc/modules/MOD-02_cau-hinh-khach-san/05_du-lieu.md và 04_F16_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Bảng mới từ hợp đồng 0.4.46 (D93). Dùng IsActive thay cho Status (tên cột theo hợp đồng). Mã KHO_CHINH dành riêng cho Kho chính; mỗi khách sạn có đúng một, tạo cùng giao dịch với Hotel (BR-M02-169, máy chủ làm). Duy nhất (HotelId, Code), (HotelId, Name), vĩnh viễn.
CREATE TABLE dbo.Warehouse (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code                          nvarchar(50)    NOT NULL, -- KHO_CHINH = Kho chính (dành riêng)
    Name                          nvarchar(200)   NOT NULL,
    IsActive                      bit             NOT NULL CONSTRAINT DF_Warehouse_IsActive DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Warehouse PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Warehouse_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Warehouse_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Warehouse_HotelId_Code ON dbo.Warehouse (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Warehouse_HotelId_Name ON dbo.Warehouse (HotelId, Name);

-- CommandRequest — khoá chống lặp của lệnh ghi (DC-08, INV-19). Bảng NỀN TẢNG ứng dụng: không thuộc module nghiệp vụ, không công bố qua khung nhìn (A-61).
-- Nguồn: doc/03_luong-xuyen-module.md (DC-08, mục 2.3 dòng "nền tảng ứng dụng"). SRS chỉ nêu: (HotelId, RequestId, kết quả) + cột phụ tuỳ chọn do MODULE CHỦ LỆNH khai (CR-01).
-- ◐ Tên và kiểu cột dưới đây do AI suy ra từ DC-08 [CẦN XÁC NHẬN] (Q-55). Cột phụ của từng module (vd. ShiftId, CountedCash của lệnh Đóng ca ở MOD-10) THÊM SAU bằng script migration khi tới module đó (CR-01, chỉ thêm).
-- Chỉ lưu kết quả Thành công và ERR-STATE; ERR-BUSY, ERR-DAY và mọi từ chối khác KHÔNG lưu, để gửi lại cùng RequestId vẫn chạy được (DC-08). Tra RequestId TRƯỚC khi so ExpectedDate / ExpectedStatus / ExpectedLogId hay lấy khoá độc quyền.
-- Lệnh lô (DC-13): RequestId là của cả lô; lô con tự chia mang RequestId sinh xác định từ (RequestId của lần xác nhận, k).
CREATE TABLE dbo.CommandRequest (
    HotelId       int            NOT NULL,
    RequestId     varchar(64)    NOT NULL, -- ◐ giao diện sinh một lần cho mỗi ý định thao tác; độ dài 64 chứa GUID và khoá sinh xác định của lô con
    ResultCode    varchar(20)    NOT NULL, -- ◐ 'OK' (Thành công) | 'ERR-STATE'
    ReasonCode    varchar(50)    NULL,     -- ◐ mã nguyên nhân của ERR-STATE (vd. EXPECTED_CASH_DOI, SO_DEM_KHAC_LAN_XEM)
    ResultJson    nvarchar(max)  NULL,     -- ◐ kết quả cũ trả lại khi gửi lại cùng RequestId
    IsUsed        bit            NOT NULL CONSTRAINT DF_CommandRequest_IsUsed DEFAULT (0), -- cờ đã dùng (vd. miễn đếm lại ở XF-12 bước 3)
    CreatedDate   datetime2      NOT NULL,
    CONSTRAINT PK_CommandRequest PRIMARY KEY CLUSTERED (HotelId, RequestId),
    CONSTRAINT CK_CommandRequest_ResultCode CHECK (ResultCode IN ('OK', 'ERR-STATE'))
);

-- BatchOperation — lô thao tác hàng loạt (DC-13, SM-09, XF-26). Bảng NỀN TẢNG ứng dụng, không thuộc module nghiệp vụ (A-61).
-- Nguồn: doc/03_luong-xuyen-module.md (DC-13, SM-09, EP-16). SRS nêu: trạng thái SM-09, RequestId của lô, ExpectedDate (trừ lô khách), AcknowledgedWarnings (cảnh báo mềm đã xác nhận), loại thao tác do module chủ đăng ký (EP-16).
-- ◐ Tên và kiểu cột do AI suy ra [CẦN XÁC NHẬN] (Q-55). Thử lại dòng lỗi cập nhật CHÍNH lô này, không tạo lô mới (DC-13).
CREATE TABLE dbo.BatchOperation (
    BatchId               int            IDENTITY(1,1) NOT NULL,
    HotelId               int            NOT NULL,
    OperationType         varchar(50)    NOT NULL, -- ◐ loại thao tác: danh sách MỞ do module chủ khai (EP-16, chỉ thêm giá trị, CR-02)
    Status                tinyint        NOT NULL, -- EBatchStatus (SM-09): 0 AwaitingConfirm, 1 Running, 2 Completed, 3 CompletedWithErrors, 4 StoppedByDayError
    RequestId             varchar(64)    NULL,     -- mới sinh lúc xác nhận (SM-09: Chờ xác nhận -> Đang chạy); trống khi chưa xác nhận
    ExpectedDate          date           NULL,     -- ngày hệ thống lúc xác nhận; trống ở lô khách (D75)
    AcknowledgedWarnings  nvarchar(max)  NULL,     -- cảnh báo mềm đã được xác nhận
    CreatedDate           datetime2      NOT NULL,
    CreatedUser           int            NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate           datetime2      NULL,
    UpdatedUser           int            NULL,
    ReservationId         int            NULL,     -- đơn của lô (A-137 mục 6); trống ở lô không thuộc đơn (buồng phòng, ẩn danh khách)
    ParamsJson            nvarchar(max)  NULL,     -- tham số chung của lô để Thử lại / Tiếp tục không bắt nhập lại (A-137 mục 3); KHÔNG chứa dữ liệu cá nhân (R-06-13-19)
    CONSTRAINT PK_BatchOperation PRIMARY KEY CLUSTERED (BatchId),
    CONSTRAINT CK_BatchOperation_Status CHECK (Status BETWEEN 0 AND 4)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_BatchOperation_HotelId_RequestId ON dbo.BatchOperation (HotelId, RequestId) WHERE RequestId IS NOT NULL;
CREATE NONCLUSTERED INDEX IX_BatchOperation_HotelId_Status ON dbo.BatchOperation (HotelId, Status);
CREATE NONCLUSTERED INDEX IX_BatchOperation_HotelId_ReservationId ON dbo.BatchOperation (HotelId, ReservationId); -- tab nhật ký lô của đơn (R-06-11-39). Script scripts/sql/2026-12-01_lo-dat-phong-them-cot-batch-operation.sql

-- BatchOperationItem — một dòng của lô: một phòng-đơn, một phòng hoặc một khách (DC-13, SM-09). Bảng NỀN TẢNG ứng dụng (A-61).
-- Nguồn: doc/03_luong-xuyen-module.md (DC-08: khoá con (BatchId, số thứ tự dòng của lô); DC-13; SM-09). Không dùng mã phòng-đơn / phòng / khách làm khoá con vì một lô ghi dịch vụ theo số phòng có thể có nhiều dòng cùng phòng-đơn (D91).
-- ◐ Tên và kiểu cột do AI suy ra [CẦN XÁC NHẬN] (Q-55). Kết quả mới thay kết quả Lỗi của dòng khi Thử lại (DC-13).
CREATE TABLE dbo.BatchOperationItem (
    BatchId       int            NOT NULL,
    ItemNo        int            NOT NULL, -- số thứ tự dòng trong lô (theo mã dòng tăng dần)
    TargetId      bigint         NOT NULL, -- ◐ mã phòng-đơn, phòng hoặc khách tuỳ loại thao tác của lô
    Result        tinyint        NOT NULL, -- ◐ EBatchItemResult: 0 NotProcessed (Chưa xử lý), 1 Processed (Đã xử lý), 2 Skipped (Bỏ qua), 3 Error (Lỗi)
    ResultCode    varchar(50)    NULL,     -- mã lý do (Bỏ qua) hoặc mã lỗi (Lỗi, Chưa xử lý), vd. SO_DU_BILL, ERR-STATE, ERR-BUSY, ERR-DAY — danh sách mở do module chủ khai (SM-09)
    FeeAmount     decimal(15,2)  NULL,     -- phí huỷ đã ghi của dòng lô Huỷ / NoShow (R-06-11-17); trống ở lô loại khác
    CustomerId    int            NULL,     -- khách đã gán ở dòng lô Nhập danh sách khách (R-06-13-19); trống ở lô loại khác
    CONSTRAINT PK_BatchOperationItem PRIMARY KEY CLUSTERED (BatchId, ItemNo),
    CONSTRAINT CK_BatchOperationItem_Result CHECK (Result BETWEEN 0 AND 3)
);
CREATE NONCLUSTERED INDEX IX_BatchOperationItem_TargetId ON dbo.BatchOperationItem (TargetId); -- đếm tham chiếu phòng (MOD-02 F-02-05, DC-12, R-02-05-14): dòng của lô Buồng phòng có TargetId = Id phòng; khoá chính (BatchId, ItemNo) tự thành con trỏ dòng ⇒ không cần INCLUDE; KHÔNG lọc theo loại lô (TargetId đa nghĩa, loại lô lọc ở truy vấn). Script scripts/sql/2026-12-09_batch-operation-item-chi-muc-target-id.sql

-- ContractVersion — phiên bản hợp đồng luồng xuyên module mà dữ liệu đang chạy theo (CR-14). Bảng NỀN TẢNG ứng dụng (A-61).
-- Nguồn: doc/03_luong-xuyen-module.md (mục 2.3 dòng "nền tảng ứng dụng"; CR-14; hợp đồng đang là 0.4.47). SRS không liệt kê cột.
-- ◐ Tên và kiểu cột, và dòng khởi tạo, do AI suy ra [CẦN XÁC NHẬN] (Q-55). Mỗi lần nâng hợp đồng thêm MỘT dòng (lịch sử), dòng mới nhất là phiên bản hiện hành.
CREATE TABLE dbo.ContractVersion (
    Version       varchar(20)    NOT NULL, -- vd. 0.4.47
    AppliedAt     datetime2      NOT NULL,
    AppliedUser   int            NOT NULL, -- 0 = Hệ thống (A-59)
    Note          nvarchar(500)  NULL,
    CONSTRAINT PK_ContractVersion PRIMARY KEY CLUSTERED (Version)
);

-- Dữ liệu khởi tạo: cơ sở dữ liệu mới cài theo hợp đồng 0.4.47 (cơ sở dữ liệu mới bắt đầu trắng, không chuyển dữ liệu cũ).
INSERT INTO dbo.ContractVersion (Version, AppliedAt, AppliedUser, Note) VALUES ('0.4.47', DATEADD(HOUR, 7, SYSUTCDATETIME()), 0, N'Cài mới theo hợp đồng luồng xuyên module 0.4.47');

-- PartnerGroup — Nhóm nguồn khách (MOD-03, M03-F01). Khoá tra bảng giá mặc định khi đặt phòng; mỗi đối tác thuộc đúng một nhóm cùng khách sạn.
-- Nguồn: doc/modules/MOD-03_khach-hang-doi-tac/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất theo khách sạn, vĩnh viễn, tính cả Ngừng sử dụng: (HotelId, Code), (HotelId, Name) (BR-M03-005, BR-M03-007): chỉ mục thường, không lọc theo Status; so hoa thường theo collation CSDL (_config.json). Không có enum. HotelId bất biến sau khi tạo (BR-M03-001).
-- KHÔNG có dữ liệu khởi tạo ở tệp này: bốn nhóm đề xuất (KHACH_LE, DAI_LY, OTA, KHACH_QUEN) do quản trị viên tạo tay ở TỪNG khách sạn với HotelId đã chọn (05_du-lieu.md, XF-01 bước 7); tệp bảng không biết HotelId nào (A-64).
-- KHÔNG có cột Note dù giao diện cũ có (OQ-M03-001 [CẦN XÁC NHẬN]). Xoá cứng chỉ khi chưa có tham chiếu (BR-M03-013); chỉ mục cột tham chiếu của bảng khác thuộc tệp bảng đó.
CREATE TABLE dbo.PartnerGroup (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M03-001)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    Status                        bit             NOT NULL CONSTRAINT DF_PartnerGroup_Status DEFAULT (1), -- mặc định true (BR-M03-011, OQ-M03-002)
    IsOta                         bit             NOT NULL CONSTRAINT DF_PartnerGroup_IsOta DEFAULT (0), -- ô tick "Nhóm OTA" (BR-M03-184, D93); dữ liệu có trước nhận false (CR-01); công bố qua VW-09, MOD-09 đọc để đặt người mua hoá đơn
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_PartnerGroup PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_PartnerGroup_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_PartnerGroup_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_PartnerGroup_HotelId_Code ON dbo.PartnerGroup (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_PartnerGroup_HotelId_Name ON dbo.PartnerGroup (HotelId, Name);

-- Partner — Đối tác (MOD-03, M03-F02). Mỗi đối tác thuộc đúng một nhóm nguồn khách cùng khách sạn (BR-M03-017); là người mua hoá đơn khi lập cho đối tác (BR-M03-038).
-- Nguồn: doc/modules/MOD-03_khach-hang-doi-tac/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md).
-- Duy nhất theo khách sạn, vĩnh viễn, tính cả Ngừng sử dụng: (HotelId, Code) (BR-M03-019). Name KHÔNG duy nhất, chỉ cảnh báo mềm (BR-M03-021). Mỗi khách sạn tối đa MỘT đối tác IsDefault true (BR-M03-035): chỉ mục duy nhất LỌC theo IsDefault = 1 — ngoại lệ có chủ đích của quy ước "không lọc" ở A-60 (◐ SRS không liệt kê trong cột ràng buộc duy nhất; xem qs-MOD-03). Không có enum.
-- KHÔNG có dữ liệu khởi tạo ở tệp này: đối tác "Khách lẻ" (Code KHACH_LE, IsDefault true) do quản trị viên tạo tay ở TỪNG khách sạn, sau khi có nhóm KHACH_LE (05_du-lieu.md, OQ-M03-035); tệp bảng không biết HotelId nào (A-64). KHÔNG có cột Note (OQ-M03-001 [CẦN XÁC NHẬN]).
-- KHÔNG đặt CHECK dạng Email / TaxCode / Phone: dữ liệu cũ sai dạng vẫn lưu được khi không đổi (BR-M03-026, BR-M03-171); máy chủ kiểm. Address 200 ký tự theo từ điển dữ liệu (OQ-M03-007 [CẦN XÁC NHẬN]).
CREATE TABLE dbo.Partner (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M03-001)
    PartnerGroupId                int             NOT NULL, -- nhóm nguồn khách cùng HotelId, nhóm đang Sử dụng khi chọn mới (BR-M03-017, INV-37); không khoá ngoại
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    TaxCode                       nvarchar(20)    NULL, -- bằng giới hạn người mua của hoá đơn (BR-M03-170); cảnh báo mềm khi không đủ 10 hoặc 13 chữ số (BR-M03-171)
    Phone                         nvarchar(20)    NULL,
    Email                         nvarchar(100)   NULL,
    Address                       nvarchar(200)   NULL, -- OQ-M03-007
    IsDefault                     bit             NOT NULL CONSTRAINT DF_Partner_IsDefault DEFAULT (0), -- true = đối tác mặc định "Khách lẻ"; không nhập trên form, hệ thống đặt khi Code là KHACH_LE (BR-M03-035, OQ-M03-035)
    Status                        bit             NOT NULL CONSTRAINT DF_Partner_Status DEFAULT (1), -- mặc định true (BR-M03-031, OQ-M03-002)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Partner PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Partner_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Partner_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Partner_IsDefault_Status CHECK (IsDefault = 0 OR Status = 1) -- đối tác mặc định không được ngừng sử dụng (BR-M03-036)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Partner_HotelId_Code ON dbo.Partner (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Partner_HotelId_IsDefault ON dbo.Partner (HotelId) WHERE IsDefault = 1; -- tối đa một đối tác mặc định mỗi khách sạn (BR-M03-035)
CREATE NONCLUSTERED INDEX IX_Partner_PartnerGroupId ON dbo.Partner (PartnerGroupId); -- đếm tham chiếu khi xoá nhóm (BR-M03-013, DC-12)
CREATE NONCLUSTERED INDEX IX_Partner_HotelId_Name ON dbo.Partner (HotelId, Name); -- tìm trùng mềm theo Name / TaxCode / Phone trong một khách sạn (BR-M03-022)
CREATE NONCLUSTERED INDEX IX_Partner_HotelId_TaxCode ON dbo.Partner (HotelId, TaxCode);
CREATE NONCLUSTERED INDEX IX_Partner_HotelId_Phone ON dbo.Partner (HotelId, Phone);

-- Customer — Khách hàng (MOD-03, M03-F03; cột ẩn danh hoá M03-F05, gộp khách M03-F07, sao chép M03-F08). Hồ sơ tách theo khách sạn, không dùng chung (D75, BR-M03-136).
-- Nguồn: doc/modules/MOD-03_khach-hang-doi-tac/05_du-lieu.md và 04_F03_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: ESex, EIdentificationType (enums.md).
-- KHÔNG có Code, KHÔNG có cột Status [LỆCH: OQ-M03-003], KHÔNG có ràng buộc duy nhất: hai khách cùng FullName là hợp lệ, trùng giấy tờ / điện thoại chỉ cảnh báo mềm (BR-M03-049, BR-M03-053). Chỉ mục thường cho so trùng và tìm theo số giấy tờ / điện thoại trong một HotelId (BR-M03-050).
-- IdentificationCard lưu ở dạng đã chuẩn hoá (chữ hoa, bỏ khoảng trắng và dấu gạch ngang; BR-M03-161), KHÔNG mã hoá, KHÔNG có cột dẫn xuất (D90, BR-M03-050, BR-M03-178). Phone lưu đúng như nhập; chuẩn hoá chỉ khi so trùng (BR-M03-162). Email KHÔNG có CHECK dạng: dữ liệu cũ sai dạng vẫn lưu được khi không đổi (BR-M03-046, OQ-M03-047).
-- Ẩn danh hoá / gộp ghi đè bảy cột FullName, IdentificationCard, Birthday, Phone, Email, Address, Note (BR-M03-088, BR-M03-129) nên sáu cột sau để NULL được; DB KHÔNG đặt CHECK trạng thái đã ẩn danh vì giá trị che và phạm vi che còn chờ pháp chế (Q-05, PC-4, OQ-M03-023). Lý do ẩn danh hoá / gộp lưu ở nhật ký của core, không phải cột ở đây.
-- ◐ CHECK dưới đây do AI suy từ luật cứng một dòng của SRS (xem qs-MOD-03): CK_Customer_IdentificationCard, CK_Customer_IdDocPair, CK_Customer_Birthday, CK_Customer_IdDocRevision, CK_Customer_MergedIntoId_Self, CK_Customer_MergedIntoId_Anonymized.
CREATE TABLE dbo.Customer (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M03-001)
    FullName                      nvarchar(100)   NOT NULL, -- cắt và gộp khoảng trắng khi lưu (BR-M03-164); sau ẩn danh hoá / gộp là "ĐÃ ẨN DANH" (BR-M03-088)
    Sex                           tinyint         NOT NULL, -- ESex: 0 Nam, 1 Nữ, 2 Khác (BR-M03-041)
    NationalityId                 int             NOT NULL, -- quốc tịch (bảng lõi Nationality do SSO đồng bộ, A-58); chỉ quốc tịch Sử dụng khi chọn mới; không khoá ngoại
    IdentificationCard            nvarchar(50)    NULL, -- số giấy tờ đã chuẩn hoá, tối đa 50 ký tự (BR-M03-043, BR-M03-161); NULL = không có số
    IdentificationType            tinyint         NULL, -- EIdentificationType: 0 Căn cước công dân hoặc căn cước, 1 Chứng minh nhân dân, 2 Hộ chiếu, 3 Giấy phép lái xe, 9 Khác (D88); có số thì phải có loại, không dùng để so trùng (BR-M03-150, BR-M03-151)
    Phone                         nvarchar(20)    NULL,
    Email                         nvarchar(100)   NULL,
    Address                       nvarchar(200)   NULL,
    Birthday                      datetime2       NULL, -- chỉ dùng phần ngày; không trước 1900-01-01, không sau ngày hôm nay UTC+7 (BR-M03-163: phần "không sau hôm nay" do máy chủ kiểm)
    GuestClassId                  int             NULL, -- hạng khách (MOD-01), chỉ là nhãn CRM (BR-M03-047); không khoá ngoại
    CareStaffId                   int             NULL, -- mã người dùng của core, nhân viên chăm sóc (BR-M03-048)
    Note                          nvarchar(2000)  NULL, -- nội bộ, không công bố qua VW-09; bị che khi ẩn danh hoá và gộp (BR-M03-088)
    IsAnonymized                  bit             NOT NULL CONSTRAINT DF_Customer_IsAnonymized DEFAULT (0), -- chỉ M03-F05 và M03-F07 đặt true (BR-M03-064); true thì hồ sơ chỉ đọc (BR-M03-061)
    IdDocRevision                 int             NOT NULL CONSTRAINT DF_Customer_IdDocRevision DEFAULT (0), -- tăng 1 khi đổi số giấy tờ, loại giấy tờ, họ tên, quốc tịch hoặc ngày sinh; ẩn danh hoá và gộp không tăng (BR-M03-109)
    MergedIntoId                  int             NULL, -- hồ sơ giữ cùng HotelId khi hồ sơ này đã bị gộp; chỉ M03-F07 ghi (BR-M03-129); không khoá ngoại
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL, -- cũng là mốc chống sửa đồng thời của form sửa (BR-M03-166)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Customer PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Customer_FullName CHECK (LEN(FullName) > 0 AND FullName = LTRIM(RTRIM(FullName))),
    CONSTRAINT CK_Customer_Sex CHECK (Sex IN (0, 1, 2)),
    CONSTRAINT CK_Customer_IdentificationType CHECK (IdentificationType IS NULL OR IdentificationType IN (0, 1, 2, 3, 9)),
    CONSTRAINT CK_Customer_IdentificationCard CHECK (IdentificationCard IS NULL OR (LEN(IdentificationCard) > 0 AND IdentificationCard = LTRIM(RTRIM(IdentificationCard)))),
    CONSTRAINT CK_Customer_IdDocPair CHECK ((IdentificationCard IS NOT NULL AND IdentificationType IS NOT NULL) OR (IdentificationCard IS NULL AND (IdentificationType IS NULL OR IsAnonymized = 1))), -- BR-M03-151; ngoại lệ BR-M03-156 / BR-M03-157: hồ sơ đã ẩn danh hoá hoặc bị gộp có thể còn loại mà không còn số (OQ-M03-040)
    CONSTRAINT CK_Customer_Birthday CHECK (Birthday IS NULL OR Birthday >= '1900-01-01'),
    CONSTRAINT CK_Customer_IdDocRevision CHECK (IdDocRevision >= 0),
    CONSTRAINT CK_Customer_MergedIntoId_Self CHECK (MergedIntoId IS NULL OR MergedIntoId <> Id), -- hồ sơ giữ khác hồ sơ bị gộp (BR-M03-126)
    CONSTRAINT CK_Customer_MergedIntoId_Anonymized CHECK (MergedIntoId IS NULL OR IsAnonymized = 1) -- hồ sơ bị gộp luôn mang IsAnonymized true (BR-M03-129)
);
CREATE NONCLUSTERED INDEX IX_Customer_HotelId_IdentificationCard ON dbo.Customer (HotelId, IdentificationCard); -- so trùng và tìm nhanh theo số giấy tờ (BR-M03-050, BR-M03-053, BR-M03-056)
CREATE NONCLUSTERED INDEX IX_Customer_HotelId_Phone ON dbo.Customer (HotelId, Phone); -- so trùng và tìm nhanh theo điện thoại (BR-M03-053, BR-M03-056)
CREATE NONCLUSTERED INDEX IX_Customer_MergedIntoId ON dbo.Customer (MergedIntoId); -- hồ sơ giữ có hồ sơ bị gộp trỏ tới thì không xoá được (BR-M03-059, DC-12)
CREATE NONCLUSTERED INDEX IX_Customer_GuestClassId ON dbo.Customer (GuestClassId); -- đếm tham chiếu khi xoá hạng khách (MOD-01, DC-12) và bộ lọc Hạng khách (BR-M03-058)
CREATE NONCLUSTERED INDEX IX_Customer_NationalityId ON dbo.Customer (NationalityId); -- bộ lọc Quốc tịch (BR-M03-058) và đếm tham chiếu (DC-12)

-- CustomerChannelConsent — Đồng ý nhận thông báo theo kênh của khách (MOD-03, M03-F04). Thay hai cờ cũ nhận email và nhận SMS; thêm kênh mới không đổi lược đồ (EP-03, BR-M03-073).
-- Nguồn: doc/modules/MOD-03_khach-hang-doi-tac/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: ENotificationChannel (dùng chung với MOD-14, ở đây chỉ Email và SMS), EConsentSource (enums.md).
-- Khoá chính theo SRS là (CustomerId, Channel) — KHÔNG có cột Id (khác quy ước chung, như bảng nối thuần); duy nhất thêm (HotelId, CustomerId, Channel) theo BR-M03-072. HotelId = HotelId của khách, bất biến (BR-M03-136). Có đủ bốn cột kiểm toán vì bảng có màn hình sửa (05_du-lieu.md).
-- Khách mới có sẵn một dòng mỗi kênh với IsAllowed false (BR-M03-074); kênh chưa có dòng đọc là không đồng ý (BR-M03-075). Ẩn danh hoá xoá mọi dòng của khách và không tạo lại; gộp khách xoá dòng của hồ sơ bị gộp (BR-M03-078): xoá thật, không có cột trạng thái.
-- ◐ CHECK miền của Channel và ConsentSource (quy tắc enum), và CHECK "tắt đồng ý thì nguồn trống" do AI đặt (xem qs-MOD-03): thêm kênh hoặc nguồn mới sẽ phải nới CHECK bằng script migration (CR-02).
CREATE TABLE dbo.CustomerChannelConsent (
    HotelId                       int             NOT NULL, -- bằng HotelId của khách (BR-M03-072); bất biến sau khi tạo
    CustomerId                    int             NOT NULL, -- khách cùng HotelId, chưa ẩn danh hoá (BR-M03-078); không khoá ngoại
    Channel                       tinyint         NOT NULL, -- ENotificationChannel: 0 Email, 1 SMS (BR-M03-073); giá trị mới chỉ thêm ở cuối, không đổi số (CR-02)
    IsAllowed                     bit             NOT NULL CONSTRAINT DF_CustomerChannelConsent_IsAllowed DEFAULT (0), -- false = chưa đồng ý (BR-M03-074)
    ConsentSource                 nvarchar(30)    NULL, -- EConsentSource: HOP_THOAI (hộp thoại M03-F04), FORM_KHACH (ô tick form thêm khách), CHECK_IN (hộp thoại Check-in MOD-06); trống ở dòng mặc định chưa đồng ý, dòng tắt đồng ý và dòng cũ (BR-M03-168, D89)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_CustomerChannelConsent PRIMARY KEY CLUSTERED (CustomerId, Channel),
    CONSTRAINT CK_CustomerChannelConsent_Channel CHECK (Channel IN (0, 1)),
    CONSTRAINT CK_CustomerChannelConsent_ConsentSource CHECK (ConsentSource IS NULL OR ConsentSource IN (N'HOP_THOAI', N'FORM_KHACH', N'CHECK_IN')),
    CONSTRAINT CK_CustomerChannelConsent_Source_Allowed CHECK (ConsentSource IS NULL OR IsAllowed = 1) -- tắt đồng ý thì nguồn về trống (BR-M03-168)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_CustomerChannelConsent_HotelId_CustomerId_Channel ON dbo.CustomerChannelConsent (HotelId, CustomerId, Channel);

-- TicketPriceForDay — Giá theo ngày: một dòng là giá MỘT ĐÊM của (loại phòng, nhóm nguồn khách) (MOD-04, F01).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Duy nhất (HotelId, PartnerGroupId, RoomTypeId, Date) (BR-M04-017). Không có enum.
-- Không có dòng = thiếu giá (GAP-02); xoá thật nên KHÔNG có cột Status (OQ-M04-006). Có đủ bốn cột kiểm toán. PartnerGroupId (MOD-03, INV-37) và RoomTypeId (MOD-02, INV-16) phải cùng HotelId: máy chủ kiểm, không khoá ngoại.
-- ◐ [CẦN XÁC NHẬN] CHECK giá nguyên đồng 0..9999999999999 (BR-M04-005; OQ-M04-001 còn mở). ◐ CHECK Date chỉ có phần ngày (SRS: "datetime2, chỉ dùng phần ngày"). ◐ DEFAULT (1) của IsNET theo "true khi ghi".
CREATE TABLE dbo.TicketPriceForDay (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M04-001)
    PartnerGroupId                int             NOT NULL, -- nhóm nguồn khách của MOD-03, cùng HotelId (BR-M04-077, INV-37)
    RoomTypeId                    int             NOT NULL, -- loại phòng của MOD-02, cùng HotelId (INV-16)
    [Date]                        datetime2       NOT NULL, -- ngày của đêm; chỉ dùng phần ngày (◐ CK_TicketPriceForDay_Date)
    Price                         decimal(15,2)   NOT NULL, -- VND, số nguyên đồng 0..9,999,999,999,999 (BR-M04-005, DC-11); 0 là giá hợp lệ, không phải thiếu giá
    IsNET                         bit             NULL CONSTRAINT DF_TicketPriceForDay_IsNET DEFAULT (1), -- giá đã gồm thuế phí; hệ thống luôn ghi true (BR-M04-066); trống = theo IsNET của dịch vụ ROOM_DAY (CR-14); dữ liệu cũ giữ nguyên
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    RatePlanId                    int             NULL,     -- gói giá; CỘT CHỜ để trống (A-237 (8), K6-3): NULL = gói mặc định, phần mềm chưa ghi và chưa đọc. Khi mở gói giá phải thay UX_TicketPriceForDay_HotelId_PartnerGroupId_RoomTypeId_Date bằng chỉ mục có thêm cột này
    CONSTRAINT PK_TicketPriceForDay PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceForDay_Date CHECK ([Date] = CAST(CAST([Date] AS date) AS datetime2)),
    CONSTRAINT CK_TicketPriceForDay_Price CHECK (Price BETWEEN 0 AND 9999999999999 AND Price = FLOOR(Price))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceForDay_HotelId_PartnerGroupId_RoomTypeId_Date ON dbo.TicketPriceForDay (HotelId, PartnerGroupId, RoomTypeId, [Date]);
CREATE NONCLUSTERED INDEX IX_TicketPriceForDay_RoomTypeId ON dbo.TicketPriceForDay (RoomTypeId);
CREATE NONCLUSTERED INDEX IX_TicketPriceForDay_PartnerGroupId ON dbo.TicketPriceForDay (PartnerGroupId);

-- TicketPriceForHour — Tiêu đề (header) giá theo giờ của (loại phòng, nhóm nguồn khách); các mốc giờ nằm ở TicketPriceForHourItem (MOD-04, F02).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Không có enum. Không có Code (BR-M04-027); không có Status mà dùng IsActive theo SRS.
-- Name duy nhất vĩnh viễn trong cùng HotelId, chỉ mục thường, kể cả tiêu đề đã tắt (BR-M04-028, chặt hơn INV-10 của hợp đồng 0.4.44 nên được phép). Tối đa MỘT tiêu đề IsActive = 1 cho mỗi (HotelId, RoomTypeId, PartnerGroupId): chỉ mục duy nhất LỌC theo IsActive (BR-M04-086) — ngoại lệ có chủ đích của quy ước "không lọc" ở A-60.
-- IsActive luôn 0 khi thêm, chỉ bật được khi đã có mốc (BR-M04-085: mã kiểm, cần bảng mốc). RoomTypeId và PartnerGroupId không đổi sau lần lưu đầu (BR-M04-030). PartnerGroupId (MOD-03, INV-37) và RoomTypeId (MOD-02, INV-16) cùng HotelId: máy chủ kiểm. Có đủ bốn cột kiểm toán.
CREATE TABLE dbo.TicketPriceForHour (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M04-001)
    PartnerGroupId                int             NOT NULL, -- nhóm nguồn khách của MOD-03, cùng HotelId (BR-M04-077, INV-37); không đổi sau lần lưu đầu
    RoomTypeId                    int             NOT NULL, -- loại phòng của MOD-02, cùng HotelId (INV-16); không đổi sau lần lưu đầu
    Name                          nvarchar(200)   NOT NULL,
    IsActive                      bit             NOT NULL CONSTRAINT DF_TicketPriceForHour_IsActive DEFAULT (0), -- luôn 0 khi thêm (BR-M04-085); 1 = tham gia tra giá VW-08
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_TicketPriceForHour PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceForHour_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceForHour_HotelId_Name ON dbo.TicketPriceForHour (HotelId, Name);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceForHour_HotelId_RoomTypeId_PartnerGroupId_Active ON dbo.TicketPriceForHour (HotelId, RoomTypeId, PartnerGroupId) WHERE IsActive = 1;
CREATE NONCLUSTERED INDEX IX_TicketPriceForHour_RoomTypeId ON dbo.TicketPriceForHour (RoomTypeId);
CREATE NONCLUSTERED INDEX IX_TicketPriceForHour_PartnerGroupId ON dbo.TicketPriceForHour (PartnerGroupId);

-- TicketPriceForHourItem — Mốc giờ của giá theo giờ: mỗi mốc có bảy giá theo thứ trong tuần (MOD-04, F02).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Duy nhất (TicketPriceForHourId, Hour) (BR-M04-034). Không có enum.
-- KHÔNG có HotelId, KHÔNG có bốn cột kiểm toán, KHÔNG có Status theo SRS (BR-M04-038, OQ-M04-009 còn mở): khách sạn của mốc là khách sạn của tiêu đề cha, mọi truy vấn nối qua TicketPriceForHour (máy chủ kiểm); dấu vết sửa nằm ở AuditLog của core (BR-M04-057).
-- ◐ [CẦN XÁC NHẬN] CHECK giá nguyên đồng 0..9999999999999 (BR-M04-005; OQ-M04-001 còn mở). ◐ DEFAULT (1) của IsNET theo "true khi ghi".
CREATE TABLE dbo.TicketPriceForHourItem (
    Id                            int             IDENTITY(1,1) NOT NULL,
    TicketPriceForHourId          int             NOT NULL, -- tiêu đề cha TicketPriceForHour; không đổi sau khi tạo
    [Hour]                        int             NOT NULL, -- số giờ của mốc 0..24 (BR-M04-033); 0 hợp lệ; không trùng trong cùng tiêu đề
    PriceMonday                   decimal(15,2)   NOT NULL, -- VND, số nguyên đồng 0..9,999,999,999,999 (BR-M04-005, BR-M04-035)
    PriceTuesday                  decimal(15,2)   NOT NULL,
    PriceWednesday                decimal(15,2)   NOT NULL,
    PriceThursday                 decimal(15,2)   NOT NULL,
    PriceFriday                   decimal(15,2)   NOT NULL,
    PriceSaturday                 decimal(15,2)   NOT NULL,
    PriceSunday                   decimal(15,2)   NOT NULL,
    IsNET                         bit             NULL CONSTRAINT DF_TicketPriceForHourItem_IsNET DEFAULT (1), -- giá đã gồm thuế phí; hệ thống luôn ghi true (BR-M04-078); trống (mốc nạp ngoài) = theo IsNET của dịch vụ ROOM_HOUR
    CONSTRAINT PK_TicketPriceForHourItem PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceForHourItem_Hour CHECK ([Hour] BETWEEN 0 AND 24),
    CONSTRAINT CK_TicketPriceForHourItem_PriceMonday CHECK (PriceMonday BETWEEN 0 AND 9999999999999 AND PriceMonday = FLOOR(PriceMonday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceTuesday CHECK (PriceTuesday BETWEEN 0 AND 9999999999999 AND PriceTuesday = FLOOR(PriceTuesday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceWednesday CHECK (PriceWednesday BETWEEN 0 AND 9999999999999 AND PriceWednesday = FLOOR(PriceWednesday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceThursday CHECK (PriceThursday BETWEEN 0 AND 9999999999999 AND PriceThursday = FLOOR(PriceThursday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceFriday CHECK (PriceFriday BETWEEN 0 AND 9999999999999 AND PriceFriday = FLOOR(PriceFriday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceSaturday CHECK (PriceSaturday BETWEEN 0 AND 9999999999999 AND PriceSaturday = FLOOR(PriceSaturday)),
    CONSTRAINT CK_TicketPriceForHourItem_PriceSunday CHECK (PriceSunday BETWEEN 0 AND 9999999999999 AND PriceSunday = FLOOR(PriceSunday))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceForHourItem_TicketPriceForHourId_Hour ON dbo.TicketPriceForHourItem (TicketPriceForHourId, [Hour]);

-- TicketPriceHourSetting — Tham số giá theo giờ của khách sạn (CF-18): cách chọn mốc và số giờ chuyển sang giá ngày (MOD-04, F02).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: EHourTierMode (◐ tên và tên giá trị do AI đặt, SRS chỉ nêu nghĩa). Duy nhất HotelId: mỗi khách sạn tối đa một dòng (BR-M04-068).
-- Chưa có dòng nghĩa là dùng mặc định HourTierMode 0 và HourToDayAfterHours trống (CR-07); chỉ tạo hoặc sửa, không có nút xoá (nên không có Status). Có đủ bốn cột kiểm toán.
CREATE TABLE dbo.TicketPriceHourSetting (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M04-001)
    HourTierMode                  tinyint         NOT NULL CONSTRAINT DF_TicketPriceHourSetting_HourTierMode DEFAULT (0), -- EHourTierMode: 0 SmallestNotBelow (mốc nhỏ nhất không nhỏ hơn số giờ tính), 1 LargestNotAbove (mốc lớn nhất không vượt quá số giờ tính); chỉ thêm giá trị ở cuối (CR-02); áp cho giá giờ và phụ phí
    HourToDayAfterHours           int             NULL, -- 1..24; trống = không chuyển sang giá ngày (BR-M04-068, BR-M04-069); chỉ áp cho giá giờ
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_TicketPriceHourSetting PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceHourSetting_HourTierMode CHECK (HourTierMode IN (0, 1)),
    CONSTRAINT CK_TicketPriceHourSetting_HourToDayAfterHours CHECK (HourToDayAfterHours IS NULL OR HourToDayAfterHours BETWEEN 1 AND 24)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceHourSetting_HotelId ON dbo.TicketPriceHourSetting (HotelId);

-- TicketPriceEALCheckIn — Tiêu đề (header) phụ phí đến sớm và về muộn của (loại phòng, nhóm nguồn khách); các mốc nằm ở TicketPriceEALCheckInItem (MOD-04, F03).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F03_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Không có enum. Không có Code (BR-M04-041); không có Status mà dùng IsActive theo SRS.
-- Name duy nhất vĩnh viễn trong cùng HotelId, chỉ mục thường, kể cả tiêu đề đã tắt (BR-M04-042, chặt hơn INV-10 của hợp đồng 0.4.44 nên được phép). Tối đa MỘT tiêu đề IsActive = 1 cho mỗi (HotelId, RoomTypeId, PartnerGroupId): chỉ mục duy nhất LỌC theo IsActive (BR-M04-089) — ngoại lệ có chủ đích của quy ước "không lọc" ở A-60.
-- IsActive luôn 0 khi thêm, chỉ bật được khi đã có mốc ở một trong hai Type (BR-M04-088: mã kiểm, cần bảng mốc). RoomTypeId và PartnerGroupId không đổi sau lần lưu đầu (BR-M04-044). PartnerGroupId (MOD-03, INV-37) và RoomTypeId (MOD-02, INV-16) cùng HotelId: máy chủ kiểm. Có đủ bốn cột kiểm toán.
CREATE TABLE dbo.TicketPriceEALCheckIn (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M04-001)
    PartnerGroupId                int             NOT NULL, -- nhóm nguồn khách của MOD-03, cùng HotelId (BR-M04-077, INV-37); không đổi sau lần lưu đầu
    RoomTypeId                    int             NOT NULL, -- loại phòng của MOD-02, cùng HotelId (INV-16); không đổi sau lần lưu đầu
    Name                          nvarchar(200)   NOT NULL,
    IsActive                      bit             NOT NULL CONSTRAINT DF_TicketPriceEALCheckIn_IsActive DEFAULT (0), -- luôn 0 khi thêm (BR-M04-088); 1 = tham gia tra giá VW-08
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_TicketPriceEALCheckIn PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceEALCheckIn_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceEALCheckIn_HotelId_Name ON dbo.TicketPriceEALCheckIn (HotelId, Name);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceEALCheckIn_HotelId_RoomTypeId_PartnerGroupId_Active ON dbo.TicketPriceEALCheckIn (HotelId, RoomTypeId, PartnerGroupId) WHERE IsActive = 1;
CREATE NONCLUSTERED INDEX IX_TicketPriceEALCheckIn_RoomTypeId ON dbo.TicketPriceEALCheckIn (RoomTypeId);
CREATE NONCLUSTERED INDEX IX_TicketPriceEALCheckIn_PartnerGroupId ON dbo.TicketPriceEALCheckIn (PartnerGroupId);

-- TicketPriceEALCheckInItem — Mốc giờ lệch của phụ phí đến sớm (Type 0) và về muộn (Type 1): mỗi mốc có bảy giá theo thứ trong tuần (MOD-04, F03).
-- Nguồn: doc/modules/MOD-04_bang-gia/05_du-lieu.md và 04_F03_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Duy nhất (TicketPriceEALCheckInId, Type, Hour) (BR-M04-049): Hour trùng giữa hai Type là hợp lệ. Enum: ETicketPriceEALCheckInItemType.
-- KHÔNG có HotelId, KHÔNG có bốn cột kiểm toán, KHÔNG có Status theo SRS (BR-M04-053, OQ-M04-009 còn mở): khách sạn của mốc là khách sạn của tiêu đề cha, mọi truy vấn nối qua TicketPriceEALCheckIn (máy chủ kiểm); dấu vết sửa nằm ở AuditLog của core (BR-M04-057).
-- ◐ [CẦN XÁC NHẬN] CHECK giá nguyên đồng 0..9999999999999 (BR-M04-005; OQ-M04-001 còn mở). ◐ DEFAULT (1) của IsNET theo "true khi ghi".
CREATE TABLE dbo.TicketPriceEALCheckInItem (
    Id                            int             IDENTITY(1,1) NOT NULL,
    TicketPriceEALCheckInId       int             NOT NULL, -- tiêu đề cha TicketPriceEALCheckIn; không đổi sau khi tạo
    [Type]                        tinyint         NOT NULL, -- ETicketPriceEALCheckInItemType: 0 CheckInSom (đến sớm), 1 CheckOutMuon (về muộn); hệ thống tự gán theo bảng đang thao tác, không sửa sau khi lưu (BR-M04-047); chỉ thêm giá trị ở cuối (CR-02)
    [Hour]                        int             NOT NULL, -- số giờ lệch so với giờ chuẩn 0..24 (BR-M04-048); 0 hợp lệ; không trùng trong cùng tiêu đề và cùng Type
    PriceMonday                   decimal(15,2)   NOT NULL, -- VND, số nguyên đồng 0..9,999,999,999,999 (BR-M04-005, BR-M04-050)
    PriceTuesday                  decimal(15,2)   NOT NULL,
    PriceWednesday                decimal(15,2)   NOT NULL,
    PriceThursday                 decimal(15,2)   NOT NULL,
    PriceFriday                   decimal(15,2)   NOT NULL,
    PriceSaturday                 decimal(15,2)   NOT NULL,
    PriceSunday                   decimal(15,2)   NOT NULL,
    IsNET                         bit             NULL CONSTRAINT DF_TicketPriceEALCheckInItem_IsNET DEFAULT (1), -- giá đã gồm thuế phí; hệ thống luôn ghi true (BR-M04-079); trống (mốc nạp ngoài) = theo IsNET của dịch vụ EAL_IN (Type 0) hoặc EAL_OUT (Type 1)
    CONSTRAINT PK_TicketPriceEALCheckInItem PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TicketPriceEALCheckInItem_Type CHECK ([Type] IN (0, 1)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_Hour CHECK ([Hour] BETWEEN 0 AND 24),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceMonday CHECK (PriceMonday BETWEEN 0 AND 9999999999999 AND PriceMonday = FLOOR(PriceMonday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceTuesday CHECK (PriceTuesday BETWEEN 0 AND 9999999999999 AND PriceTuesday = FLOOR(PriceTuesday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceWednesday CHECK (PriceWednesday BETWEEN 0 AND 9999999999999 AND PriceWednesday = FLOOR(PriceWednesday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceThursday CHECK (PriceThursday BETWEEN 0 AND 9999999999999 AND PriceThursday = FLOOR(PriceThursday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceFriday CHECK (PriceFriday BETWEEN 0 AND 9999999999999 AND PriceFriday = FLOOR(PriceFriday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceSaturday CHECK (PriceSaturday BETWEEN 0 AND 9999999999999 AND PriceSaturday = FLOOR(PriceSaturday)),
    CONSTRAINT CK_TicketPriceEALCheckInItem_PriceSunday CHECK (PriceSunday BETWEEN 0 AND 9999999999999 AND PriceSunday = FLOOR(PriceSunday))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TicketPriceEALCheckInItem_TicketPriceEALCheckInId_Type_Hour ON dbo.TicketPriceEALCheckInItem (TicketPriceEALCheckInId, [Type], [Hour]);

-- TimeSystem — Ngày hệ thống của khách sạn (MOD-11, F01). Bảng HỆ THỐNG tự quản: KHÔNG có bốn cột kiểm toán, KHÔNG có Status, không có thao tác xoá (BR-M11-004).
-- Nguồn: doc/modules/MOD-11_dong-ngay/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-10, A-59, A-60 (decisions.md).
-- Duy nhất: HotelId — đúng MỘT dòng mỗi khách sạn (INV-24, BR-M11-002). Không có enum. Date chỉ đổi qua Đóng ngày, Mở lại ngày (TX-08) và Sửa ngày hệ thống (TX-18); mỗi lần đổi có một dòng nhật ký đóng ngày đi kèm, ghi trong cùng giao dịch.
-- ClockDate, LagDays là cột TÍNH RA, không lưu (F01). Dòng được tạo khi nhận EV-18 (BR-M11-010), không phải dữ liệu khởi tạo nên không có seed.
-- ◐ [CẦN XÁC NHẬN] CK_TimeSystem_Date (chỉ ngày thuần, giờ 00:00:00) do AI đặt làm lưới an toàn của BR-M11-003; không đặt cận 2000-01-01 hay cận trên (BR-M11-011 chỉ áp lúc tạo; cận trên theo ngày đồng hồ nên máy chủ kiểm).
CREATE TABLE dbo.TimeSystem (
    Id        int          IDENTITY(1,1) NOT NULL, -- nội bộ, không công bố qua VW-01
    HotelId   int          NOT NULL, -- khách sạn (A-10); đúng một dòng mỗi khách sạn
    Date      datetime2    NOT NULL, -- ngày hệ thống (business date), ngày thuần: giờ luôn 00:00:00 (BR-M11-003); kiểu datetime2 theo F01
    CONSTRAINT PK_TimeSystem PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TimeSystem_Date CHECK (Date = CAST(CAST(Date AS date) AS datetime2))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TimeSystem_HotelId ON dbo.TimeSystem (HotelId);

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

-- NightAuditAvailability — Số phòng khả dụng theo loại phòng, chốt lúc Đóng ngày (MOD-11, F02). CHỈ GHI THÊM trong TX-08, không sửa, không xoá (INV-01, BR-M11-060).
-- Nguồn: doc/modules/MOD-11_dong-ngay/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-10, A-59, A-60 (decisions.md).
-- Duy nhất: (NightAuditLogId, RoomTypeId) — mỗi loại phòng một dòng cho mỗi dòng Close. Không có enum. KHÔNG có bốn cột kiểm toán, KHÔNG có Status, KHÔNG có HotelId (SRS không nêu; khách sạn suy ra từ dòng nhật ký Close mang NightAuditLogId).
-- Dòng Close trước bản 0.4.0 không có dòng ở bảng này (báo cáo tính trực tiếp). AvailableRooms bằng 0 vẫn ghi dòng. NightAuditLogId là mã dòng Close của nhật ký đóng ngày; RoomTypeId là mã loại phòng cùng khách sạn (kiểm ở máy chủ, không khoá ngoại).
-- ◐ [CẦN XÁC NHẬN] Khoá chính TỔ HỢP (NightAuditLogId, RoomTypeId) theo SRS ("đề xuất") thay cho Id IDENTITY của A-60 (đã có tiền lệ khoá chính tổ hợp ở các bảng nội bộ khác); CK_NightAuditAvailability_AvailableRooms và IX_NightAuditAvailability_RoomTypeId (cột tham chiếu cho đếm tham chiếu DC-12, A-62 điểm 7) do AI đặt.
CREATE TABLE dbo.NightAuditAvailability (
    NightAuditLogId  int  NOT NULL, -- mã dòng Close của nhật ký đóng ngày vừa ghi trong cùng giao dịch (BR-M11-060)
    RoomTypeId       int  NOT NULL, -- loại phòng của khách sạn có ít nhất một phòng thuộc khu vực cho thuê phòng
    AvailableRooms   int  NOT NULL, -- số phòng đang sử dụng, thuộc khu vực cho thuê phòng, không có khoá hiệu lực tại ngày vừa đóng; từ 0 trở lên, không sửa sau khi ghi
    CONSTRAINT PK_NightAuditAvailability PRIMARY KEY CLUSTERED (NightAuditLogId, RoomTypeId),
    CONSTRAINT CK_NightAuditAvailability_AvailableRooms CHECK (AvailableRooms >= 0)
);
CREATE NONCLUSTERED INDEX IX_NightAuditAvailability_RoomTypeId ON dbo.NightAuditAvailability (RoomTypeId);

-- Reservation — Đơn đặt phòng: phần đầu của đơn (người đặt, đối tác, nhóm nguồn khách, hình thức thanh toán, tạm giữ) (MOD-06, M06-F02; sửa ở F04, ẩn danh người đặt ở F09). Gồm nhiều phòng-đơn (ReservationRoom).
-- Nguồn: doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md và 04_F02_*.md, 04_F04_*.md (bảng Trường dữ liệu); hợp đồng DC-06, INV-30, mục 2.3. Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: EReservationRoomStatus, ERentalType (enums.md).
-- Duy nhất: BookingReference toàn hệ thống (DC-06); (HotelId, OnlineCode) khi OnlineCode khác trống (INV-30, BR-M06-170) — chỉ mục LỌC theo SRS (ngoại lệ có chủ đích của quy ước "không lọc" ở A-60, như RoomBlock). KHÔNG có thao tác xoá (BR-M06-005) nên KHÔNG có cột Status kiểu bit.
-- Status KHÔNG phải cờ sử dụng: là trạng thái của đơn, luôn bằng hàm của các phòng-đơn (BR-M06-004, INV-11), cùng enum với ReservationRoom.Status (BR-M06-003). Chỉ HotelId, PartnerId, PartnerGroupId, OrdererCustomerId trỏ tới bản ghi cùng khách sạn (INV-37): máy chủ kiểm, không khoá ngoại.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-06): DEFAULT (1) của Status; PaymentId cho trống; IsBreakfast (cột của đơn theo bảng Trường F02/F04, 05_du-lieu.md không liệt kê); CK_Reservation_OrdererFullName, CK_Reservation_OnlineCode, CK_Reservation_HoldUntil; chỉ mục thường IX_Reservation_*.
CREATE TABLE dbo.Reservation (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M06-002)
    BookingReference              nvarchar(20)    NOT NULL, -- mã đặt phòng BK-<năm>-<số 5 chữ số>, máy chủ cấp, duy nhất toàn hệ thống, mã mờ không ai phân tích (DC-06, BR-M06-028)
    Status                        tinyint         NOT NULL CONSTRAINT DF_Reservation_Status DEFAULT (1), -- EReservationRoomStatus: 0 NoShow, 1 Booked, 2 Cancel, 3 Checkin, 4 Checkout; hàm của các phòng-đơn (BR-M06-004); ◐ DEFAULT 1 vì đơn mới luôn là Booked
    PartnerId                     int             NOT NULL, -- đối tác (MOD-03), cùng HotelId (INV-37); đổi chỉ qua M06-F04-CHANGE_PARTNER (BR-M06-118)
    PartnerGroupId                int             NOT NULL, -- nhóm nguồn khách (MOD-03), cùng HotelId (INV-37); áp giá cho toàn đơn; đổi chỉ qua M06-F04-CHANGE_PRICE_GROUP (BR-M06-053)
    PaymentId                     int             NULL,     -- hình thức thanh toán dự kiến, nhãn tham khảo (MOD-01, D15, BR-M06-033); bắt buộc khi tạo ở form, trống với dữ liệu nhập từ nguồn khác (mục 2.3 hợp đồng) ◐
    BookingStatusId               int             NULL,     -- nguồn đặt phòng (MOD-01), nhãn tham khảo, không phải trạng thái đơn (BR-M06-033, OQ-M06-004)
    OrdererCustomerId             int             NULL,     -- khách người đặt (MOD-03), cùng HotelId (INV-37); giữ nguyên khi ẩn danh hoá, đổi khi nhận EV-30 (BR-M06-105, BR-M06-127)
    OrdererFullName               nvarchar(100)   NOT NULL, -- họ tên người đặt; bị ghi đè bằng hằng "ĐÃ ẨN DANH" khi nhận EV-24 (BR-M06-105)
    OrdererPhone                  nvarchar(20)    NULL,     -- lưu nguyên văn; "ít nhất một trong điện thoại và email" kiểm ở lệnh, không ở cột (D88, BR-M06-185, BR-M06-186); trống khi ẩn danh hoá
    OrdererEmail                  nvarchar(100)   NULL,     -- như OrdererPhone
    IsVisitors                    bit             NOT NULL CONSTRAINT DF_Reservation_IsVisitors DEFAULT (0), -- true là khách đoàn, ưu tiên phòng thông nhau khi xếp phòng
    BookingName                   nvarchar(100)   NULL,     -- tên đoàn hoặc sự kiện
    ColorVisitors                 nvarchar(20)    NULL,     -- màu hiển thị lịch, không phải dữ liệu nghiệp vụ
    OnlineCode                    nvarchar(100)   NULL,     -- mã đặt phòng bên ngoài / ChannelOrderCode của CMD-08; cắt khoảng trắng đầu cuối, rỗng thì lưu NULL (BR-M06-170, BR-M06-171)
    RentalType                    tinyint         NOT NULL, -- ERentalType: 0 Day (theo ngày), 1 Hour (theo giờ); đổi chỉ giờ sang ngày, một chiều, qua M06-F04-CHANGE_RENTAL_TYPE (BR-M06-120)
    AutoMoveToMain                bit             NOT NULL CONSTRAINT DF_Reservation_AutoMoveToMain DEFAULT (0), -- true: mọi ghi tiền của đơn điền sẵn sổ quỹ chung; false: Folio của phòng-đơn (DC-17, BR-M06-116)
    IsHold                        bit             NOT NULL CONSTRAINT DF_Reservation_IsHold DEFAULT (0), -- tạm giữ phòng (D93): vẫn giữ phòng như Booked nhưng bị chặn Check-in tới khi Xác nhận đặt phòng; chỉ bật được lúc tạo đơn (BR-M06-227)
    HoldUntil                     datetime2       NULL,     -- hạn nhắc quá hạn của đơn tạm giữ, giờ UTC+7, không tự nhả phòng; chỉ có nghĩa khi IsHold = 1, bỏ cờ thì xoá (BR-M06-227)
    IsBreakfast                   bit             NOT NULL CONSTRAINT DF_Reservation_IsBreakfast DEFAULT (0), -- ◐ có bữa sáng của đơn; sao sang ReservationRoom.IsBreakfast khi tạo hoặc thêm phòng (BR-M06-029)
    Note                          nvarchar(2000)  NULL,
    CreatedDate                   datetime2       NOT NULL, -- ghi một lần lúc tạo đơn; công bố qua VW-04 (BR-M06-177)
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59), vd. đơn do CMD-08 của kênh bán tạo
    UpdatedDate                   datetime2       NULL,     -- cũng là mốc chống sửa đồng thời ExpectedUpdatedDate (BR-M06-206)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Reservation PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Reservation_Status CHECK (Status IN (0, 1, 2, 3, 4)),
    CONSTRAINT CK_Reservation_RentalType CHECK (RentalType IN (0, 1)),
    CONSTRAINT CK_Reservation_OrdererFullName CHECK (LEN(OrdererFullName) > 0 AND OrdererFullName = LTRIM(RTRIM(OrdererFullName))), -- ◐ lưới an toàn của BR-M06-021 (họ tên người đặt có giá trị)
    CONSTRAINT CK_Reservation_OnlineCode CHECK (OnlineCode IS NULL OR (LEN(OnlineCode) > 0 AND OnlineCode = LTRIM(RTRIM(OnlineCode)))), -- ◐ "trống" luôn là NULL, để chỉ mục duy nhất lọc đúng (BR-M06-170)
    CONSTRAINT CK_Reservation_HoldUntil CHECK (HoldUntil IS NULL OR IsHold = 1) -- ◐ bỏ cờ IsHold thì xoá HoldUntil (BR-M06-227)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Reservation_BookingReference ON dbo.Reservation (BookingReference); -- duy nhất toàn hệ thống (DC-06); tìm đơn theo mã đặt phòng (BR-M06-014)
CREATE UNIQUE NONCLUSTERED INDEX UX_Reservation_HotelId_OnlineCode ON dbo.Reservation (HotelId, OnlineCode) WHERE OnlineCode IS NOT NULL; -- chốt cuối INV-30 / BR-M06-170: mỗi mã đơn kênh tối đa một đơn trong khách sạn; so hoa thường theo collation CSDL (_config.json); nhiều đơn OnlineCode trống là bình thường
CREATE NONCLUSTERED INDEX IX_Reservation_HotelId_Status ON dbo.Reservation (HotelId, Status); -- ◐ danh sách đơn theo trạng thái, VW-04 (BR-M06-014)
CREATE NONCLUSTERED INDEX IX_Reservation_HotelId_CreatedDate ON dbo.Reservation (HotelId, CreatedDate); -- ◐ lọc VW-04 theo khoảng ngày tạo đơn (BR-M06-177)
CREATE NONCLUSTERED INDEX IX_Reservation_PartnerId ON dbo.Reservation (PartnerId); -- ◐ đếm tham chiếu khi xoá hoặc ngừng đối tác (MOD-03, DC-12) và bộ lọc Đối tác (BR-M06-014)
CREATE NONCLUSTERED INDEX IX_Reservation_PartnerGroupId ON dbo.Reservation (PartnerGroupId); -- ◐ đếm tham chiếu nhóm nguồn khách (MOD-03, DC-12)
CREATE NONCLUSTERED INDEX IX_Reservation_PaymentId ON dbo.Reservation (PaymentId); -- ◐ đếm tham chiếu hình thức thanh toán (MOD-01, DC-12)
CREATE NONCLUSTERED INDEX IX_Reservation_BookingStatusId ON dbo.Reservation (BookingStatusId); -- ◐ đếm tham chiếu nguồn đặt phòng (MOD-01, DC-12)
CREATE NONCLUSTERED INDEX IX_Reservation_OrdererCustomerId ON dbo.Reservation (OrdererCustomerId); -- ◐ đếm tham chiếu khách (MOD-03, DC-12) và bộ xử lý EV-24, EV-30 tìm đơn theo mã khách (BR-M06-105, BR-M06-127)

-- ReservationRoom — Phòng-đơn: một dòng cho MỖI phòng trong đơn; ĐỐI TƯỢNG GIỮ TRẠNG THÁI của luồng 1 (RR.Booked, RR.Checkin, RR.Checkout, RR.Cancel, RR.NoShow; K01–K12) (MOD-06, M06-F02; xếp phòng F03, sửa F04, Check-in F05, Đổi phòng F06, Check-out F07, Huỷ / NoShow F08, hoàn tác F10, F14, F15).
-- Nguồn: doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md và 04_F02_*.md, 04_F04_*.md, 04_F05_*.md, 04_F07_*.md (bảng Trường dữ liệu); hợp đồng mục 2.3, INV-15, GAP-46. Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: EReservationRoomStatus, ERentalType (enums.md).
-- Duy nhất: một phòng tối đa MỘT phòng-đơn Checkin (BR-M06-163, INV-15) — chỉ mục duy nhất LỌC theo Status = 3, ngoại lệ có chủ đích của quy ước "không lọc" ở A-60 (SRS đòi rõ, như RoomBlock). Phần còn lại của INV-15 (hai phòng-đơn Booked / Checkin cùng RoomId không giao khoảng chiếm) KHÔNG biểu diễn được ở DB: máy chủ khoá Room và kiểm (BR-M06-165).
-- Nights, GuestCount, họ tên khách đại diện, số dư Folio là cột TÍNH RA, không lưu (F04, OQ-M06-041). ExpectedStatus, ExpectedRoomId, ExpectedDate, ExpectedUpdatedDate, RequestId, các Reason là tham số lệnh, không phải cột (BR-M06-206; RequestId lưu ở bảng khoá chống lặp của nền tảng). Không có thao tác xoá (BR-M06-005).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-06): DEFAULT (1) của Status; StdCheckInTime / StdCheckOutTime kiểu time(0); CK_ReservationRoom_Dates, CK_ReservationRoom_RoomId_Checkin; chỉ mục thường IX_ReservationRoom_*.
CREATE TABLE dbo.ReservationRoom (
    Id                            int             IDENTITY(1,1) NOT NULL,
    ReservationId                 int             NOT NULL, -- đơn cha; HotelId kế thừa của đơn (BR-M06-002)
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến, chép từ đơn lúc ghi (BR-M06-002); RoomTypeId và RoomId phải cùng HotelId (BR-M06-001): máy chủ kiểm
    RoomTypeId                    int             NOT NULL, -- loại phòng (MOD-02); đổi qua Đổi phòng (Checkin, F06) và M06-F04-CHANGE_ROOM_TYPE (Booked, BR-M06-052)
    RoomId                        int             NULL,     -- phòng (MOD-02); trống tới khi xếp phòng; chỉ đổi qua gán phòng (Booked, F03), Đổi phòng (Checkin, F06) và hai trường hợp đặt về trống: đổi loại phòng ở Sửa đơn (F04) và Hoàn tác Huỷ / NoShow khi phòng đã bị giữ (F15) (INV-06); PHẢI có trước Check-in (BR-M06-061)
    Status                        tinyint         NOT NULL CONSTRAINT DF_ReservationRoom_Status DEFAULT (1), -- EReservationRoomStatus: 0 NoShow, 1 Booked, 2 Cancel, 3 Checkin, 4 Checkout (BR-M06-003); phòng-đơn mới luôn là Booked; ◐ DEFAULT theo "mặc định 1" của F02
    RentalType                    tinyint         NOT NULL, -- ERentalType: 0 Day (theo ngày), 1 Hour (theo giờ); bằng RentalType của đơn (F04)
    CheckInTime                   datetime2       NOT NULL, -- ngày giờ nhận dự kiến (Booked: không nhỏ hơn ngày hệ thống khi đổi, BR-M06-048); dữ liệu cũ dùng làm giờ nhận thực khi ActualCheckInTime trống
    CheckOutTime                  datetime2       NOT NULL, -- ngày giờ trả (dự kiến, cắt lại khi rời sớm hoặc ra trong ngày nhận phòng, BR-M06-159, BR-M06-179); ngày trả sau ngày nhận, riêng 0 đêm thì bằng ngày nhận (BR-M06-023, BR-M06-179)
    Adults                        int             NOT NULL, -- số khách người lớn mỗi phòng, 0 đến 100 (BR-M06-036, BR-M06-060); mặc định theo RoomType.GuestNumber do máy chủ điền
    Childrens                     int             NOT NULL CONSTRAINT DF_ReservationRoom_Childrens DEFAULT (0), -- trẻ em, 0 đến 100
    Babies                        int             NOT NULL CONSTRAINT DF_ReservationRoom_Babies DEFAULT (0), -- em bé, 0 đến 100
    IsBreakfast                   bit             NOT NULL CONSTRAINT DF_ReservationRoom_IsBreakfast DEFAULT (0), -- có bữa sáng; theo đơn khi thêm phòng (BR-M06-060)
    Note                          nvarchar(1000)  NULL,     -- 1000 ký tự theo từ điển dữ liệu (OQ-M06-018 còn mở: giao diện cũ cho 2000)
    IsDefaultPrice                bit             NOT NULL CONSTRAINT DF_ReservationRoom_IsDefaultPrice DEFAULT (1), -- true: giá lấy từ bảng giá; false: giá thủ công (nghĩa theo hợp đồng, OQ-M06-001 đã đóng)
    Price                         decimal(15,2)   NOT NULL CONSTRAINT DF_ReservationRoom_Price DEFAULT (0), -- VND, số nguyên đồng 0..9,999,999,999,999, LUÔN đã gồm thuế phí (BR-M06-204); chỉ là giá nhập MỘT giá cho mọi đêm khi IsDefaultPrice = 0, KHÔNG phải giá chốt (giá chốt từng đêm ở bảng dòng giá); nhập theo từng đêm thì để 0 (BR-M06-027, BR-M06-054)
    ActualCheckInTime             datetime2       NULL,     -- giờ vào thực UTC+7, ghi khi Check-in; trống = chưa xảy ra; xoá khi hoàn tác Check-in (BR-M06-068, BR-M06-110); sửa chỉ qua M06-F04-EDIT_ACTUAL_CHECKIN (BR-M06-121)
    ActualCheckOutTime            datetime2       NULL,     -- giờ rời thực UTC+7, ghi khi Check-out; trống = chưa xảy ra; xoá khi hoàn tác Check-out (BR-M06-124, BR-M06-148)
    StdCheckInTime                time(0)         NULL,     -- giờ chuẩn nhận phòng của khách sạn sao vào phòng-đơn lúc tạo (CF-07); trống = dùng giờ chuẩn hiện hành (CR-14); ◐ time(0): chỉ giờ phút như Hotel.SettingCheckInTime
    StdCheckOutTime               time(0)         NULL,     -- giờ chuẩn trả phòng, như StdCheckInTime
    StatusDateSystem              date            NULL,     -- ngày hệ thống lúc Status đổi lần gần nhất (Check-in, Check-out, Huỷ, NoShow, ba hoàn tác); Đổi phòng KHÔNG ghi; trống = chưa đổi lần nào (BR-M06-012, GAP-06)
    PrevStatusDateSystem          date            NULL,     -- giá trị cũ của StatusDateSystem ngay trước lần đổi, để hoàn tác khôi phục rồi về trống (BR-M06-012, GAP-43)
    StatusChangedAt               datetime2       NULL,     -- thời điểm UTC+7 Status đổi gần nhất, ghi cùng StatusDateSystem; hoàn tác Check-in đặt về trống; dùng cho thời hạn CF-48 (BR-M06-012, BR-M06-234, D93; OQ-M06-079 còn mở)
    PrevHousekeepingStatus        tinyint         NULL,     -- EHousekeepingStatus (0..4) của phòng ngay TRƯỚC khi Check-out đặt Dirty: Check-out đọc Room.HousekeepingStatus qua VW-07 dưới khoá Room độc quyền rồi ghi cột này cùng TX-04; hoàn tác Check-out (K11 → EV-27 → K67) mang giá trị này rồi đặt về trống; trống = chưa Check-out hoặc đã hoàn tác (A-81, Q-73 điểm 3; thêm cột nhờ script migration CR-01 khi sinh mã)
    CheckInUndoCount              int             NOT NULL CONSTRAINT DF_ReservationRoom_CheckInUndoCount DEFAULT (0), -- số lần hoàn tác Check-in, tăng 1 mỗi lần (BR-M06-110)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- cũng là mốc chống sửa đồng thời; mọi lệnh đổi trạng thái / phòng ghi UpdatedUser và UpdatedDate để MOD-08 lấy ActorUser, ActedAt qua VW-03 (BR-M06-162, BR-M06-206)
    UpdatedUser                   int             NULL,
    RatePlanId                    int             NULL,     -- gói giá của phòng-đơn; CỘT CHỜ để trống (A-237 (8), K6-3): NULL = gói mặc định, phần mềm chưa ghi và chưa đọc
    CONSTRAINT PK_ReservationRoom PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ReservationRoom_Status CHECK (Status IN (0, 1, 2, 3, 4)),
    CONSTRAINT CK_ReservationRoom_RentalType CHECK (RentalType IN (0, 1)),
    CONSTRAINT CK_ReservationRoom_Adults CHECK (Adults BETWEEN 0 AND 100),
    CONSTRAINT CK_ReservationRoom_Childrens CHECK (Childrens BETWEEN 0 AND 100),
    CONSTRAINT CK_ReservationRoom_Babies CHECK (Babies BETWEEN 0 AND 100),
    CONSTRAINT CK_ReservationRoom_Price CHECK (Price BETWEEN 0 AND 9999999999999 AND Price = FLOOR(Price)), -- số nguyên đồng (DC-11, BR-M06-027)
    CONSTRAINT CK_ReservationRoom_CheckInUndoCount CHECK (CheckInUndoCount >= 0),
    CONSTRAINT CK_ReservationRoom_PrevHousekeepingStatus CHECK (PrevHousekeepingStatus IS NULL OR PrevHousekeepingStatus BETWEEN 0 AND 4), -- cùng miền EHousekeepingStatus của Room (A-81)
    CONSTRAINT CK_ReservationRoom_Dates CHECK (CAST(CheckOutTime AS date) >= CAST(CheckInTime AS date)), -- ◐ chỉ so phần ngày: 0 đêm (ra trong ngày nhận phòng) và thuê giờ cùng ngày hợp lệ, giờ trả có thể nhỏ hơn giờ nhận (BR-M06-048, BR-M06-179)
    CONSTRAINT CK_ReservationRoom_RoomId_Checkin CHECK (Status <> 3 OR RoomId IS NOT NULL) -- ◐ phòng-đơn Checkin PHẢI có phòng (BR-M06-061)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ReservationRoom_RoomId_Checkin ON dbo.ReservationRoom (RoomId) WHERE Status = 3 AND RoomId IS NOT NULL; -- chốt cuối INV-15 / BR-M06-163, BR-M06-164: một phòng tối đa một phòng-đơn Checkin; người ghi sau nhận ERR-ROOM; áp cho mọi bản ghi hiệu lực, dọn dữ liệu trùng (NA-25) trước khi bật
CREATE NONCLUSTERED INDEX IX_ReservationRoom_ReservationId ON dbo.ReservationRoom (ReservationId); -- ◐ nạp các phòng-đơn của một đơn, tính lại Status của đơn (BR-M06-004, BR-M06-008)
CREATE NONCLUSTERED INDEX IX_ReservationRoom_ReservationId_HotelId_CheckInTime ON dbo.ReservationRoom (ReservationId, HotelId, CheckInTime); -- ◐ sắp danh sách đơn theo ngày đến = giờ nhận sớm nhất của đơn (F-06-01; scripts/sql/2026-12-10_reservation-room-chi-muc-sap-ngay-den.sql)
CREATE NONCLUSTERED INDEX IX_ReservationRoom_RoomTypeId ON dbo.ReservationRoom (RoomTypeId); -- ◐ đếm tham chiếu loại phòng (MOD-02, DC-12) và tồn theo loại phòng (VW-02, BR-M06-038)
CREATE NONCLUSTERED INDEX IX_ReservationRoom_RoomId ON dbo.ReservationRoom (RoomId); -- ◐ đếm tham chiếu phòng (MOD-02, DC-12)
CREATE NONCLUSTERED INDEX IX_ReservationRoom_HotelId_RoomId_Status_CheckInTime_CheckOutTime ON dbo.ReservationRoom (HotelId, RoomId, Status, CheckInTime, CheckOutTime); -- ◐ phòng-đơn giữ phòng theo khoảng ngày (VW-02, VW-03; INV-15 kiểm khoảng chiếm)
CREATE NONCLUSTERED INDEX IX_ReservationRoom_HotelId_Status_CheckOutTime ON dbo.ReservationRoom (HotelId, Status, CheckOutTime) INCLUDE (CheckInTime, RentalType); -- ◐ nạp phòng-đơn đang giữ chỗ khi kiểm phòng trống (VW-02, BR-M06-038; A-238, scripts/sql/2026-12-27_reservation-room-chi-muc-kiem-ton.sql)

-- ReservationRoomPrice — Giá chốt từng đêm của phòng-đơn thuê theo ngày; sổ cái giá CHỈ GHI THÊM (MOD-06, M06-F02; cắt đêm ở F04, F07).
-- Nguồn: doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md và 04_F02_*.md, 04_F04_*.md (bảng Trường dữ liệu); hợp đồng mục 2.3 (GAP-27, OQ-M06-003). Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: EReservationRoomStatus (enums.md).
-- Duy nhất: MỘT dòng IsEffective = 1 cho mỗi (ReservationRoomId, Date) (OQ-M06-003) — chỉ mục duy nhất LỌC theo IsEffective = 1 vì đêm bị cắt giữ lại dòng với IsEffective = 0 (không xoá, INV-01); ngoại lệ có chủ đích của quy ước "không lọc" ở A-60. Bảng nhật ký AUD2: chỉ CreatedDate, CreatedUser; không có cột người sửa nên mỗi lần đổi Price / RoomId / IsEffective ghi AuditLog (INV-21).
-- Chỉ phòng-đơn RentalType ngày có dòng giá (BR-M06-050). Date là ngày thuần, giờ 00:00:00 (F02). Không có thao tác xoá. RoomId của dòng giá trống khi phòng-đơn chưa xếp phòng (XF-02 bước 3, từ điển dữ liệu cũ ghi bắt buộc); HotelId chép từ đơn, bất biến, cùng HotelId của RoomId (BR-M06-002, INV-16).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-06): CK_ReservationRoomPrice_Date (chỉ ngày thuần, như TicketPriceForDay / TimeSystem), CK_ReservationRoomPrice_Price (nguyên đồng 0..9999999999999, như MOD-04); chỉ mục thường IX_ReservationRoomPrice_*.
CREATE TABLE dbo.ReservationRoomPrice (
    Id                            int             IDENTITY(1,1) NOT NULL,
    ReservationRoomId             int             NOT NULL, -- phòng-đơn (cùng HotelId)
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến, chép từ đơn lúc ghi (cột mới GAP-27, BR-M06-002)
    RoomId                        int             NULL,     -- phòng (MOD-02); trống khi chưa xếp phòng; theo phòng của phòng-đơn: đổi khi gán phòng (BR-M06-042) và Đổi phòng, chỉ các đêm từ ngày hệ thống trở đi (BR-M06-071, BR-M06-072)
    [Date]                        datetime2       NOT NULL, -- ngày của đêm; ngày thuần giờ 00:00:00 (◐ CK_ReservationRoomPrice_Date)
    Price                         decimal(15,2)   NOT NULL, -- VND, số nguyên đồng 0..9,999,999,999,999 (DC-11); giá chốt của đêm, đã gồm thuế phí khi nhập tay (BR-M06-204); 0 là giá hợp lệ; đổi chỉ từ ngày hệ thống trở đi (BR-M06-053, BR-M06-054)
    IsEffective                   bit             NOT NULL CONSTRAINT DF_ReservationRoomPrice_IsEffective DEFAULT (1), -- true; false khi đêm bị cắt do sửa ngày, rời sớm hoặc ra trong ngày nhận phòng, không xoá dòng (BR-M06-050, BR-M06-159, BR-M06-179)
    IsNET                         bit             NULL,     -- giá đã gồm thuế phí; sao từ dòng giá ngày của MOD-04 lúc chốt; trống = theo IsNET của dịch vụ ROOM_DAY (CR-14); giá nhập tay luôn true (BR-M06-204, D66, D91)
    Status                        tinyint         NOT NULL, -- EReservationRoomStatus: đồng bộ theo phòng-đơn cha (BR-M06-064, BR-M06-080, BR-M06-092); đêm mới ghi cùng trạng thái phòng-đơn (1 Booked khi tạo)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    IsManual                      bit             NOT NULL CONSTRAINT DF_ReservationRoomPrice_IsManual DEFAULT (0), -- ĐỔI 2026-12-03 theo dev (UI-06-01-14, R-06-04-17): đêm có giá NHẬP TAY (tạo đơn / thêm phòng giá tay, đêm kéo dài của phòng-đơn giá tay, sửa giá theo đêm); R-06-04-16 / -18 / -20 bỏ qua đêm này; «tra lại bảng giá» đặt 0. Thêm bằng scripts/sql/2026-12-03_reservation-room-price-is-manual.sql (dòng của phòng-đơn IsDefaultPrice = 0 được điền 1)
    RatePlanId                    int             NULL,     -- gói giá của đêm; CỘT CHỜ để trống (A-237 (8), K6-3): NULL = gói mặc định, phần mềm chưa ghi và chưa đọc
    CONSTRAINT PK_ReservationRoomPrice PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ReservationRoomPrice_Date CHECK ([Date] = CAST(CAST([Date] AS date) AS datetime2)),
    CONSTRAINT CK_ReservationRoomPrice_Price CHECK (Price BETWEEN 0 AND 9999999999999 AND Price = FLOOR(Price)),
    CONSTRAINT CK_ReservationRoomPrice_Status CHECK (Status IN (0, 1, 2, 3, 4))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ReservationRoomPrice_ReservationRoomId_Date_Effective ON dbo.ReservationRoomPrice (ReservationRoomId, [Date]) WHERE IsEffective = 1; -- một dòng hiệu lực mỗi đêm (OQ-M06-003, mục 2.3 hợp đồng); lọc vì đêm bị cắt giữ dòng cũ
CREATE NONCLUSTERED INDEX IX_ReservationRoomPrice_ReservationRoomId ON dbo.ReservationRoomPrice (ReservationRoomId); -- ◐ nạp mọi dòng giá của phòng-đơn kể cả đêm bị cắt (BR-M06-017, VW-03)
CREATE NONCLUSTERED INDEX IX_ReservationRoomPrice_RoomId ON dbo.ReservationRoomPrice (RoomId); -- ◐ đếm tham chiếu phòng (MOD-02, DC-12)

-- RoomMoveHistory — Lịch sử đổi phòng của phòng-đơn đang ở: mỗi lần Đổi phòng một dòng (MOD-06, M06-F06). CHỈ GHI THÊM, không sửa, không xoá (INV-01, BR-M06-005, BR-M06-074).
-- Nguồn: doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md và 04_F06_*.md (bảng Trường dữ liệu); hợp đồng mục 2.3 (GAP-27, T37, OQ-M06-021). Quy ước chung: A-58, A-59, A-60 (decisions.md). Không enum, không ràng buộc duy nhất.
-- Bảng nhật ký AUD2: chỉ CreatedDate, CreatedUser (không có UpdatedDate, UpdatedUser, không Status). HotelId chép từ đơn, bất biến (BR-M06-002); FromRoomId, ToRoomId, FromRoomTypeId, ToRoomTypeId phải cùng HotelId (INV-16): máy chủ kiểm, không khoá ngoại.
-- MovedDate là thời điểm thật của lần đổi (giờ UTC+7); MovedDateSystem là ngày hệ thống lúc đổi, chỉ để tra cứu — từ hợp đồng 0.4.43 (D91) GATE-06 không đọc cột này vì Đổi phòng không đổi Status hay số liệu tiền (BR-M06-012).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-06): tên và NULL của FromRoomTypeId, ToRoomTypeId (OQ-M06-021 còn mở: hợp đồng không đặt tên cột; dòng cũ trống theo CR-01); MovedDateSystem cho NULL (dòng cũ có thể trống, F06 "bắt buộc với dòng ghi mới" do máy chủ kiểm); CK_RoomMoveHistory_Reason, CK_RoomMoveHistory_Rooms; chỉ mục thường IX_RoomMoveHistory_*.
CREATE TABLE dbo.RoomMoveHistory (
    Id                            int             IDENTITY(1,1) NOT NULL,
    ReservationRoomId             int             NOT NULL, -- phòng-đơn được đổi
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của đơn, bất biến (cột mới GAP-27, BR-M06-002)
    FromRoomId                    int             NOT NULL, -- phòng cũ (MOD-02): bằng RoomId của phòng-đơn ngay trước khi đổi, không được trống (QĐ #33, BR-M06-071, BR-M06-074)
    ToRoomId                      int             NOT NULL, -- phòng mới (MOD-02): cùng hoặc khác loại phòng, khác phòng cũ (BR-M06-069)
    FromRoomTypeId                int             NULL,     -- ◐ [CẦN XÁC NHẬN: OQ-M06-021] loại phòng của phòng cũ lúc đổi (MOD-02); dòng cũ trống (CR-01)
    ToRoomTypeId                  int             NULL,     -- ◐ [CẦN XÁC NHẬN: OQ-M06-021] loại phòng của phòng mới lúc đổi (MOD-02); dòng cũ trống (CR-01)
    MovedDate                     datetime2       NOT NULL, -- thời điểm đổi theo đồng hồ giờ Việt Nam UTC+7 lúc ghi (BR-M06-071)
    MovedDateSystem               date            NULL,     -- ngày hệ thống lúc đổi (đọc dưới khoá chia sẻ TimeSystem), chỉ để tra cứu, bất biến; bắt buộc với dòng ghi mới (hợp đồng 0.4.40, T37) nhưng dòng cũ có thể trống (CR-01) ◐
    Reason                        nvarchar(500)   NOT NULL, -- lý do đổi phòng, bắt buộc ở mọi lần đổi (BR-M06-069, BR-M06-071)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm ghi
    CreatedUser                   int             NOT NULL, -- người đổi phòng; 0 = Hệ thống (A-59)
    CONSTRAINT PK_RoomMoveHistory PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_RoomMoveHistory_Reason CHECK (LEN(Reason) > 0 AND Reason = LTRIM(RTRIM(Reason))), -- ◐ "Lý do không được để trống" sau khi cắt khoảng trắng (BR-M06-069)
    CONSTRAINT CK_RoomMoveHistory_Rooms CHECK (FromRoomId <> ToRoomId) -- ◐ phòng mới khác phòng hiện tại (BR-M06-069)
);
CREATE NONCLUSTERED INDEX IX_RoomMoveHistory_ReservationRoomId ON dbo.RoomMoveHistory (ReservationRoomId); -- ◐ xem lịch sử đổi phòng của một phòng-đơn
CREATE NONCLUSTERED INDEX IX_RoomMoveHistory_FromRoomId ON dbo.RoomMoveHistory (FromRoomId); -- ◐ đếm tham chiếu phòng (MOD-02, DC-12)
CREATE NONCLUSTERED INDEX IX_RoomMoveHistory_ToRoomId ON dbo.RoomMoveHistory (ToRoomId); -- ◐ đếm tham chiếu phòng (MOD-02, DC-12)
CREATE NONCLUSTERED INDEX IX_RoomMoveHistory_FromRoomTypeId ON dbo.RoomMoveHistory (FromRoomTypeId); -- ◐ đếm tham chiếu loại phòng (MOD-02, DC-12)
CREATE NONCLUSTERED INDEX IX_RoomMoveHistory_ToRoomTypeId ON dbo.RoomMoveHistory (ToRoomTypeId); -- ◐ đếm tham chiếu loại phòng (MOD-02, DC-12)

-- ReservationRoomCustomer — Khách trong phòng: mỗi lần gán một khách vào một phòng-đơn là một dòng (MOD-06, M06-F09; nhập từ file ở F13). Bảng NHẬT KÝ AUD2: chỉ CreatedDate, CreatedUser.
-- Nguồn: doc/modules/MOD-06_dat-phong-luu-tru/05_du-lieu.md và 04_F09_*.md, 04_F13_*.md (bảng Trường dữ liệu); hợp đồng mục 2.3 (GAP-27, D88). Quy ước chung: A-58, A-59, A-60 (decisions.md). Không enum.
-- KHÔNG có ràng buộc duy nhất ở DB (05_du-lieu.md ghi "Không có"): một khách có nhiều dòng sau khi đã rời, và "khách đang ở (chưa có CheckOutTime) không gán lần hai vào chính phòng-đơn đó" (BR-M06-098) do máy chủ kiểm trong TX-10 dưới khoá ReservationRoom độc quyền. Gỡ khách là ghi CheckOutTime, không xoá dòng (BR-M06-101).
-- Không có cột người sửa nên mỗi lần sửa giờ hoặc đổi NoIdDocument ghi AuditLog / nhật ký thao tác của core (BR-M06-010, BR-M06-183). HotelId chép từ đơn, bất biến, cùng HotelId của CustomerId (INV-37): máy chủ kiểm, không khoá ngoại. Số giấy tờ, họ tên, ngày sinh KHÔNG lưu ở đây (thuộc hồ sơ khách của MOD-03, BR-M06-018, BR-M06-201).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-06): CK_ReservationRoomCustomer_CheckOutTime (một dòng, BR-M06-216); hai chỉ mục thường IX_ReservationRoomCustomer_*.
CREATE TABLE dbo.ReservationRoomCustomer (
    Id                            int             IDENTITY(1,1) NOT NULL,
    ReservationRoomId             int             NOT NULL, -- phòng-đơn Booked hoặc Checkin của đơn đang mở (BR-M06-096, BR-M06-098)
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của đơn, bất biến (cột mới GAP-27, BR-M06-002)
    CustomerId                    int             NOT NULL, -- khách (MOD-03), chưa ẩn danh hoá, cùng HotelId của đơn (INV-37, BR-M06-173); đổi sang mã khách giữ khi nhận EV-30 (BR-M06-127)
    CheckInTime                   datetime2       NOT NULL, -- giờ vào riêng của khách (UTC+7); khách gán lúc Booked được đặt bằng ActualCheckInTime khi Check-in, gán lúc Checkin mặc định giờ máy chủ (BR-M06-098, BR-M06-216)
    CheckOutTime                  datetime2       NULL,     -- giờ rời riêng của khách; trống nghĩa là đang ở (BR-M06-101, BR-M06-216)
    NoIdDocument                  bit             NOT NULL CONSTRAINT DF_ReservationRoomCustomer_NoIdDocument DEFAULT (0), -- ô tick "Không có giấy tờ" (D88): true cho phép Check-in khi khách chưa có số và loại giấy tờ; giá trị lưu true mà khách đã đủ giấy tờ thì bị bỏ qua và công bố false (BR-M06-182, BR-M06-183); dòng cũ coi như false
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    CONSTRAINT PK_ReservationRoomCustomer PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ReservationRoomCustomer_CheckOutTime CHECK (CheckOutTime IS NULL OR CheckOutTime >= CheckInTime) -- ◐ "Giờ rời không được nhỏ hơn giờ vào" (BR-M06-216); các cận theo giờ hiện tại và giờ trả dự kiến cần đồng hồ hoặc bảng khác nên máy chủ kiểm
);
CREATE NONCLUSTERED INDEX IX_ReservationRoomCustomer_ReservationRoomId_CustomerId ON dbo.ReservationRoomCustomer (ReservationRoomId, CustomerId); -- ◐ khách của phòng-đơn và kiểm "đang ở chưa rời" (BR-M06-098); VW-21
CREATE NONCLUSTERED INDEX IX_ReservationRoomCustomer_CustomerId ON dbo.ReservationRoomCustomer (CustomerId); -- ◐ đếm tham chiếu khách (MOD-03, DC-12), bộ xử lý EV-30 và GATE-11 tìm theo mã khách (BR-M06-104, BR-M06-127)

-- StayDeclaration — Hồ sơ khai báo lưu trú: một dòng cho mỗi khách trong mỗi phòng-đơn, cộng một dòng "thiếu khách" khi phòng-đơn chưa có khách (MOD-07, F01; F02, F03, F06 ghi thêm cột trạng thái, lỗi, dọn dữ liệu cá nhân).
-- Nguồn: doc/modules/MOD-07_khai-bao-luu-tru/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: EStayDeclarationStatus, EIdentificationType, EStayDeclarationErrorCode (enums.md). Máy trạng thái SM-07; trạng thái luồng 6 của 16_NEW_BusinessFlow.md: KB.ChuaDu 0, KB.SanSang 1, KB.DaXuat 2, KB.DaKhaiBao 3, KB.Loi 4.
-- Duy nhất: (HotelId, ReservationRoomId, CustomerId) vĩnh viễn, không lọc (BR-M07-011). CustomerId trống = dòng thiếu khách; chỉ mục duy nhất của SQL Server coi các NULL là bằng nhau nên cùng một lúc chỉ có tối đa một dòng thiếu khách cho mỗi phòng-đơn (BR-M07-012). KHÔNG có cột Status kiểu bit: Status là tinyint theo SM-07 (BR-M07-006). KHÔNG xoá dòng (BR-M07-005, BR-M07-067): hết thời hạn lưu chỉ làm trống cột cá nhân; dòng không còn dùng chỉ đặt IsObsolete.
-- Cột TÍNH RA, không lưu: GuestKind, Deadline, BirthdayHint, RetentionDueDate, YearsStored (BR-M07-015, BR-M07-041). RequestId (DC-08) lưu ở sổ lệnh của nền tảng, không phải cột ở đây. Số giấy tờ lưu nguyên văn ở IdentificationCard, KHÔNG mã hoá (D90, BR-M07-004). BookingReference (ô tìm của F01) đọc từ đơn qua khung nhìn, không phải cột ở đây.
-- Dữ liệu cá nhân của khách (Q-05, PC-4, OQ-M07-009, OQ-M07-033): FullName, IdentificationCard, Note, ErrorMessage được làm trống sau khi dọn (BR-M07-050, BR-M07-067). Danh sách cột phải dọn còn chờ pháp chế nên DB KHÔNG đặt CHECK trạng thái đã dọn; chỉ ghi nhận cột theo SRS.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-07): NoIdDocument NOT NULL DEFAULT 0; Status không có DEFAULT; CK_StayDeclaration_ErrorCode, CK_StayDeclaration_ContentVersion, CK_StayDeclaration_ExportedContentVersion, CK_StayDeclaration_DeclaredContentVersion, CK_StayDeclaration_IdDocRevision; bảy chỉ mục thường ngoài chỉ mục duy nhất.
CREATE TABLE dbo.StayDeclaration (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của phòng-đơn, bất biến sau khi tạo (BR-M07-001)
    ReservationId                 int             NOT NULL, -- mã đơn của phòng-đơn (MOD-06), đọc từ VW-03; không khoá ngoại (BR-M07-010)
    ReservationRoomId             int             NOT NULL, -- mã phòng-đơn (MOD-06) đang Checkin hoặc Checkout; không khoá ngoại (BR-M07-010, BR-M07-011)
    CustomerId                    int             NULL,     -- mã khách (MOD-03) cùng HotelId với hồ sơ (BR-M07-072); NULL = dòng thiếu khách (BR-M07-012); đổi sang khách giữ khi gộp khách (BR-M07-063); không khoá ngoại
    RoomId                        int             NULL,     -- phòng hiện tại của phòng-đơn (MOD-02), đọc từ VW-03; chỉ để hiển thị (BR-M07-013); không khoá ngoại
    FullName                      nvarchar(100)   NULL,     -- họ tên khách, nội dung khai báo; làm trống sau khi dọn (BR-M07-013, BR-M07-050); dữ liệu cá nhân
    NationalityId                 int             NULL,     -- quốc tịch khách (lõi, do SSO đồng bộ, A-58), bản sao lúc làm mới; nội dung khai báo; không bị dọn (BR-M07-050); không khoá ngoại
    NationalityCode               nvarchar(10)    NULL,     -- bản chép mã quốc tịch để hiển thị; KHÔNG dùng xác định loại khách (BR-M07-014, BR-M07-015)
    IdentificationCard            nvarchar(50)    NULL,     -- số giấy tờ NGUYÊN VĂN như khi làm mới, không mã hoá, không che (D90, BR-M07-004); NULL sau khi dọn; so trực tiếp để nhận biết đổi (BR-M07-016); dữ liệu cá nhân
    IdentificationType            tinyint         NULL,     -- EIdentificationType: 0 CitizenId, 1 IdentityCard, 2 Passport, 3 DrivingLicense, 9 Other; NULL khi khách chưa có loại và ở dòng thiếu khách; không phải dữ liệu cá nhân, không bị dọn (BR-M07-087, BR-M07-088)
    NoIdDocument                  bit             NOT NULL CONSTRAINT DF_StayDeclaration_NoIdDocument DEFAULT (0), -- bản sao cờ Không có giấy tờ của khách trong phòng-đơn (VW-21); false ở dòng thiếu khách; chỉ để hiển thị, không làm ContentVersion tăng (BR-M07-089, BR-M07-097)
    ArrivedAt                     datetime2       NULL,     -- giờ đến = ActualCheckInTime của phòng-đơn (giờ Việt Nam UTC+7), cho mọi khách và dòng thiếu khách (BR-M07-003, BR-M07-013); NULL = THIEU_NGAY_DEN
    DepartedOn                    date            NULL,     -- ngày đi: ngày CheckOutTime riêng của khách, hoặc ngày hệ thống lúc Check-out; NULL khi phòng-đơn đang Checkin (BR-M07-013)
    MissingCodes                  nvarchar(200)   NULL,     -- các mã thiếu ngăn bằng dấu chấm phẩy (THIEU_KHACH; THIEU_GIAY_TO; THIEU_LOAI_GIAY_TO; THIEU_NGAY_DEN; QUOC_TICH_KHONG_TRA_DUOC); NULL hoặc rỗng = dữ liệu đủ; do bộ chuyển đổi định dạng định nghĩa nên danh sách mở, KHÔNG CHECK miền (BR-M07-014, BR-M07-028)
    IdDocRevision                 int             NULL,     -- bản sao IdDocRevision của khách lúc làm mới, chỉ để hiển thị, KHÔNG dùng so nội dung (BR-M07-016); NULL ở dòng thiếu khách, hồ sơ tạo trước 0.4.0 và sau khi dọn (BR-M07-050)
    Status                        tinyint         NOT NULL, -- EStayDeclarationStatus (SM-07): 0 Incomplete (Chưa đủ), 1 Ready (Sẵn sàng), 2 Exported (Đã xuất), 3 Declared (Đã khai báo), 4 Error (Lỗi); giá trị thêm sau chỉ thêm ở cuối (CR-02); máy chủ đặt theo LF-M07-02, không DEFAULT ở DB
    ContentVersion                int             NOT NULL CONSTRAINT DF_StayDeclaration_ContentVersion DEFAULT (1), -- từ 1; tăng 1 mỗi lần làm mới thấy cột nội dung khai báo đổi (BR-M07-016)
    ExportedContentVersion        int             NULL,     -- ContentVersion lúc xuất file gần nhất (BR-M07-026)
    DeclaredContentVersion        int             NULL,     -- ContentVersion lúc xác nhận Đã khai báo (BR-M07-035)
    DeadlineBasisAt               datetime2       NULL,     -- mốc tính hạn khai báo: bằng ArrivedAt khi tạo; đặt lại khi Đã khai báo về Chưa đủ hoặc Khai báo lại (BR-M07-017, BR-M07-041, BR-M07-059)
    LastExportId                  int             NULL,     -- lô xuất gần nhất chứa hồ sơ (bảng lô xuất của module này); không khoá ngoại (BR-M07-026)
    ErrorCode                     nvarchar(50)    NULL,     -- EStayDeclarationErrorCode: KHONG_DOC_DUOC_GIAY_TO, LOI_TAO_FILE, CONG_TU_CHOI; NULL sau Thử lại (BR-M07-027, BR-M07-030, BR-M07-038, BR-M07-039)
    ErrorMessage                  nvarchar(500)   NULL,     -- thông điệp lỗi, KHÔNG chứa số giấy tờ (BR-M07-004, BR-M07-096); làm trống sau khi dọn (BR-M07-050)
    Note                          nvarchar(500)   NULL,     -- ghi chú lúc xác nhận; thêm tiền tố "Cần huỷ khai báo; " khi Check-in bị hoàn tác (BR-M07-035, BR-M07-058); làm trống sau khi dọn (BR-M07-050)
    DeclaredAt                    datetime2       NULL,     -- thời điểm xác nhận Đã khai báo (BR-M07-035)
    DeclaredBy                    int             NULL,     -- mã người dùng của core bấm xác nhận (BR-M07-035)
    IsObsolete                    bit             NOT NULL CONSTRAINT DF_StayDeclaration_IsObsolete DEFAULT (0), -- true = hồ sơ không còn dùng: phòng-đơn rời Checkin/Checkout, dòng thiếu khách khi đã có khách, hồ sơ của khách bị gộp trùng khoá (BR-M07-005, BR-M07-010, BR-M07-063)
    IsPersonalDataCleared         bit             NOT NULL CONSTRAINT DF_StayDeclaration_IsPersonalDataCleared DEFAULT (0), -- true sau khi dọn dữ liệu cá nhân (ẩn danh hoá hoặc hết thời hạn lưu CF-25); hồ sơ đã dọn đóng băng với làm mới (BR-M07-018, BR-M07-050, BR-M07-067)
    PersonalDataClearedAt         datetime2       NULL,     -- thời điểm dọn (BR-M07-050, BR-M07-056)
    ErasureRequestedAt            datetime2       NULL,     -- thời điểm xử lý EV-24 với hồ sơ Đã khai báo còn trong thời hạn lưu; có giá trị thì đóng băng với làm mới và ẩn khỏi M07-F01, M07-F03, M07-F04 (BR-M07-018, BR-M07-099)
    CheckinRevertedAt             datetime2       NULL,     -- thời điểm xử lý EV-25 với hồ sơ Đã khai báo; NULL nếu Check-in không bị hoàn tác (BR-M07-058)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59): sự kiện không mang người thực hiện (BR-M07-007)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_StayDeclaration PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StayDeclaration_Status CHECK (Status IN (0, 1, 2, 3, 4)),
    CONSTRAINT CK_StayDeclaration_IdentificationType CHECK (IdentificationType IS NULL OR IdentificationType IN (0, 1, 2, 3, 9)),
    CONSTRAINT CK_StayDeclaration_ErrorCode CHECK (ErrorCode IS NULL OR ErrorCode IN (N'KHONG_DOC_DUOC_GIAY_TO', N'LOI_TAO_FILE', N'CONG_TU_CHOI')),
    CONSTRAINT CK_StayDeclaration_ContentVersion CHECK (ContentVersion >= 1),
    CONSTRAINT CK_StayDeclaration_ExportedContentVersion CHECK (ExportedContentVersion IS NULL OR ExportedContentVersion >= 1),
    CONSTRAINT CK_StayDeclaration_DeclaredContentVersion CHECK (DeclaredContentVersion IS NULL OR DeclaredContentVersion >= 1),
    CONSTRAINT CK_StayDeclaration_IdDocRevision CHECK (IdDocRevision IS NULL OR IdDocRevision >= 0)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_StayDeclaration_HotelId_ReservationRoomId_CustomerId ON dbo.StayDeclaration (HotelId, ReservationRoomId, CustomerId); -- BR-M07-011, BR-M07-012; NULL CustomerId tính là một giá trị
CREATE NONCLUSTERED INDEX IX_StayDeclaration_HotelId_ArrivedAt ON dbo.StayDeclaration (HotelId, ArrivedAt); -- lọc khoảng ngày đến ở F01, F04, F07; GATE-06, NA-31; tác vụ dọn hết thời hạn lưu (BR-M07-021, BR-M07-054, BR-M07-065, BR-M07-067)
CREATE NONCLUSTERED INDEX IX_StayDeclaration_HotelId_Status ON dbo.StayDeclaration (HotelId, Status); -- lọc theo trạng thái ở F01, F03, F04, F06; GATE-05, GATE-11 (BR-M07-021, BR-M07-037, BR-M07-044, BR-M07-052)
CREATE NONCLUSTERED INDEX IX_StayDeclaration_CustomerId ON dbo.StayDeclaration (CustomerId); -- tìm hồ sơ theo khách khi nhận EV-24, EV-29, EV-30 và kiểm GATE-11 (luôn kèm HotelId, BR-M07-001); đếm tham chiếu khi xoá khách (DC-12)
CREATE NONCLUSTERED INDEX IX_StayDeclaration_ReservationId ON dbo.StayDeclaration (ReservationId); -- gom hồ sơ theo đơn khi Làm mới theo đơn (LF-M07-01); đếm tham chiếu (DC-12)
CREATE NONCLUSTERED INDEX IX_StayDeclaration_RoomId ON dbo.StayDeclaration (RoomId); -- đếm tham chiếu khi xoá phòng (DC-12)
CREATE NONCLUSTERED INDEX IX_StayDeclaration_NationalityId ON dbo.StayDeclaration (NationalityId); -- lọc Trong nước / Nước ngoài (GuestKind tính từ NationalityId, BR-M07-015) và đếm tham chiếu (DC-12)
CREATE NONCLUSTERED INDEX IX_StayDeclaration_LastExportId ON dbo.StayDeclaration (LastExportId); -- tìm hồ sơ của một lô: xoá file sớm khi lô không còn hồ sơ Đã xuất, dọn file của khách (BR-M07-029, BR-M07-051)

-- StayDeclarationHistory — Lịch sử đổi trạng thái của hồ sơ khai báo lưu trú (MOD-07, F01; cũng được F02, F03, F06 ghi). CHỈ GHI THÊM: không sửa, không xoá (BR-M07-002, BR-M07-005).
-- Nguồn: doc/modules/MOD-07_khai-bao-luu-tru/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: EStayDeclarationStatus, EStayDeclarationTrigger (enums.md). Máy trạng thái SM-07 (luồng 6, KB.*).
-- Biến thể AUD2 (05_du-lieu.md): chỉ CreatedDate và CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. Không có ràng buộc duy nhất: một hồ sơ có nhiều dòng, một lần làm mới có thể ghi hai dòng liên tiếp (BR-M07-017).
-- Detail chỉ chứa mã (ví dụ mã thiếu hoặc mã lỗi), KHÔNG chứa họ tên hay số giấy tờ (BR-M07-004); nên bảng không có dữ liệu cá nhân (Q-05) và không bị dọn.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-07): CHECK miền của Trigger (19 mã của SRS) và của FromStatus, ToStatus; chỉ mục IX_StayDeclarationHistory_StayDeclarationId_CreatedDate cho hộp thoại Xem chi tiết (BR-M07-022).
CREATE TABLE dbo.StayDeclarationHistory (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của hồ sơ, bất biến (BR-M07-001)
    StayDeclarationId             int             NOT NULL, -- hồ sơ khai báo vừa đổi (bảng hồ sơ của module này); không khoá ngoại
    FromStatus                    tinyint         NULL,     -- EStayDeclarationStatus; NULL khi hồ sơ mới tạo hoặc khi sự kiện không đổi Status (BR-M07-002, BR-M07-050, BR-M07-058)
    ToStatus                      tinyint         NOT NULL, -- EStayDeclarationStatus: 0 Incomplete, 1 Ready, 2 Exported, 3 Declared, 4 Error (cùng bảng giá trị với Status của hồ sơ)
    [Trigger]                     nvarchar(50)    NOT NULL, -- EStayDeclarationTrigger: nguyên nhân đổi (mã sự kiện EV-xx hoặc tên thao tác); Trigger là từ khoá T-SQL nên luôn viết trong ngoặc vuông (BR-M07-002)
    ExportId                      int             NULL,     -- lô xuất liên quan (bảng lô xuất của module này); chỉ có ở dòng xuất file; không khoá ngoại (BR-M07-026)
    Detail                        nvarchar(200)   NULL,     -- chỉ chứa mã (ví dụ mã thiếu, mã lỗi); KHÔNG chứa họ tên hay số giấy tờ (BR-M07-002, BR-M07-004)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm ghi (chỉ ghi thêm)
    CreatedUser                   int             NOT NULL, -- người thực hiện, mã người dùng của core; 0 = Hệ thống (A-59): sự kiện thiếu người thực hiện thì để Hệ thống (BR-M07-007)
    CONSTRAINT PK_StayDeclarationHistory PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StayDeclarationHistory_FromStatus CHECK (FromStatus IS NULL OR FromStatus IN (0, 1, 2, 3, 4)),
    CONSTRAINT CK_StayDeclarationHistory_ToStatus CHECK (ToStatus IN (0, 1, 2, 3, 4)),
    CONSTRAINT CK_StayDeclarationHistory_Trigger CHECK ([Trigger] IN (N'EV-03', N'EV-04', N'EV-08', N'EV-19', N'EV-20', N'EV-24', N'EV-25', N'EV-27', N'EV-28', N'EV-29', N'EV-30', N'REFRESH', N'EXPORT', N'CONFIRM', N'REPORT_ERROR', N'RETRY', N'REDECLARE', N'OBSOLETE', N'RETENTION'))
);
CREATE NONCLUSTERED INDEX IX_StayDeclarationHistory_StayDeclarationId_CreatedDate ON dbo.StayDeclarationHistory (StayDeclarationId, CreatedDate); -- danh sách lịch sử của một hồ sơ, thời gian giảm dần (BR-M07-022)

-- StayDeclarationExport — Lô xuất file khai báo lưu trú: mỗi lần Xác nhận xuất (mỗi 500 hồ sơ) là một dòng (MOD-07, F02).
-- Nguồn: doc/modules/MOD-07_khai-bao-luu-tru/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: EStayDeclarationExportResult (enums.md). Luồng 6 (K45): hồ sơ Sẵn sàng sang Đã xuất.
-- Biến thể AUD2 (05_du-lieu.md): chỉ CreatedDate và CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. Không có ràng buộc duy nhất: mỗi dòng là một lần xuất. Bảng KHÔNG chứa dữ liệu cá nhân; file nằm NGOÀI cơ sở dữ liệu (kho tệp tạm), tên file không chứa dữ liệu cá nhân (BR-M07-029, BR-M07-004).
-- Hồ sơ trong lô nối với lô bằng cột LastExportId của hồ sơ và ExportId của lịch sử; lô không có cột trỏ ngược. SelectedIds, SelectAllByFilter, RequestId là tham số lệnh, không lưu (RequestId nằm ở sổ lệnh của nền tảng, DC-08).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-07): CK_StayDeclarationExport_Result, _RowCount, _FailedCount, _FormatCode, _ArrivalDateRange và chỉ mục IX_StayDeclarationExport_HotelId_CreatedDate; DEFAULT 0 của RowCount, FailedCount, Result theo cột Mặc định của SRS.
CREATE TABLE dbo.StayDeclarationExport (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng khách sạn đã chọn, bất biến sau khi tạo (BR-M07-001)
    ArrivalDateFrom               date            NULL,     -- bộ lọc ngày đến lúc chọn hồ sơ, chỉ lưu để truy vết (BR-M07-024)
    ArrivalDateTo                 date            NULL,     -- bộ lọc ngày đến lúc chọn hồ sơ, chỉ lưu để truy vết (BR-M07-024)
    [RowCount]                    int             NOT NULL CONSTRAINT DF_StayDeclarationExport_RowCount DEFAULT (0), -- số hồ sơ đã vào file; RowCount là từ khoá T-SQL nên viết trong ngoặc vuông (BR-M07-031)
    FailedCount                   int             NOT NULL CONSTRAINT DF_StayDeclarationExport_FailedCount DEFAULT (0), -- số hồ sơ Lỗi trong lô (BR-M07-031)
    FormatCode                    nvarchar(50)    NOT NULL, -- mã bộ chuyển đổi định dạng đã dùng; lô cũ giữ mã đã dùng khi đổi cấu hình (BR-M07-028, BR-M07-048, BR-M07-093)
    FileName                      nvarchar(200)   NULL,     -- KhaiBaoLuuTru_<HotelId>_<yyyyMMdd_HHmmss>.<đuôi>; NULL khi chưa có file hoặc dựng lỗi (BR-M07-029)
    FileExpiresAt                 datetime2       NULL,     -- thời điểm tạo file cộng ExportFileRetentionHours của khách sạn (BR-M07-029, BR-M07-048)
    FileDeletedAt                 datetime2       NULL,     -- thời điểm xoá file tạm; có giá trị thì không tải được (BR-M07-029, BR-M07-032, BR-M07-051)
    Result                        tinyint         NOT NULL CONSTRAINT DF_StayDeclarationExport_Result DEFAULT (0), -- EStayDeclarationExportResult: 0 Creating (Đang tạo), 1 Succeeded (Thành công), 2 PartiallySucceeded (Thành công một phần), 3 Failed (Lỗi); giá trị thêm sau chỉ thêm ở cuối (CR-02)
    ErrorMessage                  nvarchar(500)   NULL,     -- thông điệp lỗi, KHÔNG chứa dữ liệu cá nhân (BR-M07-004, BR-M07-030)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm tạo lô
    CreatedUser                   int             NOT NULL, -- người bấm Xác nhận xuất, mã người dùng của core (A-59: 0 = Hệ thống)
    CONSTRAINT PK_StayDeclarationExport PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StayDeclarationExport_Result CHECK (Result IN (0, 1, 2, 3)),
    CONSTRAINT CK_StayDeclarationExport_RowCount CHECK ([RowCount] >= 0),
    CONSTRAINT CK_StayDeclarationExport_FailedCount CHECK (FailedCount >= 0),
    CONSTRAINT CK_StayDeclarationExport_FormatCode CHECK (LEN(FormatCode) > 0 AND FormatCode = LTRIM(RTRIM(FormatCode))),
    CONSTRAINT CK_StayDeclarationExport_ArrivalDateRange CHECK (ArrivalDateFrom IS NULL OR ArrivalDateTo IS NULL OR ArrivalDateFrom <= ArrivalDateTo) -- bộ lọc: ngày đầu không sau ngày cuối (F01)
);
CREATE NONCLUSTERED INDEX IX_StayDeclarationExport_HotelId_CreatedDate ON dbo.StayDeclarationExport (HotelId, CreatedDate); -- danh sách lô của khách sạn, mới nhất trước (M07-F02, BR-M07-032)

-- StayDeclarationSetting — Cấu hình khai báo lưu trú của khách sạn: hạn khai báo và giữ file xuất (CF-04), thời hạn lưu hồ sơ (CF-25), ngưỡng tuổi miễn số giấy tờ (CF-47), bộ chuyển đổi định dạng (MOD-07, F05).
-- Nguồn: doc/modules/MOD-07_khai-bao-luu-tru/05_du-lieu.md và 04_F05_*.md (bảng Trường dữ liệu); cột khớp mục 2.3 của hợp đồng. Quy ước chung: A-58, A-59, A-60 (decisions.md). Duy nhất HotelId: mỗi khách sạn tối đa một dòng (BR-M07-046). KHÔNG có enum.
-- Chưa có dòng nghĩa là dùng mặc định của CF-04, CF-25, CF-47 và bộ chuyển đổi mặc định; dòng được tạo khi Lưu lần đầu; chỉ tạo hoặc sửa, không có nút xoá (nên không có Status). Có đủ bốn cột kiểm toán. KHÔNG có cột danh sách mã quốc tịch: khách trong nước nhận biết bằng cờ trong nước của quốc tịch (BR-M07-015).
-- Giá trị mặc định (23:00, 08:00, 12, 4, 10, 12) và các khoảng còn [CẦN XÁC NHẬN] chờ pháp chế (OQ-M07-002, PC-2, PC-6, PC-10); DEFAULT ở DB lặp lại cột Mặc định của SRS để dòng tạo thiếu giá trị vẫn đúng theo CF-04, CF-25, CF-47.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-07): kiểu time(0) cho hai giờ trong ngày và CHECK giây bằng 0; CHECK khoảng của năm cột số theo BR-M07-047, BR-M07-091; CK_StayDeclarationSetting_NextDayBeforeCutoff theo BR-M07-092; CK_StayDeclarationSetting_FormatCode (trống luôn là NULL).
CREATE TABLE dbo.StayDeclarationSetting (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); duy nhất trong bảng, bất biến sau khi tạo (BR-M07-001, BR-M07-046)
    DomesticCutoffTime            time(0)         NOT NULL CONSTRAINT DF_StayDeclarationSetting_DomesticCutoffTime DEFAULT ('23:00'), -- giờ hạn trong ngày của khách Việt Nam, giờ và phút 00:00..23:59 (BR-M07-047, CF-04)
    DomesticNextDayDeadlineTime   time(0)         NOT NULL CONSTRAINT DF_StayDeclarationSetting_DomesticNextDayDeadlineTime DEFAULT ('08:00'), -- giờ hạn sáng hôm sau của khách Việt Nam đến sau giờ hạn trong ngày; PHẢI sớm hơn DomesticCutoffTime (BR-M07-047, BR-M07-092)
    ForeignDeadlineHours          int             NOT NULL CONSTRAINT DF_StayDeclarationSetting_ForeignDeadlineHours DEFAULT (12), -- số giờ kể từ lúc nhận phòng của khách nước ngoài: 1..72 (BR-M07-047)
    ExportFileRetentionHours      int             NOT NULL CONSTRAINT DF_StayDeclarationSetting_ExportFileRetentionHours DEFAULT (4), -- số giờ giữ file xuất: 1..24; đổi chỉ áp cho lô tạo sau (BR-M07-047, BR-M07-048)
    RecordRetentionYears          int             NOT NULL CONSTRAINT DF_StayDeclarationSetting_RecordRetentionYears DEFAULT (10), -- CF-25: số năm lưu hồ sơ, 1..30 (BR-M07-047, BR-M07-054, BR-M07-067)
    NoIdAgeThreshold              int             NOT NULL CONSTRAINT DF_StayDeclarationSetting_NoIdAgeThreshold DEFAULT (12), -- CF-47: ngưỡng tuổi miễn số giấy tờ khi khách tick Không có giấy tờ, 0..18; 0 = không miễn khách nào (BR-M07-091, BR-M07-094)
    FormatCode                    nvarchar(50)    NULL,     -- mã bộ chuyển đổi định dạng file xuất đã cài; NULL = bộ chuyển đổi mặc định chạy thử (BR-M07-093); danh sách mã do máy chủ kiểm, KHÔNG CHECK miền
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_StayDeclarationSetting PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StayDeclarationSetting_DomesticCutoffTime CHECK (DATEPART(SECOND, DomesticCutoffTime) = 0),
    CONSTRAINT CK_StayDeclarationSetting_DomesticNextDayDeadlineTime CHECK (DATEPART(SECOND, DomesticNextDayDeadlineTime) = 0),
    CONSTRAINT CK_StayDeclarationSetting_NextDayBeforeCutoff CHECK (DomesticNextDayDeadlineTime < DomesticCutoffTime), -- BR-M07-092 (D89, CF-04)
    CONSTRAINT CK_StayDeclarationSetting_ForeignDeadlineHours CHECK (ForeignDeadlineHours BETWEEN 1 AND 72),
    CONSTRAINT CK_StayDeclarationSetting_ExportFileRetentionHours CHECK (ExportFileRetentionHours BETWEEN 1 AND 24),
    CONSTRAINT CK_StayDeclarationSetting_RecordRetentionYears CHECK (RecordRetentionYears BETWEEN 1 AND 30),
    CONSTRAINT CK_StayDeclarationSetting_NoIdAgeThreshold CHECK (NoIdAgeThreshold BETWEEN 0 AND 18),
    CONSTRAINT CK_StayDeclarationSetting_FormatCode CHECK (FormatCode IS NULL OR (LEN(FormatCode) > 0 AND FormatCode = LTRIM(RTRIM(FormatCode))))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_StayDeclarationSetting_HotelId ON dbo.StayDeclarationSetting (HotelId); -- mỗi khách sạn tối đa một dòng (BR-M07-046)

-- Transaction — Sổ giao dịch (sổ cái tiền) của đơn đặt phòng: doanh thu, tiền phòng, phí huỷ, đền bù, giảm giá toàn đơn, thanh toán, đặt cọc, hoàn tiền, công nợ đối tác (MOD-08, F01–F09). SỔ CÁI CHỈ GHI THÊM (INV-01, BR-M08-002): không xoá; mọi cột bất biến trừ bốn cột Page, FolioReservationRoomId, ReferentId, ReferentType (chỉ đổi qua huỷ / chuyển trang / chuyển Folio, XF-08). Riêng giao dịch thanh toán (Nature 1) còn đổi UseReservationRoomId, RoomId khi chuyển Folio (F-08-05 R-08-05-37).
-- Nguồn: doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md (bảng cột của Transaction) và 04_F01..F09_*.md (bảng Trường dữ liệu); hợp đồng 03 DC-04, DC-05, DC-09, DC-11, DC-15, INV-25, INV-28, mục 2.3. Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Biến thể AUD2 (BR-M08-111): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status (sổ chỉ ghi thêm). Tên bảng trùng từ khoá T-SQL TRANSACTION nên viết dbo.[Transaction] (mọi chỗ gọi bảng này phải đặt trong ngoặc vuông).
-- Dấu lưu theo DC-09 (người dùng nhập số dương, hệ thống gán dấu): Revenue Total >= 0; Payment, Deposit, Receivable Total < 0; Refund Total > 0; dòng đảo dấu (CreateCancel) và dòng điều chỉnh (Edit) mang dấu ngược gốc; Quantity âm chỉ ở điều chỉnh, đền bù (COMPENSATION), giảm giá toàn đơn. Cặp giao dịch gốc + đảo dấu ở trang 100 cộng ra 0. Ràng buộc dấu cần đọc hàng khác (cặp huỷ, gốc) nên KHÔNG đặt ở DB — NA-16, NA-17 của Đóng ngày kiểm. Số dư (Balance) luôn tính ra, không lưu cột (INV-02).
-- Enum: Nature = EServiceNature (0 Revenue, 1 Payment), PaymentKind = EPaymentKind (0 Payment, 1 Deposit, 2 Refund, 3 Receivable), BillType = EBillType (0 Default, 1 BillItems), BindingCode = EBindingCode (MOD-02, đã có ở enums.md); ReferentType = EReferentType, PostMode = EPostMode (MOD-08, enums.md).
-- Duy nhất: (1) ReferentId của giao dịch ReferentType 1 CreateCancel (INV-25); (2) (UseReservationRoomId, DateSystem, BindingCode) cho giao dịch tiền phòng (INV-28, BR-M08-170, BR-M08-215) — cả hai là chỉ mục LỌC vì SRS đòi rõ điều kiện (ngoại lệ có chủ đích của quy ước "không lọc" ở A-60). Khoá chống lặp (HotelId, RequestId) KHÔNG ở bảng này mà ở bảng nền tảng lệnh (DC-08).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-08): CK_Transaction_Nature_PaymentKind, CK_Transaction_IsCash, CK_Transaction_IsDiscountTrans, CK_Transaction_ShiftId, CK_Transaction_CashShift, CK_Transaction_Referent, CK_Transaction_PaymentRef, CK_Transaction_ChargedToTime, CK_Transaction_HasRealCash, CK_Transaction_WholeVnd, CK_Transaction_Total, CK_Transaction_DateSystem, CK_Transaction_ServiceName; cách viết điều kiện lọc của UX_Transaction_UseReservationRoomId_DateSystem_BindingCode; bảy chỉ mục thường IX_Transaction_*.
CREATE TABLE dbo.[Transaction] (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10), chép từ đơn lúc ghi, BẤT BIẾN (BR-M08-001, GAP-27)
    ReservationId                 int             NOT NULL, -- đơn đặt phòng (MOD-06) cùng khách sạn
    UseReservationRoomId          int             NULL,     -- phòng-đơn phát sinh dịch vụ; trống chỉ khi loại dịch vụ có RequireRoom false (BR-M08-005, BR-M08-039); cùng đơn
    FolioReservationRoomId        int             NULL,     -- phòng-đơn chịu ghi nợ (Folio); TRỐNG = sổ quỹ chung; cùng đơn; ĐỔI ĐƯỢC qua chuyển Folio (BR-M08-069)
    RoomId                        int             NULL,     -- snapshot phòng của phòng-đơn phát sinh lúc ghi; không đổi khi đổi phòng (BR-M08-011)
    ServiceId                     int             NOT NULL, -- dịch vụ (MOD-02) cùng khách sạn
    ServiceName                   nvarchar(200)   NOT NULL, -- snapshot tên dịch vụ lúc ghi (DC-05)
    BindingCode                   varchar(50)     NULL,     -- snapshot mã gán EBindingCode của dịch vụ lúc ghi: ROOM_DAY, ROOM_HOUR, EAL_IN, EAL_OUT, CANCEL_FEE, COMPENSATION; trống nếu dịch vụ không được gán
    IsDiscountTrans               bit             NOT NULL CONSTRAINT DF_Transaction_IsDiscountTrans DEFAULT (0), -- snapshot Service.IsDiscountTrans: true = giảm giá toàn đơn (D69, D70, BR-M08-178)
    Nature                        tinyint         NOT NULL, -- EServiceNature: 0 Revenue, 1 Payment (gồm mọi PaymentKind); snapshot
    PaymentKind                   tinyint         NULL,     -- EPaymentKind: 0 Payment, 1 Deposit, 2 Refund, 3 Receivable; trống với Revenue; snapshot
    IsCash                        bit             NOT NULL CONSTRAINT DF_Transaction_IsCash DEFAULT (0), -- snapshot: thu / chi bằng tiền mặt (vào ca, INV-18); nguồn của SealCash ở Đóng ngày
    BillType                      tinyint         NOT NULL, -- EBillType: 0 Default, 1 BillItems (có dòng chi tiết); snapshot
    Page                          int             NOT NULL CONSTRAINT DF_Transaction_Page DEFAULT (1), -- trang (bill) 1..99 theo CF-08; 100 = giao dịch đã huỷ (DC-15); ĐỔI ĐƯỢC qua chuyển trang / huỷ
    Price                         decimal(15,2)   NOT NULL, -- đơn giá; giao dịch Payment mang dấu của Total (Quantity 1, Price = Total có dấu, BR-M08-052)
    Quantity                      decimal(15,3)   NOT NULL, -- khác 0; âm chỉ ở điều chỉnh một phần, điều chỉnh sau Check-out, đền bù, giảm giá toàn đơn và dòng đảo dấu (BR-M08-012)
    TaxRate                       decimal(5,3)    NOT NULL, -- phần trăm; snapshot [LỆCH: OQ-M08-002]
    ServiceRate                   decimal(5,3)    NOT NULL, -- phần trăm phí phục vụ; snapshot [LỆCH: OQ-M08-002]
    DiscountRate                  decimal(15,3)   NULL CONSTRAINT DF_Transaction_DiscountRate DEFAULT (0),  -- phần trăm chiết khấu 0..100 (BR-M08-042); trống đọc là 0
    DiscountPrice                 decimal(15,2)   NULL CONSTRAINT DF_Transaction_DiscountPrice DEFAULT (0), -- số tiền chiết khấu nhập; trống đọc là 0
    TotalDiscount                 decimal(15,2)   NOT NULL CONSTRAINT DF_Transaction_TotalDiscount DEFAULT (0), -- chiết khấu thực áp dụng, có dấu của Giá × Số lượng
    TotalFirstTax                 decimal(15,2)   NOT NULL, -- giá gốc thuần sau chiết khấu, trước thuế và phí
    TotalService                  decimal(15,2)   NOT NULL CONSTRAINT DF_Transaction_TotalService DEFAULT (0), -- phí dịch vụ
    TotalTax                      decimal(15,2)   NOT NULL CONSTRAINT DF_Transaction_TotalTax DEFAULT (0), -- thuế
    Total                         decimal(15,2)   NOT NULL, -- = TotalFirstTax + TotalService + TotalTax; mang dấu theo DC-09 (BR-M08-009)
    IsNET                         bit             NOT NULL, -- true = giá đã gồm thuế và phí; snapshot
    ReferentId                    int             NULL,     -- giao dịch liên quan (huỷ hoặc điều chỉnh); ĐỔI ĐƯỢC khi huỷ (BR-M08-061)
    ReferentType                  tinyint         NULL,     -- EReferentType: 0 Cancel, 1 CreateCancel, 2 Edit, 3 Replace; ĐỔI ĐƯỢC khi huỷ
    DateSystem                    datetime2       NOT NULL, -- ngày hệ thống lúc commit (BR-M08-007); datetime2 nhưng lưu giờ 00:00:00, so sánh theo phần ngày
    ShiftId                       int             NULL,     -- ca đang mở lúc ghi (MOD-10); trống với Revenue (BR-M08-018, INV-18)
    PaymentRef                    nvarchar(50)    NULL,     -- mã tham chiếu chuyển khoản / máy POS; chỉ giao dịch Nature Payment; 1..50 ký tự sau khi cắt khoảng trắng (BR-M08-118, BR-M08-188)
    PostMode                      tinyint         NULL CONSTRAINT DF_Transaction_PostMode DEFAULT (0), -- EPostMode: 0 Normal, 1 Adjustment (dòng của M08-F08); trống đọc là Normal (CR-14); bất biến
    HasRealCash                   bit             NOT NULL CONSTRAINT DF_Transaction_HasRealCash DEFAULT (1), -- 0 chỉ với dòng đảo dấu / đối ứng của khoản tiền mặt thuộc ca đã đóng mà người thực hiện xác nhận không có tiền mặt thật (BR-M08-193, D89)
    ChargedToTime                 datetime2       NULL,     -- giờ ra đã dùng để tính tiền (UTC+7); chỉ giao dịch ROOM_HOUR và EAL_OUT (BR-M08-138)
    TaxFormulaVersion             int             NULL CONSTRAINT DF_Transaction_TaxFormulaVersion DEFAULT (1), -- 1 = công thức hiện hành; trống đọc là 1
    Note                          nvarchar(500)   NULL,
    CreatedDate                   datetime2       NOT NULL, -- thời điểm ghi thật (giờ Việt Nam), khác DateSystem
    CreatedUser                   int             NOT NULL, -- người ghi; 0 = Hệ thống (A-59)
    CONSTRAINT PK_Transaction PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Transaction_ServiceName CHECK (LEN(ServiceName) > 0 AND ServiceName = LTRIM(RTRIM(ServiceName))),
    CONSTRAINT CK_Transaction_BindingCode CHECK (BindingCode IS NULL OR BindingCode IN ('ROOM_DAY', 'ROOM_HOUR', 'EAL_IN', 'EAL_OUT', 'CANCEL_FEE', 'COMPENSATION')),
    CONSTRAINT CK_Transaction_Nature_PaymentKind CHECK ((Nature = 0 AND PaymentKind IS NULL) OR (Nature = 1 AND PaymentKind IN (0, 1, 2, 3))),
    CONSTRAINT CK_Transaction_IsCash CHECK (IsCash = 0 OR (Nature = 1 AND PaymentKind IN (0, 1, 2))),
    CONSTRAINT CK_Transaction_IsDiscountTrans CHECK (IsDiscountTrans = 0 OR (Nature = 0 AND BillType = 0)),
    CONSTRAINT CK_Transaction_BillType CHECK (BillType IN (0, 1)),
    CONSTRAINT CK_Transaction_Page CHECK (Page BETWEEN 1 AND 100),
    CONSTRAINT CK_Transaction_Quantity CHECK (Quantity <> 0),
    CONSTRAINT CK_Transaction_Rates CHECK (TaxRate >= 0 AND ServiceRate >= 0 AND (DiscountRate IS NULL OR DiscountRate BETWEEN 0 AND 100) AND (DiscountPrice IS NULL OR DiscountPrice >= 0)),
    CONSTRAINT CK_Transaction_WholeVnd CHECK (Price = FLOOR(Price) AND TotalDiscount = FLOOR(TotalDiscount) AND TotalFirstTax = FLOOR(TotalFirstTax) AND TotalService = FLOOR(TotalService) AND TotalTax = FLOOR(TotalTax) AND Total = FLOOR(Total) AND (DiscountPrice IS NULL OR DiscountPrice = FLOOR(DiscountPrice))),
    CONSTRAINT CK_Transaction_Total CHECK (Total = TotalFirstTax + TotalService + TotalTax),
    CONSTRAINT CK_Transaction_ReferentType CHECK (ReferentType IS NULL OR ReferentType IN (0, 1, 2, 3, 4)),
    CONSTRAINT CK_Transaction_Referent CHECK (ReferentType IS NULL OR ReferentId IS NOT NULL),
    CONSTRAINT CK_Transaction_DateSystem CHECK (DateSystem = CAST(CAST(DateSystem AS date) AS datetime2)),
    CONSTRAINT CK_Transaction_ShiftId CHECK (Nature = 1 OR ShiftId IS NULL),
    CONSTRAINT CK_Transaction_CashShift CHECK (IsCash = 0 OR ShiftId IS NOT NULL),
    CONSTRAINT CK_Transaction_PaymentRef CHECK (PaymentRef IS NULL OR (Nature = 1 AND LEN(PaymentRef) > 0 AND PaymentRef = LTRIM(RTRIM(PaymentRef)))),
    CONSTRAINT CK_Transaction_PostMode CHECK (PostMode IS NULL OR PostMode IN (0, 1, 2)),
    CONSTRAINT CK_Transaction_HasRealCash CHECK (HasRealCash = 1 OR (IsCash = 1 AND ReferentType IN (0, 1, 2))), -- dòng đối ứng (Edit) bị huỷ cùng ngày đổi thành Cancel (BR-M08-061) nên gồm cả 0
    CONSTRAINT CK_Transaction_ChargedToTime CHECK (ChargedToTime IS NULL OR BindingCode IN ('ROOM_HOUR', 'EAL_OUT'))
);
-- INV-25: mỗi giao dịch gốc có tối đa MỘT giao dịch đảo dấu (ReferentType 1 CreateCancel trỏ về gốc bằng ReferentId). LỌC theo ReferentType = 1 vì SRS đòi rõ.
CREATE UNIQUE NONCLUSTERED INDEX UX_Transaction_ReferentId_CreateCancel ON dbo.[Transaction] (ReferentId) WHERE ReferentType = 1;
-- INV-28, BR-M08-170, BR-M08-215: chốt cuối chặn ghi trùng tiền phòng. Điều kiện SRS: bốn mã tiền phòng, chưa ở trang 100, PostMode Normal hoặc trống, ReferentType không phải Edit.
-- ◐ Chỉ mục lọc của SQL Server KHÔNG cho OR / ISNULL nên viết PostMode = 0 AND ReferentType IS NULL: với bốn mã tiền phòng chưa ở trang 100 thì ReferentType chỉ có thể trống hoặc Edit (tiền phòng không Huỷ và ghi lại được — BR-M08-148 điều 6; Cancel / CreateCancel luôn ở trang 100), và dòng PostMode trống chỉ do dữ liệu cũ (CR-14, CR-09: không áp cho giao dịch cũ). Dự án chưa có dữ liệu chạy thật nên không thêm điều kiện "tạo sau thời điểm nâng cấp".
CREATE UNIQUE NONCLUSTERED INDEX UX_Transaction_UseReservationRoomId_DateSystem_BindingCode ON dbo.[Transaction] (UseReservationRoomId, DateSystem, BindingCode) WHERE BindingCode IN ('ROOM_DAY', 'ROOM_HOUR', 'EAL_IN', 'EAL_OUT') AND Page <> 100 AND PostMode = 0 AND ReferentType IS NULL;
-- BR-M08-181: dạng tổng của VW-05 (khoảng đến 366 ngày) chạy bằng quét chỉ mục; IsCash, ShiftId thêm cho SealCash / SealPayment / SealRevenue / SealTransactionCount của MOD-11 và bộ kiểm NA (BR-M08-172) ◐.
CREATE NONCLUSTERED INDEX IX_Transaction_HotelId_DateSystem ON dbo.[Transaction] (HotelId, DateSystem) INCLUDE (ReservationId, UseReservationRoomId, Nature, BindingCode, PaymentKind, IsDiscountTrans, IsCash, ShiftId, Total, TotalFirstTax);
-- BR-M08-180, BR-M08-185: dạng tổng và dạng danh sách theo đơn; thêm Folio và Page cho số dư theo Folio / bill (DC-03, DC-15, BR-M08-004) ◐.
CREATE NONCLUSTERED INDEX IX_Transaction_HotelId_ReservationId ON dbo.[Transaction] (HotelId, ReservationId, FolioReservationRoomId, Page) INCLUDE (Total, Nature, PaymentKind); -- ◐ đủ cột cho câu đọc số dư bill trong lệnh ghi Folio, để hai quầy ghi hai đơn không khoá chéo (A-238, scripts/sql/2026-12-28_transaction-chi-muc-so-du-bill.sql)
CREATE NONCLUSTERED INDEX IX_Transaction_UseReservationRoomId ON dbo.[Transaction] (UseReservationRoomId); -- số giao dịch hiệu lực và giờ ra đã dùng theo phòng-đơn (VW-06, BR-M08-101), kiểm đủ tiền phòng, NA-15 ◐
CREATE NONCLUSTERED INDEX IX_Transaction_ReferentId ON dbo.[Transaction] (ReferentId); -- tìm dòng điều chỉnh / giao dịch đảo dấu trỏ về gốc (BR-M08-060, BR-M08-102, BR-M08-148) ◐
CREATE NONCLUSTERED INDEX IX_Transaction_ServiceId ON dbo.[Transaction] (ServiceId); -- đếm tham chiếu khi xoá hoặc đổi thuộc tính khoá của dịch vụ (MOD-02, DC-12) ◐
CREATE NONCLUSTERED INDEX IX_Transaction_RoomId ON dbo.[Transaction] (RoomId); -- đếm tham chiếu khi xoá phòng (MOD-02, DC-12) ◐
CREATE NONCLUSTERED INDEX IX_Transaction_ShiftId ON dbo.[Transaction] (ShiftId); -- tiền kỳ vọng của ca (MOD-10 đọc VW-05 theo ShiftId, BR-M08-172) ◐

-- TransactionItem — Dòng chi tiết sản phẩm của một giao dịch dịch vụ BillType 1 (MOD-08, F01, F02, F04, F08). Đổi tên từ BillItem của bản cũ. CHỈ GHI THÊM (INV-01, BR-M08-002): không sửa, không xoá; số lượng âm là dòng đối trừ (huỷ) hoặc điều chỉnh.
-- Nguồn: doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md (đoạn "Các cột của TransactionItem") và 04_F02_*.md; BR-M08-044, BR-M08-049, BR-M08-062, BR-M08-225; DC-05. Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Biến thể AUD2 (BR-M08-111): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. Không có ràng buộc duy nhất: một giao dịch có thể có nhiều dòng cùng sản phẩm sau điều chỉnh. Chỉ có khi dịch vụ của giao dịch có BillType 1.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (chi tiết ở qs-MOD-08): CK_TransactionItem_ProductName, CK_TransactionItem_Price, CK_TransactionItem_Total; ba chỉ mục thường IX_TransactionItem_*.
CREATE TABLE dbo.TransactionItem (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10), BẤT BIẾN (BR-M08-001); cùng khách sạn với giao dịch cha
    TransactionId                 int             NOT NULL, -- giao dịch cha
    ProductId                     int             NOT NULL, -- sản phẩm (MOD-02) cùng khách sạn
    ProductName                   nvarchar(200)   NOT NULL, -- snapshot tên sản phẩm lúc bán (DC-05, bản 0.3.9)
    WarehouseId                   int             NULL,     -- snapshot kho của dòng bán: chép từ kho của dịch vụ; trống thì kho có mã KHO_CHINH; trống nữa khi khách sạn không có kho này (MOD-12 đọc trống là Kho chính); bất biến (BR-M08-225, hợp đồng 0.4.46, 0.4.47)
    Quantity                      decimal(10,3)   NOT NULL, -- khác 0; âm khi đối trừ hoặc điều chỉnh (BR-M08-049, BR-M08-062)
    Price                         decimal(15,2)   NOT NULL, -- giá tại thời điểm bán; dòng đối trừ giữ giá của dòng gốc
    Total                         decimal(15,2)   NOT NULL, -- = Giá × Số lượng làm tròn về đồng nguyên (BR-M08-044)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    CONSTRAINT PK_TransactionItem PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TransactionItem_ProductName CHECK (LEN(ProductName) > 0 AND ProductName = LTRIM(RTRIM(ProductName))),
    CONSTRAINT CK_TransactionItem_Quantity CHECK (Quantity <> 0),
    CONSTRAINT CK_TransactionItem_Price CHECK (Price >= 0),
    CONSTRAINT CK_TransactionItem_Total CHECK (Total = FLOOR(Total) AND ABS(Total - Price * Quantity) <= 0.5)
);
CREATE NONCLUSTERED INDEX IX_TransactionItem_TransactionId ON dbo.TransactionItem (TransactionId); -- đọc dòng chi tiết của giao dịch; sinh dòng đối trừ khi huỷ (BR-M08-062)
CREATE NONCLUSTERED INDEX IX_TransactionItem_ProductId ON dbo.TransactionItem (ProductId); -- đếm tham chiếu khi xoá hoặc ngừng sản phẩm (MOD-02, DC-12) ◐
CREATE NONCLUSTERED INDEX IX_TransactionItem_WarehouseId ON dbo.TransactionItem (WarehouseId); -- đếm tham chiếu khi xoá kho (MOD-02, DC-12) và MOD-12 đọc theo kho (VW-05) ◐

-- FolioPageInfo — Thông tin khách nhập tay của từng bill để in Phiếu thanh toán Folio (MOD-08, F01, F07; D37). KHÔNG thuộc sổ cái: sửa được tới khi Folio đóng sổ, xoá bằng M08-F01-CLEAR_PAGE_INFO (BR-M08-002, BR-M08-112, BR-M08-113).
-- Nguồn: doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md (đoạn "Các cột của FolioPageInfo") và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Duy nhất (HotelId, ReservationId, FolioReservationRoomId, Page): mỗi bill tối đa một dòng; khoá trống (sổ quỹ chung) tính là MỘT giá trị — chỉ mục duy nhất của SQL Server coi các NULL bằng nhau nên đúng ý SRS. Không có Status. AUD4 (BR-M08-111). Không liên kết hồ sơ khách (D37).
-- Bản sao dữ liệu cá nhân không có khoá khách: thời hạn lưu, ẩn danh hoá chờ pháp chế [CẦN XÁC NHẬN: OQ-M08-026]. Nhóm cột công bố cho MOD-09 qua VW-22.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (chi tiết ở qs-MOD-08): CK_FolioPageInfo_Page, CK_FolioPageInfo_Trim, CK_FolioPageInfo_NotEmpty.
CREATE TABLE dbo.FolioPageInfo (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10), bất biến (BR-M08-001)
    ReservationId                 int             NOT NULL, -- đơn đặt phòng (MOD-06) của khách sạn đã chọn
    FolioReservationRoomId        int             NULL,     -- phòng-đơn của Folio, cùng đơn; TRỐNG = sổ quỹ chung
    Page                          int             NOT NULL, -- trang (bill) từ 1 đến CF-08 (cận trên 99); bill ở trang 100 không có thông tin khách
    ReceiverName                  nvarchar(200)   NULL,     -- tên người nhận bill; đã cắt khoảng trắng đầu cuối
    ReceiverAddress               nvarchar(500)   NULL,
    ReceiverTaxCode               nvarchar(20)    NULL,     -- máy chủ chỉ cảnh báo mềm khi không đủ 10 hoặc 13 chữ số
    ReceiverPhone                 nvarchar(20)    NULL,
    ReceiverEmail                 nvarchar(100)   NULL,     -- đúng định dạng email nếu có (máy chủ kiểm)
    Note                          nvarchar(500)   NULL,     -- ghi chú của bill
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- trống đến lần sửa đầu tiên; lệnh lưu so ExpectedUpdatedDate với UpdatedDate (trống thì CreatedDate)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_FolioPageInfo PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_FolioPageInfo_Page CHECK (Page BETWEEN 1 AND 99),
    CONSTRAINT CK_FolioPageInfo_Trim CHECK (
        (ReceiverName IS NULL OR (LEN(ReceiverName) > 0 AND ReceiverName = LTRIM(RTRIM(ReceiverName))))
        AND (ReceiverAddress IS NULL OR (LEN(ReceiverAddress) > 0 AND ReceiverAddress = LTRIM(RTRIM(ReceiverAddress))))
        AND (ReceiverTaxCode IS NULL OR (LEN(ReceiverTaxCode) > 0 AND ReceiverTaxCode = LTRIM(RTRIM(ReceiverTaxCode))))
        AND (ReceiverPhone IS NULL OR (LEN(ReceiverPhone) > 0 AND ReceiverPhone = LTRIM(RTRIM(ReceiverPhone))))
        AND (ReceiverEmail IS NULL OR (LEN(ReceiverEmail) > 0 AND ReceiverEmail = LTRIM(RTRIM(ReceiverEmail))))
        AND (Note IS NULL OR (LEN(Note) > 0 AND Note = LTRIM(RTRIM(Note))))),
    CONSTRAINT CK_FolioPageInfo_NotEmpty CHECK (ReceiverName IS NOT NULL OR ReceiverAddress IS NOT NULL OR ReceiverTaxCode IS NOT NULL OR ReceiverPhone IS NOT NULL OR ReceiverEmail IS NOT NULL OR Note IS NOT NULL)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_FolioPageInfo_HotelId_ReservationId_FolioReservationRoomId_Page ON dbo.FolioPageInfo (HotelId, ReservationId, FolioReservationRoomId, Page);

-- FolioSetting — Cấu hình Folio của khách sạn: số trang tối đa (CF-08), số lượng tối đa của một dòng giao dịch (CF-43), cho nhập tay tiền giờ khi thiếu mốc giờ (CF-46) (MOD-08, F10).
-- Nguồn: doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md (đoạn "Các cột của FolioSetting") và 04_F10_*.md (bảng Trường dữ liệu); BR-M08-109, BR-M08-110, BR-M08-111, BR-M08-195, BR-M08-203. Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Mỗi khách sạn TỐI ĐA MỘT dòng: duy nhất HotelId. Thiếu dòng thì mọi chức năng dùng 6, 100 và tắt, KHÔNG tạo dòng tự động (CR-07, BR-M08-111); lưu lần đầu mới tạo dòng. AUD4. Không có Status. Đổi giá trị chỉ áp cho thao tác mới.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (chi tiết ở qs-MOD-08): CK_FolioSetting_MaxPage, CK_FolioSetting_MaxQuantity (SRS không viết CHECK; khoảng lấy từ cột Giới hạn).
CREATE TABLE dbo.FolioSetting (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến; duy nhất
    MaxPage                       int             NOT NULL CONSTRAINT DF_FolioSetting_MaxPage DEFAULT (6), -- số trang (bill) tối đa của một Folio, CF-08: số nguyên 1..99 (100 dành cho giao dịch huỷ)
    MaxQuantity                   decimal(15,3)   NOT NULL CONSTRAINT DF_FolioSetting_MaxQuantity DEFAULT (100), -- số lượng tối đa của một dòng giao dịch, CF-43: 1..9,999.999, tối đa 3 chữ số thập phân
    AllowManualHourPrice          bit             NOT NULL CONSTRAINT DF_FolioSetting_AllowManualHourPrice DEFAULT (0), -- CF-46: bật = cho nhập tay tiền giờ ở hộp thoại Check-out khi thiếu mốc giờ; mặc định tắt
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- trống đến lần sửa đầu tiên; lệnh lưu so ExpectedUpdatedDate với UpdatedDate (trống thì CreatedDate), BR-M08-212
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_FolioSetting PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_FolioSetting_MaxPage CHECK (MaxPage BETWEEN 1 AND 99),
    CONSTRAINT CK_FolioSetting_MaxQuantity CHECK (MaxQuantity BETWEEN 1 AND 9999.999)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_FolioSetting_HotelId ON dbo.FolioSetting (HotelId);

-- PartnerReceipt — Phiếu thu công nợ đối tác (Kind 0) và phiếu đảo (Kind 1) (MOD-08, F11; XF-30, CMD-06). CHỈ GHI THÊM (INV-01, BR-M08-128): không sửa, không xoá; sai thì ghi phiếu đảo. Không gắn đơn, không dùng tiền mặt nên KHÔNG có ShiftId.
-- Nguồn: doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md (đoạn "Các cột của PartnerReceipt") và 04_F11_*.md (bảng Trường dữ liệu); BR-M08-127..134, BR-M08-188, BR-M08-192. Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Biến thể AUD2 (BR-M08-111): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. Enum: Kind = EPartnerReceiptKind (0 Receipt phiếu thu, 1 Reversal phiếu đảo; enums.md). Không có cột trạng thái: phiếu đã bị đảo nhận biết bằng phiếu Kind 1 trỏ về nó (PT.DaGhi, PT.DaDao).
-- Duy nhất: ReversesReceiptId (một phiếu thu bị đảo tối đa một lần) — chỉ mục LỌC theo ReversesReceiptId khác trống vì SRS đòi rõ (phiếu thu gốc để trống không bị ràng buộc). Khoá chống lặp (HotelId, RequestId) ở bảng nền tảng lệnh (DC-08), không phải cột của bảng này.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (chi tiết ở qs-MOD-08): CK_PartnerReceipt_Amount, CK_PartnerReceipt_Reverses, CK_PartnerReceipt_PaymentRef, CK_PartnerReceipt_ReverseNote, CK_PartnerReceipt_DateSystem; ba chỉ mục thường IX_PartnerReceipt_*.
CREATE TABLE dbo.PartnerReceipt (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10), bất biến; PHẢI cùng khách sạn với đối tác (INV-37, BR-M08-127)
    PartnerId                     int             NOT NULL, -- đối tác (MOD-03) khác đối tác mặc định Khách lẻ
    ServiceId                     int             NOT NULL, -- dịch vụ Payment (PaymentKind 0) không tiền mặt, cùng khách sạn (BR-M08-131)
    Kind                          tinyint         NOT NULL CONSTRAINT DF_PartnerReceipt_Kind DEFAULT (0), -- EPartnerReceiptKind: 0 Receipt (phiếu thu), 1 Reversal (phiếu đảo)
    Amount                        decimal(15,2)   NOT NULL, -- số nguyên đồng lớn hơn 0, LUÔN DƯƠNG, tối đa 9,999,999,999,999
    PaymentRef                    nvarchar(50)    NULL,     -- mã tham chiếu chuyển khoản; bắt buộc khi dịch vụ RequirePaymentRef; 1..50 ký tự sau khi cắt khoảng trắng; phiếu đảo không có mã
    ReversesReceiptId             int             NULL,     -- chỉ phiếu đảo (Kind 1): trỏ phiếu thu bị đảo; phiếu thu để trống
    Note                          nvarchar(500)   NULL,     -- ghi chú; lý do đảo bắt buộc ở phiếu đảo (BR-M08-134)
    DateSystem                    datetime2       NOT NULL, -- ngày hệ thống lúc commit (BR-M08-007); lưu giờ 00:00:00, so sánh theo phần ngày
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    CONSTRAINT PK_PartnerReceipt PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_PartnerReceipt_Kind CHECK (Kind IN (0, 1)),
    CONSTRAINT CK_PartnerReceipt_Amount CHECK (Amount > 0 AND Amount <= 9999999999999 AND Amount = FLOOR(Amount)),
    CONSTRAINT CK_PartnerReceipt_Reverses CHECK ((Kind = 0 AND ReversesReceiptId IS NULL) OR (Kind = 1 AND ReversesReceiptId IS NOT NULL)),
    CONSTRAINT CK_PartnerReceipt_PaymentRef CHECK (PaymentRef IS NULL OR (Kind = 0 AND LEN(PaymentRef) > 0 AND PaymentRef = LTRIM(RTRIM(PaymentRef)))),
    CONSTRAINT CK_PartnerReceipt_ReverseNote CHECK (Kind = 0 OR (Note IS NOT NULL AND LEN(LTRIM(RTRIM(Note))) > 0)),
    CONSTRAINT CK_PartnerReceipt_DateSystem CHECK (DateSystem = CAST(CAST(DateSystem AS date) AS datetime2))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_PartnerReceipt_ReversesReceiptId ON dbo.PartnerReceipt (ReversesReceiptId) WHERE ReversesReceiptId IS NOT NULL;
CREATE NONCLUSTERED INDEX IX_PartnerReceipt_PartnerId ON dbo.PartnerReceipt (PartnerId); -- công nợ còn lại và dư chưa phân bổ của đối tác (VW-20, BR-M08-129); đếm tham chiếu khi xoá đối tác (MOD-03, DC-12) ◐
CREATE NONCLUSTERED INDEX IX_PartnerReceipt_ServiceId ON dbo.PartnerReceipt (ServiceId); -- đếm tham chiếu khi xoá hoặc đổi thuộc tính khoá của dịch vụ (MOD-02, DC-12) ◐
CREATE NONCLUSTERED INDEX IX_PartnerReceipt_HotelId_DateSystem ON dbo.PartnerReceipt (HotelId, DateSystem); -- VW-20 lọc phiếu thu và phiếu đảo theo DateSystem (BR-M08-135) ◐

-- PartnerReceiptAllocation — Phân bổ phiếu thu công nợ đối tác vào giao dịch Receivable (MOD-08, F11; BR-M08-132, BR-M08-133, BR-M08-221). CHỈ GHI THÊM (INV-01): không sửa, không xoá; phiếu đảo KHÔNG có dòng phân bổ riêng — phiếu gốc và phân bổ của nó giữ nguyên nhưng thôi tính vào công nợ.
-- Nguồn: doc/modules/MOD-08_giao-dich-folio/05_du-lieu.md (dòng bảng và đoạn "Các cột của PartnerReceiptAllocation") và 04_F11_*.md. Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Biến thể AUD2 (BR-M08-111): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. Duy nhất (PartnerReceiptId, TransactionId): một phiếu phân bổ vào mỗi giao dịch Receivable tối đa một dòng. Dòng phân bổ 0 KHÔNG ghi (Amount luôn > 0, BR-M08-221). Tối đa 200 dòng mỗi phiếu do máy chủ kiểm.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (chi tiết ở qs-MOD-08): CK_PartnerReceiptAllocation_Amount; chỉ mục thường IX_PartnerReceiptAllocation_TransactionId.
CREATE TABLE dbo.PartnerReceiptAllocation (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10), bất biến; cùng khách sạn với phiếu thu và giao dịch Receivable
    PartnerReceiptId              int             NOT NULL, -- phiếu thu được phân bổ
    TransactionId                 int             NOT NULL, -- giao dịch Receivable (Nature Payment, PaymentKind 3) của CÙNG đối tác (máy chủ kiểm, INV-16)
    Amount                        decimal(15,2)   NOT NULL, -- số nguyên đồng lớn hơn 0 và không vượt phần còn nợ của giao dịch (máy chủ kiểm, BR-M08-132)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    CONSTRAINT PK_PartnerReceiptAllocation PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_PartnerReceiptAllocation_Amount CHECK (Amount > 0 AND Amount <= 9999999999999 AND Amount = FLOOR(Amount))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_PartnerReceiptAllocation_PartnerReceiptId_TransactionId ON dbo.PartnerReceiptAllocation (PartnerReceiptId, TransactionId);
CREATE NONCLUSTERED INDEX IX_PartnerReceiptAllocation_TransactionId ON dbo.PartnerReceiptAllocation (TransactionId); -- phần còn nợ của từng giao dịch Receivable (VW-20); huỷ Receivable chỉ khi chưa phân bổ (BR-M08-060) ◐

-- Shift — Ca làm việc: một phiên tiền mặt của MỘT người dùng (chủ ca) ở MỘT khách sạn, từ Mở ca đến Đóng ca (MOD-10, F01, F02, F03, F04, F05, F07).
-- Nguồn: doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md và 04_F01..F05_*.md (bảng Trường dữ liệu); BR-M10-003, 004, 005, 010, 011, 073, 102, 104, 106. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Duy nhất: tối đa MỘT ca chưa đóng (Status khác 1) mỗi (HotelId, UserId) — chỉ mục duy nhất LỌC theo Status khác 1 vì SRS đòi rõ (INV-18, BR-M10-004), ngoại lệ có chủ đích của quy ước "không lọc" ở A-60. Enum: EShiftStatus (Status), EShiftCloseKind (CloseKind). Luồng 3: 0 Open = CA.Mo, 2 PendingClose = CA.ChoDuyet, 1 Closed = CA.Dong (bất biến, BR-M10-005).
-- Status là tinyint theo SRS (ba giá trị), KHÔNG phải bit mặc định 1 của A-60. Nhóm cột đóng ca (ClosedAt đến CloseNote, ThresholdAtClose) chỉ có giá trị khi Closed. TotalCashIn, TotalCashOut, TotalDrop, TotalPayout, OpenDuration, PendingPayoutCount là cột TÍNH RA, không lưu; ExpectedCash chỉ lưu lúc đóng (BR-M10-010). RequestId (DC-08) nằm ở sổ lệnh của nền tảng, không phải cột ở đây. Tiền: VND nguyên, decimal(15,2) (DC-11).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-10): CK_Shift_Status, CK_Shift_CloseKind, CK_Shift_CreatedUser, CK_Shift_NonNegative, CK_Shift_WholeVnd, CK_Shift_ClosedState, CK_Shift_ClosedAt, CK_Shift_CloseActors, CK_Shift_Difference, CK_Shift_DifferenceReason, CK_Shift_ForceReason, CK_Shift_ThresholdAtCloseSet, CK_Shift_FirstCounted, CK_Shift_OpeningReason; DF_Shift_Status; bốn chỉ mục thường IX_Shift_*.
CREATE TABLE dbo.Shift (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M10-001)
    UserId                        int             NOT NULL, -- chủ ca: mã người dùng của core; bất biến (BR-M10-004, BR-M10-019)
    Status                        tinyint         NOT NULL CONSTRAINT DF_Shift_Status DEFAULT (0), -- EShiftStatus: 0 Open (đang mở), 1 Closed (đã đóng), 2 PendingClose (chờ duyệt đóng); giá trị mới chỉ thêm ở cuối (CR-02)
    OpenedAt                      datetime2       NOT NULL, -- giờ máy chủ lúc Mở ca, giờ Việt Nam UTC+7 (BR-M10-006)
    BusinessDate                  date            NULL,     -- ngày hệ thống lúc Mở ca (VW-01), CHỈ để hiển thị «ngày hệ thống + giờ»; không so, không chặn; trống = ca cũ / chưa có ngày hệ thống (script 2026-12-12_ca-ngay-he-thong.sql, decisions #43)
    OpeningCash                   decimal(15,2)   NOT NULL, -- tiền đầu ca, số nguyên từ 0; đổi bằng Sửa tiền đầu ca (mỗi lần có một dòng ở bảng lịch sử sửa tiền đầu ca)
    OpeningReason                 nvarchar(500)   NULL,     -- lý do khi tiền đầu ca khác số bàn giao lúc Mở ca (BR-M10-022, BR-M10-104)
    OpenNote                      nvarchar(500)   NULL,
    ClosedAt                      datetime2       NULL,     -- chỉ khi Closed; giờ Việt Nam UTC+7
    ClosedBusinessDate            date            NULL,     -- ngày hệ thống lúc đóng ca (khác BusinessDate khi ca băng qua Đóng ngày); chỉ khi Closed, cùng ý nghĩa với BusinessDate
    CloseKind                     tinyint         NULL,     -- EShiftCloseKind: 0 Normal (đóng thường, kể cả qua duyệt), 1 Forced (đóng cưỡng bức); trống khi ca chưa đóng
    ClosedByUserId                int             NULL,     -- người bấm lệnh làm ca sang Closed: chủ ca (đóng thường), người duyệt (đóng qua duyệt), quản lý (đóng cưỡng bức) (BR-M10-035, BR-M10-043)
    ApprovedByUserId              int             NULL,     -- người duyệt chênh lệch, khác chủ ca; trống khi không cần duyệt (BR-M10-033)
    ExpectedCash                  decimal(15,2)   NULL,     -- tiền mặt kỳ vọng, chỉ lưu lúc đóng (BR-M10-010); có thể âm
    CountedCash                   decimal(15,2)   NULL,     -- tiền đếm thực tế, chỉ lưu lúc đóng
    Difference                    decimal(15,2)   NULL,     -- CountedCash trừ ExpectedCash, có dấu (BR-M10-011); chỉ lưu lúc đóng
    DifferenceReason              nvarchar(500)   NULL,     -- bắt buộc khi Difference khác 0 (BR-M10-029); đóng cưỡng bức: bằng ForceReason (F04)
    ForceReason                   nvarchar(500)   NULL,     -- chỉ khi CloseKind = 1, bắt buộc (BR-M10-040)
    CloseNote                     nvarchar(500)   NULL,
    FirstCountedCash              decimal(15,2)   NULL,     -- số đếm của lần Xem chênh lệch đầu của chủ ca (hoặc của lệnh đóng khi còn trống); ghi một lần, không sửa (BR-M10-073)
    FirstCountedAt                datetime2       NULL,     -- thời điểm ghi FirstCountedCash; mốc đánh dấu khoản ghi sau lần đếm đầu (BR-M10-094, BR-M10-095); ca cũ trống (CR-14)
    FirstCountedBusinessDate      date            NULL,     -- ngày hệ thống lúc ghi FirstCountedAt, CHỈ để hiển thị «ngày hệ thống + giờ»; không so, không chặn; trống = ca cũ / chưa có ngày hệ thống (script 2026-12-12_ca-ngay-he-thong-dot-2.sql, decisions #45)
    RecountCount                  int             NOT NULL CONSTRAINT DF_Shift_RecountCount DEFAULT (0), -- số lần Xem chênh lệch của chủ ca sau lần đầu (BR-M10-073, CF-20)
    LastViewedCountedCash         decimal(15,2)   NULL,     -- số đếm của lần Xem chênh lệch thành công gần nhất của chủ ca; nội bộ (BR-M10-102)
    SuggestedOpeningCash          decimal(15,2)   NULL,     -- số bàn giao máy chủ tính lúc Mở ca; trống khi chưa có số bàn giao (BR-M10-104)
    ShiftDefinitionId             int             NULL,     -- ca định nghĩa chọn lúc Mở ca (cùng HotelId, đang dùng lúc chọn); bất biến sau Mở ca (BR-M10-113); công bố qua VW-11
    ThresholdAtClose              decimal(15,2)   NULL,     -- ngưỡng CF-05 đã áp lúc đóng ca (BR-M10-106); trống khi lúc đóng chưa đặt ngưỡng hoặc ca cũ
    ThresholdAtCloseSet           bit             NOT NULL CONSTRAINT DF_Shift_ThresholdAtCloseSet DEFAULT (0), -- 1 = MOD-10 đã ghi ngưỡng lúc đóng (kể cả khi chưa đặt CF-05); 0 = ca cũ, so CF-05 hiện hành (BR-M10-106)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- bằng UserId lúc Mở ca (BR-M10-019); 0 = Hệ thống (A-59) không xảy ra ở bảng này
    UpdatedDate                   datetime2       NULL,     -- lần sửa tiền đầu ca hoặc lần đóng đầu tiên
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Shift PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Shift_Status CHECK (Status IN (0, 1, 2)),
    CONSTRAINT CK_Shift_CloseKind CHECK (CloseKind IS NULL OR CloseKind IN (0, 1)),
    CONSTRAINT CK_Shift_CreatedUser CHECK (CreatedUser = UserId),
    CONSTRAINT CK_Shift_NonNegative CHECK (OpeningCash >= 0 AND RecountCount >= 0 AND (CountedCash IS NULL OR CountedCash >= 0) AND (FirstCountedCash IS NULL OR FirstCountedCash >= 0) AND (LastViewedCountedCash IS NULL OR LastViewedCountedCash >= 0) AND (SuggestedOpeningCash IS NULL OR SuggestedOpeningCash >= 0) AND (ThresholdAtClose IS NULL OR ThresholdAtClose >= 0)),
    CONSTRAINT CK_Shift_WholeVnd CHECK (OpeningCash = FLOOR(OpeningCash) AND (ExpectedCash IS NULL OR ExpectedCash = FLOOR(ExpectedCash)) AND (CountedCash IS NULL OR CountedCash = FLOOR(CountedCash)) AND (Difference IS NULL OR Difference = FLOOR(Difference)) AND (FirstCountedCash IS NULL OR FirstCountedCash = FLOOR(FirstCountedCash)) AND (LastViewedCountedCash IS NULL OR LastViewedCountedCash = FLOOR(LastViewedCountedCash)) AND (SuggestedOpeningCash IS NULL OR SuggestedOpeningCash = FLOOR(SuggestedOpeningCash)) AND (ThresholdAtClose IS NULL OR ThresholdAtClose = FLOOR(ThresholdAtClose))),
    CONSTRAINT CK_Shift_ClosedState CHECK ((Status = 1 AND ClosedAt IS NOT NULL AND CloseKind IS NOT NULL AND ClosedByUserId IS NOT NULL AND ExpectedCash IS NOT NULL AND CountedCash IS NOT NULL AND Difference IS NOT NULL) OR (Status <> 1 AND ClosedAt IS NULL AND CloseKind IS NULL AND ClosedByUserId IS NULL AND ApprovedByUserId IS NULL AND ExpectedCash IS NULL AND CountedCash IS NULL AND Difference IS NULL AND DifferenceReason IS NULL AND ForceReason IS NULL AND CloseNote IS NULL AND ThresholdAtClose IS NULL AND ThresholdAtCloseSet = 0)),
    CONSTRAINT CK_Shift_ClosedAt CHECK (ClosedAt IS NULL OR ClosedAt >= OpenedAt),
    CONSTRAINT CK_Shift_CloseActors CHECK (ClosedByUserId IS NULL OR (CloseKind = 1 AND ApprovedByUserId IS NULL AND ClosedByUserId <> UserId) OR (CloseKind = 0 AND ApprovedByUserId IS NULL AND ClosedByUserId = UserId) OR (CloseKind = 0 AND ApprovedByUserId IS NOT NULL AND ApprovedByUserId = ClosedByUserId AND ApprovedByUserId <> UserId)),
    CONSTRAINT CK_Shift_Difference CHECK (Difference IS NULL OR (CountedCash IS NOT NULL AND ExpectedCash IS NOT NULL AND Difference = CountedCash - ExpectedCash)),
    CONSTRAINT CK_Shift_DifferenceReason CHECK (Difference IS NULL OR Difference = 0 OR (DifferenceReason IS NOT NULL AND LEN(LTRIM(RTRIM(DifferenceReason))) > 0)),
    CONSTRAINT CK_Shift_ForceReason CHECK ((ISNULL(CloseKind, 0) = 1 AND ForceReason IS NOT NULL AND LEN(LTRIM(RTRIM(ForceReason))) > 0) OR (ISNULL(CloseKind, 0) = 0 AND ForceReason IS NULL)),
    CONSTRAINT CK_Shift_ThresholdAtCloseSet CHECK (ThresholdAtClose IS NULL OR ThresholdAtCloseSet = 1),
    CONSTRAINT CK_Shift_FirstCounted CHECK ((FirstCountedCash IS NULL AND FirstCountedAt IS NULL) OR (FirstCountedCash IS NOT NULL AND FirstCountedAt IS NOT NULL)),
    CONSTRAINT CK_Shift_OpeningReason CHECK (OpeningReason IS NULL OR LEN(LTRIM(RTRIM(OpeningReason))) > 0)
);
-- INV-18, BR-M10-004: tối đa một ca chưa đóng (Open hoặc PendingClose) mỗi (khách sạn, người dùng); ca Closed không bị ràng buộc.
CREATE UNIQUE NONCLUSTERED INDEX UX_Shift_HotelId_UserId_Open ON dbo.Shift (HotelId, UserId) WHERE Status <> 1;
-- Danh sách ca (F05: lọc Từ ngày / Đến ngày theo OpenedAt, người dùng, trạng thái) và kiểm GATE-06 "ca mở sau mốc đóng ngày" (BR-M10-060); ca chưa đóng đã có chỉ mục duy nhất lọc ở trên ◐.
CREATE NONCLUSTERED INDEX IX_Shift_HotelId_OpenedAt ON dbo.Shift (HotelId, OpenedAt);
CREATE NONCLUSTERED INDEX IX_Shift_HotelId_UserId_OpenedAt ON dbo.Shift (HotelId, UserId, OpenedAt);
-- Ca Closed gần nhất của khách sạn (két chung CF-44, BR-M10-092) và của một người (số bàn giao đầu ca, BR-M10-022) ◐.
CREATE NONCLUSTERED INDEX IX_Shift_HotelId_Status_ClosedAt ON dbo.Shift (HotelId, Status, ClosedAt);
-- Cột tham chiếu ca định nghĩa: đếm số ca làm việc đã chọn (BR-M10-112) và đếm tham chiếu DC-12 ◐.
CREATE NONCLUSTERED INDEX IX_Shift_HotelId_ShiftDefinitionId ON dbo.Shift (HotelId, ShiftDefinitionId);

-- ShiftOpeningEdit — Lịch sử Sửa tiền đầu ca: mỗi lần sửa thêm đúng một dòng (MOD-10, F01; in ở khối 5c của báo cáo bàn giao ca, F05). CHỈ GHI THÊM: không sửa, không xoá (INV-01, BR-M10-024, BR-M10-045).
-- Nguồn: doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md và 04_F01_mo-ca.md (bảng Trường dữ liệu); mục 2.3 hợp đồng 0.4.1. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể audit theo SRS: CHỈ CreatedDate và CreatedUser (người sửa); KHÔNG có UpdatedDate, UpdatedUser, Status (bảng chỉ ghi thêm). Không có ràng buộc duy nhất. RequestId (DC-08) nằm ở sổ lệnh của nền tảng, không phải cột ở đây. Tiền: VND nguyên, decimal(15,2) (DC-11).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-10): CK_ShiftOpeningEdit_Cash, CK_ShiftOpeningEdit_Changed, CK_ShiftOpeningEdit_EditReason; chỉ mục thường IX_ShiftOpeningEdit_ShiftId.
CREATE TABLE dbo.ShiftOpeningEdit (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn của ca (A-10); bất biến (BR-M10-001)
    ShiftId                       int             NOT NULL, -- ca bị sửa tiền đầu ca (ca còn Open)
    OldOpeningCash                decimal(15,2)   NOT NULL, -- tiền đầu ca ngay trước lần sửa
    NewOpeningCash                decimal(15,2)   NOT NULL, -- số nguyên từ 0, tối đa 13 chữ số, khác số cũ (BR-M10-020, BR-M10-024)
    EditReason                    nvarchar(500)   NOT NULL, -- từ 1 đến 500 ký tự (BR-M10-024, BR-M10-103)
    CreatedDate                   datetime2       NOT NULL, -- giờ Việt Nam UTC+7 (BR-M10-006)
    BusinessDate                  date            NULL,     -- ngày hệ thống lúc sửa (VW-01), CHỈ để hiển thị «ngày hệ thống + giờ»; trống = lần sửa cũ / chưa có ngày hệ thống (script 2026-12-12_ca-ngay-he-thong-dot-2.sql, decisions #45)
    CreatedUser                   int             NOT NULL, -- người sửa (mã người dùng của core)
    CONSTRAINT PK_ShiftOpeningEdit PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ShiftOpeningEdit_Cash CHECK (OldOpeningCash >= 0 AND OldOpeningCash = FLOOR(OldOpeningCash) AND NewOpeningCash >= 0 AND NewOpeningCash = FLOOR(NewOpeningCash)),
    CONSTRAINT CK_ShiftOpeningEdit_Changed CHECK (NewOpeningCash <> OldOpeningCash),
    CONSTRAINT CK_ShiftOpeningEdit_EditReason CHECK (LEN(LTRIM(RTRIM(EditReason))) > 0)
);
-- Cột tham chiếu ca (đếm tham chiếu DC-12) và đọc theo ca, sắp theo giờ sửa tăng dần (khối 5c, BR-M10-045) ◐.
CREATE NONCLUSTERED INDEX IX_ShiftOpeningEdit_ShiftId ON dbo.ShiftOpeningEdit (ShiftId, CreatedDate);

-- ShiftCloseRequest — Yêu cầu đóng ca chờ người thứ hai duyệt: dữ liệu chi tiết của trạng thái PendingClose (MOD-10, F02, F03).
-- Nguồn: doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md và 04_F02_dong-ca.md, 04_F03_duyet-chenh-lech-ca.md (bảng Trường dữ liệu); BR-M10-030, 031, 033, 034, 035, 036, 037. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Duy nhất: tối đa MỘT yêu cầu chờ duyệt (Status = 0) mỗi ca — chỉ mục duy nhất LỌC theo Status = 0 vì SRS đòi rõ (05_du-lieu.md), ngoại lệ có chủ đích của quy ước "không lọc" ở A-60. Enum: EShiftCloseRequestStatus (Status); luồng 3: yêu cầu Pending ứng với ca CA.ChoDuyet. Dòng chỉ đổi MỘT lần từ Pending sang trạng thái khác, không xoá.
-- Status là tinyint theo SRS (bốn giá trị), KHÔNG phải bit mặc định 1 của A-60. CreatedUser = chủ ca gửi; UpdatedDate, UpdatedUser = người duyệt, từ chối hoặc chủ ca khi rút (trống khi Pending). RequestId (DC-08) nằm ở sổ lệnh của nền tảng, không phải cột ở đây. Tiền: VND nguyên, decimal(15,2) (DC-11).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-10): CK_ShiftCloseRequest_Status, CK_ShiftCloseRequest_Cash, CK_ShiftCloseRequest_Difference, CK_ShiftCloseRequest_OverThreshold, CK_ShiftCloseRequest_DifferenceReason, CK_ShiftCloseRequest_Decision, CK_ShiftCloseRequest_Actors; DF_ShiftCloseRequest_Status; hai chỉ mục thường IX_ShiftCloseRequest_*.
CREATE TABLE dbo.ShiftCloseRequest (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn của ca (A-10); bất biến (BR-M10-001)
    ShiftId                       int             NOT NULL, -- ca PendingClose được yêu cầu đóng
    Status                        tinyint         NOT NULL CONSTRAINT DF_ShiftCloseRequest_Status DEFAULT (0), -- EShiftCloseRequestStatus: 0 Pending (chờ duyệt), 1 Approved (đã duyệt), 2 Rejected (từ chối), 3 Withdrawn (đã rút); giá trị mới chỉ thêm ở cuối (CR-02)
    CountedCash                   decimal(15,2)   NOT NULL, -- bản sao tiền đếm lúc gửi (BR-M10-030)
    ExpectedCash                  decimal(15,2)   NOT NULL, -- bản sao tiền kỳ vọng lúc gửi; Duyệt tính lại và so, khác thì ERR-STATE (BR-M10-035)
    Difference                    decimal(15,2)   NOT NULL, -- bản sao chênh lệch lúc gửi, có dấu; vượt ngưỡng nên luôn khác 0
    DifferenceReason              nvarchar(500)   NOT NULL, -- lý do chủ ca nhập (BR-M10-029)
    CloseNote                     nvarchar(500)   NULL,
    ThresholdAtRequest            decimal(15,2)   NOT NULL, -- ngưỡng CF-05 tại lúc gửi (BR-M10-030, BR-M10-037)
    DecisionNote                  nvarchar(500)   NULL,     -- ghi chú duyệt, lý do từ chối hoặc lý do rút; bắt buộc khi Status khác 0 (BR-M10-034)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm gửi yêu cầu, giờ Việt Nam UTC+7
    BusinessDate                  date            NULL,     -- ngày hệ thống lúc gửi yêu cầu (VW-01), CHỈ để hiển thị; trống = yêu cầu cũ / chưa có ngày hệ thống (script 2026-12-12_ca-ngay-he-thong-dot-2.sql, decisions #45)
    CreatedUser                   int             NOT NULL, -- chủ ca gửi yêu cầu (BR-M10-033)
    UpdatedDate                   datetime2       NULL,     -- thời điểm duyệt, từ chối hoặc rút; trống khi Pending
    DecidedBusinessDate           date            NULL,     -- ngày hệ thống lúc duyệt / từ chối / rút, đi cùng UpdatedDate; CHỈ để hiển thị; trống khi Pending hoặc yêu cầu cũ (script 2026-12-12_ca-ngay-he-thong-dot-2.sql, decisions #45)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ShiftCloseRequest PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ShiftCloseRequest_Status CHECK (Status IN (0, 1, 2, 3)),
    CONSTRAINT CK_ShiftCloseRequest_Cash CHECK (CountedCash >= 0 AND CountedCash = FLOOR(CountedCash) AND ExpectedCash = FLOOR(ExpectedCash) AND Difference = FLOOR(Difference) AND ThresholdAtRequest >= 0 AND ThresholdAtRequest = FLOOR(ThresholdAtRequest)),
    CONSTRAINT CK_ShiftCloseRequest_Difference CHECK (Difference = CountedCash - ExpectedCash),
    CONSTRAINT CK_ShiftCloseRequest_OverThreshold CHECK (ABS(Difference) > ThresholdAtRequest),
    CONSTRAINT CK_ShiftCloseRequest_DifferenceReason CHECK (LEN(LTRIM(RTRIM(DifferenceReason))) > 0),
    CONSTRAINT CK_ShiftCloseRequest_Decision CHECK ((Status = 0 AND DecisionNote IS NULL AND UpdatedDate IS NULL AND UpdatedUser IS NULL) OR (Status IN (1, 2, 3) AND DecisionNote IS NOT NULL AND LEN(LTRIM(RTRIM(DecisionNote))) > 0 AND UpdatedDate IS NOT NULL AND UpdatedUser IS NOT NULL)),
    CONSTRAINT CK_ShiftCloseRequest_Actors CHECK (Status = 0 OR (Status IN (1, 2) AND UpdatedUser <> CreatedUser) OR (Status = 3 AND UpdatedUser = CreatedUser))
);
-- BR-M10-031: tối đa một yêu cầu chờ duyệt mỗi ca; yêu cầu đã duyệt, từ chối hoặc rút không bị ràng buộc.
CREATE UNIQUE NONCLUSTERED INDEX UX_ShiftCloseRequest_ShiftId_Pending ON dbo.ShiftCloseRequest (ShiftId) WHERE Status = 0;
-- Đọc mọi yêu cầu của một ca (đếm tham chiếu DC-12) và danh sách yêu cầu chờ duyệt theo khách sạn, phân trang (BR-M10-072) ◐.
CREATE NONCLUSTERED INDEX IX_ShiftCloseRequest_ShiftId ON dbo.ShiftCloseRequest (ShiftId);
CREATE NONCLUSTERED INDEX IX_ShiftCloseRequest_HotelId_Status ON dbo.ShiftCloseRequest (HotelId, Status);

-- ShiftSetting — Cấu hình ca của khách sạn: CF-05 ngưỡng chênh lệch, CF-19 hạn mức chi, CF-20 số lần đếm lại, CF-24 ca người khác kéo qua đóng ngày, CF-44 két chung, CF-45 số giờ tối đa của ca (MOD-10, F06).
-- Nguồn: doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md và 04_F06_nguong-chenh-lech-va-tham-so-kiem-soat.md (bảng Trường dữ liệu); BR-M10-051, 052, 076, 077, 078, 097, 098. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Duy nhất: MỘT dòng mỗi khách sạn (UX_ShiftSetting_HotelId, chỉ mục thường). Không có dòng nghĩa là không ngưỡng, không hạn mức, không giới hạn đếm lại, CF-24 bật, CF-44 Bật (từ decisions #49; trước đó Tắt), CF-45 bằng 24 (CR-07) — KHÔNG có dữ liệu khởi tạo. Cột "trống" = không đặt (DifferenceThreshold, PayoutApprovalLimit, MaxRecountCount) hoặc dùng mặc định 24 (MaxShiftHours).
-- Biến thể audit theo SRS: UpdatedDate NOT NULL, bằng CreatedDate khi tạo dòng, đổi ở mỗi lần Lưu — là phiên bản so sánh ExpectedUpdatedDate (BR-M10-098); UpdatedUser trống cho tới lần sửa đầu. KHÔNG có Status. UseThreshold, UseLimit, UseRecountLimit (công tắc giao diện), ExpectedUpdatedDate, RequestId là tham số lệnh, không phải cột.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-10): CK_ShiftSetting_DifferenceThreshold, CK_ShiftSetting_PayoutApprovalLimit, CK_ShiftSetting_MaxRecountCount, CK_ShiftSetting_MaxShiftHours; DF_ShiftSetting_AllowOtherShiftCarryOver, DF_ShiftSetting_SharedCashDrawer.
CREATE TABLE dbo.ShiftSetting (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); duy nhất trong bảng, bất biến (BR-M10-051)
    DifferenceThreshold           decimal(15,2)   NULL,     -- CF-05: số nguyên từ 0; trống là không có ngưỡng; |chênh lệch| lớn hơn ngưỡng thì cần người thứ hai duyệt (BR-M10-030, BR-M10-052)
    PayoutApprovalLimit           decimal(15,2)   NULL,     -- CF-19: số nguyên từ 0; trống là không đặt hạn mức; khoản Chi lớn hơn hạn mức thì chờ xác nhận (BR-M10-076, BR-M10-079)
    MaxRecountCount               int             NULL,     -- CF-20: 0..99; 0 = không cho đếm lại; trống là không giới hạn (BR-M10-077)
    AllowOtherShiftCarryOver      bit             NOT NULL CONSTRAINT DF_ShiftSetting_AllowOtherShiftCarryOver DEFAULT (1), -- CF-24 — BỎ ở decisions Shift #47 (2026-12-12): không còn đọc / ghi / hiển thị, giữ cột để khỏi đổi CSDL (trước đó: true = ca người khác kéo qua đóng ngày với cảnh báo; false = chặn, BR-M10-078)
    SharedCashDrawer              bit             NOT NULL CONSTRAINT DF_ShiftSetting_SharedCashDrawer DEFAULT (0), -- CF-44: true = số bàn giao đầu ca theo ca Closed gần nhất của khách sạn (BR-M10-092, BR-M10-097)
    MaxShiftHours                 int             NULL,     -- CF-45: 1..168 giờ; trống hoặc chưa có dòng đọc là 24 (BR-M10-064, BR-M10-097)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm tạo dòng, giờ Việt Nam UTC+7
    CreatedUser                   int             NOT NULL,
    UpdatedDate                   datetime2       NOT NULL, -- bằng CreatedDate khi tạo dòng (BR-M10-098)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ShiftSetting PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ShiftSetting_DifferenceThreshold CHECK (DifferenceThreshold IS NULL OR (DifferenceThreshold >= 0 AND DifferenceThreshold = FLOOR(DifferenceThreshold))),
    CONSTRAINT CK_ShiftSetting_PayoutApprovalLimit CHECK (PayoutApprovalLimit IS NULL OR (PayoutApprovalLimit >= 0 AND PayoutApprovalLimit = FLOOR(PayoutApprovalLimit))),
    CONSTRAINT CK_ShiftSetting_MaxRecountCount CHECK (MaxRecountCount IS NULL OR MaxRecountCount BETWEEN 0 AND 99),
    CONSTRAINT CK_ShiftSetting_MaxShiftHours CHECK (MaxShiftHours IS NULL OR MaxShiftHours BETWEEN 1 AND 168)
);
-- BR-M10-051, BR-M10-098: một dòng mỗi khách sạn (chỉ mục thường, không lọc).
CREATE UNIQUE NONCLUSTERED INDEX UX_ShiftSetting_HotelId ON dbo.ShiftSetting (HotelId);

-- ShiftDayCut — Mốc đóng ngày hoặc mở lại ngày ghi vào ca đang mở: dòng ghi khi MOD-10 nhận sự kiện EV-10 (Đóng ngày) và EV-11 (Mở lại ngày) (MOD-10, F07; luồng 3 K36). CHỈ GHI THÊM: không sửa, không xoá (INV-01).
-- Nguồn: doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md và 04_F07_kiem-tra-ca-cho-cong-chan-moc-dong-ngay.md (bảng Trường dữ liệu); BR-M10-060, 061, 099, 105. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Duy nhất: (HotelId, NightAuditLogId) và EventId (chống xử lý lặp một sự kiện, BR-M10-061) — cả hai là chỉ mục DUY NHẤT (UX_ShiftDayCut_HotelId_NightAuditLogId, UX_ShiftDayCut_EventId). Enum: ENightAuditAction dùng chung với nhật ký đóng ngày của MOD-11, chỉ nhận 0 Close, 1 Reopen (không nhận 2 SetDate).
-- Biến thể audit theo SRS: CHỈ CreatedDate; người thực hiện nằm ở CutByUserId (thay CreatedUser, cùng cách nhật ký đóng ngày dùng UserId); KHÔNG có UpdatedDate, UpdatedUser, Status. NightAuditLogId là mã dòng nhật ký đóng ngày do MOD-11 giữ (tham chiếu mềm, không khoá ngoại). BusinessDate và CutByUserId trống được khi phong bì thiếu (BR-M10-105).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-10): kiểu varchar(64) của EventId; CK_ShiftDayCut_Action, CK_ShiftDayCut_EventId; chỉ mục thường IX_ShiftDayCut_HotelId_CutAt.
CREATE TABLE dbo.ShiftDayCut (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn, lấy từ phong bì sự kiện (DC-10, BR-M10-061)
    NightAuditLogId               int             NOT NULL, -- mã dòng nhật ký đóng ngày của MOD-11 (mã đối tượng của phong bì); không khoá ngoại
    Action                        tinyint         NOT NULL, -- ENightAuditAction: 0 Close (từ EV-10), 1 Reopen (từ EV-11)
    BusinessDate                  date            NULL,     -- ngày vừa đóng (EV-10) hoặc ngày được mở lại (EV-11); trống khi payload thiếu (BR-M10-105)
    CutAt                         datetime2       NOT NULL, -- thời điểm của phong bì sự kiện, giờ Việt Nam UTC+7
    CutByUserId                   int             NULL,     -- người đóng ngày hoặc mở lại ngày (mã người dùng của core); trống khi phong bì thiếu (BR-M10-105)
    EventId                       varchar(64)     NOT NULL, -- EventId của phong bì (DC-10); duy nhất, gặp lại thì bỏ qua
    CreatedDate                   datetime2       NOT NULL, -- thời điểm MOD-10 ghi dòng
    CONSTRAINT PK_ShiftDayCut PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ShiftDayCut_Action CHECK (Action IN (0, 1)),
    CONSTRAINT CK_ShiftDayCut_EventId CHECK (LEN(LTRIM(RTRIM(EventId))) > 0)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ShiftDayCut_HotelId_NightAuditLogId ON dbo.ShiftDayCut (HotelId, NightAuditLogId);
CREATE UNIQUE NONCLUSTERED INDEX UX_ShiftDayCut_EventId ON dbo.ShiftDayCut (EventId);
-- Bảng "Mốc đóng ngày trong ca" và nhật ký mốc lọc theo khoảng CutAt của khách sạn (BR-M10-047, BR-M10-099) ◐.
CREATE NONCLUSTERED INDEX IX_ShiftDayCut_HotelId_CutAt ON dbo.ShiftDayCut (HotelId, CutAt);

-- ShiftCashMovement — Khoản Nộp két và Chi tiền mặt trong ca, chỉ để đối soát tiền mặt của ca, KHÔNG phải giao dịch (MOD-10, F08; luồng 3 K32 đến K35). Không xoá dòng: huỷ khoản là đặt IsVoided khi ca còn Open (BR-M10-069).
-- Nguồn: doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md và 04_F08_nop-ket-va-chi-tien-mat-trong-ca.md (bảng Trường dữ liệu); BR-M10-066, 067, 068, 069, 079, 080, 081, 103. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Không có ràng buộc duy nhất. Enum: EShiftCashMovementType (Type), EShiftCashApprovalStatus (ApprovalStatus, cột cho phép trống). Trạng thái khoản theo luồng 3 suy từ hai cột: IsVoided = 1 là KT.DaHuy; ngược lại ApprovalStatus trống là KT.HieuLuc, 0 là KT.ChoXacNhan, 1 là KT.DaXacNhan, 2 là KT.BiTuChoi.
-- Không có Status bit (SRS dùng IsVoided và ApprovalStatus). CreatedUser = chủ ca ghi; UpdatedDate, UpdatedUser = thời điểm và người HUỶ khoản. Ca Closed bất biến (BR-M10-005). RequestId (DC-08) nằm ở sổ lệnh của nền tảng, không phải cột ở đây. Tiền: VND nguyên, decimal(15,2) (DC-11).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-10): CK_ShiftCashMovement_Type, CK_ShiftCashMovement_ApprovalStatus, CK_ShiftCashMovement_Amount, CK_ShiftCashMovement_Reason, CK_ShiftCashMovement_Recipient, CK_ShiftCashMovement_Void, CK_ShiftCashMovement_Decision; DF_ShiftCashMovement_IsVoided; hai chỉ mục thường IX_ShiftCashMovement_*.
CREATE TABLE dbo.ShiftCashMovement (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn của ca (A-10); bất biến (BR-M10-001)
    ShiftId                       int             NOT NULL, -- ca Open của chủ ca lúc ghi (BR-M10-066)
    Type                          tinyint         NOT NULL, -- EShiftCashMovementType: 0 NopKet (Nộp két), 1 ChiTienMat (Chi tiền mặt)
    Amount                        decimal(15,2)   NOT NULL, -- số nguyên từ 1, tối đa 13 chữ số (BR-M10-067)
    Reason                        nvarchar(500)   NOT NULL, -- từ 1 đến 500 ký tự sau khi bỏ khoảng trắng đầu và cuối (BR-M10-067, BR-M10-103)
    Recipient                     nvarchar(200)   NULL,     -- người nhận, CHỈ khoản Nộp két (BR-M10-066); khoản Chi không có
    IsVoided                      bit             NOT NULL CONSTRAINT DF_ShiftCashMovement_IsVoided DEFAULT (0), -- 1 = đã huỷ: không tính vào TotalDrop, TotalPayout (BR-M10-069)
    VoidReason                    nvarchar(500)   NULL,     -- bắt buộc khi IsVoided = 1 (BR-M10-069)
    ApprovalStatus                tinyint         NULL,     -- EShiftCashApprovalStatus: trống = không cần xác nhận (Nộp két, Chi không vượt hạn mức CF-19); 0 Pending (chờ xác nhận), 1 Confirmed (đã xác nhận), 2 Rejected (bị từ chối); chỉ khoản Chi (BR-M10-079)
    DecidedByUserId               int             NULL,     -- người thứ hai xác nhận hoặc từ chối, khác CreatedUser (BR-M10-080)
    DecidedAt                     datetime2       NULL,     -- giờ Việt Nam UTC+7
    DecidedBusinessDate           date            NULL,     -- ngày hệ thống lúc xác nhận / từ chối, đi cùng DecidedAt; CHỈ để hiển thị; trống = khoản cũ hoặc chưa quyết định (script 2026-12-12_ca-ngay-he-thong-dot-2.sql, decisions #45)
    DecisionNote                  nvarchar(500)   NULL,     -- bắt buộc khi xác nhận hoặc từ chối (BR-M10-080)
    CreatedDate                   datetime2       NOT NULL, -- giờ máy chủ lúc ghi, giờ Việt Nam UTC+7
    BusinessDate                  date            NULL,     -- ngày hệ thống lúc ghi khoản (VW-01), CHỈ để hiển thị «ngày hệ thống + giờ»; trống = khoản cũ / chưa có ngày hệ thống (script 2026-12-12_ca-ngay-he-thong.sql, decisions #43)
    CreatedUser                   int             NOT NULL, -- chủ ca (BR-M10-066)
    UpdatedDate                   datetime2       NULL,     -- thời điểm huỷ khoản
    VoidedBusinessDate            date            NULL,     -- ngày hệ thống lúc huỷ khoản, đi cùng UpdatedDate khi IsVoided; CHỈ để hiển thị; trống = khoản cũ hoặc chưa huỷ (script 2026-12-12_ca-ngay-he-thong-dot-2.sql, decisions #45)
    UpdatedUser                   int             NULL,     -- người huỷ khoản
    CONSTRAINT PK_ShiftCashMovement PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ShiftCashMovement_Type CHECK (Type IN (0, 1)),
    CONSTRAINT CK_ShiftCashMovement_ApprovalStatus CHECK (ApprovalStatus IS NULL OR (ApprovalStatus IN (0, 1, 2) AND Type = 1)),
    CONSTRAINT CK_ShiftCashMovement_Amount CHECK (Amount >= 1 AND Amount = FLOOR(Amount)),
    CONSTRAINT CK_ShiftCashMovement_Reason CHECK (LEN(LTRIM(RTRIM(Reason))) > 0),
    CONSTRAINT CK_ShiftCashMovement_Recipient CHECK (Recipient IS NULL OR (Type = 0 AND LEN(LTRIM(RTRIM(Recipient))) > 0)),
    CONSTRAINT CK_ShiftCashMovement_Void CHECK ((IsVoided = 0 AND VoidReason IS NULL) OR (IsVoided = 1 AND VoidReason IS NOT NULL AND LEN(LTRIM(RTRIM(VoidReason))) > 0 AND UpdatedDate IS NOT NULL AND UpdatedUser IS NOT NULL AND ISNULL(ApprovalStatus, 0) <> 2)),
    CONSTRAINT CK_ShiftCashMovement_Decision CHECK ((ISNULL(ApprovalStatus, 0) = 0 AND DecidedByUserId IS NULL AND DecidedAt IS NULL AND DecisionNote IS NULL) OR (ISNULL(ApprovalStatus, 0) IN (1, 2) AND DecidedByUserId IS NOT NULL AND DecidedAt IS NOT NULL AND DecisionNote IS NOT NULL AND LEN(LTRIM(RTRIM(DecisionNote))) > 0 AND DecidedByUserId <> CreatedUser))
);
-- Cột tham chiếu ca (đếm tham chiếu DC-12) và đọc các khoản của một ca để tính TotalDrop, TotalPayout, PendingPayoutCount (LF-M10-01 bước 4, BR-M10-075) ◐.
CREATE NONCLUSTERED INDEX IX_ShiftCashMovement_ShiftId ON dbo.ShiftCashMovement (ShiftId, Type);
-- Danh sách khoản chi chờ xác nhận của khách sạn, phân trang (BR-M10-072) ◐.
CREATE NONCLUSTERED INDEX IX_ShiftCashMovement_HotelId_ApprovalStatus ON dbo.ShiftCashMovement (HotelId, ApprovalStatus);

-- ShiftDefinition — Danh mục ca (ca sáng, chiều, đêm...) của khách sạn: nhãn và khoảng giờ gợi ý cho Mở ca, KHÔNG phải lịch phân ca (MOD-10, F09; D93).
-- Nguồn: doc/modules/MOD-10_ca-lam-viec/05_du-lieu.md và 04_F09_danh-muc-ca.md (bảng Trường dữ liệu); BR-M10-107 đến BR-M10-115. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Duy nhất: (HotelId, Name), không phân biệt hoa thường, tính cả ca Ngừng dùng (BR-M10-108) — chỉ mục thường, không lọc; không phân biệt hoa thường nhờ collation của CSDL (A-60: Vietnamese_100_CI_AS). Không xoá dòng: chỉ Ngừng dùng và Dùng lại (BR-M10-107, BR-M10-111). Không có dữ liệu khởi tạo.
-- Trạng thái là IsActive (bit, mặc định 1) theo SRS thay cho Status. EndTime nhỏ hơn StartTime là ca qua nửa đêm (BR-M10-109); IsOvernight, UsedCount tính ra, không lưu; ConfirmUsed, ExpectedUpdatedDate, RequestId là tham số lệnh, không phải cột. Biến thể audit theo SRS: UpdatedDate NOT NULL, bằng CreatedDate khi tạo dòng, đổi ở mỗi lần sửa, ngừng dùng, dùng lại (BR-M10-115). Order là từ khoá của T-SQL nên viết [Order].
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-10): kiểu time(0) của StartTime, EndTime; CK_ShiftDefinition_Name, CK_ShiftDefinition_Time, CK_ShiftDefinition_Order; DF_ShiftDefinition_IsActive; chỉ mục thường IX_ShiftDefinition_HotelId_IsActive_Order.
CREATE TABLE dbo.ShiftDefinition (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến (BR-M10-107)
    Name                          nvarchar(100)   NOT NULL, -- 1..100 ký tự sau khi cắt khoảng trắng đầu và cuối (BR-M10-108)
    StartTime                     time(0)         NOT NULL, -- giờ bắt đầu, giờ Việt Nam UTC+7, từ 00:00 đến 23:59, giây luôn 0 (BR-M10-109)
    EndTime                       time(0)         NOT NULL, -- giờ kết thúc, khác StartTime; nhỏ hơn StartTime là ca qua nửa đêm; khoảng giờ tính từ StartTime đến trước EndTime
    IsActive                      bit             NOT NULL CONSTRAINT DF_ShiftDefinition_IsActive DEFAULT (1), -- 1 Đang dùng, 0 Ngừng dùng (BR-M10-111)
    [Order]                       int             NOT NULL, -- 0..9999, cho phép trùng giữa các ca (BR-M10-110)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm tạo dòng, giờ Việt Nam UTC+7
    CreatedUser                   int             NOT NULL,
    UpdatedDate                   datetime2       NOT NULL, -- bằng CreatedDate khi tạo dòng (BR-M10-115)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ShiftDefinition PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ShiftDefinition_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_ShiftDefinition_Time CHECK (StartTime <> EndTime AND DATEPART(SECOND, StartTime) = 0 AND DATEPART(SECOND, EndTime) = 0),
    CONSTRAINT CK_ShiftDefinition_Order CHECK ([Order] BETWEEN 0 AND 9999)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ShiftDefinition_HotelId_Name ON dbo.ShiftDefinition (HotelId, Name);
-- Ô chọn ca của Mở ca: ca Đang dùng của khách sạn sắp theo [Order], StartTime, Id (BR-M10-110, BR-M10-113) ◐.
CREATE NONCLUSTERED INDEX IX_ShiftDefinition_HotelId_IsActive_Order ON dbo.ShiftDefinition (HotelId, IsActive, [Order], StartTime);

-- StockMovement — Sổ biến động kho: dòng Nhập kho (Import), Xuất kho (Export) và Điều chỉnh kiểm kê (Adjustment) theo (kho, sản phẩm) (MOD-12, F01, F02, F03, F04, F05, F07). CHỈ GHI THÊM: không sửa, không xoá qua ứng dụng (INV-01, BR-M12-002).
-- Nguồn: doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md (bảng "Cột của StockMovement") và 04_F02, F03, F05, F07_*.md (bảng Trường dữ liệu); BR-M12-003, BR-M12-004, BR-M12-010, BR-M12-080. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể AUD2 (BR-M12-008): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. Tồn KHÔNG lưu: luôn tính ra từ bảng này (BR-M12-003); không có giá vốn (BR-M12-015). Enum: Type = EStockMovementType. Duy nhất (Type, ReferenceTransactionItemId) CHỈ khi ReferenceTransactionItemId không trống (BR-M12-010): chỉ mục LỌC theo SRS, nếu không thì mọi dòng thủ công (cột này trống) đụng nhau.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (chi tiết ở qs-MOD-12): CreatedUser NOT NULL, 0 = Hệ thống thay cho NULL của SRS (BR-M12-079, A-59); WarehouseId, Date, CreatedDate không DEFAULT; CK_StockMovement_Date, _Quantity, _Note, _Reference, _Transfer, _Receipt (A-197); ba chỉ mục thường IX_StockMovement_ProductId, _WarehouseId, _TransferId (ba chỉ mục tính tồn và theo ngày là của SRS, BR-M12-003).
CREATE TABLE dbo.StockMovement (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến, bằng HotelId của sản phẩm và của kho (BR-M12-001)
    ProductId                     int             NOT NULL, -- sản phẩm cùng khách sạn có UseWarehouse true lúc ghi (BR-M12-005)
    WarehouseId                   int             NOT NULL, -- kho mà dòng làm đổi tồn, cùng khách sạn (BR-M12-080); mặc định ứng dụng là Kho chính (KHO_CHINH), không đặt DEFAULT ở DB vì Id của kho khác nhau theo khách sạn
    Type                          tinyint         NOT NULL, -- EStockMovementType: 0 Import (nhập kho), 1 Export (xuất kho), 2 Adjustment (điều chỉnh kiểm kê); giá trị mới chỉ thêm ở cuối (CR-02)
    Quantity                      decimal(10,3)   NOT NULL, -- Import và Export lớn hơn 0 (Export lưu số dương, trừ khi tính tồn); Adjustment khác 0 (âm giảm tồn, dương tăng tồn); tối đa 9,999,999.999 theo giá trị tuyệt đối (do kiểu cột)
    Date                          datetime2       NOT NULL, -- ngày thuần (giờ 00:00:00), bằng ngày hệ thống lúc ghi (BR-M12-006)
    ReferenceTransactionItemId    int             NULL,     -- dòng chi tiết giao dịch nguồn: chỉ có với dòng Export/Import tự sinh (BR-M12-010); trống với dòng thủ công
    TransferId                    int             NULL,     -- phiếu chuyển kho: chỉ có với hai dòng (một Export, một Import) của một phiếu chuyển kho (BR-M12-010, BR-M12-087)
    StockReceiptId                int             NULL,     -- phiếu nhập kho (F03): có với dòng Import khi lập phiếu và dòng Export đối ứng khi huỷ phiếu (A-197); trống với mọi dòng khác
    Note                          nvarchar(500)   NULL,     -- ghi chú; bắt buộc với Adjustment (BR-M12-033)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm ghi, giờ Việt Nam UTC+7 (BR-M12-007)
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59): cũng là giá trị của dòng tự sinh khi phong bì sự kiện thiếu người thực hiện (BR-M12-079)
    CONSTRAINT PK_StockMovement PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StockMovement_Type CHECK (Type IN (0, 1, 2)),
    CONSTRAINT CK_StockMovement_Quantity CHECK ((Type IN (0, 1) AND Quantity > 0) OR (Type = 2 AND Quantity <> 0)),
    CONSTRAINT CK_StockMovement_Date CHECK (Date = CAST(CAST(Date AS date) AS datetime2)),
    CONSTRAINT CK_StockMovement_Note CHECK (Type <> 2 OR (Note IS NOT NULL AND LEN(LTRIM(RTRIM(Note))) > 0)),
    CONSTRAINT CK_StockMovement_Reference CHECK (ReferenceTransactionItemId IS NULL OR (Type IN (0, 1) AND TransferId IS NULL)),
    CONSTRAINT CK_StockMovement_Transfer CHECK (TransferId IS NULL OR Type IN (0, 1)),
    CONSTRAINT CK_StockMovement_Receipt CHECK (StockReceiptId IS NULL OR (Type IN (0, 1) AND TransferId IS NULL AND ReferenceTransactionItemId IS NULL))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_StockMovement_Type_ReferenceTransactionItemId ON dbo.StockMovement (Type, ReferenceTransactionItemId) WHERE ReferenceTransactionItemId IS NOT NULL;
CREATE UNIQUE NONCLUSTERED INDEX UX_StockMovement_StockReceiptId_ProductId_Type ON dbo.StockMovement (StockReceiptId, ProductId, Type) WHERE StockReceiptId IS NOT NULL;
CREATE NONCLUSTERED INDEX IX_StockMovement_HotelId_WarehouseId_ProductId_Date ON dbo.StockMovement (HotelId, WarehouseId, ProductId, Date);
CREATE NONCLUSTERED INDEX IX_StockMovement_HotelId_ProductId_Date ON dbo.StockMovement (HotelId, ProductId, Date);
CREATE NONCLUSTERED INDEX IX_StockMovement_HotelId_Date ON dbo.StockMovement (HotelId, Date);
CREATE NONCLUSTERED INDEX IX_StockMovement_ProductId ON dbo.StockMovement (ProductId);
CREATE NONCLUSTERED INDEX IX_StockMovement_WarehouseId ON dbo.StockMovement (WarehouseId);
CREATE NONCLUSTERED INDEX IX_StockMovement_TransferId ON dbo.StockMovement (TransferId);

-- StockCount — Đầu phiếu kiểm kê kho: mỗi phiếu thuộc đúng một kho, gồm nhiều dòng StockCountLine (MOD-12, F04, F06).
-- Nguồn: doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md (bảng "Cột của StockCount") và 04_F04, F06_*.md (bảng Trường dữ liệu); BR-M12-049, BR-M12-050, BR-M12-053, BR-M12-059 đến BR-M12-062, BR-M12-073, BR-M12-082; SM-10 (hợp đồng). Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Enum: Status = EStockCountStatus (SM-10). KK.Bo của luồng 8 (xoá phiếu nháp, K62) KHÔNG phải giá trị: phiếu Nháp bị xoá thật cùng các dòng của nó. Phiếu không phải sổ cái: chỉ phiếu Nháp sửa và xoá được (BR-M12-050). UpdatedDate cùng Status là dấu so sánh-rồi-ghi (BR-M12-073); HotelId và WarehouseId bất biến sau khi tạo (BR-M12-001, BR-M12-082). Không có ràng buộc duy nhất (một khách sạn có nhiều phiếu Nháp cùng lúc, BR-M12-051).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (chi tiết ở qs-MOD-12): CK_StockCount_Status, _CountDate, _Reason, _ResolveNote, _Threshold, _Submitted, _Resolved; WarehouseId, CountDate, CreatedDate không DEFAULT; hai chỉ mục thường. Luật "người duyệt khác người lập và người gửi" (BR-M12-059) KHÔNG đặt ở DB vì OQ-M12-018 còn mở.
CREATE TABLE dbo.StockCount (
    Id                            int             IDENTITY(1,1) NOT NULL, -- số phiếu (BR-M12-049)
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M12-001)
    WarehouseId                   int             NOT NULL, -- kho của phiếu, cùng khách sạn; chọn khi lập phiếu, bất biến (BR-M12-082); mặc định ứng dụng là Kho chính, không đặt DEFAULT ở DB
    Status                        tinyint         NOT NULL CONSTRAINT DF_StockCount_Status DEFAULT (0), -- EStockCountStatus: 0 Draft (Nháp), 1 PendingApproval (Chờ duyệt), 2 Posted (Đã ghi), 3 Rejected (Từ chối); giá trị mới chỉ thêm ở cuối (CR-02)
    CountDate                     datetime2       NOT NULL, -- ngày thuần (giờ 00:00:00): ngày hệ thống lúc lập phiếu (BR-M12-051)
    Reason                        nvarchar(400)   NOT NULL, -- lý do kiểm kê, 1 đến 400 ký tự sau khi bỏ khoảng trắng đầu cuối (BR-M12-033)
    SubmittedUser                 int             NULL,     -- người bấm Ghi phiếu làm phiếu sang Chờ duyệt (BR-M12-053)
    SubmittedDate                 datetime2       NULL,     -- thời điểm phiếu sang Chờ duyệt (BR-M12-053)
    ThresholdAtSubmit             decimal(15,2)   NULL,     -- CF-21 lúc phiếu sang Chờ duyệt (BR-M12-053, BR-M12-062); số nguyên đồng từ 0 trở lên
    ResolvedUser                  int             NULL,     -- người duyệt hoặc từ chối (BR-M12-059)
    ResolvedDate                  datetime2       NULL,     -- thời điểm duyệt hoặc từ chối (BR-M12-060, BR-M12-061)
    ResolveNote                   nvarchar(500)   NULL,     -- ghi chú duyệt hoặc lý do từ chối, 1 đến 500 ký tự (BR-M12-060, BR-M12-061)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm lập phiếu, giờ Việt Nam UTC+7 (BR-M12-007)
    CreatedUser                   int             NOT NULL, -- người lập; 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- đặt khi phiếu hoặc một dòng của phiếu đổi, luôn lớn hơn giá trị cũ (BR-M12-073)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_StockCount PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StockCount_Status CHECK (Status IN (0, 1, 2, 3)),
    CONSTRAINT CK_StockCount_CountDate CHECK (CountDate = CAST(CAST(CountDate AS date) AS datetime2)),
    CONSTRAINT CK_StockCount_Reason CHECK (LEN(LTRIM(RTRIM(Reason))) > 0),
    CONSTRAINT CK_StockCount_ResolveNote CHECK (ResolveNote IS NULL OR LEN(LTRIM(RTRIM(ResolveNote))) > 0),
    CONSTRAINT CK_StockCount_Threshold CHECK (ThresholdAtSubmit IS NULL OR (ThresholdAtSubmit >= 0 AND ThresholdAtSubmit = ROUND(ThresholdAtSubmit, 0))),
    CONSTRAINT CK_StockCount_Submitted CHECK ((Status = 0 AND SubmittedUser IS NULL AND SubmittedDate IS NULL AND ThresholdAtSubmit IS NULL) OR (Status IN (1, 3) AND SubmittedUser IS NOT NULL AND SubmittedDate IS NOT NULL AND ThresholdAtSubmit IS NOT NULL) OR Status = 2),
    CONSTRAINT CK_StockCount_Resolved CHECK ((Status IN (0, 1) AND ResolvedUser IS NULL AND ResolvedDate IS NULL AND ResolveNote IS NULL) OR (Status = 3 AND ResolvedUser IS NOT NULL AND ResolvedDate IS NOT NULL AND ResolveNote IS NOT NULL) OR Status = 2)
);
CREATE NONCLUSTERED INDEX IX_StockCount_HotelId_Status_CountDate ON dbo.StockCount (HotelId, Status, CountDate);
CREATE NONCLUSTERED INDEX IX_StockCount_WarehouseId ON dbo.StockCount (WarehouseId);

-- StockCountLine — Dòng phiếu kiểm kê: mỗi dòng một sản phẩm của phiếu, kèm tồn lúc bắt đầu đếm, số đếm và kết quả ghi (MOD-12, F04, F06).
-- Nguồn: doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md (bảng "Cột của StockCountLine") và 04_F04, F06_*.md (bảng Trường dữ liệu); BR-M12-030, BR-M12-031, BR-M12-035, BR-M12-052 đến BR-M12-055, BR-M12-081. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Enum: Result = EStockCountLineResult. Duy nhất (StockCountId, ProductId): mỗi sản phẩm tối đa một dòng trong một phiếu (BR-M12-052). ProductId là khoá tham chiếu tới Product nên hàm đếm DC-12 đếm cả bảng này khi xoá sản phẩm. Các cột Lệch dự kiến, Giá trị lệch, Vượt ngưỡng là cột TÍNH RA, không lưu (BR-M12-034).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (chi tiết ở qs-MOD-12): CK_StockCountLine_Result, _CountedQuantity, _UnitPrice, _StockMovement; UnitPrice không DEFAULT; chỉ mục thường IX_StockCountLine_ProductId và IX_StockCountLine_StockMovementId (sổ biến động lọc dòng phiếu theo StockMovementId, 2026-12-14). Tên cột do người viết SRS đặt (OQ-M12-011 còn mở).
CREATE TABLE dbo.StockCountLine (
    Id                            int             IDENTITY(1,1) NOT NULL,
    StockCountId                  int             NOT NULL, -- phiếu cha
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của phiếu và của sản phẩm (BR-M12-001)
    ProductId                     int             NOT NULL, -- sản phẩm cùng khách sạn có UseWarehouse true, mọi Status của sản phẩm (BR-M12-030)
    ExpectedStock                 decimal(15,3)   NOT NULL, -- tồn của (kho của phiếu, sản phẩm) lúc thêm dòng / Lấy lại tồn / Xác nhận tồn mới; có thể âm (BR-M12-052)
    CountedQuantity               decimal(10,3)   NULL,     -- số đếm từ 0 đến 9,999,999.999; trống đến khi người dùng nhập, bắt buộc khi ghi phiếu (BR-M12-031)
    UnitPrice                     decimal(15,2)   NOT NULL, -- Product.Price hệ thống chép vào dòng lúc thêm dòng (BR-M12-081); không đổi khi giá bán đổi sau đó
    Result                        tinyint         NOT NULL CONSTRAINT DF_StockCountLine_Result DEFAULT (0), -- EStockCountLineResult: 0 NotPosted (Chưa ghi), 1 Posted (Đã ghi), 2 Matched (Khớp), 3 StockChanged (Tồn đã đổi), 4 Skipped (Bỏ qua do sản phẩm không còn theo dõi kho); giá trị mới chỉ thêm ở cuối (CR-02)
    StockAtPosting                decimal(15,3)   NULL,     -- tồn đọc dưới khoá Product ở lần ghi gần nhất (BR-M12-054)
    Difference                    decimal(15,3)   NULL,     -- số đếm trừ tồn lúc ghi (BR-M12-054); trống khi lệch vượt giới hạn một dòng kho (BR-M12-076)
    StockMovementId               int             NULL,     -- dòng Adjustment đã ghi; chỉ có khi Result = 1 (BR-M12-035)
    ResultMessage                 nvarchar(500)   NULL,     -- thông điệp của lần ghi gần nhất (BR-M12-054)
    Note                          nvarchar(400)   NULL,     -- ghi chú riêng của dòng, tối đa 400 ký tự (BR-M12-033)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm thêm dòng, giờ Việt Nam UTC+7 (BR-M12-007)
    CreatedUser                   int             NOT NULL, -- người thêm dòng; 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_StockCountLine PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StockCountLine_Result CHECK (Result IN (0, 1, 2, 3, 4)),
    CONSTRAINT CK_StockCountLine_CountedQuantity CHECK (CountedQuantity IS NULL OR CountedQuantity >= 0),
    CONSTRAINT CK_StockCountLine_UnitPrice CHECK (UnitPrice >= 0),
    CONSTRAINT CK_StockCountLine_StockMovement CHECK (StockMovementId IS NULL OR Result = 1)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_StockCountLine_StockCountId_ProductId ON dbo.StockCountLine (StockCountId, ProductId);
CREATE NONCLUSTERED INDEX IX_StockCountLine_ProductId ON dbo.StockCountLine (ProductId);
CREATE NONCLUSTERED INDEX IX_StockCountLine_StockMovementId ON dbo.StockCountLine (StockMovementId);

-- StockSetting — Cấu hình kho theo khách sạn: ngưỡng giá trị lệch kiểm kê cần duyệt CF-21 (MOD-12, F06).
-- Nguồn: doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md (bảng "Cột của StockSetting") và 04_F06_*.md (bảng Trường dữ liệu); BR-M12-062; mục 2.3 hợp đồng 0.4.1, DC-11. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Một dòng mỗi khách sạn: chỉ mục duy nhất theo HotelId. Không có dòng hoặc CountApprovalThreshold trống nghĩa là không có ngưỡng, không phiếu nào cần duyệt (CR-07); MOD-12 KHÔNG đặt giá trị mặc định cho ngưỡng. Không có cột Status (SRS không nêu). Không công bố qua khung nhìn nào.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (chi tiết ở qs-MOD-12): CK_StockSetting_Threshold (số nguyên đồng từ 0 trở lên, theo BR-M12-062); CountApprovalThreshold không DEFAULT.
CREATE TABLE dbo.StockSetting (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); duy nhất (BR-M12-062)
    CountApprovalThreshold        decimal(15,2)   NULL,     -- CF-21: số nguyên đồng từ 0 trở lên, tối đa 13 chữ số (DC-11); trống = không có ngưỡng; 0 = mọi dòng có lệch khác 0 cần duyệt
    CreatedDate                   datetime2       NOT NULL, -- thời điểm tạo dòng, giờ Việt Nam UTC+7 (BR-M12-007)
    CreatedUser                   int             NOT NULL, -- người tạo dòng; 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,     -- người đổi ngưỡng gần nhất (BR-M12-062)
    CONSTRAINT PK_StockSetting PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StockSetting_Threshold CHECK (CountApprovalThreshold IS NULL OR (CountApprovalThreshold >= 0 AND CountApprovalThreshold = ROUND(CountApprovalThreshold, 0)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_StockSetting_HotelId ON dbo.StockSetting (HotelId);

-- StockTransfer — Phiếu chuyển kho: một sản phẩm từ kho nguồn sang kho đích (MOD-12, F07). CHỈ GHI THÊM: không sửa, không huỷ, không xoá (BR-M12-088).
-- Nguồn: doc/modules/MOD-12_kho-toi-thieu/05_du-lieu.md (bảng "Cột của StockTransfer") và 04_F07_*.md (bảng Trường dữ liệu); BR-M12-086, BR-M12-087, BR-M12-088; hợp đồng 0.4.46 (D93), 0.4.47. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể AUD2 (BR-M12-008): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. Mỗi phiếu có đúng hai dòng StockMovement mang TransferId bằng Id của phiếu (Export ở kho nguồn, Import ở kho đích). Không có ràng buộc duy nhất. Tồn kho nguồn đủ để chuyển là luật cần bảng khác: máy chủ kiểm (BR-M12-086).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (chi tiết ở qs-MOD-12): CK_StockTransfer_Date, _Quantity, _Warehouses; ba chỉ mục thường IX_StockTransfer_ProductId, _FromWarehouseId, _ToWarehouseId (cột tham chiếu, DC-12); chỉ mục (HotelId, Date) là của SRS.
CREATE TABLE dbo.StockTransfer (
    Id                            int             IDENTITY(1,1) NOT NULL, -- số phiếu; bằng TransferId của hai dòng kho (BR-M12-087)
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của sản phẩm và của hai kho (BR-M12-001)
    FromWarehouseId               int             NOT NULL, -- kho nguồn, đang Sử dụng hoặc đã Ngừng sử dụng lúc ghi (BR-M12-086)
    ToWarehouseId                 int             NOT NULL, -- kho đích, đang Sử dụng lúc ghi, khác kho nguồn (BR-M12-086)
    ProductId                     int             NOT NULL, -- sản phẩm có UseWarehouse true và Status true lúc ghi (BR-M12-086)
    Quantity                      decimal(10,3)   NOT NULL, -- lớn hơn 0, tối đa 9,999,999.999 (do kiểu cột); không lớn hơn tồn kho nguồn lúc ghi (máy chủ kiểm)
    Date                          datetime2       NOT NULL, -- ngày thuần (giờ 00:00:00), bằng ngày hệ thống lúc ghi (BR-M12-006, BR-M12-087)
    Note                          nvarchar(500)   NULL,     -- ghi chú, tối đa 500 ký tự (BR-M12-087)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm ghi, giờ Việt Nam UTC+7 (BR-M12-007)
    CreatedUser                   int             NOT NULL, -- người bấm Lưu; 0 = Hệ thống (A-59)
    CONSTRAINT PK_StockTransfer PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StockTransfer_Date CHECK (Date = CAST(CAST(Date AS date) AS datetime2)),
    CONSTRAINT CK_StockTransfer_Quantity CHECK (Quantity > 0),
    CONSTRAINT CK_StockTransfer_Warehouses CHECK (FromWarehouseId <> ToWarehouseId)
);
CREATE NONCLUSTERED INDEX IX_StockTransfer_HotelId_Date ON dbo.StockTransfer (HotelId, Date);
CREATE NONCLUSTERED INDEX IX_StockTransfer_ProductId ON dbo.StockTransfer (ProductId);
CREATE NONCLUSTERED INDEX IX_StockTransfer_FromWarehouseId ON dbo.StockTransfer (FromWarehouseId);
CREATE NONCLUSTERED INDEX IX_StockTransfer_ToWarehouseId ON dbo.StockTransfer (ToWarehouseId);

-- StockReceipt — Phiếu nhập kho: nhiều sản phẩm vào MỘT kho trong một lần lưu (MOD-12, F03, K57 / K81). Lưu là vào kho ngay (không nháp, không duyệt); sai thì HUỶ cả phiếu bằng dòng Export đối ứng, không xoá, không sửa dòng sổ kho cũ.
-- Nguồn: F-12-03-nhap-kho.md (R-12-03-26…30); quyết định A-197 (dev chốt 2026-12-15 trên bản mẫu features/sample/stock-receipt: «nhập kho phải theo danh sách, lập đơn để nhập»). Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Dòng của phiếu = các dòng StockMovement có StockReceiptId = Id của phiếu (Import khi lập phiếu; thêm một Export mỗi sản phẩm khi huỷ): KHÔNG có bảng dòng riêng. Mỗi (phiếu, sản phẩm) có tối đa một Import và một Export (chỉ mục duy nhất lọc ở StockMovement).
-- Biến thể AUD2 + thông tin huỷ (BR-M12-008): CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser; Status chỉ đổi MỘT lần từ 1 (Posted) sang 2 (Cancelled) kèm CancelledDate / CancelledUser / CancelReason (CK_StockReceipt_Cancel). Enum: Status = EStockReceiptStatus. Tên nhà cung cấp là chữ gõ tay, không có danh mục nhà cung cấp, không có giá, không có số hoá đơn (R-12-03-19).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt: CK_StockReceipt_Date, _Status, _Cancel; hai chỉ mục IX_StockReceipt_HotelId_Date (cho danh sách, lọc theo ngày) và IX_StockReceipt_WarehouseId (cột tham chiếu, DC-12); không FK (R-sql).
CREATE TABLE dbo.StockReceipt (
    Id                            int             IDENTITY(1,1) NOT NULL, -- số phiếu; bằng StockReceiptId của các dòng StockMovement của phiếu
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của kho và của mọi sản phẩm trong phiếu (BR-M12-001)
    WarehouseId                   int             NOT NULL, -- kho nhập, đang Sử dụng lúc lập phiếu (BR-M12-083); một phiếu một kho
    Date                          datetime2       NOT NULL, -- ngày thuần (giờ 00:00:00), bằng ngày hệ thống lúc lập phiếu (BR-M12-006)
    SupplierName                  nvarchar(200)   NULL,     -- nhà cung cấp gõ tay, tối đa 200 ký tự; không có danh mục nhà cung cấp
    Note                          nvarchar(500)   NULL,     -- ghi chú, tối đa 500 ký tự
    Status                        tinyint         NOT NULL, -- EStockReceiptStatus: 1 Posted (Đã nhập), 2 Cancelled (Đã huỷ); giá trị mới chỉ thêm ở cuối (CR-02)
    CancelledDate                 datetime2       NULL,     -- thời điểm huỷ, giờ Việt Nam UTC+7; chỉ có khi Status = 2
    CancelledUser                 int             NULL,     -- người huỷ; chỉ có khi Status = 2
    CancelReason                  nvarchar(500)   NULL,     -- lý do huỷ, bắt buộc khi Status = 2, tối đa 500 ký tự
    CreatedDate                   datetime2       NOT NULL, -- thời điểm lập, giờ Việt Nam UTC+7 (BR-M12-007)
    CreatedUser                   int             NOT NULL, -- người bấm Lưu; 0 = Hệ thống (A-59)
    CONSTRAINT PK_StockReceipt PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_StockReceipt_Date CHECK (Date = CAST(CAST(Date AS date) AS datetime2)),
    CONSTRAINT CK_StockReceipt_Status CHECK (Status IN (1, 2)),
    CONSTRAINT CK_StockReceipt_Cancel CHECK (
        (Status = 1 AND CancelledDate IS NULL AND CancelledUser IS NULL AND CancelReason IS NULL)
        OR (Status = 2 AND CancelledDate IS NOT NULL AND CancelledUser IS NOT NULL AND CancelReason IS NOT NULL AND LEN(LTRIM(RTRIM(CancelReason))) > 0)
    )
);
CREATE NONCLUSTERED INDEX IX_StockReceipt_HotelId_Date ON dbo.StockReceipt (HotelId, Date);
CREATE NONCLUSTERED INDEX IX_StockReceipt_WarehouseId ON dbo.StockReceipt (WarehouseId);

-- Complaint — Khiếu nại của khách gắn với một đơn đặt phòng; đền bù và hoàn tiền chỉ được trỏ tới bằng mã giao dịch (MOD-13, F01 ghi khiếu nại, F02 đền bù, F03 theo dõi xử lý, F04 danh sách).
-- Nguồn: doc/modules/MOD-13_khieu-nai-den-bu/05_du-lieu.md và 04_F01..F04_*.md (bảng Trường dữ liệu); hợp đồng 03 mục 2.3 hàng Complaint, SM-08, DC-12, VW-16. Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Duy nhất (chỉ mục LỌC vì SRS đòi rõ "khi khác trống"): TransactionId, RefundTransactionId — một giao dịch chỉ gắn một khiếu nại; KHÔNG duy nhất theo đơn (một đơn có nhiều khiếu nại). Không xoá dòng (BR-M13-006). Enum: EComplaintStatus (Status), EComplaintSeverity (Severity).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (chi tiết ở qs-MOD-13): CK_Complaint_Description, CK_Complaint_Resolved, CK_Complaint_Assigned, CK_Complaint_RoomId; IX_Complaint_ComplaintCategoryId, IX_Complaint_RoomId; tên và thứ tự cột của năm chỉ mục gợi ý; độ dài 2000 của ResolvedNote.
-- Dữ liệu cá nhân (Q-05, GAP-23): bảng KHÔNG lưu mã khách (BR-M13-001) — khách của khiếu nại suy ra qua đơn; chỉ có hai cột văn bản tự do Description, ResolvedNote (có thể chứa dữ liệu cá nhân, bị ghi đè "ĐÃ ẨN DANH" khi nhận EV-24, BR-M13-052, BR-M13-065; cách che chờ pháp chế, OQ-M13-009).
CREATE TABLE dbo.Complaint (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của đơn, BẤT BIẾN sau khi tạo (BR-M13-001)
    ReservationId                 int             NOT NULL, -- đơn đặt phòng (MOD-06) cùng khách sạn; đổi được khi sửa chỉ nếu TransactionId và RefundTransactionId đều trống (BR-M13-023)
    ReservationRoomId             int             NULL,     -- phòng-đơn liên quan (MOD-06), thuộc đơn; trống = khiếu nại chung của đơn (BR-M13-019)
    RoomId                        int             NULL,     -- "Phòng lúc ghi" (MOD-02): hệ thống chép từ phòng của phòng-đơn lúc ghi, không đổi khi đổi phòng về sau; nội bộ, không công bố VW-16; tính vào DC-12 (BR-M13-060, BR-M02-159)
    ComplaintCategoryId           int             NOT NULL, -- loại khiếu nại (MOD-01 ComplaintCategory); chọn mới thì phải đang Sử dụng (BR-M13-018); MOD-01 đếm cột này (DC-12)
    Severity                      tinyint         NOT NULL, -- EComplaintSeverity: 0 Thấp, 1 Trung bình, 2 Cao; bắt buộc, không mặc định (BR-M13-008)
    Description                   nvarchar(2000)  NOT NULL, -- mô tả khiếu nại, 1..2000 ký tự sau khi bỏ khoảng trắng đầu cuối (BR-M13-020); văn bản tự do, bị ghi đè "ĐÃ ẨN DANH" theo BR-M13-052, BR-M13-065
    Status                        tinyint         NOT NULL CONSTRAINT DF_Complaint_Status DEFAULT (0), -- EComplaintStatus (SM-08): 0 Open (KN.Mo), 1 Resolved (KN.DaXong), 2 InProgress (KN.DangXuLy, thêm ở cuối theo CR-02); khi thêm luôn 0 (BR-M13-007, BR-M13-016)
    AssignedUserId                int             NULL,     -- người phụ trách: mã người dùng của core; trống chỉ khi chưa phân công, KHÔNG trống khi InProgress (BR-M13-040, BR-M13-041)
    ResolvedNote                  nvarchar(2000)  NULL,     -- ghi chú kết quả: bắt buộc 1..2000 ký tự khi Resolved, trống ở trạng thái khác (BR-M13-042); mở lại thì xoá (BR-M13-050); văn bản tự do như Description
    ResolvedDate                  datetime2       NULL,     -- thời điểm đóng theo giờ UTC+7, hệ thống điền; chỉ có giá trị khi Resolved (BR-M13-042, BR-M13-050)
    TransactionId                 int             NULL,     -- giao dịch đền bù (MOD-08 Transaction, dịch vụ COMPENSATION, Total âm): do MOD-13 ghi từ khiếu nại hoặc gắn từ giao dịch đã ghi ở Folio; về trống khi gỡ gắn (BR-M13-034, BR-M13-058, BR-M13-063)
    RefundTransactionId           int             NULL,     -- giao dịch hoàn tiền sau Check-out (MOD-08 Transaction, Refund, PostMode Adjustment): MOD-13 chỉ gắn, không ghi tiền; về trống khi gỡ gắn (BR-M13-051, BR-M13-064)
    DateSystem                    date            NULL,     -- ngày hệ thống lúc ghi khiếu nại (VW-01), hệ thống điền khi thêm, không đổi; trống khi khách sạn chưa có ngày hệ thống; công bố VW-16 (BR-M13-061)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- trống tới lần ghi đầu tiên sau khi tạo (BR-M13-009); bộ xử lý EV-24 chỉ đặt UpdatedDate, giữ UpdatedUser, và chỉ với khiếu nại CHƯA đóng — khiếu nại đã đóng giữ nguyên UpdatedDate (F-13-01 R-13-01-34, OQ-M13-028)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_Complaint PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Complaint_Severity CHECK (Severity IN (0, 1, 2)),
    CONSTRAINT CK_Complaint_Status CHECK (Status IN (0, 1, 2)),
    CONSTRAINT CK_Complaint_Description CHECK (LEN(Description) > 0 AND Description = LTRIM(RTRIM(Description))),
    -- ◐ BR-M13-042, BR-M13-050: ResolvedNote và ResolvedDate chỉ có giá trị (và phải có đủ cả hai) khi Resolved; Open và InProgress thì cả hai trống. Ghi đè EV-24 ở khiếu nại Open / InProgress chỉ đổi Description nên không chạm CHECK này.
    CONSTRAINT CK_Complaint_Resolved CHECK ((Status = 1 AND ResolvedDate IS NOT NULL AND ResolvedNote IS NOT NULL AND LEN(LTRIM(RTRIM(ResolvedNote))) > 0) OR (Status IN (0, 2) AND ResolvedDate IS NULL AND ResolvedNote IS NULL)),
    -- ◐ BR-M13-040, BR-M13-041: InProgress luôn có người phụ trách (Open và Resolved có thể chưa phân công).
    CONSTRAINT CK_Complaint_Assigned CHECK (Status <> 2 OR AssignedUserId IS NOT NULL),
    -- ◐ BR-M13-060: ReservationRoomId trống thì RoomId trống.
    CONSTRAINT CK_Complaint_RoomId CHECK (RoomId IS NULL OR ReservationRoomId IS NOT NULL)
);
-- 05_du-lieu.md: "TransactionId khi khác trống; RefundTransactionId khi khác trống (chỉ mục duy nhất có điều kiện)" — một giao dịch chỉ gắn một khiếu nại (BR-M13-051, BR-M13-058); gỡ gắn đặt cột về trống nên gắn lại được. Lọc theo NOT NULL là ngoại lệ có chủ đích của quy ước "không lọc" ở A-60 (như RoomBlock).
CREATE UNIQUE NONCLUSTERED INDEX UX_Complaint_TransactionId ON dbo.Complaint (TransactionId) WHERE TransactionId IS NOT NULL;
CREATE UNIQUE NONCLUSTERED INDEX UX_Complaint_RefundTransactionId ON dbo.Complaint (RefundTransactionId) WHERE RefundTransactionId IS NOT NULL;
-- Chỉ mục gợi ý của 05_du-lieu.md cho danh sách F04 (BR-M13-044, BR-M13-046, BR-M13-047); tên và thứ tự cột theo đúng gợi ý ◐.
CREATE NONCLUSTERED INDEX IX_Complaint_HotelId_Status_CreatedDate ON dbo.Complaint (HotelId, Status, CreatedDate); -- bộ lọc Trạng thái mặc định, sắp theo ngày ghi nhận, ba thẻ đếm
CREATE NONCLUSTERED INDEX IX_Complaint_HotelId_AssignedUserId ON dbo.Complaint (HotelId, AssignedUserId); -- bộ lọc Người phụ trách, công tắc Của tôi, thẻ "giao cho tôi"
CREATE NONCLUSTERED INDEX IX_Complaint_ReservationId ON dbo.Complaint (ReservationId); -- tìm khiếu nại theo đơn: cảnh báo trùng (BR-M13-062), ô tìm nhanh, GATE-11 và EV-24 (BR-M13-052, BR-M13-053)
CREATE NONCLUSTERED INDEX IX_Complaint_HotelId_RoomId ON dbo.Complaint (HotelId, RoomId); -- ô tìm nhanh theo phòng lúc ghi (BR-M13-045)
CREATE NONCLUSTERED INDEX IX_Complaint_HotelId_DateSystem ON dbo.Complaint (HotelId, DateSystem); -- báo cáo theo ngày kinh doanh qua VW-16 (BR-M13-061)
-- DC-12: MOD-01 đếm khiếu nại theo loại trước khi xoá cứng / Ngừng sử dụng (05_du-lieu.md); MOD-02 đếm theo RoomId khi xoá cứng phòng hoặc đổi thuộc tính khoá (BR-M02-159, 05_du-lieu.md MOD-02) — đếm theo một cột, không kèm HotelId ◐.
CREATE NONCLUSTERED INDEX IX_Complaint_ComplaintCategoryId ON dbo.Complaint (ComplaintCategoryId);
CREATE NONCLUSTERED INDEX IX_Complaint_RoomId ON dbo.Complaint (RoomId);

-- Không có dữ liệu khởi tạo (khiếu nại do nhân viên ghi, BR-M13-016): không có dòng SeedLedger.

-- EInvoice — Hoá đơn điện tử (đầu hoá đơn: người mua, người bán, mẫu số, ký hiệu, nhà cung cấp, tổng, bằng chữ, vòng đời nháp → ký → phát hành → huỷ / điều chỉnh / thay thế) (MOD-09, F01 lập nháp; F02 ký và phát hành; F03 điều chỉnh, thay thế, huỷ).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F01, F02, F03_*.md (bảng Trường dữ liệu); BR-M09-003, BR-M09-004, BR-M09-043, BR-M09-048, BR-M09-053, BR-M09-067, BR-M09-143, BR-M09-146; hợp đồng 03 SM-02, INV-13, INV-23, mục 2.3. Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Trạng thái Status = EInvoiceStatus (tinyint, SM-02, luồng 5 mã HD.*): 0 Draft, 1 Signed, 2 Issued, 3 Cancelled, 4 Adjusted, 5 Replaced. HD.Bo KHÔNG có giá trị lưu: nháp bị xoá CỨNG (BR-M09-033). Từ Signed trở đi nội dung bất biến, chỉ ghi các cột vòng đời (BR-M09-004). Enum khác: EInvoiceType, EInvoiceRelationType, EPaymentMethodType, EInvoiceBuyerSourceType, EInvoiceBuyerIdType, EInvoiceEnvironment (enums.md).
-- Duy nhất (chỉ mục LỌC vì SRS đòi rõ điều kiện): (HotelId, TemplateNo, SeriesSymbol, InvoiceNumber) khi InvoiceNumber có giá trị; (HotelId, IssueRequestId) khi có giá trị; RelatedInvoiceId của hoá đơn quan hệ đang mở (Draft hoặc Signed). Tiền VND, decimal(15,2) đồng nguyên (DC-11, BR-M09-007). Không khoá ngoại: RelatedInvoiceId trỏ EInvoice, ProviderConfigId trỏ EInvoiceProviderConfig, BuyerSourceId là mã Partner hoặc Customer cùng HotelId (snapshot, BR-M09-110).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoice_BuyerName, _BuyerSource, _BuyerPartner, _BuyerTaxCodeAddress, _BuyerIdType, _BuyerBudgetUnitCode, _WholeVnd, _TotalAmount, _TotalAmountRange, _TotalAmountPositive, _Relation, _RelationReason, _LegalInvoiceDate, _Draft, _Signed, _Issued, _Cancelled, _CancelReason, _IssueRequestId, _IssueAttemptCount; tám chỉ mục thường IX_EInvoice_*; điều kiện lọc Status <= 1 (Draft, Signed) của UX_EInvoice_RelatedInvoiceId_Open.
CREATE TABLE dbo.EInvoice (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M09-001, INV-16)
    InvoiceType                   tinyint         NOT NULL CONSTRAINT DF_EInvoice_InvoiceType DEFAULT (0), -- EInvoiceType: 0 GTGT (khấu trừ), 1 BanHang (bán hàng trực tiếp) (BR-M09-029)
    HasTaxAuthorityCode           bit             NOT NULL CONSTRAINT DF_EInvoice_HasTaxAuthorityCode DEFAULT (1), -- true = hoá đơn có mã của cơ quan thuế (BR-M09-029)
    InvoiceDate                   datetime2       NOT NULL, -- ngày hệ thống (ngày kinh doanh, VW-01) lúc tạo nháp; không đổi; nghiệp vụ so sánh theo phần ngày (BR-M09-008)
    LegalInvoiceDate              date            NULL,     -- ngày lập pháp lý = phần ngày của SignedAt; trống ở Draft; bất biến (BR-M09-008, BR-M09-043)
    Status                        tinyint         NOT NULL CONSTRAINT DF_EInvoice_Status DEFAULT (0), -- EInvoiceStatus (SM-02): 0 Draft (HD.Draft), 1 Signed (HD.Signed), 2 Issued (HD.Issued), 3 Cancelled (HD.Cancelled), 4 Adjusted (HD.Adjusted), 5 Replaced (HD.Replaced); chỉ MOD-09 đổi, không quay lui (BR-M09-003); Draft không khoá bill, Signed + Issued + Adjusted giữ khoá bill
    TemplateNo                    nvarchar(20)    NULL,     -- mẫu số hoá đơn; bắt buộc từ khi Signed, trống ở Draft; snapshot cấu hình lúc ký (BR-M09-043)
    SeriesSymbol                  nvarchar(20)    NULL,     -- ký hiệu hoá đơn; bắt buộc từ khi Signed, trống ở Draft; snapshot (BR-M09-043)
    ProviderCode                  nvarchar(50)    NULL,     -- mã nhà cung cấp (MINVOICE, FAST, VIETTEL); bắt buộc từ khi Signed; snapshot; danh sách bộ chuyển đổi đã cài do máy chủ kiểm (BR-M09-074)
    ProviderConfigId              int             NULL,     -- cấu hình đã dùng lúc ký (EInvoiceProviderConfig); mọi thao tác sau với nhà cung cấp dùng đúng cấu hình này (BR-M09-043, BR-M09-045); MOD-09 đếm cột này khi sửa cấu hình (BR-M09-072)
    ProviderEnvironment           tinyint         NULL,     -- EInvoiceEnvironment: 0 Thu (Thử), 1 That (Thật); chụp từ EnvironmentLabel của cấu hình ở lần phát hành đầu cùng lúc lưu IssueRequestId; trống khi chưa phát hành lần nào; bất biến sau khi chụp (BR-M09-117); nội bộ, không công bố VW-12
    SellerName                    nvarchar(200)   NULL,     -- người bán: CompanyName của khách sạn, trống thì Name; snapshot lúc ký; bắt buộc từ khi Signed (BR-M09-043, BR-M09-109)
    SellerTaxCode                 nvarchar(50)    NULL,     -- mã số thuế người bán; snapshot lúc ký; bắt buộc từ khi Signed (BR-M09-043)
    SellerAddress                 nvarchar(1000)  NULL,     -- địa chỉ người bán; snapshot lúc ký; không sửa (BR-M09-043)
    BuyerName                     nvarchar(200)   NOT NULL, -- tên người mua; thiếu thì không lưu "Hoá đơn chưa có người mua" (BR-M09-028); EV-24 che thành "ĐÃ ẨN DANH" ở nháp (BR-M09-038)
    BuyerTaxCode                  nvarchar(20)    NULL,     -- mã số thuế người mua; bắt buộc khi BuyerSourceType = 1; có giá trị thì BuyerAddress bắt buộc (BR-M09-143, BR-M09-146)
    BuyerAddress                  nvarchar(500)   NULL,     -- địa chỉ người mua
    BuyerIdCard                   nvarchar(20)    NULL,     -- số giấy tờ người mua; lưu nguyên văn, KHÔNG mã hoá, hiện đầy đủ (D90, BR-M09-010, BR-M09-150)
    BuyerIdType                   tinyint         NULL,     -- EInvoiceBuyerIdType: 1 CitizenId (căn cước hoặc CCCD, BuyerIdCard tối đa 12 ký tự), 2 Passport (hộ chiếu); chỉ có giá trị khi BuyerIdCard có giá trị (BR-M09-129; ràng buộc "có số giấy tờ" để máy chủ kiểm, xem qs-MOD-09 về EV-24)
    BuyerBudgetUnitCode           nvarchar(7)     NULL,     -- mã đơn vị có quan hệ với ngân sách của người mua: tối đa 7 ký tự chữ và số (BR-M09-129)
    BuyerEmail                    nvarchar(100)   NULL,     -- định dạng email do máy chủ kiểm (BR-M09-028)
    BuyerSourceType               tinyint         NOT NULL CONSTRAINT DF_EInvoice_BuyerSourceType DEFAULT (0), -- EInvoiceBuyerSourceType: 0 Manual (nhập tay), 1 Partner (đối tác), 2 Customer (khách) (BR-M09-025, BR-M09-026, BR-M09-027)
    BuyerSourceId                 int             NULL,     -- mã Partner (BuyerSourceType 1) hoặc Customer (2) cùng HotelId, để truy vết và kiểm GATE-11; không khoá ngoại (snapshot); trống khi nhập tay (BR-M09-037, BR-M09-110)
    BuyerPersonalDataCleared      bit             NOT NULL CONSTRAINT DF_EInvoice_BuyerPersonalDataCleared DEFAULT (0), -- true khi EV-24 đã che nháp; nháp này không ký được cho tới khi nhập lại người mua (BR-M09-038)
    BuyerKind                     tinyint         NULL,     -- EInvoiceBuyerKind: 0 Individual (cá nhân), 1 Organization (đơn vị), 2 Consumer (người tiêu dùng không lấy hoá đơn); NULL = hoá đơn lập trước khi có kiểu người mua (NĐ 254/2026, quyết định EInvoice #38)
    BuyerNationalityId            int             NULL,     -- quốc tịch của khách nước ngoài (danh mục lõi, không khoá ngoại); chỉ có khi BuyerKind = 0 và BuyerIdType = 2 (#38)
    BuyerNationality              nvarchar(200)   NULL,     -- tên quốc tịch chụp lúc lưu nháp, gửi nhà cung cấp (#38)
    NeedsRecheck                  bit             NOT NULL CONSTRAINT DF_EInvoice_NeedsRecheck DEFAULT (0), -- true khi nhận EV-11 mà nháp chứa bill của đơn có ngày hoàn tất bằng ngày được mở lại (BR-M09-036)
    PaymentMethod                 tinyint         NOT NULL, -- EPaymentMethodType: 0 TienMat (tiền mặt), 1 ChuyenKhoan (chuyển khoản); bắt buộc chọn, điền sẵn khi suy ra được, không có DEFAULT (BR-M09-029, BR-M09-147)
    LinesMerged                   bit             NOT NULL CONSTRAINT DF_EInvoice_LinesMerged DEFAULT (0), -- true khi nháp dùng tuỳ chọn gộp dòng cùng dịch vụ, cùng đơn giá, cùng thuế suất (BR-M09-098)
    RoomNightsGrouped             bit             NOT NULL CONSTRAINT DF_EInvoice_RoomNightsGrouped DEFAULT (0), -- true khi nháp gom các đêm liền nhau của một phòng cùng đơn giá và thuế suất thành một dòng tiền phòng (quyết định EInvoice #37)
    LinesAdjusted                 bit             NOT NULL CONSTRAINT DF_EInvoice_LinesAdjusted DEFAULT (0), -- true khi người dùng điều chỉnh dòng bằng tay; tổng phải bằng tổng giao dịch nguồn, khoá gom / gộp / đổi bill (quyết định EInvoice #39)
    TotalAmountBeforeTax          decimal(15,2)   NOT NULL, -- tổng tiền trước thuế; tính ra, đồng nguyên (BR-M09-007, BR-M09-024)
    TotalTaxAmount                decimal(15,2)   NOT NULL, -- tổng tiền thuế; tính ra, đồng nguyên
    TotalAmount                   decimal(15,2)   NOT NULL, -- tổng tiền = TotalAmountBeforeTax + TotalTaxAmount; hoá đơn thường và thay thế PHẢI > 0, hoá đơn điều chỉnh có thể âm hoặc 0; |TotalAmount| không vượt 9,999,999,999,999 (BR-M09-022, BR-M09-093)
    AmountInWords                 nvarchar(500)   NOT NULL, -- số tiền bằng chữ tiếng Việt; snapshot, ghi cứng, không tính lại khi đọc (BR-M09-093)
    RelatedInvoiceId              int             NULL,     -- hoá đơn gốc (EInvoice) cùng HotelId; chỉ có ở hoá đơn điều chỉnh và thay thế; bất biến (BR-M09-067, INV-16); không khoá ngoại
    RelationType                  tinyint         NULL,     -- EInvoiceRelationType: 0 Adjustment (điều chỉnh), 1 Replacement (thay thế); chỉ có giá trị khi RelatedInvoiceId có giá trị (BR-M09-067)
    RelationReason                nvarchar(500)   NULL,     -- lý do điều chỉnh hoặc thay thế, từ 5 đến 500 ký tự; bắt buộc khi RelatedInvoiceId có giá trị (BR-M09-002, BR-M09-067)
    RelationAgreementRef          nvarchar(100)   NULL,     -- số văn bản thoả thuận hoặc thông báo sai sót với người mua; NÊN nhập khi huỷ, thay thế, điều chỉnh hoá đơn đã gửi; với huỷ hoá đơn Issued lưu ở hoá đơn bị huỷ (BR-M09-103)
    RelationAgreementDate         date            NULL,     -- ngày của văn bản trên; không sau ngày hệ thống (máy chủ kiểm, BR-M09-103)
    SignedAt                      datetime2       NULL,     -- thời điểm đồng hồ thực lúc ký (giờ Việt Nam UTC+7); bất biến; trống ở Draft (BR-M09-008, BR-M09-043)
    SignedBy                      int             NULL,     -- người ký, mã người dùng của core (BR-M09-043)
    InvoiceNumber                 nvarchar(20)    NULL,     -- số hoá đơn: chỉ nhận từ nhà cung cấp, KHÔNG tự sinh; trống đến khi Issued (BR-M09-017, BR-M09-048)
    LookupCode                    nvarchar(50)    NULL,     -- mã tra cứu công khai của người mua (BR-M09-048)
    TaxAuthorityCode              nvarchar(50)    NULL,     -- mã của cơ quan thuế; bắt buộc khi HasTaxAuthorityCode true và bộ chuyển đổi khai Trả mã, lúc Issued (BR-M09-048, BR-M09-112)
    ProviderInvoiceId             nvarchar(100)   NULL,     -- mã chính bên nhà cung cấp theo khai của bộ chuyển đổi; dùng cho Huỷ, Điều chỉnh, Thay thế, Tra cứu; các mã khác ở EInvoiceProviderRef (BR-M09-115)
    IssueRequestId                nvarchar(50)    NULL,     -- GUID 32 ký tự chữ hoa (0-9, A-F) không dấu gạch; sinh ở lần phát hành đầu, dùng lại mọi lần thử; duy nhất theo HotelId (BR-M09-046, BR-M09-122); khác RequestId của DC-08
    IssueAttemptCount             int             NOT NULL CONSTRAINT DF_EInvoice_IssueAttemptCount DEFAULT (0), -- số lần bấm Phát hành hoặc Thử lại; từ 0, không vượt EInvoiceSetting.MaxIssueAttempts (máy chủ kiểm, BR-M09-049, BR-M09-051)
    IssueStartedAt                datetime2       NULL,     -- thời điểm bắt đầu lần gọi đang chạy; trống khi không có lần nào chạy (BR-M09-047)
    IssueUnknownResult            bit             NOT NULL CONSTRAINT DF_EInvoice_IssueUnknownResult DEFAULT (0), -- true khi lần gọi gần nhất không rõ kết quả (BR-M09-050, BR-M09-051)
    IssuedAt                      datetime2       NULL,     -- giờ phát hành do nhà cung cấp trả, chính xác tới giây, giờ Việt Nam UTC+7 (BR-M09-048, BR-M09-115)
    IssuedBy                      int             NULL,     -- người bấm Phát hành hoặc Đối soát dẫn tới Issued (BR-M09-048)
    CancelledAt                   datetime2       NULL,     -- thời điểm huỷ, giờ Việt Nam UTC+7 (BR-M09-053, BR-M09-059)
    CancelledBy                   int             NULL,     -- người huỷ, mã người dùng của core
    CancelReason                  nvarchar(500)   NULL,     -- lý do huỷ, từ 5 đến 500 ký tự; bắt buộc khi Cancelled; huỷ Signed không đối soát được thì ghi thêm việc xác nhận thủ công — máy chủ cắt cho vừa 500 (BR-M09-002, BR-M09-053)
    CreatedDate                   datetime2       NOT NULL, -- giờ Việt Nam UTC+7
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- chỉ điền khi sửa nháp hoặc đổi cột vòng đời (BR-M09-004)
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_EInvoice PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoice_InvoiceType CHECK (InvoiceType IN (0, 1)),
    CONSTRAINT CK_EInvoice_BuyerKind CHECK (BuyerKind IS NULL OR BuyerKind IN (0, 1, 2)), -- quyết định EInvoice #38
    CONSTRAINT CK_EInvoice_Status CHECK (Status IN (0, 1, 2, 3, 4, 5)),
    CONSTRAINT CK_EInvoice_ProviderEnvironment CHECK (ProviderEnvironment IS NULL OR ProviderEnvironment IN (0, 1)),
    CONSTRAINT CK_EInvoice_PaymentMethod CHECK (PaymentMethod IN (0, 1)),
    CONSTRAINT CK_EInvoice_BuyerName CHECK (LEN(BuyerName) > 0 AND BuyerName = LTRIM(RTRIM(BuyerName))),
    CONSTRAINT CK_EInvoice_BuyerSource CHECK ((BuyerSourceType = 0 AND BuyerSourceId IS NULL) OR (BuyerSourceType IN (1, 2) AND BuyerSourceId IS NOT NULL)), -- BR-M09-110: nhập tay thì trống mã nguồn
    CONSTRAINT CK_EInvoice_BuyerPartner CHECK (BuyerSourceType <> 1 OR (LEN(ISNULL(LTRIM(RTRIM(BuyerTaxCode)), N'')) > 0 AND LEN(ISNULL(LTRIM(RTRIM(BuyerAddress)), N'')) > 0)), -- BR-M09-143 (D88): người mua là đối tác phải có mã số thuế và địa chỉ
    CONSTRAINT CK_EInvoice_BuyerTaxCodeAddress CHECK (LEN(ISNULL(LTRIM(RTRIM(BuyerTaxCode)), N'')) = 0 OR LEN(ISNULL(LTRIM(RTRIM(BuyerAddress)), N'')) > 0), -- BR-M09-146 (D89): có mã số thuế thì có địa chỉ, mọi nguồn người mua
    CONSTRAINT CK_EInvoice_BuyerIdType CHECK (BuyerIdType IS NULL OR (BuyerIdType IN (1, 2) AND (BuyerIdType = 2 OR BuyerIdCard IS NULL OR LEN(BuyerIdCard) <= 12))), -- BR-M09-129: loại 1 thì số giấy tờ tối đa 12 ký tự
    CONSTRAINT CK_EInvoice_BuyerBudgetUnitCode CHECK (BuyerBudgetUnitCode IS NULL OR (LEN(BuyerBudgetUnitCode) > 0 AND BuyerBudgetUnitCode COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^0-9A-Za-z]%')), -- BR-M09-129: chỉ chữ và số
    CONSTRAINT CK_EInvoice_WholeVnd CHECK (TotalAmountBeforeTax = FLOOR(TotalAmountBeforeTax) AND TotalTaxAmount = FLOOR(TotalTaxAmount) AND TotalAmount = FLOOR(TotalAmount)), -- BR-M09-007: đồng nguyên
    CONSTRAINT CK_EInvoice_TotalAmount CHECK (TotalAmount = TotalAmountBeforeTax + TotalTaxAmount),
    CONSTRAINT CK_EInvoice_TotalAmountRange CHECK (TotalAmount BETWEEN -9999999999999 AND 9999999999999), -- BR-M09-093: tối đa 13 chữ số phần nguyên
    CONSTRAINT CK_EInvoice_TotalAmountPositive CHECK ((RelationType IS NOT NULL AND RelationType = 0) OR TotalAmount > 0), -- BR-M09-022: chỉ hoá đơn điều chỉnh được âm hoặc 0
    CONSTRAINT CK_EInvoice_Relation CHECK ((RelatedInvoiceId IS NULL AND RelationType IS NULL) OR (RelatedInvoiceId IS NOT NULL AND RelationType IN (0, 1))), -- BR-M09-067
    CONSTRAINT CK_EInvoice_RelationReason CHECK (RelatedInvoiceId IS NULL OR LEN(ISNULL(LTRIM(RTRIM(RelationReason)), N'')) >= 5), -- BR-M09-067: bắt buộc, từ 5 ký tự (tối đa 500 do độ dài cột)
    CONSTRAINT CK_EInvoice_LegalInvoiceDate CHECK (LegalInvoiceDate IS NULL OR LegalInvoiceDate = CAST(SignedAt AS date)), -- BR-M09-008, BR-M09-043: phần ngày của SignedAt
    CONSTRAINT CK_EInvoice_Draft CHECK (Status <> 0 OR (TemplateNo IS NULL AND SeriesSymbol IS NULL AND ProviderCode IS NULL AND ProviderConfigId IS NULL AND ProviderEnvironment IS NULL AND SellerName IS NULL AND SellerTaxCode IS NULL AND SellerAddress IS NULL AND SignedAt IS NULL AND SignedBy IS NULL AND LegalInvoiceDate IS NULL AND InvoiceNumber IS NULL AND IssueRequestId IS NULL AND IssueAttemptCount = 0 AND IssueStartedAt IS NULL AND IssueUnknownResult = 0 AND IssuedAt IS NULL AND CancelledAt IS NULL)), -- nháp chưa có cột vòng đời (BR-M09-029, BR-M09-043)
    CONSTRAINT CK_EInvoice_Signed CHECK (Status = 0 OR (TemplateNo IS NOT NULL AND SeriesSymbol IS NOT NULL AND ProviderCode IS NOT NULL AND ProviderConfigId IS NOT NULL AND SellerName IS NOT NULL AND SellerTaxCode IS NOT NULL AND SignedAt IS NOT NULL AND SignedBy IS NOT NULL AND LegalInvoiceDate IS NOT NULL)), -- bắt buộc từ khi Signed (BR-M09-043)
    CONSTRAINT CK_EInvoice_Issued CHECK ((Status IN (2, 4, 5) AND InvoiceNumber IS NOT NULL AND IssuedAt IS NOT NULL) OR (Status = 1 AND InvoiceNumber IS NULL AND IssuedAt IS NULL) OR Status IN (0, 3)), -- Issued, Adjusted, Replaced có số hoá đơn và giờ phát hành; Signed chưa có (BR-M09-048); Cancelled có hoặc không tuỳ huỷ từ Issued hay Signed
    CONSTRAINT CK_EInvoice_Cancelled CHECK (Status <> 3 OR (CancelledAt IS NOT NULL AND CancelledBy IS NOT NULL AND CancelReason IS NOT NULL)), -- BR-M09-053, BR-M09-059
    CONSTRAINT CK_EInvoice_CancelReason CHECK (CancelReason IS NULL OR LEN(LTRIM(RTRIM(CancelReason))) >= 5), -- BR-M09-002: từ 5 ký tự (tối đa 500 do độ dài cột)
    CONSTRAINT CK_EInvoice_IssueRequestId CHECK (IssueRequestId IS NULL OR (LEN(IssueRequestId) = 32 AND IssueRequestId COLLATE Latin1_General_100_BIN2 NOT LIKE N'%[^0-9A-F]%')), -- BR-M09-046: GUID 32 ký tự chữ hoa không dấu gạch
    CONSTRAINT CK_EInvoice_IssueAttemptCount CHECK (IssueAttemptCount >= 0)
);
-- SM-02 và BR-M09-048: số hoá đơn duy nhất trong (khách sạn, mẫu số, ký hiệu) khi có giá trị. LỌC InvoiceNumber IS NOT NULL vì SRS đòi rõ điều kiện (ngoại lệ có chủ đích của quy ước "không lọc" ở A-60); nháp và Signed chưa số có thể nhiều dòng.
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoice_HotelId_TemplateNo_SeriesSymbol_InvoiceNumber ON dbo.EInvoice (HotelId, TemplateNo, SeriesSymbol, InvoiceNumber) WHERE InvoiceNumber IS NOT NULL;
-- BR-M09-046: IssueRequestId duy nhất theo khách sạn khi có giá trị. LỌC IS NOT NULL vì SRS đòi rõ.
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoice_HotelId_IssueRequestId ON dbo.EInvoice (HotelId, IssueRequestId) WHERE IssueRequestId IS NOT NULL;
-- 05_du-lieu.md: mỗi hoá đơn gốc tối đa MỘT hoá đơn quan hệ đang mở (Draft hoặc Signed) theo RelatedInvoiceId. LỌC vì SRS đòi rõ. ◐ Viết Status <= 1 (Draft 0, Signed 1) thay cho IN (0, 1); EInvoiceStatus chỉ thêm giá trị ở cuối (CR-02) nên điều kiện giữ đúng.
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoice_RelatedInvoiceId_Open ON dbo.EInvoice (RelatedInvoiceId) WHERE RelatedInvoiceId IS NOT NULL AND Status <= 1;
CREATE NONCLUSTERED INDEX IX_EInvoice_HotelId_CreatedDate ON dbo.EInvoice (HotelId, CreatedDate); -- danh sách hoá đơn sắp theo ngày tạo giảm dần, phân trang (BR-M09-084) ◐
CREATE NONCLUSTERED INDEX IX_EInvoice_HotelId_InvoiceDate ON dbo.EInvoice (HotelId, InvoiceDate); -- bộ lọc khoảng InvoiceDate, VW-12 theo ngày kinh doanh (BR-M09-084) ◐
CREATE NONCLUSTERED INDEX IX_EInvoice_HotelId_Status_SignedAt ON dbo.EInvoice (HotelId, Status, SignedAt); -- bộ lọc Trạng thái; NA-30 (a) ký trong ngày kinh doanh và (b) Signed quá 24 giờ chưa phát hành (BR-M09-106) ◐
CREATE NONCLUSTERED INDEX IX_EInvoice_HotelId_LegalInvoiceDate ON dbo.EInvoice (HotelId, LegalInvoiceDate); -- bộ lọc Hết thời hạn lưu: LegalInvoiceDate cộng RetentionYears (BR-M09-091) ◐
CREATE NONCLUSTERED INDEX IX_EInvoice_HotelId_InvoiceNumber ON dbo.EInvoice (HotelId, InvoiceNumber); -- bộ lọc theo InvoiceNumber không kèm mẫu số, ký hiệu (BR-M09-084) ◐
CREATE NONCLUSTERED INDEX IX_EInvoice_HotelId_BuyerSourceType_BuyerSourceId ON dbo.EInvoice (HotelId, BuyerSourceType, BuyerSourceId); -- GATE-11, EV-24, EV-30 tìm nháp và hoá đơn theo cặp (HotelId, mã khách) (BR-M09-001, BR-M09-037, BR-M09-038) ◐
CREATE NONCLUSTERED INDEX IX_EInvoice_RelatedInvoiceId ON dbo.EInvoice (RelatedInvoiceId); -- chuỗi quan hệ: mọi hoá đơn điều chỉnh, thay thế của một hoá đơn gốc, kể cả đã đóng (BR-M09-068); khác chỉ mục duy nhất lọc ở trên chỉ phủ hoá đơn đang mở ◐
CREATE NONCLUSTERED INDEX IX_EInvoice_ProviderConfigId ON dbo.EInvoice (ProviderConfigId); -- đếm hoá đơn dùng một cấu hình khi sửa hoặc xoá khoá (BR-M09-072, BR-M09-152) ◐

-- EInvoiceItem — Dòng hoá đơn: mỗi giao dịch Revenue của bill là một dòng, hoặc một dòng gộp nhiều giao dịch (MOD-09, F01 lập nháp; chép nguyên cho hoá đơn điều chỉnh, thay thế ở F03).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu); BR-M09-004, BR-M09-007, BR-M09-021, BR-M09-098, BR-M09-108, BR-M09-128; hợp đồng 03 INV-23. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể AUD2 (05_du-lieu.md "Bảng log: chỉ ghi CreatedDate, CreatedUser"): KHÔNG có UpdatedDate, UpdatedUser, Status. Dòng của nháp sửa và xoá được (Mô tả, Mã hàng, Đơn vị tính; bỏ bill); từ Signed bất biến (BR-M09-004). Duy nhất (EInvoiceId, [LineNo]). Enum: TaxRateType = ETaxRateType (enums.md).
-- Tên cột LineNo trùng từ khoá T-SQL LINENO nên viết [LineNo] (mọi chỗ gọi cột này phải đặt trong ngoặc vuông). Tiền VND decimal(15,2) đồng nguyên (DC-11, BR-M09-007); UnitPrice chỉ để hiển thị nên không ràng buộc đồng nguyên.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceItem_LineNo, _Description, _Unit, _TaxRateType, _WholeVnd, _IsDiscountLine; chỉ mục thường IX_EInvoiceItem_TransactionId.
CREATE TABLE dbo.EInvoiceItem (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của hoá đơn, bất biến (BR-M09-001)
    EInvoiceId                    int             NOT NULL, -- hoá đơn cha (EInvoice); không khoá ngoại; xoá cứng cùng nháp (BR-M09-033)
    [LineNo]                      int             NOT NULL, -- số dòng từ 1, theo thứ tự (ReservationId, Folio với sổ quỹ chung trước, Page, DateSystem, mã giao dịch); dòng gộp theo giao dịch nguồn đầu tiên (BR-M09-021, BR-M09-098)
    Description                   nvarchar(500)   NOT NULL, -- mô tả dòng, tối đa 500 ký tự; sửa được ở nháp (BR-M09-021, BR-M09-098)
    ItemCode                      nvarchar(50)    NULL,     -- mã hàng chụp lúc lập nháp từ Service.Code (VW-07) của dịch vụ nguồn; sửa được ở nháp; bắt buộc khi bộ chuyển đổi cần mã hàng (BR-M09-120, BR-M09-128); nội bộ
    Unit                          nvarchar(50)    NOT NULL, -- đơn vị tính; mặc định tên đơn vị của dịch vụ (VW-10), không đọc được thì "Lần"; sửa được ở nháp (BR-M09-021)
    Quantity                      decimal(10,3)   NOT NULL, -- Quantity của giao dịch; dòng gộp là tổng Quantity của các giao dịch nguồn; không sửa (BR-M09-021, BR-M09-098)
    UnitPrice                     decimal(15,2)   NOT NULL, -- AmountBeforeTax chia Quantity làm tròn 2 chữ số, chỉ để hiển thị; không sửa (BR-M09-021)
    AmountBeforeTax               decimal(15,2)   NOT NULL, -- Total của giao dịch chia (1 + TaxRate/100), làm tròn nửa lên theo giá trị tuyệt đối rồi giữ dấu; dòng gộp là tổng các giao dịch nguồn (BR-M09-007, BR-M09-098)
    TaxRateType                   tinyint         NOT NULL, -- ETaxRateType: 0 Percent0, 1 Percent5, 2 Percent8, 3 Percent10, 4 KCT_KhongChiuThue, 5 KKKNT_KhongKeKhai; tra từ EInvoiceTaxRateMap, ghi cứng lúc ký (BR-M09-023)
    TaxAmount                     decimal(15,2)   NOT NULL, -- Total trừ AmountBeforeTax của giao dịch; dòng gộp là tổng các giao dịch nguồn (BR-M09-007, BR-M09-098)
    TransactionId                 int             NULL,     -- giao dịch nguồn (Transaction, MOD-08) của dòng không gộp, để truy vết đối soát; trống ở dòng gộp (nguồn ở EInvoiceItemSource); không khoá ngoại (BR-M09-021, BR-M09-098)
    TransactionItemId             int             NULL,     -- dòng sản phẩm của giao dịch (TransactionItem, MOD-08); LUÔN trống ở giai đoạn 1 vì mỗi giao dịch một dòng (BR-M09-021)
    IsDiscountLine                bit             NOT NULL CONSTRAINT DF_EInvoiceItem_IsDiscountLine DEFAULT (0), -- true khi dòng lấy từ giao dịch có IsDiscountTrans (giảm giá toàn đơn); false ở dòng gộp và mọi dòng khác; để bộ chuyển đổi gửi dòng chiết khấu chuyên dụng (BR-M09-108)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm ghi, giờ Việt Nam UTC+7 (BR-M09-002)
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    CONSTRAINT PK_EInvoiceItem PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceItem_LineNo CHECK ([LineNo] >= 1),
    CONSTRAINT CK_EInvoiceItem_Description CHECK (LEN(Description) > 0), -- không rỗng; KHÔNG ép đã bỏ khoảng trắng cuối vì mô tả bị cắt ở 500 ký tự có thể kết thúc bằng khoảng trắng (BR-M09-021)
    CONSTRAINT CK_EInvoiceItem_Unit CHECK (LEN(Unit) > 0),
    CONSTRAINT CK_EInvoiceItem_TaxRateType CHECK (TaxRateType IN (0, 1, 2, 3, 4, 5)),
    CONSTRAINT CK_EInvoiceItem_WholeVnd CHECK (AmountBeforeTax = FLOOR(AmountBeforeTax) AND TaxAmount = FLOOR(TaxAmount)), -- BR-M09-007: đồng nguyên
    CONSTRAINT CK_EInvoiceItem_IsDiscountLine CHECK (IsDiscountLine = 0 OR TransactionId IS NOT NULL) -- BR-M09-108: dòng gộp (TransactionId trống) không là dòng chiết khấu
);
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceItem_EInvoiceId_LineNo ON dbo.EInvoiceItem (EInvoiceId, [LineNo]); -- mỗi hoá đơn một số dòng một lần (05_du-lieu.md)
CREATE NONCLUSTERED INDEX IX_EInvoiceItem_TransactionId ON dbo.EInvoiceItem (TransactionId); -- truy vết giao dịch nguồn: kiểm lệch nguồn NA-30 (a), tìm hoá đơn chứa giao dịch (BR-M09-106, M09-F06-VIEW_LOCKS) ◐

-- EInvoiceItemSource — Nguồn của dòng hoá đơn gộp: mỗi giao dịch Revenue nguồn của một dòng gộp là một dòng (MOD-09, F01; bảng kê của dòng gộp và kiểm lệch nguồn NA-30).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu); BR-M09-004, BR-M09-007, BR-M09-098; hợp đồng 03 mục 2.3 (bảng mới), INV-23, NA-30. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể AUD2 (05_du-lieu.md): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. Chỉ có dòng cho dòng hoá đơn GỘP (LinesMerged); xoá cùng nháp, bất biến từ Signed. Duy nhất (EInvoiceItemId, TransactionId). Tiền VND decimal(15,2) đồng nguyên (DC-11).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceItemSource_WholeVnd; chỉ mục thường IX_EInvoiceItemSource_EInvoiceId, IX_EInvoiceItemSource_TransactionId.
CREATE TABLE dbo.EInvoiceItemSource (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của hoá đơn, bất biến (BR-M09-001)
    EInvoiceId                    int             NOT NULL, -- hoá đơn cha (EInvoice); không khoá ngoại
    EInvoiceItemId                int             NOT NULL, -- dòng hoá đơn gộp (EInvoiceItem); không khoá ngoại; chỉ có cho dòng gộp (BR-M09-098)
    TransactionId                 int             NOT NULL, -- giao dịch Revenue nguồn (Transaction, MOD-08) cùng HotelId; không khoá ngoại
    Quantity                      decimal(10,3)   NOT NULL, -- Quantity của giao dịch nguồn
    AmountBeforeTax               decimal(15,2)   NOT NULL, -- Total của giao dịch nguồn chia (1 + TaxRate/100), làm tròn nửa lên theo giá trị tuyệt đối rồi giữ dấu (BR-M09-007)
    TaxAmount                     decimal(15,2)   NOT NULL, -- Total trừ AmountBeforeTax của giao dịch nguồn
    CreatedDate                   datetime2       NOT NULL, -- thời điểm ghi, giờ Việt Nam UTC+7 (BR-M09-002)
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    CONSTRAINT PK_EInvoiceItemSource PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceItemSource_WholeVnd CHECK (AmountBeforeTax = FLOOR(AmountBeforeTax) AND TaxAmount = FLOOR(TaxAmount)) -- BR-M09-007: đồng nguyên
);
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceItemSource_EInvoiceItemId_TransactionId ON dbo.EInvoiceItemSource (EInvoiceItemId, TransactionId); -- một giao dịch chỉ vào một dòng gộp một lần (05_du-lieu.md)
CREATE NONCLUSTERED INDEX IX_EInvoiceItemSource_EInvoiceId ON dbo.EInvoiceItemSource (EInvoiceId); -- nạp mọi nguồn của một hoá đơn: bảng kê dòng gộp, kiểm lệch nguồn NA-30 (a) (BR-M09-098, BR-M09-106) ◐
CREATE NONCLUSTERED INDEX IX_EInvoiceItemSource_TransactionId ON dbo.EInvoiceItemSource (TransactionId); -- tìm hoá đơn chứa một giao dịch ở dòng gộp (M09-F06-VIEW_LOCKS) ◐

-- EInvoiceReservation — Bill của hoá đơn, kiêm KHOÁ BILL chống xuất trùng: mỗi dòng là một bill (đơn, Folio, trang) nằm trong một hoá đơn (MOD-09, F01 chọn bill; F02 khoá khi ký; F03 chuyển khoá khi thay thế).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F01, F02_*.md (bảng Trường dữ liệu); BR-M09-004, BR-M09-005, BR-M09-043, BR-M09-065; hợp đồng 03 INV-13, DC-15, mục 2.3 (FolioReservationRoomId, Page). Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể theo SRS: KHÔNG có bốn cột kiểm toán và KHÔNG có Status ("Audit: không (có LockedAt)"). IsLocked true khi hoá đơn Signed, Issued hoặc Adjusted; chỉ IsLocked và LockedAt đổi sau Signed (BR-M09-004, BR-M09-005). FolioReservationRoomId trống = sổ quỹ chung; trống tính là MỘT giá trị trong mọi ràng buộc duy nhất vì chỉ mục duy nhất của SQL Server coi hai NULL là bằng nhau (INV-13).
-- Duy nhất: (EInvoiceId, ReservationId, FolioReservationRoomId, Page) và — chỉ mục LỌC vì SRS đòi rõ điều kiện IsLocked true — (ReservationId, FolioReservationRoomId, Page) (INV-13, ngoại lệ có chủ đích của quy ước "không lọc" ở A-60).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceReservation_Page, CK_EInvoiceReservation_LockedAt; chỉ mục thường IX_EInvoiceReservation_ReservationId_FolioReservationRoomId_Page.
CREATE TABLE dbo.EInvoiceReservation (
    Id                            int             IDENTITY(1,1) NOT NULL, -- khoá chính thay thế vì FolioReservationRoomId trống được
    EInvoiceId                    int             NOT NULL, -- hoá đơn chứa bill (EInvoice); không khoá ngoại; xoá cứng cùng nháp (BR-M09-033)
    ReservationId                 int             NOT NULL, -- đơn đặt phòng (MOD-06) cùng HotelId với hoá đơn, đơn hoàn tất (DC-16); không khoá ngoại; số đơn của hoá đơn là số ReservationId khác nhau
    FolioReservationRoomId        int             NULL,     -- phòng-đơn chịu ghi nợ (Folio) của cùng đơn; TRỐNG = sổ quỹ chung (BR-M09-005)
    Page                          int             NOT NULL, -- trang (bill) từ 1 đến 99 (CF-08); trang 100 là giao dịch đã huỷ, không chọn được (BR-M09-018)
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của hoá đơn và của đơn, bất biến (BR-M09-001)
    IsLocked                      bit             NOT NULL CONSTRAINT DF_EInvoiceReservation_IsLocked DEFAULT (0), -- true khi hoá đơn Signed, Issued hoặc Adjusted; false khi Draft, Cancelled hoặc Replaced; đặt true khi ký, false khi huỷ hoặc thay thế (BR-M09-005, BR-M09-043, BR-M09-065)
    LockedAt                      datetime2       NULL,     -- thời điểm gần nhất IsLocked đổi sang true, giờ Việt Nam UTC+7; trống khi chưa từng khoá (BR-M09-005)
    CONSTRAINT PK_EInvoiceReservation PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceReservation_Page CHECK (Page BETWEEN 1 AND 99),
    CONSTRAINT CK_EInvoiceReservation_LockedAt CHECK (IsLocked = 0 OR LockedAt IS NOT NULL) -- đang khoá thì đã có thời điểm khoá (BR-M09-005)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceReservation_EInvoiceId_ReservationId_FolioReservationRoomId_Page ON dbo.EInvoiceReservation (EInvoiceId, ReservationId, FolioReservationRoomId, Page); -- mỗi bill tối đa một dòng trong một hoá đơn (05_du-lieu.md)
-- INV-13, BR-M09-005: mỗi bill nằm trong tối đa MỘT hoá đơn còn hiệu lực. LỌC IsLocked = 1; vi phạm duy nhất lúc đặt IsLocked true thì dừng, không ký.
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceReservation_ReservationId_FolioReservationRoomId_Page_Locked ON dbo.EInvoiceReservation (ReservationId, FolioReservationRoomId, Page) WHERE IsLocked = 1;
CREATE NONCLUSTERED INDEX IX_EInvoiceReservation_ReservationId_FolioReservationRoomId_Page ON dbo.EInvoiceReservation (ReservationId, FolioReservationRoomId, Page) INCLUDE (EInvoiceId, IsLocked); -- màn Bill chưa lập hoá đơn, Bill đã lập hoá đơn, kiểm bill của đơn đã nằm trong hoá đơn nào, kể cả nháp và đã đóng (BR-M09-095, M09-F06-VIEW_LOCKS) ◐

-- EInvoiceTaxSummary — Tổng hợp thuế của hoá đơn theo từng loại thuế suất: mỗi loại một dòng (MOD-09, F01 lập nháp; ghi cứng lại lần cuối lúc ký ở F02).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu); BR-M09-004, BR-M09-007, BR-M09-024, BR-M09-043; hợp đồng 03 INV-23. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể theo SRS: bảng dẫn xuất 1-1 với hoá đơn cha, KHÔNG audit và KHÔNG có Status ("Audit: không", quy ước từ điển dữ liệu); ghi cứng, không tính lúc đọc (BR-M09-024). Xoá cùng nháp, bất biến từ Signed. Duy nhất (EInvoiceId, TaxRateType). Enum: TaxRateType = ETaxRateType (enums.md). Tiền VND decimal(15,2) đồng nguyên (DC-11).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceTaxSummary_TaxRateType, CK_EInvoiceTaxSummary_WholeVnd.
CREATE TABLE dbo.EInvoiceTaxSummary (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của hoá đơn, bất biến (BR-M09-001)
    EInvoiceId                    int             NOT NULL, -- hoá đơn cha (EInvoice); không khoá ngoại
    TaxRateType                   tinyint         NOT NULL, -- ETaxRateType: 0 Percent0, 1 Percent5, 2 Percent8, 3 Percent10, 4 KCT_KhongChiuThue, 5 KKKNT_KhongKeKhai; mỗi giá trị tối đa một dòng cho mỗi hoá đơn (BR-M09-024)
    TotalAmountBeforeTax          decimal(15,2)   NOT NULL, -- tổng AmountBeforeTax các dòng cùng mức (BR-M09-024)
    TotalTaxAmount                decimal(15,2)   NOT NULL, -- tổng TaxAmount các dòng cùng mức (BR-M09-024)
    CONSTRAINT PK_EInvoiceTaxSummary PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceTaxSummary_TaxRateType CHECK (TaxRateType IN (0, 1, 2, 3, 4, 5)),
    CONSTRAINT CK_EInvoiceTaxSummary_WholeVnd CHECK (TotalAmountBeforeTax = FLOOR(TotalAmountBeforeTax) AND TotalTaxAmount = FLOOR(TotalTaxAmount)) -- BR-M09-007: đồng nguyên
);
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceTaxSummary_EInvoiceId_TaxRateType ON dbo.EInvoiceTaxSummary (EInvoiceId, TaxRateType); -- mỗi loại thuế suất tối đa một dòng trong một hoá đơn (05_du-lieu.md)

-- EInvoiceProviderRef — Mã định danh của nhà cung cấp ngoài mã chính EInvoice.ProviderInvoiceId: mỗi dòng một cặp (RefKey, RefValue) do bộ chuyển đổi ghi (MOD-09, F02 ký và phát hành).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu); BR-M09-004, BR-M09-115, BR-M09-123; quyết định D81. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Biến thể AUD2 (05_du-lieu.md): chỉ CreatedDate, CreatedUser; KHÔNG có UpdatedDate, UpdatedUser, Status. CHỈ GHI THÊM, không bao giờ sửa hay xoá (BR-M09-004, BR-M09-115): một cặp ghi một lần; ghi lại cùng giá trị thì bỏ qua, ghi giá trị khác thì từ chối (máy chủ kiểm). Duy nhất (EInvoiceId, RefKey). Không công bố VW-12.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceProviderRef_RefKey, CK_EInvoiceProviderRef_RefValue. RefKey không CHECK miền: danh sách khoá do từng bộ chuyển đổi khai (mục 19 của bảng khả năng, BR-M09-111).
CREATE TABLE dbo.EInvoiceProviderRef (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của hoá đơn, bất biến (BR-M09-001)
    EInvoiceId                    int             NOT NULL, -- hoá đơn đang phát hành (EInvoice) cùng HotelId; không khoá ngoại
    RefKey                        nvarchar(50)    NOT NULL, -- tên mã do bộ chuyển đổi đặt theo khai ở mục 19 của bảng khả năng (BR-M09-115, BR-M09-123)
    RefValue                      nvarchar(500)   NOT NULL, -- mã nhà cung cấp trả; ghi một lần, không sửa, không xoá (BR-M09-115)
    CreatedDate                   datetime2       NOT NULL, -- thời điểm ghi, giờ Việt Nam UTC+7; chỉ ghi thêm
    CreatedUser                   int             NOT NULL, -- người bấm nút dẫn tới lệnh; 0 = Hệ thống (A-59)
    CONSTRAINT PK_EInvoiceProviderRef PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceProviderRef_RefKey CHECK (LEN(RefKey) > 0 AND RefKey = LTRIM(RTRIM(RefKey))),
    CONSTRAINT CK_EInvoiceProviderRef_RefValue CHECK (LEN(RefValue) > 0)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceProviderRef_EInvoiceId_RefKey ON dbo.EInvoiceProviderRef (EInvoiceId, RefKey); -- mỗi khoá một dòng cho một hoá đơn (05_du-lieu.md, BR-M09-115)

-- EInvoiceProviderConfig — Cấu hình nhà cung cấp hoá đơn điện tử của khách sạn: nhà cung cấp, mẫu số, ký hiệu, địa chỉ kết nối, tài khoản, khoảng hiệu lực, nhãn môi trường (MOD-09, F04). Khoá riêng của từng nhà cung cấp ở EInvoiceProviderConfigValue.
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu); BR-M09-012, BR-M09-069 đến BR-M09-074, BR-M09-116, BR-M09-117, BR-M09-150, BR-M09-151; quyết định D81, D90, A-100. Enum: EnvironmentLabel = EInvoiceEnvironment (enums.md). Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Không có chỉ mục duy nhất: SRS chỉ đòi khoảng hiệu lực của dòng IsActive không giao nhau trong một khách sạn (BR-M09-070) — cần đọc các dòng khác nên máy chủ kiểm, KHÔNG đặt ở DB. KHÔNG xoá dòng: đóng bằng EffectiveTo hoặc tắt IsActive (BR-M09-071). Đổi nhà cung cấp là thêm dòng mới (BR-M09-119). Trạng thái là IsActive theo SRS (không có Status). AUD4.
-- ApiSecretEnc: khoá hoặc mật khẩu MÃ HOÁ bằng cột mã hoá của lõi (AES-256-GCM, khoá chủ Crypto__PartnerKeyEncryptionKey), KHÔNG hiện lại ở màn cấu hình (A-100, thay D90 và BR-M09-073, BR-M09-150 ở điểm lưu và hiển thị). ApiUsername, ApiSecretEnc, EnvironmentLabel cho phép NULL ở lớp lưu trữ (CR-01, BR-M09-069, BR-M09-117, BR-M09-151); bắt buộc theo bộ chuyển đổi do máy chủ kiểm. ProviderCode chọn trong danh sách bộ chuyển đổi đã cài (MINVOICE, FAST, VIETTEL) do máy chủ kiểm, KHÔNG CHECK miền (BR-M09-074).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceProviderConfig_ProviderCode, _TemplateNo, _SeriesSymbol, _ApiEndpoint, _EnvironmentLabel, _EffectiveTo; chỉ mục thường IX_EInvoiceProviderConfig_HotelId_IsActive_EffectiveFrom.
CREATE TABLE dbo.EInvoiceProviderConfig (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng khách sạn đã chọn, bất biến sau khi tạo (BR-M09-001)
    ProviderCode                  nvarchar(50)    NOT NULL, -- mã nhà cung cấp chọn trong danh sách bộ chuyển đổi đã cài, không nhập tự do; khoá sau khi có hoá đơn dùng (BR-M09-069, BR-M09-072, BR-M09-074)
    TemplateNo                    nvarchar(20)    NOT NULL, -- mẫu số hoá đơn mặc định; khoá sau khi có hoá đơn dùng (BR-M09-069, BR-M09-072)
    SeriesSymbol                  nvarchar(20)    NOT NULL, -- ký hiệu hoá đơn mặc định; khoá sau khi có hoá đơn dùng (BR-M09-069, BR-M09-072)
    ApiEndpoint                   nvarchar(500)   NOT NULL, -- địa chỉ kết nối tuyệt đối bắt đầu bằng https:// (ngoại lệ http://localhost hoặc http://127.0.0.1 chỉ khi môi trường Thử), vì tên đăng nhập, khoá và token đi qua địa chỉ này (BR-M09-069)
    ApiUsername                   nvarchar(200)   NULL,     -- tên đăng nhập; bắt buộc khi bộ chuyển đổi khai bắt buộc (ba bộ đầu tiên đều bắt buộc, BR-M09-151); trống được ở lớp lưu trữ (CR-01)
    ApiSecretEnc                  varbinary(3072) NULL,     -- khoá hoặc mật khẩu (bản rõ tối đa 1000 ký tự) mã hoá bằng cột mã hoá của lõi, không hiện lại; NULL = chưa đặt (BR-M09-012, BR-M09-151, A-100); trống được ở lớp lưu trữ (CR-01)
    IsActive                      bit             NOT NULL CONSTRAINT DF_EInvoiceProviderConfig_IsActive DEFAULT (1), -- true = áp dụng; hiệu lực tại T là IsActive true, EffectiveFrom không sau T và (EffectiveTo trống hoặc T trước EffectiveTo) (BR-M09-070)
    EffectiveFrom                 datetime2       NOT NULL, -- bắt đầu hiệu lực, giờ Việt Nam UTC+7; mặc định lúc tạo (BR-M09-070)
    EffectiveTo                   datetime2       NULL,     -- kết thúc hiệu lực; trống = đang áp dụng; lớn hơn EffectiveFrom (BR-M09-070)
    EnvironmentLabel              tinyint         NULL,     -- EInvoiceEnvironment: 0 Thu (Thử), 1 That (Thật); bắt buộc chọn ở màn hình, không có DEFAULT; nhãn trống được coi là Thử (BR-M09-117)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- điền từ lần sửa đầu tiên
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_EInvoiceProviderConfig PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceProviderConfig_ProviderCode CHECK (LEN(ProviderCode) > 0 AND ProviderCode = LTRIM(RTRIM(ProviderCode))),
    CONSTRAINT CK_EInvoiceProviderConfig_TemplateNo CHECK (LEN(TemplateNo) > 0 AND TemplateNo = LTRIM(RTRIM(TemplateNo))),
    CONSTRAINT CK_EInvoiceProviderConfig_SeriesSymbol CHECK (LEN(SeriesSymbol) > 0 AND SeriesSymbol = LTRIM(RTRIM(SeriesSymbol))),
    CONSTRAINT CK_EInvoiceProviderConfig_ApiEndpoint CHECK (ApiEndpoint LIKE N'https://_%' OR ((EnvironmentLabel IS NULL OR EnvironmentLabel = 0) AND (ApiEndpoint LIKE N'http://localhost%' OR ApiEndpoint LIKE N'http://127.0.0.1%'))), -- BR-M09-069: https bắt buộc, ngoại lệ máy cục bộ chỉ khi Thử (nhãn trống tính là Thử, BR-M09-117)
    CONSTRAINT CK_EInvoiceProviderConfig_EnvironmentLabel CHECK (EnvironmentLabel IS NULL OR EnvironmentLabel IN (0, 1)),
    CONSTRAINT CK_EInvoiceProviderConfig_EffectiveTo CHECK (EffectiveTo IS NULL OR EffectiveTo > EffectiveFrom) -- BR-M09-070
);
CREATE NONCLUSTERED INDEX IX_EInvoiceProviderConfig_HotelId_IsActive_EffectiveFrom ON dbo.EInvoiceProviderConfig (HotelId, IsActive, EffectiveFrom); -- tìm cấu hình hiệu lực tại thời điểm T của khách sạn lúc ký, kiểm khoảng hiệu lực giao nhau, danh sách cấu hình (BR-M09-014, BR-M09-070) ◐

-- EInvoiceProviderConfigValue — Giá trị các khoá RIÊNG của nhà cung cấp trong một cấu hình: mỗi khoá một dòng (MOD-09, F04).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu); BR-M09-012, BR-M09-072, BR-M09-073, BR-M09-116, BR-M09-150, BR-M09-152; quyết định D81, D90, A-100. Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Duy nhất (ProviderConfigId, KeyName). AUD4, KHÔNG có Status. ValueEnc MÃ HOÁ bằng cột mã hoá của lõi (AES-256-GCM), KHÔNG hiện lại ở màn cấu hình, áp cho MỌI khoá riêng (A-100, thay D90 và BR-M09-150 ở điểm lưu và hiển thị). Danh sách KeyName hợp lệ do bộ chuyển đổi của cấu hình khai (BR-M09-111 mục 14) nên máy chủ kiểm, KHÔNG CHECK miền; khoá bắt buộc mà thiếu thì không lưu (máy chủ kiểm, BR-M09-116).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceProviderConfigValue_KeyName.
CREATE TABLE dbo.EInvoiceProviderConfigValue (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng HotelId của cấu hình, bất biến sau khi tạo (BR-M09-001)
    ProviderConfigId              int             NOT NULL, -- cấu hình cha (EInvoiceProviderConfig) cùng HotelId; không khoá ngoại (BR-M09-116)
    KeyName                       nvarchar(50)    NOT NULL, -- tên khoá riêng, thuộc danh sách khoá của bộ chuyển đổi của cấu hình (BR-M09-116)
    ValueEnc                      varbinary(6144) NULL,     -- giá trị khoá (bản rõ tối đa 2000 ký tự) mã hoá bằng cột mã hoá của lõi; NULL = chưa đặt hoặc đã xoá, riêng khoá bắt buộc thì máy chủ không cho trống (BR-M09-012, BR-M09-116, A-100)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- điền từ lần sửa đầu tiên
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_EInvoiceProviderConfigValue PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceProviderConfigValue_KeyName CHECK (LEN(KeyName) > 0 AND KeyName = LTRIM(RTRIM(KeyName)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceProviderConfigValue_ProviderConfigId_KeyName ON dbo.EInvoiceProviderConfigValue (ProviderConfigId, KeyName); -- mỗi khoá một dòng trong một cấu hình (05_du-lieu.md, BR-M09-116)

-- EInvoiceSetting — Thiết lập hoá đơn điện tử của khách sạn: trần dòng và trần đơn mỗi hoá đơn (CF-14), số ngày cảnh báo lập chậm (CF-23), số lần phát hành tối đa, thời hạn lưu chứng từ (CF-09), có gửi số giấy tờ người mua lên nhà cung cấp (MOD-09, F04).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu); BR-M09-015, BR-M09-051, BR-M09-075, BR-M09-099, BR-M09-102, BR-M09-129; hợp đồng 03 mục 2.3 (0.4.41, D89). Quy ước chung: A-10, A-59, A-60, A-62, A-64 (decisions.md).
-- Mỗi khách sạn TỐI ĐA MỘT dòng: duy nhất HotelId. Chưa có dòng thì dùng mặc định 100, 20, 3, 5, 10, false (CR-07, BR-M09-075) — KHÔNG tạo dòng tự động; tạo khi lưu thiết lập lần đầu. Đổi trần chỉ áp cho lần lập hoặc sửa nháp sau. AUD4, KHÔNG có Status.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceSetting_MaxLinesPerInvoice, _MaxOrdersPerInvoice, _LateInvoiceWarnDays, _MaxIssueAttempts, _RetentionYears (khoảng lấy từ cột Giới hạn; cận dưới 5 năm của RetentionYears chờ kế toán thuế, OQ-M09-065).
CREATE TABLE dbo.EInvoiceSetting (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); duy nhất trong bảng, bất biến sau khi tạo (BR-M09-001, BR-M09-075)
    MaxLinesPerInvoice            int             NOT NULL CONSTRAINT DF_EInvoiceSetting_MaxLinesPerInvoice DEFAULT (100), -- CF-14: số dòng tối đa mỗi hoá đơn, 1..500; vượt thì tách nhiều nháp (BR-M09-075, BR-M09-099)
    MaxOrdersPerInvoice           int             NOT NULL CONSTRAINT DF_EInvoiceSetting_MaxOrdersPerInvoice DEFAULT (20), -- CF-14: số đơn tối đa mỗi hoá đơn, 1..100 (BR-M09-075, BR-M09-099)
    LateInvoiceWarnDays           int             NULL CONSTRAINT DF_EInvoiceSetting_LateInvoiceWarnDays DEFAULT (3), -- CF-23: số ngày cảnh báo lập hoá đơn chậm, 1..365; TRỐNG = không cảnh báo (BR-M09-075, BR-M09-102)
    MaxIssueAttempts              int             NOT NULL CONSTRAINT DF_EInvoiceSetting_MaxIssueAttempts DEFAULT (5), -- số lần phát hành tối đa của một hoá đơn, 1..10 (BR-M09-051, BR-M09-075)
    RetentionYears                int             NOT NULL CONSTRAINT DF_EInvoiceSetting_RetentionYears DEFAULT (10), -- CF-09: số năm lưu chứng từ tính từ LegalInvoiceDate, 1..50; cận dưới 5 năm chờ kế toán thuế (BR-M09-015, BR-M09-075, OQ-M09-065)
    SendBuyerIdToProvider         bit             NOT NULL CONSTRAINT DF_EInvoiceSetting_SendBuyerIdToProvider DEFAULT (0), -- true thì bộ chuyển đổi khai nhận trường người mua mở rộng mới gửi số giấy tờ người mua lên nhà cung cấp; false thì không gửi (D89, BR-M09-129)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- điền từ lần sửa đầu tiên
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_EInvoiceSetting PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceSetting_MaxLinesPerInvoice CHECK (MaxLinesPerInvoice BETWEEN 1 AND 500),
    CONSTRAINT CK_EInvoiceSetting_MaxOrdersPerInvoice CHECK (MaxOrdersPerInvoice BETWEEN 1 AND 100),
    CONSTRAINT CK_EInvoiceSetting_LateInvoiceWarnDays CHECK (LateInvoiceWarnDays IS NULL OR LateInvoiceWarnDays BETWEEN 1 AND 365),
    CONSTRAINT CK_EInvoiceSetting_MaxIssueAttempts CHECK (MaxIssueAttempts BETWEEN 1 AND 10),
    CONSTRAINT CK_EInvoiceSetting_RetentionYears CHECK (RetentionYears BETWEEN 1 AND 50)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceSetting_HotelId ON dbo.EInvoiceSetting (HotelId); -- mỗi khách sạn tối đa một dòng (05_du-lieu.md, BR-M09-075)

-- EInvoiceTaxRateMap — Ánh xạ mức thuế suất của giao dịch (TaxRate, phần trăm) sang loại thuế suất của hoá đơn (TaxRateType) theo từng khách sạn (MOD-09, F05).
-- Nguồn: doc/modules/MOD-09_hoa-don-dien-tu/05_du-lieu.md và 04_F05_*.md (bảng Trường dữ liệu); BR-M09-023, BR-M09-078 đến BR-M09-083, BR-M09-130; hợp đồng 03 mục 2.3 (bảng mới), DC-04, GAP-17. Enum: TaxRateType = ETaxRateType (enums.md). Quy ước chung: A-10, A-59, A-60, A-64 (decisions.md).
-- Duy nhất (HotelId, TaxRate): mỗi mức thuế ánh xạ một loại duy nhất trong khách sạn (BR-M09-078). KHÔNG ánh xạ ngầm và KHÔNG có dữ liệu khởi tạo: nút Thêm ba mức phổ biến chỉ thêm 5, 8, 10 theo thao tác của người dùng, mức 0 do kế toán tự chọn (BR-M09-080). Xoá ánh xạ là xoá CỨNG sau xác nhận (BR-M09-081), nên không có Status. AUD4. Nội bộ, không công bố VW-12.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt từ luật của SRS (SRS không viết CHECK; chi tiết ở qs-MOD-09): CK_EInvoiceTaxRateMap_TaxRate, _TaxRateType, _Pair (cặp hợp lệ của BR-M09-079 nên bảng chỉ nhận mức 0, 5, 8, 10; OQ-M09-003 còn mở).
CREATE TABLE dbo.EInvoiceTaxRateMap (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bằng khách sạn đã chọn, bất biến sau khi tạo (BR-M09-001)
    TaxRate                       decimal(5,3)    NOT NULL, -- mức thuế suất của giao dịch, phần trăm 0..100, tối đa 3 chữ số thập phân (DC-04, GAP-17); không đổi khi sửa (BR-M09-078)
    TaxRateType                   tinyint         NOT NULL, -- ETaxRateType: 0 Percent0, 1 Percent5, 2 Percent8, 3 Percent10, 4 KCT_KhongChiuThue, 5 KKKNT_KhongKeKhai (BR-M09-078, BR-M09-079)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,     -- điền từ lần sửa đầu tiên
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_EInvoiceTaxRateMap PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceTaxRateMap_TaxRate CHECK (TaxRate BETWEEN 0 AND 100),
    CONSTRAINT CK_EInvoiceTaxRateMap_TaxRateType CHECK (TaxRateType IN (0, 1, 2, 3, 4, 5)),
    CONSTRAINT CK_EInvoiceTaxRateMap_Pair CHECK ((TaxRateType = 0 AND TaxRate = 0) OR (TaxRateType = 1 AND TaxRate = 5) OR (TaxRateType = 2 AND TaxRate = 8) OR (TaxRateType = 3 AND TaxRate = 10) OR (TaxRateType IN (4, 5) AND TaxRate = 0)) -- BR-M09-079: Percent0 chỉ với 0; Percent5 với 5; Percent8 với 8; Percent10 với 10; KCT_KhongChiuThue và KKKNT_KhongKeKhai chỉ với 0
);
CREATE UNIQUE NONCLUSTERED INDEX UX_EInvoiceTaxRateMap_HotelId_TaxRate ON dbo.EInvoiceTaxRateMap (HotelId, TaxRate); -- mỗi mức thuế một ánh xạ trong khách sạn; trùng thì "Mức thuế đã được ánh xạ" (BR-M09-078)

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

-- EInvoiceTaxLookupSource — Nguồn tra cứu mã số thuế người mua (MOD-09, F-09-04; quyết định EInvoice #41): DÙNG CHUNG mọi khách sạn nên KHÔNG có HotelId.
-- HeadersEnc: danh sách header (tên + giá trị) dạng JSON, MÃ HOÁ bằng cột mã hoá của lõi (AES-256-GCM); giá trị không bao giờ trả về client và không ghi nhật ký.
-- Chỉ máy chủ gọi URL; chỉ https, cổng 443 hoặc 8443; máy chủ phải là TÊN MIỀN công khai (không IP viết thẳng, không localhost / tên nội bộ); máy chủ phân giải lại ở mỗi lần nối và nối thẳng vào địa chỉ đã kiểm (chặn nội bộ, IPv6 nhúng IPv4, 168.63.129.16), tắt chuyển hướng, giới hạn thời gian (một nguồn 1-30 giây, cả vòng 20 giây) và kích thước phản hồi.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (SRS không có bảng này): toàn bộ tên cột và ràng buộc.
CREATE TABLE dbo.EInvoiceTaxLookupSource (
    Id                            int             IDENTITY(1,1) NOT NULL,
    SortOrder                     int             NOT NULL, -- thứ tự gọi: số nhỏ gọi trước
    Name                          nvarchar(100)   NOT NULL, -- tên nguồn
    IsActive                      bit             NOT NULL CONSTRAINT DF_EInvoiceTaxLookupSource_IsActive DEFAULT (1),
    Method                        tinyint         NOT NULL CONSTRAINT DF_EInvoiceTaxLookupSource_Method DEFAULT (0), -- ETaxLookupMethod: 0 Get, 1 Post
    Url                           nvarchar(500)   NOT NULL, -- địa chỉ https, chứa {mst} (nguồn POST có thể để {mst} ở body)
    Body                          nvarchar(4000)  NULL,     -- khuôn nội dung gửi của nguồn POST
    HeadersEnc                    varbinary(8000) NULL,     -- JSON [{name,value}] mã hoá; NULL = không có header
    TimeoutSeconds                int             NOT NULL CONSTRAINT DF_EInvoiceTaxLookupSource_TimeoutSeconds DEFAULT (10),
    SuccessPath                   nvarchar(200)   NULL,     -- đường dẫn JSON của điều kiện thành công; lệnh Tạo / Sửa BẮT BUỘC có (cùng SuccessValue) — cột vẫn cho NULL để đọc được hàng ghi tay, hàng đó khi tra cứu chỉ xét mã HTTP
    SuccessValue                  nvarchar(200)   NULL,     -- giá trị mong đợi ở SuccessPath; lệnh Tạo / Sửa BẮT BUỘC có (xem SuccessPath)
    NamePath                      nvarchar(200)   NOT NULL, -- đường dẫn JSON của tên đơn vị
    AddressPath                   nvarchar(200)   NOT NULL, -- đường dẫn JSON của địa chỉ
    StatusPath                    nvarchar(200)   NULL,     -- đường dẫn JSON của tình trạng hoạt động
    EmailPath                     nvarchar(200)   NULL,     -- đường dẫn JSON của email
    LastTestOk                    bit             NULL,     -- kết quả lần «Gọi thử» gần nhất — do MÁY CHỦ ghi từ lần gọi thật trên nguồn đã lưu (không nhận từ client); đổi cấu hình gọi thì về NULL
    LastTestAt                    datetime2       NULL,     -- giờ lần «Gọi thử» gần nhất
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL,
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_EInvoiceTaxLookupSource PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_EInvoiceTaxLookupSource_Method CHECK (Method IN (0, 1)),
    CONSTRAINT CK_EInvoiceTaxLookupSource_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_EInvoiceTaxLookupSource_Url CHECK (Url LIKE N'https://%'),
    CONSTRAINT CK_EInvoiceTaxLookupSource_Timeout CHECK (TimeoutSeconds BETWEEN 1 AND 30),
    CONSTRAINT CK_EInvoiceTaxLookupSource_SortOrder CHECK (SortOrder >= 0)
);

-- NotificationTemplate — Mẫu thông báo (MOD-14, M14-F01): mỗi mẫu gắn MỘT loại thông báo (TriggerCode) và MỘT kênh (Channel); Subject / BodyTemplate có biến {{Tên}} (BR-M14-013).
-- Nguồn: doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md và 04_F01_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60, A-64 (decisions.md). Enum: ENotificationChannel (dùng chung MOD-03), ENotificationTriggerCode (enums.md).
-- A-101 (2026-11-29): mẫu THEO KHÁCH SẠN, HotelId bắt buộc, bất biến sau khi tạo; không còn mẫu chung (thay phần «chung» của BR-M14-001). Duy nhất (HotelId, Code), vĩnh viễn, tính cả mẫu không hoạt động (BR-M14-008).
-- Xoá thật khi không hoạt động và chưa được tham chiếu (BR-M14-015): máy chủ kiểm bằng DC-12, không đặt ở DB. Bộ 17 mẫu mặc định (05_du-lieu.md) nạp cho từng khách sạn đang có bằng script SQL (A-101; khách sạn mới làm sau) — KHÔNG có INSERT ở tệp này (A-64).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-14): độ dài TriggerCode 50; CK miền TriggerCode; CK cặp (TriggerCode, Channel) theo bảng danh mục loại thông báo; CK Subject theo kênh; KHÔNG đặt CK độ dài BodyTemplate theo kênh vì OQ-M14-012 còn mở; chỉ mục thường IX_NotificationTemplate_HotelId_TriggerCode_Channel.
CREATE TABLE dbo.NotificationTemplate (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10, A-101); không khoá ngoại, bất biến sau khi tạo
    Code                          nvarchar(50)    NOT NULL, -- chữ hoa A-Z, số, gạch dưới (máy chủ chuẩn hoá, BR-M14-106); không đổi sau khi tạo (hàm khởi tạo tìm mẫu theo Code, BR-M14-019)
    Name                          nvarchar(200)   NOT NULL, -- KHÔNG duy nhất (BR-M14-009)
    TriggerCode                   nvarchar(50)    NOT NULL, -- ENotificationTriggerCode: một trong 14 loại thông báo (BR-M14-005); không đổi sau khi tạo (BR-M14-010)
    Channel                       tinyint         NOT NULL, -- ENotificationChannel: 0 Email, 1 SMS, 2 Internal; phải thuộc kênh cho phép của TriggerCode (BR-M14-010); không đổi sau khi tạo
    Subject                       nvarchar(200)   NULL,     -- một dòng, không ký tự điều khiển; bắt buộc khi Email hoặc Internal, luôn trống (NULL) khi SMS (BR-M14-011)
    BodyTemplate                  nvarchar(max)   NOT NULL, -- văn bản thuần; tối đa 20000 ký tự Email / 500 SMS / 2000 Internal (BR-M14-012, máy chủ kiểm, OQ-M14-012 còn mở)
    IsActive                      bit             NOT NULL CONSTRAINT DF_NotificationTemplate_IsActive DEFAULT (1), -- BR-M14-014
    RowVersion                    rowversion      NOT NULL, -- kiểm sửa đồng thời (BR-M14-106 điểm e); cột nội bộ, không công bố qua khung nhìn (hợp đồng 0.4.41)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59); hàm khởi tạo ghi 0 (BR-M14-110)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_NotificationTemplate PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_NotificationTemplate_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_NotificationTemplate_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_NotificationTemplate_TriggerCode CHECK (TriggerCode IN (N'EV-01', N'CHECKIN_REMINDER', N'EV-03', N'CHECKOUT_REMINDER', N'EV-12', N'EV-09', N'BIRTHDAY_GREETING', N'EV-13', N'EV-23', N'EV-20', N'EV-14', N'HOLD_UNTIL', N'EV-10', N'EV-32')),
    CONSTRAINT CK_NotificationTemplate_Channel CHECK (Channel IN (0, 1, 2)),
    -- Kênh cho phép của từng TriggerCode (bảng danh mục ở 01_quy-tac-chung.md, BR-M14-010): EV-12, EV-20 chỉ Email; sáu loại vận hành chỉ Internal; còn lại Email hoặc SMS
    CONSTRAINT CK_NotificationTemplate_TriggerCode_Channel CHECK (
        (TriggerCode IN (N'EV-01', N'CHECKIN_REMINDER', N'EV-03', N'CHECKOUT_REMINDER', N'EV-09', N'BIRTHDAY_GREETING') AND Channel IN (0, 1))
        OR (TriggerCode IN (N'EV-12', N'EV-20') AND Channel = 0)
        OR (TriggerCode IN (N'EV-13', N'EV-23', N'EV-14', N'HOLD_UNTIL', N'EV-10', N'EV-32') AND Channel = 2)
    ),
    CONSTRAINT CK_NotificationTemplate_Subject CHECK ((Channel = 1 AND Subject IS NULL) OR (Channel IN (0, 2) AND Subject IS NOT NULL AND LEN(Subject) > 0)),
    CONSTRAINT CK_NotificationTemplate_BodyTemplate CHECK (LEN(BodyTemplate) > 0)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationTemplate_HotelId_Code ON dbo.NotificationTemplate (HotelId, Code);
CREATE NONCLUSTERED INDEX IX_NotificationTemplate_HotelId_TriggerCode_Channel ON dbo.NotificationTemplate (HotelId, TriggerCode, Channel);

-- NotificationRule — Quy tắc thông báo (MOD-14, M14-F02): cho (loại thông báo, kênh) chọn mẫu và, với bốn loại mốc, số nhắc trước (LeadOffset) và giờ gửi (SendAtTime). Thay enum loại sự kiện và hằng số mốc nhắc cũ (EP-03, mục 2.3 hợp đồng).
-- Nguồn: doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md và 04_F02_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60, A-64 (decisions.md). Enum: ENotificationChannel, ENotificationTriggerCode (enums.md).
-- A-101 (2026-11-29): quy tắc THEO KHÁCH SẠN, HotelId bắt buộc; không còn quy tắc chung. Duy nhất (HotelId, TriggerCode, Channel) kể cả khi Channel trống, vĩnh viễn, tính cả quy tắc không hoạt động (BR-M14-020).
-- Dòng ĐĂNG KÝ LOẠI MỐC CỦA MODULE KHÁC (BR-M14-068): TriggerCode là chuỗi loại mốc đó, Channel và TemplateId trống, nên CK miền TriggerCode KHÔNG đặt ở bảng này (chỉ ép luật cho 14 loại của MOD-14). Dòng đăng ký đó cũng theo khách sạn (A-101; giai đoạn 1 chưa có dòng nào). Bộ 17 quy tắc mặc định của từng khách sạn nạp khi sinh #43 — KHÔNG có INSERT ở tệp này (A-64), vì mỗi quy tắc cần Id của mẫu ở bảng khác.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-14): độ dài TriggerCode 50; CK LeadOffset / SendAtTime theo loại; CK Channel và TemplateId cùng có hoặc cùng trống; CK cặp (TriggerCode, Channel); chỉ mục thường IX_NotificationRule_TemplateId (DC-12). Cùng HotelId / TriggerCode / Channel của mẫu (BR-M14-022) cần bảng khác nên máy chủ kiểm.
CREATE TABLE dbo.NotificationRule (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10, A-101); không khoá ngoại, bất biến sau khi tạo
    TriggerCode                   nvarchar(50)    NOT NULL, -- ENotificationTriggerCode (14 loại) hoặc loại mốc của module khác (BR-M14-068); không đổi sau khi tạo (BR-M14-020)
    Channel                       tinyint         NULL,     -- ENotificationChannel: 0 Email, 1 SMS, 2 Internal; trống chỉ ở dòng đăng ký loại mốc của module khác (BR-M14-020, BR-M14-068); không đổi sau khi tạo
    TemplateId                    int             NULL,     -- NotificationTemplate.Id (mẫu hoạt động, cùng TriggerCode, Channel và HotelId — máy chủ kiểm, BR-M14-022, A-101); trống chỉ ở dòng đăng ký của module khác; không khoá ngoại
    LeadOffset                    int             NULL,     -- số nhắc trước: CHECKIN_REMINDER, BIRTHDAY_GREETING 0..30 ngày; CHECKOUT_REMINDER 15..720 phút; HOLD_UNTIL 15..1440 phút; trống với loại khác (BR-M14-023)
    SendAtTime                    time(0)         NULL,     -- giờ gửi HH:mm UTC+7: bắt buộc với CHECKIN_REMINDER và BIRTHDAY_GREETING, trống với loại khác của MOD-14 (BR-M14-024)
    IsActive                      bit             NOT NULL CONSTRAINT DF_NotificationRule_IsActive DEFAULT (1), -- BR-M14-020
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59); hàm khởi tạo ghi 0 (BR-M14-110)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_NotificationRule PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_NotificationRule_TriggerCode CHECK (LEN(TriggerCode) > 0 AND TriggerCode = LTRIM(RTRIM(TriggerCode))),
    CONSTRAINT CK_NotificationRule_Channel CHECK (Channel IS NULL OR Channel IN (0, 1, 2)),
    -- Channel và TemplateId cùng có hoặc cùng trống; 14 loại của MOD-14 luôn có cả hai (BR-M14-020, BR-M14-068)
    CONSTRAINT CK_NotificationRule_Channel_TemplateId CHECK (
        (Channel IS NOT NULL AND TemplateId IS NOT NULL)
        OR (Channel IS NULL AND TemplateId IS NULL AND TriggerCode NOT IN (N'EV-01', N'CHECKIN_REMINDER', N'EV-03', N'CHECKOUT_REMINDER', N'EV-12', N'EV-09', N'BIRTHDAY_GREETING', N'EV-13', N'EV-23', N'EV-20', N'EV-14', N'HOLD_UNTIL', N'EV-10', N'EV-32'))
    ),
    -- Kênh cho phép của từng TriggerCode (bảng danh mục ở 01_quy-tac-chung.md, BR-M14-021): EV-12, EV-20 chỉ Email; sáu loại vận hành chỉ Internal; còn lại Email hoặc SMS; loại mốc của module khác không ép
    CONSTRAINT CK_NotificationRule_TriggerCode_Channel CHECK (
        (TriggerCode IN (N'EV-01', N'CHECKIN_REMINDER', N'EV-03', N'CHECKOUT_REMINDER', N'EV-09', N'BIRTHDAY_GREETING') AND Channel IN (0, 1))
        OR (TriggerCode IN (N'EV-12', N'EV-20') AND Channel = 0)
        OR (TriggerCode IN (N'EV-13', N'EV-23', N'EV-14', N'HOLD_UNTIL', N'EV-10', N'EV-32') AND Channel = 2)
        OR TriggerCode NOT IN (N'EV-01', N'CHECKIN_REMINDER', N'EV-03', N'CHECKOUT_REMINDER', N'EV-12', N'EV-09', N'BIRTHDAY_GREETING', N'EV-13', N'EV-23', N'EV-20', N'EV-14', N'HOLD_UNTIL', N'EV-10', N'EV-32')
    ),
    -- LeadOffset: bắt buộc và đúng khoảng với bốn loại mốc; trống với mười loại EV-nn; loại mốc của module khác không ép (BR-M14-023, BR-M14-068)
    CONSTRAINT CK_NotificationRule_LeadOffset CHECK (
        CASE
            WHEN TriggerCode IN (N'CHECKIN_REMINDER', N'BIRTHDAY_GREETING') THEN IIF(LeadOffset BETWEEN 0 AND 30, 1, 0)
            WHEN TriggerCode = N'CHECKOUT_REMINDER' THEN IIF(LeadOffset BETWEEN 15 AND 720, 1, 0)
            WHEN TriggerCode = N'HOLD_UNTIL' THEN IIF(LeadOffset BETWEEN 15 AND 1440, 1, 0)
            WHEN TriggerCode IN (N'EV-01', N'EV-03', N'EV-12', N'EV-09', N'EV-13', N'EV-23', N'EV-20', N'EV-14', N'EV-10', N'EV-32') THEN IIF(LeadOffset IS NULL, 1, 0)
            ELSE 1
        END = 1
    ),
    -- SendAtTime: bắt buộc với CHECKIN_REMINDER và BIRTHDAY_GREETING; trống với mười hai loại còn lại của MOD-14; giờ phút, giây luôn 0 (BR-M14-024)
    CONSTRAINT CK_NotificationRule_SendAtTime CHECK (
        CASE
            WHEN TriggerCode IN (N'CHECKIN_REMINDER', N'BIRTHDAY_GREETING') THEN IIF(SendAtTime IS NOT NULL AND DATEPART(SECOND, SendAtTime) = 0, 1, 0)
            WHEN TriggerCode IN (N'EV-01', N'EV-03', N'CHECKOUT_REMINDER', N'EV-12', N'EV-09', N'EV-13', N'EV-23', N'EV-20', N'EV-14', N'HOLD_UNTIL', N'EV-10', N'EV-32') THEN IIF(SendAtTime IS NULL, 1, 0)
            ELSE 1
        END = 1
    )
);
CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationRule_HotelId_TriggerCode_Channel ON dbo.NotificationRule (HotelId, TriggerCode, Channel);
CREATE NONCLUSTERED INDEX IX_NotificationRule_TemplateId ON dbo.NotificationRule (TemplateId);

-- NotificationBatchItem — Vùng đệm của lô (MOD-14, M14-F02): một dòng cho mỗi sự kiện EV-03, EV-09, EV-20 mang BatchId, và cho mỗi EV-20 ngoài lô (gom theo RequestId), chờ EV-26 hoặc lượt chạy kế tiếp của bộ lập lịch gộp thành thông báo (BR-M14-079..082).
-- Nguồn: doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md, 01_quy-tac-chung.md (LF-M14-13, LF-M14-16) và 04_F02_*.md (BR-M14-079..082). Quy ước chung: A-58, A-59, A-60, A-64 (decisions.md). Bảng DỮ LIỆU TẠM, không phải nhật ký, không chứa dữ liệu cá nhân; chỉ có CreatedDate (không có CreatedUser, không UpdatedDate / UpdatedUser).
-- Duy nhất: SourceEventId (EventId của sự kiện dòng; giao lại không ghi hai lần, BR-M14-080). Dòng của lô KHÔNG xoá ngay khi EV-26 xử lý xong mà đánh dấu ConsumedByEventId, xoá thật sau 7 ngày kể từ lúc đánh dấu (BR-M14-082, OQ-M14-048); dòng nhóm RequestId xoá thật sau khi nhóm được gửi. Enum: ENotificationTriggerCode (chỉ EV-03, EV-09, EV-20), EReservationRoomStatus (CancelType: chỉ 0 NoShow và 2 Cancel).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-14): tên và kiểu cột CancelType (SRS chỉ ghi "loại Cancel hoặc NoShow với EV-09"), RequestId, ConsumedDate (SRS nêu "xoá sau 7 ngày kể từ lúc đánh dấu" nhưng KHÔNG có cột ghi lúc đánh dấu); các CK; bốn chỉ mục thường.
CREATE TABLE dbo.NotificationBatchItem (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bắt buộc (BR-M14-001); không khoá ngoại
    BatchId                       nvarchar(50)    NULL,     -- mã lô của sự kiện dòng (DC-13); trống với EV-20 ngoài lô. ◐ kiểu theo NotificationLog.BatchId (SRS nvarchar(50)); BatchOperation.BatchId của nền tảng là int
    RequestId                     varchar(64)     NULL,     -- mã lần thao tác (DC-08) của EV-20: khoá gom nhóm ngoài lô (BR-M14-079); có thể có cả khi sự kiện mang BatchId (LF-M14-16 bước 3). ◐ kiểu theo CommandRequest.RequestId
    TriggerCode                   nvarchar(50)    NOT NULL, -- ENotificationTriggerCode: chỉ EV-03, EV-09, EV-20
    CancelType                    tinyint         NULL,     -- EReservationRoomStatus: chỉ với EV-09, 0 NoShow hoặc 2 Cancel; trống với EV-03 và EV-20. ◐ tên cột và kiểu do AI đặt
    ReservationId                 int             NOT NULL, -- đơn (MOD-06); không khoá ngoại; cùng HotelId (BR-M14-059, máy chủ kiểm)
    ReservationRoomId             int             NOT NULL, -- phòng-đơn (MOD-06); không khoá ngoại
    SourceEventId                 nvarchar(50)    NOT NULL, -- EventId của sự kiện dòng (DC-10); duy nhất
    ConsumedByEventId             nvarchar(50)    NULL,     -- EventId của EV-26 đã gộp dòng này; trống = chưa gộp (BR-M14-082)
    ConsumedDate                  datetime2       NULL,     -- ◐ giờ UTC+7 lúc đánh dấu ConsumedByEventId, để xoá thật sau 7 ngày (BR-M14-082); trống khi chưa đánh dấu
    CreatedDate                   datetime2       NOT NULL, -- giờ UTC+7 lúc ghi; dòng chưa đánh dấu quá 24 giờ được lượt chạy của bộ lập lịch gửi như thao tác đơn lẻ rồi xoá (BR-M14-082)
    CONSTRAINT PK_NotificationBatchItem PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_NotificationBatchItem_TriggerCode CHECK (TriggerCode IN (N'EV-03', N'EV-09', N'EV-20')),
    -- EV-09 luôn có loại Cancel hoặc NoShow; EV-03 và EV-20 không có
    CONSTRAINT CK_NotificationBatchItem_CancelType CHECK ((TriggerCode = N'EV-09' AND CancelType IN (0, 2)) OR (TriggerCode <> N'EV-09' AND CancelType IS NULL)),
    -- Khoá gom nhóm: EV-03 và EV-09 chỉ vào vùng đệm khi mang BatchId; EV-20 mang BatchId hoặc RequestId (BR-M14-079, BR-M14-080)
    CONSTRAINT CK_NotificationBatchItem_Group CHECK (BatchId IS NOT NULL OR (TriggerCode = N'EV-20' AND RequestId IS NOT NULL)),
    CONSTRAINT CK_NotificationBatchItem_SourceEventId CHECK (LEN(LTRIM(RTRIM(SourceEventId))) > 0),
    -- ConsumedByEventId và ConsumedDate cùng có hoặc cùng trống
    CONSTRAINT CK_NotificationBatchItem_Consumed CHECK ((ConsumedByEventId IS NULL AND ConsumedDate IS NULL) OR (ConsumedByEventId IS NOT NULL AND ConsumedDate IS NOT NULL))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationBatchItem_SourceEventId ON dbo.NotificationBatchItem (SourceEventId);
CREATE NONCLUSTERED INDEX IX_NotificationBatchItem_HotelId_BatchId ON dbo.NotificationBatchItem (HotelId, BatchId);
CREATE NONCLUSTERED INDEX IX_NotificationBatchItem_HotelId_RequestId ON dbo.NotificationBatchItem (HotelId, RequestId);
CREATE NONCLUSTERED INDEX IX_NotificationBatchItem_HotelId_CreatedDate ON dbo.NotificationBatchItem (HotelId, CreatedDate);
CREATE NONCLUSTERED INDEX IX_NotificationBatchItem_ConsumedDate ON dbo.NotificationBatchItem (ConsumedDate);

-- NotificationHotelSetting — Tham số gửi thông báo của khách sạn (MOD-14, M14-F03-SETTING_EDIT; CF-13, CF-22, CF-26): ngưỡng gộp đơn đoàn, thử lại, chờ gộp lô, thời gian chờ nhà cung cấp, chu kỳ quét, hạn lưu địa chỉ nhận, cờ gửi thông báo đơn kênh bán.
-- Nguồn: doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md, 04_F03_*.md (bảng Trường dữ liệu, BR-M14-083) và mục 2.3 hợp đồng 0.4.41. Quy ước chung: A-58, A-59, A-60, A-64 (decisions.md). Không có enum. Duy nhất HotelId: mỗi khách sạn tối đa MỘT dòng; thiếu dòng thì máy chủ dùng mặc định (CR-07).
-- Mọi cột tham số BẮT BUỘC và có DEFAULT theo SRS ("luôn có giá trị", kể cả AddressRetentionDays: dòng cũ trống đọc là 3650 là chuyện của dữ liệu cũ, bảng mới NOT NULL). Không có cột Status: SRS không có (khác Hotel).
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-14): CK khoảng của chín tham số số nguyên (khoảng đã chốt, OQ-M14-016 đã đóng — khác cách MOD-02 ở A-62 điểm 1 vì khoảng của Hotel còn [CẦN XÁC NHẬN]) và CK chéo RetryCount × (RetryIntervalMinutes + ScanIntervalMinutes) ≤ RetryWindowHours × 60 (BR-M14-083). Kiểm chéo cảnh báo của BR-M14-103 (ScanIntervalMinutes so với LeadOffset) cần bảng khác nên máy chủ kiểm.
CREATE TABLE dbo.NotificationHotelSetting (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bắt buộc, bất biến sau khi tạo; không khoá ngoại
    GroupThreshold                int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_GroupThreshold DEFAULT (5), -- CF-13: 2..500 phòng-đơn; ngưỡng gộp Check-in đơn đoàn thành một thông báo cho người đặt
    RetryCount                    int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_RetryCount DEFAULT (3), -- CF-22: 0..10; 0 = không tự thử lại
    RetryIntervalMinutes          int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_RetryIntervalMinutes DEFAULT (15), -- CF-22: 1..1440 phút
    RetryWindowHours              int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_RetryWindowHours DEFAULT (24), -- CF-22: 1..168 giờ; tuổi tối đa của chuỗi thử lại tính từ lần gửi đầu
    BatchWaitRetryCount           int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_BatchWaitRetryCount DEFAULT (5), -- CF-22: 1..20; số lần giao lại EV-26 khi dòng đệm chưa đủ
    BatchWaitMinutes              int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_BatchWaitMinutes DEFAULT (2), -- CF-22: 1..60 phút; giãn cách giữa các lần giao lại đó
    ProviderTimeoutSeconds        int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_ProviderTimeoutSeconds DEFAULT (30), -- CF-22: 5..120 giây; KHÔNG dùng từ A-101 (gửi qua lõi), không hiện ở màn
    ScanIntervalMinutes           int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_ScanIntervalMinutes DEFAULT (15), -- CF-22: 5..60 phút; chu kỳ quét của tác vụ theo lịch
    AddressRetentionDays          int             NOT NULL CONSTRAINT DF_NotificationHotelSetting_AddressRetentionDays DEFAULT (3650), -- CF-26: 90..3650 ngày; hạn lưu địa chỉ nhận trong nhật ký gửi (BR-M14-090)
    SendChannelOrderNotices       bit             NOT NULL CONSTRAINT DF_NotificationHotelSetting_SendChannelOrderNotices DEFAULT (0), -- BR-M14-105: Tắt thì không gửi thông báo giao dịch cho đơn kênh bán (có OnlineCode)
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_NotificationHotelSetting PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_NotificationHotelSetting_GroupThreshold CHECK (GroupThreshold BETWEEN 2 AND 500),
    CONSTRAINT CK_NotificationHotelSetting_RetryCount CHECK (RetryCount BETWEEN 0 AND 10),
    CONSTRAINT CK_NotificationHotelSetting_RetryIntervalMinutes CHECK (RetryIntervalMinutes BETWEEN 1 AND 1440),
    CONSTRAINT CK_NotificationHotelSetting_RetryWindowHours CHECK (RetryWindowHours BETWEEN 1 AND 168),
    CONSTRAINT CK_NotificationHotelSetting_BatchWaitRetryCount CHECK (BatchWaitRetryCount BETWEEN 1 AND 20),
    CONSTRAINT CK_NotificationHotelSetting_BatchWaitMinutes CHECK (BatchWaitMinutes BETWEEN 1 AND 60),
    CONSTRAINT CK_NotificationHotelSetting_ProviderTimeoutSeconds CHECK (ProviderTimeoutSeconds BETWEEN 5 AND 120),
    CONSTRAINT CK_NotificationHotelSetting_ScanIntervalMinutes CHECK (ScanIntervalMinutes BETWEEN 5 AND 60),
    CONSTRAINT CK_NotificationHotelSetting_AddressRetentionDays CHECK (AddressRetentionDays BETWEEN 90 AND 3650),
    -- Kiểm chéo chặn lưu của BR-M14-083: mỗi lần thử lại chỉ chạy ở lượt quét đầu sau giãn cách nên tính thêm một chu kỳ quét (D91)
    CONSTRAINT CK_NotificationHotelSetting_RetryWindow CHECK (RetryCount * (RetryIntervalMinutes + ScanIntervalMinutes) <= RetryWindowHours * 60)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationHotelSetting_HotelId ON dbo.NotificationHotelSetting (HotelId);

-- NotificationLog — Nhật ký gửi thông báo (MOD-14, M14-F04; cũng là nguồn của cảnh báo vận hành nội bộ M14-F06): mỗi lần xử lý ghi đúng MỘT dòng kết quả Sent, Failed, Skipped hoặc Bounced; thử lại, gửi lại, thư trả lại ghi dòng MỚI nối bằng PreviousLogId.
-- Nguồn: doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md, 04_F04_*.md và 04_F06_*.md (bảng Trường dữ liệu, BR-M14-049..059, BR-M14-084..090, BR-M14-102, BR-M14-104). Quy ước chung: A-58, A-59, A-60, A-64 (decisions.md). Enum: ENotificationChannel, ENotificationLogStatus, ENotificationTriggerCode, ENotificationReasonCode (enums.md).
-- CHỈ GHI THÊM (INV-01, BR-M14-053): dòng không sửa, không xoá; ba ngoại lệ có AuditLog là ghi đè RecipientAddress và ErrorMessage (EV-24, hết hạn lưu CF-26) và đổi CustomerId khi gộp khách (EV-30). Chỉ có CreatedDate, KHÔNG có CreatedUser, UpdatedDate, UpdatedUser (theo bảng B.8 của nguồn, [LỆCH: OQ-M14-011]); người bấm Gửi lại ghi ở nhật ký thao tác của core. Trạng thái luồng chỉ là TB.DaGhi (A-50): Status là KẾT QUẢ của dòng, không phải trạng thái chuyển.
-- Duy nhất DedupKey (BR-M14-049). Bảng KHÔNG có Pending (0): Status chỉ 1..4 (BR-M14-052). Cột Reason / NewAddress / FromDate / ToDate / SearchText của F04 là ô nhập hoặc bộ lọc, KHÔNG lưu; NewAlertCount, OnlyHighAlert của F06 là tính ra / bộ lọc, KHÔNG lưu.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-14): độ dài TriggerCode 50; các CK miền (TriggerCode, Channel, Status, ReasonCode) và CK liên cột suy từ cột "Giới hạn" của F04 / F06 (xem từng dòng); sáu chỉ mục thường cho cột tham chiếu hay tra cứu (SRS không nêu chỉ mục; suy từ BR-M14-057 xem nhật ký, BR-M14-056 và BR-M14-089 tra theo (HotelId, CustomerId), BR-M14-084 chọn dòng Failed để thử lại, BR-M14-015 đếm tham chiếu mẫu bằng DC-12, PreviousLogId nối dòng).
CREATE TABLE dbo.NotificationLog (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn của phong bì sự kiện hoặc đang quét (BR-M14-059); bất biến sau khi ghi; không khoá ngoại
    TriggerCode                   nvarchar(50)    NOT NULL, -- ENotificationTriggerCode: một trong 14 loại thông báo (BR-M14-005)
    Channel                       tinyint         NULL,     -- ENotificationChannel: 0 Email, 1 SMS, 2 Internal; bắt buộc khi Sent / Failed / Bounced; trống được khi Skipped, luôn trống với KHONG_CO_QUY_TAC (BR-M14-052)
    TemplateId                    int             NULL,     -- NotificationTemplate.Id của quy tắc đã dùng; bắt buộc khi Sent / Failed / Bounced; trống được khi Skipped (BR-M14-052); không khoá ngoại
    ReservationId                 int             NULL,     -- trống với EV-12, BIRTHDAY_GREETING và năm cảnh báo EV-10, EV-13, EV-14, EV-23, EV-32; cùng HotelId (BR-M14-059, máy chủ kiểm)
    ReservationRoomId             int             NULL,     -- chỉ có với EV-03 và EV-09; thông báo gộp theo lô lấy phòng-đơn có mã nhỏ nhất (BR-M14-081)
    EInvoiceId                    int             NULL,     -- chỉ có với EV-12
    CustomerId                    int             NULL,     -- trống khi người nhận không phải khách có hồ sơ; có giá trị thì khách cùng HotelId với dòng (INV-37, BR-M14-097, máy chủ kiểm); đổi sang mã khách giữ khi nhận EV-30 (BR-M14-089)
    RecipientAddress              nvarchar(200)   NULL,     -- snapshot địa chỉ lúc gửi; chỉ ghi khi Sent / Failed / Bounced, trống khi Skipped; thành '***' sau EV-24 hoặc hết hạn lưu CF-26 (BR-M14-054, BR-M14-056, BR-M14-090); KHÔNG chứa số giấy tờ (BR-M14-006)
    IsAddressMasked               bit             NOT NULL CONSTRAINT DF_NotificationLog_IsAddressMasked DEFAULT (0), -- true = RecipientAddress đã thành '***' và ErrorMessage (nếu có) đã bị ghi đè (BR-M14-056, BR-M14-090)
    Status                        tinyint         NOT NULL, -- ENotificationLogStatus: 1 Sent, 2 Failed, 3 Skipped, 4 Bounced; 0 Pending KHÔNG được ghi (BR-M14-052)
    ReasonCode                    nvarchar(50)    NULL,     -- ENotificationReasonCode: bắt buộc khi Failed / Skipped / Bounced, trống khi Sent (BR-M14-054, BR-M14-055)
    ErrorMessage                  nvarchar(1000)  NULL,     -- chỉ khi Failed / Bounced; nguyên văn thông điệp nhà cung cấp, không lọc (BR-M14-112); thành "Đã xoá thông tin cá nhân" khi bị ghi đè
    ProviderCode                  nvarchar(50)    NULL,     -- chép từ cấu hình lúc gọi nhà cung cấp; trống với Internal và dòng bỏ qua trước bước gọi
    ProviderMessageId             nvarchar(100)   NULL,     -- mã tin do nhà cung cấp trả khi có
    SentDate                      datetime2       NULL,     -- giờ UTC+7; chỉ khi Sent (BR-M14-051)
    RenderedSubject               nvarchar(200)   NULL,     -- chỉ kênh Internal (BR-M14-054); Email và SMS không lưu nội dung đã dựng vì chứa dữ liệu cá nhân
    RenderedBody                  nvarchar(2000)  NULL,     -- chỉ kênh Internal (BR-M14-054)
    DedupKey                      nvarchar(300)   NOT NULL, -- <TriggerCode>:<Phạm vi>:<Channel>:<RecipientKey> (BR-M14-049); duy nhất; không hiển thị
    SourceEventId                 nvarchar(50)    NULL,     -- EventId của sự kiện gây ra dòng này
    BatchId                       nvarchar(50)    NULL,     -- mã lô của thông báo gộp theo lô (BR-M14-081); trống với thao tác đơn lẻ. ◐ kiểu theo SRS nvarchar(50); BatchOperation.BatchId của nền tảng là int
    AttemptNo                     int             NOT NULL CONSTRAINT DF_NotificationLog_AttemptNo DEFAULT (1), -- từ 1; 1 = lần gửi đầu, mỗi lần thử lại hoặc Gửi lại bằng tay cộng 1 (BR-M14-052, BR-M14-084, BR-M14-085)
    PreviousLogId                 int             NULL,     -- NotificationLog.Id của dòng nguồn mà dòng này thử lại / gửi lại / báo Bounced; trống ở lần gửi đầu (BR-M14-084..086); không khoá ngoại
    IsManualResend                bit             NOT NULL CONSTRAINT DF_NotificationLog_IsManualResend DEFAULT (0), -- true = dòng do Gửi lại hoặc Gửi lại tới địa chỉ khác; không tự thử lại (BR-M14-085)
    RenderContext                 nvarchar(2000)  NULL,     -- số hoá đơn và mã tra cứu của EV-12 hoặc danh sách mã phòng-đơn của thông báo gộp; không có tên, địa chỉ, số giấy tờ; không hiển thị (BR-M14-054)
    IsHighAlert                   bit             NOT NULL CONSTRAINT DF_NotificationLog_IsHighAlert DEFAULT (0), -- true chỉ với dòng EV-10 có HighWarningCount lớn hơn 0; ghi một lần, không sửa (BR-M14-094)
    CreatedDate                   datetime2       NOT NULL, -- giờ UTC+7 lúc ghi (BR-M14-052); KHÔNG có CreatedUser
    CONSTRAINT PK_NotificationLog PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_NotificationLog_TriggerCode CHECK (TriggerCode IN (N'EV-01', N'CHECKIN_REMINDER', N'EV-03', N'CHECKOUT_REMINDER', N'EV-12', N'EV-09', N'BIRTHDAY_GREETING', N'EV-13', N'EV-23', N'EV-20', N'EV-14', N'HOLD_UNTIL', N'EV-10', N'EV-32')),
    CONSTRAINT CK_NotificationLog_Channel CHECK (Channel IS NULL OR Channel IN (0, 1, 2)),
    CONSTRAINT CK_NotificationLog_Status CHECK (Status IN (1, 2, 3, 4)),
    CONSTRAINT CK_NotificationLog_ReasonCode CHECK (ReasonCode IS NULL OR ReasonCode IN (N'KHONG_CO_QUY_TAC', N'KHONG_CO_NHA_CUNG_CAP', N'KHONG_CO_BO_CHUYEN_DOI', N'MAU_KHONG_HOAT_DONG', N'KHONG_CO_NGUOI_NHAN', N'KHONG_CO_DIA_CHI', N'KHONG_DONG_Y', N'DA_AN_DANH', N'DA_DOI_TRANG_THAI', N'NHA_CUNG_CAP_LOI', N'KHONG_DOC_DUOC_DU_LIEU', N'THU_TRA_LAI', N'QUA_HAN', N'DON_KENH_BAN', N'DON_TAM_GIU', N'KHONG_RO_KET_QUA', N'CHUA_CAU_HINH_TUYEN')),   -- hai mã cuối thêm 2026-12-03 (A-147, CR-02; script scripts/sql/2026-12-03_notification-log-reason-codes.sql)
    -- ReasonCode: Sent thì trống; Failed, Skipped, Bounced thì bắt buộc (BR-M14-054)
    CONSTRAINT CK_NotificationLog_Status_ReasonCode CHECK ((Status = 1 AND ReasonCode IS NULL) OR (Status IN (2, 3, 4) AND ReasonCode IS NOT NULL)),
    -- Channel và TemplateId: Sent, Failed, Bounced luôn có cả hai; chỉ Skipped được trống (BR-M14-052)
    CONSTRAINT CK_NotificationLog_Channel_TemplateId CHECK (Status = 3 OR (Channel IS NOT NULL AND TemplateId IS NOT NULL)),
    -- RecipientAddress chỉ ghi khi Sent / Failed / Bounced (BR-M14-054); ErrorMessage chỉ khi Failed / Bounced; SentDate chỉ khi Sent
    CONSTRAINT CK_NotificationLog_RecipientAddress CHECK (RecipientAddress IS NULL OR Status IN (1, 2, 4)),
    CONSTRAINT CK_NotificationLog_ErrorMessage CHECK (ErrorMessage IS NULL OR Status IN (2, 4)),
    CONSTRAINT CK_NotificationLog_SentDate CHECK (SentDate IS NULL OR Status = 1),
    -- Nội dung đã dựng chỉ lưu ở kênh Internal (BR-M14-054)
    CONSTRAINT CK_NotificationLog_Rendered CHECK ((RenderedSubject IS NULL AND RenderedBody IS NULL) OR ISNULL(Channel, 255) = 2),
    CONSTRAINT CK_NotificationLog_AttemptNo CHECK (AttemptNo >= 1),
    CONSTRAINT CK_NotificationLog_DedupKey CHECK (LEN(LTRIM(RTRIM(DedupKey))) > 0),
    -- Cờ cảnh báo cao chỉ có ở dòng EV-10 (BR-M14-094)
    CONSTRAINT CK_NotificationLog_IsHighAlert CHECK (IsHighAlert = 0 OR TriggerCode = N'EV-10')
);
CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationLog_DedupKey ON dbo.NotificationLog (DedupKey);
CREATE NONCLUSTERED INDEX IX_NotificationLog_HotelId_CreatedDate ON dbo.NotificationLog (HotelId, CreatedDate);
CREATE NONCLUSTERED INDEX IX_NotificationLog_HotelId_Status_CreatedDate ON dbo.NotificationLog (HotelId, Status, CreatedDate);
CREATE NONCLUSTERED INDEX IX_NotificationLog_HotelId_CustomerId ON dbo.NotificationLog (HotelId, CustomerId);
CREATE NONCLUSTERED INDEX IX_NotificationLog_HotelId_ReservationId ON dbo.NotificationLog (HotelId, ReservationId);
CREATE NONCLUSTERED INDEX IX_NotificationLog_TemplateId ON dbo.NotificationLog (TemplateId);
CREATE NONCLUSTERED INDEX IX_NotificationLog_PreviousLogId ON dbo.NotificationLog (PreviousLogId);

-- NotificationScheduleState — Trạng thái quét của tác vụ theo lịch (MOD-14, M14-F05): mỗi (khách sạn, loại mốc) MỘT dòng ghi lần quét gần nhất để quản lý xem tác vụ có chạy và có lỗi không.
-- Nguồn: doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md và 04_F05_*.md (bảng Trường dữ liệu, BR-M14-061, BR-M14-069, BR-M14-114). Quy ước chung: A-58, A-59, A-60, A-64 (decisions.md). Enum: ENotificationTriggerCode (chỉ bốn loại mốc).
-- Duy nhất (HotelId, TriggerCode), tạo ở lần quét đầu của khách sạn. KHÔNG có cột audit và KHÔNG có Status (bảng trạng thái hệ thống tự quản, ghi đè được, không phải nhật ký). BusinessDate, ClockNow, ActiveRuleCount của F05 là cột TÍNH RA, không lưu.
-- ◐ [CẦN XÁC NHẬN] Do AI đặt (xem qs-MOD-14): độ dài TriggerCode 50; CK miền bốn loại mốc; CK "HOLD_UNTIL thì DaySkipSince trống" (BR-M14-114).
CREATE TABLE dbo.NotificationScheduleState (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bắt buộc, bất biến; không khoá ngoại
    TriggerCode                   nvarchar(50)    NOT NULL, -- ENotificationTriggerCode, chỉ CHECKIN_REMINDER, CHECKOUT_REMINDER, BIRTHDAY_GREETING, HOLD_UNTIL (BR-M14-069)
    LastScanAt                    datetime2       NULL,     -- giờ UTC+7 của lần quét gần nhất; trống khi chưa quét lần nào
    LastCandidateCount            int             NULL,     -- số ứng viên tìm được ở lần quét gần nhất
    LastEmittedCount              int             NULL,     -- số EV-17 đã phát ở lần quét gần nhất
    LastError                     nvarchar(1000)  NULL,     -- trống nếu lần quét gần nhất không lỗi (BR-M14-061, BR-M14-069, BR-M14-103)
    DaySkipSince                  datetime2       NULL,     -- giờ UTC+7 của lần quét đầu tiên trong chuỗi liên tiếp bị bỏ ba loại mốc theo ngày hệ thống vì chưa đóng ngày; trống khi lần quét gần nhất không bị bỏ; HOLD_UNTIL luôn trống (BR-M14-114)
    CONSTRAINT PK_NotificationScheduleState PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_NotificationScheduleState_TriggerCode CHECK (TriggerCode IN (N'CHECKIN_REMINDER', N'CHECKOUT_REMINDER', N'BIRTHDAY_GREETING', N'HOLD_UNTIL')),
    CONSTRAINT CK_NotificationScheduleState_DaySkipSince CHECK (TriggerCode <> N'HOLD_UNTIL' OR DaySkipSince IS NULL)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationScheduleState_HotelId_TriggerCode ON dbo.NotificationScheduleState (HotelId, TriggerCode);

-- NotificationAlertSeen — Mốc "đã xem tới" cảnh báo vận hành nội bộ của từng người dùng (MOD-14, M14-F06): để hiện huy hiệu "N cảnh báo mới". Mốc theo người dùng, KHÔNG đổi dòng cảnh báo (BR-M14-104, INV-01).
-- Nguồn: doc/modules/MOD-14_thong-bao-tu-dong/05_du-lieu.md và 04_F06_*.md (bảng Trường dữ liệu, BR-M14-104). Quy ước chung: A-58, A-59, A-60, A-64 (decisions.md). Không có enum.
-- Duy nhất (HotelId, UserId): mỗi người dùng một dòng cho mỗi khách sạn; ghi đè được (nút Đánh dấu đã xem), nên KHÔNG có cột audit và KHÔNG có Status. Bảng nội bộ, không công bố qua khung nhìn nào (hợp đồng 0.4.41, OQ-M14-034).
-- [CẦN XÁC NHẬN: OQ-M14-034] cả bảng do bản 0.9 thêm. Không có điểm ◐ do AI tự đặt: LastSeenAt bắt buộc (dòng chỉ được tạo khi người dùng bấm Đánh dấu đã xem; người chưa có dòng được tính từ 7 ngày gần nhất).
CREATE TABLE dbo.NotificationAlertSeen (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bắt buộc, bất biến; không khoá ngoại
    UserId                        int             NOT NULL, -- mã người dùng của core (không phải bảng PMS, không khoá ngoại)
    LastSeenAt                    datetime2       NOT NULL, -- giờ UTC+7 lúc người dùng bấm Đánh dấu đã xem; số cảnh báo mới = số dòng cảnh báo có CreatedDate sau mốc này (BR-M14-104)
    CONSTRAINT PK_NotificationAlertSeen PRIMARY KEY CLUSTERED (Id)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_NotificationAlertSeen_HotelId_UserId ON dbo.NotificationAlertSeen (HotelId, UserId);

-- ChannelChange — Hàng đợi thay đổi đi lên kênh bán Hotel Link (MOD-16, M16-F04; A-211). Một dòng = "số phòng trống của loại phòng từ đêm DateFrom đến đêm DateTo có thể đã đổi"; KHÔNG mang số phòng trống (job đẩy tính lại tại lúc đẩy, BR-M16-016).
-- Nguồn: doc/modules/MOD-16_ket-noi-kenh-ban/05_du-lieu.md và 04_F04_*.md (bảng Trường dữ liệu). Quy ước chung: A-58, A-59, A-60 (decisions.md). Enum: EChannelChangeStatus (enums.md).
-- Khác SRS có chủ đích (A-211): chưa có ChangeKind, ForceAll, RunId (đẩy giá và đồng bộ đầy đủ chưa làm, thêm cột sau); không duy nhất theo SourceEventId (sự kiện chưa có EventId, chờ outbox A-55).
-- Ghi: chỉ THÊM dòng, cùng giao dịch của lệnh nghiệp vụ, chỉ khi Hotel.ChannelSyncEnabled = 1. Không màn hình ghi nên không có cột người tạo. Không khoá ngoại.
CREATE TABLE dbo.ChannelChange (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL,
    RoomTypeId                    int             NOT NULL, -- loại phòng bị ảnh hưởng
    DateFrom                      date            NOT NULL, -- đêm đầu tiên bị ảnh hưởng
    DateTo                        date            NOT NULL, -- đêm cuối cùng bị ảnh hưởng (tính cả)
    SourceEventCode               nvarchar(10)    NOT NULL, -- mã sự kiện EV-nn
    SourceEventId                 nvarchar(50)    NULL, -- mã lần thao tác của lệnh nguồn khi sự kiện có mang
    Status                        tinyint         NOT NULL CONSTRAINT DF_ChannelChange_Status DEFAULT (0), -- EChannelChangeStatus: 0 Pending, 1 InProgress, 2 Done, 3 Failed, 4 Skipped
    Attempts                      int             NOT NULL CONSTRAINT DF_ChannelChange_Attempts DEFAULT (0),
    NextAttemptAt                 datetime2       NOT NULL,
    LeaseUntil                    datetime2       NULL, -- chỉ có khi InProgress
    LastErrorCode                 nvarchar(40)    NULL,
    LastErrorMessage              nvarchar(200)   NULL,
    CreatedDate                   datetime2       NOT NULL,
    UpdatedDate                   datetime2       NULL,
    ProcessedDate                 datetime2       NULL,
    CONSTRAINT PK_ChannelChange PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ChannelChange_Dates CHECK (DateTo >= DateFrom),
    CONSTRAINT CK_ChannelChange_Status CHECK (Status IN (0, 1, 2, 3, 4))
);
CREATE NONCLUSTERED INDEX IX_ChannelChange_HotelId_Status_NextAttemptAt ON dbo.ChannelChange (HotelId, Status, NextAttemptAt);

-- ChannelConnection — Cấu hình kết nối kênh bán Hotel Link của MỘT khách sạn (MOD-16, M16-F01; A-255): mã khách sạn trên Hotel Link, khoá, chế độ, mặc định cho đơn, lịch chạy, mã bí mật webhook.
-- Nguồn: doc/modules/MOD-16_ket-noi-kenh-ban/05_du-lieu.md, 04_F01_*.md; F-16-01. Quy ước chung: A-58, A-59, A-60. Enum: EChannelMode (enums.md). Không khoá ngoại.
-- Chỉ NGƯỜI DÙNG ghi bảng này; job ghi ChannelConnectionState (BR-M16-128), nên UpdatedDate chỉ đổi khi người dùng lưu.
-- AuthKeyEnc: MÃ HOÁ bằng cột mã hoá của lõi (AES-256-GCM), không hiện lại ở màn, không vào nhật ký. Tên đăng nhập / mật khẩu API là MỘT cặp chung ở .env máy chủ, KHÔNG nằm ở đây (A-255).
-- Khác SRS có chủ đích (A-255): khoá nằm chung bảng (không có ChannelCredential); không có nhóm nguồn tra giá, đóng bán khi thiếu giá, cách áp, tạm dừng (dùng công tắc Hotel.ChannelSyncEnabled).
CREATE TABLE dbo.ChannelConnection (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- bất biến sau khi tạo
    ProviderCode                  nvarchar(30)    NOT NULL CONSTRAINT DF_ChannelConnection_ProviderCode DEFAULT (N'HOTELLINK'),
    PropertyCode                  nvarchar(100)   NULL, -- mã khách sạn trên Hotel Link (Credential.HotelId)
    AuthKeyEnc                    varbinary(1024) NULL, -- khoá xác thực của khách sạn (Credential.HotelAuthenticationChannelKey), mã hoá
    Mode                          tinyint         NOT NULL CONSTRAINT DF_ChannelConnection_Mode DEFAULT (0), -- EChannelMode: 0 Test (chỉ đọc), 1 Live
    BookingStatusId               int             NULL, -- nguồn đặt phòng mặc định của đơn kênh
    PartnerId                     int             NULL, -- đối tác mặc định của đơn kênh
    PaymentId                     int             NULL, -- hình thức thanh toán mặc định của đơn kênh
    PushEnabled                   bit             NOT NULL CONSTRAINT DF_ChannelConnection_PushEnabled DEFAULT (1),
    PushIntervalMinutes           int             NOT NULL CONSTRAINT DF_ChannelConnection_PushIntervalMinutes DEFAULT (5),
    PushDays                      int             NOT NULL CONSTRAINT DF_ChannelConnection_PushDays DEFAULT (365), -- số đêm đẩy trước, tính từ ngày hệ thống
    PullEnabled                   bit             NOT NULL CONSTRAINT DF_ChannelConnection_PullEnabled DEFAULT (1),
    PullIntervalMinutes           int             NOT NULL CONSTRAINT DF_ChannelConnection_PullIntervalMinutes DEFAULT (1),
    PullLookbackDays              int             NOT NULL CONSTRAINT DF_ChannelConnection_PullLookbackDays DEFAULT (3),
    WebhookKey                    nvarchar(64)    NOT NULL, -- mã bí mật trong địa chỉ webhook, sinh ngẫu nhiên khi tạo dòng; chỉ người được sửa cấu hình thấy
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ChannelConnection PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ChannelConnection_PropertyCode CHECK (PropertyCode IS NULL OR (LEN(PropertyCode) > 0 AND PropertyCode = LTRIM(RTRIM(PropertyCode)))),
    CONSTRAINT CK_ChannelConnection_WebhookKey CHECK (LEN(WebhookKey) >= 32),
    CONSTRAINT CK_ChannelConnection_Mode CHECK (Mode IN (0, 1)),
    CONSTRAINT CK_ChannelConnection_PushIntervalMinutes CHECK (PushIntervalMinutes BETWEEN 1 AND 1440),
    CONSTRAINT CK_ChannelConnection_PushDays CHECK (PushDays BETWEEN 1 AND 720),
    CONSTRAINT CK_ChannelConnection_PullIntervalMinutes CHECK (PullIntervalMinutes BETWEEN 1 AND 1440),
    CONSTRAINT CK_ChannelConnection_PullLookbackDays CHECK (PullLookbackDays BETWEEN 1 AND 30)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelConnection_HotelId ON dbo.ChannelConnection (HotelId);
CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelConnection_WebhookKey ON dbo.ChannelConnection (WebhookKey);

-- ChannelConnectionState — Tình trạng chạy của kết nối kênh bán (MOD-16, BR-M16-128; A-255): kết quả xác thực, lần đẩy / nhận gần nhất, hạn thuê lượt chạy, danh sách loại phòng đã lấy từ Hotel Link.
-- Nguồn: doc/modules/MOD-16_ket-noi-kenh-ban/05_du-lieu.md; F-16-01, F-16-04, F-16-06. Quy ước chung: A-59, A-60. Do HỆ THỐNG ghi (CreatedUser = 0), không có màn sửa. Không khoá ngoại.
-- RoomCatalogJson: mảng [{ code, name }] của lần «Lấy loại phòng» gần nhất (thay bảng ChannelCatalog của SRS). Không có số đã đẩy (ChannelAriState của SRS): job so với số Hotel Link đang giữ lúc đẩy (A-210).
CREATE TABLE dbo.ChannelConnectionState (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL,
    LastAuthAt                    datetime2       NULL,
    LastAuthOk                    bit             NULL, -- NULL = chưa kiểm tra (đổi mã hoặc khoá thì về NULL)
    LastPushAt                    datetime2       NULL, -- lượt đẩy TỰ ĐỘNG gần nhất, kể cả lượt không có gì để đẩy
    LastPushOk                    bit             NULL,
    LastPushCells                 int             NULL,
    LastPushMessage               nvarchar(500)   NULL,
    LastPullAt                    datetime2       NULL, -- lượt kéo gần nhất (tự động, webhook hoặc bấm tay)
    LastPullOk                    bit             NULL,
    LastPullOrders                int             NULL, -- số đơn / phiên bản MỚI của lượt đó
    LastPullMessage               nvarchar(500)   NULL,
    LastOrderAt                   datetime2       NULL, -- lần gần nhất nhận được đơn hoặc phiên bản mới
    PullRequestedAt               datetime2       NULL, -- webhook xin kéo ngay; lượt kéo bắt đầu sau mốc này thì xoá
    FirstLivePullDone             bit             NOT NULL CONSTRAINT DF_ChannelConnectionState_FirstLivePullDone DEFAULT (0), -- đã kéo lượt đầu theo ngày trả sau khi chuyển Chạy thật
    PushLeaseUntil                datetime2       NULL, -- đang có lượt đẩy; quá mốc thì tự nhả
    PullLeaseUntil                datetime2       NULL,
    RoomCatalogJson               nvarchar(max)   NULL,
    RoomCatalogAt                 datetime2       NULL,
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL,
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ChannelConnectionState PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ChannelConnectionState_LastPushCells CHECK (LastPushCells IS NULL OR LastPushCells >= 0),
    CONSTRAINT CK_ChannelConnectionState_LastPullOrders CHECK (LastPullOrders IS NULL OR LastPullOrders >= 0)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelConnectionState_HotelId ON dbo.ChannelConnectionState (HotelId);

-- ChannelRoomMap — Ghép một loại phòng của PMS với một loại phòng trên Hotel Link và số phòng giữ lại không bán trên kênh (MOD-16, M16-F02; A-255).
-- Nguồn: doc/modules/MOD-16_ket-noi-kenh-ban/05_du-lieu.md, 04_F02_*.md; F-16-02. Quy ước chung: A-59, A-60. Không khoá ngoại.
-- Quan hệ một-một hai chiều trong khách sạn. «Không đồng bộ» = KHÔNG có dòng (bỏ ghép thì xoá dòng, nhật ký giữ giá trị cũ). Hotel Link không có gói giá để ghép (BR-M16-147).
CREATE TABLE dbo.ChannelRoomMap (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL,
    RoomTypeId                    int             NOT NULL,
    ChannelRoomCode               nvarchar(100)   NOT NULL, -- RoomId của Hotel Link (chuỗi định danh)
    ChannelRoomName               nvarchar(200)   NOT NULL, -- tên lúc ghép, để đọc được khi chưa lấy lại danh sách
    ReserveRooms                  int             NOT NULL CONSTRAINT DF_ChannelRoomMap_ReserveRooms DEFAULT (0), -- số phòng giữ lại, không đưa lên kênh
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL,
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ChannelRoomMap PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ChannelRoomMap_ChannelRoomCode CHECK (LEN(ChannelRoomCode) > 0 AND ChannelRoomCode = LTRIM(RTRIM(ChannelRoomCode))),
    CONSTRAINT CK_ChannelRoomMap_ReserveRooms CHECK (ReserveRooms >= 0)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelRoomMap_HotelId_RoomTypeId ON dbo.ChannelRoomMap (HotelId, RoomTypeId);
CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelRoomMap_HotelId_ChannelRoomCode ON dbo.ChannelRoomMap (HotelId, ChannelRoomCode);

-- ChannelSyncLog — Nhật ký các lần gọi Hotel Link (MOD-16, M16-F08; A-255). Chỉ THÊM, không sửa; xoá chỉ bằng việc dọn theo hạn lưu (90 ngày).
-- Nguồn: doc/modules/MOD-16_ket-noi-kenh-ban/05_du-lieu.md, 04_F08_*.md; F-16-08. Quy ước chung: A-59, A-60. Enum: EChannelSyncOp, EChannelSyncResult (enums.md). Không khoá ngoại.
-- Một dòng = một LƯỢT việc (không phải một lần gọi HTTP). Lượt tự động thành công mà không có gì để đẩy / không có đơn mới thì KHÔNG ghi (đã có ở ChannelConnectionState), để nhật ký không tràn.
-- RequestPayload / ResponsePayload: dữ liệu gửi nhận đã LƯỢC khoá, mã xác thực và thông tin khách; mỗi cột cắt ở 100.000 ký tự.
CREATE TABLE dbo.ChannelSyncLog (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL,
    Operation                     tinyint         NOT NULL, -- EChannelSyncOp: 1 Push, 2 Receive, 3 Ack, 4 Catalog
    Result                        tinyint         NOT NULL, -- EChannelSyncResult: 1 Success, 2 Failed, 3 Test
    Scope                         nvarchar(200)   NOT NULL, -- khoảng ngày + số loại phòng, hoặc mã đơn kênh
    ItemCount                     int             NOT NULL CONSTRAINT DF_ChannelSyncLog_ItemCount DEFAULT (0), -- số ô, số đơn hoặc số loại phòng
    ErrorCode                     nvarchar(40)    NULL, -- XAC_THUC · TAM_THOI · VINH_VIEN · KHONG_RO
    Message                       nvarchar(500)   NULL,
    RequestPayload                nvarchar(max)   NULL,
    ResponsePayload               nvarchar(max)   NULL,
    DurationMs                    int             NOT NULL CONSTRAINT DF_ChannelSyncLog_DurationMs DEFAULT (0),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = tự động
    CONSTRAINT PK_ChannelSyncLog PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ChannelSyncLog_Operation CHECK (Operation IN (1, 2, 3, 4)),
    CONSTRAINT CK_ChannelSyncLog_Result CHECK (Result IN (1, 2, 3)),
    CONSTRAINT CK_ChannelSyncLog_ItemCount CHECK (ItemCount >= 0)
);
CREATE NONCLUSTERED INDEX IX_ChannelSyncLog_HotelId_CreatedDate ON dbo.ChannelSyncLog (HotelId, CreatedDate DESC);
CREATE NONCLUSTERED INDEX IX_ChannelSyncLog_CreatedDate ON dbo.ChannelSyncLog (CreatedDate); -- việc dọn theo hạn lưu

-- ChannelOrder — Hộp thư đơn nhận từ Hotel Link (MOD-16, M16-F06, M16-F07; A-255). Một dòng = MỘT PHIÊN BẢN của một đơn kênh (mới / sửa / huỷ).
-- Nguồn: doc/modules/MOD-16_ket-noi-kenh-ban/05_du-lieu.md, 04_F06_*.md, 04_F07_*.md; F-16-06, F-16-07. Quy ước chung: A-59, A-60. Enum: EChannelOrderStatus, EChannelNotificationType, EChannelReceivedVia, EChannelAckState. Không khoá ngoại.
-- Chống trùng: (HotelId, ChannelOrderCode, VersionHash) duy nhất. VersionHash = SHA-256 của loại thông báo + nội dung đã chuẩn hoá (Hotel Link không có số phiên bản, BR-M16-085).
-- Khác SRS có chủ đích (A-255): MỘT bảng, các dòng phòng / đêm / dịch vụ thêm nằm trong Content (JSON đã chuẩn hoá, có lược đồ trong mã); không có bảng con ChannelInboxRoom / Night / Extra.
-- Dữ liệu cá nhân: GuestName và phần khách trong Content được làm trống sau 30 ngày kể từ ngày trả phòng (BR-M16-021), đánh dấu PersonalDataClearedAt.
CREATE TABLE dbo.ChannelOrder (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL,
    ChannelOrderCode              nvarchar(100)   NOT NULL, -- BookingId của Hotel Link; bằng Reservation.OnlineCode của đặt phòng đã áp
    OtaReference                  nvarchar(100)   NULL, -- mã đơn trên trang bán (ExtBookingRef)
    SourceName                    nvarchar(100)   NULL, -- tên trang bán (Booking.com, Agoda…)
    NotificationType              tinyint         NOT NULL, -- EChannelNotificationType: 1 New, 2 Modified, 3 Cancelled
    VersionHash                   char(64)        NOT NULL,
    Status                        tinyint         NOT NULL CONSTRAINT DF_ChannelOrder_Status DEFAULT (0), -- EChannelOrderStatus: 0 Pending, 1 Applied, 2 NeedAction, 3 Failed, 4 Handled, 5 TestOnly, 6 Ignored, 7 Superseded
    ReasonCode                    nvarchar(40)    NULL,
    ReasonMessage                 nvarchar(500)   NULL,
    Attempts                      int             NOT NULL CONSTRAINT DF_ChannelOrder_Attempts DEFAULT (0),
    NextAttemptAt                 datetime2       NULL,
    GuestName                     nvarchar(200)   NULL,
    ArrivalDate                   date            NOT NULL,
    DepartureDate                 date            NOT NULL,
    RoomCount                     int             NOT NULL,
    RoomsText                     nvarchar(500)   NULL, -- «Superior Twin, 2 Standard Double» để hiện và tìm ở danh sách
    TotalAmount                   decimal(18, 2)  NOT NULL CONSTRAINT DF_ChannelOrder_TotalAmount DEFAULT (0), -- theo tiền tệ của kênh, chỉ tham khảo
    CurrencyCode                  nvarchar(10)    NOT NULL CONSTRAINT DF_ChannelOrder_CurrencyCode DEFAULT (N'VND'),
    Content                       nvarchar(max)   NOT NULL, -- JSON chuẩn hoá: khách, dòng phòng, giá từng đêm, tiền tham khảo, dịch vụ thêm, ghi chú
    ReceivedAt                    datetime2       NOT NULL,
    ReceivedVia                   tinyint         NOT NULL, -- EChannelReceivedVia: 1 Webhook, 2 Schedule, 3 Manual
    AckState                      tinyint         NOT NULL CONSTRAINT DF_ChannelOrder_AckState DEFAULT (0), -- EChannelAckState: 0 Waiting, 1 Acked, 2 NotNeeded
    AckedAt                       datetime2       NULL,
    ReservationId                 int             NULL, -- đặt phòng đã tạo / sửa / huỷ, hoặc đặt phòng nhân viên chọn khi xử lý tay
    AppliedAt                     datetime2       NULL,
    PersonalDataClearedAt         datetime2       NULL,
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL,
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_ChannelOrder PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ChannelOrder_ChannelOrderCode CHECK (LEN(ChannelOrderCode) > 0 AND ChannelOrderCode = LTRIM(RTRIM(ChannelOrderCode))),
    CONSTRAINT CK_ChannelOrder_NotificationType CHECK (NotificationType IN (1, 2, 3)),
    CONSTRAINT CK_ChannelOrder_Status CHECK (Status BETWEEN 0 AND 7),
    CONSTRAINT CK_ChannelOrder_ReceivedVia CHECK (ReceivedVia IN (1, 2, 3)),
    CONSTRAINT CK_ChannelOrder_AckState CHECK (AckState IN (0, 1, 2)),
    CONSTRAINT CK_ChannelOrder_Dates CHECK (DepartureDate >= ArrivalDate),
    CONSTRAINT CK_ChannelOrder_RoomCount CHECK (RoomCount >= 0)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ChannelOrder_HotelId_Code_Version ON dbo.ChannelOrder (HotelId, ChannelOrderCode, VersionHash);
CREATE NONCLUSTERED INDEX IX_ChannelOrder_HotelId_Status_NextAttemptAt ON dbo.ChannelOrder (HotelId, Status, NextAttemptAt);
CREATE NONCLUSTERED INDEX IX_ChannelOrder_HotelId_ReceivedAt ON dbo.ChannelOrder (HotelId, ReceivedAt DESC);

-- ChannelOrderEvent — Lịch sử xử lý của một đơn kênh (MOD-16; A-255): nhận, áp, vướng, thử lại, báo đã nhận, xử lý tay, bỏ qua. Chỉ THÊM.
-- Nguồn: F-16-06, F-16-07 (khối «Lịch sử xử lý» của hộp chi tiết). Quy ước chung: A-59, A-60. Không khoá ngoại. Không chứa tên, điện thoại, email của khách (BR-M16-021).
CREATE TABLE dbo.ChannelOrderEvent (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL,
    ChannelOrderId                int             NOT NULL,
    Action                        nvarchar(40)    NOT NULL, -- RECEIVED · APPLIED · NEED_ACTION · FAILED · RETRY · OVERBOOK · HANDLED · IGNORED · ACKED · SUPERSEDED
    Note                          nvarchar(500)   NULL, -- kết quả hoặc lý do người dùng nhập
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống
    CONSTRAINT PK_ChannelOrderEvent PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ChannelOrderEvent_Action CHECK (LEN(Action) > 0)
);
CREATE NONCLUSTERED INDEX IX_ChannelOrderEvent_ChannelOrderId ON dbo.ChannelOrderEvent (ChannelOrderId, CreatedDate);

COMMIT TRANSACTION;
GO
SET NOEXEC OFF;
GO
