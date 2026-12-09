---
module: ServiceType
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-22
generator: /spec-prep
status: reviewed
---

# PRD — ServiceType (Loại dịch vụ)

> Đầu vào: `prep-prompt.md` (dev chốt `/sql-interview` 2026-11-22, KHÔNG sửa) · chức năng `_architecture/features/F-02-09-loai-dich-vu.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M4; R-02-09-1…23) · DDL `_architecture/sql-table/ServiceType.sql` (+ `Service.sql` chỉ đọc) · `enums.md` (EServiceNature, EPaymentKind) · `_plan/prompts/13-ServiceType.md` · `MODULES.md` §9.13.
> `status: reviewed` vì dev đã nói "chốt hết" cho mọi điểm của prep-prompt; mọi điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`.
> Mẫu cùng loại để đối chiếu cấu trúc: `BookingStatus` (#3 — bộ list chuẩn đầy đủ), `Hotel` (#7 — bảng ngoài theo khách sạn). KHÁC mẫu: bảng THEO KHÁCH SẠN (`HotelId`, H1 lần đầu của PMS cho entity SỞ HỮU), hai enum, ô phụ thuộc (Bản chất ⇒ Loại thanh toán + Gắn phòng), ba thuộc tính KHOÁ khi đã có dịch vụ, `bool` bắt buộc chọn (không điền sẵn).

## 0. Executive Summary

- **Mục đích module:** danh mục loại dịch vụ và loại thanh toán của MỘT khách sạn ("Phòng", "Minibar", "Thanh toán tiền", "Đặt cọc", "Hoàn tiền"). Loại quyết định bản chất (`Nature`), việc dịch vụ thuộc loại có BẮT BUỘC gắn phòng (`RequireRoom`) và, với thanh toán, dấu của số tiền (`PaymentKind`) (F-02-09 "Mục tiêu").
- **Stakeholders:** Quản trị viên (cấu hình ban đầu) · module Dịch vụ F-02-10 (`Service.ServiceTypeId`, đếm tham chiếu) · module Giao dịch MOD-08 (đọc `Nature` / `PaymentKind` để ghi doanh thu và gán dấu số tiền — DC-09, R-02-09-11).
- **Giá trị:** cấu hình mới bằng DỮ LIỆU, không sửa mã (R-02-09-14); không bảng nhóm dịch vụ (nhóm = `Nature` + các loại tự cấu hình).
- **Độ phức tạp:** Medium — 1 entity, 12 cột (6 nghiệp vụ + `HotelId` + 4 kiểm toán + `Id`), không bảng con; nhưng là lần ĐẦU của PMS có (1) entity SỞ HỮU theo khách sạn (`IHotelScoped`), (2) ô phụ thuộc trong form, (3) ba thuộc tính KHOÁ theo số tham chiếu, (4) `bool` bắt buộc chọn không điền sẵn; cộng bộ list chuẩn đầy đủ (Xuất / Nhập Excel + hàng loạt).
- **Rủi ro chính:** (1) khung giao diện chưa biểu diễn trọn ô phụ thuộc / khoá theo số đếm / bool bắt buộc chọn (xem §10, GAP G1–G3); (2) danh sách tham chiếu logic DC-12 chưa chốt nơi giữ — QP-5 `[NEEDS CONFIRMATION: QP-5]`; (3) tên enum theo luật R5 khác `enums.md` (D1); (4) nhật ký của thao tác hàng loạt (9.16); (5) `Service` chưa `IHotelScoped` (nợ H1) nên đếm theo `ServiceTypeId`.
- **Ngoài phạm vi:** khung phải «Dịch vụ của loại đang chọn» (F-02-10 — module #15 CHƯA có) và tab 2 trong hộp khách sạn (phần 2 / khi #15 có — `backlog`); màn xem riêng (danh mục, D11); dữ liệu khởi tạo (R-02-09-23); API ô chọn loại dịch vụ cho module Dịch vụ (làm cùng #15).

## 1. Mục đích

Quản lý loại dịch vụ của khách sạn đang làm việc: thêm / sửa / xoá, nhập từ Excel, xuất ra Excel và thao tác nhiều dòng một lần. `Service.ServiceTypeId` tham chiếu danh mục này theo `Id`. Bản ghi THUỘC MỘT khách sạn (`HotelId`), khách sạn suy từ vai trò đang dùng (A-83) — client KHÔNG gửi `HotelId`; người dùng khách sạn A không đọc / sửa được bản ghi khách sạn B (A-10, test M15 số 4 của SRS).

> Lưu ý đặt tên: `Nature` = Revenue là dịch vụ khách dùng và ghi doanh thu; `Nature` = Payment là thanh toán (tiền mặt, thẻ, đặt cọc, hoàn tiền, công nợ đối tác). Không có máy trạng thái.

## 2. Schema attributes (vocabulary)

```yaml
audit: standard            # CreatedDate, CreatedUser, UpdatedDate, UpdatedUser (R-02-09-20, A-59)
naturalKey: (không dùng shorthand Code)   # luật mã khác vocabulary.naturalKey.Code (không tập ký tự; duy nhất THEO (HotelId, Code)) → xem §10
permission: standard+export  # Index / Edit / Delete + Export; Import dùng Edit (như #3); hàng loạt theo quyền hành động đơn
volume: small              # vài bản ghi MỖI khách sạn — NHƯNG theo khách sạn ⇒ KHÔNG categoryData.sqlCache (A-84 mục 3)
crud: standard             # + Count (hàng chip) + CountReferences / CountReferencesBatch + BatchDelete / BatchActivate / BatchDeactivate + Export + ImportTemplate / Import
```

**Auto-extras** (từ `vocabulary.crud.autoExtras`): `GetByCode` KHÔNG sinh — nơi khác tham chiếu theo Id, không tra theo Code `[AI-PROPOSED]`; `EditServiceTypeStatusCommand` KHÔNG sinh — `Status` là bit đi cùng form sửa (A-60); bật / tắt hàng loạt là `BatchActivate` / `BatchDeactivate`.

## 3. SQL DDL

**Bảng sở hữu:** `ServiceType` · Nguồn DDL: `{app_contracts}/_architecture/sql-table/ServiceType.sql` (bản chép dưới đây chỉ để đọc — nguồn sự thật là tệp bảng, rules.md A3).

```sql
-- ServiceType — Loại dịch vụ (MOD-02, F09). THEO KHÁCH SẠN (HotelId — A-10).
CREATE TABLE dbo.ServiceType (
    Id            int            IDENTITY(1,1) NOT NULL,
    HotelId       int            NOT NULL,   -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(200)  NOT NULL,
    Nature        tinyint        NOT NULL,   -- EServiceNature: 0 Revenue, 1 Payment
    RequireRoom   bit            NOT NULL,   -- điền sẵn false khi Nature = 1
    PaymentKind   tinyint        NULL,       -- EPaymentKind: 0 Payment, 1 Deposit, 2 Refund, 3 Receivable
    Status        bit            NOT NULL CONSTRAINT DF_ServiceType_Status DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (A-59)
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_ServiceType PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_ServiceType_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_ServiceType_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_ServiceType_Nature CHECK (Nature IN (0, 1)),
    CONSTRAINT CK_ServiceType_PaymentKind CHECK ((Nature = 1 AND PaymentKind IN (0, 1, 2, 3)) OR (Nature = 0 AND PaymentKind IS NULL))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_ServiceType_HotelId_Code ON dbo.ServiceType (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_ServiceType_HotelId_Name ON dbo.ServiceType (HotelId, Name);
```

> Chỉ mục duy nhất là chỉ mục THƯỜNG theo CẶP `(HotelId, cột)`, không lọc theo `Status`; so hoa thường theo collation CSDL (A-60) — nên "a1" trùng "A1" TRONG CÙNG khách sạn và bản ghi Ngừng sử dụng vẫn giữ chỗ (R-02-09-4/5/6); hai khách sạn có thể dùng cùng mã.

### Bảng dùng chung (tự tạo nếu thiếu)

| Entity | Vai trò | Nguồn DDL | Tạo | Dùng để |
|---|---|---|---|---|
| `Service` | `(lookup, external)` — chỉ đọc, F-02-10 / module #15 sở hữu | `{app_contracts}/_architecture/sql-table/Service.sql` | KHÔNG — model (`Domain/Service.cs`) + repository (`IServiceRepository`) ĐÃ CÓ, entity-reuse-check 2026-11-22: ĐỦ ⇒ DÙNG NGUYÊN | CHỈ đếm `Service.ServiceTypeId` (DC-12: khoá ba thuộc tính, xoá, ngừng sử dụng) và `Service.Status` (chặn ngừng sử dụng). Cần thêm MỘT hàm đọc gom nhóm vào `IServiceRepository` cho thao tác hàng loạt `[AI-PROPOSED]`. KHÔNG controller / dịch vụ / DTO; KHÔNG dán DDL vào PRD; KHÔNG sửa DDL. |
| `ApplicationUser` | `(lookup, external)` Core | — | không (lõi) | cột kiểm toán `CreatedUser` / `UpdatedUser` — gắn tên qua dịch vụ ánh xạ người dùng của lõi. |

## 4. Entity tree

```
ServiceType (root, IAggregateRoot, IHotelScoped)   — no children (single-entity); module = controller = entity = ServiceType
└── (đọc) Service@Main                             — lookup, external, chỉ đếm Service.ServiceTypeId + Service.Status (không con, không cascade)
```

**Atomic API scopes:**
- Create → INSERT `ServiceType` (`HotelId` từ ngữ cảnh khách sạn) (+ nhật ký từng trường)
- Edit → UPDATE `ServiceType` (+ nhật ký MỘT dòng mỗi trường đổi); chặn đổi ba thuộc tính khoá khi đã có dịch vụ (9.5); `Status` true → false: xem 9.6 / 9.7
- Delete → REJECT khi còn `Service` tham chiếu (đếm ở dịch vụ, KHÔNG có FK / DB cascade), ngược lại DELETE thật một dòng; KHÔNG xoá mềm (R-02-09-19)
- BatchDelete → như Delete nhưng TỪNG dòng: dòng còn tham chiếu bị loại (IN_USE), các dòng khác vẫn xoá
- BatchActivate / BatchDeactivate → UPDATE `Status`, `UpdatedDate`, `UpdatedUser` từng dòng; Deactivate chặn riêng dòng còn dịch vụ đang Sử dụng
- Import → INSERT từng dòng hợp lệ của tệp (qua `Create`, cùng guard + cùng lớp phạm vi khách sạn với hộp Thêm)

## 5. Functions / Endpoints

**Quick nav:** [SearchPaged](#51-searchpaged) · [Count](#52-count) · [GetById](#53-getbyid) · [Create](#54-create) · [Edit](#55-edit) · [Delete](#56-delete) · [CountReferences ⭐](#57-countreferences) · [CountReferencesBatch ⭐](#58-countreferencesbatch) · [BatchDelete ⭐](#59-batchdelete) · [BatchActivate](#510-batchactivate) · [BatchDeactivate ⭐](#511-batchdeactivate) · [Export ⭐](#512-export) · [ImportTemplate](#513-importtemplate) · [Import ⭐](#514-import)

> MỌI hàm dưới đây chỉ thấy / ghi bản ghi của khách sạn đang làm việc (R-02-09-1, A-83): danh sách và đếm chỉ LỌC; hàm theo `Id` mà bản ghi thuộc khách sạn khác bị từ chối (HOTEL_MISMATCH — không lộ dữ liệu); vai trò thuộc đơn vị chưa gán khách sạn nào ⇒ báo lỗi chưa gán khách sạn (9.19).

---

### 5.1 SearchPaged
**`GET /api/main/ServiceType/SearchPaged`** · Permission: Index

**Input fields:**
| Field | Type | Required | Default | Note |
|---|---|---|---|---|
| PageIndex | int | no | 1 | 1-based |
| PageSize | int | no | **50** (R-02-09-22) | tối đa **100** (`listStandard.pageSize`, spec-lint R83 LS8) — xem 9.12 |
| SortBy / SortType | string | no | `Code` / tăng dần | cho phép sắp theo: Code, Name, Nature, RequireRoom, PaymentKind, Status, CreatedDate, UpdatedDate |
| Code | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Mã) |
| Name | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Tên) |
| Nature | enum (nhiều giá trị) | no | — | ô chọn nhiều ở cột Bản chất: Doanh thu / Thanh toán |
| Status | bool | no | — | lọc Sử dụng / Ngừng sử dụng (ô ở cột Trạng thái + hàng chip, xem 5.2) |

**Business behavior — Filter:**
1. Chỉ bản ghi của khách sạn đang làm việc.
2. Tìm theo Mã / Tên (chứa chuỗi, không phân biệt hoa thường); lọc Bản chất (một hoặc nhiều giá trị); lọc Trạng thái (một giá trị; bỏ trống = Tất cả).
3. KHÔNG có ô tìm nhanh riêng (UI-02-09-5, luật L4); "tìm theo `Code` hoặc `Name`" của luồng Xem vẫn làm được bằng hai ô ở tiêu đề cột. Gắn phòng và Loại thanh toán chỉ hiển thị, không có ô lọc (R-02-09-22 chỉ nêu lọc Bản chất và Trạng thái).

**Business behavior — Sort:** mặc định `Code` tăng dần (R-02-09-22; SRS OQ-M02-022 mở, dùng mặc định của SRS); `SortBy` không hợp lệ ⇒ rơi về mặc định, không báo lỗi.

**Outcomes:** danh sách phân trang kèm tổng số dòng và thông tin trang; cột hiển thị: Mã · Tên · Bản chất · Gắn phòng · Loại thanh toán · Trạng thái (F-02-09 "Tác động bảng" — SELECT) + Ngày tạo / Ngày sửa (chỉ ở xuất Excel).

**Edge cases:** [9.12](#912-cỡ-trang-mặc-định-50-tối-đa-100) · [9.19](#919-đơn-vị-của-vai-trò-chưa-gán-khách-sạn)

---

### 5.2 Count
**`GET /api/main/ServiceType/Count`** · Permission: Index

**Why exist:** hàng chip trạng thái "Tất cả · Sử dụng · Ngừng sử dụng" kèm số đếm ở đầu danh sách (M1) — số bản ghi theo từng giá trị Trạng thái.

**Input fields:** cùng bộ lọc với SearchPaged, TRỪ cột Trạng thái (chính cột chip) và phân trang.

**Business behavior:** áp bộ lọc Mã / Tên / Bản chất đang có; đếm theo Sử dụng, Ngừng sử dụng trong khách sạn đang làm việc; "Tất cả" = tổng hai nhóm.

**Outcomes:** hai số đếm (Sử dụng, Ngừng sử dụng) + tổng.

---

### 5.3 GetById
**`GET /api/main/ServiceType/GetById/{id}`** · Permission: Index

**Input fields:** `id` (int, bắt buộc).

**Business behavior:** nạp lại bản ghi MỚI NHẤT theo Id trước khi mở hộp sửa (F-02-09 luồng Sửa bước 1). Số tham chiếu để khoá ba ô thuộc tính khoá lấy bằng 5.7 (giao diện gọi cùng lúc) — KHÔNG nằm trong bản ghi trả về `[AI-PROPOSED]` (xem §12).

**Outcomes:**
- Có bản ghi → trả đủ Mã, Tên, Bản chất, Gắn phòng, Loại thanh toán, Trạng thái, các cột kiểm toán.
- Không còn → "Dữ liệu không tồn tại" (NOT_FOUND). Thuộc khách sạn khác → từ chối, không lộ dữ liệu (HOTEL_MISMATCH).

---

### 5.4 Create
**`POST /api/main/ServiceType/Create`** · Permission: Edit

**Input fields:**
| Field | Type | Required | Validation | Nguồn |
|---|---|---|---|---|
| Code | string | yes | bỏ khoảng trắng đầu / cuối rồi mới kiểm; ≤ 50; duy nhất theo khách sạn; KHÔNG luật tập ký tự | R-02-09-2/4, BR-M02-005/151 |
| Name | string | yes | bỏ khoảng trắng đầu / cuối; ≤ 200 (đếm sau khi bỏ khoảng trắng); duy nhất theo khách sạn | R-02-09-3/5, BR-M02-006/151 |
| Nature | enum | yes | chỉ 0 (Doanh thu) hoặc 1 (Thanh toán); KHÔNG mặc định — chọn trước | R-02-09-8, BR-M02-056 |
| RequireRoom | bool | yes | BẮT BUỘC chọn Có / Không; KHÔNG điền sẵn ở máy chủ (kiểu cho phép «chưa chọn» để bắt thiếu) | R-02-09-9, BR-M02-056/154 |
| PaymentKind | enum | tuỳ | Nature = 1: BẮT BUỘC 0 / 1 / 2 / 3; Nature = 0: PHẢI trống | R-02-09-10, BR-M02-057, A-62 |
| Status | bool | no | mặc định bật (Sử dụng) | R-02-09-15, BR-M02-009 |

(`HotelId` KHÔNG có trong lệnh — máy chủ đặt từ khách sạn của vai trò.)

**Business behavior:**
1. Bỏ khoảng trắng đầu / cuối của Mã và Tên, rồi kiểm bắt buộc, độ dài, miền giá trị (kiểm ở máy chủ, kể cả gọi thẳng API).
2. Kiểm chéo trường: Bản chất Thanh toán mà thiếu / ngoài 0..3 Loại thanh toán, hoặc Bản chất Doanh thu mà có Loại thanh toán ⇒ từ chối (cùng điều kiện với CHECK của bảng).
3. Kiểm trùng Mã rồi trùng Tên với MỌI bản ghi của khách sạn, kể cả Ngừng sử dụng, không phân biệt hoa thường.
4. Đặt `HotelId` theo khách sạn của vai trò; điền ngày tạo / người tạo (người đang đăng nhập); người dùng không nhập (R-02-09-20).
5. Ghi bản ghi; ghi nhật ký thao tác cùng giao dịch (R-02-09-21, A-67).
6. Hộp thoại đóng và danh sách nạp lại (UI-02-09-6).

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Mã / Tên rỗng → "Mã không được để trống" / "Tên không được để trống" dưới đúng ô (REQUIRED); Bản chất hoặc Gắn phòng chưa chọn → "[Tên trường] không được để trống" (REQUIRED).
- Vượt độ dài → "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" (LENGTH).
- Mã trùng → "Mã đã tồn tại"; Tên trùng → "Tên đã tồn tại" (DUPLICATE; dưới đúng ô, không ghi — R-02-09-7).
- Loại thanh toán thiếu / thừa / ngoài 0..3 → "Loại thanh toán không hợp lệ" dưới ô Loại thanh toán (PAYMENT_KIND_INVALID).

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng-trong-khách-sạn) · [9.3](#93-mã-hoặc-tên-rỗng--vượt-độ-dài) · [9.4](#94-loại-thanh-toán-thiếu-thừa-hoặc-ngoài-miền)

---

### 5.5 Edit
**`PUT /api/main/ServiceType/Edit`** · Permission: Edit

**Input fields:** như Create + `Id` (bắt buộc). `Status` và `RequireRoom` bắt buộc có mặt (không mặc định ở lệnh sửa — client bỏ trường không được lặng lẽ bật lại / đổi).

**Business behavior:**
1. Nạp bản ghi theo Id; không còn ⇒ báo không tồn tại; thuộc khách sạn khác ⇒ từ chối.
2. Bỏ khoảng trắng, kiểm như Create; kiểm trùng LOẠI TRỪ chính bản ghi đang sửa (R-02-09-7). `Code` / `Name` sửa được; `HotelId` bất biến (R-02-09-1).
3. **Ba thuộc tính khoá:** nếu `Nature`, `RequireRoom` hoặc `PaymentKind` bị đổi so với bản ghi cũ ⇒ đếm tham chiếu DC-12 (mọi dịch vụ thuộc loại, kể cả đã Ngừng sử dụng); tổng > 0 ⇒ CHẶN, không ghi: "Không thể đổi vì đã có N bản ghi khác sử dụng; hãy tạo loại dịch vụ và dịch vụ mới với thuộc tính cần dùng" kèm bảng + số lượng (KEY_ATTRIBUTE_LOCKED); kiểm ở máy chủ kể cả gọi thẳng API (R-02-09-12/13). Loại chưa có dịch vụ ⇒ đổi tự do.
4. **Ngừng sử dụng** (`Status` true → false): còn dịch vụ `Status` = true ⇒ CHẶN, nêu số dịch vụ còn Sử dụng (HAS_ACTIVE_CHILD — R-02-09-16). Không còn nhưng DC-12 > 0 ⇒ cảnh báo M4 nêu số theo từng bảng là bước ĐẶT TRƯỚC ở giao diện (R-02-09-17); máy chủ KHÔNG đòi cờ xác nhận `[AI-PROPOSED; NEEDS CONFIRMATION: Q3 — mặc định KHÔNG, như #3]`. **Bật lại** (false → true) làm được ngay, không điều kiện cha (R-02-09-18).
5. Ghi người sửa / ngày sửa (R-02-09-20); nhật ký MỘT dòng cho mỗi trường đổi (R-02-09-21).
6. Đóng hộp thoại, nạp lại danh sách.

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Bản ghi không còn → "Dữ liệu không tồn tại" (NOT_FOUND). Khách sạn khác → HOTEL_MISMATCH.
- Trùng / thiếu / vượt độ dài / Loại thanh toán không hợp lệ → như Create.
- Đổi thuộc tính khoá khi đã có dịch vụ → câu KEY_ATTRIBUTE_LOCKED dưới ô bị đổi (Bản chất / Gắn phòng / Loại thanh toán).
- Ngừng sử dụng khi còn dịch vụ đang Sử dụng → "Không thể ngừng sử dụng vì còn N dịch vụ đang Sử dụng; hãy ngừng sử dụng từng dịch vụ trước" dưới công tắc Trạng thái (HAS_ACTIVE_CHILD; câu do AI soạn — SRS chưa nêu `[AI-PROPOSED]`).

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng-trong-khách-sạn) · [9.5](#95-đổi-thuộc-tính-khoá-khi-loại-đã-có-dịch-vụ) · [9.6](#96-ngừng-sử-dụng-khi-còn-dịch-vụ-đang-sử-dụng) · [9.7](#97-ngừng-sử-dụng-khi-còn-tham-chiếu-đã-ngừng) · [9.9](#99-sửa-hoặc-xoá-bản-ghi-không-còn--của-khách-sạn-khác) · [9.11](#911-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá)

---

### 5.6 Delete
**`DELETE /api/main/ServiceType/Delete/{id}`** · Permission: Delete

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Nạp bản ghi; không còn / khách sạn khác ⇒ báo không tồn tại / từ chối.
2. Đếm `Service` đang tham chiếu `ServiceTypeId` (DC-12, mọi dịch vụ kể cả đã Ngừng sử dụng — R-02-09-19).
3. Tổng > 0 ⇒ CHẶN, giữ bản ghi; người dùng chỉ còn cách Ngừng sử dụng, khi mọi dịch vụ con đã ngừng.
4. Tổng = 0 ⇒ xoá THẬT một dòng (không xoá mềm), ghi nhật ký cùng giao dịch (R-02-09-21).
5. Mã / Tên của bản ghi đã xoá thật được dùng lại (R-02-09-6).

**Outcomes:**
- Xoá được → trả bản ghi vừa xoá; đóng hộp thoại, nạp lại danh sách.
- Còn tham chiếu → "Không thể xoá vì đã có N bản ghi khác sử dụng" (IN_USE; N = số `Service`).
- Không còn → "Dữ liệu không tồn tại".

**Edge cases:** [9.8](#98-xoá-khi-còn-tham-chiếu) · [9.9](#99-sửa-hoặc-xoá-bản-ghi-không-còn--của-khách-sạn-khác) · [9.11](#911-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá)

---

### 5.7 CountReferences ⭐
**`GET /api/main/ServiceType/CountReferences/{id}`** · Permission: Index `[AI-PROPOSED]` — xem QUESTION Q2

**Why exist:** giao diện phải biết số tham chiếu TRƯỚC khi mở hộp / hiện xác nhận: (a) mở hộp Sửa — khoá sẵn ba ô thuộc tính khoá kèm lý do (R-02-09-12; prep-prompt 4 / UI-02-09-4); (b) Xoá — đếm trước, có tham chiếu thì chặn và KHÔNG hiện xác nhận xoá (R-02-09-19); (c) đổi Trạng thái bật → tắt rồi Lưu — còn dịch vụ đang Sử dụng thì báo chặn, không còn mà tổng > 0 thì hiện cảnh báo M4 (R-02-09-16/17). Máy chủ Edit / Delete vẫn tự đếm lại (không tin giao diện).

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Đếm `Service` có `ServiceTypeId` = id: tổng (mọi dịch vụ) và số dịch vụ `Status` = true.
2. Trả danh sách (tên bảng, số lượng, số đang Sử dụng) — một phần tử cho mỗi bảng có số đếm > 0 (hiện chỉ `Service`); danh sách rỗng = không bị cản; tổng N = cộng số đếm. `ActiveCount` là phần thêm của PRD này so với "bảng + số lượng" của F-02-09 `[AI-PROPOSED]`.
3. Thêm bảng tham chiếu khác về sau không đổi giao diện (QP-5).

**Outcomes:** trả danh sách tham chiếu theo từng bảng; tổng = 0 nghĩa là đổi thuộc tính / xoá / ngừng sử dụng không bị cản và không cảnh báo.

**Performance:** hai phép đếm có chỉ mục `IX_Service_ServiceTypeId` (đã có trong DDL). **Security:** chỉ đọc, không lộ dữ liệu dịch vụ — chỉ số đếm; loại của khách sạn khác bị từ chối. **Edge cases:** [9.5](#95-đổi-thuộc-tính-khoá-khi-loại-đã-có-dịch-vụ) · [9.6](#96-ngừng-sử-dụng-khi-còn-dịch-vụ-đang-sử-dụng) · [9.8](#98-xoá-khi-còn-tham-chiếu) · [9.17](#917-danh-sách-tham-chiếu-logic-dc-12)

---

### 5.8 CountReferencesBatch ⭐
**`POST /api/main/ServiceType/CountReferencesBatch`** · Permission: Index `[AI-PROPOSED]` — xem QUESTION Q2

**Why exist:** `Đặt Ngừng sử dụng` hàng loạt cần MỘT hộp xác nhận chung nêu TỔNG số bản ghi đang tham chiếu và số của TỪNG dòng đã chọn (prep-prompt: «tổng đếm > 0 ⇒ MỘT hộp xác nhận chung M6»); `CountReferences/{id}` N lần (≤ 100 dòng một trang) là N cuộc gọi — nên khai một hàm đếm theo lô `[AI-PROPOSED — prep-prompt chỉ nêu hành vi, không nêu hàm; theo mẫu #3]`.

**Input fields:** thân yêu cầu = danh sách Id đã chọn (kiểu `BatchActionRequest` của lõi, chỉ dùng `SelectedIds`); POST vì danh sách Id dài, giống `Export` chế độ dòng đã chọn.

**Business behavior:**
1. Chỉ xét các dòng đang `Status = true` trong số đã chọn; dòng đã Ngừng sử dụng, không còn hoặc thuộc khách sạn khác bị bỏ qua.
2. Hai truy vấn gom `Service` theo `ServiceTypeId` cho cả lô (tổng; `Status` = true), không N truy vấn.
3. Trả danh sách (Id, Mã, Tên, số lượng, số đang Sử dụng) — một phần tử cho mỗi dòng có số đếm > 0. Danh sách rỗng ⇒ giao diện KHÔNG hiện M6 mà gọi thẳng `BatchDeactivate`.

**Outcomes:** danh sách tham chiếu theo từng dòng; số Id vượt `maxBatchSize` (100) ⇒ bị từ chối như các hàm lô khác.
**Performance:** hai COUNT … GROUP BY có chỉ mục `IX_Service_ServiceTypeId`. **Security:** chỉ số đếm theo dòng.

---

### 5.9 BatchDelete ⭐
**`POST /api/main/ServiceType/BatchDelete`** · Permission: Delete

**Input fields:** `BatchActionRequest` của lõi — `SelectedIds` (chỉ trong trang hiện tại, ≤ 100), `ConfirmIrreversible` (đặt true sau ô "Tôi hiểu…" của hộp xác nhận lõi), `DryRun?`, `IdempotencyKey?`.

**Business behavior:**
1. Chưa có `ConfirmIrreversible = true` ⇒ bộ thực thi lô từ chối, không xoá gì.
2. Kiểm TỪNG dòng độc lập: không thấy (kể cả khách sạn khác) ⇒ NOT_FOUND; còn `Service` tham chiếu ⇒ IN_USE "Không thể xoá vì đã có N bản ghi khác sử dụng" (R-02-09-19) — kiểm bằng MỘT truy vấn gom cho cả lô (cùng luật với Delete đơn, đối xứng child-guard R57).
3. Dòng hợp lệ (không tham chiếu) được xoá THẬT; dòng bị chặn GIỮ NGUYÊN; các dòng khác vẫn xoá.
4. Trả bảng kết quả từng dòng (thành công / lỗi + lý do) cho hộp kết quả hàng loạt của lõi.

**Outcomes:** kết quả lô (tổng thành công, tổng lỗi, danh sách dòng lỗi + lý do).
**Nhật ký:** xem 9.16. **Edge cases:** [9.8](#98-xoá-khi-còn-tham-chiếu) · [9.11](#911-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá) · [9.16](#916-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.10 BatchActivate
**`POST /api/main/ServiceType/BatchActivate`** · Permission: Edit

**Input fields:** `BatchActionRequest` — `SelectedIds` (≤ 100).

**Business behavior:**
1. Đặt `Status = true` cho TỪNG dòng, KHÔNG điều kiện cha (R-02-09-18); không còn ⇒ NOT_FOUND (các dòng khác vẫn xử lý).
2. Dòng đã Sử dụng ⇒ coi là xong (không đổi, không ghi lại).
3. Điền `UpdatedDate` / `UpdatedUser` cho dòng đổi. KHÔNG cần xác nhận. Trả bảng kết quả từng dòng.

**Outcomes:** kết quả lô như 5.9. **Edge cases:** [9.16](#916-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.11 BatchDeactivate ⭐
**`POST /api/main/ServiceType/BatchDeactivate`** · Permission: Edit

**Input fields:** `BatchActionRequest` — `SelectedIds` (≤ 100).

**Business behavior:**
1. Đặt `Status = false` cho TỪNG dòng; không còn ⇒ NOT_FOUND; dòng đã Ngừng sử dụng ⇒ coi là xong.
2. Dòng còn dịch vụ ĐANG Sử dụng ⇒ bị CHẶN riêng dòng đó (HAS_ACTIVE_CHILD, nêu số dịch vụ — R-02-09-16); kiểm bằng MỘT truy vấn gom; các dòng khác vẫn xử lý.
3. Bước CẢNH BÁO nằm ở giao diện (M6): giao diện gọi 5.8 trước; tổng đếm > 0 ⇒ MỘT hộp xác nhận chung (tổng số bản ghi đang tham chiếu + số từng dòng; dòng có dịch vụ đang Sử dụng ghi «sẽ bị chặn»); Xác nhận ⇒ gọi hàm này cho MỌI dòng đã chọn; Từ chối ⇒ KHÔNG gọi, không ghi gì. Tổng = 0 ⇒ gọi thẳng, không hộp.
4. Máy chủ KHÔNG ép cờ xác nhận ở đây `[AI-PROPOSED — cùng lựa chọn với Edit đơn, 5.5 bước 4; NEEDS CONFIRMATION: Q3]`.
5. Điền `UpdatedDate` / `UpdatedUser`. Trả bảng kết quả từng dòng.

**Outcomes:** kết quả lô như 5.9. **Edge cases:** [9.6](#96-ngừng-sử-dụng-khi-còn-dịch-vụ-đang-sử-dụng) · [9.7](#97-ngừng-sử-dụng-khi-còn-tham-chiếu-đã-ngừng) · [9.15](#915-ngừng-sử-dụng-hàng-loạt-khi-còn-tham-chiếu) · [9.16](#916-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.12 Export ⭐
**`POST /api/main/ServiceType/Export`** · Permission: Export (quyền RIÊNG, không dùng `Index`)

**Input fields:** `ExportRequest<ServiceTypeSearchPagedCommand>` của lõi — HAI chế độ trong một endpoint: (a) bộ lọc / tìm kiếm / thứ tự đang áp (nút `Xuất Excel` ở đầu trang); (b) `SelectedIds` (mục `Xuất đã chọn` của menu hàng loạt).

**Business behavior:**
1. Chế độ (a): xuất TOÀN BỘ bản ghi khớp bộ lọc và tìm kiếm đang áp (KHÔNG chỉ trang đang xem), theo thứ tự đang sắp. Chế độ (b): xuất đúng các Id đã chọn. Chỉ bản ghi của khách sạn đang làm việc.
2. Cột: Mã · Tên · Bản chất · Gắn phòng · Loại thanh toán · Trạng thái · Ngày tạo · Ngày sửa (prep-prompt dev chốt 2026-11-22; KHÔNG có STT, KHÔNG có "Người tạo") `[AI-PROPOSED: danh sách cột]`. Bản chất / Loại thanh toán xuất nhãn tiếng Việt của enum; Gắn phòng xuất "Có" / "Không"; Trạng thái xuất "Sử dụng" / "Ngừng sử dụng" `[AI-PROPOSED]`.
3. Tên tệp tải về do lõi nối `_yyyyMMddHHmmss`. Cấu hình cột ở `model.yaml → root.backend.export`.

**Outcomes:** tệp Excel; không có bản ghi nào khớp ⇒ tệp chỉ có đầu cột. **Edge cases:** [9.13](#913-xuất-excel-theo-bộ-lọc-và-theo-dòng-đã-chọn)

---

### 5.13 ImportTemplate
**`GET /api/main/ServiceType/ImportTemplate`** · Permission: Edit

**Business behavior:** trả tệp mẫu Excel sáu cột **Mã · Tên · Bản chất · Gắn phòng · Loại thanh toán · Trạng thái** (sinh từ khai báo nhập của module, khung lõi `CatalogImportBase`), kèm ghi chú luật nhập (Mã ≤ 50, Tên ≤ 200; Bản chất: Doanh thu / Thanh toán; Gắn phòng BẮT BUỘC Có / Không; Loại thanh toán BẮT BUỘC khi Bản chất = Thanh toán và để TRỐNG khi Doanh thu; Trạng thái để trống = Sử dụng) và một dòng ví dụ.

---

### 5.14 Import ⭐
**`POST /api/main/ServiceType/Import`** (tệp `.xlsx` + tham số `dryRun`) · Permission: Edit

**Input fields:** tệp Excel theo mẫu 5.13; `dryRun` (true = chỉ kiểm, không ghi).

**Business behavior:**
1. Hộp thoại nhập của lõi: tải mẫu · chọn tệp · MÔ PHỎNG (`dryRun = true`) kiểm TOÀN BỘ tệp, báo lỗi theo số dòng · người dùng xác nhận thì mới ghi (`dryRun = false`) (M5).
2. Mỗi dòng áp ĐÚNG R-02-09-2…10: bỏ khoảng trắng đầu / cuối, bắt buộc, độ dài, miền Bản chất, Gắn phòng bắt buộc chọn, luật chéo trường Loại thanh toán (mô phỏng cũng bắt — luật cài ở lệnh), KHÔNG trùng `Code` / `Name` với CSDL TRONG khách sạn đang làm việc (kể cả bản ghi Ngừng sử dụng) VÀ KHÔNG trùng giữa các dòng trong tệp (không phân biệt hoa thường). Lượt mô phỏng phải báo trùng như lượt nhập thật (RD-76 / R85).
3. Trạng thái để trống = true; giá trị chữ khác 1 / 0 `[NEEDS CONFIRMATION: Q5]`. Ô Gắn phòng KHÔNG được để trống (khung quy ô trống của bool thành "Không" — sẽ lặng lẽ thành Không, trái R-02-09-9).
4. CHỈ THÊM mới — không cập nhật bản ghi có sẵn; mỗi dòng ghi qua `Create` (cùng guard với hộp Thêm, `HotelId` từ khách sạn của vai trò): điền `CreatedDate` / `CreatedUser`, ghi nhật ký như thêm tay.
5. Lỗi cấp tệp: tệp rỗng / sai mẫu / vượt trần số dòng (2.000, mặc định của khung) ⇒ "Tệp không đúng mẫu hoặc không có dữ liệu", không ghi (IMPORT_FILE_INVALID).

**Outcomes:**
- Kết quả từng dòng (số dòng 1-based của Excel, đúng / sai + lý do — REQUIRED / LENGTH / DUPLICATE / PAYMENT_KIND_INVALID) + tổng thành công / thất bại (IMPORT_ROW_INVALID).
- Lượt mô phỏng không ghi dòng nào. Lượt nhập thật: khung lõi ghi từng dòng hợp lệ, bỏ qua dòng lỗi và báo số dòng — nguồn không nói tệp còn dòng lỗi có bị chặn cả tệp không `[AI-PROPOSED; NEEDS CONFIRMATION: Q5]`.

**Edge cases:** [9.14](#914-nhập-excel)

## 6. Validation rules

| Field | Rules | Source |
|---|---|---|
| HotelId | máy chủ đặt từ khách sạn của vai trò (client KHÔNG gửi); bất biến sau khi tạo; không có trong lệnh | R-02-09-1, BR-M02-001/002, A-10, A-83 |
| Code | bắt buộc · bỏ khoảng trắng đầu / cuối trước khi kiểm và lưu · ≤ 50 · KHÔNG luật tập ký tự · duy nhất THEO khách sạn không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng · SỬA ĐƯỢC sau khi tạo | R-02-09-2/4/6/7, BR-M02-005/151; DDL `CK_ServiceType_Code`, `UX_ServiceType_HotelId_Code` |
| Name | bắt buộc · bỏ khoảng trắng đầu / cuối · ≤ 200 (đếm sau khi bỏ khoảng trắng) · duy nhất như Code | R-02-09-3/5/6/7, BR-M02-006/151; DDL `CK_ServiceType_Name`, `UX_ServiceType_HotelId_Name` |
| Nature | bắt buộc · chỉ 0 (Revenue) hoặc 1 (Payment) · không mặc định · KHOÁ khi loại đã có dịch vụ | R-02-09-8/12/13, BR-M02-056/058/059; DDL `CK_ServiceType_Nature` |
| RequireRoom | bắt buộc chọn Có / Không · KHÔNG điền sẵn khi Nature = 0 (giao diện điền sẵn Không khi Nature = 1) · lệnh dùng kiểu cho phép «chưa chọn» + `[Required]`, KHÔNG `required` · KHOÁ khi đã có dịch vụ | R-02-09-9/12/13, BR-M02-056/154/058 |
| PaymentKind | Nature = 1: bắt buộc ∈ {0 Payment, 1 Deposit, 2 Refund, 3 Receivable}, mặc định 0 ở giao diện · Nature = 0: PHẢI trống · thiếu / thừa / ngoài miền ⇒ "Loại thanh toán không hợp lệ" · giá trị mới chỉ thêm CUỐI · KHOÁ khi đã có dịch vụ | R-02-09-10/11/12/13, BR-M02-057, A-62; DDL `CK_ServiceType_PaymentKind` |
| Status | bit · mặc định true CHỈ khi THÊM · true→false: chặn khi còn dịch vụ Status = true, cảnh báo khi DC-12 > 0 · false→true: làm được ngay | R-02-09-15/16/17/18, BR-M02-009/010/012/152; DDL `DF_ServiceType_Status` |
| CreatedDate / CreatedUser | máy chủ điền khi tạo (kể cả khi nhập Excel); dữ liệu nạp ghi `CreatedUser = 0` | R-02-09-20, A-59 |
| UpdatedDate / UpdatedUser | để trống tới lần sửa đầu; máy chủ điền mỗi lần sửa (kể cả bật / tắt hàng loạt) | R-02-09-20 |

Câu báo lỗi: theo bảng "Ngoại lệ & mã lỗi" của F-02-09 (REQUIRED, LENGTH, DUPLICATE, PAYMENT_KIND_INVALID, HOTEL_MISMATCH, NOT_FOUND, KEY_ATTRIBUTE_LOCKED, HAS_ACTIVE_CHILD, IN_USE) — câu cụ thể ở 5.4 / 5.5 / 5.6 / 5.9. Tên mã là tên GỢI Ý `[AI đề xuất]` của F-02-09 — "mã lỗi kỹ thuật chốt ở GĐ 6"; PRD này dùng làm nhãn truy vết, KHÔNG đặt chuỗi mã vào hợp đồng (xem §10).

## 7. Permission matrix

Tên quyền = `Controller/Action` ở SSO (A-09, R67); mã `M02-F09-VIEW/-ADD/-EDIT/-DELETE` của SRS chỉ là cột truy vết (xuất / nhập / hàng loạt chưa có mã SRS).

| Endpoint | Permission |
|---|---|
| SearchPaged · Count · GetById · CountReferences · CountReferencesBatch | `[AuthorizePermission("Index")]` |
| Create · Edit · ImportTemplate · Import · BatchActivate · BatchDeactivate | `[AuthorizePermission("Edit")]` |
| Delete · BatchDelete | `[AuthorizePermission("Delete")]` |
| Export (cả dòng đã chọn) | `[AuthorizePermission("Export")]` |

Quyền cần đăng ký ở SSO (`permission_registry: sso`, `@AppCode = hms`; script do bước BE dựng, dev tự chạy): `ServiceType/Index`, `ServiceType/Edit`, `ServiceType/Delete`, `ServiceType/Export`. Khung Nhập Excel dùng `Edit` (như #3) — KHÔNG sinh quyền `Import` riêng nên KHÔNG có DEVIATION về quyền. `ServiceType/Detail` ĐÃ BỎ 2026-12-03 (A-145, dev chốt; decisions #11 đổi): KHÔNG endpoint nào dùng (màn xem riêng không có — danh mục, D11); CSDL SSO đã chạy bản cũ gỡ bằng khối «A-145 — gỡ Detail thừa» cuối sso-068. Prompt module (13-ServiceType.md) ghi "KHÔNG `Export` / `Import`" — bị quyết định 2 của prep-prompt (dev, 2026-11-22) ghi đè.

## 8. State machine

_(không có)_ — `Status` là bit phân loại Sử dụng / Ngừng sử dụng, không có chuyển trạng thái ràng buộc (A-60). Đổi bật → tắt kèm bước chặn / cảnh báo theo dịch vụ con (9.6, 9.7, 9.15); đổi tắt → bật không điều kiện (R-02-09-18). `Nature` là enum PHÂN LOẠI (không vòng đời), bất biến thực tế khi đã có dịch vụ nhưng không phải máy trạng thái.

## 9. Edge cases

### 9.1 Mã hoặc Tên trùng trong khách sạn
- **Trigger:** thêm / sửa / nhập Excel với Mã (hoặc Tên) đã có trong CÙNG khách sạn — kể cả khác hoa thường ("PHONG" ↔ "phong"), kể cả bản ghi đã Ngừng sử dụng.
- **Detection:** kiểm trùng bằng repository CÓ PHẠM VI khách sạn (loại trừ chính bản ghi khi sửa) + DB UNIQUE `UX_ServiceType_HotelId_Code`, `UX_ServiceType_HotelId_Name` bắt race condition.
- **Handling:** Reject với message "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng ô; không ghi (R-02-09-7). Hai khách sạn khác nhau dùng cùng Mã / Tên được.
- **Confidence:** ✅ Cert
- **Why/Alternative considered:** Mã / Tên của bản ghi chỉ ngừng sử dụng KHÔNG được dùng lại; của bản ghi đã xoá thật thì được (R-02-09-6).

### 9.2 Dùng lại Mã / Tên sau khi xoá
- **Trigger:** tạo loại mới trùng Mã / Tên với loại đã xoá thật.
- **Detection:** chỉ mục duy nhất chỉ xét các dòng còn tồn tại.
- **Handling:** cho phép (R-02-09-6).
- **Confidence:** ✅ Cert

### 9.3 Mã hoặc Tên rỗng / vượt độ dài
- **Trigger:** chuỗi rỗng hoặc toàn khoảng trắng; Mã > 50 hoặc Tên > 200 ký tự (sau khi bỏ khoảng trắng); gọi thẳng API bỏ qua giao diện.
- **Detection:** Validator-layer ở máy chủ + DB CHECK `CK_ServiceType_Code` / `CK_ServiceType_Name` làm lưới an toàn.
- **Handling:** Reject với message dưới đúng ô: "Mã không được để trống" / "Tên không được để trống" · "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự". Không có luật tập ký tự (F-02-09 "Còn mở").
- **Confidence:** ✅ Cert

### 9.4 Loại thanh toán thiếu, thừa hoặc ngoài miền
- **Trigger:** Bản chất = Thanh toán mà không có Loại thanh toán hoặc giá trị ngoài 0..3; Bản chất = Doanh thu mà vẫn có Loại thanh toán; gọi thẳng API.
- **Detection:** luật chéo trường ở máy chủ (cùng điều kiện với DB CHECK `CK_ServiceType_PaymentKind` làm lưới an toàn cuối); Nhập Excel mô phỏng cũng bắt (luật cài ở lệnh).
- **Handling:** Reject với message "Loại thanh toán không hợp lệ" dưới ô Loại thanh toán; không ghi (R-02-09-10). Dữ liệu cũ thiếu `PaymentKind` ở loại Payment được hiểu là 0 CHỈ khi đọc dữ liệu cũ — dữ liệu ghi qua chức năng này không bao giờ thiếu (R-02-09-14).
- **Confidence:** ✅ Cert

### 9.5 Đổi thuộc tính khoá khi loại đã có dịch vụ
- **Trigger:** sửa Bản chất, Gắn phòng hoặc Loại thanh toán của loại có ≥ 1 dịch vụ (kể cả đã Ngừng sử dụng) — bằng giao diện (không thể: ô đã khoá) hoặc gọi thẳng API.
- **Detection:** máy chủ so giá trị cũ / mới; có đổi thì đếm DC-12 (`Service.ServiceTypeId`); giao diện đã đếm sẵn lúc mở hộp (5.7).
- **Handling:** CHẶN, không ghi: "Không thể đổi vì đã có N bản ghi khác sử dụng; hãy tạo loại dịch vụ và dịch vụ mới với thuộc tính cần dùng" kèm bảng + số lượng, dưới ô bị đổi (R-02-09-12/13, KEY_ATTRIBUTE_LOCKED). Đổi `Code`, `Name`, `Status` vẫn được. Loại chưa có dịch vụ ⇒ đổi tự do.
- **Confidence:** ✅ Cert
- **Why/Alternative considered:** phương án «để ba ô mở, chỉ chặn lúc Lưu» KHÔNG chọn — dev chốt khoá sẵn khi mở hộp (UI-02-09-4 theo mặc định, prep-prompt 4).

### 9.6 Ngừng sử dụng khi còn dịch vụ đang Sử dụng
- **Trigger:** sửa, công tắc Trạng thái bật → tắt, Lưu; hoặc `Đặt Ngừng sử dụng` hàng loạt; loại còn ≥ 1 dịch vụ `Status` = true.
- **Detection:** giao diện thấy `ActiveCount` > 0 từ 5.7 / 5.8; máy chủ kiểm lại ở Edit / từng dòng của BatchDeactivate.
- **Handling:** CHẶN, nêu số dịch vụ còn Sử dụng, không hiện cảnh báo M4 (R-02-09-16, HAS_ACTIVE_CHILD); người dùng ngừng sử dụng lần lượt từng dịch vụ rồi mới tới loại. Hàng loạt: chặn riêng dòng đó, các dòng khác vẫn xử lý.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (câu báo do AI soạn — SRS chưa nêu)

### 9.7 Ngừng sử dụng khi còn tham chiếu đã ngừng
- **Trigger:** Trạng thái bật → tắt khi mọi dịch vụ con đã Ngừng sử dụng nhưng DC-12 > 0.
- **Detection:** giao diện: `ActiveCount` = 0 và `Count` > 0.
- **Handling:** hiện cảnh báo M4 "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng; Xác nhận ⇒ ghi; Từ chối ⇒ không ghi, giữ hộp sửa (R-02-09-17, BR-M02-010). Tổng = 0 ⇒ ghi thẳng, không cảnh báo.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (máy chủ KHÔNG ép cờ xác nhận — chỉ giao diện; xem 5.5 bước 4)
- **Why/Alternative considered:** ép cờ xác nhận ở máy chủ (an toàn hơn khi gọi thẳng API) cần thêm trường lệnh — nguồn không yêu cầu `[NEEDS CONFIRMATION: Q3 — mặc định KHÔNG]`.

### 9.8 Xoá khi còn tham chiếu
- **Trigger:** bấm Xoá trong hộp sửa, hoặc `Xoá hàng loạt`, còn `Service` (kể cả đã Ngừng sử dụng) trỏ tới loại.
- **Detection:** đếm tham chiếu trước khi hiện xác nhận (giao diện, một dòng) và đếm lại ở máy chủ khi xoá (một dòng và từng dòng của lô).
- **Handling:** Reject với message "Không thể xoá vì đã có N bản ghi khác sử dụng"; giữ bản ghi; người dùng chỉ có thể Ngừng sử dụng, khi mọi dịch vụ con đã ngừng (R-02-09-19, IN_USE). Xoá hàng loạt: dòng bị chặn giữ nguyên + báo IN_USE ở bảng kết quả, các dòng khác vẫn xoá.
- **Confidence:** ✅ Cert

### 9.9 Sửa hoặc xoá bản ghi không còn / của khách sạn khác
- **Trigger:** hai quản trị viên thao tác cùng bản ghi; bản ghi đã bị xoá; dòng đã chọn ở trang bị xoá trước khi bấm hàng loạt; lệnh nhắm bản ghi của khách sạn khác (gọi thẳng API).
- **Detection:** nạp theo Id không thấy (không còn) hoặc thấy ở khách sạn khác (lớp phạm vi khách sạn H1).
- **Handling:** không còn ⇒ "Dữ liệu không tồn tại"; khách sạn khác ⇒ từ chối, không ghi, không lộ dữ liệu (HOTEL_MISMATCH, R-02-09-1; HTTP 403 theo H1); ở thao tác hàng loạt ghi NOT_FOUND vào kết quả dòng đó, các dòng khác vẫn xử lý.
- **Confidence:** ✅ Cert

### 9.10 Đổi Bản chất ngay trong hộp thoại (ô phụ thuộc)
- **Trigger:** người dùng chọn / đổi ô Bản chất khi Thêm (hoặc khi Sửa loại CHƯA có dịch vụ).
- **Detection:** giao diện (không có lời gọi máy chủ).
- **Handling:** Bản chất = Thanh toán ⇒ ô Loại thanh toán HIỆN, đặt Thanh toán (0); ô Gắn phòng điền sẵn Không. Bản chất = Doanh thu ⇒ ô Loại thanh toán ẨN và XOÁ giá trị; ô Gắn phòng KHÔNG điền sẵn (nếu vừa điền Không từ lần chọn Thanh toán trước thì đặt về «chưa chọn»), phải chọn Có hoặc Không rồi mới lưu được (R-02-09-9/10). Khung giao diện chưa có khoá cho hành vi có điều kiện này — xem §10 (GAP G1/G3) và §12.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (cách thể hiện trong khung)

### 9.11 Có tham chiếu mới giữa lúc đếm và lúc ghi / xoá
- **Trigger:** `Service` mới trỏ tới loại ngay sau lần đếm, trước khi Lưu / Xoá / Xoá hàng loạt.
- **Detection:** máy chủ đếm lại ngay trước khi ghi, TRONG CHÍNH giao dịch ghi ở mức `Serializable` (A-140 C3, lessons #26): Xoá đơn, Sửa (kể cả Ngừng sử dụng) mở giao dịch `IsolationLevel.Serializable`; Xoá hàng loạt (Atomic) đếm trong `ValidateInTransaction` của bộ chạy lô (giao dịch lô `Serializable`) — KHÔNG đếm ở bước kiểm trước giao dịch.
- **Handling:** nếu lúc đếm lại đã > 0 ⇒ chặn như 9.5 / 9.8. Không có khoá ngoại vật lý (A-60): khoá khoảng của phép đếm giữ tới khi commit nên bản ghi tham chiếu chen vào phải CHỜ (không còn khe hở); hai giao dịch tranh chấp có thể bế tắc ⇒ một bên bị huỷ cả lượt, KHÔNG ghi gì, người dùng làm lại (sửa 2026-12-01 theo A-140 C3).
- **Confidence:** ⚠️ Verify

### 9.12 Cỡ trang mặc định 50, tối đa 100
- **Trigger:** mở danh sách; người dùng đổi số dòng / trang.
- **Detection:** tham số PageSize ngoài 1…100.
- **Handling:** mặc định 50 dòng; vượt 100 ⇒ cắt về 100 (R-02-09-22). Khai ở `model.yaml → root.listStandard.pageSize: { default: 50, max: 100 }` (R83 LS8). Chọn dòng để thao tác hàng loạt chỉ trong trang hiện tại ⇒ tối đa 100 dòng một lô (`batchActions.maxBatchSize: 100`).
- **Confidence:** ✅ Cert (số 50 / 100 là `[AI đề xuất, theo BR-M01-040]` ở F-02-09 R-02-09-22)

### 9.13 Xuất Excel theo bộ lọc và theo dòng đã chọn
- **Trigger:** bấm `Xuất Excel` (đầu trang) hoặc `Xuất đã chọn` (menu hàng loạt).
- **Detection:** yêu cầu mang bộ lọc / tìm kiếm / sắp xếp đang áp, hoặc danh sách Id đã chọn.
- **Handling:** `Xuất Excel` xuất TOÀN BỘ khớp bộ lọc (không chỉ trang xem), theo thứ tự đang sắp; `Xuất đã chọn` xuất đúng các Id; cần quyền `Export` cho cả hai; chỉ bản ghi của khách sạn đang làm việc. Trần số dòng đọc là trần của lõi (50.000) — danh mục nhỏ nên không chạm. Không có cột tra cứu ⇒ chế độ dòng đã chọn không bị cột rỗng (R47.K không áp).
- **Confidence:** ✅ Cert

### 9.14 Nhập Excel
- **Trigger:** `Nhập Excel` → chọn tệp.
- **Detection:** lượt mô phỏng đọc toàn bộ tệp: tiêu đề cột, từng dòng.
- **Handling:** mỗi dòng áp R-02-09-2…10; trùng trong khách sạn đang làm việc VÀ giữa các dòng trong tệp (không phân biệt hoa thường; dòng sau trùng dòng trước ⇒ lỗi ở dòng sau) ⇒ DUPLICATE; ô Mã / Tên toàn khoảng trắng ⇒ REQUIRED; Gắn phòng trống ⇒ REQUIRED (KHÔNG để khung quy thành "Không"); Loại thanh toán thiếu / thừa ⇒ PAYMENT_KIND_INVALID; tệp rỗng / sai mẫu / thiếu cột ⇒ IMPORT_FILE_INVALID; chỉ THÊM — dòng có Mã trùng bản ghi sẵn có là LỖI chứ không cập nhật. Lượt mô phỏng không ghi gì (cả khi có dòng hợp lệ). Mọi dòng ghi vào khách sạn của vai trò — tệp không có cột khách sạn.
- **Confidence:** ✅ Cert (luật dòng) · ⚠️ Verify (tệp còn dòng lỗi khi xác nhận nhập; giá trị chữ của cột Bản chất / Gắn phòng / Trạng thái — Q5)

### 9.15 Ngừng sử dụng hàng loạt khi còn tham chiếu
- **Trigger:** chọn ≥ 1 dòng đang Sử dụng → `Đặt Ngừng sử dụng`.
- **Detection:** giao diện gọi 5.8; tổng đếm > 0.
- **Handling:** hiện MỘT hộp xác nhận chung M6 nêu tổng số bản ghi đang tham chiếu và số của từng dòng (dòng còn dịch vụ đang Sử dụng ghi «sẽ bị chặn»); Xác nhận ⇒ áp cho MỌI dòng đã chọn, máy chủ chặn riêng dòng HAS_ACTIVE_CHILD; Từ chối ⇒ không ghi gì. Tổng = 0 ⇒ ghi thẳng. Hộp phương án khác (xác nhận từng dòng, hoặc bỏ qua dòng còn tham chiếu) KHÔNG chọn — prep-prompt: MỘT hộp chung.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (khung chưa có bước xác nhận cho bật / tắt hàng loạt — phương án gần nhất ở §10)

### 9.16 Nhật ký của thao tác hàng loạt
- **Trigger:** `Xoá hàng loạt`, `Đặt Sử dụng`, `Đặt Ngừng sử dụng`.
- **Detection:** chuẩn nhật ký (R-02-09-21, A-67): mỗi thao tác một dòng mỗi trường đổi; F-02-09 KHÔNG nêu thao tác hàng loạt (dev thêm 2026-11-22).
- **Handling:** bộ thực thi lô của khung ghi ĐÚNG MỘT dòng nhật ký tổng kết cho cả lô (số dòng, số thành công / lỗi) và cấm ghi nhật ký từng dòng trong bước xử lý dòng — nên nhật ký từng trường theo từng dòng KHÔNG làm được trong khung hiện tại; phương án gần nhất = một dòng tổng kết của lô `[DEVIATION D6 — kế thừa D2 của #3; NEEDS CONFIRMATION: Q1]`.
- **Confidence:** ⚠️ Verify

### 9.17 Danh sách tham chiếu logic DC-12
- **Trigger:** khi module khác thêm cột tham chiếu tới `ServiceType` (vd `Transaction.ServiceTypeId`, MOD-08).
- **Detection:** hiện chỉ `Service.ServiceTypeId` có tệp bảng tham chiếu tới `ServiceType` (F-02-09 "Tác động bảng").
- **Handling:** hàm đếm biết đúng một tham chiếu; nền tảng đăng ký thêm cột khi module sau thêm (A-60: không khoá ngoại vật lý) — nơi giữ danh sách chưa chốt `[NEEDS CONFIRMATION: QP-5]`; mặc định `sql-table/_config.json` (dev chốt theo mặc định A-81) nhưng tệp CHƯA có khoá cho danh sách ⇒ tạm theo từng quy tắc `R-…` của chức năng.
- **Confidence:** ⚠️ Verify

### 9.18 Loại Ngừng sử dụng ở module khác
- **Trigger:** ô chọn loại dịch vụ khi TẠO MỚI dịch vụ (F-02-10, module #15).
- **Detection:** bản ghi `Status = false`.
- **Handling:** bị ẩn khỏi ô chọn khi tạo mới; vẫn hiển thị đúng ở dữ liệu lịch sử và báo cáo đã gắn nó (R-02-09-15, BR-M02-009); loại Ngừng sử dụng không nhận dịch vụ mới và không cho bật lại dịch vụ con (quy tắc ở F-02-10, R-02-09-18). Ô chọn nạp qua API CÓ PHẠM VI, KHÔNG categoryData (A-84 mục 3) — làm cùng #15 `[AI-PROPOSED — backlog]`.
- **Confidence:** ⚠️ Verify

### 9.19 Đơn vị của vai trò chưa gán khách sạn
- **Trigger:** vai trò đang dùng thuộc đơn vị chưa nối khách sạn nào (khách sạn đầu tiên chưa tạo, hoặc đơn vị cấp công ty).
- **Detection:** lớp phạm vi khách sạn (H1) không xác định được `HotelId` ⇒ ngữ cảnh rỗng.
- **Handling:** MỌI hàm của module báo "Đơn vị hiện tại chưa được gán khách sạn" (HOTEL_NOT_ASSIGNED, 400) — fail-closed, không ghi, không trả dữ liệu; khung giao diện cần nhánh riêng cho ba mã lỗi khách sạn (README PMS — nợ FE của chủ FE).
- **Confidence:** ✅ Cert (hành vi H1) · ⚠️ Verify (chưa kiểm với CSDL / pipeline thật)

### 9.20 Sửa bản ghi người khác vừa đổi (ERR-STATE)
- **Trigger:** hai người cùng mở hộp Sửa cùng một loại dịch vụ; người thứ nhất Lưu (hoặc Đặt Sử dụng / Ngừng sử dụng hàng loạt chạy) trước khi người thứ hai Lưu.
- **Detection:** lệnh Sửa mang `ExpectedUpdatedDate` = mốc `UpdatedDate` (chưa sửa ⇒ `CreatedDate`) lúc mở hộp; máy chủ so theo tick với mốc đang lưu, và `UpdatedDate` là concurrency token nên người khác ghi chen giữa lúc so và lúc lưu cũng bị bắt (A-140 C2).
- **Handling:** Reject ERR-STATE «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại» (trường `ExpectedUpdatedDate`), KHÔNG ghi, KHÔNG nhật ký; giao diện báo câu đó và nạp lại bản mới nhất vào hộp. «Lưu» giữ hộp mở dùng mốc của bản vừa lưu nên lần lưu thứ hai của CHÍNH người dùng không bị chặn. Thiếu mốc ⇒ 400 «Thiếu mốc thời gian…». Bị chọn làm nạn nhân deadlock (1205) ở giao dịch SERIALIZABLE của Thêm / Sửa / Xoá ⇒ «Dữ liệu vừa được người khác đổi cùng lúc — chưa ghi gì. Hãy tải lại rồi thử lại.», không ghi; hàng loạt: dòng mang mã CONCURRENT_WRITE (deadlock) / ERR-STATE (ghi chen).
- **Khe hàng loạt — ĐÃ ĐÓNG 2026-12-03 (A-145, dev chốt):** Đặt Ngừng sử dụng HÀNG LOẠT vẫn chạy từng dòng (không atomic) nhưng MỖI dòng một giao dịch SERIALIZABLE (PerRow) ĐẾM LẠI dịch vụ đang Sử dụng ngay trước khi ghi ⇒ dịch vụ được bật / thêm chen vào giữa bước kiểm của bộ chạy lô và lúc ghi vẫn bị chặn HAS_ACTIVE_CHILD; mốc lô (Đặt Sử dụng và Ngừng) = `CatalogEditStamp.Next(…, ctx.Now)` (luôn tăng). Xoá: người khác sửa / bật-tắt bản ghi giữa lúc nạp và lúc xoá (concurrency token) ⇒ đọc lại: còn ⇒ ERR-STATE (không xoá, giao diện nạp lại), mất ⇒ «Dữ liệu không tồn tại».
- **Confidence:** ✅ Cert (A-140, dev «chốt hết theo đề xuất»; review N1 / N8)

## 10. Notes

- **Nguồn quy tắc:** `F-02-09-loai-dich-vu.md` R-02-09-1…23 (dẫn BR-M02-xxx ở cột nguồn từng dòng §6 / §9).
- **Tên module = tên entity = `ServiceType`:** không cần `rootEntity`; controller `ServiceTypeController` (route `api/main/ServiceType`, quyền `ServiceType/…`); dịch vụ / DTO / lệnh theo entity (`IServiceTypeService`, `ServiceTypeDTO`, `CreateServiceTypeCommand`…).
- **Theo khách sạn (H1, A-83/A-84 — conventions.md §3):** entity cài `IHotelScoped`; repository kế thừa `HotelScopedRepository<,>`; `HotelId` KHÔNG do client gửi (F-02-09 "Tiền điều kiện" ghi «Client gửi `HotelId`… (A-10)» nhưng A-83 thay: suy từ vai trò — DEVIATION D2, đã giải theo A-83 ✅); KHÔNG `[CategorySql]` / `ICategoryCacheService` (prompt module ghi "ô chọn nạp qua categoryData" — bị prep-prompt ghi đè, D3); KHÔNG `UpdateWhereAsync` / `ExecuteUpdate`; dịch vụ KHÔNG tiêm `IPmsDbContext`; ServiceType KHÔNG có khoá ngoại tới entity theo khách sạn nên không cần `RequireSameHotelAsync`.
- **Code KHÔNG dùng shorthand `naturalKey: Code`:** vocabulary ép `^[a-z0-9-]+$` và `GetByCode`; luật thật khác (không tập ký tự, không tra theo Code, duy nhất theo cặp với `HotelId`). `unique: true` ở trường BỊ BỎ vì sinh chỉ mục MỘT cột sai phạm vi — duy nhất khai ở `model.yaml indexes` (tên đúng DDL) + `module.yaml validation.uniqueFields` (nhãn cho kiểm trùng có phạm vi) (GAP G4).
- **Enum (R5, R6, R64):** DDL ghi `EServiceNature` / `EPaymentKind` (enums.md ◐ — «tên do AI đặt»); R5 (ERROR) đòi tên chứa tên entity ⇒ `EServiceTypeNature` / `EServiceTypePaymentKind`, inline trong `Domain/ServiceType.cs` (DEVIATION D1). `displayName`: Nature Revenue «Doanh thu» · Payment «Thanh toán»; PaymentKind Payment «Thanh toán» · Deposit «Đặt cọc» · Refund «Hoàn tiền» · Receivable «Ghi công nợ đối tác» (nhãn của F-02-09 M1; enums.md ghi «Công nợ phải thu»). Một nhãn cho cả lưới lẫn ô chọn nên M2 ghi «Doanh thu» thay «Dịch vụ khách dùng (doanh thu)» — câu đầy đủ đặt ở chú thích dưới ô (DEVIATION D5).
- **Gắn phòng `bool` bắt buộc chọn:** lệnh Thêm / Sửa dùng `bool?` + `[Required]` (+ guard `is null` ở dịch vụ), KHÔNG `required bool`, KHÔNG mặc định — host dùng Newtonsoft: JSON thiếu trường mà `required bool` cho `false` lặng lẽ (bài học PMS 2026-11-21, PaymentMethod); máy canh `edit-command-bool-default` phải = 0.
- **Luật chéo trường Nature ↔ PaymentKind:** model.yaml không có khoá điều kiện chéo trường ⇒ cài ở lệnh (`IValidatableObject`, Field = `PaymentKind`) cho cả Create / Edit / Nhập Excel mô phỏng `[AI-PROPOSED]`; DB CHECK là lưới cuối.
- **Mã lỗi** (REQUIRED, LENGTH, DUPLICATE, PAYMENT_KIND_INVALID, HOTEL_MISMATCH, NOT_FOUND, KEY_ATTRIBUTE_LOCKED, HAS_ACTIVE_CHILD, IN_USE, IMPORT_*): tên gợi ý của F-02-09; `APIResponse.ErrorCode` là enum đóng của lõi, FE phân biệt lỗi nghiệp vụ bằng `Status` + `Message` + `Field`. Hợp đồng ghi đúng CÂU báo; tên mã giữ làm nhãn truy vết (GAP khung — cùng #3 G1).
- **Danh sách (list):** đầu trang: `Thêm loại` (chính), `Xuất Excel`, `Nhập Excel`, `Lịch sử` (nút lõi), trợ giúp; ô chọn dòng ĐẦU TIÊN; chọn xong hiện menu `Hành động (N)` + `✕ Bỏ chọn`; hàng chip trạng thái; lưới ≤ 8 cột; tìm ở TIÊU ĐỀ CỘT, không ô tìm nhanh; rỗng chưa có dữ liệu: "Khách sạn chưa có loại dịch vụ" + nút "Thêm loại"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại" (F-02-09 M1).
- **`listStandard`:** KHÔNG khai `exclude` (CÓ xuất + nhập — dev chốt 2026-11-22, trái UI-02-09-5 / điểm chung C3) ⇒ không cần `reason`; `pageSize: { default: 50, max: 100 }` (LS8; R-02-09-22). Nhập Excel đi qua `IServiceTypeService.Create` (dịch vụ + repository CÓ PHẠM VI trong request HTTP có ngữ cảnh khách sạn) ⇒ KHÔNG ra ngoài lớp H1 nên không có cớ `exclude: [import]`; điều kiện đó chưa kiểm với CSDL thật `[AI-PROPOSED]`.
- **Thao tác hàng loạt:** `BatchDelete` theo `ICrudServiceSplit` của lõi (quyền Delete, bắt `ConfirmIrreversible`, kiểm tham chiếu từng dòng bằng `Validate` một truy vấn gom); `BatchActivate` / `BatchDeactivate` (quyền Edit) khai kiểu tuỳ chỉnh (tầng 3) vì bộ đặt sẵn Activate / Deactivate đòi `Status` enum byte (GAP khung — cùng #3 G2); Deactivate có `preflight: CanDeactivate` (chặn dòng còn dịch vụ đang Sử dụng; `Validate` gom + đếm lại trong giao dịch SERIALIZABLE của từng dòng — PerRow, A-145). M6 là hộp `confirm` bespoke (extraScreens, STUB, `trigger: bulk`) (GAP khung — cùng #3 G3).
- **Nhập Excel:** khung lõi `CatalogImportBase<CreateServiceTypeCommand>` — `Application/Import/ServiceTypeImportService.cs`, keyed `"ServiceType"`; `GetImportSpec()` sáu cột (Gắn phòng `Required`); `BuildImportSpec(dryRun)` gọi `WithDuplicateCheck` cho Code và Name (R85 / RD-76); luật chéo trường ở lệnh nên mô phỏng bắt luôn.
- **Hàm đếm DC-12:** hiện biết đúng một tham chiếu `Service.ServiceTypeId` (R-02-09-12, F-02-09 "Tác động bảng"); danh sách chưa chốt nơi giữ (9.17, QP-5). `Service` CHƯA `IHotelScoped` (nợ H1 — chuyển khi #15 sinh); sau đó hàm đếm tự thấy khách sạn đang làm việc (`ServiceTypeId` vốn thuộc đúng một khách sạn nên kết quả không đổi).
- **Nhật ký:** một dòng `adm.Log` cho mỗi trường đổi, dạng "trường: cũ → mới" (A-67); thêm, sửa, xoá, nhập đều ghi cùng giao dịch (R-02-09-21); thao tác hàng loạt: xem 9.16.
- **Giờ hệ thống:** ngày kiểm toán lấy từ đồng hồ ứng dụng; dữ liệu nạp ghi `CreatedDate = giờ UTC + 7` theo tệp bảng.
- **Quyền SSO & script SQL:** đăng ký quyền (`ServiceType/Index · Edit · Delete · Export` — Detail bỏ, A-145) là việc chạy tay của dev (script khuôn `sso-register-functions.sql`, `@AppCode = hms`); không chạy trên CSDL thật khi chưa duyệt. KHÔNG có script nạp dữ liệu khởi tạo (R-02-09-23).
- **Mẫu Excel xuất:** `Export/ServiceType/export.json` do bộ sinh tạo; `export.xlsx` (mẫu có tiêu đề + độ rộng) là tệp dev cung cấp — thiếu thì lõi sinh trang tính trần (R47.G WARN, không chặn).
- **Collation:** đề xuất `Vietnamese_100_CI_AS` (A-60 ◐) — CSDL thật phải không phân biệt hoa thường ⇒ `[NEEDS CONFIRMATION: dev xác nhận collation — A-60]`.
- **UI/UX HOÃN (Bước 1b):** M2 là màn PHỨC TẠP (6 ô · 2 nhóm có tiêu đề · 2 ô phụ thuộc · 3 ô khoá khi sửa) ⇒ không `ui-design.md`; bản CƠ BẢN theo `ux/kinds` (modal) + control / style có sẵn của lõi, không CSS riêng; nợ ghi `ui-debt.md` ở Bước 5.
- **GAP khung (báo orchestrator, KHÔNG `_pending` từ agent này):** G1 hiện-ẩn + điền sẵn có điều kiện theo Bản chất · G2 khoá ba ô theo số đếm lúc mở hộp Sửa · G3 ô chọn Có / Không bắt buộc không điền sẵn · G4 duy nhất theo cặp `(HotelId, Code)` với kiểm trùng có nhãn · G5 kiểm chéo cột ở lượt «Kiểm tra» Nhập Excel (xử lý bằng `IValidatableObject` ở lệnh) · G6 nhật ký từng trường ở thao tác hàng loạt · G7 hộp xác nhận bespoke M4 / M6 — chi tiết ở báo cáo bàn giao.

## 11. CategoryData

- **Enums:** `ServiceTypeNatures` ← `EServiceTypeNature` (byte) · `ServiceTypePaymentKinds` ← `EServiceTypePaymentKind` (byte) — cho ô chọn / cột / ô lọc hiện nhãn tiếng Việt (enum tĩnh, không phải dữ liệu khách sạn).
- **sqlCache:** _(không có)_ — `ServiceType` THEO KHÁCH SẠN nên KHÔNG đưa vào `categoryData` / cache danh mục (A-84 mục 3: cache khoá theo TÊN KIỂU, dùng chung mọi khách sạn ⇒ lộ chéo; gate `HotelScopeArchitectureTests` cấm). Ô chọn loại dịch vụ cho Dịch vụ (#15) nạp qua API có phạm vi, gọi theo nhu cầu khi vào màn.
- Mọi thao tác thêm / sửa / xoá / nhập / hàng loạt KHÔNG cần làm mới cache danh mục (không có cache).

## 12. Screen inventory

**5 màn** (đã `[dev duyệt 2026-11-21]`; chi tiết ở mục Giao diện của F-02-09; dev chốt 2026-11-22: MÀN RIÊNG trong menu — route FE `service-type`, KHÔNG chia đôi `.g-split`, KHÔNG ngoại lệ `SPLIT-OK`): 2 màn top-level + 3 hộp xác nhận bespoke (extraScreens, STUB) + hộp Nhập Excel là hộp của LÕI (không khai thành màn). Feature dựng ở `features/main/service-type` (route BE `api/main/ServiceType`). Khung phải «Dịch vụ của loại đang chọn» CHƯA làm (F-02-10 / #15) — chọn một dòng chưa nạp gì; ghép ở phần 2 (`backlog`).

| Màn hình | Loại | Chức năng | API dùng | Quan hệ |
|---|---|---|---|---|
| `ServiceTypeList` (M1) | `list` | Danh sách phân trang 50 dòng (tối đa 100); ô chọn dòng đầu tiên (chỉ trang hiện tại); tìm ở tiêu đề cột (Mã, Tên, Bản chất chọn nhiều, Trạng thái); hàng chip trạng thái (Tất cả · Sử dụng · Ngừng sử dụng, kèm số đếm); sắp theo Mã tăng dần; nút trang: `Thêm loại`, `Xuất Excel`, `Nhập Excel`, `Lịch sử`; nút dòng: `Sửa` (bấm đúp dòng cũng mở); menu `Hành động (N)` + `✕ Bỏ chọn`: Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (mục phá huỷ CUỐI) | SearchPaged, Count, Export, ImportTemplate, Import, BatchDelete, BatchActivate, BatchDeactivate | — |
| `ServiceTypeForm` (M2) | `form-dialog` · dual · `lg` | Thêm / sửa. Nhóm «Bản chất»: Bản chất* · Gắn phòng* (nhãn «Yêu cầu gắn phòng») · Loại thanh toán* (chỉ hiện khi Bản chất = Thanh toán). Nhóm «Thông tin»: Mã* (≤ 50) · Tên* (≤ 200) · Trạng thái (công tắc, bật sẵn). Nút: `Lưu` (chính), `Đóng`, `Xoá` (chỉ khi sửa) | GetById, Create, Edit, Delete, CountReferences | — |
| `ServiceTypeDeleteConfirm` (M3) | `confirm` · `sm` | Xác nhận xoá — CHỈ hiện khi đếm tham chiếu = 0; còn tham chiếu thì hiện lỗi "Không thể xoá vì đã có N bản ghi khác sử dụng" thay cho hộp này | CountReferences, Delete | mở từ nút `Xoá` của M2 |
| `ServiceTypeDeactivateConfirm` (M4) | `confirm` · `md` | Cảnh báo ngừng sử dụng khi còn tham chiếu (mọi dịch vụ con đã ngừng): "Bản ghi đang được N bản ghi khác sử dụng" kèm số theo từng bảng; nút `Xác nhận` / `Từ chối`; Từ chối giữ hộp sửa. Còn dịch vụ ĐANG Sử dụng thì KHÔNG hiện hộp này mà báo chặn ở M2 | CountReferences, Edit | mở khi `Lưu` ở M2 với Trạng thái bật → tắt |
| (M5) Nhập Excel | hộp nhập của LÕI (`GImportDialog`) | Tải tệp mẫu (Mã · Tên · Bản chất · Gắn phòng · Loại thanh toán · Trạng thái) · chọn tệp · bảng kiểm lỗi theo số dòng · nút xác nhận nhập — KHÔNG tự thiết kế; mở bởi nút `Nhập Excel` của M1 | ImportTemplate, Import (khai ở `uses` của M1) | mở từ M1 |
| `ServiceTypeDeactivateBulkConfirm` (M6) | `confirm` · `md` | Xác nhận đặt Ngừng sử dụng hàng loạt: MỘT hộp chung nêu tổng số bản ghi đang tham chiếu + số của từng dòng; nút `Xác nhận` / `Từ chối`; Từ chối không ghi gì; chỉ hiện khi tổng > 0 | CountReferencesBatch, BatchDeactivate | mở từ menu hàng loạt của M1 |
| (hộp xoá hàng loạt + kết quả) | hộp của LÕI (`bulkDelete()` / `BulkResultDialog`) | Hộp xác nhận có ô "Tôi hiểu…" + bảng kết quả từng dòng — không tự thiết kế | BatchDelete | mở từ menu hàng loạt của M1 |

**Cột lưới M1:** ô chọn dòng · STT · Mã (đậm, tìm) · Tên (tìm) · Bản chất (pill, ô chọn nhiều) · Gắn phòng (Có / Không) · Loại thanh toán (pill; «—» ở loại Doanh thu) · Trạng thái (icon ✓ / ✗, tìm; chip). Không cột Ngày tạo / Ngày sửa ở lưới (chỉ ở xuất Excel). Trạng thái dùng cột bool chuẩn của khung (`cell: status`, preset `active`: icon ✓ / ✗) như #1–#3 và Zone #8 (điều phối chốt 2026-11-22); F-02-09 M1 viết «pill có viền Sử dụng / Ngừng sử dụng» ⇒ DEVIATION D4 (đổi sang `cell: boolPill` + `onText` / `offText` nếu dev muốn đúng chữ nguồn).

**Bố cục form M2 (bằng lời):** hai khối `kind: form` có tiêu đề (C30: 6 ô ≥ 5 ⇒ chia nhóm). Khối «Bản chất»: hàng một chia hai cột — Bản chất, Gắn phòng; hàng hai — Loại thanh toán (toàn hàng, để ẩn không để lỗ). Khối «Thông tin»: hàng Mã + Tên; hàng Trạng thái (công tắc, bật sẵn). `Lịch sử` ở M1 là nút lõi (popup nhật ký) — không khai.

**Hành vi phụ thuộc của M2 (khung chưa biểu diễn trọn — FE làm theo bảng này):**
| Tình huống | Bản chất | Loại thanh toán | Gắn phòng | Nguồn |
|---|---|---|---|---|
| Thêm, chưa chọn Bản chất | chưa chọn (bắt buộc) | ẩn | chưa chọn (bắt buộc) | R-02-09-8/9 |
| Chọn Thanh toán | Thanh toán | HIỆN, giá trị Thanh toán (0) | điền sẵn Không | R-02-09-9/10 |
| Chọn Doanh thu | Doanh thu | ẨN, xoá giá trị | KHÔNG điền sẵn — phải chọn Có hoặc Không | R-02-09-9/10 |
| Sửa, loại chưa có dịch vụ | đổi tự do, cùng luật trên | như trên | như trên | R-02-09-12 |
| Sửa, loại đã có dịch vụ (đếm > 0) | KHOÁ thật (`disabled`) | KHOÁ (nếu hiện) | KHOÁ | R-02-09-12/13, UI-02-09-4 |

Khi sửa, giao diện gọi `GetById` và `CountReferences/{id}` cùng lúc; tổng > 0 ⇒ khoá ba ô + ghi chú dưới ô «Đã có N dịch vụ thuộc loại này nên không đổi được; muốn đổi hãy tạo loại và dịch vụ mới» `[AI-PROPOSED: cách lấy số đếm — prep-prompt chỉ nói "máy chủ trả luôn số tham chiếu khi mở hộp Sửa"]`. Ghi chú dưới ô Gắn phòng: «Có: mọi giao dịch của loại này phải gắn một phòng. Không: có thể để trống, ví dụ Đặt cọc». Tắt công tắc Trạng thái mà còn dịch vụ đang Sử dụng ⇒ lỗi nêu số dịch vụ dưới công tắc (9.6). Lỗi hiện dưới đúng ô. Lưu xong đóng hộp, nạp lại danh sách (UI-02-09-6).

**Hàng chip trạng thái:** một cột chính = Trạng thái (bit sử dụng / không sử dụng) ⇒ chip CHỌN ĐƠN, kèm số đếm (5.2). Bản chất cũng là cột phân loại nhưng KHÔNG phải trạng thái ⇒ giữ ô lọc cột (chọn nhiều).

**Danh sách (R83):** Excel mặc định "có" ⇒ KHÔNG khai `exclude`; cỡ trang 50 / 100 ở `pageSize` (9.12). Không cần xuất chi tiết (LS6: form chỉ 6 ô, 2 nhóm).

## 📋 Dev verify checklist

- [x] Mục đích section đúng business intent? (dev đã chốt prep-prompt 2026-11-22)
- [x] Vocabulary shorthand đúng? (audit standard · permission standard + Export · volume small nhưng KHÔNG cache vì theo khách sạn)
- [ ] **Tên enum** (D1): chấp nhận `EServiceTypeNature` / `EServiceTypePaymentKind` (R5) thay `EServiceNature` / `EPaymentKind` của enums.md? (Q1)
- [ ] **CountReferences / CountReferencesBatch** (5.7, 5.8): quyền `Index`? Máy chủ có ép xác nhận khi ngừng sử dụng (9.7, 9.15) — mặc định KHÔNG? Thêm `ActiveCount` ngoài "bảng + số lượng"? (Q2, Q3)
- [x] **Cột Trạng thái** hiện icon (như #1–#3, Zone #8 — điều phối chốt 2026-11-22; F-02-09 M1 viết pill ⇒ D4)
- [ ] **Nhập Excel** (5.14): giá trị chữ cột Bản chất / Gắn phòng / Trạng thái; tệp còn dòng lỗi khi xác nhận nhập có bị chặn cả tệp không? (Q5)
- [ ] **Nhật ký lô** (9.16): chấp nhận MỘT dòng tổng kết cho cả lô thay vì từng trường mỗi dòng (D6)?
- [ ] Edge cases ⚠️ Verify: 9.6, 9.10, 9.11, 9.14, 9.15, 9.16, 9.17, 9.18, 9.19

Đã `status: reviewed` (dev chốt 2026-11-22) → chạy `/analyst Module:ServiceType`.
