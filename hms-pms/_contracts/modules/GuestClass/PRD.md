---
module: GuestClass
modulePrefix: App
dataContext: B
version: 2
bmad_artifact: PRD
format_version: 1
generated: 2026-11-21
generator: /spec-prep
status: reviewed
---

# PRD — GuestClass (Hạng khách)

> Đầu vào: `prep-prompt.md` (dev chốt `/sql-interview` 2026-11-21) · chức năng `_architecture/features/F-01-02-hang-khach.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M4) · DDL `_architecture/sql-table/GuestClass.sql`, `Customer.sql` · `_plan/prompts/01-GuestClass.md`.
> **v2 (2026-11-26, A-97):** danh mục chuyển từ DÙNG CHUNG sang THEO KHÁCH SẠN theo `F-01-02` mới và `_architecture/sql-table/GuestClass.sql`; các mục §0–§6, §9–§11 đã sửa theo. Chỗ nào còn trái thì theo `F-01-02`.
> `status: reviewed` vì dev đã nói "chốt" cho mọi điểm của prep-prompt; mọi điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`.

## 0. Executive Summary

- **Mục đích module:** danh mục THEO KHÁCH SẠN (A-97) phân hạng khách (ví dụ Thường, VIP, VVIP) để gán cho khách hàng của khách sạn đó; chỉ là nhãn CRM, không ảnh hưởng giá (R-01-02-11, BR-M01-020).
- **Stakeholders:** Quản trị viên (sửa danh mục) · module Khách hàng MOD-03 (gán hạng, đếm tham chiếu) · module Đơn MOD-06 (đọc cờ nổi bật để hiện banner).
- **Giá trị:** mỗi khách sạn tự quản bộ hạng khách của mình; cờ nổi bật bật banner khi mở đơn / Check-in (R-01-02-12).
- **Độ phức tạp:** Simple (1 entity, 6 cột nghiệp vụ + 4 cột kiểm toán, không bảng con) — nhưng có một nghiệp vụ đặc biệt: đếm tham chiếu sang bảng `Customer` trước khi xoá / ngừng sử dụng.
- **Rủi ro chính:** (1) hàm đếm tham chiếu (DC-12) chỉ biết `Customer.GuestClassId`; danh sách tham chiếu logic chưa chốt nơi giữ (QP-5, `MODULES.md`) `[NEEDS CONFIRMATION: QP-5]`; (2) Code sửa được nhưng module khác tham chiếu theo Id (R-01-02-6) nên đổi Code không vỡ liên kết.
- **Ngoài phạm vi:** Xuất / Nhập Excel, thao tác hàng loạt (UI-01-02-2, dev duyệt 2026-11-21); hiển thị banner nổi bật (thuộc MOD-06, R-01-02-12); giá theo hạng (R-01-02-11); công bố VW-10 bằng giao diện DI (xem §10).

## 1. Mục đích

Quản lý danh mục phân hạng khách (ví dụ Thường, VIP, VVIP) của MỘT khách sạn. Quản trị viên thêm / sửa / xoá hạng; hạng bật cờ "Nổi bật" là điều kiện để module Đơn hiện banner nổi bật khi mở đơn hoặc Check-in. Danh mục thuộc riêng khách sạn đang mở: bảng có `HotelId int NOT NULL`, máy chủ suy khách sạn từ đơn vị của vai trò, client KHÔNG gửi, không có ô chọn khách sạn (R-01-02-17; A-97 thay BR-M01-015; A-83, A-84).

## 2. Schema attributes (vocabulary)

```yaml
audit: standard            # CreatedDate, CreatedUser, UpdatedDate, UpdatedUser (R-01-02-15, A-59)
naturalKey: (không dùng shorthand Code)   # luật mã khác vocabulary.naturalKey.Code → xem §10
permission: standard       # Index / Edit / Delete; KHÔNG Export, KHÔNG Import (xem §7)
volume: small              # vài bản ghi mỗi khách sạn; theo khách sạn nên KHÔNG categoryData sqlCache (§11, A-97)
crud: standard             # + Count (hàng chip trạng thái) + CountReferences (đếm tham chiếu)
```

**Auto-extras** (từ `vocabulary.crud.autoExtras`): `GetByCode` KHÔNG sinh — nơi khác tham chiếu theo Id, không tra theo Code (R-01-02-6) `[AI-PROPOSED]`; `Edit{Entity}StatusCommand` KHÔNG sinh — `Status` là bit bật/tắt đi cùng form sửa, không phải enum (A-60).

## 3. SQL DDL

**Bảng sở hữu:** `GuestClass` · Nguồn DDL: `{app_contracts}/_architecture/sql-table/GuestClass.sql` (bản chép dưới đây chỉ để đọc — nguồn sự thật là tệp bảng, rules.md A3).

```sql
-- ────────────────────────────────────────────────────────────────────────────
-- 1. GuestClass — Hạng khách (root, THEO KHÁCH SẠN: HotelId NOT NULL, bất biến; A-97 thay BR-M01-015)
-- ────────────────────────────────────────────────────────────────────────────
CREATE TABLE dbo.GuestClass (
    Id            int            IDENTITY(1,1) NOT NULL,
    HotelId       int            NOT NULL,   -- khách sạn (A-97); không khoá ngoại (A-60)
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(200)  NOT NULL,
    Note          nvarchar(2000) NULL,
    IsHighlighted bit            NOT NULL CONSTRAINT DF_GuestClass_IsHighlighted DEFAULT (0),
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
-- KHÔNG có dữ liệu khởi tạo lúc CÀI ĐẶT (R-01-02-14, R-01-02-19; A-97). Khách sạn MỚI được nạp 8 hạng khách chuẩn khi tạo khách sạn (A-107 — HotelDefaultsHotelCreatedHandler + HotelStandardCatalog.GuestClasses; xem §9.8).
```

