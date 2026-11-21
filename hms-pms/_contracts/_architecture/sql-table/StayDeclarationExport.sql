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
