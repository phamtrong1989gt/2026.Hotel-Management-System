---
module: MeasureUnit
modulePrefix: App
dataContext: B
version: 2
bmad_artifact: PRD
format_version: 1
generated: 2026-11-21
generator: /spec-prep
status: reviewed
---

# PRD — MeasureUnit (Đơn vị tính)

> Đầu vào: `prep-prompt.md` (dev chốt `/sql-interview` 2026-11-21) · chức năng `_architecture/features/F-01-03-don-vi-tinh.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M5) · DDL `_architecture/sql-table/Unit.sql`, `Product.sql`, `Service.sql` · `_plan/prompts/02-MeasureUnit.md` · D-02 (`MODULES.md`: tên module / controller / thư mục spec = `MeasureUnit`, bảng + entity gốc giữ tên SRS `Unit`).
> **v2 (2026-11-26, A-97):** danh mục chuyển từ DÙNG CHUNG sang THEO KHÁCH SẠN theo `F-01-03` mới và `_architecture/sql-table/Unit.sql`; các mục §0–§7, §9–§12 đã sửa theo. Chỗ nào còn trái thì theo `F-01-03`.
> `status: reviewed` vì dev đã nói "chốt" cho mọi điểm của prep-prompt; mọi điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`.

## 0. Executive Summary

- **Mục đích module:** danh mục THEO KHÁCH SẠN (A-97) các đơn vị đo (Cái, Chai, Lon, Đêm, Giờ, Phần…) để gán cho dịch vụ và sản phẩm của khách sạn đó (F-01-03 "Mục tiêu").
- **Stakeholders:** Quản trị viên (sửa danh mục) · module Cấu hình khách sạn MOD-02 (`Service` F10, `Product` F11 gán `UnitId`; đếm tham chiếu).
- **Giá trị:** mỗi khách sạn tự quản bộ đơn vị đo của mình (A-97, thay BR-M01-015).
- **Độ phức tạp:** Simple (1 entity, 3 cột nghiệp vụ + 4 cột kiểm toán, không bảng con) — nhưng có HAI nghiệp vụ đặc biệt: (1) đếm tham chiếu trên HAI bảng (`Service`, `Product`) trước khi xoá / ngừng sử dụng / đổi tên; (2) luật xác nhận đổi tên mà máy chủ ép kể cả khi gọi thẳng API (`ConfirmUnitRename`, R-01-03-12).
- **Rủi ro chính:** (1) danh sách tham chiếu logic (DC-12) chưa chốt nơi giữ — QP-5 `[NEEDS CONFIRMATION: QP-5]`; (2) bảng `Service` / `Product` thuộc MOD-02 (xem 9.13); dữ liệu đang có từ bản dùng chung phải được chuyển theo khách sạn bằng script riêng (ngoài module, A-97); (3) "đổi tên" được định nghĩa theo từng ký tự (hoa-thường, dấu cũng tính) nên cần thống nhất cách so sánh (9.15).
- **Ngoài phạm vi:** Xuất / Nhập Excel, thao tác hàng loạt (UI-01-03-2, dev duyệt 2026-11-21); màn xem riêng (danh mục, D11); hiển thị tên + số lượng đã ghi ở bản ghi của MOD-02 (R-01-03-11, thuộc module bên dùng); nạp dữ liệu khởi tạo ở script CÀI ĐẶT (R-01-03-14, R-01-03-19; A-97) — khách sạn MỚI được nạp bộ chuẩn bởi bên nhận EV-18 của module Hotel (A-107, §9.10), không phải việc của module này; công bố VW-10 bằng giao diện DI (xem §10).

## 1. Mục đích

Quản lý danh mục đơn vị đo (ví dụ Cái, Chai, Lon, Đêm, Giờ, Phần). Quản trị viên thêm / sửa / xoá đơn vị; `Service.UnitId` và `Product.UnitId` tham chiếu danh mục này theo `Id`. Danh mục thuộc riêng khách sạn đang mở: bảng có `HotelId int NOT NULL`, máy chủ suy khách sạn từ đơn vị của vai trò, client KHÔNG gửi, không có ô chọn khách sạn (R-01-03-17; A-97 thay BR-M01-015; A-83, A-84).

## 2. Schema attributes (vocabulary)

```yaml
audit: standard            # CreatedDate, CreatedUser, UpdatedDate, UpdatedUser (R-01-03-15, A-59)
naturalKey: (không dùng shorthand Code)   # luật mã khác vocabulary.naturalKey.Code → xem §10
permission: standard       # Index / Edit / Delete; KHÔNG Export, KHÔNG Import (xem §7)
volume: small              # vài bản ghi mỗi khách sạn; theo khách sạn nên KHÔNG categoryData sqlCache (§11, A-97)
crud: standard             # + Count (hàng chip trạng thái) + CountReferences (đếm tham chiếu hai bảng)
```

**Auto-extras** (từ `vocabulary.crud.autoExtras`): `GetByCode` KHÔNG sinh — nơi khác tham chiếu theo Id, không tra theo Code (R-01-03-6) `[AI-PROPOSED]`; `Edit{Entity}StatusCommand` KHÔNG sinh — `Status` là bit bật/tắt đi cùng form sửa, không phải enum (A-60).

## 3. SQL DDL

**Bảng sở hữu:** `Unit` · Nguồn DDL: `{app_contracts}/_architecture/sql-table/Unit.sql` (bản chép dưới đây chỉ để đọc — nguồn sự thật là tệp bảng, rules.md A3).

```sql
-- ────────────────────────────────────────────────────────────────────────────
-- 1. Unit — Đơn vị tính (root, THEO KHÁCH SẠN: HotelId NOT NULL, bất biến; A-97 thay BR-M01-015)
-- ────────────────────────────────────────────────────────────────────────────
CREATE TABLE dbo.Unit (
    Id            int            IDENTITY(1,1) NOT NULL,
    HotelId       int            NOT NULL,   -- khách sạn (A-97); không khoá ngoại (A-60)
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
-- KHÔNG có dữ liệu khởi tạo lúc CÀI ĐẶT (R-01-03-14, R-01-03-19; A-97). Khách sạn MỚI được nạp 19 đơn vị tính chuẩn khi tạo khách sạn (A-107 — HotelDefaultsHotelCreatedHandler + HotelStandardCatalog.Units; xem §9.10).
```

> Chỉ mục duy nhất là chỉ mục THƯỜNG, không lọc theo `Status`; so hoa thường theo collation CSDL (A-60) — nên "a1" trùng "A1" và bản ghi Ngừng sử dụng vẫn giữ chỗ TRONG khách sạn đó; khách sạn khác dùng cùng Mã / Tên được (R-01-03-3, R-01-03-4).

### Bảng dùng chung (tự tạo nếu thiếu)

