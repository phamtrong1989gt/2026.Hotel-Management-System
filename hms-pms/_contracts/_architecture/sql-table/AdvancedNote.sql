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
