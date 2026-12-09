---
module: BookingStatus
modulePrefix: App
dataContext: B
version: 2
bmad_artifact: PRD
format_version: 1
generated: 2026-11-21
generator: /spec-prep
status: reviewed
---

# PRD — BookingStatus (Nguồn đặt phòng)

> Đầu vào: `prep-prompt.md` (dev chốt `/sql-interview` 2026-11-21, KHÔNG sửa) · chức năng `_architecture/features/F-01-04-nguon-dat-phong.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M2 + M5–M6; R-01-04-1…22) · DDL `_architecture/sql-table/BookingStatus.sql` (+ `Reservation.sql` chỉ đọc) · `_plan/prompts/03-BookingStatus.md` · `MODULES.md` §9.3.
> **v2 (2026-11-26, A-97):** danh mục chuyển từ DÙNG CHUNG sang THEO KHÁCH SẠN theo `F-01-04` mới và `_architecture/sql-table/BookingStatus.sql`; các mục §0–§7, §9–§12 đã sửa theo (A-97 thay BR-M01-015 và phần danh mục của A-10). Chỗ nào còn trái thì theo `F-01-04`.
> `status: reviewed` vì dev đã nói "chốt" cho mọi điểm của prep-prompt; mọi điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`.
> Mẫu cùng loại đã sinh để đối chiếu cấu trúc: `MeasureUnit` (#2), `GuestClass` (#1). KHÁC mẫu: module này CÓ Xuất / Nhập Excel + ô chọn dòng + menu hàng loạt (dev đảo UI-01-04-2 ngay trong phỏng vấn), KHÔNG có luật xác nhận đổi tên, MỘT bảng chi-doc (`Reservation`), `Name` ≤ 200.

## 0. Executive Summary

- **Mục đích module:** danh mục THEO KHÁCH SẠN (A-97) nguồn đặt phòng (Trực tiếp, Điện thoại, Website, OTA…) gắn vào đơn đặt phòng của khách sạn đó làm nhãn tham khảo (F-01-04 "Mục tiêu").
- **Stakeholders:** Quản trị viên (sửa danh mục) · module Đặt phòng – lưu trú MOD-06 (`Reservation.BookingStatusId`, đếm tham chiếu).
- **Giá trị:** mỗi khách sạn tự quản danh mục nguồn đặt phòng của mình; giá trị KHÔNG điều khiển logic hệ thống (R-01-04-10, BR-M01-024).
- **Độ phức tạp:** Simple về dữ liệu (1 entity, 3 cột nghiệp vụ + 4 cột kiểm toán, không bảng con) — nhưng là module ĐẦU TIÊN của PMS có Xuất / Nhập Excel + thao tác hàng loạt (xoá · đặt Sử dụng · đặt Ngừng sử dụng · xuất đã chọn) và có hai kiểu đếm tham chiếu (một dòng; nhiều dòng cho hộp xác nhận chung M6).
- **Rủi ro chính:** (1) danh sách tham chiếu logic (DC-12) chưa chốt nơi giữ — QP-5 `[NEEDS CONFIRMATION: QP-5]`; (2) bảng `Reservation` thuộc MOD-06, CHƯA có model / repository trong mã khi cài MOD-01 (xem 9.11); (3) nhật ký của thao tác hàng loạt: nguồn đòi mỗi dòng ghi như thao tác đơn (R-01-04-20) còn bộ thực thi lô của khung ghi MỘT dòng tổng kết cho cả lô (xem 9.16 và 10); (4) khung chưa có bước xác nhận cho bật / tắt hàng loạt (xem 10).
- **Ngoài phạm vi:** màn xem riêng (danh mục, D11); nạp dữ liệu khởi tạo ở script CÀI ĐẶT (A-97; R-01-04-12, R-01-04-17) — khách sạn MỚI được nạp bộ chuẩn bởi bên nhận EV-18 của module Hotel (A-107, §9.8), không phải việc của module này; công bố VW-10 bằng giao diện DI (xem §10); tách nhỏ bảng tham chiếu logic (QP-5).

## 1. Mục đích

Quản lý danh mục nguồn đặt phòng (Trực tiếp, Điện thoại, Website, OTA…). Quản trị viên thêm / sửa / xoá, nhập từ Excel, xuất ra Excel và thao tác nhiều dòng một lần; `Reservation.BookingStatusId` tham chiếu danh mục này theo `Id`. Danh mục thuộc riêng MỘT khách sạn (A-97): `HotelId` do máy chủ suy từ vai trò đang dùng (A-83), client KHÔNG gửi, bất biến sau khi tạo; không có ô chọn khách sạn (R-01-04-15).

> Lưu ý đặt tên: `BookingStatus` ở đây là NGUỒN đặt phòng (nhãn tham khảo), KHÔNG phải trạng thái đơn đặt phòng (R-01-04-10; `Reservation.sql` ghi "không phải trạng thái đơn"). Không có máy trạng thái.

## 2. Schema attributes (vocabulary)

```yaml
audit: standard            # CreatedDate, CreatedUser, UpdatedDate, UpdatedUser (R-01-04-13, A-59)
naturalKey: (không dùng shorthand Code)   # luật mã khác vocabulary.naturalKey.Code → xem §10
permission: standard+export  # Index / Edit / Delete + Export (R-01-04-18); Import dùng Edit (R-01-04-19); hàng loạt theo quyền hành động đơn (R-01-04-20)
volume: small              # vài bản ghi mỗi khách sạn; theo khách sạn nên KHÔNG categoryData sqlCache (§11, A-97)
crud: standard             # + Count (hàng chip) + CountReferences / CountReferencesBatch (đếm tham chiếu) + BatchDelete / BatchActivate / BatchDeactivate + Export + ImportTemplate / Import
```

**Auto-extras** (từ `vocabulary.crud.autoExtras`): `GetByCode` KHÔNG sinh — nơi khác tham chiếu theo Id, không tra theo Code (R-01-04-6) `[AI-PROPOSED]`; `Edit{Entity}StatusCommand` KHÔNG sinh — `Status` là bit bật / tắt đi cùng form sửa, không phải enum (A-60); bật / tắt hàng loạt là `BatchActivate` / `BatchDeactivate` (5.10, 5.11).

## 3. SQL DDL

**Bảng sở hữu:** `BookingStatus` · Nguồn DDL: `{app_contracts}/_architecture/sql-table/BookingStatus.sql` (bản chép dưới đây chỉ để đọc — nguồn sự thật là tệp bảng, rules.md A3).

```sql
-- ────────────────────────────────────────────────────────────────────────────
-- 1. BookingStatus — Nguồn đặt phòng (root, THEO KHÁCH SẠN: HotelId NOT NULL, bất biến; A-97 thay BR-M01-015)
-- ────────────────────────────────────────────────────────────────────────────
CREATE TABLE dbo.BookingStatus (
    Id            int            IDENTITY(1,1) NOT NULL,
    HotelId       int            NOT NULL,   -- khách sạn (A-97); không khoá ngoại (A-60)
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
-- KHÔNG có dữ liệu khởi tạo lúc CÀI ĐẶT (R-01-04-12, R-01-04-17; A-97). Khách sạn MỚI được nạp 14 nguồn đặt phòng chuẩn khi tạo khách sạn (A-107 — HotelDefaultsHotelCreatedHandler + HotelStandardCatalog.BookingSources; xem §9.8).
```

> Chỉ mục duy nhất là chỉ mục THƯỜNG, không lọc theo `Status`; so hoa thường theo collation CSDL (A-60) — nên "a1" trùng "A1" và bản ghi Ngừng sử dụng vẫn giữ chỗ TRONG khách sạn đó; khách sạn khác dùng cùng Mã / Tên được (R-01-04-3, R-01-04-4; A-97).

### Bảng dùng chung (tự tạo nếu thiếu)

| Entity | Vai trò | Nguồn DDL | Tạo | Dùng để |
|---|---|---|---|---|
| `Reservation` | `(lookup, external)` — chỉ đọc, MOD-06 sở hữu | `{app_contracts}/_architecture/sql-table/Reservation.sql` | model + repository (B2; hiện CHƯA có — entity-reuse-check 2026-11-21) | CHỈ đếm `Reservation.BookingStatusId` của khách sạn đang mở (R-01-04-9, R-01-04-11, DC-12; lọc `Reservation.HotelId` tường minh; cột `int NULL` — hàng NULL KHÔNG tính; có `IX_Reservation_BookingStatusId`). KHÔNG controller / dịch vụ / DTO; KHÔNG dán DDL vào PRD; KHÔNG sửa DDL. |
| `ApplicationUser` | `(lookup, external)` Core | — | không (lõi) | cột kiểm toán `CreatedUser` / `UpdatedUser` — gắn tên qua dịch vụ ánh xạ người dùng của lõi. |

## 4. Entity tree

```
BookingStatus (root, IAggregateRoot, IHotelScoped) — no children (single-entity); module = controller = entity = BookingStatus
└── (đọc) Reservation@Main                        — lookup, external, chỉ đếm Reservation.BookingStatusId (không con, không cascade)
```

**Atomic API scopes:**
- Create → INSERT `BookingStatus` (+ nhật ký từng trường); `HotelId` do máy chủ gán
- Edit → UPDATE `BookingStatus` (+ nhật ký MỘT dòng mỗi trường đổi); `Status` true → false: xem 9.5
- Delete → REJECT khi còn `Reservation` tham chiếu (đếm ở dịch vụ, KHÔNG có FK / DB cascade), ngược lại DELETE thật một dòng; KHÔNG xoá mềm (R-01-04-9, R-01-04-11)
- BatchDelete → như Delete nhưng TỪNG dòng: dòng còn tham chiếu bị loại (IN_USE), các dòng khác vẫn xoá (R-01-04-21)
- BatchActivate / BatchDeactivate → UPDATE `Status`, `UpdatedDate`, `UpdatedUser` từng dòng (R-01-04-22)
- Import → INSERT từng dòng hợp lệ của tệp (qua `Create`, cùng guard với hộp Thêm) (R-01-04-19)

## 5. Functions / Endpoints

**Quick nav:** [SearchPaged](#51-searchpaged) · [Count](#52-count) · [GetById](#53-getbyid) · [Create](#54-create) · [Edit](#55-edit) · [Delete](#56-delete) · [CountReferences ⭐](#57-countreferences) · [CountReferencesBatch ⭐](#58-countreferencesbatch) · [BatchDelete ⭐](#59-batchdelete) · [BatchActivate](#510-batchactivate) · [BatchDeactivate ⭐](#511-batchdeactivate) · [Export ⭐](#512-export) · [ImportTemplate](#513-importtemplate) · [Import ⭐](#514-import)

---

### 5.1 SearchPaged
**`GET /api/main/BookingStatus/SearchPaged`** · Permission: Index

**Phạm vi (mọi endpoint):** chỉ bản ghi của khách sạn đang mở (R-01-04-15, A-97); thao tác theo `Id` với bản ghi khách sạn khác ⇒ máy chủ từ chối (403), riêng thao tác hàng loạt ghi NOT_FOUND vào dòng đó (R-01-04-20); đơn vị chưa gán khách sạn ⇒ bị chặn (400).

**Input fields:**
| Field | Type | Required | Default | Note |
|---|---|---|---|---|
| PageIndex | int | no | 1 | 1-based |
| PageSize | int | no | **50** (R-01-04-16, BR-M01-040) | tối đa **100** (`listStandard.pageSize`, spec-lint R83 LS8) — xem 9.12 |
| SortBy / SortType | string | no | `Id` / giảm dần | cho phép sắp theo: Id, Code, Name, Status, CreatedDate, UpdatedDate |
| Code | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Mã — UI-01-04-1) |
| Name | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Tên) |
| Status | bool | no | — | lọc Sử dụng / Ngừng sử dụng (ô tìm ở cột Trạng thái + hàng chip, xem 5.2) |

