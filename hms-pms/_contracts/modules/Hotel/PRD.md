---
module: Hotel
modulePrefix: App
dataContext: B
version: 2
bmad_artifact: PRD
format_version: 1
generated: 2026-11-22
generator: /spec-prep
status: reviewed
---

# PRD — Hotel (Khách sạn)

> Đầu vào: `prep-prompt.md` (dev chốt `/sql-interview` 2026-11-22, KHÔNG sửa) · chức năng `_architecture/features/F-02-01-khach-san.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M6, UI-02-01-1…13; R-02-01-1…53) · DDL `_architecture/sql-table/Hotel.sql` (+ `TaxAndServiceCharge.sql`, `Warehouse.sql` chỉ để tạo model + repository) · `_plan/prompts/07-Hotel.md` · `MODULES.md` §9.7, §6 (H1, H3) · README `App.Modules.PMS` mục «Ngữ cảnh khách sạn (H1)».
> `status: reviewed` vì dev đã nói "chốt" cho mọi điểm của prep-prompt; mọi điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`; điểm khung không biểu diễn được gắn `GAP Gn` (báo ở báo cáo bàn giao).
> **v2 (2026-11-22, vòng hai — KHÔNG đổi phạm vi đã chốt):** đồng bộ với H1b (quyết định dev «Bổ sung đường ghi hẹp vào H1», A-86 ◐ — **GAP G2 ĐÃ GIẢI**: `ICrossHotelWriteRepository<T>.AddForNewHotelAsync`, `Hotel` cài `IHotelRoot`; §3, §4, §5.4, §9.3–9.4, §10), kết quả `dotnet test App.Tests.PMS` 472/472 + review bảo mật H1b độc lập 0 chặn (điều phối tự kiểm), và các quyết định dev cho câu hỏi vòng một (Q2–Q5; §10 «Quyết định của dev», checklist cuối PRD). Còn `[NEEDS CONFIRMATION]` thật sự: collation A-60, VW-07, QP-5.
> Mẫu cùng khuôn đã qua lint để đối chiếu cấu trúc: `PaymentMethod` (#6), `ComplaintCategory` (#5). KHÁC hẳn: module nghiệp vụ đầu tiên có giao dịch NHIỀU BẢNG (K77), hạ tầng mở khoá H1 (`IHotelResolver` thật + H3 tối thiểu), form ≈ 32 ô, quyền riêng (`Create`, `ChannelSync`), KHÔNG Xoá / Nhập.
> Phạm vi lượt này (dev chốt 2026-11-22, lệch kế hoạch `MODULES.md` §9.7): CÓ F-02-01 trọn (M1 · M2 · M3 CHỈ tab 1 · M4 · M5 · M6) + `IHotelResolver` THẬT + H3 `IEventPublisher` / `IEventHandler` tối thiểu. HOÃN: F-02-14 Kiểm tra sẵn sàng · F-02-15 Sao chép danh mục · hai nút tương ứng ở tab 1 · tab 2–7 · chưa tạo `TimeSystem` (EV-18 chưa có bên nhận — MOD-11 #24).

## 0. Executive Summary

- **Mục đích module:** quản lý danh sách khách sạn của công ty và thông tin chung của từng khách sạn: liên hệ + pháp lý, giờ chuẩn nhận / trả phòng, phút ân hạn, mười ba tham số vận hành, công tắc kết nối kênh bán, mức thuế phí mặc định (F-02-01 "Mục tiêu"). Thêm khách sạn (K77, hành động nhật ký `CreateHotel`) là điểm khởi đầu cấu hình một khách sạn mới.
- **Stakeholders:** Quản trị viên (thêm / sửa khách sạn; luồng phẳng D12) · SSO / lõi (`adm.Department` — mỗi khách sạn ứng với MỘT đơn vị) · H1 (`IHotelResolver` đọc `Hotel.DepartmentMappingId`) · module Thời gian hệ thống MOD-11 (nhận EV-18, HOÃN) · mọi module theo khách sạn (đọc cột công bố qua VW-07 — ngoài lượt này).
- **Giá trị:** một nơi duy nhất khai báo khách sạn + tham số vận hành; K77 tạo trọn bộ khởi đầu (khách sạn, ba mức thuế phí, Kho chính, EV-18) trong MỘT giao dịch; và MỞ KHOÁ phạm vi khách sạn của H1 cho 42 module có `HotelId`.
- **Độ phức tạp:** Complex về hành vi — 1 entity gốc (38 cột nghiệp vụ + kiểm toán, 2 cờ do action riêng ghi), giao dịch 4 bảng (Hotel + TaxAndServiceCharge + Warehouse + sự kiện), 53 quy tắc, 6 hộp màn hình, 10 action, 2 quyền riêng.
- **Rủi ro chính:** (1) K77 ghi bản ghi con cho khách sạn MỚI — **GAP G2 ĐÃ GIẢI** (H1b, A-86 ◐): dùng ĐÚNG đường `AddForNewHotelAsync`, kèm CHECKLIST 7 điều của reviewer nằm NGOÀI tầm H1 (§10); lệch một điều ⇒ mất cô lập hoặc bản ghi con mồ côi; (2) **GAP G4 — DC-12 đếm 75 bảng (2026-12-03; 70 bảng lúc sinh) theo `HotelId` của khách sạn đang sửa**, ngoài bộ lọc phạm vi — dev chọn bộ đọc đếm ở `Persistence` dùng kết nối RIÊNG, danh sách bảng tạm suy từ DDL (QP-5 chờ dev); (3) `Create` riêng không đi qua bảng R67 (GAP G1) và `default: deny` không biểu diễn được (G3) — dev chấp nhận, ghi nợ; (4) `IHotelResolver` thật nằm trên đường đi của MỌI request có `RoleCode` — cache sai ⇒ chặn nhầm cả hệ thống; hai khách sạn cùng một đơn vị ⇒ MẤT CÔ LẬP (UNIQUE `DepartmentMappingId` + kiểm ở K77).
- **Ngoài phạm vi:** F-02-14, F-02-15, tab 2–7, `TimeSystem` / nhận EV-18 (MOD-11), `NotificationTemplate` / `NotificationRule` (MOD-14), `EventOutbox` / `EventInbox` (A-55 chờ lõi), VW-07 công bố cột, ô nhập `ReservationRetentionYears` (OQ-M02-035), Xoá / Nhập Excel / bật-tắt hàng loạt (R-02-01-36), UI/UX nâng cao (Bước 1b HOÃN — nợ `ui-debt`).

## 1. Mục đích

Quản trị viên xem danh sách MỌI khách sạn (kể cả Ngừng sử dụng), thêm khách sạn mới gắn với một đơn vị đã có ở SSO, sửa thông tin chung / giờ chuẩn / tham số vận hành / mức thuế phí mặc định, Ngừng sử dụng (kèm cảnh báo số bản ghi tham chiếu) và bật lại, bật / tắt kết nối kênh bán kèm lý do. `Hotel` là dữ liệu CHUNG toàn công ty — KHÔNG có cột `HotelId` (R-02-01-48, A-10). Khách sạn KHÔNG bị xoá (R-02-01-36).

> Lưu ý nền: khách sạn ↔ đơn vị nối bằng `Hotel.DepartmentMappingId` = `adm.Department.Id` (A-83, thay A-57 mục 1); `HotelId` của MỌI request về sau suy từ cột này qua `IHotelResolver` (R-02-01-6). Hotel là entity nối giữa lõi và toàn bộ phạm vi khách sạn nên bản cài `IHotelResolver` là việc của module này.

## 2. Schema attributes (vocabulary)

```yaml
audit: standard            # CreatedDate, CreatedUser, UpdatedDate, UpdatedUser (R-02-01-49, A-59)
naturalKey: (không dùng shorthand Code)   # Code = mã đơn vị lõi, không theo ^[a-z0-9-]+$ — xem §10
permission: custom         # Index · Detail · Edit · Export · Create (riêng) · ChannelSync (nhạy cảm) — xem §7
volume: small              # vài chục khách sạn (≪ 5000); KHÔNG categoryData lượt này (§11)
crud: custom               # SearchPaged + Count + GetById + CreateHotel (K77) + Edit + ChannelSync + Export; KHÔNG Delete / Import / hàng loạt
```

**Auto-extras** (`vocabulary.crud.autoExtras`): `GetByCode` KHÔNG sinh — không nơi nào tra khách sạn theo Code (liên kết theo `Id` / `DepartmentMappingId`) `[AI-PROPOSED]`; `Edit{Entity}StatusCommand` KHÔNG sinh — `Status` là bit đi cùng form sửa; bật / tắt kết nối kênh bán là action riêng `ChannelSync` (5.6).

## 3. SQL DDL

**Bảng sở hữu:** `Hotel` · Nguồn DDL: `{app_contracts}/_architecture/sql-table/Hotel.sql` (bản chép rút gọn dưới đây chỉ để đọc — nguồn sự thật là tệp bảng, rules.md A3; bỏ chú thích từng cột).

```sql
CREATE TABLE dbo.Hotel (
    Id int IDENTITY(1,1) NOT NULL,
    Code nvarchar(50) NOT NULL,                  -- = mã adm.Department (A-57)
    DepartmentMappingId int NOT NULL,            -- = adm.Department.Id, KHÔNG khoá ngoại (A-83)
    Name nvarchar(200) NOT NULL,
    TaxCode nvarchar(50) NOT NULL,
    Address nvarchar(1000) NULL, Phone nvarchar(20) NULL, Email nvarchar(100) NULL, Fax nvarchar(100) NULL,
    CompanyName nvarchar(200) NULL, CompanyReportTitle1 nvarchar(200) NULL, CompanyReportTitle2 nvarchar(200) NULL, Logo nvarchar(200) NULL /* cũ — 2026-12-21 */, LogoImage nvarchar(max) NULL /* ảnh logo nhúng PNG/JPEG, R-02-01-9 */,
    SettingCheckInTime varchar(10) NOT NULL, SettingCheckOutTime varchar(10) NOT NULL,   -- HH:mm, KHÔNG mặc định
    MinutesBlock int NOT NULL DEFAULT (10),
    MaxRoomsPerReservation int NOT NULL DEFAULT (100), BatchChunkSize int NOT NULL DEFAULT (50),
    GateCheckTimeoutSeconds int NOT NULL DEFAULT (15), GuestImportFileRetentionHours int NOT NULL DEFAULT (24),
    OverbookingLimit int NULL, CleaningBufferMinutes int NOT NULL DEFAULT (0), ResetHousekeepingOnDayClose bit NOT NULL DEFAULT (1),
    CompensationRequiresComplaint bit NULL DEFAULT (0), ReopenDayWithinHours int NULL DEFAULT (0), GateRunTimeoutSeconds int NULL DEFAULT (60),
    DataScanMaxDays int NULL DEFAULT (31), CheckInUndoWithinMinutes int NULL DEFAULT (15), BookingTerms nvarchar(2000) NULL,
    ReservationRetentionYears int NULL DEFAULT (10),
    ChannelSyncEnabled bit NULL DEFAULT (0), ChannelSyncChangedAt datetime2 NULL,
    DefaultServiceCharge decimal(5,3) NULL, DefaultTaxRate decimal(5,3) NULL,       -- không DEFAULT: mã đặt 5 / 10 khi K77
    Status bit NOT NULL DEFAULT (1),
    CreatedDate datetime2 NOT NULL, CreatedUser int NOT NULL, UpdatedDate datetime2 NULL, UpdatedUser int NULL,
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
```

> Chỉ mục duy nhất là chỉ mục THƯỜNG, không lọc theo `Status`; so hoa thường theo collation CSDL (A-60) — "ks1" trùng "KS1" và khách sạn Ngừng sử dụng vẫn giữ chỗ (R-02-01-1, R-02-01-2). KHÔNG có cột `HotelId`, KHÔNG cột múi giờ, KHÔNG bốn cột `*ServiceId` (dịch vụ cấu hình nằm ở `HotelServiceBinding`, R-02-01-10).

### Bảng dùng chung (tự tạo nếu thiếu)

| Entity | Vai trò | Nguồn DDL | Tạo | Dùng để |
|---|---|---|---|---|
| `TaxAndServiceCharge` | `(doc-ghi, external)` — MOD-02 F13 sở hữu | `{app_contracts}/_architecture/sql-table/TaxAndServiceCharge.sql` | **model + repository** CHƯA CÓ ⇒ /developer TẠO theo B2 (IHotelScoped + `HotelScopedRepository<T,TRepo>`; enum `ETaxServiceChargeType` inline — R64); KHÔNG controller / dịch vụ / DTO. TÊN TỆP CỨNG (gate H1b): `Persistence/TaxAndServiceChargeRepository.cs` với `protected override bool AllowNewHotelWrites => true;`, giao diện `ITaxAndServiceChargeRepository` khai thêm `ICrossHotelWriteRepository<TaxAndServiceCharge>` (K77 ghi) và `ICrossHotelReadRepository<TaxAndServiceCharge>` (hai ô mức mặc định đọc chéo) | (a) K77 GHI ba dòng của khách sạn MỚI: `Type` Tax `Percentage` 8 · Tax 10 · ServiceCharge 5, `Status` true (R-02-01-31); (b) ĐỌC các dòng `Percentage` đang Sử dụng của khách sạn ĐANG MỞ cho hai ô chọn mức mặc định (R-02-01-45). Duy nhất `(HotelId, Type, Percentage)`. KHÔNG dán DDL; KHÔNG sửa DDL. |
| `Warehouse` | `(doc-ghi, external)` — MOD-02 F16 sở hữu | `{app_contracts}/_architecture/sql-table/Warehouse.sql` | **model + repository** CHƯA CÓ ⇒ /developer TẠO theo B2 (IHotelScoped + `HotelScopedRepository<T,TRepo>`); KHÔNG controller / dịch vụ / DTO. TÊN TỆP CỨNG (gate H1b): `Persistence/WarehouseRepository.cs` với `protected override bool AllowNewHotelWrites => true;`, giao diện `IWarehouseRepository` khai thêm `ICrossHotelWriteRepository<Warehouse>` | K77 GHI đúng MỘT dòng Kho chính: `Code` `KHO_CHINH`, `Name` "Kho chính", `IsActive` true (R-02-01-32). Duy nhất `(HotelId, Code)` và `(HotelId, Name)`. KHÔNG dán DDL; KHÔNG sửa DDL. |
| `adm.Department` | `(lookup, external)` lõi — CHỈ ĐỌC | không thuộc `sql-table/` (bảng lõi đồng bộ từ SSO) | không (lõi) | chọn và kiểm đơn vị khi thêm / đổi Code: mã khác rỗng, `Status` true, KHÔNG lọc `AppId` (R-02-01-4). PMS KHÔNG ghi. |
| `ApplicationUser` | `(lookup, external)` Core | — | không (lõi) | cột kiểm toán `CreatedUser` / `UpdatedUser` — gắn tên qua dịch vụ ánh xạ người dùng của lõi. |
| `Customer`, `Product`, `Service`, `Unit` | `(chi-doc)` — module khác sở hữu | `sql-table/{Entity}.sql` | model + repository ĐÃ CÓ (`entity-reuse-check --prompt` 2026-11-22: 4 ĐỦ ⇒ dùng nguyên, KHÔNG sửa) | KHÔNG dùng lượt này: DC-12 đếm bằng TRUY VẤN, không cần model của module khác (prep-prompt). `Unit` không có `HotelId` nên không thuộc DC-12. |
| 13 bảng còn lại của prompt (Floor, HotelServiceBinding, NotificationRule, NotificationTemplate, Partner, ProductsService, Room, RoomBlock, RoomType, ServiceType, TimeSystem, Transaction, Zone) | `(chi-doc / doc-ghi)` module khác | `sql-table/{Entity}.sql` | KHÔNG TẠO lượt này — chỉ cần cho F-02-14 / F-02-15 (HOÃN) và cho đếm DC-12 (truy vấn, không model) | `entity-reuse-check` sau sinh vẫn báo 13 bảng này «CHƯA CÓ» — KỲ VỌNG, không phải lỗi. |

## 4. Entity tree

```
Hotel (root, IAggregateRoot, IHotelRoot)          — no children (single-entity); module = controller = entity = Hotel; KHÔNG HotelId ⇒ KHÔNG IHotelScoped; `IHotelRoot { int Id }` = marker H1b (CHỈ entity này); Id IDENTITY
├── (ghi, external) TaxAndServiceCharge@Main      — IHotelScoped: K77 sao 3 mức; đọc mức Sử dụng cho hai ô mặc định
├── (ghi, external) Warehouse@Main                — IHotelScoped: K77 tạo Kho chính KHO_CHINH
└── (đọc) adm.Department (lõi)                    — chọn / kiểm đơn vị theo mã; DepartmentMappingId = Department.Id
```

**Atomic API scopes:**
- CreateHotel (K77) → MỘT giao dịch (`ITransactionExecutor`): INSERT `Hotel` → SaveChanges (Id IDENTITY) → `AddForNewHotelAsync` ×4 (3 `TaxAndServiceCharge` + 1 `Warehouse`) → SaveChanges → EV-18 + nhật ký `CreateHotel` → commit; lỗi ở bất kỳ phần nào ⇒ không tạo gì (R-02-01-30; §10)
- Edit → UPDATE `Hotel` (+ nhật ký MỘT dòng mỗi trường đổi); `Status` true → false: xem 9.7, 9.8
- ChannelSync → UPDATE `ChannelSyncEnabled` + `ChannelSyncChangedAt` + `UpdatedDate` + `UpdatedUser` (+ nhật ký mỗi trường đổi, kèm lý do) (R-02-01-42)
- KHÔNG Delete (R-02-01-36), KHÔNG Import, KHÔNG bật-tắt hàng loạt

## 5. Functions / Endpoints

**Quick nav:** [SearchPaged](#51-searchpaged) · [Count](#52-count) · [GetById](#53-getbyid) · [CreateHotel ⭐](#54-createhotel) · [Edit ⭐](#55-edit) · [ChannelSync ⭐](#56-channelsync) · [CountReferences ⭐](#57-countreferences) · [SearchDepartments](#58-searchdepartments) · [GetDefaultRateOptions](#59-getdefaultrateoptions) · [Export ⭐](#510-export)

---

### 5.1 SearchPaged
**`GET /api/main/Hotel/SearchPaged`** · Permission: Index

**Input fields:**
| Field | Type | Required | Default | Note |
|---|---|---|---|---|
| PageIndex | int | no | 1 | 1-based |
| PageSize | int | no | **50** (R-02-01-51) | tối đa **100** (`listStandard.pageSize`, R83 LS8) |
| SortBy / SortType | string | no | `Code` / tăng dần | cho phép sắp theo: Code, Name, TaxCode, Address, Phone, Email, Status, CreatedDate, UpdatedDate |
| Code · Name · TaxCode · Phone · Email | string | no | — | tìm chứa, không phân biệt hoa thường (ô tìm ở TIÊU ĐỀ CỘT — UI-02-01-2) |
| Status | bool | no | — | lọc Sử dụng / Ngừng sử dụng (ô ở cột Trạng thái + hàng chip, xem 5.2) |

**Business behavior — Filter:** năm cột tìm được = đúng năm cột mà "ô tìm nhanh" của SRS quét (R-02-01-51); Địa chỉ KHÔNG tìm; KHÔNG ô tìm nhanh riêng (luật L4) — UI-02-01-2 đã duyệt.
**Business behavior — Sort:** mặc định `Code` tăng dần (R-02-01-51; thứ tự mặc định chung module OQ-M02-022 mở); `SortBy` không hợp lệ ⇒ rơi về mặc định, không báo lỗi.
**Business behavior — Phạm vi:** trả MỌI khách sạn kể cả Ngừng sử dụng; controller KHÔNG lọc theo khách sạn của vai trò (R-02-01-48, R-02-01-39, D12).

**Outcomes:** danh sách phân trang kèm tổng số dòng. Cột lưới: STT · Mã · Tên · Mã số thuế · Địa chỉ · Điện thoại · Email · Trạng thái (+ Ngày tạo, Ngày sửa ẩn mặc định).
**Edge cases:** [9.15](#915-xuất-excel-theo-bộ-lọc-và-theo-dòng-đã-chọn)

---

### 5.2 Count
**`GET /api/main/Hotel/Count`** · Permission: Index

Nuôi HÀNG CHIP TRẠNG THÁI (Tất cả · Sử dụng · Ngừng sử dụng, kèm số đếm). Cột chip = `Status` (bit sử dụng / không sử dụng) ⇒ chip CHỌN ĐƠN; đếm theo bộ lọc hiện có TRỪ cột chip và phân trang. **Outcomes:** danh sách `{giá trị, số lượng}` cho hai giá trị.

---

### 5.3 GetById
**`GET /api/main/Hotel/GetById/{id}`** · Permission: Detail

**Input:** `id` (int). **Business behavior:** nạp lại bản ghi MỚI NHẤT theo `Id` trước khi mở hộp khách sạn; không còn ⇒ "Dữ liệu không tồn tại" (F-02-01 luồng Sửa bước 1). Không nhúng danh sách con (R88).
**Outcomes:** `HotelDTO` đủ cột tab 1, kể cả `ChannelSyncEnabled` / `ChannelSyncChangedAt` (dải tóm tắt + công tắc) và `UpdatedDate` + tên người sửa (dải "Sửa lần cuối").

---

### 5.4 CreateHotel ⭐ (K77)
**`POST /api/main/Hotel/CreateHotel`** · Permission: **Create** (riêng; xem GAP G1 — tên action khác `Create` để khỏi bị bảng R67 ép về `Edit`)

**Input fields (`CreateHotelCommand`):**
| Field | Type | Required | Default | Note |
|---|---|---|---|---|
| Code | string | **có** | — | ≤ 50; bỏ khoảng trắng đầu/cuối; = mã đơn vị chọn ở ô «Đơn vị / Mã» (R-02-01-1, 4) |
| Name | string | **có** | điền sẵn từ tên đơn vị | ≤ 200 (R-02-01-2) |
| TaxCode | string | **có** | — | ≤ 50; cảnh báo mềm (R-02-01-7) |
| Address · Phone · Email · Fax | string | không | — | ≤ 1000 · 20 · 100 · 100 (R-02-01-8); Email / Phone sai dạng ⇒ cảnh báo mềm |
| CompanyName · CompanyReportTitle1 · CompanyReportTitle2 | string | không | — | ≤ 200 mỗi ô (R-02-01-8) |
| LogoImage (cột `Logo` đường dẫn là CŨ, giao diện không nhập) | string | không | — | ảnh nhúng `data:image/png;base64,…` hoặc `data:image/jpeg;base64,…`, ≤ 100.000 ký tự (≈ 75 KB); chỉ ở chi tiết, không ở danh sách (R-02-01-9; OQ-M02-009 đóng 2026-12-21) |
| SettingCheckInTime · SettingCheckOutTime | string | **có** | trống | `HH:mm` 00:00–23:59 (R-02-01-10) |
| MinutesBlock | int | **có** | 10 | 0–60 (R-02-01-12) |
| MaxRoomsPerReservation · BatchChunkSize · GateCheckTimeoutSeconds · GuestImportFileRetentionHours · CleaningBufferMinutes | int? | không | 100 · 50 · 15 · 24 · 0 | 1–500 · 10–100 · 5–120 · 1–72 · 0–240; **trống ⇒ máy chủ lưu mặc định** (R-02-01-13, 14) |
| OverbookingLimit | int? | không | trống = không giới hạn | 0–9999 (R-02-01-15) |
| ResetHousekeepingOnDayClose | bool? | không | Bật | trống ⇒ Bật (R-02-01-16) |
| CompensationRequiresComplaint | bool? | không | Tắt | trống đọc là Tắt (R-02-01-17) |
| ReopenDayWithinHours · GateRunTimeoutSeconds · DataScanMaxDays · CheckInUndoWithinMinutes | int? | không | 0 · 60 · 31 · 15 | 0–8760 (trống = không giới hạn) · 5–295 (≥ GateCheckTimeoutSeconds) · 1–366 · 1–1440 (R-02-01-18…21) |
| BookingTerms | string? | không | trống | ≤ 2000 tính cả xuống dòng (R-02-01-22) |
| ReservationRetentionYears | int? | không | 10 | 1–50; CHƯA có ô giao diện (R-02-01-23) |
| InitialBusinessDate | DateTime | **có** | hôm nay UTC+7 | KHÔNG phải cột Hotel; chuyển cho MOD-11 qua EV-18 (R-02-01-27) |
| ConfirmWarnings | bool | không | false | cờ xác nhận cảnh báo mềm — KHÔNG lưu (R-02-01-53) |

KHÔNG nhận: `Status` (máy chủ đặt true), `DefaultServiceCharge` / `DefaultTaxRate` (máy chủ đặt 5 / 10), `ChannelSyncEnabled` / `ChannelSyncChangedAt` (R-02-01-30, 31, 40).

**Business behavior (numbered):**
1. Bỏ khoảng trắng đầu/cuối Code + Name; kiểm bắt buộc / độ dài / miền giá trị / `HH:mm` / chéo `GateRunTimeoutSeconds ≥ GateCheckTimeoutSeconds` (so theo giá trị hiệu lực — R-02-01-19); lỗi hiện dưới đúng ô, không ghi.
2. Kiểm `Code` trùng / `Name` trùng (kể cả khách sạn Ngừng sử dụng) ⇒ lỗi dưới đúng ô, `Field` = Code / Name (R-02-01-3).
3. Kiểm đơn vị: đúng MỘT `adm.Department` mang mã `Code`, mã khác rỗng, `Status` true, CHƯA có khách sạn nào giữ `DepartmentMappingId` = Id đơn vị đó; không có ⇒ "Chưa có đơn vị mang mã này ở SSO — hãy tạo đơn vị rồi chờ đồng bộ" (R-02-01-4; câu chữ `[AI-PROPOSED]`).
4. Kiểm ngày hệ thống bắt đầu: lấy phần ngày theo UTC+7; > ngày đồng hồ UTC+7 cộng một ngày ⇒ CHẶN "Ngày hệ thống bắt đầu [N] lớn hơn ngày hiện tại cộng một ngày [C cộng một]."; < 2000-01-01 ⇒ CHẶN "Ngày hệ thống bắt đầu [N] trước 2000-01-01." (không hiện cảnh báo lùi) (R-02-01-27, 28).
5. Cảnh báo mềm: MST (bỏ khoảng trắng và gạch nối mà không đủ 10 hoặc 13 chữ số), Email sai dạng, Điện thoại sai dạng, ngày lùi > 31 ngày so với hôm nay (và không trước 2000-01-01) — `ConfirmWarnings` ≠ true ⇒ TỪ CHỐI, trả danh sách cảnh báo (9.6).
6. Ghi MỘT giao dịch ngoài cùng (`ITransactionExecutor.ExecuteInTransactionAsync`; KHÔNG savepoint / giao dịch lồng), theo mẫu H1b trong README PMS: `AddAsync(hotel)` (Status true, `DepartmentMappingId` = Id đơn vị, `CreatedDate` / `CreatedUser`; `Id` do CSDL cấp) → `SaveChangesAsync` → `AddForNewHotelAsync(hotel, …)` ×3 `TaxAndServiceCharge` (Tax 8 · Tax 10 · ServiceCharge 5, Status true) → `AddForNewHotelAsync(hotel, …)` Kho chính `Warehouse` (`KHO_CHINH`) → đặt `DefaultServiceCharge` 5 / `DefaultTaxRate` 10 → `SaveChangesAsync` → phát EV-18 (HotelId + InitialBusinessDate) qua `IEventPublisher` → nhật ký `CreateHotel` (CÙNG giao dịch, R68) → commit. Lỗi ở bất kỳ phần nào ⇒ rollback toàn bộ, không tạo gì (R-02-01-30, 31, 32, 33). Bản ghi con KHÔNG nhận Id tham chiếu từ client — chỉ khoá do máy chủ tạo (`KHO_CHINH`, mức mặc định).
7. Sau khi ghi: xoá bộ nhớ đệm `IHotelResolver` của đơn vị khách sạn mới (§10).

**Outcomes:**
- Thành công: `HotelDTO` của khách sạn vừa tạo (`Id`, `Status` true); giao diện chuyển sang M3 trên khách sạn đó, toast "Đã thêm khách sạn".
- Lỗi: thông điệp tiếng Việt dưới đúng ô, KHÔNG tạo gì.
- Không có khoá chống lặp `RequestId`: bấm đúp không tạo hai khách sạn vì `Code` + `Name` duy nhất (R-02-01-52).

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng) · [9.2](#92-đơn-vị-không-có-hoặc-đã-gắn-khách-sạn) · [9.3](#93-k77-lỗi-giữa-chừng) · [9.4](#94-k77-ghi-bản-ghi-con-cho-khách-sạn-mới-đã-giải-h1b) · [9.5](#95-ngày-hệ-thống-bắt-đầu) · [9.6](#96-cảnh-báo-mềm)

---

### 5.5 Edit ⭐
**`PUT /api/main/Hotel/Edit`** · Permission: Edit

**Input fields (`EditHotelCommand`):** `Id` + MỌI trường của 5.4 TRỪ `InitialBusinessDate`, CỘNG: `DefaultServiceCharge` (decimal?, 0–100), `DefaultTaxRate` (decimal?, chỉ 0 / 5 / 8 / 10), **`Status` (bool? + [Required])**, `ConfirmWarnings` (bool, false), `ConfirmDeactivate` (bool, false). KHÔNG nhận `ChannelSyncEnabled` / `ChannelSyncChangedAt` (máy chủ bỏ qua nếu gửi thẳng — R-02-01-40).

**Business behavior (numbered):**
1. Nạp bản ghi theo `Id`; không còn ⇒ "Dữ liệu không tồn tại".
1a. **Khoá lạc quan (A-142 — dev chốt theo đề xuất reviewer 2026-12-03):** `ExpectedUpdatedDate` (`DateTime?` + [Required]) = `UpdatedDate ?? CreatedDate` lúc mở hộp; thiếu ⇒ "Thiếu mốc thời gian của bản ghi — hãy tải lại rồi làm lại"; lệch ⇒ ERR-STATE "Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại" (Field `ExpectedUpdatedDate`), KHÔNG ghi, giao diện nạp lại bản ghi. Ghi `UpdatedDate = CatalogEditStamp.Next(...)` (luôn tăng); `UpdatedDate` là concurrency token (ghi chen ⇒ cùng ERR-STATE). `ChannelSync` cũng đẩy mốc. `ResetHousekeepingOnDayClose` bắt buộc ở lệnh Sửa (bool? + [Required]).
2. Kiểm như 5.4 bước 1–3 (loại trừ chính bản ghi; kiểm đơn vị CHỈ khi `Code` đổi) — KHÔNG có `InitialBusinessDate`, KHÔNG bước EV-18 (R-02-01-27).
3. `Status` thiếu (null) ⇒ từ chối; KHÔNG mặc định `true` (khách sạn Ngừng sử dụng không bị bật lại lặng lẽ).
4. Đổi `Code` ⇒ kiểm lại như R-02-01-4, cập nhật `DepartmentMappingId` theo đơn vị mới, là cảnh báo mềm (R-02-01-5; ép ở máy chủ `[AI-PROPOSED]`); xoá cache resolver của đơn vị cũ + mới.
5. `Status` true → false: (a) `ChannelSyncEnabled` = true ⇒ CHẶN "Hãy tắt kết nối kênh bán trước khi ngừng sử dụng khách sạn", không ghi (R-02-01-38); (b) đếm DC-12 (5.7): tổng > 0 mà `ConfirmDeactivate` ≠ true ⇒ TỪ CHỐI kèm số theo từng bảng; (c) ngược lại ghi, KHÔNG phát sự kiện (R-02-01-36, 37). `Status` false → true: ghi, không điều kiện.
6. `DefaultServiceCharge` / `DefaultTaxRate`: khác null ⇒ phải là mức `Status` true đúng `Type` của `TaxAndServiceCharge` CÙNG khách sạn đang sửa, ngoài ra "Chọn mức đang Sử dụng của khách sạn này"; `DefaultTaxRate` ∉ {0, 5, 8, 10} ⇒ "Thuế suất chỉ nhận 0, 5, 8 hoặc 10" (R-02-01-45, 46). Giá trị ĐỔI sang một mức ⇒ kiểm LẠI «mức còn, đang Sử dụng, đúng loại» TRONG giao dịch ghi SERIALIZABLE ngay trước khi ghi (A-145, dev chốt 2026-12-03 — ảnh hưởng tiền; F-02-13 Sửa / Xoá cũng đọc mặc định của Hotel trong giao dịch SERIALIZABLE): mức bị tắt / xoá chen giữa ⇒ cùng câu dưới đúng ô, KHÔNG ghi; chen nhau ⇒ một bên chờ hoặc nạn nhân bế tắc 1205 ⇒ ConcurrentWrite. Không đổi mức ⇒ giao dịch ghi giữ mức cô lập mặc định.
7. Cảnh báo mềm như 5.4 bước 5 (trừ ngày lùi) cộng đổi Code.
8. Ghi, điền `UpdatedDate` / `UpdatedUser`; nhật ký adm.Log MỘT dòng mỗi trường đổi, `Action` = "trường: cũ → mới" (R-02-01-26, A-67). Giá trị mới của tham số vận hành chỉ áp cho thao tác sau lúc lưu (R-02-01-25).

**Outcomes:** `HotelDTO` mới nhất; toast "Đã lưu khách sạn". **Edge cases:** [9.3](#93-k77-lỗi-giữa-chừng) · [9.6](#96-cảnh-báo-mềm) · [9.7](#97-đổi-code-khách-sạn-đã-có) · [9.8](#98-ngừng-sử-dụng-khi-kết-nối-kênh-bán-đang-bật) · [9.9](#99-ngừng-sử-dụng-khi-còn-tham-chiếu) · [9.10](#910-mở-hoặc-sửa-khách-sạn-không-còn) · [9.12](#912-mức-thuế-phí-mặc-định-ngoài-danh-sách) · [9.13](#913-gaterun--gatecheck-và-ô-trống-của-cột-not-null-có-default)

---

### 5.6 ChannelSync ⭐
**`POST /api/main/Hotel/ChannelSync`** · Permission: **ChannelSync** (nhạy cảm, tách người làm — R-02-01-44; `default: deny` chưa biểu diễn được, GAP G3)

**Input fields (`HotelChannelSyncCommand`):** `Id` · `ChannelSyncEnabled` (bool? + [Required] — giá trị MỚI) · `ChannelSyncReason` (string, 1–500 ký tự sau khi bỏ khoảng trắng đầu/cuối) · `ExpectedUpdatedDate` (DateTime? + [Required] — mốc của bản hộp Sửa đang hiện, A-143).

**Business behavior:**
1. Nạp khách sạn; không còn ⇒ "Dữ liệu không tồn tại". Chỉ dùng được khi khách sạn đã có `Id` (khi thêm công tắc khoá Tắt — R-02-01-40).
2. Lý do trống / quá 500 ký tự ⇒ từ chối, kể cả gọi thẳng API (REASON_REQUIRED, R-02-01-41).
2a. **Khoá lạc quan (A-143 — dev chốt theo đề xuất reviewer 2026-12-03):** sau khi nạp, TRƯỚC bước 3–4: `ExpectedUpdatedDate` thiếu ⇒ "Thiếu mốc thời gian của bản ghi — hãy tải lại rồi làm lại"; lệch `UpdatedDate ?? CreatedDate` (`CatalogEditStamp.Matches`) ⇒ "Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại"; cả hai kèm `Field = ExpectedUpdatedDate` (ERR-STATE), KHÔNG ghi (kể cả khi giá trị bằng hiện có). Ghi chen sau bước so mốc ⇒ concurrency token ⇒ cùng ERR-STATE. Giao diện: ERR-STATE ⇒ đóng M6 + nạp lại; thành công ⇒ đổ lại form theo bản mới (mốc mới) — form đã sửa chưa lưu thì hỏi «Bỏ thay đổi chưa lưu?» trước khi mở M6 (decisions #22).
3. Giá trị mới KHÁC giá trị hiện có (cột trống đọc là Tắt): MỘT giao dịch ghi `ChannelSyncEnabled`, `ChannelSyncChangedAt` = thời điểm hiện tại GIỜ VIỆT NAM (mỗi lần đổi một lần, cả bật lẫn tắt), `UpdatedDate`, `UpdatedUser`; nhật ký MỘT dòng cho MỖI trường đổi (`ChannelSyncEnabled`, `ChannelSyncChangedAt`), `Action` "trường: cũ → mới", kèm lý do (R-02-01-42, A-67).
4. Giá trị BẰNG giá trị hiện có ⇒ thành công, không ghi, không nhật ký, không đổi `ChannelSyncChangedAt` (NO_CHANGE) `[AI-PROPOSED: thành công]`.
5. KHÔNG gọi module nào, KHÔNG sửa / xoá / phát sự kiện về dữ liệu đã có, KHÔNG lưu mã / thông tin kết nối nhà cung cấp kênh bán (R-02-01-43). Khách sạn Ngừng sử dụng: CHỈ được TẮT (OQ-M02-040) — BẬT ⇒ từ chối dưới ô `ChannelSyncEnabled` «Khách sạn đang Ngừng sử dụng — chỉ được tắt kết nối kênh bán, hãy bật lại khách sạn trước», không ghi, không nhật ký (A-145, dev chốt 2026-12-03); giao diện khoá chiều Bật (công tắc khoá khi khách sạn Ngừng mà kênh đang Tắt).

**Outcomes:** `HotelDTO` mới nhất; toast "Đã bật kết nối kênh bán" / "Đã tắt kết nối kênh bán". Đóng hộp M6 thì công tắc về giá trị cũ, không gọi hàm này. **Edge cases:** [9.11](#911-bật--tắt-kết-nối-kênh-bán)

---

### 5.7 CountReferences ⭐
**`GET /api/main/Hotel/CountReferences/{id}`** · Permission: Index `[AI-PROPOSED]` (đọc nông; cùng tiền lệ PaymentMethod)

**Why exist:** DC-12 phải gọi được TRƯỚC thao tác ghi để cảnh báo (R-02-01-37); `Edit` vẫn tự đếm lại ở máy chủ.
**Business behavior:** đếm theo `HotelId = {id}` trên MỌI bảng `sql-table/` mang cột `HotelId` (trừ chính `Hotel`) — **75 bảng** (đếm lại 2026-12-03 — danh sách chuẩn = `HotelReferenceTables.cs`; danh sách liệt kê sau đây là bản 70 bảng ngày 2026-11-22, thiếu AdvancedNote · BookingStatus · ComplaintCategory · GuestClass · Payment · Unit): `BatchOperation`, `CommandRequest`, `Complaint`, `Customer`, `CustomerChannelConsent`, `EInvoice*` (11), `Floor`, `FolioPageInfo`, `FolioSetting`, `HotelServiceBinding`, `NightAuditLog`, `Notification*` (8 trong đó mẫu / quy tắc chung `HotelId` trống KHÔNG tính), `Partner`, `PartnerGroup`, `PartnerReceipt`, `PartnerReceiptAllocation`, `Product`, `Reservation`, `ReservationRoom`, `ReservationRoomCustomer`, `ReservationRoomPrice`, `Room`, `RoomBlock`, `RoomMoveHistory`, `RoomType`, `Service`, `ServiceType`, `Shift*` (7), `StayDeclaration*` (4), `Stock*` (5), `TaxAndServiceCharge`, `TicketPrice*`, `TimeSystem`, `Transaction`, `TransactionItem`, `Warehouse`, `Zone`. Trả `[{ bảng, số lượng }]` CHỈ bảng có số đếm > 0. Quy tắc cha–con (còn bản ghi con đang Sử dụng thì không ngừng được) KHÔNG áp cho khách sạn.
**Performance:** 70 phép COUNT trên cột `HotelId`, gom MỘT lượt; chỉ chạy khi Lưu với Status bật → tắt (một lần mỗi lần mở M5).
**Security:** chỉ số đếm theo bảng. **GAP G4** và **QP-5**: xem §10.
**Edge cases:** [9.9](#99-ngừng-sử-dụng-khi-còn-tham-chiếu)

---

### 5.8 SearchDepartments
**`GET /api/main/Hotel/SearchDepartments`** · Permission: Index `[AI-PROPOSED; NEEDS CONFIRMATION: Index hay Create / Edit]`

Nguồn của ô «Đơn vị / Mã» (select có tìm — UI-02-01-6). **Input:** `Key` (chuỗi tìm theo mã / tên, trống ⇒ đầu danh sách theo Code), `HotelId` (khách sạn đang sửa; trống khi thêm). **Behavior:** chỉ `adm.Department` mã khác rỗng, `Status` true, và (chưa có khách sạn nào giữ `DepartmentMappingId` = Id đơn vị đó, HOẶC đó chính là `HotelId` truyền vào); tối đa 20 mục sắp theo Code. **Outcomes:** `[{ Code, Name, DepartmentId }]` — giá trị ô = `Code`; chọn xong giao diện điền sẵn `Name`. PMS CHỈ ĐỌC `adm.Department`.

---

### 5.9 GetDefaultRateOptions
**`GET /api/main/Hotel/GetDefaultRateOptions/{id}`** · Permission: Detail `[AI-PROPOSED]`

Nguồn của hai ô «Phí dịch vụ mặc định» / «Thuế mặc định» (R-02-01-45). **Input:** `id` = Id KHÁCH SẠN ĐANG MỞ (KHÔNG phải ngữ cảnh khách sạn của vai trò — ai có `Hotel/Edit` sửa được mọi khách sạn, R-02-01-48). **Behavior:** đọc các dòng `TaxAndServiceCharge` `Status` true của khách sạn đó (đọc chéo khách sạn qua `ICrossHotelReadRepository<TaxAndServiceCharge>.GetAllFromHotelAsync` — README H1; KHÔNG `categoryData`, KHÔNG cache danh mục — entity theo khách sạn): `ServiceCharges` (Type ServiceCharge, 0–100) và `TaxRates` (Type Tax, CHỈ 0 / 5 / 8 / 10; mức Tax khác — dữ liệu có trước — KHÔNG hiện, R-02-01-46). Giao diện thêm mục «Không chọn». Khách sạn không còn ⇒ "Dữ liệu không tồn tại".

---

### 5.10 Export ⭐
**`POST /api/main/Hotel/Export`** · Permission: Export (RIÊNG, KHÔNG dùng Index)

Hai chế độ trong MỘT endpoint: **bộ lọc** (xuất TOÀN BỘ bản ghi khớp bộ lọc + tìm + thứ tự đang sắp, không giới hạn trang) và **SelectedIds** («Xuất đã chọn», theo Id; chỉ chọn trong trang hiện tại). Cột xuất `[AI-PROPOSED]` (nguồn không nêu): Mã · Tên · Mã số thuế · Địa chỉ · Điện thoại · Email · Trạng thái · Ngày tạo · Ngày sửa; không STT, không "Người tạo" ⇒ không cột tra cứu. Cấu hình ở `model.yaml root.backend.export`; thư mục `{app_api}/Export/Hotel/` theo TÊN CONTROLLER. `export.xlsx` (mẫu có tiêu đề + độ rộng) do dev cung cấp — thiếu ⇒ lõi sinh trang tính trần (R47.G WARN, không chặn). **Edge cases:** [9.15](#915-xuất-excel-theo-bộ-lọc-và-theo-dòng-đã-chọn)

## 6. Validation rules

| Field | Rules | Source |
|---|---|---|
| Code | bắt buộc · bỏ khoảng trắng đầu / cuối trước khi kiểm và lưu · ≤ 50 · duy nhất toàn hệ thống VĨNH VIỄN, không phân biệt hoa thường, kể cả Ngừng sử dụng · = mã `adm.Department` (đơn vị tồn tại, mã khác rỗng, Status true, chưa gắn khách sạn) · SỬA ĐƯỢC (kèm cảnh báo) | R-02-01-1, 3, 4, 5; BR-M02-005/007/008; A-56/57/83; DDL `CK_Hotel_Code`, `UX_Hotel_Code` |
| DepartmentMappingId | máy chủ điền = `adm.Department.Id`; mỗi đơn vị gắn đúng MỘT khách sạn; không có trong lệnh | R-02-01-4, A-83; DDL `UX_Hotel_DepartmentMappingId` |
| Name | bắt buộc · bỏ khoảng trắng · ≤ 200 · duy nhất như Code | R-02-01-2, 3; BR-M02-006/007/008; DDL `CK_Hotel_Name`, `UX_Hotel_Name` |
| TaxCode | bắt buộc · ≤ 50 · CẢNH BÁO MỀM khi (sau bỏ khoảng trắng + gạch nối) không đủ 10 hoặc 13 chữ số | R-02-01-7; BR-M02-022 |
| Address / Phone / Email / Fax / CompanyName / CompanyReportTitle1 / CompanyReportTitle2 | không bắt buộc · ≤ 1000 / 20 / 100 / 100 / 200 / 200 / 200 · Email dạng tên@miền.đuôi, Phone chỉ chữ số + dấu cộng + khoảng trắng + chấm + gạch nối: sai ⇒ CẢNH BÁO MỀM | R-02-01-8; BR-M02-022 |
| LogoImage | không bắt buộc · chỉ PNG / JPEG nhúng (`data:image/png;base64,…` hoặc `data:image/jpeg;base64,…`) · base64 hợp lệ · ≤ 100.000 ký tự · chữ ký tệp khớp loại; loại khác / sai chữ ký / quá cỡ ⇒ TỪ CHỐI bằng câu tiếng Việt (KHÔNG cảnh báo mềm) | R-02-01-9; OQ-M02-009 (đóng 2026-12-21) |
| SettingCheckInTime / SettingCheckOutTime | bắt buộc · `HH:mm` 00:00–23:59 · KHÔNG mặc định · giờ Việt Nam UTC+7 · "Giờ phải có dạng HH:mm từ 00:00 đến 23:59" (cả giao diện lẫn máy chủ) | R-02-01-10; BR-M02-017/020; DDL `CK_Hotel_CheckInTime` / `CheckOutTime` |
| MinutesBlock | bắt buộc · số nguyên 0–60 · mặc định 10 · "Phút ân hạn phải từ 0 đến 60" | R-02-01-12; BR-M02-018; DDL `CK_Hotel_MinutesBlock` |
| MaxRoomsPerReservation · BatchChunkSize · GateCheckTimeoutSeconds · GuestImportFileRetentionHours · CleaningBufferMinutes | KHÔNG bắt buộc nhập; 1–500 (100) · 10–100 (50) · 5–120 (15) · 1–72 (24) · 0–240 (0); trống ⇒ lưu mặc định; "Giá trị phải từ [min] đến [max]" — máy chủ kiểm, DDL không CHECK khoảng | R-02-01-13, 14; BR-M02-091/151; A-62; OQ-M02-027 |
| OverbookingLimit | 0–9999; trống = không giới hạn; "Giá trị phải từ 0 đến 9999" | R-02-01-15; BR-M02-091/092 |
| ResetHousekeepingOnDayClose | công tắc; mặc định Bật khi thêm | R-02-01-16; D93 |
| CompensationRequiresComplaint | công tắc; mặc định Tắt; trống đọc là Tắt | R-02-01-17; BR-M02-123…125 |
| ReopenDayWithinHours | 0–8760 giờ; mặc định 0 (không cho Mở lại ngày); xoá trắng = không giới hạn; âm / lớn hơn 8760 / có phần thập phân ⇒ từ chối | R-02-01-18; BR-M02-126/127; D44 |
| GateRunTimeoutSeconds | 5–295 giây (mặc định 60) · KHÔNG nhỏ hơn GateCheckTimeoutSeconds theo giá trị HIỆU LỰC · "Thời hạn cả lần chạy phải từ 5 đến 295 giây" / "… không nhỏ hơn thời hạn mỗi kiểm tra [CF-12] giây" | R-02-01-19; BR-M02-128/158; OQ-M02-037 |
| DataScanMaxDays | 1–366 ngày (31); "Số ngày rà soát tối đa phải từ 1 đến 366" | R-02-01-20; BR-M02-129 |
| CheckInUndoWithinMinutes | 1–1440 phút (15), không nhận 0; "Giá trị phải từ 1 đến 1440" | R-02-01-21; BR-M02-167 |
| BookingTerms | ≤ 2000 tính cả xuống dòng · ô chỉ khoảng trắng / xuống dòng ⇒ lưu trống · giữ nguyên xuống dòng · "Điều khoản tối đa 2000 ký tự" | R-02-01-22; BR-M02-168 |
| ReservationRetentionYears | 1–50 (10); CHƯA có ô giao diện; "Thời hạn lưu đơn phải từ 1 đến 50 năm" | R-02-01-23; BR-M02-155; OQ-M02-035 |
| ChannelSyncEnabled / ChannelSyncChangedAt | CHỈ action `ChannelSync` ghi; mặc định Tắt; Lưu bỏ qua | R-02-01-40…42, 44; BR-M02-132/133 |
| DefaultServiceCharge / DefaultTaxRate | không bắt buộc · mức `Status` true đúng `Type` của khách sạn · Tax chỉ 0 / 5 / 8 / 10 · phí 0–100 | R-02-01-45, 46; BR-M02-136/163; DDL `CK_Hotel_DefaultTaxRate`, `CK_Hotel_DefaultServiceCharge` |
| Status | bit · mặc định true · Edit: `bool?` [Required] · KHÔNG vòng đời | R-02-01-35, 36, 38; A-60 |
| InitialBusinessDate (chỉ lệnh Thêm) | bắt buộc · ≤ hôm nay + 1 ngày · ≥ 2000-01-01 · lùi > 31 ngày ⇒ cảnh báo mềm | R-02-01-27…29; BR-M02-014/094 |
| CreatedDate / CreatedUser | máy chủ điền khi tạo; bản ghi con do K77 tạo mang người đang đăng nhập; dữ liệu nạp `CreatedUser = 0` | R-02-01-49, A-59 |
| UpdatedDate / UpdatedUser | trống tới lần sửa đầu; điền mỗi lần sửa / đổi công tắc kênh bán | R-02-01-49, 26, 42 |
| HotelId | KHÔNG có ở `Hotel` | R-02-01-48, A-10 |

Câu báo lỗi: theo bảng "Ngoại lệ & mã lỗi" của F-02-01. Câu trùng Mã / Tên là câu của `DuplicateValidator` ("Mã khách sạn 'X' đã tồn tại" / "Tên khách sạn 'X' đã tồn tại", `Field` = Code / Name) thay cho câu rút gọn "Mã đã tồn tại" / "Tên đã tồn tại" — cùng ý, cùng đặt dưới đúng ô. Tên mã (REQUIRED, LENGTH, RANGE, DUPLICATE, DEPARTMENT_NOT_FOUND, TIME_FORMAT, GATE_TIMEOUT_ORDER, START_DATE_*, WARNING_UNCONFIRMED, CREATE_ROLLBACK, NOT_FOUND, CHANNEL_SYNC_ON, IN_USE_UNCONFIRMED, DEFAULT_RATE_INVALID, TAX_RATE_INVALID, REASON_REQUIRED, NO_CHANGE, CONTEXT_MISMATCH, NOT_SUPPORTED) là tên GỢI Ý `[AI đề xuất]` của F-02-01 — mã lỗi kỹ thuật chốt ở GĐ 6; PRD dùng làm nhãn truy vết, KHÔNG đặt chuỗi mã vào hợp đồng.

## 7. Permission matrix

Tên quyền = `Controller/Action` ở SSO (A-09, R67); mã `M02-F01-VIEW/-ADD/-EDIT/-SETTING_EDIT` của SRS chỉ là cột truy vết.

| Endpoint | Permission |
|---|---|
| SearchPaged · Count · CountReferences · SearchDepartments | `[AuthorizePermission("Index")]` |
| GetById · GetDefaultRateOptions | `[AuthorizePermission("Detail")]` |
| Edit | `[AuthorizePermission("Edit")]` |
| CreateHotel | `[AuthorizePermission("Create")]` — quyền riêng K77 (tệp luồng §3) |
| ChannelSync | `[AuthorizePermission("ChannelSync")]` — nhạy cảm, `default: deny` (GAP G3) |
| Export (cả dòng đã chọn) | `[AuthorizePermission("Export")]` |

Quyền cần seed ở SSO (`permission_registry: sso`, `@AppCode = hms`; dev tự chạy): `Hotel/Index`, `Hotel/Detail`, `Hotel/Edit`, `Hotel/Export`, `Hotel/Create`, `Hotel/ChannelSync`. KHÔNG `Hotel/Delete`, KHÔNG `Hotel/Import`. Script đăng ký chỉ INSERT hành động, KHÔNG cấp cho vai trò; giai đoạn 1 luồng phẳng: vai trò quản trị có tất cả quyền (D12) — khi core chưa bật phân quyền theo nút thì mọi người dùng thực hiện được (R-02-01-44).

## 8. State machine

_(không có)_ — `Status` là bit phân loại Sử dụng / Ngừng sử dụng; Ngừng sử dụng chỉ kèm hai bước kiểm (kênh bán, tham chiếu — 9.8, 9.9), bật lại không điều kiện. Khách sạn Ngừng sử dụng bị ẩn khỏi danh sách chọn khách sạn của mọi chức năng riêng theo khách sạn (báo cáo vẫn xem được dữ liệu cũ); danh sách của module này vẫn hiện; hộp chỉ dùng được tab 1 (R-02-01-39) — hai việc sau thuộc module khác / FE các tab.

## 9. Edge cases

### 9.1 Mã hoặc Tên trùng
- **Trigger:** thêm / sửa với Code (hoặc Name) đã có — kể cả khác hoa thường, kể cả khách sạn Ngừng sử dụng.
- **Detection:** pre-check `DuplicateValidator` (loại trừ chính bản ghi khi sửa) + DB UNIQUE `UX_Hotel_Code`, `UX_Hotel_Name` bắt race.
- **Handling:** từ chối, câu dưới đúng ô (`Field` = Code / Name); không ghi (R-02-01-3). Mã đã dùng KHÔNG dùng lại được vì khách sạn không bao giờ bị xoá (R-02-01-1).
- **Confidence:** ✅ Cert

### 9.2 Đơn vị không có hoặc đã gắn khách sạn
- **Trigger:** `Code` không khớp `adm.Department` nào / đơn vị mã rỗng hoặc Status false / đơn vị đã có khách sạn.
- **Detection:** tra `adm.Department` theo mã + so `Hotel.DepartmentMappingId`; DB UNIQUE `UX_Hotel_DepartmentMappingId` bắt race.
- **Handling:** từ chối, KHÔNG tạo (DEPARTMENT_NOT_FOUND, R-02-01-4). Đơn vị đã gắn khách sạn khác ⇒ trùng `Code` bắt trước ("Mã … đã tồn tại"); trường hợp còn lại (đơn vị đã đổi mã ở SSO) `[AI-PROPOSED: báo "Đơn vị này đã gắn khách sạn khác", Field = Code]`. Đơn vị mới tạo ở SSO chưa tới PMS (đồng bộ đến 5 phút) ⇒ báo như chưa có.
- **Confidence:** ⚠️ Verify

### 9.3 K77 lỗi giữa chừng
- **Trigger:** ghi `Hotel` xong nhưng ghi bản ghi con / Kho chính / phát EV-18 lỗi (kể cả MOD-11 từ chối EV-18 khi có).
- **Detection:** `ITransactionExecutor` bọc cả bốn phần; delegate KHÔNG nuốt lỗi (không `catch` rồi trả `Status = false` BÊN TRONG delegate — nuốt ⇒ giao dịch vẫn commit với khách sạn thiếu bản ghi con; bắt lỗi ở NGOÀI `ExecuteInTransactionAsync`).
- **Handling:** rollback TOÀN BỘ: không tạo khách sạn, không sao mức thuế phí, không tạo kho; hiện lỗi, giữ hộp (CREATE_ROLLBACK, R-02-01-30). Bản đầu H3 chỉ GHI LOG ⇒ EV-18 không thể làm hỏng giao dịch.
- **Confidence:** ✅ Cert

### 9.4 K77 ghi bản ghi con cho khách sạn mới (đã giải, H1b)
- **Trigger:** K77 ghi `TaxAndServiceCharge` / `Warehouse` với `HotelId` = khách sạn MỚI trong khi ngữ cảnh request (vai trò đang dùng) là khách sạn KHÁC hoặc RỖNG (đơn vị của vai trò chưa gán khách sạn — đúng trường hợp khách sạn đầu tiên). Trước vòng hai đây là **GAP G2**: `HotelScopedDbContext` chặn mọi bản ghi `HotelId` ≠ ngữ cảnh.
- **Detection:** H1b (dev chọn «Bổ sung đường ghi hẹp vào H1», A-86 ◐; README PMS mục «GHI HẸP cho khách sạn MỚI», conventions §3): `HotelScopedDbContext` ghi `Hotel` (cài `IHotelRoot`, `Id` IDENTITY) vừa INSERT vào sổ `NewHotelWriteLedger` theo giao dịch; `AddForNewHotelAsync` kiểm thứ tự: repository `override AllowNewHotelWrites => true` → có giao dịch CSDL đang mở → `newHotel.Id > 0` → khách sạn nằm TRONG sổ với đúng giao dịch này; lúc lưu hai lớp độc lập kiểm lại giấy phép MỘT LẦN (chỉ `Added`, `HotelId` không đổi).
- **Handling:** DÙNG ĐÚNG API THẬT `ICrossHotelWriteRepository<T>.AddForNewHotelAsync(IHotelRoot newHotel, T entity, CancellationToken)` — chỉ INSERT, chỉ trong CÙNG giao dịch với `Hotel` vừa insert, chỉ hai bảng `TaxAndServiceCharge` / `Warehouse`; bản ghi có giấy phép KHÔNG cần ngữ cảnh khách sạn của request (khách sạn đầu tiên: ngữ cảnh rỗng vẫn ghi được; resolver lỗi hạ tầng cũng không làm hỏng K77). `HotelId` của bản ghi con luôn bị đặt = `Hotel.Id` mới (giá trị client / mapper bị bỏ). Gate kiến trúc H1b cứng tên: người gọi DUY NHẤT `Application/HotelService.cs`; hai repository `Persistence/TaxAndServiceChargeRepository.cs` / `Persistence/WarehouseRepository.cs`. Điều KHÔNG được làm: xem README «KHÔNG được làm» (gọi ngoài `HotelService`, truyền `Hotel` có sẵn / `Hotel { Id = … }` giả, gọi trước SaveChanges hoặc ngoài giao dịch, savepoint, `IHotelRoot` cho entity khác, `UpdateWhereAsync` / `ExecuteUpdate`, `[CategorySql]`). CHECKLIST 7 điều của người cài K77: §10.
- **Confidence:** ⚠️ Verify — H1b đã kiểm bằng `App.Tests.PMS` 472/472 (SQLite in-memory; điều phối tự chạy) + review bảo mật độc lập 0 chặn; CHƯA kiểm với SQL Server thật và pipeline MVC thật (README H1b «Chưa kiểm»).

### 9.5 Ngày hệ thống bắt đầu
- **Trigger:** `InitialBusinessDate` thiếu / lớn hơn hôm nay + 1 / trước 2000-01-01 / lùi > 31 ngày / có phần giờ.
- **Detection:** máy chủ lấy phần ngày theo UTC+7 rồi so (kể cả gọi thẳng API).
- **Handling:** thiếu ⇒ "Ngày hệ thống bắt đầu là bắt buộc"; > hôm nay + 1 ⇒ CHẶN "Ngày hệ thống bắt đầu [N] lớn hơn ngày hiện tại cộng một ngày [C cộng một]."; < 2000-01-01 ⇒ CHẶN "Ngày hệ thống bắt đầu [N] trước 2000-01-01." (không hiện cảnh báo lùi); lùi > 31 ngày (còn ≥ 2000-01-01) ⇒ cảnh báo mềm nêu số ngày lệch; ≤ 31 ngày ⇒ không cảnh báo (R-02-01-27…29). Khi sửa không có ô này (ngày hệ thống do MOD-11 quản lý).
- **Confidence:** ✅ Cert

### 9.6 Cảnh báo mềm
- **Trigger:** lưu có MST không đủ 10 / 13 chữ số, Email / Điện thoại sai dạng, ngày lùi > 31 ngày (Thêm), đổi Code (Sửa).
- **Detection:** máy chủ tính danh sách cảnh báo; `ConfirmWarnings` false ⇒ từ chối (R-02-01-53).
- **Handling:** trả `Status` = false, `Field` = "ConfirmWarnings", `Message` = mỗi dòng một cảnh báo (`[AI-PROPOSED: khuôn trả — khung chưa có kiểu phản hồi riêng cho danh sách cảnh báo]`); giao diện mở M4 (UI-02-01-9: GỘP mọi cảnh báo một hộp); «Vẫn lưu» ⇒ gọi lại với `ConfirmWarnings = true`; «Quay lại sửa» ⇒ giữ hộp. Gọi thẳng API với cờ true thì ghi (đúng ý).
- **Confidence:** ⚠️ Verify

### 9.7 Đổi Code khách sạn đã có
- **Trigger:** sửa `Code` của khách sạn đã có.
- **Detection:** `Code` mới ≠ `Code` đang lưu (so từng ký tự).
- **Handling:** kiểm lại đơn vị như 9.2, cập nhật `DepartmentMappingId`, cảnh báo ở M4 vì đổi mã là nối sang đơn vị khác nên vai trò gắn theo `{mã vai trò}-{mã đơn vị}` đổi theo (R-02-01-5; UI-02-01-7); xoá cache `IHotelResolver` của đơn vị cũ + mới. Người đang dùng đơn vị cũ mất ngữ cảnh khách sạn tối đa tới khi cache hết hạn / bị xoá.
- **Confidence:** ⚠️ Verify

### 9.8 Ngừng sử dụng khi kết nối kênh bán đang bật
- **Trigger:** Lưu với `Status` true → false và `ChannelSyncEnabled` = true.
- **Detection:** giao diện chặn sớm theo `dto.channelSyncEnabled`; máy chủ kiểm lại (kể cả gọi thẳng API).
- **Handling:** "Hãy tắt kết nối kênh bán trước khi ngừng sử dụng khách sạn", không ghi, KHÔNG mở M5; giao diện đặt công tắc Trạng thái về Bật. Phải tắt kết nối bằng `ChannelSync` trước (R-02-01-38).
- **Confidence:** ✅ Cert

### 9.9 Ngừng sử dụng khi còn tham chiếu
- **Trigger:** Lưu với `Status` true → false, kênh bán Tắt, DC-12 trả tổng > 0.
- **Detection:** `CountReferences` (giao diện đếm TRƯỚC, fail-closed — recipe B24) + `Edit` tự đếm lại.
- **Handling:** M5 nêu số theo từng bảng; «Ngừng sử dụng» ⇒ `Edit` với `ConfirmDeactivate = true` ghi `Status` false, KHÔNG phát sự kiện; «Huỷ» ⇒ không đổi. Tổng = 0 ⇒ ghi thẳng. Có tham chiếu mới giữa lúc đếm và lúc ghi ⇒ `Edit` đếm lại, thấy > 0 mà cờ false ⇒ từ chối kèm số mới (IN_USE_UNCONFIRMED). Lỗi hạ tầng khi đếm ⇒ KHÔNG ghi (fail-closed) (R-02-01-37, 53).
- **Confidence:** ⚠️ Verify (GAP G4, QP-5)
- **Isolation (A-142, decisions #17 — dev chốt 2026-12-03):** phép đếm DC-12 (75 bảng, kết nối riêng) KHÔNG đưa vào giao dịch Serializable (khoá khoảng 75 bảng quá đắt); khe «tham chiếu mới giữa lúc đếm và lúc ghi» chấp nhận (Ngừng sử dụng không xoá gì). Nạn nhân deadlock 1205 ⇒ «Dữ liệu vừa được người khác đổi cùng lúc…» (ConcurrentWrite), không ghi.

### 9.10 Mở hoặc sửa khách sạn không còn
- **Trigger:** `GetById` / `Edit` / `ChannelSync` / `CountReferences` với `Id` không tồn tại (khách sạn không bị xoá — chỉ do dữ liệu bị gỡ ngoài hệ thống).
- **Handling:** "Dữ liệu không tồn tại" (NOT_FOUND). Gọi thẳng API xoá khách sạn: KHÔNG có endpoint (NOT_SUPPORTED, R-02-01-36).
- **Confidence:** ✅ Cert

### 9.11 Bật / tắt kết nối kênh bán
- **Trigger:** gạt công tắc ở tab 1 của khách sạn đã có Id.
- **Handling:** M6 bắt lý do 1–500 ký tự; mốc lệch ⇒ ERR-STATE, đóng M6, nạp lại (A-143); xác nhận với giá trị KHÁC ⇒ ghi + nhật ký (5.6), form đổ lại theo bản mới; BẰNG ⇒ thành công không ghi; đóng M6 ⇒ công tắc về giá trị cũ, không gọi API; khi THÊM công tắc khoá Tắt; khách sạn Ngừng sử dụng: chỉ TẮT được — công tắc khoá khi kênh đang Tắt + ghi chú, gạt Bật ⇒ toast chặn, máy chủ cũng từ chối (A-145); đang Lưu ⇒ bỏ qua cú gạt; form bẩn ⇒ hỏi «Bỏ thay đổi chưa lưu?» trước (hàm thuần `runChannelToggle`). Quyền riêng `Hotel/ChannelSync` — thiếu ⇒ 403 (R-02-01-40…44).
- **Confidence:** ⚠️ Verify

### 9.12 Mức thuế phí mặc định ngoài danh sách
- **Trigger:** `DefaultServiceCharge` / `DefaultTaxRate` không thuộc mức `Status` true đúng `Type` của khách sạn đang sửa, hoặc Tax ∉ {0,5,8,10}; hoặc sửa khi mức đang là mặc định bị Ngừng sử dụng ở module F-02-13 (module khác chặn việc đó — BR-M02-138).
- **Handling:** "Chọn mức đang Sử dụng của khách sạn này" / "Thuế suất chỉ nhận 0, 5, 8 hoặc 10"; hai ô để trống ("Không chọn") hợp lệ; mức bị tắt / xoá giữa lúc mở hộp và lúc lưu ⇒ bị chặn ở lần kiểm lại trong giao dịch SERIALIZABLE (A-145). Hai cột chỉ điền sẵn ô thuế / phí khi thêm dịch vụ doanh thu, KHÔNG áp vào giá phòng / giao dịch, KHÔNG hồi tố (R-02-01-45…47).
- **Confidence:** ✅ Cert

### 9.13 GateRun < GateCheck và ô trống của cột NOT NULL có DEFAULT
- **Trigger:** `GateRunTimeoutSeconds` < `GateCheckTimeoutSeconds` (giá trị hiệu lực: trống tính 60 / 15), kể cả khi chỉ sửa `GateCheckTimeoutSeconds`; hoặc ô của sáu cột NOT NULL có DEFAULT để trống.
- **Handling:** từ chối "Thời hạn cả lần chạy phải không nhỏ hơn thời hạn mỗi kiểm tra [CF-12] giây" (GATE_TIMEOUT_ORDER); ô trống ⇒ lưu mặc định, không báo bắt buộc (R-02-01-13, 19). Thuộc tính lệnh phải NULLABLE để phân biệt "trống" với 0.
- **Confidence:** ⚠️ Verify

### 9.14 Cache `IHotelResolver` lệch
- **Trigger:** đơn vị vừa được gán khách sạn (K77) / vừa đổi Code nhưng cache còn kết quả `null` hoặc Id cũ; nhiều bản chạy ứng dụng.
- **Handling:** xoá cache theo đơn vị ngay trong K77 / đổi Code; tối đa 5 phút lệch ở các bản chạy khác `[AI-PROPOSED: chấp nhận]`; resolver lỗi hạ tầng ⇒ `HotelResolveFailedException` (H1), KHÔNG nhớ kết quả lỗi.
- **Confidence:** ⚠️ Verify

### 9.15 Xuất Excel theo bộ lọc và theo dòng đã chọn
- **Trigger:** `Xuất Excel` (không chọn dòng) / `Xuất đã chọn` (chọn trong trang hiện tại).
- **Handling:** bộ lọc: TOÀN BỘ bản ghi khớp bộ lọc + tìm + thứ tự đang sắp; SelectedIds: đúng các Id đã chọn; quyền `Export`; cột ở 5.10; lõi tự ghi nhật ký "Kết xuất dữ liệu".
- **Confidence:** ⚠️ Verify

### 9.16 Khách sạn Ngừng sử dụng ở tab / module khác
- **Trigger:** mở hộp khách sạn Ngừng sử dụng.
- **Handling:** chỉ tab 1 dùng được (các tab 2–7 do module khác dựng, khoá); `g-note` "Khách sạn đã ngừng sử dụng — chỉ sửa được thông tin chung; bật lại công tắc Trạng thái để dùng các tab còn lại." Danh sách của module này vẫn hiện (R-02-01-39).
- **Confidence:** ✅ Cert

## 10. Notes

- **Nguồn quy tắc:** `F-02-01-khach-san.md` R-02-01-1…53 (dẫn BR-M02-xxx / A-nn ở cột nguồn từng dòng §6 / §9).
- **Tên:** module = thư mục spec = controller = entity = `Hotel` (route `api/main/Hotel`, tên quyền `Hotel/…`, màn `HotelList` / `HotelCreateForm` / `HotelDialog`, thư mục FE `features/main/hotel`, thư mục xuất `Export/Hotel/`). Lớp: `IHotelService`, `HotelService`, `IHotelRepository`, `HotelDTO`, `HotelSearchPagedCommand`, `HotelCountCommand`, `CreateHotelCommand`, `EditHotelCommand`, `HotelChannelSyncCommand`, `HotelDepartmentLookupCommand`, `HotelReferenceCountDTO`, `HotelDepartmentOptionDTO`, `HotelRateOptionDTO`, `HotelDefaultRateOptionsDTO`.
- **`IHotelResolver` THẬT** (mở khoá H1; thay `NotConfiguredHotelResolver`, `Domain/HotelScope/IHotelResolver.cs`): `ResolveHotelIdAsync(departmentId)` trả `Hotel.Id` của hàng có `DepartmentMappingId = departmentId` hoặc `null`. Ràng buộc H1 bắt buộc: dùng DbContext / kết nối RIÊNG, KHÔNG `OperationalContext` của request, KHÔNG entity có phạm vi. Cache bộ nhớ THEO ĐƠN VỊ, tối đa 5 phút (dev chốt), XOÁ khi K77 và khi đổi Code / `DepartmentMappingId` (đơn vị cũ + mới). Đăng ký DI đè bản mặc định (`AddScoped<IHotelResolver, …>()`; cache nằm ở `IMemoryCache` dùng chung). Test: đơn vị chưa gán ⇒ `null` ⇒ chặn; cache trúng; xoá cache (K77 + đổi Code). Cache theo tiến trình ⇒ nhiều bản chạy có thể lệch tối đa 5 phút `[AI-PROPOSED: chấp nhận]`. Không là màn / endpoint. Dev đã chốt hướng này (vòng hai).
- **H3 tối thiểu:** `IEventPublisher` / `IEventHandler` trong Main (D-04); bản đầu GHI LOG, chưa outbox (A-55 chờ lõi); KHÔNG bảng `EventOutbox` / `EventInbox` (R-02-01-34). K77 phát EV-18 qua `IEventPublisher` mang `HotelId` + `InitialBusinessDate`; chưa có bên nhận ⇒ chưa tạo `TimeSystem`. Chữ ký ĐỀ XUẤT (repo CHƯA có `IEventPublisher` / `IEventHandler` — kiểm 2026-11-22) `[AI-PROPOSED]`: `interface IEventPublisher { Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : class; }` · `interface IEventHandler<in TEvent> where TEvent : class { Task HandleAsync(TEvent @event, CancellationToken ct = default); }` · sự kiện EV-18 `sealed record HotelCreatedEvent(int HotelId, DateTime InitialBusinessDate)`; bản đầu `LoggingEventPublisher` chỉ ghi log (mẫu thông điệp TĨNH — R70; không bí mật), chưa gọi `IEventHandler` nào; K77 phát SAU khi ghi bản ghi con, TRƯỚC commit, trong CÙNG giao dịch.
- **K77 ghi bản ghi con cho khách sạn mới — GAP G2 ĐÃ GIẢI (H1b, A-86 ◐):** xem 9.4. API THẬT: `ICrossHotelWriteRepository<T>.AddForNewHotelAsync(IHotelRoot newHotel, T entity, CancellationToken)`. YÊU CẦU cho BE: (a) `Hotel` cài `IHotelRoot { int Id }` (model.yaml `implements: IAggregateRoot, IHotelRoot`; CHỈ entity này) và `Id` IDENTITY, KHÔNG có trong `CreateHotelCommand`; (b) `TaxAndServiceChargeRepository` / `WarehouseRepository` (`Persistence/…`, tên tệp cứng theo gate) `protected override bool AllowNewHotelWrites => true;` (mặc định `false` ⇒ `NotSupportedException`) và giao diện của chúng khai `ICrossHotelWriteRepository<T>`; (c) người gọi DUY NHẤT: `Application/HotelService.cs` — `CreateHotelAsync` (gate `HotelScopeArchitectureTests`, không lối thoát bằng chú thích); (d) mẫu: `ITransactionExecutor.ExecuteInTransactionAsync` → `AddAsync(hotel)` → `SaveChangesAsync` → `AddForNewHotelAsync` ×3 mức thuế + ×1 Kho chính → đặt `DefaultServiceCharge`/`DefaultTaxRate` → `SaveChangesAsync` → EV-18 / `AddLogAsync` `CreateHotel` → commit.
- **CHECKLIST K77 — người cài `HotelService` (module #7) PHẢI làm** (điều kiện bảo mật nằm NGOÀI tầm H1; reviewer độc lập H1b nêu; README PMS mục H1b): (1) `Hotel.Id` là IDENTITY (`ValueGeneratedOnAdd`) và `CreateHotelCommand` KHÔNG nhận Id; (2) `[AuthorizePermission("Create")]` đúng mức trên `CreateHotel` (R67 / R73; quyền SSO `Hotel/Create` — đường ghi hẹp KHÔNG tự kiểm quyền người gọi); (3) UNIQUE `Hotel.DepartmentMappingId` (`UX_Hotel_DepartmentMappingId`, đã có ở DDL) + K77 kiểm đơn vị CHƯA gán khách sạn nào (§5.4 bước 3) — hai khách sạn cùng một đơn vị ⇒ `IHotelResolver` trả nhầm ⇒ MẤT CÔ LẬP; (4) delegate `ITransactionExecutor` KHÔNG nuốt lỗi (bắt lỗi ở NGOÀI); (5) `ILogService.AddLogAsync` (nhật ký `CreateHotel`) gọi TRONG cùng giao dịch / cùng context (R68; nó tự `SaveChanges` và xả bản ghi con đang chờ); (6) KHÔNG savepoint / giao dịch lồng — rollback tới savepoint KHÔNG huỷ sổ H1 ⇒ bản ghi con mồ côi (không FK vật lý, A-60); (7) khoá ngoại trong bản ghi con KHÔNG kiểm «cùng khách sạn» được bằng `RequireSameHotelAsync` (khách sạn mới chưa có dòng) — K77 chỉ điền khoá do MÁY CHỦ tạo.
- **Quyết định của dev cho câu hỏi vòng một (2026-11-22):** Q1 = đã giải (H1b); Q2 = chấp nhận `Hotel/Create` qua action `CreateHotel` và `Hotel/ChannelSync` CHƯA `default: deny` (ghi NỢ G1 / G3); Q3 = KHÔNG thêm `ExportDetail`, chấp nhận cảnh báo r83 LS6 (DEVIATION D3; spec KHÔNG có `ExportDetail` / `detailExport`); Q4 = quyền Index cho `CountReferences` / `SearchDepartments`, Detail cho `GetDefaultRateOptions` / `GetById`; Q5 = CÓ khuôn trả danh sách cảnh báo mềm (`Status = false`, `Field` = `ConfirmWarnings`, `Message` mỗi dòng một cảnh báo) và ép cảnh báo đổi Code ở máy chủ; G4 (DC-12) = bộ đọc đếm ở `Persistence` dùng kết nối RIÊNG như resolver, CHỈ trả số đếm theo bảng, danh sách bảng tạm suy từ DDL (QP-5 chờ dev).
- **DC-12 — GAP G4 / QP-5:** đếm bằng truy vấn trên 75 bảng (5.7; 70 bảng lúc sinh); bộ lọc phạm vi H1 chỉ thấy khách sạn của ngữ cảnh và README cấm `IgnoreQueryFilters` / `Database()` / `ExecuteSql` ngoài lớp nền ⇒ cần một bộ đọc đếm ở `Persistence` dùng kết nối RIÊNG (cùng cách resolver) (dev chọn phương án này, vòng hai; KHÔNG dùng `IgnoreQueryFilters` / `ExecuteSql` trong `Application/**` / `Controllers/**`; chỉ trả số đếm theo bảng). Danh sách bảng: MODULES.md QP-5 ghi `sql-table/_config.json` nhưng tệp đó CHƯA có khoá danh sách ⇒ tạm suy từ DDL (tệp có cột `HotelId int`); `[NEEDS CONFIRMATION: QP-5 — nơi giữ danh sách]`.
- **`PmsDepartmentUsage`:** lõi chỉ nhận MỘT bản cài `IDepartmentUsageChecker` (`Persistence/PmsDepartmentUsage.cs`) để chặn xoá đơn vị còn được dùng — khi sinh module này PHẢI thêm `Hotel.DepartmentMappingId` vào đó (hiện luôn trả rỗng) `[AI-PROPOSED]`.
- **Điểm khung không biểu diễn được (báo ở báo cáo bàn giao; G2 ĐÃ GIẢI bởi H1b; dev chấp nhận G1 / G3 — ghi NỢ; G4 theo phương án dev chọn):** G1 quyền `Create` riêng vs bảng R67 (đặt tên action `CreateHotel`) · G3 `default: deny` · G5 ô khoá theo chế độ (Status / kênh bán / mức mặc định khoá khi thêm) · G6 công tắc kênh bán ngoài form (tương tác) · G7 select-api: giá trị = Code, tham số theo khách sạn đang mở · G8 ô giờ HH:mm (`time`) và tải Logo (`ct-upload-file`) không thuộc `ctFieldTypes` · G9 cột ẩn mặc định (`hidden`) · G9' tab 1 gồm 6 nhóm trong `multi-tab-dialog` (block cấp 1 có `title` = tab).
- **UI/UX (Bước 1b HOÃN):** M2 / M3 phức tạp (≈ 32 ô, 6 nhóm) nhưng KHÔNG có `ui-design.md`; dùng nguyên thiết kế đã duyệt của F-02-01 + control / style CÓ SẴN của lõi; nợ ghi `ui-debt`. Mã số thuế / Email / Điện thoại KHÔNG dùng `kind` (email / phone / taxCode) vì `kind` kiểm CỨNG còn nguồn đòi cảnh báo MỀM.
- **Danh sách (list):** đầu trang: `Thêm mới` (chính), `Xuất Excel`, `Lịch sử` (nút lõi), trợ giúp; ô chọn dòng ĐẦU TIÊN; chọn xong hiện menu `Hành động (N)` chỉ có «Xuất đã chọn»; hàng chip trạng thái; lưới 8 cột hiện + 2 ẩn; tìm ở TIÊU ĐỀ CỘT; Trạng thái = pill có viền «Sử dụng» / «Ngừng sử dụng» (đúng F-02-01 M1 đã duyệt).
- **`listStandard`:** `exclude: [import]` (lý do: tạo khách sạn là giao dịch K77, nhập Excel không thay được — dev chốt 2026-11-22) + `pageSize: { default: 50, max: 100 }`. Xuất Excel CÓ (đảo UI-02-01-3 của bản duyệt 2026-11-21; luật A-81). `ExportDetail` (R83 LS6 WARN — form > 12 ô) KHÔNG thêm: ngoài prep-prompt, tắt cần dev duyệt (DEVIATION D3).
- **Nhật ký:** adm.Log MỘT dòng mỗi trường đổi "trường: cũ → mới" (A-67); thêm = `CreateHotel`; cờ xác nhận / lý do kênh bán / ngày bắt đầu không phải cột ⇒ không có dòng riêng.
- **Giờ hệ thống:** mọi giờ trong ngày theo giờ Việt Nam UTC+7; `CreatedDate` / `UpdatedDate` theo đồng hồ ứng dụng.
- **VW-07:** công bố cột cho module khác là giao diện DI (A-08), ngoài 4 tệp spec và ngoài lượt này `[NEEDS CONFIRMATION: lượt nào làm VW-07 — còn chờ dev]`.
- **Quyền SSO & script SQL:** seed quyền (`Hotel/Index · Detail · Edit · Export · Create · ChannelSync`) là việc chạy tay của dev (khuôn `sso-register-functions.sql`, `@AppCode = hms`); không chạy trên CSDL thật khi chưa duyệt (`07-Hotel.md`). Mốc `R84 RA3` ở spec-lint sẽ báo thiếu cho tới khi script được sinh.
- **Collation:** đề xuất `Vietnamese_100_CI_AS` (A-60 ◐) — `[NEEDS CONFIRMATION: dev xác nhận collation — A-60]`.

## 11. CategoryData

- **Enums:** _(không có)_ — `Status` là bit thật; `ETaxServiceChargeType` thuộc `TaxAndServiceCharge` (bảng ngoài).
- **sqlCache:** _(không)_ — KHÔNG đưa `Hotel` vào categoryData lượt này (prompt / prep-prompt không đòi ô chọn khách sạn ở module khác); `TaxAndServiceCharge` / `Warehouse` là entity THEO KHÁCH SẠN ⇒ KHÔNG `[CategorySql]` / `ICategoryCacheService` (cache lõi khoá theo tên kiểu, dùng chung mọi khách sạn — README H1); ô chọn mức mặc định nạp qua API có phạm vi (5.9).

## 12. Screen inventory

**6 màn** (đã `[dev duyệt 2026-11-21]`; chi tiết ở mục Giao diện của F-02-01): 3 màn top-level + 3 hộp xác nhận bespoke (extraScreens, STUB). Feature dựng ở `features/main/hotel` (route BE `api/main/Hotel`). Các hộp của chức năng KHÁC (Kiểm tra sẵn sàng, Sao chép danh mục) và tab 2–7 KHÔNG khai ở đây (HOÃN).

| Màn hình | Loại | Chức năng | API dùng | Quan hệ |
|---|---|---|---|---|
| `HotelList` (M1) | `list` | Danh sách phân trang 50 dòng (tối đa 100); ô chọn dòng đầu tiên (chỉ trang hiện tại); tìm ở tiêu đề cột (Mã, Tên, Mã số thuế, Điện thoại, Email); hàng chip trạng thái (Tất cả · Sử dụng · Ngừng sử dụng, kèm số đếm); sắp theo Code tăng dần; nút trang: `Thêm mới`, `Xuất Excel`, `Lịch sử`; nút dòng: `Sửa` (bấm đúp cũng mở M3); menu `Hành động (N)` + `✕ Bỏ chọn`: Xuất đã chọn. KHÔNG Xoá / Nhập / hàng loạt | SearchPaged, Count, Export | `Thêm mới` mở M2; `Sửa` mở M3 |
| `HotelCreateForm` (M2) | `form-dialog` · create-only · `xl` + footer chuẩn (đồng bộ mã 2026-12-03, drift #1; mô tả «đầu hộp / fullscreen» sau đây là bản sinh) | Thêm khách sạn K77. Đầu hộp: «Thêm khách sạn» + `Đóng` + nút chính `Thêm khách sạn`; dải tóm tắt; sáu nhóm: Thông tin khách sạn · Công ty và báo cáo · Giờ chuẩn và ngày hệ thống · Tham số vận hành (13 ô đúng thứ tự SRS) · Kết nối kênh bán (khoá Tắt) · Thuế và phí dịch vụ mặc định (khoá 5% / 10%). Trạng thái bật + khoá | CreateHotel, SearchDepartments | thành công ⇒ mở M3 |
| `HotelDialog` (M3) | `form-dialog` · edit-only · `xl` + footer chuẩn, MỘT thân KHÔNG tab (đồng bộ mã 2026-12-03, drift #1; mô tả «tab 1» sau đây là bản sinh) | Hộp khách sạn — CHỈ tab 1 «Thông tin chung» (sáu nhóm như M2, không `InitialBusinessDate`, công tắc kênh bán NGOÀI form). Đầu hộp: «Khách sạn {Tên}» + pill Trạng thái; `Lịch sử`, `Tải lại`, nút chính `Lưu` (chỉ tab 1); dải tóm tắt Mã · Trạng thái · Kết nối kênh bán · Sửa lần cuối. Tab 2–7 HOÃN | GetById, Edit, SearchDepartments, GetDefaultRateOptions | mở từ M1 / M2; mở M4 / M5 / M6 |
| `HotelWarningConfirm` (M4) | `confirm` · `md` | Cảnh báo trước khi lưu: gộp mọi cảnh báo mềm (mỗi dòng một cảnh báo); nút `Vẫn lưu` / `Quay lại sửa` | Edit (và CreateHotel từ M2) | mở khi Lưu có cảnh báo chưa xác nhận |
| `HotelDeactivateConfirm` (M5) | `confirm` · `md` | Cảnh báo Ngừng sử dụng: tiêu đề «Ngừng sử dụng khách sạn?», hậu quả + bảng «bảng — số bản ghi tham chiếu»; nút `Ngừng sử dụng` / `Huỷ`; chỉ hiện khi tổng > 0 và kênh bán Tắt | CountReferences, Edit | mở khi Lưu ở M3 với Status bật → tắt |
| `HotelChannelSyncConfirm` (M6) | `confirm` · `md` (confirmWithNote) | Lý do kết nối kênh bán: facts + câu hậu quả + ô lý do bắt buộc ≤ 500; `Xác nhận` khoá khi lý do trống; đóng ⇒ công tắc về giá trị cũ | ChannelSync | mở khi gạt công tắc ở M3 |

**Bố cục form (bằng lời):** sáu nhóm (block `kind: form` có `title`) theo thứ tự UI-02-01-5: Thông tin khách sạn (Đơn vị / Mã · Tên · MST + Điện thoại · Email + Fax · Địa chỉ · Trạng thái) · Công ty và báo cáo (Tên công ty · Tiêu đề báo cáo dòng 1 + 2 · Logo) · Giờ chuẩn (+ ngày hệ thống ở M2) · Tham số vận hành (13 ô theo thứ tự SRS) · Kết nối kênh bán · Thuế và phí mặc định. Bố cục wide: ba cột (Thông tin khách sạn + Công ty ở trái, Giờ chuẩn + Kênh bán + Thuế phí ở giữa, Tham số vận hành ở phải) — cách chia / cỡ là thiết kế mới của AI (D10) `[chưa kiểm: chuẩn E2 cho hộp form, chưa có mẫu trong thân một tab của multi-tab-dialog]`.

**Cột lưới M1:** ô chọn dòng · STT · Mã (đậm, tìm) · Tên (tìm) · Mã số thuế (tìm) · Địa chỉ · Điện thoại (tìm) · Email (tìm) · Trạng thái (pill; chip) · Ngày tạo, Ngày sửa (ẩn mặc định — GAP G9: SLS không có khoá `hidden`).

**Hàng chip trạng thái:** một cột chính = Trạng thái (bit) ⇒ chip CHỌN ĐƠN, kèm số đếm (5.2).

**Danh sách (R83):** Xuất CÓ; Nhập tắt có chủ ý (`exclude: [import]`); cỡ trang 50 / 100.

## 📋 Dev verify checklist

- [x] Mục đích section đúng business intent? (dev đã chốt prep-prompt 2026-11-22)
- [x] Vocabulary shorthand đúng? (audit standard · permission custom · volume small)
- [x] **GAP G2** (9.4): K77 ghi bản ghi con cho khách sạn MỚI — ĐÃ GIẢI: dev chọn «Bổ sung đường ghi hẹp vào H1» (A-86 ◐); H1b có mã + test 472/472; BE làm theo CHECKLIST 7 điều (§10)
- [x] **GAP G1 / G3** (5.4, 5.6): `Hotel/Create` qua action `CreateHotel`; `Hotel/ChannelSync` chưa `default: deny` — dev chấp nhận, ghi nợ
- [x] **CountReferences / SearchDepartments / GetDefaultRateOptions** (5.7–5.9): quyền Index / Index / Detail — dev xác nhận
- [x] **Cảnh báo mềm** (9.6): khuôn trả danh sách + ép cảnh báo đổi Code ở máy chủ — dev xác nhận
- [x] **ExportDetail** (R83 LS6 WARN): dev chọn KHÔNG thêm, chấp nhận cảnh báo (D3)
- [ ] **Cột xuất Excel** (5.10) và Trạng thái hiện pill (đúng F-02-01 M1) — `[AI-PROPOSED]`, không chặn
- [ ] **Còn `[NEEDS CONFIRMATION]` thật sự (chờ dev):** collation `Vietnamese_100_CI_AS` (A-60) · VW-07 (lượt nào / DI hay categoryData) · QP-5 (nơi giữ danh sách DC-12; tạm suy từ DDL)
- [ ] Edge cases ⚠️ Verify: 9.2, 9.4, 9.6, 9.7, 9.9, 9.11, 9.13, 9.14, 9.15
- [ ] `PmsDepartmentUsage` thêm `Hotel.DepartmentMappingId` (§10) `[AI-PROPOSED]`

Đã `status: reviewed` (dev chốt 2026-11-22; v2 đồng bộ H1b) → `/analyst Module:Hotel` đã chạy; BE (#7 - BE) làm theo §10.