> Chỉ mục duy nhất là chỉ mục THƯỜNG, không lọc theo `Status`; so hoa thường theo collation CSDL (A-60) — nên "a1" trùng "A1" và bản ghi Ngừng sử dụng vẫn giữ chỗ TRONG khách sạn đó; khách sạn khác dùng cùng Mã / Tên được (R-01-02-3, R-01-02-4).

### Bảng dùng chung (tự tạo nếu thiếu)

| Entity | Vai trò | Nguồn DDL | Tạo | Dùng để |
|---|---|---|---|---|
| `Customer` | `(lookup, external)` — chỉ đọc, MOD-03 sở hữu | `{app_contracts}/_architecture/sql-table/Customer.sql` | model + repository (B2; hiện CHƯA có) | CHỈ đếm `Customer.GuestClassId` trong khách sạn đang mở (R-01-02-13, DC-12; `Customer` là entity theo khách sạn). KHÔNG controller / dịch vụ / DTO; KHÔNG dán DDL vào PRD; KHÔNG sửa DDL. |
| `ApplicationUser` | `(lookup, external)` Core | — | không (lõi) | cột kiểm toán `CreatedUser` / `UpdatedUser` — gắn tên qua dịch vụ ánh xạ người dùng của lõi. |

## 4. Entity tree

```
GuestClass (root, IAggregateRoot, IHotelScoped)   — no children (single-entity)
└── (đọc) Customer@Main                           — lookup, external, chỉ đếm Customer.GuestClassId (không con, không cascade)
```

**Atomic API scopes:**
- Create → INSERT `GuestClass` (+ nhật ký từng trường); `HotelId` do máy chủ gán
- Edit → UPDATE `GuestClass` (+ nhật ký từng trường đã đổi); khi `Status` đổi true → false: xem 5.5 / 9.5
- Delete → REJECT khi còn `Customer` tham chiếu (đếm), ngược lại DELETE thật một dòng; KHÔNG cascade, KHÔNG xoá mềm (R-01-02-9; `GuestClass` không có `IsDeleted`)

## 5. Functions / Endpoints

**Quick nav:** [SearchPaged](#51-searchpaged) · [Count](#52-count) · [GetById](#53-getbyid) · [Create](#54-create) · [Edit](#55-edit) · [Delete](#56-delete) · [CountReferences ⭐](#57-countreferences)

---

### 5.1 SearchPaged
**`GET /api/main/GuestClass/SearchPaged`** · Permission: Index

**Input fields:**
| Field | Type | Required | Default | Note |
|---|---|---|---|---|
| PageIndex | int | no | 1 | 1-based |
| PageSize | int | no | **50** (R-01-02-18, BR-M01-040) | tối đa **100** — xem 9.12 |
| SortBy / SortType | string | no | `Id` / giảm dần | cho phép sắp theo: Id, Code, Name, IsHighlighted, Status, CreatedDate, UpdatedDate |
| Code | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Mã — UI-01-02-1) |
| Name | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Tên) |
| Status | bool | no | — | lọc Sử dụng / Ngừng sử dụng (ô tìm ở cột Trạng thái + hàng chip, xem 5.2) |

**Phạm vi (mọi endpoint):** chỉ bản ghi của khách sạn đang mở (R-01-02-17); thao tác theo `Id` với bản ghi khách sạn khác ⇒ máy chủ từ chối (403); đơn vị chưa gán khách sạn ⇒ bị chặn.

**Business behavior — Filter:**
1. Tìm theo Mã (chứa chuỗi, không phân biệt hoa thường).
2. Tìm theo Tên (chứa chuỗi, không phân biệt hoa thường).
3. Lọc theo Trạng thái (một giá trị: Sử dụng hoặc Ngừng sử dụng; bỏ trống = Tất cả).
4. KHÔNG có ô tìm nhanh riêng ngoài lưới (UI-01-02-1, luật L4).

**Business behavior — Sort:** mặc định `Id` giảm dần (R-01-02-18); cột cho phép sắp như bảng trên; `SortBy` không hợp lệ ⇒ rơi về mặc định, không báo lỗi.

**Outcomes:**
- Trả danh sách phân trang kèm tổng số dòng và thông tin trang.
- Cột hiển thị: Mã · Tên · Ghi chú · Nổi bật · Trạng thái · Ngày tạo · Ngày sửa (F-01-02, bảng Tác động bảng — SELECT).

