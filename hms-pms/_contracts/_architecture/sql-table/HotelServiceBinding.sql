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
