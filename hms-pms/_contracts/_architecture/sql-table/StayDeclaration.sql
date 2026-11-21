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
