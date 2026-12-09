---
module: PaymentMethod
modulePrefix: App
dataContext: B
version: 2
bmad_artifact: PRD
format_version: 1
generated: 2026-11-21
generator: /spec-prep
status: reviewed
---

# PRD — PaymentMethod (Hình thức thanh toán)

> Đầu vào: `prep-prompt.md` (dev chốt `/sql-interview` 2026-11-21, KHÔNG sửa) · chức năng `_architecture/features/F-01-07-hinh-thuc-thanh-toan.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M2 + M5–M6; R-01-07-1…23) · DDL `_architecture/sql-table/Payment.sql` (+ `Reservation.sql` chỉ đọc) · `_plan/prompts/06-PaymentMethod.md` · `MODULES.md` §9.6.
> **v2 (2026-11-27, A-97):** danh mục chuyển từ DÙNG CHUNG sang THEO KHÁCH SẠN theo `F-01-07` mới và `_architecture/sql-table/Payment.sql`; các mục §0–§7, §9–§12 đã sửa theo (A-97 thay BR-M01-015 và phần danh mục của A-10; A-97 cũng bỏ dữ liệu khởi tạo lúc cài đặt). Chỗ nào còn trái (kể cả `prep-prompt.md`, không sửa) thì theo `F-01-07`.
> `status: reviewed` vì dev đã nói "chốt" cho mọi điểm của prep-prompt; mọi điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`.
> Mẫu cùng khuôn đã sinh để đối chiếu cấu trúc: `BookingStatus` (#3 — cùng bộ Xuất / Nhập Excel + ô chọn dòng + hàng loạt, cùng kiểu đếm tham chiếu), `MeasureUnit` (#2 — cùng kiểu ĐỔI TÊN: tên spec ≠ tên entity). KHÁC #3: tên spec = controller = `PaymentMethod` còn entity / bảng = `Payment` (D-02, KHÔNG đổi tên bảng); danh sách 3 giá trị mặc định giữ cho lượt sau (R-01-07-13); cột đếm là `Reservation.PaymentId`.

## 0. Executive Summary

- **Mục đích module:** danh mục THEO KHÁCH SẠN (A-97) hình thức thanh toán (Tiền mặt, Chuyển khoản, Thẻ…) chọn khi tạo đơn đặt phòng của khách sạn đó; chỉ là nhãn tham khảo, không phải dịch vụ thanh toán (F-01-07 "Mục tiêu").
- **Stakeholders:** Quản trị viên (sửa danh mục) · module Đặt phòng – lưu trú MOD-06 (`Reservation.PaymentId`, đếm tham chiếu; MOD-06 bắt chọn khi tạo đơn — R-01-07-12).
- **Giá trị:** mỗi khách sạn tự quản danh mục hình thức thanh toán của mình; giá trị KHÔNG điều khiển logic và KHÔNG tạo / đổi giao dịch (R-01-07-10, BR-M01-029, D15).
- **Độ phức tạp:** Simple về dữ liệu (1 entity, 3 cột nghiệp vụ + 4 cột kiểm toán, không bảng con), cùng khuôn #3 BookingStatus: có Xuất / Nhập Excel + thao tác hàng loạt (xoá · đặt Sử dụng · đặt Ngừng sử dụng · xuất đã chọn) và hai kiểu đếm tham chiếu (một dòng; nhiều dòng cho hộp xác nhận chung M6).
- **Rủi ro chính:** (1) danh sách tham chiếu logic (DC-12) chưa chốt nơi giữ — QP-5 `[NEEDS CONFIRMATION: QP-5]`; (2) bảng `Reservation` thuộc MOD-06; model + repository của nó đã do #3 BookingStatus tạo (entity-reuse-check 2026-11-21: ĐỦ ⇒ dùng nguyên), bảng vật lý vẫn do MOD-06 (xem 9.11); (3) nhật ký của thao tác hàng loạt: nguồn đòi mỗi dòng ghi như thao tác đơn (R-01-07-21) còn bộ thực thi lô của khung ghi MỘT dòng tổng kết cho cả lô (xem 9.16); (4) tên module `PaymentMethod` ≠ entity `Payment` — mọi tên lớp theo ENTITY, chỉ controller / quyền / thư mục spec / thư mục `Export/` / khoá dịch vụ Nhập theo MODULE (xem §10).
- **Ngoài phạm vi:** màn xem riêng (danh mục, D11); nạp dữ liệu khởi tạo ở script CÀI ĐẶT (A-97; R-01-07-13, R-01-07-18) — khách sạn MỚI được nạp bộ chuẩn bởi bên nhận EV-18 của module Hotel (A-107, §9.8), không phải việc của module này; bắt buộc chọn hình thức khi tạo đơn (việc của MOD-06, R-01-07-12); công bố VW-10 bằng giao diện DI (xem §10); tách nhỏ bảng tham chiếu logic (QP-5).

## 1. Mục đích

Quản lý danh mục hình thức thanh toán (Tiền mặt, Chuyển khoản, Thẻ…). Quản trị viên thêm / sửa / xoá, nhập từ Excel, xuất ra Excel và thao tác nhiều dòng một lần; `Reservation.PaymentId` tham chiếu danh mục này theo `Id`. Danh mục thuộc riêng MỘT khách sạn (A-97): `HotelId` do máy chủ suy từ vai trò đang dùng (A-83), client KHÔNG gửi, bất biến sau khi tạo; xem, thêm, sửa, ngừng, xoá, xuất, nhập và hàng loạt chỉ trên bản ghi của khách sạn đang mở, bản ghi khách sạn khác gọi thẳng theo Id bị từ chối (R-01-07-16).

> Lưu ý đặt tên: `Payment` ở đây là NHÃN hình thức thanh toán, KHÔNG phải giao dịch thanh toán hay công nợ (R-01-07-10). Không có máy trạng thái.

## 2. Schema attributes (vocabulary)

```yaml
audit: standard            # CreatedDate, CreatedUser, UpdatedDate, UpdatedUser (R-01-07-14, A-59)
naturalKey: (không dùng shorthand Code)   # luật mã khác vocabulary.naturalKey.Code → xem §10
permission: standard+export  # Index / Edit / Delete + Export (R-01-07-19); Import dùng Edit (R-01-07-20); hàng loạt theo quyền hành động đơn (R-01-07-21)
volume: small              # vài bản ghi mỗi khách sạn; theo khách sạn nên KHÔNG categoryData sqlCache (§11, A-97)
crud: standard             # + Count (hàng chip) + CountReferences / CountReferencesBatch (đếm tham chiếu) + BatchDelete / BatchActivate / BatchDeactivate + Export + ImportTemplate / Import
```

**Auto-extras** (từ `vocabulary.crud.autoExtras`): `GetByCode` KHÔNG sinh — nơi khác tham chiếu theo Id, không tra theo Code (R-01-07-6) `[AI-PROPOSED]`; `Edit{Entity}StatusCommand` KHÔNG sinh — `Status` là bit bật / tắt đi cùng form sửa, không phải enum (A-60); bật / tắt hàng loạt là `BatchActivate` / `BatchDeactivate` (5.10, 5.11).

## 3. SQL DDL

**Bảng sở hữu:** `Payment` · Nguồn DDL: `{app_contracts}/_architecture/sql-table/Payment.sql` (bản chép dưới đây chỉ để đọc — nguồn sự thật là tệp bảng, rules.md A3).

```sql
-- ────────────────────────────────────────────────────────────────────────────
-- 1. Payment — Hình thức thanh toán (root, THEO KHÁCH SẠN: HotelId bắt buộc, bất biến, không khoá ngoại; A-97, A-60)
-- ────────────────────────────────────────────────────────────────────────────
CREATE TABLE dbo.Payment (
    Id            int            IDENTITY(1,1) NOT NULL,
    HotelId       int            NOT NULL,   -- khách sạn (A-97); bắt buộc, bất biến sau khi tạo, không khoá ngoại (A-60)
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
-- KHÔNG có dữ liệu khởi tạo lúc CÀI ĐẶT (R-01-07-13, R-01-07-18; A-97). Khách sạn MỚI được nạp 8 hình thức thanh toán chuẩn khi tạo khách sạn (A-107 — HotelDefaultsHotelCreatedHandler + HotelStandardCatalog.PaymentMethods; xem §9.8).
```

> Chỉ mục duy nhất theo khách sạn `(HotelId, Code)` / `(HotelId, Name)` là chỉ mục THƯỜNG, không lọc theo `Status`; so hoa thường theo collation CSDL (A-60) — nên trong cùng khách sạn "a1" trùng "A1" và bản ghi Ngừng sử dụng vẫn giữ chỗ (R-01-07-3, R-01-07-4); hai khách sạn được dùng cùng Mã / Tên.

### Bảng dùng chung (tự tạo nếu thiếu)

| Entity | Vai trò | Nguồn DDL | Tạo | Dùng để |
|---|---|---|---|---|
| `Reservation` | `(lookup, external)` — chỉ đọc, MOD-06 sở hữu | `{app_contracts}/_architecture/sql-table/Reservation.sql` | model + repository ĐÃ CÓ (do #3 BookingStatus tạo; entity-reuse-check `--prompt` 2026-11-21: `Reservation` ĐỦ ⇒ DÙNG NGUYÊN, không tạo lại; nếu thiếu thì tạo theo B2) | CHỈ đếm `Reservation.PaymentId` của khách sạn đang mở (lọc `HotelId` tường minh — mô hình chưa `IHotelScoped`, chờ MOD-06) (R-01-07-11, DC-12; cột `int NULL` — hàng NULL KHÔNG tính; có `IX_Reservation_PaymentId`). KHÔNG controller / dịch vụ / DTO; KHÔNG dán DDL vào PRD; KHÔNG sửa DDL. |
| `ApplicationUser` | `(lookup, external)` Core | — | không (lõi) | cột kiểm toán `CreatedUser` / `UpdatedUser` — gắn tên qua dịch vụ ánh xạ người dùng của lõi. |

## 4. Entity tree

```
Payment (root, IAggregateRoot)                    — no children (single-entity); module = controller = PaymentMethod, entity = Payment (D-02)
└── (đọc) Reservation@Main                        — lookup, external, chỉ đếm Reservation.PaymentId (không con, không cascade)
```

**Atomic API scopes:**
- Create → INSERT `Payment` (+ nhật ký từng trường)
- Edit → UPDATE `Payment` (+ nhật ký MỘT dòng mỗi trường đổi); `Status` true → false: xem 9.5
- Delete → REJECT khi còn `Reservation` tham chiếu (đếm ở dịch vụ, KHÔNG có FK / DB cascade), ngược lại DELETE thật một dòng; KHÔNG xoá mềm (R-01-07-9, R-01-07-11)
- BatchDelete → như Delete nhưng TỪNG dòng: dòng còn tham chiếu bị loại (IN_USE), các dòng khác vẫn xoá (R-01-07-22)
- BatchActivate / BatchDeactivate → UPDATE `Status`, `UpdatedDate`, `UpdatedUser` từng dòng (R-01-07-23)
- Import → INSERT từng dòng hợp lệ của tệp (qua `Create`, cùng guard với hộp Thêm) (R-01-07-20)

## 5. Functions / Endpoints

**Quick nav:** [SearchPaged](#51-searchpaged) · [Count](#52-count) · [GetById](#53-getbyid) · [Create](#54-create) · [Edit](#55-edit) · [Delete](#56-delete) · [CountReferences ⭐](#57-countreferences) · [CountReferencesBatch ⭐](#58-countreferencesbatch) · [BatchDelete ⭐](#59-batchdelete) · [BatchActivate](#510-batchactivate) · [BatchDeactivate ⭐](#511-batchdeactivate) · [Export ⭐](#512-export) · [ImportTemplate](#513-importtemplate) · [Import ⭐](#514-import)

---

### 5.1 SearchPaged
**`GET /api/main/PaymentMethod/SearchPaged`** · Permission: Index

**Input fields:**
| Field | Type | Required | Default | Note |
|---|---|---|---|---|
| PageIndex | int | no | 1 | 1-based |
| PageSize | int | no | **50** (R-01-07-17, BR-M01-040) | tối đa **100** (`listStandard.pageSize`, spec-lint R83 LS8) — xem 9.12 |
| SortBy / SortType | string | no | `Id` / giảm dần | cho phép sắp theo: Id, Code, Name, Status, CreatedDate, UpdatedDate |
| Code | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Mã — UI-01-07-1) |
| Name | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Tên) |
| Status | bool | no | — | lọc Sử dụng / Ngừng sử dụng (ô tìm ở cột Trạng thái + hàng chip, xem 5.2) |

**Business behavior — Filter:**
1. Tìm theo Mã (chứa chuỗi, không phân biệt hoa thường).
2. Tìm theo Tên (chứa chuỗi, không phân biệt hoa thường).
3. Lọc theo Trạng thái (một giá trị: Sử dụng hoặc Ngừng sử dụng; bỏ trống = Tất cả).
4. KHÔNG có ô tìm nhanh riêng ngoài lưới (UI-01-07-1, luật L4); "tìm theo `Code` hoặc `Name`" của luồng Xem vẫn làm được bằng hai ô ở tiêu đề cột.

**Business behavior — Sort:** mặc định `Id` giảm dần (R-01-07-17); cột cho phép sắp như bảng trên; `SortBy` không hợp lệ ⇒ rơi về mặc định, không báo lỗi.

**Outcomes:**
- Trả danh sách phân trang kèm tổng số dòng và thông tin trang, CHỈ bản ghi của khách sạn đang mở (R-01-07-16, A-97).
- Cột hiển thị: Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa (F-01-07, bảng Tác động bảng — SELECT).

**Edge cases:** [9.12](#912-cỡ-trang-mặc-định-50-tối-đa-100)

---

### 5.2 Count
**`GET /api/main/PaymentMethod/Count`** · Permission: Index

**Why exist:** hàng chip trạng thái "Tất cả · Sử dụng · Không sử dụng" kèm số đếm ở đầu danh sách (M1) — số bản ghi theo từng giá trị Trạng thái.

**Input fields:** cùng bộ lọc với SearchPaged, TRỪ cột Trạng thái (chính cột chip) và phân trang.

**Business behavior:**
1. Áp bộ lọc Mã / Tên đang có (nếu người dùng đã gõ ở tiêu đề cột); chỉ đếm bản ghi của khách sạn đang mở (A-97).
2. Đếm số bản ghi theo Sử dụng, Không sử dụng; "Tất cả" = tổng hai nhóm.

**Outcomes:** trả hai số đếm (Sử dụng, Không sử dụng) + tổng.

---

### 5.3 GetById
**`GET /api/main/PaymentMethod/GetById/{id}`** · Permission: Index

**Input fields:** `id` (int, bắt buộc).

**Business behavior:** nạp lại bản ghi MỚI NHẤT theo Id trước khi mở hộp sửa (F-01-07 — luồng Sửa bước 1).

**Outcomes:**
- Có bản ghi → trả đủ Mã, Tên, Trạng thái, các cột kiểm toán.
- Không còn bản ghi → báo "Dữ liệu không tồn tại" (bảng Ngoại lệ của F-01-07, tình huống NOT_FOUND).
- Bản ghi của khách sạn khác → từ chối (403), không trả dữ liệu (R-01-07-16, HOTEL_MISMATCH — xem 9.17).

---

### 5.4 Create
**`POST /api/main/PaymentMethod/Create`** · Permission: Edit

**Input fields:**
| Field | Type | Required | Validation | Nguồn |
|---|---|---|---|---|
| Code | string | yes | bỏ khoảng trắng đầu / cuối rồi mới kiểm; ≤ 50; chỉ chữ không dấu, chữ số, `_`, `-`; duy nhất | R-01-07-1, BR-M01-001/047/048 |
| Name | string | yes | bỏ khoảng trắng đầu / cuối; ≤ **200** (tính sau khi bỏ khoảng trắng); duy nhất | R-01-07-2, BR-M01-003/047 |
| Status | bool | no | mặc định bật (Sử dụng) | R-01-07-7, BR-M01-009 |

**Business behavior:**
1. Bỏ khoảng trắng đầu / cuối của Mã và Tên, rồi kiểm bắt buộc, độ dài, tập ký tự của Mã (kiểm ở máy chủ, kể cả gọi thẳng API).
2. Kiểm trùng Mã rồi trùng Tên với MỌI bản ghi CỦA KHÁCH SẠN đang mở, kể cả bản ghi Ngừng sử dụng, không phân biệt hoa thường; khách sạn khác được dùng cùng Mã / Tên.
3. Máy chủ gán `HotelId` = khách sạn đang mở (người dùng không nhập, R-01-07-16); điền ngày tạo / người tạo (người đang đăng nhập) (R-01-07-14).
4. Ghi bản ghi; ghi nhật ký thao tác cùng giao dịch (R-01-07-15, A-67).
5. Hộp thoại đóng và danh sách nạp lại (UI-01-07-3).

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Mã / Tên rỗng → "Mã không được để trống" / "Tên không được để trống" dưới đúng ô (REQUIRED).
- Vượt độ dài → "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" (LENGTH).
- Mã sai tập ký tự → "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối" (CODE_CHARSET).
- Mã trùng → "Mã hình thức thanh toán 'X' đã tồn tại" (`Field` = "Code"); Tên trùng → "Tên hình thức thanh toán 'X' đã tồn tại" (`Field` = "Name") (DUPLICATE; dưới đúng ô, không ghi — R-01-07-5; câu do `DuplicateValidator` của khung sinh: nhãn lấy từ `module.yaml → validation.uniqueFields[].label`, `X` = giá trị người dùng nhập, kèm `Field` = "Code" / "Name" để giao diện đặt lỗi dưới đúng ô; thay cho câu rút gọn "Mã đã tồn tại" / "Tên đã tồn tại" của F-01-07, quy tắc nghiệp vụ không đổi).

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng) · [9.3](#93-mã-hoặc-tên-rỗng--vượt-độ-dài--sai-tập-ký-tự)

---

### 5.5 Edit
**`PUT /api/main/PaymentMethod/Edit`** · Permission: Edit

**Input fields:** như Create + `Id` (bắt buộc). KHÔNG có trường xác nhận phụ (khác `MeasureUnit`: F-01-07 không có luật xác nhận đổi tên).

**Business behavior:**
1. Nạp bản ghi theo Id; không còn ⇒ báo không tồn tại; của khách sạn khác ⇒ từ chối (403), không ghi.
2. Bỏ khoảng trắng đầu / cuối, kiểm như Create; kiểm trùng TRONG khách sạn, LOẠI TRỪ chính bản ghi đang sửa (R-01-07-5). Không trường nghiệp vụ nào bị khoá sau khi tạo, kể cả Mã (R-01-07-6, BR-M01-008); `HotelId` bất biến (R-01-07-16).
3. Đổi `Code` hoặc `Name` KHÔNG kèm cảnh báo (bản ghi khác tham chiếu theo `Id`; nguồn không đặt luật xác nhận đổi tên — prep-prompt) `[AI-PROPOSED]`.
4. Ghi người sửa / ngày sửa (R-01-07-14); ghi nhật ký MỘT dòng cho mỗi trường đổi (A-67).
5. Việc cảnh báo khi `Status` đổi true → false (M4, R-01-07-8) là bước ĐẶT TRƯỚC khi gọi Lưu, ở giao diện; máy chủ Edit KHÔNG đòi cờ xác nhận cho việc này `[AI-PROPOSED; NEEDS CONFIRMATION: có ép xác nhận ở máy chủ không — mặc định KHÔNG, như #1 / #2 / #3]`.
6. Đóng hộp thoại, nạp lại danh sách.

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Bản ghi không còn → "Dữ liệu không tồn tại" (NOT_FOUND).
- Trùng / sai định dạng → như Create.

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng) · [9.4](#94-đổi-mã-khi-bản-ghi-khác-đang-tham-chiếu) · [9.5](#95-ngừng-sử-dụng-khi-còn-tham-chiếu-một-dòng) · [9.7](#97-sửa-hoặc-xoá-bản-ghi-không-còn) · [9.10](#910-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá)

---

### 5.6 Delete
**`DELETE /api/main/PaymentMethod/Delete/{id}`** · Permission: Delete

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Nạp bản ghi; không còn ⇒ báo không tồn tại; của khách sạn khác ⇒ từ chối (403), không xoá.
2. Đếm bản ghi `Reservation` của khách sạn đang mở đang tham chiếu `PaymentId` (DC-12, R-01-07-9, R-01-07-11).
3. Tổng > 0 ⇒ CHẶN, giữ bản ghi; người dùng chỉ còn cách Ngừng sử dụng (R-01-07-9, R-01-07-11).
4. Tổng = 0 ⇒ xoá THẬT một dòng (không xoá mềm), ghi nhật ký cùng giao dịch (R-01-07-15).
5. Mã / Tên của bản ghi đã xoá thật được dùng lại (R-01-07-4).

**Outcomes:**
- Xoá được → trả bản ghi vừa xoá; đóng hộp thoại, nạp lại danh sách.
- Còn tham chiếu → "Không thể xoá vì đã có N bản ghi khác sử dụng" (IN_USE; N = số `Reservation`).
- Không còn → "Dữ liệu không tồn tại".

**Edge cases:** [9.6](#96-xoá-khi-còn-tham-chiếu) · [9.7](#97-sửa-hoặc-xoá-bản-ghi-không-còn) · [9.10](#910-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá)

---

### 5.7 CountReferences ⭐
**`GET /api/main/PaymentMethod/CountReferences/{id}`** · Permission: Index `[AI-PROPOSED]` — xem QUESTION Q2

**Why exist:** F-01-07 buộc giao diện biết số tham chiếu TRƯỚC khi hiện hộp xác nhận: (a) Xoá — đếm trước, có tham chiếu thì chặn và KHÔNG hiện xác nhận xoá (luồng Xoá bước 1–3); (b) đổi Trạng thái bật → tắt rồi Lưu — đếm > 0 thì hiện cảnh báo M4 kèm số theo từng bảng (R-01-07-8, BR-M01-039). Máy chủ Delete vẫn tự đếm lại (không tin giao diện).

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Nạp hình thức theo Id: của khách sạn khác ⇒ từ chối (403); không còn ⇒ danh sách rỗng. Đếm `Reservation` của khách sạn đang mở có `PaymentId` = id (R-01-07-8, R-01-07-9, A-97).
2. Trả danh sách (tên bảng, số lượng) — một phần tử cho mỗi bảng có số đếm > 0 (hiện chỉ `Reservation`); danh sách rỗng = không bị cản; tổng N = cộng các số đếm `[AI-PROPOSED — cùng hình dạng với #1 / #2 / #3]`.
3. Thêm bảng tham chiếu khác về sau không đổi giao diện (QP-5).

**Outcomes:** trả danh sách tham chiếu theo từng bảng; tổng = 0 nghĩa là xoá / ngừng sử dụng không bị cản và không cảnh báo.

**Performance:** một lần nạp theo Id + một phép đếm có chỉ mục `IX_Reservation_PaymentId` (đã có trong DDL).
**Security:** chỉ đọc, không lộ dữ liệu đơn đặt phòng — chỉ số đếm. **Edge cases:** [9.5](#95-ngừng-sử-dụng-khi-còn-tham-chiếu-một-dòng) · [9.6](#96-xoá-khi-còn-tham-chiếu) · [9.11](#911-đếm-tham-chiếu-khi-bảng-reservation-chưa-có-trong-csdl)

---

### 5.8 CountReferencesBatch ⭐
**`POST /api/main/PaymentMethod/CountReferencesBatch`** · Permission: Index `[AI-PROPOSED]` — xem QUESTION Q2

**Why exist:** M6 (R-01-07-23) cần MỘT hộp xác nhận chung nêu TỔNG số bản ghi đang tham chiếu và số của TỪNG dòng đã chọn; hàm `CountReferences/{id}` đếm một dòng, gọi N lần (≤ 100 dòng một trang) là N cuộc gọi — nên khai một hàm đếm theo lô `[AI-PROPOSED — prep-prompt chỉ nêu hành vi, không nêu hàm; cùng cách #3]`.

**Input fields:** thân yêu cầu = danh sách Id đã chọn (kiểu `BatchActionRequest` của lõi, chỉ dùng `SelectedIds`); POST vì danh sách Id dài, giống `Export` chế độ dòng đã chọn.

**Business behavior:**
1. Chỉ xét các dòng đang `Status = true` trong số đã chọn (R-01-07-23: "đếm tham chiếu các dòng đang Sử dụng đã chọn"); dòng đã Ngừng sử dụng hoặc không còn bị bỏ qua. Có Id của khách sạn khác ⇒ từ chối cả yêu cầu (403 — R-01-07-16).
2. Một truy vấn gom `Reservation` của khách sạn đang mở theo `PaymentId` cho cả lô (không N truy vấn).
3. Trả danh sách (Id, Mã, Tên, số lượng) — một phần tử cho mỗi dòng có số đếm > 0; tổng N = cộng số đếm. Danh sách rỗng ⇒ giao diện KHÔNG hiện M6 mà gọi thẳng `BatchDeactivate`.

**Outcomes:** danh sách tham chiếu theo từng dòng; số Id vượt `maxBatchSize` (100) ⇒ bị từ chối như các hàm lô khác.
**Performance:** một COUNT … GROUP BY có chỉ mục `IX_Reservation_PaymentId`. **Security:** chỉ số đếm theo dòng, không lộ đơn đặt phòng.

---

### 5.9 BatchDelete ⭐
**`POST /api/main/PaymentMethod/BatchDelete`** · Permission: Delete

**Input fields:** `BatchActionRequest` của lõi — `SelectedIds` (Id đã chọn, chỉ trong trang hiện tại, ≤ 100), `ConfirmIrreversible` (đặt true sau ô "Tôi hiểu…" của hộp xác nhận lõi), `DryRun?`, `IdempotencyKey?`.

**Business behavior:**
1. Chưa có `ConfirmIrreversible = true` ⇒ bộ thực thi lô từ chối, không xoá gì (R-01-07-22: hộp xác nhận có ô "Tôi hiểu…").
2. Kiểm TỪNG dòng độc lập (R-01-07-21): không còn hoặc của khách sạn khác ⇒ NOT_FOUND (không đụng dòng đó); còn `Reservation` của khách sạn đang mở tham chiếu ⇒ IN_USE "Không thể xoá vì đã có N bản ghi khác sử dụng" (R-01-07-9, R-01-07-22) — kiểm bằng MỘT truy vấn gom cho cả lô (cùng luật với Delete đơn, đối xứng child-guard R57).
3. Dòng hợp lệ (không tham chiếu) được xoá THẬT; dòng bị chặn GIỮ NGUYÊN; các dòng khác vẫn xoá.
4. Trả bảng kết quả từng dòng (thành công / lỗi + lý do) cho hộp kết quả hàng loạt của lõi (R-01-07-21).

**Outcomes:** kết quả lô (tổng thành công, tổng lỗi, danh sách dòng lỗi + lý do).
**Nhật ký:** xem 9.16 (bộ thực thi lô ghi MỘT dòng tổng kết). **Edge cases:** [9.6](#96-xoá-khi-còn-tham-chiếu) · [9.10](#910-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá) · [9.16](#916-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.10 BatchActivate
**`POST /api/main/PaymentMethod/BatchActivate`** · Permission: Edit

**Input fields:** `BatchActionRequest` — `SelectedIds` (≤ 100).

**Business behavior:**
1. Đặt `Status = true` cho TỪNG dòng; không còn hoặc của khách sạn khác ⇒ NOT_FOUND (ghi lý do vào kết quả dòng đó, các dòng khác vẫn xử lý — R-01-07-21).
2. Dòng đã Sử dụng ⇒ coi là xong (không đổi, không ghi lại).
3. Điền `UpdatedDate` / `UpdatedUser` cho dòng đổi (R-01-07-14).
4. KHÔNG cần xác nhận (R-01-07-23). Trả bảng kết quả từng dòng.

**Outcomes:** kết quả lô như 5.9. **Edge cases:** [9.16](#916-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.11 BatchDeactivate ⭐
**`POST /api/main/PaymentMethod/BatchDeactivate`** · Permission: Edit

**Input fields:** `BatchActionRequest` — `SelectedIds` (≤ 100).

**Business behavior:**
1. Đặt `Status = false` cho TỪNG dòng; không còn hoặc của khách sạn khác ⇒ NOT_FOUND; dòng đã Ngừng sử dụng ⇒ coi là xong.
2. Bước CẢNH BÁO nằm ở giao diện (M6): giao diện gọi 5.8 trước; tổng đếm > 0 ⇒ hiện MỘT hộp xác nhận chung (tổng số bản ghi đang tham chiếu + số từng dòng, R-01-07-23, R-01-07-8); Xác nhận ⇒ gọi hàm này cho MỌI dòng đã chọn (kể cả dòng còn tham chiếu); Từ chối ⇒ KHÔNG gọi, không ghi gì. Tổng = 0 ⇒ gọi thẳng, không hộp.
3. Máy chủ KHÔNG ép cờ xác nhận ở đây `[AI-PROPOSED — cùng lựa chọn với Edit đơn, 5.5 bước 5; NEEDS CONFIRMATION: Q2]`.
4. Điền `UpdatedDate` / `UpdatedUser`. Trả bảng kết quả từng dòng.

**Outcomes:** kết quả lô như 5.9. **Edge cases:** [9.5](#95-ngừng-sử-dụng-khi-còn-tham-chiếu-một-dòng) · [9.15](#915-ngừng-sử-dụng-hàng-loạt-khi-còn-tham-chiếu) · [9.16](#916-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.12 Export ⭐
**`POST /api/main/PaymentMethod/Export`** · Permission: Export (quyền RIÊNG, không dùng `Index` — R-01-07-19)

**Input fields:** `ExportRequest<PaymentSearchPagedCommand>` của lõi — HAI chế độ trong một endpoint: (a) bộ lọc / tìm kiếm / thứ tự đang áp (nút `Xuất Excel` ở đầu trang); (b) `SelectedIds` (mục `Xuất đã chọn` của menu hàng loạt, R-01-07-21).

**Business behavior:**
1. Chế độ (a): xuất TOÀN BỘ bản ghi của khách sạn đang mở khớp bộ lọc và tìm kiếm đang áp (KHÔNG chỉ trang đang xem), theo thứ tự đang sắp (R-01-07-19). Chế độ (b): xuất đúng các Id đã chọn; có Id của khách sạn khác ⇒ từ chối (403), không sinh tệp.
2. Cột: Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa (đúng danh sách của R-01-07-19; KHÔNG có STT, KHÔNG có "Người tạo") `[AI-PROPOSED: không thêm cột ngoài danh sách nguồn]`. Trạng thái xuất chữ "Sử dụng" / "Ngừng sử dụng" `[AI-PROPOSED]`.
3. Tên tệp tải về do lõi nối `_yyyyMMddHHmmss`. Cấu hình cột ở `model.yaml → root.backend.export`; thư mục cấu hình `Export/PaymentMethod/` theo TÊN CONTROLLER (xem §10).

**Outcomes:** tệp Excel; không có bản ghi nào khớp ⇒ tệp chỉ có đầu cột. **Edge cases:** [9.13](#913-xuất-excel-theo-bộ-lọc-và-theo-dòng-đã-chọn)

---

### 5.13 ImportTemplate
**`GET /api/main/PaymentMethod/ImportTemplate`** · Permission: Edit (R-01-07-20)

**Business behavior:** trả tệp mẫu Excel ba cột **Mã · Tên · Trạng thái** (sinh từ khai báo nhập của module, khung lõi `CatalogImportBase`), kèm ghi chú luật nhập (Mã ≤ 50 chỉ chữ không dấu / số / `_` / `-`; Tên ≤ 200; Trạng thái để trống = Sử dụng) và một dòng ví dụ.

---

### 5.14 Import ⭐
**`POST /api/main/PaymentMethod/Import`** (tệp `.xlsx` + tham số `dryRun`) · Permission: Edit (R-01-07-20)

**Input fields:** tệp Excel theo mẫu 5.13; `dryRun` (true = chỉ kiểm, không ghi).

**Business behavior:**
1. Hộp thoại nhập của lõi: tải mẫu · chọn tệp · MÔ PHỎNG (`dryRun = true`) kiểm TOÀN BỘ tệp, báo lỗi theo số dòng · người dùng xác nhận thì mới ghi (`dryRun = false`) (R-01-07-20, M5).
2. Mỗi dòng áp ĐÚNG R-01-07-1 đến R-01-07-5: bỏ khoảng trắng đầu / cuối, bắt buộc, độ dài, tập ký tự của Mã, KHÔNG trùng `Code` / `Name` với bản ghi của khách sạn đang mở trong CSDL (kể cả bản ghi Ngừng sử dụng) VÀ KHÔNG trùng giữa các dòng trong tệp (không phân biệt hoa thường). Lượt mô phỏng phải báo trùng như lượt nhập thật (RD-76 / R85).
3. `Status` để trống = true (R-01-07-20) `[giá trị chữ khác 1/0 — NEEDS CONFIRMATION: Q3]`.
4. CHỈ THÊM mới vào khách sạn đang mở (tệp không có cột khách sạn, R-01-07-20) — không cập nhật bản ghi có sẵn; mỗi dòng ghi qua `Create` (cùng guard với hộp Thêm): điền `CreatedDate` / `CreatedUser`, ghi nhật ký như thêm tay (R-01-07-15).
5. Lỗi cấp tệp: tệp rỗng / sai mẫu / vượt trần số dòng (2.000, mặc định của khung) ⇒ "Tệp không đúng mẫu hoặc không có dữ liệu", không ghi (IMPORT_FILE_INVALID).

**Outcomes:**
- Trả kết quả từng dòng (số dòng 1-based của Excel, đúng / sai + lý do — mã lỗi của dòng: REQUIRED / LENGTH / CODE_CHARSET / DUPLICATE) + tổng thành công / thất bại (IMPORT_ROW_INVALID).
- Lượt mô phỏng không ghi dòng nào. Lượt nhập thật: khung lõi ghi từng dòng hợp lệ, bỏ qua dòng lỗi và báo số dòng — F-01-07 nói "chưa xác nhận thì không ghi dòng nào" nhưng không nói tệp còn dòng lỗi lúc xác nhận có bị chặn cả tệp không `[AI-PROPOSED; NEEDS CONFIRMATION: Q3]`.

**Edge cases:** [9.14](#914-nhập-excel)

## 6. Validation rules

| Field | Rules | Source |
|---|---|---|
| Code | bắt buộc · bỏ khoảng trắng đầu / cuối trước khi kiểm và lưu · ≤ 50 · chỉ chữ không dấu (a–z, A–Z), chữ số, `_`, `-`, không khoảng trắng giữa · duy nhất trong MỘT khách sạn, không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng · SỬA ĐƯỢC sau khi tạo | R-01-07-1, R-01-07-3, R-01-07-6; BR-M01-001/002/005/008/047/048; DDL `CK_Payment_Code`, `UX_Payment_HotelId_Code` |
| Name | bắt buộc · bỏ khoảng trắng đầu / cuối · ≤ **200** (đếm sau khi bỏ khoảng trắng) · duy nhất như Code | R-01-07-2, R-01-07-4; BR-M01-003/004/005/047; DDL `CK_Payment_Name`, `UX_Payment_HotelId_Name` |
| Status | bit · mặc định true (Sử dụng) · phân loại bật / tắt, KHÔNG vòng đời | R-01-07-7, BR-M01-009; A-60; DDL `DF_Payment_Status` |
| CreatedDate / CreatedUser | máy chủ điền khi tạo (kể cả khi nhập Excel); `CreatedUser = 0` chỉ cho dữ liệu nạp bởi hệ thống | R-01-07-14, R-01-07-20, A-59 |
| UpdatedDate / UpdatedUser | để trống tới lần sửa đầu; máy chủ điền mỗi lần sửa (kể cả bật / tắt hàng loạt) | R-01-07-14, R-01-07-23 |
| HotelId | máy chủ gán từ vai trò đang dùng khi tạo; không có trong lệnh / tệp nhập; bất biến; không khoá ngoại | R-01-07-16, A-83, A-84, A-97, A-60 |

Câu báo lỗi: theo bảng "Ngoại lệ & mã lỗi" của F-01-07 (rỗng, vượt độ dài, sai tập ký tự, trùng, không còn, còn tham chiếu, dòng nhập sai, tệp nhập sai, hàng loạt) — câu cụ thể ở 5.4 / 5.6 / 5.9 / 5.14. Riêng câu trùng Mã / Tên là câu của `DuplicateValidator` (xem 5.4 và 9.1), không phải câu rút gọn trong bảng của F-01-07. Tên mã (REQUIRED, LENGTH, CODE_CHARSET, DUPLICATE, NOT_FOUND, IN_USE, IMPORT_ROW_INVALID, IMPORT_FILE_INVALID) là tên GỢI Ý `[AI đề xuất]` của F-01-07 — "mã lỗi kỹ thuật chốt ở GĐ 6"; PRD này dùng làm nhãn truy vết, KHÔNG đặt chuỗi mã vào hợp đồng (xem §10).

## 7. Permission matrix

Tên quyền = `Controller/Action` ở SSO (A-09, R67); mã `M01-F07-VIEW/-ADD/-EDIT/-DELETE` của SRS chỉ là cột truy vết (xuất / nhập / hàng loạt chưa có mã SRS).

| Endpoint | Permission |
|---|---|
| SearchPaged · Count · GetById · CountReferences · CountReferencesBatch | `[AuthorizePermission("Index")]` |
| Create · Edit · ImportTemplate · Import · BatchActivate · BatchDeactivate | `[AuthorizePermission("Edit")]` |
| Delete · BatchDelete | `[AuthorizePermission("Delete")]` |
| Export (cả dòng đã chọn) | `[AuthorizePermission("Export")]` |

Quyền cần seed ở SSO (`permission_registry: sso`, `@AppCode = hms`; dev tự chạy): `PaymentMethod/Index`, `PaymentMethod/Edit`, `PaymentMethod/Delete`, `PaymentMethod/Export` — theo `06-PaymentMethod.md` "Quyền cần seed"; tên quyền theo CONTROLLER `PaymentMethod` (không phải entity `Payment`). `Detail` (bộ mặc định của prompt) ĐÃ BỎ khỏi script SSO — KHÔNG endpoint nào dùng (màn xem riêng không có — danh mục, D11) (A-140 C1 / A-145).

**Phạm vi dữ liệu (A-97, R-01-07-16):** mọi quyền trên chỉ tác động tới bản ghi của khách sạn của vai trò đang dùng; vi phạm khách sạn ⇒ 403, đơn vị chưa gán khách sạn ⇒ máy chủ chặn.

## 8. State machine

_(không có)_ — `Status` là bit phân loại Sử dụng / Ngừng sử dụng, không có chuyển trạng thái ràng buộc (A-60). Đổi bật → tắt chỉ kèm bước cảnh báo tham chiếu (9.5, 9.15); đổi tắt → bật không điều kiện. Bộ đặt sẵn `Activate / Deactivate` của khung đòi cờ trạng thái là enum byte 2 giá trị `E{Entity}Status` nên không dùng nguyên cho cờ bit này (xem §10).

## 9. Edge cases

### 9.1 Mã hoặc Tên trùng
- **Trigger:** thêm / sửa / nhập Excel với Mã (hoặc Tên) đã có TRONG khách sạn đang mở — kể cả khác hoa thường ("a1" ↔ "A1"), kể cả bản ghi đã Ngừng sử dụng.
- **Detection:** App-layer pre-check trùng Mã, trùng Tên (loại trừ chính bản ghi khi sửa) + DB UNIQUE `UX_Payment_HotelId_Code`, `UX_Payment_HotelId_Name` bắt race condition.
- **Handling:** Reject với message "Mã hình thức thanh toán 'X' đã tồn tại" / "Tên hình thức thanh toán 'X' đã tồn tại" (`Field` = "Code" / "Name") dưới đúng ô; không ghi (R-01-07-5); câu do `DuplicateValidator` của khung sinh: nhãn lấy từ `module.yaml → validation.uniqueFields[].label`, `X` = giá trị người dùng nhập, kèm `Field` = "Code" / "Name" để giao diện đặt lỗi dưới đúng ô.
- **Tranh chấp (A-145):** hai lượt Thêm / Sửa cùng Mã (hoặc Tên) đều qua bước kiểm trước ⇒ chỉ mục duy nhất chặn lượt sau; máy chủ đọc TÊN chỉ mục (`UX_Payment_HotelId_Code` / `_Name`) và trả đúng câu của bước kiểm trước («Mã hình thức thanh toán 'X' đã tồn tại» / «Tên hình thức thanh toán 'X' đã tồn tại») kèm `field` `Code` / `Name` ⇒ lỗi dưới đúng ô; không nhận ra chỉ mục ⇒ câu chung «Mã hoặc Tên … đã tồn tại» không kèm `field`. Không ghi gì (giao dịch huỷ).
- **Confidence:** ✅ Cert
- **Why/Alternative considered:** Trong cùng khách sạn, Mã / Tên của bản ghi chỉ ngừng sử dụng KHÔNG được dùng lại; của bản ghi đã xoá thật thì được (R-01-07-4); khách sạn khác dùng cùng Mã / Tên là hợp lệ (R-01-07-3).

### 9.2 Dùng lại Mã / Tên sau khi xoá
- **Trigger:** tạo hình thức mới trùng Mã / Tên với hình thức đã xoá thật của cùng khách sạn.
- **Detection:** chỉ mục duy nhất chỉ xét các dòng còn tồn tại.
- **Handling:** cho phép (R-01-07-4).
- **Confidence:** ✅ Cert

### 9.3 Mã hoặc Tên rỗng / vượt độ dài / sai tập ký tự
- **Trigger:** chuỗi rỗng hoặc toàn khoảng trắng; Mã > 50 hoặc Tên > 200 ký tự (sau khi bỏ khoảng trắng); Mã có khoảng trắng giữa, dấu tiếng Việt hoặc ký tự khác `_` `-`; gọi thẳng API bỏ qua giao diện.
- **Detection:** Validator-layer ở máy chủ + DB CHECK `CK_Payment_Code` / `CK_Payment_Name` làm lưới an toàn.
- **Handling:** Reject với message dưới đúng ô: "Mã không được để trống" / "Tên không được để trống" · "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" · "Mã chỉ gồm chữ không dấu, chữ số, gạch dưới và gạch nối".
- **Confidence:** ✅ Cert

### 9.4 Đổi Mã khi bản ghi khác đang tham chiếu
- **Trigger:** sửa Mã của hình thức đã gán cho đơn đặt phòng.
- **Detection:** không phát hiện — `Reservation` lưu `PaymentId`, không lưu Mã.
- **Handling:** cho phép, KHÔNG cảnh báo; liên kết không vỡ (R-01-07-6, BR-M01-008). Đổi Tên cũng không cảnh báo — nguồn KHÔNG đặt luật xác nhận đổi tên cho module này (prep-prompt). Đổi hình thức của đơn không đổi giao dịch hay công nợ (R-01-07-10).
- **Confidence:** ✅ Cert

### 9.5 Ngừng sử dụng khi còn tham chiếu (một dòng)
- **Trigger:** sửa, công tắc Trạng thái đổi từ bật sang tắt, bấm Lưu.
- **Detection:** giao diện gọi đếm tham chiếu (5.7); tổng > 0.
- **Handling:** hiện cảnh báo M4 "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng (Đơn đặt phòng); Xác nhận ⇒ ghi; Từ chối ⇒ không ghi, giữ hộp thoại sửa (R-01-07-8, BR-M01-039). Tổng = 0 ⇒ ghi thẳng, không cảnh báo.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (máy chủ KHÔNG ép cờ xác nhận ngừng sử dụng — chỉ giao diện chặn; xem 5.5 bước 5)
- **Why/Alternative considered:** ép cờ xác nhận ở máy chủ (an toàn hơn khi gọi thẳng API) cần thêm trường lệnh — nguồn không yêu cầu `[NEEDS CONFIRMATION: Q2 — mặc định KHÔNG]`.

### 9.6 Xoá khi còn tham chiếu
- **Trigger:** bấm Xoá trong hộp sửa, hoặc `Xoá hàng loạt`, còn `Reservation` của khách sạn trỏ tới hình thức.
- **Detection:** đếm tham chiếu trước khi hiện xác nhận (giao diện, một dòng) và đếm lại ở máy chủ khi xoá (một dòng và từng dòng của lô).
- **Handling:** Reject với message "Không thể xoá vì đã có N bản ghi khác sử dụng"; giữ bản ghi; người dùng có thể tắt công tắc Trạng thái thay vì xoá (R-01-07-9, R-01-07-11, BR-M01-011/012/030). Xoá hàng loạt: dòng bị chặn giữ nguyên + báo IN_USE ở bảng kết quả, các dòng khác vẫn xoá (R-01-07-22).
- **Confidence:** ✅ Cert

### 9.7 Sửa hoặc xoá bản ghi không còn
- **Trigger:** hai quản trị viên thao tác cùng bản ghi; bản ghi đã bị xoá; dòng đã chọn ở trang bị xoá trước khi bấm hàng loạt.
- **Detection:** nạp theo Id không thấy.
- **Handling:** Reject với message "Dữ liệu không tồn tại"; ở thao tác hàng loạt ghi NOT_FOUND vào kết quả dòng đó, các dòng khác vẫn xử lý (R-01-07-21).
- **Xoá đơn gặp ghi chen (review A-140 nhóm 2, điều phối chốt):** bản ghi bị SỬA chen giữa lúc nạp và lúc xoá ⇒ KHÔNG xoá, ERR-STATE "Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại"; bị XOÁ chen ⇒ "Dữ liệu không tồn tại"; nạn nhân bế tắc 1205 ⇒ "Dữ liệu vừa được người khác đổi cùng lúc — chưa ghi gì. Hãy tải lại rồi thử lại." (lô: dòng CONCURRENT_WRITE / ERR-STATE; bật / tắt hàng loạt gặp ghi chen ⇒ dòng ERR-STATE, mốc UpdatedDate luôn tăng).
- **Biến thể «bản ghi CÒN nhưng đã bị người khác ghi» (A-140 C2):** lệnh Sửa mang `ExpectedUpdatedDate` = `UpdatedDate ?? CreatedDate` lúc mở hộp (bắt buộc); lệch theo tick (người khác Sửa / bật-tắt hàng loạt) ⇒ từ chối "Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại" (`Field = ExpectedUpdatedDate`, ERR-STATE), không ghi, không nhật ký; giao diện nạp lại bản ghi. Ghi chen giữa lúc nạp và lúc lưu: `UpdatedDate` là concurrency token ⇒ cùng ERR-STATE (hàng đã xoá ⇒ "Dữ liệu không tồn tại") (R-01-07-14).
- **Confidence:** ✅ Cert

### 9.8 Khách sạn mới — được nạp sẵn hình thức thanh toán chuẩn (A-107)
- **Trigger:** khách sạn mới được tạo (sự kiện EV-18 của module Hotel).
- **Detection:** bên nhận EV-18 `HotelDefaultsHotelCreatedHandler` (đồng bộ, CÙNG giao dịch tạo khách sạn, sau bản ghi con).
- **Handling:** nạp 8 hình thức thanh toán của `HotelStandardCatalog.PaymentMethods` cho khách sạn VỪA tạo (TIEN_MAT «Tiền mặt», CHUYEN_KHOAN, THE, QR, VI_DIEN_TU, CONG_NO, VOUCHER, OTA_THU_HO; Trạng thái Sử dụng) bằng đường ghi hẹp `AddForNewHotelAsync` (H1b — chỉ INSERT, chỉ khách sạn vừa INSERT trong chính giao dịch); KHÔNG nhật ký riêng (nhật ký tạo khách sạn là MỘT dòng); đụng chỉ mục duy nhất ⇒ rollback cả việc tạo khách sạn (`HOTEL_DEFAULTS_CONFLICT`). Sau khi nạp, dòng chuẩn là bản ghi THƯỜNG: sửa / ngừng / xoá như mọi hình thức thanh toán. Script CÀI ĐẶT vẫn KHÔNG nạp dữ liệu khởi tạo và KHÔNG ghi `SeedLedger` (R-01-07-13, R-01-07-18; A-97); module KHÔNG có endpoint seed. Danh sách trống chỉ còn khi quản trị viên tự xoá hết (màn rỗng + nút Thêm).
- **Confidence:** ✅ Cert (A-107 thay «LÀM SAU» của A-97; mã: `HotelDefaultsHotelCreatedHandler.cs:145-151` + `HotelStandardCatalog.cs`) — đổi 2026-12-03 A-145.

### 9.9 Hình thức Ngừng sử dụng trong module khác
- **Trigger:** ô chọn hình thức thanh toán khi TẠO MỚI đơn ở MOD-06.
- **Detection:** bản ghi `Status = false`.
- **Handling:** bị ẩn khỏi ô chọn khi tạo mới; vẫn hiển thị đúng ở dữ liệu lịch sử và báo cáo đã gắn nó (R-01-07-7, BR-M01-010). Ô chọn của module khác nạp qua API CÓ PHẠM VI khách sạn (§11, VW-10) — trả MỌI bản ghi của khách sạn kèm cờ `Status` để bên dùng tự lọc; bản ghi dùng danh mục PHẢI cùng `HotelId`, máy chủ kiểm trước khi lưu (R-01-07-12, R-01-07-17). Việc BẮT BUỘC chọn một hình thức khi tạo đơn là của MOD-06 (R-01-07-12, BR-M01-031) — module này chỉ cung cấp danh sách; `Reservation.PaymentId` cho phép NULL (dữ liệu nhập từ nguồn khác) nên hàng NULL không tính vào đếm.
- **Confidence:** ⚠️ Verify `[AI-PROPOSED]` — cách lọc phía module dùng (không phải module này).

### 9.10 Có tham chiếu mới giữa lúc đếm và lúc ghi / xoá
- **Trigger:** `Reservation` mới trỏ tới hình thức ngay sau lần đếm, trước khi Xoá / Xoá hàng loạt.
- **Detection:** máy chủ đếm lại ngay trước khi xoá, TRONG giao dịch xoá mức `Serializable` (khoá khoảng đọc giữ tới khi commit) — Xoá đơn: đếm + xoá cùng một giao dịch; Xoá hàng loạt: phép đếm gom cả lô chạy trong giao dịch của lô (`ValidateInTransaction` của bộ chạy lô, chỉ lô Atomic) (A-140 C3, lessons #26).
- **Handling:** nếu lúc đếm lại đã > 0 ⇒ chặn như 9.6 (lô: dòng đó IN_USE, các dòng khác vẫn xoá). `Reservation` mới không chen được giữa lúc đếm và lúc xoá (không cần khoá ngoại vật lý — A-60). Hai lượt tranh chấp có thể bế tắc ⇒ lượt thua LÙI CẢ LƯỢT (xoá đơn: lỗi chung; lô: cả lô rollback), không ghi dòng nào — người dùng thực hiện lại.
- **Confidence:** ✅ Cert (dev «chốt hết theo đề xuất» — A-140)

### 9.11 Đếm tham chiếu khi bảng Reservation chưa có trong CSDL
- **Trigger:** triển khai MOD-01 trước khi bảng `Reservation` (MOD-06) được tạo.
- **Detection:** bảng thiếu khi đếm.
- **Handling:** theo luật B2, model + repository của `Reservation` đã có (do #3 tạo, dùng nguyên; thiếu thì module này tạo, chỉ đọc); bảng vật lý do script cài đặt của MOD-06. Thứ tự cài đặt: tạo bảng `Reservation` trước khi bật Xoá / Ngừng sử dụng `[AI-PROPOSED]`.
- **Confidence:** ⚠️ Verify

### 9.12 Cỡ trang mặc định 50, tối đa 100
- **Trigger:** mở danh sách; người dùng đổi số dòng / trang.
- **Detection:** tham số PageSize ngoài 1…100.
- **Handling:** mặc định 50 dòng; vượt 100 ⇒ cắt về 100 (R-01-07-17, BR-M01-040, F-01-07 luồng Xem). Khai ở `model.yaml → root.listStandard.pageSize: { default: 50, max: 100 }` (R83 LS8): FE đọc `default`, BE đọc `default` + `max`. Chọn dòng để thao tác hàng loạt chỉ trong trang hiện tại ⇒ tối đa 100 dòng một lô (`batchActions.maxBatchSize: 100`).
- **Confidence:** ✅ Cert

### 9.13 Xuất Excel theo bộ lọc và theo dòng đã chọn
- **Trigger:** bấm `Xuất Excel` (đầu trang) hoặc `Xuất đã chọn` (menu hàng loạt).
- **Detection:** yêu cầu mang bộ lọc / tìm kiếm / sắp xếp đang áp, hoặc danh sách Id đã chọn.
- **Handling:** `Xuất Excel` xuất TOÀN BỘ khớp bộ lọc (không chỉ trang xem), theo thứ tự đang sắp; `Xuất đã chọn` xuất đúng các Id; cần quyền `Export` cho cả hai (R-01-07-19, R-01-07-21). Trần số dòng đọc là trần của lõi (50.000) — dữ liệu danh mục nhỏ nên không chạm. Không có cột tra cứu (`*Object`, tên phẳng) ⇒ chế độ dòng đã chọn không bị cột rỗng (R47.K không áp).
- **Confidence:** ✅ Cert

### 9.14 Nhập Excel
- **Trigger:** `Nhập Excel` → chọn tệp.
- **Detection:** lượt mô phỏng đọc toàn bộ tệp: tiêu đề cột, từng dòng.
- **Handling:** mỗi dòng áp R-01-07-1…5 và ghi vào khách sạn đang mở; trùng trong CSDL (chỉ bản ghi của khách sạn đang mở) VÀ giữa các dòng trong tệp (không phân biệt hoa thường; dòng sau trùng dòng trước ⇒ lỗi ở dòng sau) ⇒ DUPLICATE; ô Mã / Tên toàn khoảng trắng ⇒ REQUIRED; Mã sai tập ký tự ⇒ CODE_CHARSET; vượt độ dài ⇒ LENGTH; tệp rỗng / sai mẫu / thiếu cột ⇒ IMPORT_FILE_INVALID; chỉ THÊM — dòng có Mã trùng bản ghi sẵn có là LỖI chứ không cập nhật (R-01-07-20). Lượt mô phỏng không ghi gì (cả khi có dòng hợp lệ).
- **Confidence:** ✅ Cert (luật dòng) · ⚠️ Verify (tệp còn dòng lỗi khi xác nhận nhập; giá trị chữ của cột Trạng thái — Q3)

### 9.15 Ngừng sử dụng hàng loạt khi còn tham chiếu
- **Trigger:** chọn ≥ 1 dòng đang Sử dụng → `Đặt Ngừng sử dụng`.
- **Detection:** giao diện gọi 5.8; tổng đếm > 0.
- **Handling:** hiện MỘT hộp xác nhận chung M6 nêu tổng số bản ghi đang tham chiếu và số của từng dòng (R-01-07-23; UI-01-07-4); Xác nhận ⇒ áp cho MỌI dòng đã chọn; Từ chối ⇒ không ghi gì. Tổng = 0 ⇒ ghi thẳng. Phương án khác (xác nhận từng dòng, hoặc bỏ qua dòng còn tham chiếu) KHÔNG chọn — dev chốt MỘT hộp chung.
- **Confidence:** ✅ Cert (nghiệp vụ) · luồng giao diện theo recipe B24 của khung FE (đếm TRƯỚC, FAIL-CLOSED khi không đếm được)

### 9.16 Nhật ký của thao tác hàng loạt
- **Trigger:** `Xoá hàng loạt`, `Đặt Sử dụng`, `Đặt Ngừng sử dụng`.
- **Detection:** nguồn (R-01-07-21): "mỗi dòng đổi ghi nhật ký như thao tác đơn".
- **Handling:** bộ thực thi lô của khung ghi ĐÚNG MỘT dòng nhật ký tổng kết cho cả lô (số dòng, số thành công / lỗi), và cấm ghi nhật ký từng dòng trong bước xử lý dòng (R53.E) — nên nhật ký từng trường theo từng dòng (A-67) KHÔNG làm được trong khung hiện tại; phương án gần nhất = một dòng tổng kết của lô `[DEVIATION D2; NEEDS CONFIRMATION: Q1]`.
- **Confidence:** ⚠️ Verify

### 9.17 Bản ghi của khách sạn khác (A-97)
- **Trigger:** gọi thẳng API (đọc / sửa / xoá / đếm / xuất dòng đã chọn / thao tác hàng loạt) với Id thuộc khách sạn khác; hoặc đơn vị của vai trò chưa được gán khách sạn.
- **Detection:** repository có phạm vi khách sạn (H1) so `HotelId` của bản ghi với khách sạn của vai trò (A-83, A-84).
- **Handling:** hàm theo Id ⇒ từ chối 403 (HOTEL_MISMATCH [AI đề xuất tên mã]), không ghi; thao tác hàng loạt ⇒ dòng đó NOT_FOUND, các dòng khác vẫn xử lý; danh sách / đếm / xuất theo bộ lọc chỉ trả bản ghi của khách sạn; chưa gán khách sạn ⇒ chặn (fail-closed). Giao diện đổi khách sạn (đơn vị của vai trò) ⇒ bỏ dòng / lựa chọn / bộ lọc cũ, không gửi lệnh hàng loạt còn treo.
- **Confidence:** ✅ Cert (R-01-07-16, R-01-07-21)

## 10. Notes

- **Nguồn quy tắc:** `F-01-07-hinh-thuc-thanh-toan.md` R-01-07-1…23 (dẫn BR-M01-xxx ở cột nguồn từng dòng §6 / §9).
- **Tên module ≠ tên entity (D-02, cùng kiểu `MeasureUnit` / `Unit`):** tên module = thư mục spec = controller = `PaymentMethod` (route `api/main/PaymentMethod`, tên quyền `PaymentMethod/…`, tên màn `PaymentMethodList` / `PaymentMethodForm`, tên thư mục FE `features/main/payment-method`, thư mục cấu hình xuất `Export/PaymentMethod/`, khoá dịch vụ Nhập `"PaymentMethod"`); entity / bảng gốc = `Payment` (`module.yaml` khai `rootEntity: Payment`). Dịch vụ / DTO / lệnh theo ENTITY: `IPaymentService`, `PaymentDTO`, `MinPaymentDTO`, `CreatePaymentCommand`, `EditPaymentCommand`, `PaymentSearchPagedCommand`, `PaymentCountCommand`, `PaymentReferenceCountDTO`, `PaymentBatchReferenceCountDTO`, `PaymentImportService`; controller `PaymentMethodController`.
- **Code là khoá tự nhiên NHƯNG KHÔNG dùng shorthand `naturalKey: Code`:** vocabulary ép `^[a-z0-9-]+$` và `GetByCode`; luật thật khác (cho chữ HOA, `_`; không tra theo Code — R-01-07-1, R-01-07-6). Regex khai tay ở `model.yaml` (`pattern` + `patternMessage`) vì nguồn nêu rõ định dạng (BR-M01-048).
- **KHÔNG có luật xác nhận đổi tên** (khác `MeasureUnit`): không `ConfirmXxxRename`, không `commandOnly`; lệnh Create / Edit suy từ `model.yaml`.
- **Mã lỗi** (REQUIRED, LENGTH, … IN_USE, IMPORT_*): tên gợi ý của F-01-07; `APIResponse.ErrorCode` là enum đóng của lõi và module nghiệp vụ dùng `Status` + `Message` (`error-codes.yaml`). Hợp đồng ghi đúng CÂU báo; tên mã giữ làm nhãn truy vết.
- **Danh sách (list):** đầu trang: `Thêm mới` (chính), `Xuất Excel`, `Nhập Excel`, `Lịch sử` (nút lõi), trợ giúp; ô chọn dòng ĐẦU TIÊN (trước STT); chọn xong hiện menu `Hành động (N)` + `✕ Bỏ chọn`; hàng chip trạng thái; lưới ≤ 8 cột; tìm ở TIÊU ĐỀ CỘT, không ô tìm nhanh (UI-01-07-1); trạng thái hiện theo cột bool chuẩn của khung (xem §12; F-01-07 M1 viết "pill có viền"); rỗng chưa có dữ liệu: "Chưa có hình thức thanh toán" + nút "Thêm hình thức thanh toán"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại" (F-01-07 mục Giao diện M1).
- **`listStandard`:** KHÔNG khai `exclude` (CÓ xuất + nhập — R83 mặc định CÓ; dev chốt 2026-11-21 đảo UI-01-07-2) ⇒ không cần `reason`; `pageSize: { default: 50, max: 100 }` (R83 LS8; R-01-07-17).
- **Thao tác hàng loạt (R-01-07-21…23):** `BatchDelete` theo `ICrudServiceSplit` của lõi (quyền Delete, bắt `ConfirmIrreversible`, kiểm tham chiếu từng dòng bằng `Validate` một truy vấn gom); `BatchActivate` / `BatchDeactivate` (quyền Edit, như bản đơn) khai ở `model.yaml → root.batchActions.actions` kiểu tuỳ chỉnh (tầng 3) với đột biến `Status` kiểu bool — bộ đặt sẵn `Activate / Deactivate` đòi cờ trạng thái enum 2 giá trị `E{Entity}Status` (`batch-action-presets.yaml` `requiresFieldType`) mà `Payment.Status` là bit; tiền lệ `CityService` / `NationalityService` của lõi, không phải lỗi khung. M6 là hộp `confirm` bespoke (extraScreens, STUB, `trigger: bulk`) theo recipe B24 của `fe-patterns.md`: đếm TRƯỚC bằng `CountReferencesBatch` rồi `BatchDeactivate`.
- **Nhập Excel:** khung lõi `CatalogImportBase<CreatePaymentCommand>` — `Application/Import/PaymentImportService.cs` (mỗi lớp một tệp), đăng ký keyed theo TÊN CONTROLLER `"PaymentMethod"` (controller truyền `[FromKeyedServices("PaymentMethod")]`; KHÔNG theo entity `Payment` — sửa vòng hai theo mã lõi thật, thay cho cách đọc `{rootEntity}` của `generate-module.md` dòng 3797 / 3169 khi tên module ≠ entity) `[AI-PROPOSED]`; `GetImportSpec()` ba cột Mã · Tên · Trạng thái (`Trạng thái` mặc định `1`); `BuildImportSpec(dryRun)` gọi `WithDuplicateCheck` cho Code và Name (R85 / RD-76 — không dùng `RD-76-OPTOUT`).
- **Công bố cho module khác (VW-10):** lời gọi mang khách sạn và chỉ trả bản ghi của khách sạn đó, danh sách chọn sắp theo Name tăng dần theo bảng so sánh tiếng Việt (R-01-07-17, A-97). Entity theo khách sạn KHÔNG dùng `categoryData` (A-84 mục 4) ⇒ đường công bố cho FE là API có phạm vi của module DÙNG `[AI-PROPOSED]`, chưa làm vì chưa module nào dùng; giao diện DI `VW-10` giữa các module BE (A-08) KHÔNG nằm trong 4 tệp spec ⇒ `[NEEDS CONFIRMATION: VW-10 là interface DI riêng khi MOD-06 sinh]` (cùng điểm mở với #1 / #2 / #3).
- **Hàm đếm tham chiếu DC-12:** hiện biết đúng một tham chiếu `Reservation.PaymentId` (R-01-07-11); danh sách tham chiếu logic chưa chốt nơi giữ — QP-5 ở `MODULES.md` ⇒ tạm theo từng quy tắc `R-…` của chức năng `[NEEDS CONFIRMATION: QP-5]`.
- **Nhật ký:** một dòng `adm.Log` cho mỗi trường đổi, dạng "trường: cũ → mới" (A-67); thêm, sửa, xoá, nhập đều ghi cùng giao dịch (R-01-07-15); thao tác hàng loạt: xem 9.16.
- **Giờ hệ thống:** ngày kiểm toán lấy từ đồng hồ ứng dụng.
- **Quyền SSO & script SQL:** seed quyền (`PaymentMethod/Index · Edit · Delete · Export`) là việc chạy tay của dev (script khuôn `sso-register-functions.sql`, `@AppCode = hms`); không chạy trên CSDL thật khi chưa duyệt (`06-PaymentMethod.md`). CSDL đã có bảng `Payment` bản dùng chung cần script chuyển dữ liệu (thêm `HotelId`, chép cho mọi khách sạn đang có, trỏ lại `Reservation.PaymentId` theo `Code`, đổi chỉ mục) — việc chung của đợt A-97, chưa viết.
- **Mẫu Excel xuất:** thư mục cấu hình xuất theo TÊN CONTROLLER: `Export/PaymentMethod/export.json` do bộ sinh tạo (controller truyền `module: "PaymentMethod"` cho `ExportAsync`; `ExcelExportService.ResolveExportJsonPath` dò `Export/{module}/export.json`; `typeof(TEntity).Name` chỉ dùng khi `module = null`; tiền lệ `UsersController` module `"Users"` cho entity `ApplicationUser`); `export.xlsx` (mẫu có tiêu đề + độ rộng) là tệp dev cung cấp — thiếu thì lõi sinh trang tính trần (R47.G WARN, không chặn) [AI-PROPOSED — sửa vòng hai theo mã lõi thật; `generate-module.md` Section 10b dòng 3211 ghi `Export/{rootEntity}/` là chỗ lệch với mã].
- **Collation:** đề xuất `Vietnamese_100_CI_AS` (A-60 ◐) — CSDL thật phải không phân biệt hoa thường ⇒ `[NEEDS CONFIRMATION: dev xác nhận collation — A-60]`.

## 11. CategoryData

- **Enums:** _(không có)_ — `Status` là bit thật, không enum.
- **sqlCache:** _(không có)_ — `Payment` theo khách sạn nên KHÔNG gắn `[CategorySql]` / cache danh mục của lõi (A-84 mục 4, A-97; `module.yaml categoryData.sqlCache: []`). Ô chọn ở module khác (MOD-06) nạp qua API có phạm vi khách sạn (VW-10, §10); `MinPaymentDTO` (Id, Code, Name, Status `[AI-PROPOSED]`) giữ cho việc đó.

## 12. Screen inventory

**5 màn** (đã `[dev duyệt 2026-11-21]`; chi tiết ở mục Giao diện của F-01-07): 2 màn top-level + 3 hộp xác nhận bespoke (extraScreens, STUB) + hộp Nhập Excel là hộp của LÕI (không khai thành màn). Feature dựng ở `features/main/payment-method` (route BE `api/main/PaymentMethod`).

| Màn hình | Loại | Chức năng | API dùng | Quan hệ |
|---|---|---|---|---|
| `PaymentMethodList` (M1) | `list` | Danh sách của khách sạn đang mở (đổi khách sạn ⇒ tải lại, bỏ lựa chọn / bộ lọc cũ), phân trang 50 dòng (tối đa 100); ô chọn dòng đầu tiên (chỉ trang hiện tại); tìm ở tiêu đề cột (Mã, Tên, Trạng thái); hàng chip trạng thái (Tất cả · Sử dụng · Không sử dụng, kèm số đếm); sắp theo Id giảm dần; nút trang: `Thêm mới`, `Xuất Excel`, `Nhập Excel`, `Lịch sử`; nút dòng: `Sửa` (bấm đúp dòng cũng mở); menu `Hành động (N)` + `✕ Bỏ chọn`: Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (mục phá huỷ CUỐI) | SearchPaged, Count, Export, ImportTemplate, Import, BatchDelete, BatchActivate, BatchDeactivate | — |
| `PaymentMethodForm` (M2) | `form-dialog` · dual · `md` | Thêm / sửa. Mã* (chữ, ≤ 50) · Tên* (chữ, ≤ 200) · Trạng thái (công tắc, bật sẵn). Nút: `Lưu` (chính), `Đóng`, `Xoá` (chỉ khi sửa) | GetById, Create, Edit, Delete | — |
| `PaymentMethodDeleteConfirm` (M3) | `confirm` · `sm` | Xác nhận xoá — CHỈ hiện khi đếm tham chiếu = 0; còn tham chiếu thì hiện lỗi "Không thể xoá vì đã có N bản ghi khác sử dụng" thay cho hộp này | CountReferences, Delete | mở từ nút `Xoá` của M2 |
| `PaymentMethodDeactivateConfirm` (M4) | `confirm` · `md` | Cảnh báo ngừng sử dụng khi còn tham chiếu: "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng; nút `Xác nhận` / `Từ chối`; Từ chối giữ hộp sửa | CountReferences, Edit | mở khi `Lưu` ở M2 với Trạng thái bật → tắt |
| (M5) Nhập Excel | hộp nhập của LÕI (`GImportDialog`) | Tải tệp mẫu (Mã · Tên · Trạng thái) · chọn tệp · bảng kiểm lỗi theo số dòng · nút xác nhận nhập — KHÔNG tự thiết kế; mở bởi nút `Nhập Excel` của M1 | ImportTemplate, Import (khai ở `uses` của M1) | mở từ M1 |
| `PaymentMethodDeactivateBulkConfirm` (M6) | `confirm` · `md` | Xác nhận đặt Ngừng sử dụng hàng loạt: MỘT hộp chung nêu tổng số bản ghi đang tham chiếu + số của từng dòng; nút `Xác nhận` / `Từ chối`; Từ chối không ghi gì; chỉ hiện khi tổng > 0 | CountReferencesBatch, BatchDeactivate | mở từ menu hàng loạt của M1 |
| (hộp xoá hàng loạt + kết quả) | hộp của LÕI (`bulkDelete()` / `BulkResultDialog`) | Hộp xác nhận có ô "Tôi hiểu…" + bảng kết quả từng dòng — không tự thiết kế | BatchDelete | mở từ menu hàng loạt của M1 |

**Bố cục form (bằng lời):** ba hàng xếp dọc như hình phác M2 — Mã, Tên, Trạng thái (công tắc) — MỘT khối `kind: form` không tiêu đề nhóm. Form có 3 ô (< 5) nên luật chia nhóm C30 (SLS 3.4.0, từ 5 ô) KHÔNG áp dụng. `Lịch sử` ở M1 là nút lõi (popup nhật ký) — không khai.

**Cột lưới M1:** ô chọn dòng · STT · Mã (đậm, tìm) · Tên (tìm) · Trạng thái (tìm; chip) · Ngày tạo · Ngày sửa. F-01-07 M1 viết "pill có viền «Sử dụng» / «Ngừng sử dụng»"; `screens.yaml` dùng cột bool chuẩn của khung (`cell: status`, preset `active`: biểu tượng ✓ / ✗ — quy ước cờ bật / tắt) như #1 / #2 / #3 `[NEEDS CONFIRMATION: cột Trạng thái hiện icon hay pill chữ — điểm mở CHUNG của các module danh mục; đổi sang `cell: boolPill` + `onText` / `offText` nếu chọn pill, chữ nguyên văn không qua i18n]` (DEVIATION D3).

**Hàng chip trạng thái:** một cột chính = Trạng thái (bit sử dụng / không sử dụng) ⇒ chip CHỌN ĐƠN, kèm số đếm (5.2).

**Danh sách (R83):** Excel mặc định "có" ⇒ KHÔNG khai `exclude`; cỡ trang 50 / 100 ở `pageSize` (9.12).

## 📋 Dev verify checklist

- [x] Mục đích section đúng business intent? (dev đã chốt prep-prompt 2026-11-21)
- [x] Vocabulary shorthand đúng? (audit standard · permission standard + Export · volume small)
- [ ] **Nhật ký lô** (9.16): chấp nhận MỘT dòng tổng kết cho cả lô thay vì từng dòng như R-01-07-21 (DEVIATION D2)?
- [ ] **CountReferences / CountReferencesBatch** (5.7, 5.8): quyền `Index`? Máy chủ có ép xác nhận khi ngừng sử dụng (9.5, 9.15) — mặc định KHÔNG?
- [ ] **Nhập Excel** (5.14): giá trị chữ cột Trạng thái; tệp còn dòng lỗi khi xác nhận nhập có bị chặn cả tệp không?
- [ ] **Cột Trạng thái** hiện icon (như #1, #2, #3 — đang dùng) hay pill chữ «Sử dụng / Ngừng sử dụng» (đúng chữ F-01-07 M1)?
- [ ] Edge cases ⚠️ Verify: 9.5, 9.9, 9.10, 9.11, 9.14, 9.16
- [x] Phạm vi khách sạn (A-97, R-01-07-16 — 9.17); dữ liệu khởi tạo bỏ khỏi script cài đặt (9.8) — dev chốt 2026-11-26
- [ ] VW-10: API ô chọn có phạm vi do module dùng mở (`MinPaymentDTO` có Status; thứ tự Name tăng dần) — chờ MOD-06

Đã `status: reviewed` (dev chốt 2026-11-21) → chạy `/analyst Module:PaymentMethod`.