| Entity | Vai trò | Nguồn DDL | Tạo | Dùng để |
|---|---|---|---|---|
| `Product` | `(lookup, external)` — chỉ đọc, MOD-02 sở hữu | `{app_contracts}/_architecture/sql-table/Product.sql` | model + repository (B2; hiện CHƯA có — entity-reuse-check 2026-11-21) | CHỈ đếm `Product.UnitId` trong khách sạn đang mở (R-01-03-10, DC-12; có `IX_Product_UnitId`; entity theo khách sạn, module Sản phẩm sở hữu). KHÔNG controller / dịch vụ / DTO; KHÔNG dán DDL vào PRD; KHÔNG sửa DDL. |
| `Service` | `(lookup, external)` — chỉ đọc, MOD-02 sở hữu | `{app_contracts}/_architecture/sql-table/Service.sql` | model + repository (B2; hiện CHƯA có) | CHỈ đếm `Service.UnitId` trong khách sạn đang mở (R-01-03-10, DC-12; có `IX_Service_UnitId`; entity theo khách sạn, module Dịch vụ sở hữu; cột NULL được phép — dịch vụ Nature 1 không có đơn vị, hàng NULL KHÔNG tính). Ràng buộc như `Product`. |
| `ApplicationUser` | `(lookup, external)` Core | — | không (lõi) | cột kiểm toán `CreatedUser` / `UpdatedUser` — gắn tên qua dịch vụ ánh xạ người dùng của lõi. |

## 4. Entity tree

```
Unit (root, IAggregateRoot, IHotelScoped)         — no children (single-entity); module/controller = MeasureUnit (D-02)
├── (đọc) Service@Main                            — lookup, external, chỉ đếm Service.UnitId (không con, không cascade)
└── (đọc) Product@Main                            — lookup, external, chỉ đếm Product.UnitId (không con, không cascade)
```

**Atomic API scopes:**
- Create → INSERT `Unit` (+ nhật ký từng trường); `HotelId` do máy chủ gán
- Edit → UPDATE `Unit` (+ nhật ký từng trường đã đổi); đổi `Name` khi còn tham chiếu: xem 5.5 / 9.6; `Status` true → false: xem 9.5
- Delete → REJECT khi còn `Service` hoặc `Product` tham chiếu (đếm ở dịch vụ, KHÔNG có FK / DB cascade), ngược lại DELETE thật một dòng; KHÔNG xoá mềm (R-01-03-9, R-01-03-10; `Unit` không có `IsDeleted`)

## 5. Functions / Endpoints

**Quick nav:** [SearchPaged](#51-searchpaged) · [Count](#52-count) · [GetById](#53-getbyid) · [Create](#54-create) · [Edit ⭐](#55-edit) · [Delete](#56-delete) · [CountReferences ⭐](#57-countreferences)

---

### 5.1 SearchPaged
**`GET /api/main/MeasureUnit/SearchPaged`** · Permission: Index

**Input fields:**
| Field | Type | Required | Default | Note |
|---|---|---|---|---|
| PageIndex | int | no | 1 | 1-based |
| PageSize | int | no | **50** (R-01-03-18, BR-M01-040) | tối đa **100** (`listStandard.pageSize`, spec-lint R83 LS8) — xem 9.14 |
| SortBy / SortType | string | no | `Id` / giảm dần | cho phép sắp theo: Id, Code, Name, Status, CreatedDate, UpdatedDate |
| Code | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Mã — UI-01-03-1) |
| Name | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Tên) |
| Status | bool | no | — | lọc Sử dụng / Ngừng sử dụng (ô tìm ở cột Trạng thái + hàng chip, xem 5.2) |

**Phạm vi (mọi endpoint):** chỉ bản ghi của khách sạn đang mở (R-01-03-17); thao tác theo `Id` với bản ghi khách sạn khác ⇒ máy chủ từ chối (403); đơn vị chưa gán khách sạn ⇒ bị chặn.

**Business behavior — Filter:**
1. Tìm theo Mã (chứa chuỗi, không phân biệt hoa thường).
2. Tìm theo Tên (chứa chuỗi, không phân biệt hoa thường).
3. Lọc theo Trạng thái (một giá trị: Sử dụng hoặc Ngừng sử dụng; bỏ trống = Tất cả).
4. KHÔNG có ô tìm nhanh riêng ngoài lưới (UI-01-03-1, luật L4); "tìm theo `Code` hoặc `Name`" của luồng Xem vẫn làm được bằng hai ô ở tiêu đề cột.

**Business behavior — Sort:** mặc định `Id` giảm dần (R-01-03-18); cột cho phép sắp như bảng trên; `SortBy` không hợp lệ ⇒ rơi về mặc định, không báo lỗi.

**Outcomes:**
- Trả danh sách phân trang kèm tổng số dòng và thông tin trang.
- Cột hiển thị: Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa (F-01-03, bảng Tác động bảng — SELECT).

