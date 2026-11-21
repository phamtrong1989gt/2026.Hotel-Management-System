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
