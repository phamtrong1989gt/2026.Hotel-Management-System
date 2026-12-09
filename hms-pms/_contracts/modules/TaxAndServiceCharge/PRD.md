---
module: TaxAndServiceCharge
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-23
generator: /spec-prep
status: reviewed
---

# PRD — TaxAndServiceCharge (Mức thuế phí)

> Đầu vào: `prep-prompt.md` (DEV CHỐT 2026-11-23, KHÔNG sửa) · chức năng `_architecture/features/F-02-13-thue-va-phi.md` (R-02-13-1…16; khối «Giai đoạn bộ sinh #17») · DDL `_architecture/sql-table/TaxAndServiceCharge.sql` (+ `Hotel.sql` chỉ đọc) · quyết định `A-92` (+ A-87 về thuế suất của Service) · `enums.md` `ETaxServiceChargeType`.
> `status: reviewed` vì dev «hốt hết theo đề xuất» cho mọi điểm của prep-prompt (2026-11-23); điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`.
> Mẫu cùng loại: `Zone` (#8 — danh mục THEO KHÁCH SẠN, list chuẩn đầy đủ + hàng loạt + enum `Type`). KHÁC Zone: KHÔNG `Code` / `Name` (trùng theo CẶP `(Type, Percentage)`); số tham chiếu LUÔN 0 (không có CountReferences / hộp đếm); chặn «MỨC MẶC ĐỊNH của khách sạn» thay chặn «còn con»; miền `Percentage` phụ thuộc `Type`.

## 0. Executive Summary

- **Mục đích module:** danh mục mức thuế và phí dịch vụ của MỘT khách sạn — danh sách chọn nhanh / đầu vào của công thức thuế phí (công thức tính và làm tròn thuộc MOD-08, R-02-13-16). Thuế chỉ 0 / 5 / 8 / 10 (D92); phí dịch vụ 0–100, tối đa 2 chữ số thập phân.
- **Stakeholders:** Quản trị viên (sửa danh mục) · module Khách sạn F-02-01 (`Hotel.DefaultTaxRate` / `DefaultServiceCharge`; K77 tạo ba mức mặc định) · module Dịch vụ F-02-10 (lưu SỐ phần trăm, không khoá ngoại; «Chọn từ danh mục» đọc mức `Status = true`).
- **Giá trị:** danh mục cấu hình theo khách sạn, tách bạch giữa các khách sạn ngay ở máy chủ (A-10, H1); mức đang là mặc định không bị xoá / tắt / đổi nhầm.
- **Độ phức tạp:** Simple về dữ liệu (1 entity, 3 cột nghiệp vụ + `HotelId` + 4 cột kiểm toán, không bảng con) — model + EF + repository ĐÃ CÓ từ #7 / #15, module này THÊM dịch vụ + controller + nhập / xuất + hàng loạt + màn.
- **Rủi ro chính:** (1) nhận ra «mức mặc định» phải so theo cặp `(Type, Percentage)` với `Hotel.Default*` (không khoá ngoại) — hàm thuần có test; (2) lõi `CatalogImportBase.WithDuplicateCheck` chỉ nhận cột chuỗi ⇒ trùng CẶP ở lượt «Kiểm tra» do bộ nhập tự kiểm (GAP G1); (3) nhật ký của thao tác hàng loạt: một dòng tổng kết thay vì từng dòng (decisions #8).
- **Ngoài phạm vi:** hộp mở từ khung dịch vụ + «Chọn nhanh» (bỏ — A-92 mục 1); công thức thuế phí (MOD-08); nới thuế tự do 0–100 (chỉ `Service.TaxRate` tự do — A-87); màn quản lý bộ mức mặc định của hệ thống (R-02-13-12).

## 1. Mục đích

Quản lý mức thuế và phí dịch vụ của khách sạn đang làm việc: thêm / sửa / xoá, ngừng sử dụng, nhập từ Excel, xuất ra Excel và thao tác nhiều dòng một lần. Mỗi mức thuộc đúng MỘT khách sạn; `HotelId` KHÔNG do giao diện gửi — máy chủ suy từ vai trò đang dùng (A-83). Mức đang là mặc định của khách sạn (`Hotel.DefaultTaxRate` / `DefaultServiceCharge`) được đánh dấu «Mặc định của khách sạn» và KHÔNG xoá / ngừng / đổi `Type`, `Percentage` được (R-02-13-10).

Màn hình là MÀN RIÊNG trong menu «Cấu hình khách sạn» (route `tax-and-service-charge`), thay cho hộp mở từ nút «Mức thuế phí» ở khung dịch vụ (dev chốt 2026-11-23, A-92).

## 2. Schema attributes (vocabulary)

```yaml
audit: standard            # CreatedDate, CreatedUser, UpdatedDate, UpdatedUser (R-02-13-13, A-59)
naturalKey: (không có Code / Name)   # duy nhất theo cặp (HotelId, Type, Percentage) — R-02-13-5/6
permission: standard+export  # Index / Edit / Delete + Export; Import dùng Edit (R67); hàng loạt theo quyền hành động đơn
volume: small              # vài mức / khách sạn (≪ 5000) — NHƯNG KHÔNG categoryData sqlCache (entity theo khách sạn, A-84 mục 4)
crud: standard             # + Count (hàng chip) + BatchDelete / BatchActivate / BatchDeactivate + Export + ImportTemplate / Import (KHÔNG CountReferences — số tham chiếu luôn 0)
scope: hotel               # IHotelScoped (HotelId) — repository kế thừa HotelScopedRepository<,> (H1, A-84)
```

**Auto-extras** (từ `vocabulary.crud.autoExtras`): `GetByCode` KHÔNG sinh — bảng không có `Code`; `EditTaxAndServiceChargeStatusCommand` KHÔNG sinh — `Status` là bit bật / tắt đi cùng form sửa (A-60); bật / tắt hàng loạt là `BatchActivate` / `BatchDeactivate` (5.9, 5.10).

## 3. SQL DDL

**Bảng sở hữu:** `TaxAndServiceCharge` · Nguồn DDL: `{app_contracts}/_architecture/sql-table/TaxAndServiceCharge.sql` (bản chép dưới đây chỉ để đọc — nguồn sự thật là tệp bảng, rules.md A3).

```sql
-- 1. TaxAndServiceCharge — Mức thuế / phí dịch vụ (root, THEO KHÁCH SẠN; MOD-02 F13)
CREATE TABLE dbo.TaxAndServiceCharge (
    Id            int             IDENTITY(1,1) NOT NULL,
    HotelId       int             NOT NULL,   -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Type          tinyint         NOT NULL,   -- ETaxServiceChargeType: 0 Tax, 1 ServiceCharge
    Percentage    decimal(5,3)    NOT NULL,   -- Tax chỉ 0, 5, 8, 10 (D92); ServiceCharge 0..100
    Status        bit             NOT NULL CONSTRAINT DF_TaxAndServiceCharge_Status DEFAULT (1),
    CreatedDate   datetime2       NOT NULL,
    CreatedUser   int             NOT NULL,   -- 0 = Hệ thống (A-59)
    UpdatedDate   datetime2       NULL,
    UpdatedUser   int             NULL,
    CONSTRAINT PK_TaxAndServiceCharge PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_TaxAndServiceCharge_Type CHECK (Type IN (0, 1)),
    CONSTRAINT CK_TaxAndServiceCharge_Percentage CHECK ((Type = 0 AND Percentage IN (0, 5, 8, 10)) OR (Type = 1 AND Percentage BETWEEN 0 AND 100))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_TaxAndServiceCharge_HotelId_Type_Percentage ON dbo.TaxAndServiceCharge (HotelId, Type, Percentage);
```

> Chỉ mục duy nhất là chỉ mục THƯỜNG theo bộ ba `(HotelId, Type, Percentage)`, không lọc theo `Status` — nên mức Ngừng sử dụng vẫn giữ chỗ (R-02-13-6). CK của DDL là lưới an toàn: máy chủ vẫn kiểm trước (R-02-13-11).

### Bảng dùng chung

| Entity | Vai trò | Nguồn DDL | Tạo | Dùng để |
|---|---|---|---|---|
| `Hotel` | `(lookup, external)` — chỉ đọc, F-02-01 (module Khách sạn #7) sở hữu | `{app_contracts}/_architecture/sql-table/Hotel.sql` | ĐÃ CÓ (`IHotelRepository`) | đọc `DefaultTaxRate` / `DefaultServiceCharge` của khách sạn đang làm việc để nhận ra mức mặc định (R-02-13-10). |
| `ApplicationUser` | `(lookup, external)` Core | — | không (lõi) | cột kiểm toán `CreatedUser` / `UpdatedUser` — gắn tên qua dịch vụ ánh xạ người dùng của lõi. |

## 4. Entity tree

```
TaxAndServiceCharge (root, IAggregateRoot, IHotelScoped)   — no children (single-entity); module = controller = entity = TaxAndServiceCharge
└── (đọc) Hotel@Main                                       — lookup, external; chỉ đọc DefaultTaxRate / DefaultServiceCharge
```

**Atomic API scopes:**
- Create → INSERT `TaxAndServiceCharge` (+ nhật ký từng trường); `HotelId` do máy chủ gán từ ngữ cảnh
- Edit → UPDATE (+ nhật ký MỘT dòng mỗi trường đổi); mức mặc định của khách sạn: xem 9.6, 9.7
- Delete → DELETE thật một dòng (số tham chiếu luôn 0); mức mặc định bị chặn (9.6); KHÔNG xoá mềm
- BatchDelete → như Delete nhưng TỪNG dòng: dòng là mức mặc định bị loại (DEFAULT_LEVEL_LOCKED), các dòng khác vẫn xoá
- BatchActivate / BatchDeactivate → UPDATE `Status`, `UpdatedDate`, `UpdatedUser` từng dòng; BatchDeactivate: dòng là mức mặc định bị chặn
- Import → INSERT từng dòng hợp lệ của tệp Excel (qua `Create`, cùng guard với hộp Thêm — trong CÙNG phạm vi khách sạn)

## 5. Functions / Endpoints

**Quick nav:** [SearchPaged](#51-searchpaged) · [Count](#52-count) · [GetById](#53-getbyid) · [Create](#54-create) · [Edit](#55-edit) · [Delete](#56-delete) · [BatchDelete](#57-batchdelete) · [BatchActivate](#58-batchactivate) · [BatchDeactivate](#59-batchdeactivate) · [Export](#510-export) · [ImportTemplate](#511-importtemplate) · [Import](#512-import)

Mọi endpoint chỉ xử lý khách sạn đang làm việc (suy từ vai trò — A-83; KHÔNG có tham số `HotelId`). Đơn vị của vai trò chưa gán khách sạn ⇒ máy chủ từ chối cả module (fail-closed của H1) `[AI-PROPOSED: câu chữ do lõi H1 quyết]`. Tổng 12 endpoint (≤ 25, R35).

---

### 5.1 SearchPaged
**`GET /api/main/TaxAndServiceCharge/SearchPaged`** · Permission: Index

**Input fields:**
| Field | Type | Required | Default | Note |
|---|---|---|---|---|
| PageIndex | int | no | 1 | 1-based |
| PageSize | int | no | **50** (R-02-13-15) | tối đa **100** (`listStandard.pageSize`, spec-lint R83 LS8) |
| SortBy / SortType | string | no | `Type` rồi `Percentage` tăng dần (R-02-13-15) | cho phép sắp theo: Id, Type, Percentage, Status, CreatedDate, UpdatedDate |
| Type | list | no | — | lọc theo Loại (Thuế / Phí dịch vụ); rỗng = Tất cả (ô lọc ở tiêu đề cột Loại) |
| Status | bool | no | — | lọc Sử dụng / Ngừng sử dụng (ô lọc ở cột Trạng thái + hàng chip, xem 5.2) |

**Business behavior:**
1. Chỉ trả mức của khách sạn đang làm việc (R-02-13-1).
2. KHÔNG tìm theo mã / tên (bảng không có `Code`, `Name` — R-02-13-5).
3. Mỗi dòng mang `IsHotelDefault` (tính ở máy chủ từ `Hotel.DefaultTaxRate` / `DefaultServiceCharge` — MỘT lần đọc Hotel cho cả trang; R-02-13-10).
4. `SortBy` không hợp lệ ⇒ rơi về mặc định (Type rồi Percentage tăng dần), không báo lỗi.

**Outcomes:** danh sách phân trang kèm tổng số dòng; cột: STT · Loại · Mức (%) · Trạng thái · Ngày tạo · Ngày sửa (F-02-13 «Tác động bảng» — SELECT).

---

### 5.2 Count
**`GET /api/main/TaxAndServiceCharge/Count`** · Permission: Index — hàng chip trạng thái.

Trả «Tất cả» + «Sử dụng» + «Ngừng sử dụng» kèm số đếm (`StatusCountBuilder.BuildBool`), theo bộ lọc Loại hiện tại; cột chip `Status` và phân trang bị bỏ qua (mỗi chip tự đếm nhóm của nó); chỉ đếm mức của khách sạn đang làm việc.

---

### 5.3 GetById
**`GET /api/main/TaxAndServiceCharge/GetById/{id}`** · Permission: Index

Nạp lại bản ghi MỚI NHẤT trước khi mở hộp sửa; không còn ⇒ «Dữ liệu không tồn tại» (NOT_FOUND); bản ghi của khách sạn khác ⇒ 403 (`HotelAccessDeniedException`), KHÔNG trả dữ liệu (R-02-13-1). Mang `IsHotelDefault`.

---

### 5.4 Create
**`POST /api/main/TaxAndServiceCharge/Create`** · Permission: Edit · Body: `CreateTaxAndServiceChargeCommand`

| Field | Type | Required | Default | Note |
|---|---|---|---|---|
| Type | enum? | **có** | — (không mặc định) | 0 = Thuế, 1 = Phí dịch vụ; kiểu nullable + `[Required]` (lessons #13) |
| Percentage | decimal? | **có** | — | miền THEO Type (6); tối đa 2 chữ số thập phân |
| Status | bool | không | **true** (R-02-13-9) | |

**Business behavior (thứ tự kiểm [AI-PROPOSED]):**
1. `Type` ngoài 0..1 ⇒ «Loại không hợp lệ» (TYPE_INVALID, field `Type`) — R-02-13-2.
2. `Percentage` ngoài miền theo `Type` ⇒ TAX_RATE_INVALID «Thuế suất chỉ nhận 0, 5, 8 hoặc 10» / PERCENT_RANGE «Mức phần trăm phải từ 0 đến 100, tối đa 2 chữ số thập phân» (field `Percentage`) — R-02-13-3/4/11.
3. Trùng cặp `(Type, Percentage)` trong khách sạn (kể cả mức Ngừng sử dụng) ⇒ «Mức này đã tồn tại» (DUPLICATE_LEVEL, field `Percentage`) — R-02-13-6.
4. Hợp lệ: ghi bản ghi (`HotelId` do repository có phạm vi gán), điền `CreatedDate` / `CreatedUser` (R-02-13-13), ghi nhật ký MỘT dòng mỗi trường «trường: (trống) → giá trị» cùng giao dịch (R-02-13-14, A-67). Khe hở hai request cùng ghi ⇒ chỉ mục duy nhất chặn ⇒ cùng câu «Mức này đã tồn tại».

**Edge cases:** [9.1](#91-trùng-cặp-type-percentage) · [9.2](#92-miền-mức-theo-loại) · [9.5](#95-khách-sạn-khác--đơn-vị-chưa-gán-khách-sạn)

---

### 5.5 Edit
**`PUT /api/main/TaxAndServiceCharge/Edit`** · Permission: Edit · Body: `EditTaxAndServiceChargeCommand` = `Id` + `Type` + `Percentage` + `Status` (cả ba nullable + `[Required]`, KHÔNG mặc định — lessons #13) + `ExpectedUpdatedDate` (mốc lúc mở hộp = `UpdatedDate ?? CreatedDate`, bắt buộc; A-140 C2).

**Business behavior (thứ tự kiểm [AI-PROPOSED]):** NOT_FOUND (khách sạn khác ⇒ 403) → mốc `ExpectedUpdatedDate` (thiếu ⇒ từ chối; lệch, hoặc người khác ghi chen trước lần lưu ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…», `field = ExpectedUpdatedDate`, KHÔNG ghi — A-140 C2) → định dạng → miền `Type` → miền `Percentage` theo `Type` → (không trường nào đổi ⇒ dừng, trả bản ghi hiện có) → (mức LÀ MẶC ĐỊNH của khách sạn mà đổi `Type` / `Percentage` hoặc `Status` true → false ⇒ DEFAULT_LEVEL_LOCKED, field = trường bị chặn) → trùng cặp LOẠI TRỪ chính bản ghi → ghi. Hai bước sau + ghi chạy TRONG MỘT giao dịch SERIALIZABLE (A-145, dev chốt 2026-12-03 — ảnh hưởng tiền): hàng Hotel vừa đọc bị khoá tới khi commit, và Hotel Edit cũng đọc lại mức trong giao dịch SERIALIZABLE trước khi đặt mặc định ⇒ hai lượt chen nhau thì một bên chờ hoặc là nạn nhân bế tắc 1205 ⇒ «Dữ liệu vừa được người khác đổi cùng lúc…» (`ResponseMessages.ConcurrentWrite`), KHÔNG ghi.
- Không trường nào đổi ⇒ không ghi CSDL / nhật ký, trả bản ghi hiện có.
- Ghi: điền `UpdatedDate` / `UpdatedUser`, nhật ký MỘT dòng «trường: cũ → mới» mỗi trường đổi (Loại · Mức (%) · Trạng thái) cùng giao dịch (R-02-13-14, A-67). `HotelId` KHÔNG đổi.
- Dịch vụ đã dùng mức cũ giữ nguyên số phần trăm đã lưu (R-02-13-8).
- Bật lại `Status` (false → true) của mức mặc định, và Sửa không đổi gì, KHÔNG bị chặn.

**Edge cases:** [9.3](#93-đổi-loại-hoặc-mức-của-mức-đang-sử-dụng) · [9.6](#96-mức-đang-là-mặc-định-của-khách-sạn) · [9.7](#97-ngừng-sử-dụng-mức-mặc-định) · [9.10](#910-sửa-hoặc-xoá-bản-ghi-không-còn)

---

### 5.6 Delete
**`DELETE /api/main/TaxAndServiceCharge/Delete/{id}`** · Permission: Delete

Xoá THẬT một dòng. KHÔNG đếm tham chiếu (luôn 0 — R-02-13-8). Mức LÀ MẶC ĐỊNH của khách sạn ⇒ chặn DEFAULT_LEVEL_LOCKED, không ghi (R-02-13-10). Không còn ⇒ «Dữ liệu không tồn tại»; khách sạn khác ⇒ 403. Nhật ký MỘT dòng «Xóa mức thuế phí: …» cùng giao dịch. Đọc Hotel + xoá trong MỘT giao dịch SERIALIZABLE (A-140 C3); DELETE chạm 0 dòng (concurrency token) ⇒ đọc lại: còn ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…», mất ⇒ «Dữ liệu không tồn tại»; nạn nhân bế tắc 1205 ⇒ ConcurrentWrite, không xoá (A-145).

---

### 5.7 BatchDelete
**`POST /api/main/TaxAndServiceCharge/BatchDelete`** · Permission: Delete · Body: `BatchActionRequest` (`SelectedIds` ≤ 100, `ConfirmIrreversible = true` bắt buộc).

Cùng luật với 5.6 từng dòng (R57): dòng LÀ MỨC MẶC ĐỊNH ⇒ DEFAULT_LEVEL_LOCKED (giữ nguyên), dòng không còn / khách sạn khác ⇒ NOT_FOUND (executor), dòng hợp lệ vẫn xoá. MỘT lần đọc Hotel cho cả lô, TRONG giao dịch xoá của lô (`ValidateInTransaction` ⇒ SERIALIZABLE — A-140 C3). Khách sạn đặt mức mặc định chen giữa KHÔNG lọt nhờ CẢ HAI phía (A-145): lô giữ khoá hàng Hotel vừa đọc tới khi commit, và Hotel Edit kiểm lại «mức còn, đang Sử dụng» TRONG giao dịch SERIALIZABLE của nó ngay trước khi ghi — chen nhau ⇒ một bên chờ hoặc là nạn nhân bế tắc. Lỗi ghi của lô qua `MapFailure = HotelCatalogWriteErrors.MapBatchFailure`: dòng bị người khác sửa giữa lúc nạp và lúc xoá ⇒ cả lô huỷ, lý do ERR-STATE «Dữ liệu đã được người khác thay đổi…»; bế tắc 1205 ⇒ CONCURRENT_WRITE «ghi cùng lúc»; làm lại. Xoá đơn (5.6): đọc Hotel + xoá trong MỘT giao dịch SERIALIZABLE. Nhật ký: xem 9.9.

### 5.8 BatchActivate
**`POST /api/main/TaxAndServiceCharge/BatchActivate`** · Permission: Edit — `Status = true` từng dòng, bỏ qua dòng đã Sử dụng; điền `UpdatedDate` (`CatalogEditStamp.Next(…, ctx.Now)` — LUÔN lớn hơn mốc cũ, A-145) / `UpdatedUser`; không cần xác nhận. Non-atomic: dòng bị người khác sửa chen ⇒ lỗi DÒNG ERR-STATE (`MapBatchFailure`), dòng khác vẫn bật.

### 5.9 BatchDeactivate
**`POST /api/main/TaxAndServiceCharge/BatchDeactivate`** · Permission: Edit — `Status = false` từng dòng, bỏ qua dòng đã Ngừng; dòng LÀ MỨC MẶC ĐỊNH ⇒ DEFAULT_LEVEL_LOCKED (`ValidateInTransaction` gom — đọc Hotel TRONG giao dịch của lô, A-140 C3; các dòng khác vẫn xử lý). Lô ATOMIC (SERIALIZABLE — lõi chỉ cho kiểm trong giao dịch ở lô atomic): lỗi ghi ở một dòng ⇒ cả lô huỷ (người khác sửa chen ⇒ ERR-STATE; bế tắc 1205 ⇒ CONCURRENT_WRITE — `MapBatchFailure`, A-145), làm lại. Mốc mới `CatalogEditStamp.Next(…, ctx.Now)`. KHÔNG hộp xác nhận theo số tham chiếu (luôn 0).

---

### 5.10 Export
**`POST /api/main/TaxAndServiceCharge/Export`** · Permission: **Export** (quyền RIÊNG, R67) · Body: `ExportRequest<TaxAndServiceChargeSearchPagedCommand>`.

Hai chế độ: bộ lọc đang áp (TOÀN BỘ kết quả khớp, theo thứ tự đang sắp) | `SelectedIds` («Xuất đã chọn»); CHỈ mức của khách sạn đang làm việc (Id khách sạn khác ⇒ 403, không sinh tệp). Cột: Loại · Mức (%) · Trạng thái · Ngày tạo · Ngày sửa (`export.json`).

### 5.11 ImportTemplate
**`GET /api/main/TaxAndServiceCharge/ImportTemplate`** · Permission: Edit — tệp mẫu `.xlsx` sinh từ `ImportSpec`: hai cột **Loại** (*) · **Mức (%)** (*).

### 5.12 Import
**`POST /api/main/TaxAndServiceCharge/Import?dryRun={bool}`** · Permission: Edit · multipart `file`.

- `dryRun = true`: kiểm TOÀN BỘ tệp, báo lỗi theo số dòng, KHÔNG ghi — gồm miền Mức theo Loại, trùng cặp với CSDL CỦA KHÁCH SẠN vai trò và trùng giữa các dòng trong tệp (bộ nhập tự kiểm cặp — GAP G1).
- `dryRun = false`: ghi từng dòng hợp lệ qua `Create` (cùng guard, `HotelId` từ vai trò, tệp KHÔNG có cột khách sạn), bỏ qua dòng lỗi; CHỈ THÊM mới. `Status` luôn true (R-02-13-9; không có cột Trạng thái trong tệp).
- Loại nhận tên (`Tax` / `ServiceCharge`), nhãn (`Thuế` / `Phí dịch vụ`) hoặc số 0–1; Mức nhận số (dấu chấm hoặc phẩy thập phân).
- MỘT đường đọc ô cho CẢ hai lượt: «Kiểm tra» và «Nhập» đọc CHỮ của ô bằng cùng bộ chuẩn hoá (bản sao `ExcelImportService.NormalizeNumber`; «5,5» = 5,5 · «5,000» = 5000 ⇒ ngoài miền) nên cho CÙNG kết quả từng dòng trên cùng tệp. Ô có «%» (kể cả ô định dạng Phần trăm, giá trị 0,05 hiện «5%») bị TỪ CHỐI ở cả hai lượt — không đoán ý, không ghi lặng lẽ 0,05%. Dòng trùng dòng phía trên trong tệp báo «Mức này đã tồn tại» ở cả hai lượt.
- **Giới hạn của cách đọc CHỮ:** bộ nhập thấy chữ HIỂN THỊ của ô, không thấy giá trị SỐ (khác bước quy đổi theo kiểu của lõi). Ô SỐ nhỏ hơn 1 định dạng đúng 3 chữ số thập phân (`0.000`) trên máy chủ dấu-phẩy-thập-phân hiện «0,100» và sẽ bị đọc thành 100 ⇒ mọi chữ có DẠNG một dấu «.» / «,» + đúng 3 chữ số (vd «0,100», «5,000», «7,555») bị TỪ CHỐI ở cả hai lượt bằng câu «ô có 3 chữ số thập phân gây nhầm với dấu nghìn — đổi định dạng ô về Chuẩn / tối đa 2 chữ số thập phân» (Mức không cần phân cách nghìn, không quá 2 chữ số thập phân — R-02-13-4). Giải pháp dài hạn (resolver nhận giá trị SỐ của ô) là việc của lõi (backlog.md).

## 6. Validation rules

| Field | Rules | Source |
|---|---|---|
| HotelId | máy chủ gán từ vai trò (A-83) · KHÔNG nhận từ giao diện / tệp nhập · bất biến sau khi tạo · mọi truy vấn lọc theo nó; bản ghi khách sạn khác ⇒ từ chối | R-02-13-1; BR-M02-001/002; A-10, A-83, A-84 |
| Type | bắt buộc · chỉ 0 (Tax) hoặc 1 (ServiceCharge) · KHÔNG mặc định (lệnh nullable + `[Required]`) · máy chủ kiểm miền bằng `Enum.IsDefined` · mức mặc định của khách sạn ⇒ KHÔNG đổi | R-02-13-2, R-02-13-10; BR-M02-085; DDL `CK_TaxAndServiceCharge_Type` |
| Percentage | bắt buộc · số phần trăm (5 = 5%) · **Tax ∈ {0, 5, 8, 10}** (câu «Thuế suất chỉ nhận 0, 5, 8 hoặc 10») · **ServiceCharge ∈ [0, 100], tối đa 2 chữ số thập phân** (câu «Mức phần trăm phải từ 0 đến 100, tối đa 2 chữ số thập phân») · duy nhất theo `(Type, Percentage)` trong khách sạn (câu «Mức này đã tồn tại») · mức mặc định ⇒ KHÔNG đổi | R-02-13-3/4/6/10/11; BR-M02-085/087/151/163; OQ-M02-005/008; DDL `CK_TaxAndServiceCharge_Percentage` |
| Status | bit · mặc định true CHỈ khi thêm (lệnh Sửa không có mặc định) · true → false bị chặn với mức mặc định · Ngừng sử dụng chỉ ẩn mức khỏi danh sách chọn nhanh | R-02-13-8/9/10; BR-M02-009/010/012 |
| CreatedDate / CreatedUser | máy chủ điền khi tạo (kể cả khi nhập Excel); dữ liệu nạp ghi `CreatedUser = 0` | R-02-13-13, A-59 |
| UpdatedDate / UpdatedUser | để trống tới lần sửa đầu; máy chủ điền mỗi lần sửa (kể cả bật / tắt hàng loạt) | R-02-13-13 |

Mã lỗi (REQUIRED, TYPE_INVALID, TAX_RATE_INVALID, PERCENT_RANGE, DUPLICATE_LEVEL, DEFAULT_LEVEL_LOCKED, HOTEL_MISMATCH, NOT_FOUND): tên gợi ý của F-02-13; khung KHÔNG có sổ mã lỗi chuỗi cho module — `APIResponse.ErrorCode` là enum đóng của lõi; FE phân biệt lỗi bằng `Status` + `Message` + `Field` (tên trường gây lỗi). Câu: «Mức này đang là mức thuế mặc định của khách sạn, chọn mức mặc định khác ở tab 1 trước» (hoặc «mức phí dịch vụ mặc định») — theo `Type` của dòng.

## 7. Permission matrix

Tên quyền = `Controller/Action` ở SSO (A-09, R67); mã `M02-F13-VIEW/-ADD/-EDIT/-DELETE` của SRS chỉ là cột truy vết.

| Endpoint | Permission |
|---|---|
| SearchPaged · Count · GetById | `[AuthorizePermission("Index")]` |
| Create · Edit · ImportTemplate · Import · BatchActivate · BatchDeactivate | `[AuthorizePermission("Edit")]` |
| Delete · BatchDelete | `[AuthorizePermission("Delete")]` |
| Export (cả dòng đã chọn) | `[AuthorizePermission("Export")]` |

Quyền cần seed ở SSO (`permission_registry: sso`, `@AppCode = hms`; dev tự chạy): `TaxAndServiceCharge/Index`, `/Edit`, `/Delete`, `/Export`. `Detail` (bộ mặc định của prep-prompt) ĐÃ BỎ 2026-12-03 (A-145): không endpoint nào dùng (danh mục không có màn xem riêng); CSDL SSO đã chạy bản cũ gỡ bằng khối «A-145 — gỡ Detail thừa» cuối script (điều phối chạy). Script `scripts/sql/2026-11-23_sso-075_tax-and-service-charge.sql` (menu «Mức thuế phí» trong nhóm `CHKS`, route `tax-and-service-charge`).

## 8. State machine

_(không có)_ — `Status` là bit phân loại Sử dụng / Ngừng sử dụng, không có chuyển trạng thái ràng buộc (A-60). Bật → tắt bị chặn với mức mặc định (9.7); tắt → bật không điều kiện.

## 9. Edge cases

### 9.1 Trùng cặp (Type, Percentage)
Cùng khách sạn, cùng `Type`, cùng `Percentage` (so số, nên 5 = 5,00) ⇒ «Mức này đã tồn tại» dưới ô Mức, không ghi; tính cả mức Ngừng sử dụng; khi sửa loại trừ chính bản ghi. Khách sạn khác dùng lại cùng cặp được. Khe hở hai request cùng ghi: chỉ mục duy nhất `UX_TaxAndServiceCharge_HotelId_Type_Percentage` chặn, dịch vụ bắt lỗi trùng khoá và trả cùng câu. [OQ-M02-008: giữ mặc định chặn.]

### 9.2 Miền Mức theo Loại
Tax chỉ 0 / 5 / 8 / 10 (không nới tự do — D92, A-92); ServiceCharge 0–100 và không quá 2 chữ số thập phân (5,555 bị từ chối dù cột lưu 3 chữ số — OQ-M02-005 giữ mặc định). Số ngoài miền, âm, hoặc quá 100 đều bị từ chối bằng đúng câu của Loại. Máy chủ kiểm TRƯỚC khi chạm CK của CSDL.

### 9.3 Đổi Loại hoặc Mức của mức đang Sử dụng
Cho phép (dịch vụ đã dùng giữ nguyên số phần trăm đã lưu — R-02-13-8) trừ mức mặc định (9.6). Đổi Loại ở giao diện ⇒ ô Mức làm trống (UI-02-13); máy chủ vẫn kiểm miền theo Loại MỚI.

### 9.4 Mức Ngừng sử dụng
Chỉ ẩn khỏi danh sách chọn nhanh của Dịch vụ (R-02-13-8/9), vẫn hiện ở lưới; bật lại không điều kiện.

### 9.5 Khách sạn khác / đơn vị chưa gán khách sạn
Hàm THEO ID (GetById / Edit / Delete / Export SelectedIds) gặp bản ghi khách sạn khác ⇒ 403 `HOTEL_ACCESS_DENIED`, không trả dữ liệu, không ghi; hàm theo điều kiện chỉ LỌC (không thấy). Đơn vị chưa gán khách sạn ⇒ 400 `HOTEL_NOT_ASSIGNED` (fail-closed). `HotelId` trong thân gửi lên bị bỏ. Giao diện (A-140 C7 / A-145): đổi khách sạn khi màn / hộp đang mở ⇒ lưới bỏ dữ liệu khách sạn cũ và tải lại, lệnh hàng loạt / Lưu / Xoá của lượt cũ KHÔNG gửi (báo «Khách sạn đang làm việc đã đổi…»); làm mới tài khoản cùng khách sạn ⇒ không làm gì.

### 9.6 Mức đang là mặc định của khách sạn
«Mặc định» = mức `Type` Tax có `Percentage` = `Hotel.DefaultTaxRate`, hoặc mức `Type` ServiceCharge có `Percentage` = `Hotel.DefaultServiceCharge`, trong cùng khách sạn (R-02-13-10). KHÔNG xoá, KHÔNG Ngừng sử dụng, KHÔNG đổi `Type` / `Percentage`: máy chủ từ chối, không ghi, báo «Mức này đang là mức thuế mặc định của khách sạn, chọn mức mặc định khác ở tab 1 trước» (hoặc «mức phí dịch vụ mặc định»). Giao diện: ô Loại · Mức · Trạng thái khoá thật + ghi chú, nút Xoá ẩn, pill nhỏ «Mặc định của khách sạn» ở dòng (prep-prompt mục 3, 4). Hotel mặc định trống (`null`) ⇒ không có mức mặc định loại đó.

### 9.7 Ngừng sử dụng mức mặc định
Chặn như 9.6 (Edit true → false, BatchDeactivate). Bật lại mức mặc định đang Ngừng (trường hợp dữ liệu cũ) được phép Ở MÁY CHỦ (Edit false → true, BatchActivate). Giao diện HIỆN TẠI: hộp Sửa của mức mặc định đang Ngừng vẫn khoá cả ba ô và ẩn nút Lưu (như mức mặc định đang Sử dụng; ghi chú nêu đúng «đang Ngừng sử dụng») ⇒ muốn bật lại phải dùng «Đặt Sử dụng» hàng loạt ở danh sách — `[NEEDS CONFIRMATION: có mở khoá riêng ô Trạng thái ở hộp Sửa không — decisions #24, mặc định: không]`.

### 9.8 Số tham chiếu luôn 0
Không có khoá ngoại tới bảng này; `Service.TaxRate` / `ServiceCharge` lưu SỐ phần trăm (R-02-13-7) ⇒ xoá tự do sau hộp xác nhận thường, KHÔNG hộp đếm B24, KHÔNG `CountReferences`. Hộp xác nhận nêu «Dịch vụ đã dùng mức này giữ nguyên số phần trăm đã lưu».

### 9.9 Nhật ký của thao tác hàng loạt
Executor lõi ghi MỘT dòng tổng kết cho cả lô (cấm `AddLogAsync` trong từng dòng); nguồn đòi từng dòng như thao tác đơn (A-67) ⇒ `[NEEDS CONFIRMATION]` decisions #8 (cùng Zone #10).

### 9.10 Sửa hoặc xoá bản ghi không còn
«Dữ liệu không tồn tại» (NOT_FOUND). Sửa: hàng bị đổi / xoá giữa lúc nạp và lúc lưu ⇒ concurrency token ⇒ ERR-STATE (`field = ExpectedUpdatedDate`, giao diện nạp lại — bản đã xoá thì GetById báo NOT_FOUND). Xoá: DELETE chạm 0 dòng ⇒ đọc lại: còn ⇒ ERR-STATE, mất ⇒ NOT_FOUND (A-145).

### 9.11 Cỡ trang mặc định 50, tối đa 100
`PageSize` không gửi / ≤ 0 ⇒ 50; vượt 100 ⇒ cắt về 100 (R-02-13-15; `ListStandard.ClampPageSize`).

### 9.12 Xuất Excel theo bộ lọc và theo dòng đã chọn / Nhập Excel trong phạm vi khách sạn
Xuất: tệp chỉ chứa mức của khách sạn đang làm việc (cả hai chế độ). Nhập: `HotelId` = khách sạn của vai trò, tệp không có cột khách sạn; lượt «Kiểm tra» báo trùng theo khách sạn của vai trò, không báo trùng với khách sạn khác (test).

### 9.13 Không có dữ liệu khởi tạo
Ba mức mặc định (thuế 8, thuế 10, phí dịch vụ 5) do K77 tạo cùng khách sạn (R-02-13-12) — module này không seed. Khách sạn chưa có dòng nào ⇒ «Chưa có mức thuế phí».

## 10. Notes

- **Nguồn quy tắc:** `F-02-13-thue-va-phi.md` R-02-13-1…16 (dẫn BR-M02-xxx ở cột nguồn từng dòng §6 / §9). R-02-13-16 (công thức thuộc MOD-08) KHÔNG làm ở đây.
- **DEV CHỐT 2026-11-23 (khác tệp chức năng, A-92):** (1) MÀN RIÊNG route `tax-and-service-charge` thay hộp mở từ khung dịch vụ, bỏ «Chọn nhanh»; (2) GIỮ thuế 0 / 5 / 8 / 10 và phí 0–100 ≤ 2 thập phân, KHÔNG nới thuế tự do; (3) danh sách chuẩn ĐẦY ĐỦ (Xuất · Nhập · hàng loạt), số tham chiếu luôn 0 ⇒ xoá xác nhận thường; mức mặc định khoá + hàm thuần nhận ra có test; (4) không tìm mã / tên, lọc Loại + Trạng thái, sắp Loại rồi Mức, pill «Mặc định của khách sạn»; (5) mọi màn đơn giản, KHÔNG nợ UI/UX.
- **THEO KHÁCH SẠN (H1):** entity có `HotelId` ⇒ `IHotelScoped`, repository `HotelScopedRepository<,>` (ĐÃ CÓ; đường ghi hẹp K77 — H1b — giữ nguyên, KHÔNG đụng); KHÔNG `[CategorySql]`; KHÔNG `UpdateWhereAsync` / `ExecuteUpdate`; dịch vụ KHÔNG tiêm `IPmsDbContext`.
- **Hàm thuần có test:** `TaxAndServiceChargeRules.ValidatePercentage(type, percentage)` (miền theo Loại), `IsHotelDefault(type, percentage, defaultTax, defaultServiceCharge)` (nhận ra mức mặc định), `DefaultLockedMessage(type)`.
- **Phát sự kiện:** KHÔNG. **Cache danh mục:** KHÔNG (entity theo khách sạn).
- **Quyền SSO & script SQL:** seed quyền là việc chạy tay của dev; KHÔNG chạy SQL khi chưa duyệt. KHÔNG script dữ liệu khởi tạo.
- **Nhật ký:** một dòng `adm.Log` cho mỗi trường đổi, dạng «trường: cũ → mới» (A-67), `DepartmentId` = khách sạn; thêm, sửa, xoá, nhập đều ghi cùng giao dịch (R-02-13-14); thao tác hàng loạt: xem 9.9.
- **Collation:** đề xuất `Vietnamese_100_CI_AS` (A-60 ◐) — không ảnh hưởng bảng này (không cột chuỗi).

## 11. CategoryData

- **Enums:** `TaxServiceChargeTypes` ← `ETaxServiceChargeType` (`byte`: 0 Tax · 1 ServiceCharge; nhãn: Thuế · Phí dịch vụ) — nuôi ô lọc Loại ở tiêu đề cột, pill cột Loại và ô chọn Loại ở hộp Thêm / Sửa. Cần `[CategoryEnum]` + `[Display(Name)]` ở enum (THÊM ở bước BE — enum đã có từ #7 nhưng chưa có nhãn).
- **sqlCache:** _(không có)_ — entity theo khách sạn KHÔNG được `[CategorySql]` / `ICategoryCacheService` (A-84 mục 4).

## 12. Screen inventory

**3 màn** (đã `[dev duyệt 2026-11-21]` + khác biệt chốt 2026-11-23): 2 màn top-level + 1 hộp xác nhận bespoke (extraScreens, STUB); hộp Nhập Excel và hộp xoá hàng loạt là hộp của LÕI (không khai thành màn).

| Màn hình | Loại | Chức năng | API dùng | Quan hệ |
|---|---|---|---|---|
| `TaxAndServiceChargeList` (T1) | `list` | Danh sách phân trang 50 dòng (tối đa 100); ô chọn dòng đầu tiên (chỉ trang hiện tại); lọc ở tiêu đề cột Loại và Trạng thái; hàng chip trạng thái (Tất cả · Sử dụng · Ngừng sử dụng, kèm số đếm); pill «Mặc định của khách sạn»; nút trang Thêm mới · Xuất Excel · Nhập Excel · Lịch sử; menu hàng loạt (Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt) | SearchPaged, Count, Export, ImportTemplate, Import, BatchDelete, BatchActivate, BatchDeactivate | mở `TaxAndServiceChargeForm` |
| `TaxAndServiceChargeForm` (T2) | `form-dialog` · dual · `md` | Thêm / sửa. Loại* (ô chọn Thuế / Phí dịch vụ) · Mức (%)* (Thuế ⇒ ô chọn 0 · 5 · 8 · 10; Phí dịch vụ ⇒ ô số 0–100) · Trạng thái (công tắc, bật sẵn). Đổi Loại ⇒ ô Mức làm trống. Mức mặc định ⇒ ba ô khoá + ghi chú, nút Xoá ẨN và nút Lưu ẨN (chỉ còn Đóng — không còn gì sửa được). Chưa chọn Loại ⇒ ô Mức khoá [AI-PROPOSED]. Nút Lưu · Đóng · Xoá (chỉ khi sửa, mức thường) | GetById, Create, Edit, Delete | từ T1; mở `TaxAndServiceChargeDeleteConfirm` |
| `TaxAndServiceChargeDeleteConfirm` (T3) | `confirm` · `sm` | «Xoá mức thuế phí?» + «Dịch vụ đã dùng mức này giữ nguyên số phần trăm đã lưu»; xác nhận thường (số tham chiếu luôn 0) | Delete | từ T2 |
| (T4) Nhập Excel | hộp nhập của LÕI (`GImportDialog`) | Tải tệp mẫu (Loại · Mức (%)) · chọn tệp · bảng kiểm lỗi theo số dòng · nút xác nhận nhập — KHÔNG tự thiết kế | ImportTemplate, Import (khai ở `uses` của T1) | mở từ nút `Nhập Excel` của T1 |
| (hộp xoá hàng loạt + kết quả) | hộp của LÕI (`bulkDelete()` / `BulkResultDialog`) | Hộp xác nhận có ô «Tôi hiểu…» + bảng kết quả từng dòng — không tự thiết kế | BatchDelete | mở từ menu hàng loạt của T1 |

**Bố cục form (bằng lời):** ba ô xếp dọc — Loại (ô chọn), Mức (%) (ô số HOẶC ô chọn tuỳ Loại — FE dựng tay), Trạng thái (công tắc) — MỘT khối `kind: form` không tiêu đề nhóm (3 ô < 5 ⇒ luật chia nhóm C30 KHÔNG áp dụng; T2 đơn giản ⇒ KHÔNG nợ UI/UX).

**Cột lưới T1:** ô chọn dòng · STT · Loại (pill; lọc chọn) · Mức (%) (+ pill «Mặc định của khách sạn») · Trạng thái (lọc; chip) · Ngày tạo · Ngày sửa. Hàng chip: MỘT cột chính = Trạng thái (chọn đơn, kèm số đếm); Loại là phân loại (không phải trạng thái) nên không phải cột chip — ghi lý do để C38 không đòi chip thứ hai.

**Danh sách (R83):** Excel mặc định «có» ⇒ KHÔNG khai `exclude`; cỡ trang 50 / 100 ở `pageSize` (9.11).

## 📋 Dev verify checklist

- [x] Mục đích section đúng business intent? (dev đã chốt prep-prompt 2026-11-23)
- [x] Vocabulary shorthand đúng? (audit standard · permission standard + Export · volume small · scope hotel)
- [ ] **Nhật ký lô** (9.9): chấp nhận MỘT dòng tổng kết cho cả lô thay vì từng dòng (decisions #8)?
- [ ] **Nhập Excel** (5.12, 9.12): lượt «Kiểm tra» tự báo trùng cặp (GAP G1) — chấp nhận RD-76-OPTOUT + bộ nhập tự kiểm?
- [ ] **Câu «tab 1»** của DEFAULT_LEVEL_LOCKED (9.6): giữ nguyên chữ SRS (hộp khách sạn có tab 1 «Thông tin chung» — đúng) — chấp nhận?
- [ ] **Cột Trạng thái** hiện icon (như Zone — đang dùng) hay pill chữ?
- [ ] Edge cases ⚠️ Verify: 9.1, 9.2, 9.5, 9.6, 9.7, 9.9, 9.12
- [ ] CategoryData: chỉ enum `TaxServiceChargeTypes` — không sqlCache (H1)?

Đã `status: reviewed` (dev chốt 2026-11-23) → chạy `/analyst Module:TaxAndServiceCharge`.