**Business behavior — Filter:**
1. Tìm theo Mã (chứa chuỗi, không phân biệt hoa thường).
2. Tìm theo Tên (chứa chuỗi, không phân biệt hoa thường).
3. Lọc theo Trạng thái (một giá trị: Sử dụng hoặc Ngừng sử dụng; bỏ trống = Tất cả).
4. KHÔNG có ô tìm nhanh riêng ngoài lưới (UI-01-04-1, luật L4); "tìm theo `Code` hoặc `Name`" của luồng Xem vẫn làm được bằng hai ô ở tiêu đề cột.

**Business behavior — Sort:** mặc định `Id` giảm dần (R-01-04-16); cột cho phép sắp như bảng trên; `SortBy` không hợp lệ ⇒ rơi về mặc định, không báo lỗi.

**Outcomes:**
- Trả danh sách phân trang kèm tổng số dòng và thông tin trang.
- Cột hiển thị: Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa (F-01-04, bảng Tác động bảng — SELECT).

**Edge cases:** [9.12](#912-cỡ-trang-mặc-định-50-tối-đa-100)

---

### 5.2 Count
**`GET /api/main/BookingStatus/Count`** · Permission: Index

**Why exist:** hàng chip trạng thái "Tất cả · Sử dụng · Không sử dụng" kèm số đếm ở đầu danh sách (M1) — số bản ghi theo từng giá trị Trạng thái.

**Input fields:** cùng bộ lọc với SearchPaged, TRỪ cột Trạng thái (chính cột chip) và phân trang.

**Business behavior:**
1. Áp bộ lọc Mã / Tên đang có (nếu người dùng đã gõ ở tiêu đề cột).
2. Đếm số bản ghi theo Sử dụng, Không sử dụng; "Tất cả" = tổng hai nhóm.

**Outcomes:** trả hai số đếm (Sử dụng, Không sử dụng) + tổng.

---

### 5.3 GetById
**`GET /api/main/BookingStatus/GetById/{id}`** · Permission: Index

**Input fields:** `id` (int, bắt buộc).

**Business behavior:** nạp lại bản ghi MỚI NHẤT theo Id trước khi mở hộp sửa (F-01-04 — luồng Sửa bước 1); bản ghi khách sạn khác ⇒ 403 (R-01-04-15).

**Outcomes:**
- Có bản ghi → trả đủ Mã, Tên, Trạng thái, các cột kiểm toán.
- Không còn bản ghi → báo "Dữ liệu không tồn tại" (bảng Ngoại lệ của F-01-04, tình huống NOT_FOUND).

---

### 5.4 Create
**`POST /api/main/BookingStatus/Create`** · Permission: Edit

**Input fields:**
| Field | Type | Required | Validation | Nguồn |
|---|---|---|---|---|
| Code | string | yes | bỏ khoảng trắng đầu / cuối rồi mới kiểm; ≤ 50; chỉ chữ không dấu, chữ số, `_`, `-`; duy nhất | R-01-04-1, BR-M01-001/047/048 |
| Name | string | yes | bỏ khoảng trắng đầu / cuối; ≤ **200** (tính sau khi bỏ khoảng trắng); duy nhất | R-01-04-2, BR-M01-003/047 |
| Status | bool | no | mặc định bật (Sử dụng) | R-01-04-7, BR-M01-009 |

**Business behavior:**
1. Bỏ khoảng trắng đầu / cuối của Mã và Tên, rồi kiểm bắt buộc, độ dài, tập ký tự của Mã (kiểm ở máy chủ, kể cả gọi thẳng API).
2. Kiểm trùng Mã rồi trùng Tên với MỌI bản ghi CỦA KHÁCH SẠN đang mở, kể cả bản ghi Ngừng sử dụng, không phân biệt hoa thường (R-01-04-3/4/5).
3. Ghi `HotelId` của khách sạn đang mở (client không gửi); điền ngày tạo / người tạo (người đang đăng nhập); người dùng không nhập (R-01-04-13, R-01-04-15).
4. Ghi bản ghi; ghi nhật ký thao tác cùng giao dịch (R-01-04-14, A-67).
5. Footer theo UL22 (A-140): «Lưu & đóng» ⇒ hộp đóng và danh sách nạp lại (UI-01-04-3); «Lưu và thêm mới» ⇒ giữ hộp, làm trống form để nhập bản ghi kế tiếp.

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Mã / Tên rỗng → "Mã không được để trống" / "Tên không được để trống" dưới đúng ô (REQUIRED).
- Vượt độ dài → "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" (LENGTH).
- Mã sai tập ký tự → "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối" (CODE_CHARSET).
- Mã trùng → "Mã đã tồn tại"; Tên trùng → "Tên đã tồn tại" (DUPLICATE; dưới đúng ô, không ghi — R-01-04-5).

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng) · [9.3](#93-mã-hoặc-tên-rỗng--vượt-độ-dài--sai-tập-ký-tự)

---

### 5.5 Edit
**`PUT /api/main/BookingStatus/Edit`** · Permission: Edit

**Input fields:** như Create + `Id` (bắt buộc) + `ExpectedUpdatedDate` (bắt buộc, mốc lúc mở hộp — A-140 C2, xem 9.18); `Status` bắt buộc (không mặc định ở lệnh Sửa). KHÔNG có trường xác nhận phụ (khác `MeasureUnit`: F-01-04 không có luật xác nhận đổi tên).

**Business behavior:**
1. Nạp bản ghi theo Id; không còn ⇒ báo không tồn tại; khách sạn khác ⇒ 403.
2. Bỏ khoảng trắng đầu / cuối, kiểm như Create; kiểm trùng trong khách sạn, LOẠI TRỪ chính bản ghi đang sửa (R-01-04-5). Không trường nào bị khoá sau khi tạo, kể cả Mã (R-01-04-6, BR-M01-008); `HotelId` không phải ô nhập và không đổi (R-01-04-15).
3. Đổi `Code` hoặc `Name` KHÔNG kèm cảnh báo (bản ghi khác tham chiếu theo `Id`; nguồn không đặt luật xác nhận đổi tên — prep-prompt) `[AI-PROPOSED]`.
4. Ghi người sửa / ngày sửa (R-01-04-13); ghi nhật ký MỘT dòng cho mỗi trường đổi (A-67).
5. Việc cảnh báo khi `Status` đổi true → false (M4, R-01-04-8) là bước ĐẶT TRƯỚC khi gọi Lưu, ở giao diện; máy chủ Edit KHÔNG đòi cờ xác nhận cho việc này `[AI-PROPOSED; NEEDS CONFIRMATION: có ép xác nhận ở máy chủ không — mặc định KHÔNG, như GuestClass / MeasureUnit]`.
6. Footer theo UL22 (A-140): «Lưu» GIỮ hộp mở (hộp nhận bản vừa lưu nên lần Lưu sau dùng mốc mới) · «Lưu & đóng» ⇒ đóng hộp, nạp lại danh sách.

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Bản ghi không còn → "Dữ liệu không tồn tại" (NOT_FOUND).
- Người khác đã đổi bản ghi sau lúc mở hộp → ERR-STATE «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại», không ghi, hộp nạp lại (9.18).
- Trùng / sai định dạng → như Create.

**Edge cases:** [9.18](#918-sửa-bản-ghi-người-khác-vừa-đổi) · [9.1](#91-mã-hoặc-tên-trùng) · [9.4](#94-đổi-mã-khi-bản-ghi-khác-đang-tham-chiếu) · [9.5](#95-ngừng-sử-dụng-khi-còn-tham-chiếu-một-dòng) · [9.7](#97-sửa-hoặc-xoá-bản-ghi-không-còn) · [9.10](#910-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá)

---

### 5.6 Delete
**`DELETE /api/main/BookingStatus/Delete/{id}`** · Permission: Delete

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Nạp bản ghi; không còn ⇒ báo không tồn tại; khách sạn khác ⇒ 403.
2. Đếm bản ghi `Reservation` của khách sạn đang mở đang tham chiếu `BookingStatusId` (DC-12, R-01-04-9, R-01-04-11).
3. Tổng > 0 ⇒ CHẶN, giữ bản ghi; người dùng chỉ còn cách Ngừng sử dụng (R-01-04-9, R-01-04-11).
4. Tổng = 0 ⇒ xoá THẬT một dòng (không xoá mềm), ghi nhật ký cùng giao dịch (R-01-04-14).
5. Mã / Tên của bản ghi đã xoá thật được dùng lại (R-01-04-4).

**Outcomes:**
- Xoá được → trả bản ghi vừa xoá; đóng hộp thoại, nạp lại danh sách.
- Còn tham chiếu → "Không thể xoá vì đã có N bản ghi khác sử dụng" (IN_USE; N = số `Reservation`).
- Không còn → "Dữ liệu không tồn tại".

**Edge cases:** [9.6](#96-xoá-khi-còn-tham-chiếu) · [9.7](#97-sửa-hoặc-xoá-bản-ghi-không-còn) · [9.10](#910-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá)

---

### 5.7 CountReferences ⭐
**`GET /api/main/BookingStatus/CountReferences/{id}`** · Permission: Index `[AI-PROPOSED]` — xem QUESTION Q2

**Why exist:** F-01-04 buộc giao diện biết số tham chiếu TRƯỚC khi hiện hộp xác nhận: (a) Xoá — đếm trước, có tham chiếu thì chặn và KHÔNG hiện xác nhận xoá (luồng Xoá bước 1–3); (b) đổi Trạng thái bật → tắt rồi Lưu — đếm > 0 thì hiện cảnh báo M4 kèm số theo từng bảng (R-01-04-8, BR-M01-039). Máy chủ Delete vẫn tự đếm lại (không tin giao diện).

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Kiểm bản ghi theo Id trước: khách sạn khác ⇒ 403; không còn ⇒ danh sách rỗng. Đếm `Reservation` CỦA KHÁCH SẠN đang mở có `BookingStatusId` = id (R-01-04-8, R-01-04-9; A-97).
2. Trả danh sách (tên bảng, số lượng) — một phần tử cho mỗi bảng có số đếm > 0 (hiện chỉ `Reservation`); danh sách rỗng = không bị cản; tổng N = cộng các số đếm `[AI-PROPOSED — cùng hình dạng với GuestClass / MeasureUnit]`.
3. Thêm bảng tham chiếu khác về sau không đổi giao diện (QP-5).

**Outcomes:** trả danh sách tham chiếu theo từng bảng; tổng = 0 nghĩa là xoá / ngừng sử dụng không bị cản và không cảnh báo.

**Performance:** một lần nạp nguồn theo Id + một phép đếm có chỉ mục `IX_Reservation_BookingStatusId` (đã có trong DDL).
**Security:** chỉ đọc, không lộ dữ liệu đơn đặt phòng — chỉ số đếm. **Edge cases:** [9.5](#95-ngừng-sử-dụng-khi-còn-tham-chiếu-một-dòng) · [9.6](#96-xoá-khi-còn-tham-chiếu) · [9.11](#911-đếm-tham-chiếu-khi-bảng-reservation-chưa-có-trong-csdl)

---

### 5.8 CountReferencesBatch ⭐
**`POST /api/main/BookingStatus/CountReferencesBatch`** · Permission: Index `[AI-PROPOSED]` — xem QUESTION Q2

**Why exist:** M6 (R-01-04-22) cần MỘT hộp xác nhận chung nêu TỔNG số bản ghi đang tham chiếu và số của TỪNG dòng đã chọn; hàm `CountReferences/{id}` đếm một dòng, gọi N lần (≤ 100 dòng một trang) là N cuộc gọi — nên khai một hàm đếm theo lô `[AI-PROPOSED — prep-prompt chỉ nêu hành vi, không nêu hàm]`.

**Input fields:** thân yêu cầu = danh sách Id đã chọn (kiểu `BatchActionRequest` của lõi, chỉ dùng `SelectedIds`); POST vì danh sách Id dài, giống `Export` chế độ dòng đã chọn.

**Business behavior:**
1. Nạp các dòng đã chọn theo Id: có dòng của khách sạn khác ⇒ 403 cả yêu cầu (R-01-04-15). Chỉ xét các dòng đang `Status = true` (R-01-04-22: "đếm tham chiếu các dòng đang Sử dụng đã chọn"); dòng đã Ngừng sử dụng hoặc không còn bị bỏ qua. Số đếm chỉ gồm đơn của khách sạn đang mở.
2. Một truy vấn gom `Reservation` theo `BookingStatusId` cho cả lô (không N truy vấn).
3. Trả danh sách (Id, Mã, Tên, số lượng) — một phần tử cho mỗi dòng có số đếm > 0; tổng N = cộng số đếm. Danh sách rỗng ⇒ giao diện KHÔNG hiện M6 mà gọi thẳng `BatchDeactivate`.

**Outcomes:** danh sách tham chiếu theo từng dòng; số Id vượt `maxBatchSize` (100) ⇒ bị từ chối như các hàm lô khác.
**Performance:** một COUNT … GROUP BY có chỉ mục `IX_Reservation_BookingStatusId`. **Security:** chỉ số đếm theo dòng, không lộ đơn đặt phòng.

---

### 5.9 BatchDelete ⭐
**`POST /api/main/BookingStatus/BatchDelete`** · Permission: Delete

**Input fields:** `BatchActionRequest` của lõi — `SelectedIds` (Id đã chọn, chỉ trong trang hiện tại, ≤ 100), `ConfirmIrreversible` (đặt true sau ô "Tôi hiểu…" của hộp xác nhận lõi), `DryRun?`, `IdempotencyKey?`.

**Business behavior:**
1. Chưa có `ConfirmIrreversible = true` ⇒ bộ thực thi lô từ chối, không xoá gì (R-01-04-21: hộp xác nhận có ô "Tôi hiểu…").
2. Kiểm TỪNG dòng độc lập (R-01-04-20): không còn hoặc thuộc khách sạn khác ⇒ NOT_FOUND (dòng đó giữ nguyên); còn `Reservation` tham chiếu ⇒ IN_USE "Không thể xoá vì đã có N bản ghi khác sử dụng" (R-01-04-9, R-01-04-21) — kiểm bằng MỘT truy vấn gom cho cả lô, TRONG giao dịch atomic của lô ở mức SERIALIZABLE (`ValidateInTransaction` — A-140 C3; cùng luật với Delete đơn, đối xứng child-guard R57).
3. Dòng hợp lệ (không tham chiếu) được xoá THẬT; dòng bị chặn GIỮ NGUYÊN; các dòng khác vẫn xoá.
4. Trả bảng kết quả từng dòng (thành công / lỗi + lý do) cho hộp kết quả hàng loạt của lõi (R-01-04-20).

**Outcomes:** kết quả lô (tổng thành công, tổng lỗi, danh sách dòng lỗi + lý do).
**Nhật ký:** xem 9.16 (bộ thực thi lô ghi MỘT dòng tổng kết). **Edge cases:** [9.6](#96-xoá-khi-còn-tham-chiếu) · [9.10](#910-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá) · [9.16](#916-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.10 BatchActivate
**`POST /api/main/BookingStatus/BatchActivate`** · Permission: Edit

**Input fields:** `BatchActionRequest` — `SelectedIds` (≤ 100).

**Business behavior:**
1. Đặt `Status = true` cho TỪNG dòng; không còn hoặc thuộc khách sạn khác ⇒ NOT_FOUND (ghi lý do vào kết quả dòng đó, các dòng khác vẫn xử lý — R-01-04-20).
2. Dòng đã Sử dụng ⇒ coi là xong (không đổi, không ghi lại).
3. Điền `UpdatedDate` / `UpdatedUser` cho dòng đổi (R-01-04-13).
4. KHÔNG cần xác nhận (R-01-04-22). Trả bảng kết quả từng dòng.

**Outcomes:** kết quả lô như 5.9. **Edge cases:** [9.16](#916-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.11 BatchDeactivate ⭐
**`POST /api/main/BookingStatus/BatchDeactivate`** · Permission: Edit

**Input fields:** `BatchActionRequest` — `SelectedIds` (≤ 100).

**Business behavior:**
1. Đặt `Status = false` cho TỪNG dòng; không còn hoặc thuộc khách sạn khác ⇒ NOT_FOUND; dòng đã Ngừng sử dụng ⇒ coi là xong.
2. Bước CẢNH BÁO nằm ở giao diện (M6): giao diện gọi 5.8 trước; tổng đếm > 0 ⇒ hiện MỘT hộp xác nhận chung (tổng số bản ghi đang tham chiếu + số từng dòng, R-01-04-22, R-01-04-8); Xác nhận ⇒ gọi hàm này cho MỌI dòng đã chọn (kể cả dòng còn tham chiếu); Từ chối ⇒ KHÔNG gọi, không ghi gì. Tổng = 0 ⇒ gọi thẳng, không hộp.
3. Máy chủ KHÔNG ép cờ xác nhận ở đây `[AI-PROPOSED — cùng lựa chọn với Edit đơn, 5.5 bước 5; NEEDS CONFIRMATION: Q3]`.
4. Điền `UpdatedDate` / `UpdatedUser`. Trả bảng kết quả từng dòng.

**Outcomes:** kết quả lô như 5.9. **Edge cases:** [9.5](#95-ngừng-sử-dụng-khi-còn-tham-chiếu-một-dòng) · [9.15](#915-ngừng-sử-dụng-hàng-loạt-khi-còn-tham-chiếu) · [9.16](#916-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.12 Export ⭐
**`POST /api/main/BookingStatus/Export`** · Permission: Export (quyền RIÊNG, không dùng `Index` — R-01-04-18)

**Input fields:** `ExportRequest<BookingStatusSearchPagedCommand>` của lõi — HAI chế độ trong một endpoint: (a) bộ lọc / tìm kiếm / thứ tự đang áp (nút `Xuất Excel` ở đầu trang); (b) `SelectedIds` (mục `Xuất đã chọn` của menu hàng loạt, R-01-04-20).

**Business behavior:**
1. Chế độ (a): xuất TOÀN BỘ bản ghi CỦA KHÁCH SẠN đang mở khớp bộ lọc và tìm kiếm đang áp (KHÔNG chỉ trang đang xem), theo thứ tự đang sắp (R-01-04-18). Chế độ (b): xuất đúng các Id đã chọn; có Id của khách sạn khác ⇒ 403.
2. Cột: Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa (đúng danh sách của R-01-04-18; KHÔNG có STT, KHÔNG có "Người tạo") `[AI-PROPOSED: không thêm cột ngoài danh sách nguồn]`. Trạng thái xuất chữ "Sử dụng" / "Ngừng sử dụng" `[AI-PROPOSED]`.
3. Tên tệp tải về do lõi nối `_yyyyMMddHHmmss`. Cấu hình cột ở `model.yaml → root.backend.export`.

**Outcomes:** tệp Excel; không có bản ghi nào khớp ⇒ tệp chỉ có đầu cột. **Edge cases:** [9.13](#913-xuất-excel-theo-bộ-lọc-và-theo-dòng-đã-chọn)

---

### 5.13 ImportTemplate
**`GET /api/main/BookingStatus/ImportTemplate`** · Permission: Edit (R-01-04-19)

**Business behavior:** trả tệp mẫu Excel ba cột **Mã · Tên · Trạng thái** (sinh từ khai báo nhập của module, khung lõi `CatalogImportBase`), kèm ghi chú luật nhập (Mã ≤ 50 chỉ chữ không dấu / số / `_` / `-`; Tên ≤ 200; Trạng thái để trống = Sử dụng) và một dòng ví dụ.

---

### 5.14 Import ⭐
**`POST /api/main/BookingStatus/Import`** (tệp `.xlsx` + tham số `dryRun`) · Permission: Edit (R-01-04-19)

**Input fields:** tệp Excel theo mẫu 5.13; `dryRun` (true = chỉ kiểm, không ghi).

**Business behavior:**
1. Hộp thoại nhập của lõi: tải mẫu · chọn tệp · MÔ PHỎNG (`dryRun = true`) kiểm TOÀN BỘ tệp, báo lỗi theo số dòng · người dùng xác nhận thì mới ghi (`dryRun = false`) (R-01-04-19, M5).
2. Mỗi dòng áp ĐÚNG R-01-04-1 đến R-01-04-5: bỏ khoảng trắng đầu / cuối, bắt buộc, độ dài, tập ký tự của Mã, KHÔNG trùng `Code` / `Name` với bản ghi của khách sạn đang mở trong CSDL (kể cả bản ghi Ngừng sử dụng) VÀ KHÔNG trùng giữa các dòng trong tệp (không phân biệt hoa thường). Lượt mô phỏng phải báo trùng như lượt nhập thật (RD-76 / R85).
3. `Status` để trống = true (R-01-04-19) `[giá trị chữ khác 1/0 — NEEDS CONFIRMATION: Q4]`.
4. CHỈ THÊM mới vào khách sạn đang mở (tệp không có cột khách sạn — R-01-04-19) — không cập nhật bản ghi có sẵn; mỗi dòng ghi qua `Create` (cùng guard với hộp Thêm): điền `CreatedDate` / `CreatedUser`, ghi nhật ký như thêm tay (R-01-04-14).
5. Lỗi cấp tệp: tệp rỗng / sai mẫu / vượt trần số dòng (2.000, mặc định của khung) ⇒ "Tệp không đúng mẫu hoặc không có dữ liệu", không ghi (IMPORT_FILE_INVALID).

**Outcomes:**
- Trả kết quả từng dòng (số dòng 1-based của Excel, đúng / sai + lý do — mã lỗi của dòng: REQUIRED / LENGTH / CODE_CHARSET / DUPLICATE) + tổng thành công / thất bại (IMPORT_ROW_INVALID).
- Lượt mô phỏng không ghi dòng nào. Lượt nhập thật: khung lõi ghi từng dòng hợp lệ, bỏ qua dòng lỗi và báo số dòng — F-01-04 không nói tệp còn dòng lỗi có bị chặn cả tệp không `[AI-PROPOSED; NEEDS CONFIRMATION: Q4]`.

**Edge cases:** [9.14](#914-nhập-excel)

## 6. Validation rules

| Field | Rules | Source |
|---|---|---|
| Code | bắt buộc · bỏ khoảng trắng đầu / cuối trước khi kiểm và lưu · ≤ 50 · chỉ chữ không dấu (a–z, A–Z), chữ số, `_`, `-`, không khoảng trắng giữa · duy nhất TRONG khách sạn (`HotelId`, `Code`) không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng · SỬA ĐƯỢC sau khi tạo | R-01-04-1, R-01-04-3, R-01-04-6; BR-M01-001/002/005/008/047/048; A-97; DDL `CK_BookingStatus_Code`, `UX_BookingStatus_HotelId_Code` |
| Name | bắt buộc · bỏ khoảng trắng đầu / cuối · ≤ **200** (đếm sau khi bỏ khoảng trắng) · duy nhất như Code, theo (`HotelId`, `Name`) | R-01-04-2, R-01-04-4; BR-M01-003/004/005/047; A-97; DDL `CK_BookingStatus_Name`, `UX_BookingStatus_HotelId_Name` |
| Status | bit · mặc định true (Sử dụng) · phân loại bật / tắt, KHÔNG vòng đời | R-01-04-7, BR-M01-009; A-60; DDL `DF_BookingStatus_Status` |
| CreatedDate / CreatedUser | máy chủ điền khi tạo (kể cả khi nhập Excel); dữ liệu nạp ghi `CreatedUser = 0` | R-01-04-13, R-01-04-19, A-59 |
| UpdatedDate / UpdatedUser | để trống tới lần sửa đầu; máy chủ điền mỗi lần sửa (kể cả bật / tắt hàng loạt) | R-01-04-13, R-01-04-22 |
| HotelId | máy chủ gán khi tạo từ vai trò đang dùng (client KHÔNG gửi — không có trong lệnh), bất biến | R-01-04-15, A-97, A-83 |

Câu báo lỗi: theo bảng "Ngoại lệ & mã lỗi" của F-01-04 (rỗng, vượt độ dài, sai tập ký tự, trùng, không còn, còn tham chiếu, dòng nhập sai, tệp nhập sai) — câu cụ thể ở 5.4 / 5.6 / 5.9 / 5.14. Tên mã (REQUIRED, LENGTH, CODE_CHARSET, DUPLICATE, NOT_FOUND, IN_USE, IMPORT_ROW_INVALID, IMPORT_FILE_INVALID) là tên GỢI Ý `[AI đề xuất]` của F-01-04 — "mã lỗi kỹ thuật chốt ở GĐ 6"; PRD này dùng làm nhãn truy vết, KHÔNG đặt chuỗi mã vào hợp đồng (xem §10).

## 7. Permission matrix

Quyền không đổi theo A-97; phạm vi dữ liệu = khách sạn của vai trò đang dùng (R-01-04-15). Tên quyền = `Controller/Action` ở SSO (A-09, R67); mã `M01-F04-VIEW/-ADD/-EDIT/-DELETE` của SRS chỉ là cột truy vết (xuất / nhập / hàng loạt chưa có mã SRS).

| Endpoint | Permission |
|---|---|
| SearchPaged · Count · GetById · CountReferences · CountReferencesBatch | `[AuthorizePermission("Index")]` |
| Create · Edit · ImportTemplate · Import · BatchActivate · BatchDeactivate | `[AuthorizePermission("Edit")]` |
| Delete · BatchDelete | `[AuthorizePermission("Delete")]` |
| Export (cả dòng đã chọn) | `[AuthorizePermission("Export")]` |

Quyền cần seed ở SSO (`permission_registry: sso`, `@AppCode = hms`; dev tự chạy): `BookingStatus/Index`, `BookingStatus/Edit`, `BookingStatus/Delete`, `BookingStatus/Export` — theo `03-BookingStatus.md` "Quyền cần seed". `Detail` (bộ mặc định của prompt) ĐÃ BỎ khỏi script SSO — KHÔNG endpoint nào dùng (màn xem riêng không có — danh mục, D11) (A-140 C1 / A-145).

## 8. State machine

_(không có)_ — `Status` là bit phân loại Sử dụng / Ngừng sử dụng, không có chuyển trạng thái ràng buộc (A-60). Đổi bật → tắt chỉ kèm bước cảnh báo tham chiếu (9.5, 9.15); đổi tắt → bật không điều kiện. Tên thực thể `BookingStatus` KHÔNG phải trạng thái đơn đặt phòng (R-01-04-10) nên các bộ đặt sẵn `Activate / Deactivate` của khung (dành cho cờ trạng thái enum, loại trừ tên `…BookingStatus`) không dùng nguyên (xem §10).

## 9. Edge cases

### 9.1 Mã hoặc Tên trùng
- **Trigger:** thêm / sửa / nhập Excel với Mã (hoặc Tên) đã có — kể cả khác hoa thường ("a1" ↔ "A1"), kể cả bản ghi đã Ngừng sử dụng.
- **Detection:** App-layer pre-check trùng Mã, trùng Tên trong khách sạn đang mở (repository có phạm vi; loại trừ chính bản ghi khi sửa) + DB UNIQUE `UX_BookingStatus_HotelId_Code`, `UX_BookingStatus_HotelId_Name` bắt race condition.
- **Handling:** Reject với message "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng ô; không ghi (R-01-04-5).
- **Tranh chấp (A-145):** hai lượt Thêm / Sửa cùng Mã (hoặc Tên) đều qua bước kiểm trước ⇒ chỉ mục duy nhất chặn lượt sau; máy chủ đọc TÊN chỉ mục (`UX_BookingStatus_HotelId_Code` / `_Name`) và trả đúng câu của bước kiểm trước («Mã nguồn đặt phòng 'X' đã tồn tại» / «Tên nguồn đặt phòng 'X' đã tồn tại») kèm `field` `Code` / `Name` ⇒ lỗi dưới đúng ô; không nhận ra chỉ mục ⇒ câu chung «Mã hoặc Tên … đã tồn tại» không kèm `field`. Không ghi gì (giao dịch huỷ).
- **Confidence:** ✅ Cert
- **Why/Alternative considered:** Mã / Tên của bản ghi chỉ ngừng sử dụng KHÔNG được dùng lại; của bản ghi đã xoá thật thì được (R-01-04-4).

### 9.2 Dùng lại Mã / Tên sau khi xoá
- **Trigger:** tạo nguồn mới trùng Mã / Tên với nguồn đã xoá thật.
- **Detection:** chỉ mục duy nhất chỉ xét các dòng còn tồn tại.
- **Handling:** cho phép (R-01-04-4).
- **Confidence:** ✅ Cert

### 9.3 Mã hoặc Tên rỗng / vượt độ dài / sai tập ký tự
- **Trigger:** chuỗi rỗng hoặc toàn khoảng trắng; Mã > 50 hoặc Tên > 200 ký tự (sau khi bỏ khoảng trắng); Mã có khoảng trắng giữa, dấu tiếng Việt hoặc ký tự khác `_` `-`; gọi thẳng API bỏ qua giao diện.
- **Detection:** Validator-layer ở máy chủ + DB CHECK `CK_BookingStatus_Code` / `CK_BookingStatus_Name` làm lưới an toàn.
- **Handling:** Reject với message dưới đúng ô: "Mã không được để trống" / "Tên không được để trống" · "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" · "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối".
- **Confidence:** ✅ Cert

### 9.4 Đổi Mã khi bản ghi khác đang tham chiếu
- **Trigger:** sửa Mã của nguồn đã gán cho đơn đặt phòng.
- **Detection:** không phát hiện — `Reservation` lưu `BookingStatusId`, không lưu Mã.
- **Handling:** cho phép, KHÔNG cảnh báo; liên kết không vỡ (R-01-04-6, BR-M01-008). Đổi Tên cũng không cảnh báo — nguồn KHÔNG đặt luật xác nhận đổi tên cho module này (prep-prompt).
- **Confidence:** ✅ Cert

### 9.5 Ngừng sử dụng khi còn tham chiếu (một dòng)
- **Trigger:** sửa, công tắc Trạng thái đổi từ bật sang tắt, bấm Lưu.
- **Detection:** giao diện gọi đếm tham chiếu (5.7); tổng > 0.
- **Handling:** hiện cảnh báo M4 "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng (Đơn đặt phòng); Xác nhận ⇒ ghi; Từ chối ⇒ không ghi, giữ hộp thoại sửa (R-01-04-8, BR-M01-039). Tổng = 0 ⇒ ghi thẳng, không cảnh báo.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (máy chủ KHÔNG ép cờ xác nhận ngừng sử dụng — chỉ giao diện chặn; xem 5.5 bước 5)
- **Why/Alternative considered:** ép cờ xác nhận ở máy chủ (an toàn hơn khi gọi thẳng API) cần thêm trường lệnh — nguồn không yêu cầu `[NEEDS CONFIRMATION: Q3 — mặc định KHÔNG]`.

### 9.6 Xoá khi còn tham chiếu
- **Trigger:** bấm Xoá trong hộp sửa, hoặc `Xoá hàng loạt`, còn `Reservation` trỏ tới nguồn.
- **Detection:** đếm tham chiếu của khách sạn đang mở trước khi hiện xác nhận (giao diện, một dòng) và đếm lại ở máy chủ khi xoá (một dòng và từng dòng của lô).
- **Handling:** Reject với message "Không thể xoá vì đã có N bản ghi khác sử dụng"; giữ bản ghi; người dùng có thể tắt công tắc Trạng thái thay vì xoá (R-01-04-9, R-01-04-11, BR-M01-011/012/025). Xoá hàng loạt: dòng bị chặn giữ nguyên + báo IN_USE ở bảng kết quả, các dòng khác vẫn xoá (R-01-04-21).
- **Confidence:** ✅ Cert

### 9.7 Sửa hoặc xoá bản ghi không còn
- **Trigger:** hai quản trị viên thao tác cùng bản ghi; bản ghi đã bị xoá; dòng đã chọn ở trang bị xoá trước khi bấm hàng loạt.
- **Detection:** nạp theo Id không thấy.
- **Handling:** Reject với message "Dữ liệu không tồn tại"; ở thao tác hàng loạt ghi NOT_FOUND vào kết quả dòng đó, các dòng khác vẫn xử lý (R-01-04-20).
- **Confidence:** ✅ Cert

### 9.8 Khách sạn mới — được nạp sẵn nguồn đặt phòng chuẩn (A-107)
- **Trigger:** khách sạn mới được tạo (sự kiện EV-18 của module Hotel).
- **Detection:** bên nhận EV-18 `HotelDefaultsHotelCreatedHandler` (đồng bộ, CÙNG giao dịch tạo khách sạn, sau bản ghi con).
- **Handling:** nạp 14 nguồn đặt phòng của `HotelStandardCatalog.BookingSources` cho khách sạn VỪA tạo (TRUC_TIEP «Trực tiếp», DIEN_THOAI, WEBSITE, OTA, EMAIL, MXH, DOANH_NGHIEP, DAI_LY, GIOI_THIEU, BOOKING_COM, AGODA, TRAVELOKA, EXPEDIA, AIRBNB; Trạng thái Sử dụng) bằng đường ghi hẹp `AddForNewHotelAsync` (H1b — chỉ INSERT, chỉ khách sạn vừa INSERT trong chính giao dịch); KHÔNG nhật ký riêng (nhật ký tạo khách sạn là MỘT dòng); đụng chỉ mục duy nhất ⇒ rollback cả việc tạo khách sạn (`HOTEL_DEFAULTS_CONFLICT`). Sau khi nạp, dòng chuẩn là bản ghi THƯỜNG: sửa / ngừng / xoá như mọi nguồn đặt phòng. Script CÀI ĐẶT vẫn KHÔNG nạp dữ liệu khởi tạo và KHÔNG ghi `SeedLedger` (R-01-04-12, R-01-04-17; A-97); module KHÔNG có endpoint seed. Danh sách trống chỉ còn khi quản trị viên tự xoá hết (màn rỗng + nút Thêm).
- **Confidence:** ✅ Cert (A-107 thay «LÀM SAU» của A-97; mã: `HotelDefaultsHotelCreatedHandler.cs:145-151` + `HotelStandardCatalog.cs`) — đổi 2026-12-03 A-145.

### 9.9 Nguồn Ngừng sử dụng trong module khác
- **Trigger:** ô chọn nguồn đặt phòng khi TẠO MỚI đơn ở MOD-06.
- **Detection:** bản ghi `Status = false`.
- **Handling:** bị ẩn khỏi ô chọn khi tạo mới; vẫn hiển thị đúng ở dữ liệu lịch sử và báo cáo đã gắn nó (R-01-04-7, BR-M01-010). Ô chọn của module khác nạp qua API CÓ PHẠM VI khách sạn (VW-10, §10) — KHÔNG qua `categoryData` (§11, A-97); bản ghi dùng danh mục phải cùng `HotelId`, máy chủ kiểm trước khi lưu (R-01-04-16).
- **Confidence:** ⚠️ Verify `[AI-PROPOSED]` — module dùng (MOD-06) chưa sinh.

### 9.10 Có tham chiếu mới giữa lúc đếm và lúc ghi / xoá
- **Trigger:** `Reservation` mới trỏ tới nguồn ngay sau lần đếm, trước khi Xoá / Xoá hàng loạt.
- **Detection:** máy chủ đếm lại ngay trước khi xoá, trong cùng giao dịch ở mức **SERIALIZABLE** — Xoá đơn: giao dịch xoá; Xoá hàng loạt: `ValidateInTransaction` của bộ chạy lô (đếm TRONG giao dịch atomic của lô, `AtomicIsolationLevel = Serializable`), không còn đếm ở bước kiểm trước giao dịch (A-140 C3, lessons #26).
- **Handling:** nếu lúc đếm lại đã > 0 ⇒ chặn như 9.6 (lô: dòng đó IN_USE, dòng khác vẫn xoá). Đơn đặt phòng gán nguồn chen vào SAU lần đếm lại phải chờ giao dịch xoá kết thúc; hai lô tranh chấp có thể bế tắc ⇒ cả lô rollback, người dùng làm lại. Không có khoá ngoại vật lý (A-60).
- **Confidence:** ✅ Cert (A-140)

### 9.11 Đếm tham chiếu khi bảng Reservation chưa có trong CSDL
- **Trigger:** triển khai MOD-01 trước khi bảng `Reservation` (MOD-06) được tạo.
- **Detection:** bảng thiếu khi đếm.
- **Handling:** theo luật B2, model + repository của `Reservation` do module này tạo (chỉ đọc); bảng vật lý do script cài đặt của MOD-06. Thứ tự cài đặt: tạo bảng `Reservation` trước khi bật Xoá / Ngừng sử dụng `[AI-PROPOSED]`.
- **Confidence:** ⚠️ Verify

### 9.12 Cỡ trang mặc định 50, tối đa 100
- **Trigger:** mở danh sách; người dùng đổi số dòng / trang.
- **Detection:** tham số PageSize ngoài 1…100.
- **Handling:** mặc định 50 dòng; vượt 100 ⇒ cắt về 100 (R-01-04-16, BR-M01-040, F-01-04 luồng Xem). Khai ở `model.yaml → root.listStandard.pageSize: { default: 50, max: 100 }` (R83 LS8): FE đọc `default`, BE đọc `default` + `max`. Chọn dòng để thao tác hàng loạt chỉ trong trang hiện tại ⇒ tối đa 100 dòng một lô (`batchActions.maxBatchSize: 100`).
- **Confidence:** ✅ Cert

### 9.13 Xuất Excel theo bộ lọc và theo dòng đã chọn
- **Trigger:** bấm `Xuất Excel` (đầu trang) hoặc `Xuất đã chọn` (menu hàng loạt).
- **Detection:** yêu cầu mang bộ lọc / tìm kiếm / sắp xếp đang áp, hoặc danh sách Id đã chọn.
- **Handling:** `Xuất Excel` xuất TOÀN BỘ khớp bộ lọc (không chỉ trang xem), theo thứ tự đang sắp; `Xuất đã chọn` xuất đúng các Id; cần quyền `Export` cho cả hai (R-01-04-18, R-01-04-20). Trần số dòng đọc là trần của lõi (50.000) — dữ liệu danh mục nhỏ nên không chạm. Không có cột tra cứu (`*Object`, tên phẳng) ⇒ chế độ dòng đã chọn không bị cột rỗng (R47.K không áp).
- **Confidence:** ✅ Cert

### 9.14 Nhập Excel
- **Trigger:** `Nhập Excel` → chọn tệp.
- **Detection:** lượt mô phỏng đọc toàn bộ tệp: tiêu đề cột, từng dòng.
- **Handling:** mỗi dòng áp R-01-04-1…5; trùng trong CSDL (trong khách sạn đang mở) VÀ giữa các dòng trong tệp (không phân biệt hoa thường; dòng sau trùng dòng trước ⇒ lỗi ở dòng sau) ⇒ DUPLICATE; ô Mã / Tên toàn khoảng trắng ⇒ REQUIRED; Mã sai tập ký tự ⇒ CODE_CHARSET; vượt độ dài ⇒ LENGTH; tệp rỗng / sai mẫu / thiếu cột ⇒ IMPORT_FILE_INVALID; chỉ THÊM — dòng có Mã trùng bản ghi sẵn có là LỖI chứ không cập nhật (R-01-04-19). Lượt mô phỏng không ghi gì (cả khi có dòng hợp lệ).
- **Confidence:** ✅ Cert (luật dòng) · ⚠️ Verify (tệp còn dòng lỗi khi xác nhận nhập; giá trị chữ của cột Trạng thái — Q4)

### 9.15 Ngừng sử dụng hàng loạt khi còn tham chiếu
- **Trigger:** chọn ≥ 1 dòng đang Sử dụng → `Đặt Ngừng sử dụng`.
- **Detection:** giao diện gọi 5.8; tổng đếm > 0.
- **Handling:** hiện MỘT hộp xác nhận chung M6 nêu tổng số bản ghi đang tham chiếu và số của từng dòng (R-01-04-22; UI-01-04-4); Xác nhận ⇒ áp cho MỌI dòng đã chọn; Từ chối ⇒ không ghi gì. Tổng = 0 ⇒ ghi thẳng. Hộp phương án khác (xác nhận từng dòng, hoặc bỏ qua dòng còn tham chiếu) KHÔNG chọn — dev chốt MỘT hộp chung.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (khung chưa có bước xác nhận cho bật / tắt hàng loạt — phương án gần nhất ở §10)

### 9.16 Nhật ký của thao tác hàng loạt
- **Trigger:** `Xoá hàng loạt`, `Đặt Sử dụng`, `Đặt Ngừng sử dụng`.
- **Detection:** nguồn (R-01-04-20): "mỗi dòng đổi ghi nhật ký như thao tác đơn".
- **Handling:** bộ thực thi lô của khung ghi ĐÚNG MỘT dòng nhật ký tổng kết cho cả lô (số dòng, số thành công / lỗi), và cấm ghi nhật ký từng dòng trong bước xử lý dòng — nên nhật ký từng trường theo từng dòng (A-67) KHÔNG làm được trong khung hiện tại; phương án gần nhất = một dòng tổng kết của lô `[DEVIATION D2; NEEDS CONFIRMATION: Q1]`.
- **Confidence:** ⚠️ Verify

### 9.17 Bản ghi hoặc tham chiếu của khách sạn khác
- **Trigger:** gọi thẳng API với `Id` của khách sạn khác (GetById / Edit / Delete / CountReferences / CountReferencesBatch / Export dòng đã chọn / hàng loạt); đơn vị của vai trò chưa được gán khách sạn; đổi vai trò khi đang mở màn.
- **Detection:** repository có phạm vi (H1, `IHotelScoped`) so `HotelId` của bản ghi với khách sạn của vai trò.
- **Handling:** hàm theo `Id` ⇒ 403, không ghi; thao tác hàng loạt ⇒ dòng đó NOT_FOUND, giữ nguyên; danh sách / đếm / xuất theo bộ lọc chỉ lọc; đơn vị chưa gán khách sạn ⇒ chặn (400), không ghi. Giao diện: đổi ngữ cảnh tài khoản thì xoá dữ liệu đang hiện và tải lại; đổi khách sạn thì xoá cả bộ lọc cũ `[AI-PROPOSED]`.
- **Confidence:** ✅ Cert (R-01-04-15, A-97, A-83, A-84)

### 9.18 Sửa bản ghi người khác vừa đổi
- **Trigger:** hai người cùng mở hộp Sửa cùng một nguồn đặt phòng; người thứ nhất Lưu (hoặc Đặt Sử dụng / Ngừng sử dụng hàng loạt chạy) trước khi người thứ hai Lưu.
- **Detection:** lệnh Sửa mang `ExpectedUpdatedDate` = mốc `UpdatedDate` (chưa sửa ⇒ `CreatedDate`) lúc mở hộp; máy chủ so theo tick với mốc đang lưu, và `UpdatedDate` là concurrency token nên người khác ghi chen giữa lúc so và lúc lưu cũng bị bắt (A-140 C2).
- **Handling:** Reject ERR-STATE «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại» (trường `ExpectedUpdatedDate`), KHÔNG ghi, KHÔNG nhật ký; giao diện nạp lại bản mới nhất vào hộp. «Lưu» giữ hộp mở dùng mốc của bản vừa lưu nên lưu lần hai của CHÍNH người dùng không bị chặn. Thiếu mốc ⇒ 400 «Thiếu mốc thời gian của bản ghi — hãy tải lại rồi làm lại».
- **Confidence:** ✅ Cert (A-140, dev «chốt hết theo đề xuất»)

## 10. Notes

- **Nguồn quy tắc:** `F-01-04-nguon-dat-phong.md` R-01-04-1…22 (dẫn BR-M01-xxx ở cột nguồn từng dòng §6 / §9).
- **Tên module = tên entity = `BookingStatus`** (khác `MeasureUnit` / `Unit`): không cần `rootEntity` riêng; controller `BookingStatusController` (route `api/main/BookingStatus`, tên quyền `BookingStatus/…`); dịch vụ / DTO / lệnh theo entity (`IBookingStatusService`, `BookingStatusDTO`, `CreateBookingStatusCommand`…).
- **Code là khoá tự nhiên NHƯNG KHÔNG dùng shorthand `naturalKey: Code`:** vocabulary ép `^[a-z0-9-]+$` và `GetByCode`; luật thật khác (cho chữ HOA, `_`; không tra theo Code — R-01-04-1, R-01-04-6). Regex khai tay ở `model.yaml` (`pattern` + `patternMessage`) vì nguồn nêu rõ định dạng (BR-M01-048).
- **KHÔNG có luật xác nhận đổi tên** (khác `MeasureUnit`): không `ConfirmXxxRename`, không `commandOnly`; lệnh Create / Edit suy từ `model.yaml`.
- **Mã lỗi** (REQUIRED, LENGTH, … IN_USE, IMPORT_*): tên gợi ý của F-01-04; khung KHÔNG có sổ mã lỗi chuỗi cho module — `APIResponse.ErrorCode` là enum đóng của lõi, FE phân biệt lỗi nghiệp vụ bằng `Status` + `Message`. Hợp đồng ghi đúng CÂU báo; tên mã giữ làm nhãn truy vết (GAP G1, cùng điểm với MeasureUnit).
- **Danh sách (list):** đầu trang: `Thêm mới` (chính), `Xuất Excel`, `Nhập Excel`, `Lịch sử` (nút lõi), trợ giúp; ô chọn dòng ĐẦU TIÊN (trước STT); chọn xong hiện menu `Hành động (N)` + `✕ Bỏ chọn`; hàng chip trạng thái; lưới ≤ 8 cột; tìm ở TIÊU ĐỀ CỘT, không ô tìm nhanh (UI-01-04-1); trạng thái hiện theo cột bool chuẩn của khung (xem §12; F-01-04 M1 viết "pill có viền"); rỗng chưa có dữ liệu: "Chưa có nguồn đặt phòng" + nút "Thêm nguồn đặt phòng"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại" (F-01-04 mục Giao diện M1).
- **`listStandard`:** KHÔNG khai `exclude` (CÓ xuất + nhập — R83 mặc định CÓ; dev chốt 2026-11-21 đảo UI-01-04-2) ⇒ không cần `reason`; `pageSize: { default: 50, max: 100 }` (R83 LS8; R-01-04-16).
- **Thao tác hàng loạt (R-01-04-20…22):** `BatchDelete` theo `ICrudServiceSplit` của lõi (quyền Delete, bắt `ConfirmIrreversible`, kiểm tham chiếu từng dòng bằng `ValidateInTransaction` một truy vấn gom, trong giao dịch SERIALIZABLE của lô — A-140 C3); `BatchActivate` / `BatchDeactivate` (quyền Edit, như bản đơn — chuẩn khung cho bật / tắt hàng loạt) khai ở `model.yaml → root.batchActions.actions` kiểu tuỳ chỉnh (tầng 3) với đột biến `Status` kiểu bool — bộ đặt sẵn `Activate / Deactivate` của khung đòi cờ trạng thái enum 2 giá trị và loại trừ tên `…BookingStatus` (GAP G2). Không có bước xác nhận trong bộ đặt sẵn (lõi `StatusListBase` chỉ có hộp ghi chú) ⇒ M6 là hộp `confirm` bespoke (extraScreens, STUB, `trigger: bulk`) gọi `CountReferencesBatch` rồi `BatchDeactivate` (GAP G3).
- **Nhập Excel:** khung lõi `CatalogImportBase<CreateBookingStatusCommand>` — `Application/Import/BookingStatusImportService.cs` (mỗi lớp một tệp), đăng ký keyed `"BookingStatus"` (= tên controller); `GetImportSpec()` ba cột Mã · Tên · Trạng thái (`Trạng thái` mặc định `1`); `BuildImportSpec(dryRun)` gọi `WithDuplicateCheck` cho Code và Name (R85 / RD-76 — không dùng `RD-76-OPTOUT`).
- **Công bố cho module khác (VW-10):** lời gọi mang khách sạn, chỉ trả bản ghi của khách sạn đó, sắp theo Name tăng dần theo bảng so sánh tiếng Việt (R-01-04-16). Theo A-97 KHÔNG còn `categoryData`; đường công bố là API có phạm vi của module DÙNG (khuôn `Customer/SearchGuestClasses`) — CHƯA làm ở lượt này vì module Đặt phòng (MOD-06) chưa sinh, chưa nơi nào dùng ⇒ `[NEEDS CONFIRMATION: VW-10 là interface DI riêng khi MOD-06 / MOD-15 sinh]`.
- **Phạm vi khách sạn (H1, A-84, A-97):** `BookingStatus` cài `IHotelScoped`, repository kế thừa `HotelScopedRepository<,>`; không `[CategorySql]` / `ICategoryCacheService`; không `UpdateWhereAsync` / `ExecuteUpdate`. Đếm `Reservation` (chưa `IHotelScoped` — mô hình chỉ đọc của MOD-06, hình thức thanh toán còn đếm toàn hệ thống trên cùng bảng) bằng điều kiện `HotelId` tường minh lấy từ bản ghi đã nạp qua repository có phạm vi `[AI-PROPOSED]`.
- **Chuyển dữ liệu:** CSDL đang có bảng dùng chung cũ cần script chung của đợt A-97 (thêm `HotelId`, chép dòng cho mọi khách sạn đang có, trỏ lại `Reservation.BookingStatusId` theo `Code`, đổi chỉ mục) — ngoài lượt này.
- **Hàm đếm tham chiếu DC-12:** hiện biết đúng một tham chiếu `Reservation.BookingStatusId`, đếm trong khách sạn đang mở (R-01-04-11); danh sách tham chiếu logic chưa chốt nơi giữ — QP-5 ở `MODULES.md` ⇒ tạm theo từng quy tắc `R-…` của chức năng `[NEEDS CONFIRMATION: QP-5]`.
- **Nhật ký:** một dòng `adm.Log` cho mỗi trường đổi, dạng "trường: cũ → mới" (A-67); thêm, sửa, xoá, nhập đều ghi cùng giao dịch (R-01-04-14); thao tác hàng loạt: xem 9.16.
- **Giờ hệ thống:** ngày kiểm toán lấy từ đồng hồ ứng dụng.
- **Quyền SSO & script SQL:** seed quyền (`BookingStatus/Index · Edit · Delete · Export`) là việc chạy tay của dev (không có script nạp dữ liệu khởi tạo — A-97) (script khuôn `sso-register-functions.sql`, `@AppCode = hms`); không chạy trên CSDL thật khi chưa duyệt (`03-BookingStatus.md`).
- **Mẫu Excel xuất:** `Export/BookingStatus/export.json` do bộ sinh tạo; `export.xlsx` (mẫu có tiêu đề + độ rộng) là tệp dev cung cấp — thiếu thì lõi sinh trang tính trần (R47.G WARN, không chặn).
- **Collation:** đề xuất `Vietnamese_100_CI_AS` (A-60 ◐) — CSDL thật phải không phân biệt hoa thường ⇒ `[NEEDS CONFIRMATION: dev xác nhận collation — A-60]`.

## 11. CategoryData

- **Enums:** _(không có)_ — `Status` là bit thật, không enum.
- **sqlCache:** _(rỗng)_ — entity THEO KHÁCH SẠN KHÔNG được `[CategorySql]` / `ICategoryCacheService` (cache lõi theo tên kiểu, dùng chung mọi khách sạn — A-84 mục 4, A-97). Gói `categoryData.BookingStatuses` bị bỏ; module khác nạp ô chọn qua API có phạm vi (§10, VW-10).

## 12. Screen inventory

**5 màn** (đã `[dev duyệt 2026-11-21]`; theo A-97 bố cục không đổi, không có ô chọn khách sạn, đổi vai trò thì tải lại — 9.17; chi tiết ở mục Giao diện của F-01-04): 2 màn top-level + 3 hộp xác nhận bespoke (extraScreens, STUB) + hộp Nhập Excel là hộp của LÕI (không khai thành màn). Feature dựng ở `features/main/booking-status` (route BE `api/main/BookingStatus`).

| Màn hình | Loại | Chức năng | API dùng | Quan hệ |
|---|---|---|---|---|
| `BookingStatusList` (M1) | `list` | Danh sách phân trang 50 dòng (tối đa 100); ô chọn dòng đầu tiên (chỉ trang hiện tại); tìm ở tiêu đề cột (Mã, Tên, Trạng thái); hàng chip trạng thái (Tất cả · Sử dụng · Không sử dụng, kèm số đếm); sắp theo Id giảm dần; nút trang: `Thêm mới`, `Xuất Excel`, `Nhập Excel`, `Lịch sử`; nút dòng: `Sửa` (bấm đúp dòng cũng mở); menu `Hành động (N)` + `✕ Bỏ chọn`: Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (mục phá huỷ CUỐI) | SearchPaged, Count, Export, ImportTemplate, Import, BatchDelete, BatchActivate, BatchDeactivate | — |
| `BookingStatusForm` (M2) | `form-dialog` · dual · `md` | Thêm / sửa. Mã* (chữ, ≤ 50) · Tên* (chữ, ≤ 200) · Trạng thái (công tắc, bật sẵn). Nút: `Lưu` (chính), `Đóng`, `Xoá` (chỉ khi sửa) | GetById, Create, Edit, Delete | — |
| `BookingStatusDeleteConfirm` (M3) | `confirm` · `sm` | Xác nhận xoá — CHỈ hiện khi đếm tham chiếu = 0; còn tham chiếu thì hiện lỗi "Không thể xoá vì đã có N bản ghi khác sử dụng" thay cho hộp này | CountReferences, Delete | mở từ nút `Xoá` của M2 |
| `BookingStatusDeactivateConfirm` (M4) | `confirm` · `md` | Cảnh báo ngừng sử dụng khi còn tham chiếu: "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng; nút `Xác nhận` / `Từ chối`; Từ chối giữ hộp sửa | CountReferences, Edit | mở khi `Lưu` ở M2 với Trạng thái bật → tắt |
| (M5) Nhập Excel | hộp nhập của LÕI (`GImportDialog`) | Tải tệp mẫu (Mã · Tên · Trạng thái) · chọn tệp · bảng kiểm lỗi theo số dòng · nút xác nhận nhập — KHÔNG tự thiết kế; mở bởi nút `Nhập Excel` của M1 | ImportTemplate, Import (khai ở `uses` của M1) | mở từ M1 |
| `BookingStatusDeactivateBulkConfirm` (M6) | `confirm` · `md` | Xác nhận đặt Ngừng sử dụng hàng loạt: MỘT hộp chung nêu tổng số bản ghi đang tham chiếu + số của từng dòng; nút `Xác nhận` / `Từ chối`; Từ chối không ghi gì; chỉ hiện khi tổng > 0 | CountReferencesBatch, BatchDeactivate | mở từ menu hàng loạt của M1 |
| (hộp xoá hàng loạt + kết quả) | hộp của LÕI (`bulkDelete()` / `BulkResultDialog`) | Hộp xác nhận có ô "Tôi hiểu…" + bảng kết quả từng dòng — không tự thiết kế | BatchDelete | mở từ menu hàng loạt của M1 |

**Bố cục form (bằng lời):** ba hàng xếp dọc như hình phác M2 — Mã, Tên, Trạng thái (công tắc) — MỘT khối `kind: form` không tiêu đề nhóm. Form có 3 ô (< 5) nên luật chia nhóm C30 (SLS 3.4.0, từ 5 ô) KHÔNG áp dụng. `Lịch sử` ở M1 là nút lõi (popup nhật ký) — không khai.

**Cột lưới M1:** ô chọn dòng · STT · Mã (đậm, tìm) · Tên (tìm) · Trạng thái (tìm; chip) · Ngày tạo · Ngày sửa. F-01-04 M1 viết "pill có viền «Sử dụng» / «Ngừng sử dụng»"; `screens.yaml` dùng cột bool chuẩn của khung (`cell: status`, preset `active`: biểu tượng ✓ / ✗ — quy ước cờ bật / tắt) như GuestClass / MeasureUnit `[NEEDS CONFIRMATION: cột Trạng thái hiện icon hay pill chữ — điểm mở CHUNG của ba module; đổi sang `cell: boolPill` + `onText` / `offText` nếu chọn pill, chữ nguyên văn không qua i18n]` (DEVIATION D4).

**Hàng chip trạng thái:** một cột chính = Trạng thái (bit sử dụng / không sử dụng) ⇒ chip CHỌN ĐƠN, kèm số đếm (5.2).

**Danh sách (R83):** Excel mặc định "có" ⇒ KHÔNG khai `exclude`; cỡ trang 50 / 100 ở `pageSize` (9.12).

## 📋 Dev verify checklist

- [x] Mục đích section đúng business intent? (dev đã chốt prep-prompt 2026-11-21)
- [x] Vocabulary shorthand đúng? (audit standard · permission standard + Export · volume small)
- [ ] **Nhật ký lô** (9.16): chấp nhận MỘT dòng tổng kết cho cả lô thay vì từng dòng như R-01-04-20 (DEVIATION D2)?
- [ ] **CountReferences / CountReferencesBatch** (5.7, 5.8): quyền `Index`? Máy chủ có ép xác nhận khi ngừng sử dụng (9.5, 9.15) — mặc định KHÔNG?
- [ ] **Nhập Excel** (5.14): giá trị chữ cột Trạng thái; tệp còn dòng lỗi khi xác nhận nhập có bị chặn cả tệp không?
- [ ] **Cột Trạng thái** hiện icon (như #1, #2 — đang dùng) hay pill chữ «Sử dụng / Ngừng sử dụng» (đúng chữ F-01-04 M1)?
- [ ] Edge cases ⚠️ Verify: 9.5, 9.9, 9.10, 9.11, 9.14, 9.15, 9.16
- [x] A-97 (2026-11-26): danh mục theo khách sạn — không `categoryData`, không dữ liệu khởi tạo; đường công bố VW-10 chờ MOD-06

Đã `status: reviewed` (dev chốt 2026-11-21) → chạy `/analyst Module:BookingStatus`.