**Edge cases:** [9.14](#914-cỡ-trang-mặc-định-50-tối-đa-100)

---

### 5.2 Count
**`GET /api/main/MeasureUnit/Count`** · Permission: Index

**Why exist:** hàng chip trạng thái "Tất cả · Sử dụng · Không sử dụng" kèm số đếm ở đầu danh sách (M1) — số bản ghi theo từng giá trị Trạng thái.

**Input fields:** cùng bộ lọc với SearchPaged, TRỪ cột Trạng thái (chính cột chip) và phân trang.

**Business behavior:**
1. Áp bộ lọc Mã / Tên đang có (nếu người dùng đã gõ ở tiêu đề cột).
2. Đếm số bản ghi theo Sử dụng, Không sử dụng; "Tất cả" = tổng hai nhóm.

**Outcomes:** trả hai số đếm (Sử dụng, Không sử dụng) + tổng.

---

### 5.3 GetById
**`GET /api/main/MeasureUnit/GetById/{id}`** · Permission: Index

**Input fields:** `id` (int, bắt buộc).

**Business behavior:** nạp lại bản ghi MỚI NHẤT theo Id trước khi mở hộp sửa (F-01-03 — luồng Sửa bước 1); bản ghi khách sạn khác ⇒ 403 (R-01-03-17).

**Outcomes:**
- Có bản ghi → trả đủ Mã, Tên, Trạng thái, các cột kiểm toán.
- Không còn bản ghi → báo "Dữ liệu không tồn tại" (bảng Ngoại lệ của F-01-03, tình huống NOT_FOUND).

---

### 5.4 Create
**`POST /api/main/MeasureUnit/Create`** · Permission: Edit

**Input fields:**
| Field | Type | Required | Validation | Nguồn |
|---|---|---|---|---|
| Code | string | yes | bỏ khoảng trắng đầu / cuối rồi mới kiểm; ≤ 50; chỉ chữ không dấu, chữ số, `_`, `-`; duy nhất | R-01-03-1, BR-M01-001/047/048 |
| Name | string | yes | bỏ khoảng trắng đầu / cuối; ≤ 100 (tính sau khi bỏ khoảng trắng); duy nhất | R-01-03-2, BR-M01-003/047 |
| Status | bool | no | mặc định bật (Sử dụng) | R-01-03-7, BR-M01-009 |

**Business behavior:**
1. Bỏ khoảng trắng đầu / cuối của Mã và Tên, rồi kiểm bắt buộc, độ dài, tập ký tự của Mã (kiểm ở máy chủ, kể cả gọi thẳng API).
2. Kiểm trùng Mã rồi trùng Tên với MỌI bản ghi CỦA KHÁCH SẠN đang mở, kể cả bản ghi Ngừng sử dụng, không phân biệt hoa thường.
3. Ghi `HotelId` của khách sạn đang mở (client không gửi); điền ngày tạo / người tạo (người đang đăng nhập); người dùng không nhập (R-01-03-15).
4. Ghi bản ghi; ghi nhật ký thao tác cùng giao dịch (R-01-03-16, A-67).
5. Hộp thoại đóng và danh sách nạp lại (UI-01-03-3).

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Mã / Tên rỗng → "Mã không được để trống" / "Tên không được để trống" dưới đúng ô (REQUIRED).
- Vượt độ dài → "Mã tối đa 50 ký tự" / "Tên tối đa 100 ký tự" (LENGTH).
- Mã sai tập ký tự → "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối" (CODE_CHARSET).
- Mã trùng → "Mã đã tồn tại"; Tên trùng → "Tên đã tồn tại" (DUPLICATE; dưới đúng ô, không ghi — R-01-03-5).

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng) · [9.3](#93-mã-hoặc-tên-rỗng--vượt-độ-dài--sai-tập-ký-tự)

---

### 5.5 Edit ⭐
**`PUT /api/main/MeasureUnit/Edit`** · Permission: Edit

**Input fields:** như Create + `Id` (bắt buộc) + `ConfirmUnitRename`:
| Field | Type | Required | Validation | Nguồn |
|---|---|---|---|---|
| Id | int | yes | bản ghi phải còn | F-01-03 luồng Sửa |
| Code · Name · Status | như Create | — | không trường nào bị khoá sau khi tạo, kể cả Mã | R-01-03-6, BR-M01-008 |
| **ConfirmUnitRename** | bit | no | mặc định **false**; ĐẦU VÀO của lệnh Sửa, KHÔNG phải cột của `Unit` (không lưu, không ở DTO đọc, không là ô trên form) — chỉ giao diện đặt true sau khi người dùng xác nhận hộp M5 | R-01-03-12, BR-M01-056 |

**Business behavior:**
1. Nạp bản ghi theo Id; không còn ⇒ báo không tồn tại; khách sạn khác ⇒ 403.
2. Bỏ khoảng trắng đầu / cuối, kiểm như Create; kiểm trùng trong khách sạn, LOẠI TRỪ chính bản ghi đang sửa (R-01-03-5); `HotelId` không đổi.
3. **Kiểm đổi tên (R-01-03-11, R-01-03-12):** nếu `Name` (sau khi bỏ khoảng trắng đầu / cuối) KHÁC `Name` đang lưu — so từng ký tự, chỉ đổi hoa-thường hay dấu cũng tính là đổi (9.15) — thì máy chủ đếm tham chiếu trong khách sạn đang mở (hai bảng `Service`, `Product`, xem 5.7). Đếm > 0 VÀ `ConfirmUnitRename` ≠ true ⇒ TỪ CHỐI, KHÔNG ghi gì, trả "Đơn vị tính đang được sử dụng, cần xác nhận đổi tên" (mã lỗi logic **UNIT_RENAME_UNCONFIRMED**, F-01-03 bảng Ngoại lệ) — kể cả khi gọi thẳng API không qua giao diện. `Name` không đổi hoặc đếm = 0 ⇒ bỏ qua tham số (không cảnh báo); tham số true khi `Name` không đổi cũng bị bỏ qua. Đổi `Code` KHÔNG cảnh báo vì bản ghi khác tham chiếu theo `Id` (R-01-03-12).
4. Ghi người sửa / ngày sửa (R-01-03-15); ghi nhật ký MỘT dòng cho mỗi trường đổi (A-67). `ConfirmUnitRename` không phải trường dữ liệu nên KHÔNG có dòng nhật ký.
5. Việc cảnh báo khi `Status` đổi true → false (M4, R-01-03-8) là bước ĐẶT TRƯỚC khi gọi Lưu, ở giao diện; máy chủ Edit KHÔNG đòi cờ xác nhận cho việc này `[AI-PROPOSED; NEEDS CONFIRMATION: có ép xác nhận ngừng sử dụng ở máy chủ không — mặc định KHÔNG, như GuestClass]`.
6. Một lần Lưu vừa đổi `Name` vừa tắt `Status`: giao diện hiện M5 TRƯỚC M4; từ chối ở hộp nào cũng KHÔNG gọi Edit (R-01-03-13). Chỉ khi cả hai hộp được xác nhận, giao diện gửi MỘT lệnh Edit duy nhất mang `ConfirmUnitRename = true`.
7. Đóng hộp thoại, nạp lại danh sách.

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Bản ghi không còn → "Dữ liệu không tồn tại" (NOT_FOUND).
- Trùng / sai định dạng → như Create.
- Đổi tên khi còn tham chiếu mà chưa xác nhận → "Đơn vị tính đang được sử dụng, cần xác nhận đổi tên" (UNIT_RENAME_UNCONFIRMED), không ghi.

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng) · [9.4](#94-đổi-mã-khi-bản-ghi-khác-đang-tham-chiếu) · [9.5](#95-ngừng-sử-dụng-khi-còn-tham-chiếu) · [9.6](#96-đổi-tên-khi-còn-tham-chiếu) · [9.7](#97-một-lần-lưu-vừa-đổi-tên-vừa-tắt-trạng-thái) · [9.9](#99-sửa-hoặc-xoá-bản-ghi-không-còn) · [9.12](#912-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá) · [9.15](#915-so-sánh-name-để-xác-định-có-đổi-tên)

---

### 5.6 Delete
**`DELETE /api/main/MeasureUnit/Delete/{id}`** · Permission: Delete

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Nạp bản ghi; không còn ⇒ báo không tồn tại; khách sạn khác ⇒ 403.
2. Đếm bản ghi `Service` và `Product` của khách sạn đang mở đang tham chiếu `UnitId` (DC-12, R-01-03-9, R-01-03-10).
3. Tổng > 0 ⇒ CHẶN, giữ bản ghi; người dùng chỉ còn cách Ngừng sử dụng (R-01-03-9, R-01-03-10).
4. Tổng = 0 ⇒ xoá THẬT một dòng (không xoá mềm), ghi nhật ký cùng giao dịch (R-01-03-16).
5. Mã / Tên của bản ghi đã xoá thật được dùng lại (R-01-03-4).

**Outcomes:**
- Xoá được → trả bản ghi vừa xoá; đóng hộp thoại, nạp lại danh sách.
- Còn tham chiếu → "Không thể xoá vì đã có N bản ghi khác sử dụng" (IN_USE; N = tổng hai bảng).
- Không còn → "Dữ liệu không tồn tại".

**Edge cases:** [9.8](#98-xoá-khi-còn-tham-chiếu) · [9.9](#99-sửa-hoặc-xoá-bản-ghi-không-còn) · [9.12](#912-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá)

---

### 5.7 CountReferences ⭐
**`GET /api/main/MeasureUnit/CountReferences/{id}`** · Permission: Index `[AI-PROPOSED]` — xem QUESTION Q2

**Why exist:** F-01-03 buộc giao diện biết số tham chiếu TRƯỚC khi hiện hộp xác nhận: (a) Xoá — đếm trước, có tham chiếu thì chặn và KHÔNG hiện xác nhận xoá (luồng Xoá bước 1–3); (b) đổi Trạng thái bật → tắt rồi Lưu — đếm > 0 thì hiện cảnh báo M4 kèm số theo từng bảng (R-01-03-8, BR-M01-039); (c) đổi `Name` rồi Lưu — đếm > 0 thì hiện cảnh báo M5 nêu tổng và số theo từng bảng (R-01-03-11, BR-M01-056). Máy chủ Delete / Edit vẫn tự đếm lại (không tin giao diện).

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Nạp theo Id: đơn vị của khách sạn khác ⇒ 403; không còn ⇒ danh sách rỗng. Đếm `Service` có `UnitId` = id và `Product` có `UnitId` = id TRONG khách sạn đang mở (R-01-03-8, R-01-03-9; A-97).
2. Trả danh sách (tên bảng, số lượng) — một phần tử cho mỗi bảng có số đếm > 0 (`Service`, `Product`); danh sách rỗng = không bị cản; tổng N = cộng các số đếm `[AI-PROPOSED — cùng hình dạng với GuestClass, hợp đồng "chỉ trả mục > 0" của lõi]`.
3. Thêm bảng tham chiếu khác về sau không đổi giao diện (QP-5).

**Outcomes:** trả danh sách tham chiếu theo từng bảng; tổng = 0 nghĩa là xoá / ngừng sử dụng / đổi tên không bị cản và không cảnh báo.

**Performance:** một phép kiểm tồn tại và hai phép đếm có chỉ mục `IX_Service_UnitId`, `IX_Product_UnitId` (đã có trong DDL).
**Security:** chỉ đọc, không lộ dữ liệu dịch vụ / sản phẩm — chỉ số đếm. **Edge cases:** [9.5](#95-ngừng-sử-dụng-khi-còn-tham-chiếu) · [9.6](#96-đổi-tên-khi-còn-tham-chiếu) · [9.8](#98-xoá-khi-còn-tham-chiếu) · [9.13](#913-đếm-tham-chiếu-khi-bảng-service--product-chưa-có-trong-csdl)

## 6. Validation rules

| Field | Rules | Source |
|---|---|---|
| Code | bắt buộc · bỏ khoảng trắng đầu / cuối trước khi kiểm và lưu · ≤ 50 · chỉ chữ không dấu (a–z, A–Z), chữ số, `_`, `-`, không khoảng trắng giữa · duy nhất TRONG một khách sạn, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng · SỬA ĐƯỢC sau khi tạo | R-01-03-1, R-01-03-3, R-01-03-6; BR-M01-001/002/005/008/047/048; A-97; DDL `CK_Unit_Code`, `UX_Unit_HotelId_Code` |
| Name | bắt buộc · bỏ khoảng trắng đầu / cuối · ≤ 100 (đếm sau khi bỏ khoảng trắng) · duy nhất như Code · đổi khi còn tham chiếu cần `ConfirmUnitRename = true` | R-01-03-2, R-01-03-4, R-01-03-11, R-01-03-12; BR-M01-003/004/005/047/056; A-97; DDL `CK_Unit_Name`, `UX_Unit_HotelId_Name` |
| Status | bit · mặc định true (Sử dụng) · phân loại bật / tắt, KHÔNG vòng đời | R-01-03-7, BR-M01-009; A-60; DDL `DF_Unit_Status` |
| ConfirmUnitRename | bit · mặc định false · ĐẦU VÀO của lệnh Sửa, không lưu, không có cột · chỉ có nghĩa khi `Name` đổi và còn tham chiếu | R-01-03-12, BR-M01-056 |
| CreatedDate / CreatedUser | máy chủ điền khi tạo; dữ liệu nạp ghi `CreatedUser = 0` | R-01-03-15, A-59 |
| UpdatedDate / UpdatedUser | để trống tới lần sửa đầu; máy chủ điền mỗi lần sửa | R-01-03-15 |
| HotelId | `int NOT NULL`; máy chủ gán từ khách sạn đang mở lúc tạo, bất biến; không phải ô nhập, không có trong lệnh | R-01-03-17, A-97, A-83 |

Câu báo lỗi: theo bảng "Ngoại lệ & mã lỗi" của F-01-03 (rỗng, vượt độ dài, sai tập ký tự, trùng, không còn, còn tham chiếu, đổi tên chưa xác nhận) — câu cụ thể ở 5.4 / 5.5 / 5.6. Tên mã (REQUIRED, LENGTH, CODE_CHARSET, DUPLICATE, NOT_FOUND, IN_USE, UNIT_RENAME_UNCONFIRMED) là tên GỢI Ý `[AI đề xuất]` của F-01-03 — "mã lỗi kỹ thuật chốt ở GĐ 6"; PRD này dùng làm nhãn truy vết, KHÔNG đặt chuỗi mã vào hợp đồng (xem §10).

## 7. Permission matrix

Tên quyền = `Controller/Action` ở SSO (A-09, R67); mã `M01-F03-VIEW/-ADD/-EDIT/-DELETE` của SRS chỉ là cột truy vết.

| Endpoint | Permission |
|---|---|
| SearchPaged · Count · GetById · CountReferences | `[AuthorizePermission("Index")]` |
| Create · Edit | `[AuthorizePermission("Edit")]` |
| Delete | `[AuthorizePermission("Delete")]` |
| Export · Import · BatchDelete | KHÔNG có (UI-01-03-2) |

Quyền cần seed ở SSO (`permission_registry: sso`, `@AppCode = hms`; dev tự chạy): `MeasureUnit/Index`, `MeasureUnit/Edit`, `MeasureUnit/Delete` — theo `02-MeasureUnit.md` "Quyền cần seed" (KHÔNG `Export` / `Import`). `Detail` (bộ mặc định của prompt) ĐÃ BỎ khỏi script SSO — KHÔNG endpoint nào dùng (màn xem riêng không có — danh mục, D11) (A-140 C1 / A-145).

## 8. State machine

_(không có)_ — `Status` là bit phân loại Sử dụng / Ngừng sử dụng, không có chuyển trạng thái ràng buộc (A-60). Đổi bật → tắt chỉ kèm bước cảnh báo tham chiếu (9.5); đổi tắt → bật không điều kiện.

## 9. Edge cases

### 9.1 Mã hoặc Tên trùng
- **Trigger:** thêm / sửa với Mã (hoặc Tên) đã có — kể cả khác hoa thường ("a1" ↔ "A1"), kể cả bản ghi đã Ngừng sử dụng.
- **Detection:** App-layer pre-check trùng Mã, trùng Tên (loại trừ chính bản ghi khi sửa) trong khách sạn đang mở + DB UNIQUE `UX_Unit_HotelId_Code`, `UX_Unit_HotelId_Name` bắt race condition.
- **Handling:** Reject với message "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng ô; không ghi (R-01-03-5).
- **Tranh chấp (A-145):** hai lượt Thêm / Sửa cùng Mã (hoặc Tên) đều qua bước kiểm trước ⇒ chỉ mục duy nhất chặn lượt sau; máy chủ đọc TÊN chỉ mục (`UX_Unit_HotelId_Code` / `_Name`) và trả đúng câu của bước kiểm trước («Mã đơn vị tính 'X' đã tồn tại» / «Tên đơn vị tính 'X' đã tồn tại») kèm `field` `Code` / `Name` ⇒ lỗi dưới đúng ô; không nhận ra chỉ mục ⇒ câu chung «Mã hoặc Tên … đã tồn tại» không kèm `field`. Không ghi gì (giao dịch huỷ).
- **Confidence:** ✅ Cert
- **Why/Alternative considered:** Mã / Tên của bản ghi chỉ ngừng sử dụng KHÔNG được dùng lại; của bản ghi đã xoá thật thì được (R-01-03-4). Hai khách sạn khác nhau được dùng cùng Mã / Tên (A-97).

### 9.2 Dùng lại Mã / Tên sau khi xoá
- **Trigger:** tạo đơn vị mới trùng Mã / Tên với đơn vị đã xoá thật.
- **Detection:** chỉ mục duy nhất chỉ xét các dòng còn tồn tại.
- **Handling:** cho phép (R-01-03-4).
- **Confidence:** ✅ Cert

### 9.3 Mã hoặc Tên rỗng / vượt độ dài / sai tập ký tự
- **Trigger:** chuỗi rỗng hoặc toàn khoảng trắng; Mã > 50 hoặc Tên > 100 ký tự (sau khi bỏ khoảng trắng); Mã có khoảng trắng giữa, dấu tiếng Việt hoặc ký tự khác `_` `-`; gọi thẳng API bỏ qua giao diện.
- **Detection:** Validator-layer ở máy chủ + DB CHECK `CK_Unit_Code` / `CK_Unit_Name` làm lưới an toàn.
- **Handling:** Reject với message dưới đúng ô: "Mã không được để trống" / "Tên không được để trống" · "Mã tối đa 50 ký tự" / "Tên tối đa 100 ký tự" · "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối".
- **Confidence:** ✅ Cert

### 9.4 Đổi Mã khi bản ghi khác đang tham chiếu
- **Trigger:** sửa Mã của đơn vị đã gán cho dịch vụ / sản phẩm.
- **Detection:** không phát hiện — bản ghi khác lưu `UnitId`, không lưu Mã.
- **Handling:** cho phép, KHÔNG cảnh báo; liên kết không vỡ (R-01-03-6, R-01-03-12, BR-M01-008).
- **Confidence:** ✅ Cert

### 9.5 Ngừng sử dụng khi còn tham chiếu
- **Trigger:** sửa, công tắc Trạng thái đổi từ bật sang tắt, bấm Lưu.
- **Detection:** giao diện gọi đếm tham chiếu (5.7); tổng > 0.
- **Handling:** hiện cảnh báo M4 "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng (Dịch vụ, Sản phẩm); Xác nhận ⇒ ghi; Từ chối ⇒ không ghi, giữ hộp thoại sửa (R-01-03-8, BR-M01-039). Tổng = 0 ⇒ ghi thẳng, không cảnh báo.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (máy chủ KHÔNG ép cờ xác nhận ngừng sử dụng — chỉ giao diện chặn; xem 5.5 bước 5)
- **Why/Alternative considered:** ép cờ xác nhận ngừng sử dụng ở máy chủ (an toàn hơn khi gọi thẳng API) cần thêm trường lệnh — nguồn chỉ yêu cầu ép cho ĐỔI TÊN (R-01-03-12), không cho ngừng sử dụng `[NEEDS CONFIRMATION: máy chủ có ép xác nhận khi ngừng sử dụng đơn vị còn tham chiếu không — mặc định KHÔNG]`.

### 9.6 Đổi tên khi còn tham chiếu
- **Trigger:** sửa `Name` (giá trị sau khi bỏ khoảng trắng khác giá trị đang lưu — chỉ đổi hoa-thường hay dấu cũng là đổi) của đơn vị còn `Service` / `Product` tham chiếu.
- **Detection:** giao diện: so `Name` đã chuẩn hoá với giá trị đang lưu rồi gọi đếm tham chiếu (5.7); máy chủ: kiểm lại trong Edit (5.5 bước 3) — không tin giao diện.
- **Handling:** giao diện hiện M5 "Đơn vị tính đang được N bản ghi khác sử dụng: Dịch vụ n; Sản phẩm n. Đổi tên làm các bản ghi đó hiển thị tên mới đi kèm số lượng đã ghi. Xác nhận đổi tên?" (R-01-03-11, BR-M01-056, D91); Xác nhận ⇒ gửi Edit với `ConfirmUnitRename = true`; Từ chối ⇒ không ghi, giữ hộp thoại sửa. Gọi thẳng API khi `ConfirmUnitRename` ≠ true ⇒ máy chủ từ chối "Đơn vị tính đang được sử dụng, cần xác nhận đổi tên" (UNIT_RENAME_UNCONFIRMED), không ghi (R-01-03-12). `Name` không đổi hoặc đếm = 0 ⇒ không cảnh báo.
- **Confidence:** ✅ Cert
- **Why/Alternative considered:** F-01-03 UI-01-03-4: M5 nêu tổng và số theo từng bảng (phương án khác — chỉ một dòng tổng — ít thông tin hơn SRS BR-M01-056).

### 9.7 Một lần Lưu vừa đổi tên vừa tắt trạng thái
- **Trigger:** sửa, vừa đổi `Name` vừa đổi `Status` bật → tắt, bấm Lưu, đơn vị còn tham chiếu.
- **Detection:** giao diện thấy cả hai thay đổi sau một lần đếm tham chiếu.
- **Handling:** hộp đổi tên M5 hiện TRƯỚC hộp ngừng sử dụng M4; từ chối ở hộp nào cũng KHÔNG ghi gì (không gọi Edit); xác nhận cả hai ⇒ MỘT lệnh Edit duy nhất với `ConfirmUnitRename = true` (R-01-03-13; OQ-M01-017 đã đóng, D91).
- **Confidence:** ✅ Cert

### 9.8 Xoá khi còn tham chiếu
- **Trigger:** bấm Xoá trong hộp sửa, còn `Service` hoặc `Product` trỏ tới đơn vị.
- **Detection:** đếm tham chiếu trước khi hiện xác nhận (giao diện) và đếm lại ở máy chủ khi xoá.
- **Handling:** Reject với message "Không thể xoá vì đã có N bản ghi khác sử dụng"; giữ bản ghi; người dùng có thể tắt công tắc Trạng thái thay vì xoá (R-01-03-9, R-01-03-10, BR-M01-011/012/023).
- **Confidence:** ✅ Cert

### 9.9 Sửa hoặc xoá bản ghi không còn
- **Trigger:** hai quản trị viên thao tác cùng bản ghi; bản ghi đã bị xoá.
- **Detection:** nạp theo Id không thấy.
- **Handling:** Reject với message "Dữ liệu không tồn tại".
- **Confidence:** ✅ Cert

### 9.10 Khách sạn mới — được nạp sẵn đơn vị tính chuẩn (A-107)
- **Trigger:** khách sạn mới được tạo (sự kiện EV-18 của module Hotel).
- **Detection:** bên nhận EV-18 `HotelDefaultsHotelCreatedHandler` (đồng bộ, CÙNG giao dịch tạo khách sạn, sau bản ghi con).
- **Handling:** nạp 19 đơn vị tính của `HotelStandardCatalog.Units` cho khách sạn VỪA tạo (CAI «Cái», CHAI, LON, DEM «Đêm», GIO «Giờ», PHAN, LY, HOP, GOI, BO, KG, LIT, TUI, CHIEC, LUOT, LAN, NGAY, NGUOI, CHUYEN; Trạng thái Sử dụng) bằng đường ghi hẹp `AddForNewHotelAsync` (H1b — chỉ INSERT, chỉ khách sạn vừa INSERT trong chính giao dịch); KHÔNG nhật ký riêng (nhật ký tạo khách sạn là MỘT dòng); đụng chỉ mục duy nhất ⇒ rollback cả việc tạo khách sạn (`HOTEL_DEFAULTS_CONFLICT`). Sau khi nạp, dòng chuẩn là bản ghi THƯỜNG: sửa / ngừng / xoá như mọi đơn vị tính. Script CÀI ĐẶT vẫn KHÔNG nạp dữ liệu khởi tạo và KHÔNG ghi `SeedLedger` (R-01-03-14, R-01-03-19; A-97); module KHÔNG có endpoint seed. Danh sách trống chỉ còn khi quản trị viên tự xoá hết (màn rỗng + nút Thêm).
- **Confidence:** ✅ Cert (A-107 thay «LÀM SAU» của A-97; mã: `HotelDefaultsHotelCreatedHandler.cs:145-151` + `HotelStandardCatalog.cs`) — đổi 2026-12-03 A-145.

### 9.11 Đơn vị Ngừng sử dụng trong module khác
- **Trigger:** ô chọn đơn vị khi TẠO MỚI dịch vụ / sản phẩm ở MOD-02.
- **Detection:** bản ghi `Status = false`.
- **Handling:** bị ẩn khỏi ô chọn khi tạo mới; vẫn hiển thị đúng ở dữ liệu lịch sử và báo cáo đã gắn nó (R-01-03-7, BR-M01-010). Ô chọn của module Sản phẩm / Dịch vụ nạp qua API CÓ PHẠM VI của chính module đó (`Product/SearchUnits`, `Service/SearchUnits` — §11): trả MỌI đơn vị của khách sạn đang mở kèm cờ `Status` để bên dùng tự lọc; đơn vị của khách sạn khác bị từ chối ở mọi đường ghi (R-02-10-8, R-02-11-5).
- **Confidence:** ⚠️ Verify `[AI-PROPOSED]` — cách lọc phía module dùng (không phải module này).

### 9.12 Có tham chiếu mới giữa lúc đếm và lúc ghi / xoá
- **Trigger:** `Service` / `Product` mới trỏ tới đơn vị ngay sau lần đếm, trước khi Lưu (đổi tên) hoặc Xoá.
- **Detection:** máy chủ đếm lại ngay trước khi ghi (đổi tên) hoặc xoá, trong cùng giao dịch; giao dịch XOÁ chạy ở mức **SERIALIZABLE** (khoá khoảng đọc tới khi commit — A-140 C3, lessons #26).
- **Handling:** Xoá: nếu lúc đếm lại đã > 0 ⇒ chặn như 9.8; dịch vụ / sản phẩm gắn đơn vị chen vào SAU lần đếm lại phải chờ giao dịch xoá kết thúc (hoặc một bên bị huỷ vì bế tắc và làm lại). Đổi tên: nếu lúc đếm lại > 0 mà giao diện đã hiểu là "không cần xác nhận" (`ConfirmUnitRename` ≠ true) ⇒ từ chối như 9.6 và giao diện nạp lại; đổi tên CÓ đếm (chưa xác nhận) chạy đếm + ghi trong MỘT giao dịch **SERIALIZABLE** (A-145, lessons #26) — dịch vụ / sản phẩm gắn đơn vị chen vào phải chờ; nạn nhân bế tắc 1205 ⇒ «Dữ liệu vừa được người khác đổi cùng lúc — chưa ghi gì. Hãy tải lại rồi thử lại.», không ghi, không nhật ký. Không đổi tên / đã xác nhận ⇒ không đếm, giữ mức mặc định. Không có khoá ngoại vật lý (A-60).
- **Confidence:** ✅ Cert (Xoá — A-140; đổi tên — A-145)

### 9.13 Đếm tham chiếu khi bảng Service / Product chưa có trong CSDL
- **Trigger:** triển khai MOD-01 trước khi bảng `Service` / `Product` (MOD-02) được tạo.
- **Detection:** bảng thiếu khi đếm.
- **Handling:** theo luật B2, model + repository của `Service` và `Product` do module này tạo (chỉ đọc); bảng vật lý do script cài đặt của MOD-02. Thứ tự cài đặt: tạo bảng `Service`, `Product` trước khi bật Xoá / Ngừng sử dụng / đổi tên `[AI-PROPOSED]`.
- **Confidence:** ⚠️ Verify

### 9.14 Cỡ trang mặc định 50, tối đa 100
- **Trigger:** mở danh sách; người dùng đổi số dòng / trang.
- **Detection:** tham số PageSize ngoài 1…100.
- **Handling:** mặc định 50 dòng; vượt 100 ⇒ cắt về 100 (R-01-03-18, BR-M01-040, F-01-03 luồng Xem). Khai ở `model.yaml → root.listStandard.pageSize: { default: 50, max: 100 }` (R83 LS8): FE đọc `default`, BE đọc `default` + `max`.
- **Confidence:** ✅ Cert

### 9.15 So sánh Name để xác định có đổi tên
- **Trigger:** sửa; người dùng gõ lại `Name` chỉ khác hoa-thường ("chai" ↔ "Chai"), dấu ("Dem" ↔ "Đêm") hoặc thừa / thiếu khoảng trắng đầu / cuối.
- **Detection:** so `Name` mới (đã bỏ khoảng trắng đầu / cuối) với `Name` đang lưu theo từng ký tự (phân biệt hoa-thường và dấu); chỉ khác khoảng trắng đầu / cuối ⇒ KHÔNG phải đổi tên.
- **Handling:** khác ⇒ tính là đổi tên (R-01-03-11, BR-M01-056); kiểm trùng Tên ở 9.1 vẫn không phân biệt hoa thường và loại trừ chính bản ghi nên đổi "chai" → "Chai" KHÔNG báo trùng. Chuẩn hoá Unicode về dạng dựng sẵn (NFC) trước khi so để gõ tổ hợp / dựng sẵn không bị tính nhầm là đổi `[AI-PROPOSED]`.
- **Confidence:** ⚠️ Verify `[AI-PROPOSED]` — phần chuẩn hoá Unicode không có trong nguồn.

### 9.16 Sửa bản ghi người khác vừa đổi
- **Trigger:** hai người cùng mở hộp Sửa cùng một đơn vị tính; người thứ nhất Lưu trước khi người thứ hai Lưu.
- **Detection:** lệnh Sửa mang `ExpectedUpdatedDate` = mốc `UpdatedDate` (chưa sửa ⇒ `CreatedDate`) lúc mở hộp; máy chủ so theo tick với mốc đang lưu, và `UpdatedDate` là concurrency token nên người khác ghi chen giữa lúc so và lúc lưu cũng bị bắt (A-140 C2).
- **Handling:** Reject ERR-STATE «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại» (trường `ExpectedUpdatedDate`), KHÔNG ghi, KHÔNG nhật ký; giao diện nạp lại bản mới nhất vào hộp. «Lưu» giữ hộp mở dùng mốc của bản vừa lưu nên lưu lần hai của CHÍNH người dùng không bị chặn. Thiếu mốc ⇒ 400 «Thiếu mốc thời gian của bản ghi — hãy tải lại rồi làm lại».
- **Confidence:** ✅ Cert (A-140, dev «chốt hết theo đề xuất»)

## 10. Notes

- **Nguồn quy tắc:** `F-01-03-don-vi-tinh.md` R-01-03-1…19 (dẫn BR-M01-xxx ở cột nguồn từng dòng §6 / §9).
- **Tên module ≠ tên entity (D-02, S9):** thư mục spec = `module:` = controller = `MeasureUnit` (route `api/main/MeasureUnit`, tên quyền `MeasureUnit/…`); entity / bảng giữ `Unit` ⇒ `module.yaml` khai `rootEntity: Unit`; dịch vụ / DTO / lệnh theo entity (`IUnitService`, `UnitDTO`, `CreateUnitCommand`…) theo `conventions.yaml → domain.modulePattern.derivation`.
- **Code là khoá tự nhiên NHƯNG KHÔNG dùng shorthand `naturalKey: Code`:** vocabulary ép `^[a-z0-9-]+$` và `GetByCode`; luật thật của đơn vị tính khác (cho chữ HOA, `_`; không tra theo Code — R-01-03-1, R-01-03-6). Regex khai tay ở `model.yaml` (`pattern` + `patternMessage`) vì nguồn nêu rõ định dạng (BR-M01-048).
- **`ConfirmUnitRename` (R-01-03-12):** ĐẦU VÀO của lệnh Sửa, không lưu ở `Unit`. Khung lấy kiểu trường của lệnh từ `model.yaml` (`commandOnly: true` = trường phụ trợ KHÔNG map cột DB, không vào DTO đọc) ⇒ khai ở đó rồi dùng khối `commands:` của `api.yaml` để chỉ `EditUnitCommand` mang nó, `CreateUnitCommand` thì không (DEVIATION D1).
- **Mã lỗi `UNIT_RENAME_UNCONFIRMED`:** tên gợi ý của F-01-03; khung KHÔNG có sổ mã lỗi chuỗi cho module — `APIResponse.ErrorCode` là enum đóng của lõi (`error-codes.yaml` 6.0.0), FE phân biệt lỗi nghiệp vụ bằng `Status` + `Message`. Hợp đồng ghi đúng CÂU báo ("Đơn vị tính đang được sử dụng, cần xác nhận đổi tên"); tên mã giữ làm nhãn truy vết ở PRD / `api.yaml` (GAP G1).
- **Danh sách (list):** đầu trang: `Thêm mới` (chính), `Lịch sử` (nút lõi), trợ giúp; hàng chip trạng thái; lưới ≤ 8 cột; tìm ở TIÊU ĐỀ CỘT, không ô tìm nhanh (UI-01-03-1); trạng thái hiện theo cột bool chuẩn của khung (xem §12); rỗng chưa có dữ liệu: "Chưa có đơn vị tính" + nút "Thêm đơn vị tính"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại" (F-01-03 mục Giao diện M1).
- **`listStandard.exclude: [export, import]`** + lý do: SRS MOD-01 không có xuất / nhập file và không có thao tác hàng loạt (UI-01-03-2; dev duyệt 2026-11-21). `bulk` KHÔNG thuộc tập hợp lệ của `exclude` (`exclude ⊂ {export, import}`, spec-lint R83 LS3) ⇒ "không hàng loạt" thể hiện bằng việc KHÔNG khai `BatchDelete` và `bulkActions: []`. `listStandard.pageSize: { default: 50, max: 100 }` (R83 LS8; R-01-03-18).
- **Công bố cho module khác (VW-10):** lời gọi mang khách sạn, chỉ trả bản ghi của khách sạn đó, sắp theo Name tăng dần theo bảng so sánh tiếng Việt (R-01-03-18). Hiện thực: API có phạm vi của module dùng (`SearchUnits` ở Product và Service) `[AI-PROPOSED]`; giao diện DI `VW-10` giữa các module BE (A-08) KHÔNG nằm trong 4 tệp spec ⇒ `[NEEDS CONFIRMATION: VW-10 là interface DI riêng khi module Đơn / báo cáo sinh]`.
- **Hàm đếm tham chiếu DC-12:** hiện biết đúng hai tham chiếu `Service.UnitId` + `Product.UnitId` (R-01-03-10); danh sách tham chiếu logic chưa chốt nơi giữ — QP-5 ở `MODULES.md` ⇒ tạm theo từng quy tắc `R-…` của chức năng `[NEEDS CONFIRMATION: QP-5]`.
- **Nhật ký:** một dòng `adm.Log` cho mỗi trường đổi, dạng "trường: cũ → mới" (A-67); thêm, sửa, xoá đều ghi cùng giao dịch (R-01-03-16).
- **Giờ hệ thống:** ngày kiểm toán lấy từ đồng hồ ứng dụng.
- **Quyền SSO & script SQL:** seed quyền (`MeasureUnit/Index · Edit · Delete`) là việc chạy tay của dev (A-97: KHÔNG còn script nạp đơn vị khởi tạo; script chuyển dữ liệu đang có sang từng khách sạn là việc chung của đợt A-97, ngoài module) (script khuôn `sso-register-functions.sql`, `@AppCode = hms`); không chạy trên CSDL thật khi chưa duyệt (`02-MeasureUnit.md`).
- **Collation:** đề xuất `Vietnamese_100_CI_AS` (A-60 ◐) — CSDL thật phải không phân biệt hoa thường ⇒ `[NEEDS CONFIRMATION: dev xác nhận collation — A-60]`.

## 11. CategoryData

- **Enums:** _(không có)_ — `Status` là bit thật, không enum.
- **sqlCache:** RỖNG — entity THEO KHÁCH SẠN không được `[CategorySql]` / cache danh mục (A-84 mục 4, A-97). `MinUnitDTO` (Id, Code, Name, Status) trả qua `Product/SearchUnits` và `Service/SearchUnits` (quyền Index của module dùng), Name tăng dần theo bảng so sánh tiếng Việt (R-01-03-18).

## 12. Screen inventory

**5 màn** (đã `[dev duyệt 2026-11-21]`; chi tiết ở mục Giao diện của F-01-03): 2 màn top-level + 3 hộp xác nhận bespoke (extraScreens, STUB). Feature dựng ở `features/main/measure-unit` (route BE `api/main/MeasureUnit`).

| Màn hình | Loại | Chức năng | API dùng | Quan hệ |
|---|---|---|---|---|
| `MeasureUnitList` (M1) | `list` | Danh sách phân trang 50 dòng (tối đa 100); tìm ở tiêu đề cột (Mã, Tên, Trạng thái); hàng chip trạng thái (Tất cả · Sử dụng · Không sử dụng, kèm số đếm); sắp theo Id giảm dần; nút trang: `Thêm mới`, `Lịch sử`; nút dòng: `Sửa` (bấm đúp dòng cũng mở). **KHÔNG** Xuất Excel, Nhập Excel, thao tác hàng loạt (UI-01-03-2) | SearchPaged, Count | — |
| `MeasureUnitForm` (M2) | `form-dialog` · dual · `md` | Thêm / sửa. Mã* (chữ, ≤ 50) · Tên* (chữ, ≤ 100) · Trạng thái (công tắc, bật sẵn). Nút: `Lưu` (chính), `Đóng`, `Xoá` (chỉ khi sửa) | GetById, Create, Edit, Delete | — |
| `MeasureUnitDeleteConfirm` (M3) | `confirm` · `sm` | Xác nhận xoá — CHỈ hiện khi đếm tham chiếu = 0; còn tham chiếu thì hiện lỗi "Không thể xoá vì đã có N bản ghi khác sử dụng" thay cho hộp này | CountReferences, Delete | mở từ nút `Xoá` của M2 |
| `MeasureUnitDeactivateConfirm` (M4) | `confirm` · `md` | Cảnh báo ngừng sử dụng khi còn tham chiếu: "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng; nút `Xác nhận` / `Từ chối`; Từ chối giữ hộp sửa | CountReferences, Edit | mở khi `Lưu` ở M2 với Trạng thái bật → tắt |
| `MeasureUnitRenameConfirm` (M5) | `confirm` · `md` | Cảnh báo đổi tên khi còn tham chiếu: nội dung nêu tổng N và số theo từng bảng (Dịch vụ, Sản phẩm); nút `Xác nhận đổi tên` / `Từ chối`; Xác nhận ⇒ Edit mang `ConfirmUnitRename = true`; Từ chối giữ hộp sửa. Hiện TRƯỚC M4 khi vừa đổi tên vừa tắt trạng thái (R-01-03-13) | CountReferences, Edit | mở khi `Lưu` ở M2 với `Name` đổi |

**Bố cục form (bằng lời):** ba hàng xếp dọc như hình phác M2 — Mã, Tên, Trạng thái (công tắc) — MỘT khối `kind: form` không tiêu đề nhóm. Form có 3 ô (< 5) nên luật chia nhóm C30 (SLS 3.4.0, từ 5 ô) KHÔNG áp dụng. `ConfirmUnitRename` KHÔNG phải ô trên form — giao diện tự đặt theo hộp M5. `Lịch sử` ở M1 là nút lõi (popup nhật ký) — không khai.

**Cột lưới M1:** STT · Mã (đậm, tìm) · Tên (tìm) · Trạng thái (tìm; chip) · Ngày tạo · Ngày sửa. F-01-03 M1 viết "pill có viền"; `screens.yaml` dùng cột bool chuẩn của khung (`cell: status`, preset `active`: biểu tượng ✓ / ✗ — quy ước cờ bật / tắt) như GuestClass `[NEEDS CONFIRMATION: cột Trạng thái hiện icon hay pill chữ "Sử dụng / Ngừng sử dụng" — cùng điểm mở với GuestClass]` (DEVIATION D4).

**Hàng chip trạng thái:** một cột chính = Trạng thái (bit sử dụng / không sử dụng) ⇒ chip CHỌN ĐƠN, kèm số đếm (5.2).

**Danh sách (R83):** Excel mặc định "có" bị tắt tường minh — `exclude` kèm lý do ở §10; cỡ trang 50 / 100 ở `pageSize` (9.14).

## 📋 Dev verify checklist

- [x] Mục đích section đúng business intent? (dev đã chốt prep-prompt 2026-11-21)
- [x] Vocabulary shorthand đúng? (audit standard · permission standard không Export · volume small)
- [ ] Endpoint **CountReferences** (5.7): quyền Index hay Edit? Máy chủ có ép xác nhận khi ngừng sử dụng (9.5), chỉ ép đổi tên (R-01-03-12)?
- [ ] **Edit / ConfirmUnitRename** (5.5): trường khai là `commandOnly` ở `model.yaml` + khối `commands:` ở `api.yaml` (DEVIATION D1) có chấp nhận không? Mã `UNIT_RENAME_UNCONFIRMED` chỉ là nhãn, hợp đồng dùng câu báo (GAP G1)?
- [ ] Edge cases ⚠️ Verify: 9.5, 9.10, 9.11, 9.12, 9.13, 9.15
- [ ] Ô chọn đơn vị ở module khác (`SearchUnits`): trả cả đơn vị Ngừng sử dụng kèm `Status`, bên dùng tự lọc (A-97)

Đã `status: reviewed` (dev chốt 2026-11-21; v2 theo A-97 2026-11-26) → chạy `/analyst Module:MeasureUnit`.