**Edge cases:** [9.12](#912-cỡ-trang-mặc-định-50-tối-đa-100)

---

### 5.2 Count
**`GET /api/main/GuestClass/Count`** · Permission: Index

**Why exist:** hàng chip trạng thái "Tất cả · Sử dụng · Không sử dụng" kèm số đếm ở đầu danh sách (M1) — số bản ghi theo từng giá trị Trạng thái.

**Input fields:** cùng bộ lọc với SearchPaged, TRỪ cột Trạng thái (chính cột chip) và phân trang.

**Business behavior:**
1. Áp bộ lọc Mã / Tên đang có (nếu người dùng đã gõ ở tiêu đề cột).
2. Đếm số bản ghi theo Sử dụng, Không sử dụng; "Tất cả" = tổng hai nhóm.

**Outcomes:** trả hai số đếm (Sử dụng, Không sử dụng) + tổng.

---

### 5.3 GetById
**`GET /api/main/GuestClass/GetById/{id}`** · Permission: Index

**Input fields:** `id` (int, bắt buộc).

**Business behavior:** nạp lại bản ghi MỚI NHẤT theo Id trước khi mở hộp sửa (F-01-02 — luồng Sửa bước 1); bản ghi khách sạn khác ⇒ 403 (R-01-02-17).

**Outcomes:**
- Có bản ghi → trả đủ Mã, Tên, Ghi chú, Nổi bật, Trạng thái, các cột kiểm toán.
- Không còn bản ghi → báo "Dữ liệu không tồn tại" (bảng Ngoại lệ của F-01-02).

---

### 5.4 Create
**`POST /api/main/GuestClass/Create`** · Permission: Edit

**Input fields:**
| Field | Type | Required | Validation | Nguồn |
|---|---|---|---|---|
| Code | string | yes | bỏ khoảng trắng đầu / cuối rồi mới kiểm; ≤ 50; chỉ chữ không dấu, chữ số, `_`, `-`; duy nhất | R-01-02-1, BR-M01-001/047/048 |
| Name | string | yes | bỏ khoảng trắng đầu / cuối; ≤ 200 (tính sau khi bỏ khoảng trắng); duy nhất | R-01-02-2, BR-M01-003/047 |
| Note | string | no | ≤ 2000, nhiều dòng | R-01-02-10, BR-M01-019 |
| IsHighlighted | bool | no | mặc định tắt | R-01-02-12, BR-M01-021 |
| Status | bool | no | mặc định bật (Sử dụng) | R-01-02-7, BR-M01-009 |

**Business behavior:**
1. Bỏ khoảng trắng đầu / cuối của Mã và Tên, rồi kiểm bắt buộc, độ dài, tập ký tự của Mã (kiểm ở máy chủ, kể cả gọi thẳng API).
2. Kiểm trùng Mã rồi trùng Tên với MỌI bản ghi CỦA KHÁCH SẠN đang mở, kể cả bản ghi Ngừng sử dụng, không phân biệt hoa thường.
3. Ghi `HotelId` của khách sạn đang mở (client không gửi); điền ngày tạo / người tạo (người đang đăng nhập); người dùng không nhập (R-01-02-15).
4. Ghi bản ghi; ghi nhật ký thao tác cùng giao dịch (R-01-02-16, A-67).
5. Hộp thoại đóng và danh sách nạp lại (UI-01-02-3).

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Mã / Tên rỗng → báo dưới đúng ô "Mã không được để trống" / "Tên không được để trống".
- Vượt độ dài → "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự".
- Mã sai tập ký tự → "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối".
- Mã trùng → "Mã đã tồn tại"; Tên trùng → "Tên đã tồn tại" (dưới đúng ô, không ghi — R-01-02-5).

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng) · [9.3](#93-mã-hoặc-tên-rỗng--vượt-độ-dài--sai-tập-ký-tự)

---

### 5.5 Edit
**`PUT /api/main/GuestClass/Edit`** · Permission: Edit

**Input fields:** như Create + `Id` (bắt buộc). Không trường nào bị khoá sau khi tạo, kể cả Mã (R-01-02-6, BR-M01-008).

**Business behavior:**
1. Nạp bản ghi theo Id; không còn ⇒ báo không tồn tại; khách sạn khác ⇒ 403.
2. Bỏ khoảng trắng đầu / cuối, kiểm như Create; kiểm trùng trong khách sạn, LOẠI TRỪ chính bản ghi đang sửa (R-01-02-5); `HotelId` không đổi.
3. Ghi người sửa / ngày sửa (R-01-02-15); ghi nhật ký MỘT dòng cho mỗi trường đổi (A-67).
4. Việc cảnh báo khi `Status` đổi true → false là bước ĐẶT TRƯỚC khi gọi Lưu, ở giao diện (M4, xem 5.7 và [9.5](#95-ngừng-sử-dụng-khi-còn-tham-chiếu)): máy chủ Edit KHÔNG đòi cờ xác nhận `[AI-PROPOSED]`.
5. Đóng hộp thoại, nạp lại danh sách.

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Bản ghi không còn → "Dữ liệu không tồn tại".
- Trùng / sai định dạng → như Create.

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng) · [9.5](#95-ngừng-sử-dụng-khi-còn-tham-chiếu) · [9.7](#97-sửa-hoặc-xoá-bản-ghi-không-còn)

---

### 5.6 Delete
**`DELETE /api/main/GuestClass/Delete/{id}`** · Permission: Delete

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Nạp bản ghi; không còn ⇒ báo không tồn tại; khách sạn khác ⇒ 403.
2. Đếm bản ghi `Customer` của khách sạn đang mở đang tham chiếu (DC-12, R-01-02-9, R-01-02-13).
3. Đếm > 0 ⇒ CHẶN, giữ bản ghi; người dùng chỉ còn cách Ngừng sử dụng (R-01-02-9).
4. Đếm = 0 ⇒ xoá THẬT một dòng (không xoá mềm), ghi nhật ký cùng giao dịch (R-01-02-16).
5. Mã / Tên của bản ghi đã xoá thật được dùng lại (R-01-02-4).

**Outcomes:**
- Xoá được → trả bản ghi vừa xoá; đóng hộp thoại, nạp lại danh sách.
- Còn tham chiếu → "Không thể xoá vì đã có N bản ghi khác sử dụng" (bảng Ngoại lệ của F-01-02).
- Không còn → "Dữ liệu không tồn tại".

**Edge cases:** [9.6](#96-xoá-khi-còn-tham-chiếu) · [9.7](#97-sửa-hoặc-xoá-bản-ghi-không-còn) · [9.10](#910-có-khách-gán-hạng-giữa-lúc-đếm-và-lúc-xoá)

---

### 5.7 CountReferences ⭐
**`GET /api/main/GuestClass/CountReferences/{id}`** · Permission: Index `[AI-PROPOSED]` — xem QUESTION Q1

**Why exist:** F-01-02 buộc giao diện biết số tham chiếu TRƯỚC khi hiện hộp xác nhận: (a) Xoá — đếm trước, có tham chiếu thì chặn và KHÔNG hiện xác nhận xoá (luồng Xoá bước 1–3); (b) đổi Trạng thái bật → tắt rồi Lưu — đếm > 0 thì hiện cảnh báo M4 kèm số theo từng bảng, chỉ ghi khi người dùng xác nhận (R-01-02-8, BR-M01-039). Máy chủ Delete vẫn tự đếm lại (không tin giao diện).

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Bản ghi khách sạn khác ⇒ 403; không còn ⇒ danh sách rỗng. Đếm `Customer` của khách sạn đang mở có `GuestClassId` = id (R-01-02-8, R-01-02-9, A-97).
2. Trả danh sách (tên bảng, số lượng) — hiện chỉ có `Customer`; thêm bảng tham chiếu khác về sau không đổi giao diện.

**Outcomes:** trả danh sách tham chiếu và tổng số; tổng = 0 nghĩa là xoá / ngừng sử dụng không bị cản.

**Performance:** một phép đếm có chỉ mục `IX_Customer_GuestClassId` (đã có trong DDL `Customer`).
**Security:** chỉ đọc, không lộ dữ liệu khách — chỉ số đếm. **Edge cases:** [9.5](#95-ngừng-sử-dụng-khi-còn-tham-chiếu) · [9.6](#96-xoá-khi-còn-tham-chiếu)

## 6. Validation rules

| Field | Rules | Source |
|---|---|---|
| Code | bắt buộc · bỏ khoảng trắng đầu / cuối trước khi kiểm và lưu · ≤ 50 · chỉ chữ không dấu (a–z, A–Z), chữ số, `_`, `-`, không khoảng trắng giữa · duy nhất TRONG khách sạn (cặp `HotelId`, `Code`) không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng · SỬA ĐƯỢC sau khi tạo | R-01-02-1, R-01-02-3, R-01-02-6; BR-M01-001/002/005/008/047/048; DDL `CK_GuestClass_Code`, `UX_GuestClass_HotelId_Code` |
| Name | bắt buộc · bỏ khoảng trắng đầu / cuối · ≤ 200 (đếm sau khi bỏ khoảng trắng) · duy nhất như Code | R-01-02-2, R-01-02-4; BR-M01-003/004/005/047; DDL `CK_GuestClass_Name`, `UX_GuestClass_HotelId_Name` |
| Note | tuỳ chọn · ≤ 2000 · nhiều dòng | R-01-02-10, BR-M01-019 |
| IsHighlighted | bit · mặc định false | R-01-02-12, BR-M01-021; DDL `DF_GuestClass_IsHighlighted` |
| Status | bit · mặc định true (Sử dụng) · phân loại bật / tắt, KHÔNG vòng đời | R-01-02-7, BR-M01-009; A-60; DDL `DF_GuestClass_Status` |
| CreatedDate / CreatedUser | máy chủ điền khi tạo; dữ liệu nạp ghi `CreatedUser = 0` | R-01-02-15, A-59 |
| UpdatedDate / UpdatedUser | để trống tới lần sửa đầu; máy chủ điền mỗi lần sửa | R-01-02-15 |
| HotelId | máy chủ gán từ khách sạn đang mở lúc tạo; bắt buộc; bất biến; không phải ô nhập, lệnh không mang | R-01-02-6, R-01-02-17; A-97, A-83 |

Câu báo lỗi: theo bảng "Ngoại lệ & mã lỗi" của F-01-02 (rỗng, vượt độ dài, sai tập ký tự, trùng, không còn, còn tham chiếu) — câu cụ thể ở 5.4 / 5.6. Mã lỗi kỹ thuật chốt ở GĐ 6; PRD này không đặt mã.

## 7. Permission matrix

Tên quyền = `Controller/Action` ở SSO (A-09, R67); mã `M01-F02-VIEW/-ADD/-EDIT/-DELETE` của SRS chỉ là cột truy vết.

| Endpoint | Permission |
|---|---|
| SearchPaged · Count · GetById · CountReferences | `[AuthorizePermission("Index")]` |
| Create · Edit | `[AuthorizePermission("Edit")]` |
| Delete | `[AuthorizePermission("Delete")]` |
| Export · Import · BatchDelete | KHÔNG có (UI-01-02-2) |

Quyền cần seed ở SSO (`permission_registry: sso`, `@AppCode = hms`; dev tự chạy): `GuestClass/Index`, `GuestClass/Edit`, `GuestClass/Delete` — theo `01-GuestClass.md` "Quyền cần seed". `Detail` (bộ mặc định của prompt) ĐÃ BỎ khỏi script SSO — KHÔNG endpoint nào dùng (màn xem riêng không có — danh mục, D11) (A-140 C1 / A-145).

## 8. State machine

_(không có)_ — `Status` là bit phân loại Sử dụng / Ngừng sử dụng, không có chuyển trạng thái ràng buộc (A-60). Đổi bật → tắt chỉ kèm bước cảnh báo tham chiếu (9.5); đổi tắt → bật không điều kiện.

## 9. Edge cases

### 9.1 Mã hoặc Tên trùng
- **Trigger:** thêm / sửa với Mã (hoặc Tên) đã có TRONG khách sạn đang mở — kể cả khác hoa thường ("a1" ↔ "A1"), kể cả bản ghi đã Ngừng sử dụng.
- **Detection:** App-layer pre-check trùng Mã, trùng Tên (loại trừ chính bản ghi khi sửa) + DB UNIQUE `UX_GuestClass_HotelId_Code`, `UX_GuestClass_HotelId_Name` bắt race condition.
- **Handling:** Reject với message "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng ô; không ghi (R-01-02-5).
- **Tranh chấp (A-145):** hai lượt Thêm / Sửa cùng Mã (hoặc Tên) đều qua bước kiểm trước ⇒ chỉ mục duy nhất chặn lượt sau; máy chủ đọc TÊN chỉ mục (`UX_GuestClass_HotelId_Code` / `_Name`) và trả đúng câu của bước kiểm trước («Mã hạng khách 'X' đã tồn tại» / «Tên hạng khách 'X' đã tồn tại») kèm `field` `Code` / `Name` ⇒ lỗi dưới đúng ô; không nhận ra chỉ mục ⇒ câu chung «Mã hoặc Tên … đã tồn tại» không kèm `field`. Không ghi gì (giao dịch huỷ).
- **Confidence:** ✅ Cert
- **Why/Alternative considered:** Mã / Tên của bản ghi chỉ ngừng sử dụng KHÔNG được dùng lại; của bản ghi đã xoá thật thì được (R-01-02-4).

### 9.2 Dùng lại Mã / Tên sau khi xoá
- **Trigger:** tạo hạng mới trùng Mã / Tên với hạng đã xoá thật.
- **Detection:** chỉ mục duy nhất chỉ xét các dòng còn tồn tại.
- **Handling:** cho phép (R-01-02-4).
- **Confidence:** ✅ Cert

### 9.3 Mã hoặc Tên rỗng / vượt độ dài / sai tập ký tự
- **Trigger:** chuỗi rỗng hoặc toàn khoảng trắng; Mã > 50 hoặc Tên > 200 ký tự (sau khi bỏ khoảng trắng); Mã có khoảng trắng giữa, dấu tiếng Việt hoặc ký tự khác `_` `-`; gọi thẳng API bỏ qua giao diện.
- **Detection:** Validator-layer ở máy chủ + DB CHECK `CK_GuestClass_Code` / `CK_GuestClass_Name` làm lưới an toàn.
- **Handling:** Reject với message dưới đúng ô: "Mã không được để trống" / "Tên không được để trống" · "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" · "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối".
- **Confidence:** ✅ Cert

### 9.4 Đổi Mã khi bản ghi khác đang tham chiếu
- **Trigger:** sửa Mã của hạng đã gán cho khách.
- **Detection:** không phát hiện — bản ghi khác lưu `GuestClassId`, không lưu Mã.
- **Handling:** cho phép; liên kết không vỡ (R-01-02-6, BR-M01-008).
- **Confidence:** ✅ Cert

### 9.5 Ngừng sử dụng khi còn tham chiếu
- **Trigger:** sửa, công tắc Trạng thái đổi từ bật sang tắt, bấm Lưu.
- **Detection:** giao diện gọi đếm tham chiếu (5.7); tổng > 0.
- **Handling:** hiện cảnh báo M4 "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng; Xác nhận ⇒ ghi; Từ chối ⇒ không ghi, giữ hộp thoại sửa (R-01-02-8, BR-M01-039). Tổng = 0 ⇒ ghi thẳng, không cảnh báo.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (máy chủ KHÔNG ép cờ xác nhận — chỉ giao diện chặn; xem 5.5 bước 4)
- **Why/Alternative considered:** phương án ép cờ xác nhận ở máy chủ (an toàn hơn khi gọi thẳng API) cần thêm trường lệnh — nguồn không nêu, để dev quyết `[NEEDS CONFIRMATION: máy chủ có ép xác nhận khi ngừng sử dụng hạng còn tham chiếu không — mặc định KHÔNG]`.

### 9.6 Xoá khi còn tham chiếu
- **Trigger:** bấm Xoá trong hộp sửa, còn `Customer` trỏ tới hạng.
- **Detection:** đếm tham chiếu trước khi hiện xác nhận (giao diện) và đếm lại ở máy chủ khi xoá.
- **Handling:** Reject với message "Không thể xoá vì đã có N bản ghi khác sử dụng"; giữ bản ghi; người dùng có thể tắt công tắc Trạng thái thay vì xoá (R-01-02-9, BR-M01-011/012).
- **Confidence:** ✅ Cert

### 9.7 Sửa hoặc xoá bản ghi không còn
- **Trigger:** hai quản trị viên thao tác cùng bản ghi; bản ghi đã bị xoá.
- **Detection:** nạp theo Id không thấy.
- **Handling:** Reject với message "Dữ liệu không tồn tại".
- **Confidence:** ✅ Cert

### 9.8 Khách sạn mới — được nạp sẵn hạng khách chuẩn (A-107)
- **Trigger:** khách sạn mới được tạo (sự kiện EV-18 của module Hotel).
- **Detection:** bên nhận EV-18 `HotelDefaultsHotelCreatedHandler` (đồng bộ, CÙNG giao dịch tạo khách sạn, sau bản ghi con).
- **Handling:** nạp 8 hạng khách của `HotelStandardCatalog.GuestClasses` cho khách sạn VỪA tạo (THUONG «Thường», VIP, VVIP, KHACH_QUEN, DOANH_NGHIEP, DOAN_TOUR, NOI_BO, CAN_LUU_Y; VIP / VVIP / KHACH_QUEN / CAN_LUU_Y bật Nổi bật; Trạng thái Sử dụng) bằng đường ghi hẹp `AddForNewHotelAsync` (H1b — chỉ INSERT, chỉ khách sạn vừa INSERT trong chính giao dịch); KHÔNG nhật ký riêng (nhật ký tạo khách sạn là MỘT dòng); đụng chỉ mục duy nhất ⇒ rollback cả việc tạo khách sạn (`HOTEL_DEFAULTS_CONFLICT`). Sau khi nạp, dòng chuẩn là bản ghi THƯỜNG: sửa / ngừng / xoá như mọi hạng khách. Script CÀI ĐẶT vẫn KHÔNG nạp dữ liệu khởi tạo và KHÔNG ghi `SeedLedger` (R-01-02-14, R-01-02-19; A-97); module KHÔNG có endpoint seed. Danh sách trống chỉ còn khi quản trị viên tự xoá hết (màn rỗng + nút Thêm).
- **Confidence:** ✅ Cert (A-107 thay «LÀM SAU» của A-97; mã: `HotelDefaultsHotelCreatedHandler.cs:145-151` + `HotelStandardCatalog.cs`) — đổi 2026-12-03 A-145.

### 9.9 Hạng Ngừng sử dụng trong module khác
- **Trigger:** ô chọn hạng khi TẠO MỚI khách / đơn ở module khác.
- **Detection:** bản ghi `Status = false`.
- **Handling:** bị ẩn khỏi ô chọn khi tạo mới; vẫn hiển thị đúng ở dữ liệu lịch sử và báo cáo đã gắn nó (R-01-02-7, BR-M01-010). Ô chọn của module khác nạp qua API có phạm vi khách sạn (§11), trả MỌI hạng của khách sạn kèm cờ `Status` để bên dùng tự lọc; hạng của khách sạn khác không chọn được và máy chủ module dùng kiểm cùng khách sạn trước khi lưu (R-01-02-18).
- **Confidence:** ⚠️ Verify `[AI-PROPOSED]` — cách lọc phía module dùng (không phải module này).

### 9.10 Có khách gán hạng giữa lúc đếm và lúc xoá
- **Trigger:** `Customer` mới trỏ tới hạng ngay sau lần đếm, trước khi xoá.
- **Detection:** máy chủ đếm lại ngay trước khi xoá, trong cùng giao dịch xoá ở mức **SERIALIZABLE** (khoá khoảng đọc tới khi commit — A-140 C3, lessons #26).
- **Handling:** nếu lúc đếm lại đã > 0 ⇒ chặn như 9.6. Khách gán hạng chen vào SAU lần đếm lại phải chờ giao dịch xoá kết thúc (hoặc một bên bị huỷ vì bế tắc và làm lại). Không có khoá ngoại vật lý (A-60): phía GHI khách (MOD-03) mà không kiểm lại hạng còn tồn tại thì sau khi xoá đã commit vẫn có thể gán Id cũ — khe hở đó còn, chấp nhận `[AI-PROPOSED]`.
- **Confidence:** ✅ Cert (đếm lại trong giao dịch — A-140) · ⚠️ Verify (khe hở phía ghi khách)

### 9.11 Đếm tham chiếu khi bảng Customer chưa có trong CSDL
- **Trigger:** triển khai MOD-01 trước khi bảng `Customer` (MOD-03) được tạo.
- **Detection:** bảng thiếu khi đếm.
- **Handling:** theo luật B2, model + repository của `Customer` do module này tạo (chỉ đọc); bảng vật lý do script cài đặt của MOD-03. Thứ tự cài đặt: tạo bảng `Customer` trước khi bật Xoá / Ngừng sử dụng `[AI-PROPOSED]`.
- **Confidence:** ⚠️ Verify

### 9.12 Cỡ trang mặc định 50, tối đa 100
- **Trigger:** mở danh sách; người dùng đổi số dòng / trang.
- **Detection:** tham số PageSize ngoài 1…100.
- **Handling:** mặc định 50 dòng; vượt 100 ⇒ cắt về 100 (R-01-02-18, BR-M01-040, F-01-02 luồng Xem).
- **Confidence:** ⚠️ Verify — khung hiện mặc định 20 / trần 1000; không có khoá spec riêng cho cỡ trang (xem §10, DEVIATION D2).

### 9.13 Bản ghi hoặc tham chiếu thuộc khách sạn khác
- **Trigger:** gọi thẳng API theo `Id` của hạng khách sạn khác, hoặc module khác lưu khoá ngoại trỏ tới nó.
- **Detection:** repository có phạm vi khách sạn (H1).
- **Handling:** từ chối ở máy chủ (403), không ghi (F-01-02 bảng Ngoại lệ; R-01-02-17, R-01-02-18).
- **Confidence:** ✅ Cert

### 9.14 Sửa bản ghi người khác vừa đổi
- **Trigger:** hai người cùng mở hộp Sửa cùng một hạng khách; người thứ nhất Lưu trước khi người thứ hai Lưu.
- **Detection:** lệnh Sửa mang `ExpectedUpdatedDate` = mốc `UpdatedDate` (chưa sửa ⇒ `CreatedDate`) lúc mở hộp; máy chủ so theo tick với mốc đang lưu, và `UpdatedDate` là concurrency token nên người khác ghi chen giữa lúc so và lúc lưu cũng bị bắt (A-140 C2).
- **Handling:** Reject ERR-STATE «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại» (trường `ExpectedUpdatedDate`), KHÔNG ghi, KHÔNG nhật ký; giao diện nạp lại bản mới nhất vào hộp. «Lưu» giữ hộp mở dùng mốc của bản vừa lưu nên lưu lần hai của CHÍNH người dùng không bị chặn. Thiếu mốc ⇒ 400 «Thiếu mốc thời gian của bản ghi — hãy tải lại rồi làm lại».
- **Confidence:** ✅ Cert (A-140, dev «chốt hết theo đề xuất»)

## 10. Notes

- **Nguồn quy tắc:** `F-01-02-hang-khach.md` R-01-02-1…19 (dẫn BR-M01-xxx ở cột nguồn từng dòng §6 / §9).
- **Code là khoá tự nhiên NHƯNG KHÔNG dùng shorthand `naturalKey: Code`:** vocabulary ép `^[a-z0-9-]+$` và `GetByCode`; luật thật của hạng khách khác (cho chữ HOA, `_`; không tra theo Code — R-01-02-1, R-01-02-6). Regex khai tay ở `model.yaml` (`pattern` + `patternMessage`) vì nguồn nêu rõ định dạng (BR-M01-048).
- **Danh sách (list):** đầu trang: `Thêm mới` (chính), `Lịch sử` (nút lõi), trợ giúp; hàng chip trạng thái; lưới ≤ 8 cột; tìm ở TIÊU ĐỀ CỘT, không ô tìm nhanh (UI-01-02-1); trạng thái hiện bằng pill có viền; rỗng chưa có dữ liệu: "Chưa có hạng khách" + nút "Thêm hạng khách"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại" (F-01-02 mục Giao diện M1).
- **`listStandard.exclude: [export, import]`** + lý do: SRS MOD-01 không có xuất / nhập file và không có thao tác hàng loạt (UI-01-02-2; dev duyệt 2026-11-21). Prep-prompt ghi `[export, import, bulk]` nhưng chỉ mục `bulk` KHÔNG thuộc tập hợp lệ của khung (`exclude ⊂ {export, import}`, spec-lint R83 LS3) ⇒ khai `[export, import]`, phần "không hàng loạt" thể hiện bằng việc KHÔNG khai `BatchDelete` và `bulkActions: []` (DEVIATION D1).
- **Cỡ trang 50 / tối đa 100 (R-01-02-18):** khung chưa có khoá spec cho cỡ trang mặc định — ghi tại §5.1 + `module.yaml → notes`; dev FE/BE đặt khi sinh (DEVIATION D2).
- **Công bố cho module khác (VW-10):** `IsHighlighted` + danh sách chọn sắp theo Name tăng dần theo bảng so sánh tiếng Việt (R-01-02-12, R-01-02-18); lời gọi mang khách sạn và chỉ trả bản ghi của khách sạn đó `[AI-PROPOSED]`. Đang hiện thực bằng API có phạm vi của module dùng (§11); giao diện DI `VW-10` giữa các module BE (A-08) KHÔNG nằm trong 4 tệp spec ⇒ `[NEEDS CONFIRMATION: VW-10 là interface DI riêng khi MOD-06 / MOD-15 sinh]` (DEVIATION D4).
- **Hàm đếm tham chiếu DC-12:** hiện chỉ `Customer.GuestClassId` (R-01-02-13); danh sách tham chiếu logic chưa chốt nơi giữ — QP-5 ở `MODULES.md` ⇒ tạm theo từng quy tắc `R-…` của chức năng `[NEEDS CONFIRMATION: QP-5]`.
- **Nhật ký:** một dòng `adm.Log` cho mỗi trường đổi, dạng "trường: cũ → mới" (A-67); thêm, sửa, xoá đều ghi cùng giao dịch (R-01-02-16).
- **Giờ hệ thống:** ngày kiểm toán lấy từ đồng hồ ứng dụng.
- **Quyền SSO & script SQL:** seed quyền (`GuestClass/Index · Edit · Delete`) và script chuyển dữ liệu dùng chung sang từng khách sạn (đợt A-97, lượt sau) là việc chạy tay của dev (script khuôn `sso-register-functions.sql`, `@AppCode = hms`); không chạy trên CSDL thật khi chưa duyệt (`01-GuestClass.md`).
- **Collation:** đề xuất `Vietnamese_100_CI_AS` (A-60 ◐) — CSDL thật phải không phân biệt hoa thường ⇒ `[NEEDS CONFIRMATION: dev xác nhận collation — A-60]`.
- **Hạng khách KHÔNG ảnh hưởng giá** (R-01-02-11); banner thuộc MOD-06 (R-01-02-12).

## 11. CategoryData

- **Enums:** _(không có)_ — `Status` và `IsHighlighted` là bit thật, không enum.
- **sqlCache:** KHÔNG — entity theo khách sạn không được `[CategorySql]` / cache danh mục dùng chung của lõi (R-01-02-17; A-84 mục 4, A-97). `categoryData.GuestClasses` đã bỏ.
- **Đường công bố cho module khác:** API có phạm vi khách sạn trả `MinGuestClassDTO` (Id, Code, Name, IsHighlighted, Status), sắp theo Name tăng dần theo bảng so sánh tiếng Việt (R-01-02-18); hiện có `Customer/SearchGuestClasses` (module Khách hàng) `[AI-PROPOSED]`.

## 12. Screen inventory

**4 màn** (đã `[dev duyệt 2026-11-21]`; chi tiết ở mục Giao diện của F-01-02). Feature dựng ở `features/main/guest-class` (route BE `api/main/GuestClass`).

| Màn hình | Loại | Chức năng | API dùng | Quan hệ |
|---|---|---|---|---|
| `GuestClassList` (M1) | `list` | Danh sách phân trang 50 dòng; tìm ở tiêu đề cột (Mã, Tên, Trạng thái); hàng chip trạng thái (Tất cả · Sử dụng · Không sử dụng, kèm số đếm); sắp theo Id giảm dần; nút trang: `Thêm mới`, `Lịch sử`; nút dòng: `Sửa` (bấm đúp dòng cũng mở). **KHÔNG** Xuất Excel, Nhập Excel, thao tác hàng loạt (UI-01-02-2) | SearchPaged, Count | — |
| `GuestClassForm` (M2) | `form-dialog` · dual · `md` | Thêm / sửa. Nhóm "Thông tin chính": Mã* (chữ, ≤ 50) · Tên* (chữ, ≤ 200) · Ghi chú (nhiều dòng, ≤ 2000). Nhóm "Thiết lập": Nổi bật (công tắc, tắt sẵn; nhãn "Nổi bật (hiện banner khi mở đơn / Check-in)" — UI-01-02-4) · Trạng thái (công tắc, bật sẵn). Nút: `Lưu` (chính), `Đóng`, `Xoá` (chỉ khi sửa) | GetById, Create, Edit, Delete | — |
| `GuestClassDeleteConfirm` (M3) | `confirm` · `sm` | Xác nhận xoá — CHỈ hiện khi đếm tham chiếu = 0; còn tham chiếu thì hiện lỗi "Không thể xoá vì đã có N bản ghi khác sử dụng" thay cho hộp này | CountReferences, Delete | mở từ nút `Xoá` của M2 |
| `GuestClassDeactivateConfirm` (M4) | `confirm` · `md` | Cảnh báo ngừng sử dụng khi còn tham chiếu: "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng; nút `Xác nhận` / `Từ chối`; Từ chối giữ hộp sửa | CountReferences, Edit | mở khi `Lưu` ở M2 với Trạng thái bật → tắt |

**Bố cục form (bằng lời):** hai hàng — hàng 1: Mã, Tên (hai cột chia đều); hàng 2: Ghi chú (full, nhiều dòng) — nhóm "Thông tin chính". Nhóm "Thiết lập": Nổi bật, Trạng thái (hai công tắc). Form có đúng 5 ô ⇒ buộc ≥ 2 nhóm có tên theo luật SLS 3.4.0 / gate C30 (DEVIATION D3). `Lịch sử` ở M1 là nút lõi (popup nhật ký) — không khai.

**Cột lưới M1:** STT · Mã (đậm, tìm) · Tên (tìm) · Ghi chú (cắt, rê chuột xem đủ) · Nổi bật (dấu ✓) · Trạng thái (pill có viền "Sử dụng" / "Ngừng sử dụng", tìm) · Ngày tạo · Ngày sửa.

**Hàng chip trạng thái:** một cột chính = Trạng thái (bit sử dụng / không sử dụng) ⇒ chip CHỌN ĐƠN, kèm số đếm (5.2).

**Danh sách (R83):** Excel mặc định "có" bị tắt tường minh — `exclude` kèm lý do ở §10.

## 📋 Dev verify checklist

- [x] Mục đích section đúng business intent? (dev đã chốt prep-prompt 2026-11-21)
- [x] Vocabulary shorthand đúng? (audit standard · permission standard không Export · volume small)
- [ ] Endpoint **CountReferences** (5.7): quyền Index hay Edit? Có cần máy chủ ép xác nhận khi ngừng sử dụng (9.5)?
- [ ] Edge cases ⚠️ Verify: 9.5, 9.8, 9.9, 9.10, 9.11, 9.12
- [x] Phạm vi khách sạn (A-97, 2026-11-26): `MinGuestClassDTO` công bố qua API có phạm vi, sắp theo Name ở máy chủ; không còn `categoryData`.

Đã `status: reviewed` (dev chốt 2026-11-21) → chạy `/analyst Module:GuestClass`.
