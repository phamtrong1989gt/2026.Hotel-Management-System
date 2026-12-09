---
module: Warehouse
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-22
generator: /spec-prep
status: reviewed
---

# PRD — Warehouse (Danh mục kho)

> Đầu vào: `prep-prompt.md` (dev chốt 2026-11-22, KHÔNG sửa) · chức năng `_architecture/features/F-02-16-danh-muc-kho.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M4; R-02-16-1…19) · DDL `_architecture/sql-table/Warehouse.sql` (+ `Service.sql`, `StockCount.sql`, `StockMovement.sql`, `StockTransfer.sql`, `TransactionItem.sql` chỉ đọc) · `_plan/prompts/14-Warehouse.md` · `MODULES.md` §9.14 · `_architecture/_session/conventions.md` §3 (H1: A-83, A-84, A-86).
> `status: reviewed` vì dev đã chốt prep-prompt (2026-11-22: «Đồng ý và ko có xuất nhập excel»); điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`.
> Mẫu cùng khuôn đã sinh để đối chiếu cấu trúc: `Zone` (#8), `RoomType` (#10), `ServiceType` (#13). KHÁC các mẫu đó: (1) KHÔNG Xuất / Nhập Excel (dev chốt) nhưng GIỮ ô chọn dòng + hàng loạt; (2) cột trạng thái tên `IsActive` (không `Status`); (3) có một bản ghi ĐẶC BIỆT là Kho chính (`KHO_CHINH`: khoá Mã, không ngừng, không xoá, do K77 của Hotel #7 tạo); (4) NĂM bảng chi-doc (`Service`, `TransactionItem`, `StockMovement`, `StockCount`, `StockTransfer` — bảng cuối có HAI cột kho); (5) không enum.

## 0. Executive Summary

- **Mục đích module:** danh mục kho của MỘT khách sạn (Kho chính, kho quầy bar, kho tầng). Chức năng chỉ giữ danh mục kho; tồn, biến động, kiểm kê và chuyển kho thuộc MOD-12 (F-02-16 «Mục tiêu», R-02-16-15). `Service.WarehouseId` (kho xuất của dịch vụ) và các bảng MOD-08 / MOD-12 tham chiếu kho theo `Id`.
- **Stakeholders:** Quản lý kho (sửa danh mục) · module Dịch vụ F-02-10 (#15, ô chọn kho xuất) · MOD-08 Giao dịch (chép `TransactionItem.WarehouseId`) · MOD-12 Kho (biến động, kiểm kê, chuyển kho) · module Hotel #7 (K77 tạo Kho chính cùng khách sạn).
- **Giá trị:** danh mục cấu hình theo khách sạn, tách bạch giữa các khách sạn ngay ở máy chủ (A-10, H1); bảo đảm mỗi khách sạn luôn còn đúng một Kho chính đang Sử dụng (R-02-16-8) và không ngừng / xoá được kho còn đang được tham chiếu.
- **Độ phức tạp:** Simple về dữ liệu (1 entity, 2 cột nghiệp vụ + cờ `IsActive` + `HotelId` + 4 cột kiểm toán, không bảng con, không enum) — nhưng nhiều luật chặn: Kho chính (3 luật), kho xuất của dịch vụ đang dùng (≤ 10 mã), đếm DC-12 trên NĂM bảng, và hàng loạt có dòng bị chặn.
- **Rủi ro chính:** (1) cột trạng thái tên `IsActive` — khung mặc định giả định `Status`: bộ đặt sẵn `Activate / Deactivate` không dùng được ⇒ hàng loạt khai tầng 3 (GAP G2); (2) danh sách tham chiếu logic (DC-12) chưa chốt nơi giữ — QP-5 `[NEEDS CONFIRMATION: QP-5]`; (3) bốn bảng (`StockCount`, `StockMovement`, `StockTransfer`, `TransactionItem`) CHƯA có model / repository — chuỗi Warehouse TẠO (chỉ để đếm); (4) khoá ô theo dữ liệu dòng (Kho chính) chưa có khoá trong SLS ⇒ FE dựng tay (GAP G3); (5) nhật ký hàng loạt: nguồn đòi từng dòng, khung ghi MỘT dòng tổng kết (xem 9.18).
- **Ngoài phạm vi:** Xuất / Nhập Excel (dev chốt 2026-11-22); hộp «Danh mục kho» nhúng ở tab 7 của hộp khách sạn (làm ở «phần 2» của Hotel #7); ô chọn kho cho Dịch vụ / MOD-08 / MOD-12 (VW-07, R-02-16-16 — việc của module dùng); tạo Kho chính cùng khách sạn (K77, R-02-16-6) và dự phòng tạo Kho chính khi lưu sản phẩm (R-02-16-7 — module Sản phẩm); ghi `StockMovement` / `StockCount` / `StockTransfer` / `TransactionItem`, tính tồn, phát sự kiện (R-02-16-15: KHÔNG).

## 1. Mục đích

Quản lý kho của khách sạn đang làm việc: thêm / sửa / xoá, ngừng sử dụng và bật lại, thao tác nhiều dòng một lần (Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt). Mỗi kho thuộc đúng MỘT khách sạn; `HotelId` KHÔNG do giao diện gửi — máy chủ suy từ vai trò đang dùng (A-83) và ghi lúc tạo, bất biến sau đó (R-02-16-1). Các bảng khác tham chiếu kho bằng `Id` (không khoá ngoại vật lý — A-60), nên đổi Mã hay Tên của kho thường không làm vỡ tham chiếu (R-02-16-9).

Màn hình là MÀN RIÊNG trong menu «Cấu hình khách sạn» (route `warehouse`), M1 là MÀN LƯỚI — KHÔNG phải hộp `dialog-lg` mở từ nút «Danh mục kho» ở tab 7 như UI-02-16-1 (dev chốt 2026-11-22; hộp nhúng làm ở «phần 2» của Hotel #7).

## 2. Schema attributes (vocabulary)

```yaml
audit: standard            # CreatedDate, CreatedUser, UpdatedDate, UpdatedUser (R-02-16-17, A-59)
naturalKey: (không dùng shorthand Code)   # Code SỬA ĐƯỢC ở kho thường, KHOÁ ở Kho chính (KHO_CHINH) → xem §10
permission: standard       # Index / Edit / Delete; KHÔNG Export (dev chốt: không Xuất Excel); hàng loạt theo quyền hành động đơn
volume: small              # vài kho / khách sạn (≪ 5000) — KHÔNG categoryData (entity theo khách sạn, A-84 mục 4)
crud: standard             # + Count (hàng chip) + CountReferences / CountReferencesBatch + BatchDelete / BatchActivate / BatchDeactivate; KHÔNG Export / ImportTemplate / Import
scope: hotel               # IHotelScoped (HotelId) — repository kế thừa HotelScopedRepository<,> (H1, A-84)
```

**Auto-extras** (từ `vocabulary.crud.autoExtras`): `GetByCode` KHÔNG sinh — module khác tham chiếu theo `Id`, không tra theo `Code` `[AI-PROPOSED]` (Kho chính được nhận bằng mã `KHO_CHINH` ở module dùng, không qua endpoint của module này); `EditWarehouseIsActiveCommand` KHÔNG sinh — `IsActive` là cờ bật / tắt đi cùng form sửa; bật / tắt hàng loạt là `BatchActivate` / `BatchDeactivate` (5.9, 5.10).

## 3. SQL DDL

**Bảng sở hữu:** `Warehouse` · Nguồn DDL: `{app_contracts}/_architecture/sql-table/Warehouse.sql` (bản chép dưới đây chỉ để đọc — nguồn sự thật là tệp bảng, rules.md A3).

```sql
-- ────────────────────────────────────────────────────────────────────────────
-- 1. Warehouse — Danh mục kho (root, THEO KHÁCH SẠN; MOD-02 F16)
-- ────────────────────────────────────────────────────────────────────────────
CREATE TABLE dbo.Warehouse (
    Id            int            IDENTITY(1,1) NOT NULL,
    HotelId       int            NOT NULL,   -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code          nvarchar(50)   NOT NULL,   -- KHO_CHINH = Kho chính (dành riêng)
    Name          nvarchar(200)  NOT NULL,
    IsActive      bit            NOT NULL CONSTRAINT DF_Warehouse_IsActive DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (A-59)
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_Warehouse PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Warehouse_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Warehouse_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name)))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Warehouse_HotelId_Code ON dbo.Warehouse (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Warehouse_HotelId_Name ON dbo.Warehouse (HotelId, Name);
```

> Hai chỉ mục duy nhất là chỉ mục THƯỜNG theo cặp `(HotelId, …)`, không lọc theo `IsActive`; so hoa thường theo collation CSDL (A-60) — nên "kho_chinh" trùng "KHO_CHINH" TRONG CÙNG khách sạn và kho Ngừng sử dụng vẫn giữ chỗ (R-02-16-3, R-02-16-4). Khách sạn khác dùng lại cùng Mã / Tên được (ví dụ `KHO_CHINH`). Cột trạng thái là `IsActive` (R-02-16-10 — «thay cho `Status` theo hợp đồng»), KHÔNG phải `Status`.

### Bảng dùng chung (tự tạo nếu thiếu)

| Entity | Vai trò | Nguồn DDL | Tạo | Dùng để |
|---|---|---|---|---|
| `Warehouse` | `(chính, OWNED)` — F-02-16 sở hữu | `{app_contracts}/_architecture/sql-table/Warehouse.sql` | KHÔNG tạo — model + EF + repository ĐÃ CÓ (Hotel #7 tạo cho K77 «Kho chính»; entity-reuse-check 2026-11-22: ĐỦ) ⇒ DÙNG NGUYÊN, KHÔNG ghi đè; chỉ THÊM dịch vụ / controller / DTO / test | Root của module. `IHotelScoped`, `IWarehouseRepository` kế thừa `HotelScopedRepository<,>` (đã bật đường ghi hẹp H1b cho K77 — không đổi). |
| `Service` | `(lookup, external)` — chỉ đọc, F-02-10 (module #15) sở hữu | `{app_contracts}/_architecture/sql-table/Service.sql` | KHÔNG tạo — model + repository ĐÃ CÓ (ServiceType #13 đã thêm `CountByServiceTypeAsync`) ⇒ dùng nguyên; THÊM chỉ hàm đọc (xem dưới) | ĐẾM `Service.WarehouseId` (DC-12; có `IX_Service_WarehouseId`) và nêu ≤ 10 mã dịch vụ đang `Status` true dùng kho làm kho xuất (chặn Ngừng sử dụng, R-02-16-11). Hiện CHƯA `IHotelScoped` (nợ H1 — chuyển khi #15 sinh); đếm theo `WarehouseId` (Id duy nhất toàn bảng) và chỉ chạy SAU khi kho đã nạp qua repository có phạm vi ⇒ không lẫn khách sạn. |
| `StockCount` | `(lookup, external)` — chỉ đọc, MOD-12 sở hữu | `{app_contracts}/_architecture/sql-table/StockCount.sql` | model + repository (B2; hiện CHƯA có) | ĐẾM phiếu kiểm kê theo `WarehouseId` (DC-12; có `IX_StockCount_WarehouseId`). Có `HotelId` ⇒ cài `IHotelScoped`, repository kế thừa `HotelScopedRepository<,>`. KHÔNG controller / dịch vụ / DTO; KHÔNG dán DDL vào PRD; KHÔNG sửa DDL. |
| `StockMovement` | `(lookup, external)` — chỉ đọc, MOD-12 sở hữu | `{app_contracts}/_architecture/sql-table/StockMovement.sql` | model + repository (B2; hiện CHƯA có) | ĐẾM dòng biến động kho theo `WarehouseId` (DC-12; có `IX_StockMovement_WarehouseId`). Như `StockCount`. |
| `StockTransfer` | `(lookup, external)` — chỉ đọc, MOD-12 sở hữu | `{app_contracts}/_architecture/sql-table/StockTransfer.sql` | model + repository (B2; hiện CHƯA có) | ĐẾM phiếu chuyển kho mà kho này là kho nguồn HOẶC kho đích: `FromWarehouseId` = id **hoặc** `ToWarehouseId` = id (DC-12; có `IX_StockTransfer_FromWarehouseId`, `IX_StockTransfer_ToWarehouseId`; CHECK `FromWarehouseId <> ToWarehouseId` ⇒ một phiếu không đếm hai lần). Như `StockCount`. |
| `TransactionItem` | `(lookup, external)` — chỉ đọc, MOD-08 sở hữu | `{app_contracts}/_architecture/sql-table/TransactionItem.sql` | model + repository (B2; hiện CHƯA có) | ĐẾM dòng chi tiết giao dịch theo `WarehouseId` (DC-12; có `IX_TransactionItem_WarehouseId`; `WarehouseId` cho phép NULL — NULL không tính). Như `StockCount`. |
| `ApplicationUser` | `(lookup, external)` Core | — | không (lõi) | cột kiểm toán `CreatedUser` / `UpdatedUser` — gắn tên qua dịch vụ ánh xạ người dùng của lõi. |

**Hàm đọc THÊM vào `IServiceRepository` / `ServiceRepository`** `[điều phối chốt 2026-11-22; chỉ THÊM, không đổi thành viên khác]`: (a) `CountByWarehouseAsync(warehouseIds)` — MỘT `GROUP BY WarehouseId` trả (tổng, đang Sử dụng `Status` = true) theo từng kho, cho cả một dòng lẫn lô; (b) hàm lấy ≤ 10 mã dịch vụ đang `Status` true có `WarehouseId` = kho (sắp theo `Code`) kèm tổng số đang Sử dụng. Viết lại bằng `ScopedQueryAsync` khi #15 Service thành `IHotelScoped`.

## 4. Entity tree

```
Warehouse (root, IAggregateRoot, IHotelScoped)       — no children (single-entity); module = controller = entity = Warehouse
├── (đọc) Service@Main                               — lookup, external; chỉ đếm Service.WarehouseId (+ mã dịch vụ đang dùng làm kho xuất)
├── (đọc) StockCount@Main                            — lookup, external, IHotelScoped; chỉ đếm StockCount.WarehouseId
├── (đọc) StockMovement@Main                         — lookup, external, IHotelScoped; chỉ đếm StockMovement.WarehouseId
├── (đọc) StockTransfer@Main                         — lookup, external, IHotelScoped; chỉ đếm StockTransfer.FromWarehouseId / ToWarehouseId
└── (đọc) TransactionItem@Main                       — lookup, external, IHotelScoped; chỉ đếm TransactionItem.WarehouseId
```

**Atomic API scopes:**
- Create → INSERT `Warehouse` (+ nhật ký từng trường); `HotelId` do máy chủ gán từ ngữ cảnh. KHÔNG tạo được Kho chính (K77 làm).
- Edit → UPDATE `Warehouse` (+ nhật ký MỘT dòng mỗi trường đổi); Kho chính: khoá `Code`, không tắt `IsActive` (9.6); `IsActive` true → false: xem 9.7, 9.8.
- Delete → REJECT khi là Kho chính hoặc còn bảng tham chiếu (đếm ở dịch vụ, KHÔNG có FK / DB cascade); ngược lại DELETE thật một dòng (R-02-16-14).
- BatchDelete → như Delete nhưng TỪNG dòng: Kho chính bị loại, dòng còn tham chiếu bị loại (IN_USE), dòng khác vẫn xoá.
- BatchActivate / BatchDeactivate → UPDATE `IsActive`, `UpdatedDate`, `UpdatedUser` từng dòng; BatchDeactivate: dòng Kho chính hoặc kho xuất của dịch vụ đang Sử dụng bị chặn.

## 5. Functions / Endpoints

**Quick nav:** SearchPaged · Count · GetById · Create · Edit · Delete · CountReferences ⭐ · CountReferencesBatch ⭐ · BatchDelete ⭐ · BatchActivate · BatchDeactivate ⭐ (11 action; KHÔNG Export / ImportTemplate / Import — dev chốt 2026-11-22)

Mọi endpoint chỉ xử lý khách sạn đang làm việc (suy từ vai trò — A-83; KHÔNG có tham số `HotelId`). Đơn vị của vai trò chưa gán khách sạn ⇒ máy chủ từ chối cả module (fail-closed của H1) `[AI-PROPOSED: câu chữ do lõi H1 quyết]`.

---

### 5.1 SearchPaged
**`GET /api/main/Warehouse/SearchPaged`** · Permission: Index

**Input fields:**
| Field | Type | Required | Default | Note |
|---|---|---|---|---|
| PageIndex | int | no | 1 | 1-based |
| PageSize | int | no | **50** (R-02-16-19) | tối đa **100** (`listStandard.pageSize`, spec-lint R83 LS8) — xem 9.16 |
| SortBy / SortType | string | no | `Code` / tăng dần (R-02-16-19) | cho phép sắp theo: Id, Code, Name, IsActive, CreatedDate, UpdatedDate |
| Code | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Mã) |
| Name | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Tên) |
| IsActive | bool | no | — | lọc Sử dụng / Ngừng sử dụng (ô tìm ở cột Trạng thái + hàng chip, xem 5.2) |

**Business behavior — Filter:**
1. Tìm theo Mã (chứa chuỗi, không phân biệt hoa thường).
2. Tìm theo Tên (chứa chuỗi, không phân biệt hoa thường).
3. Lọc theo Trạng thái (một giá trị: Sử dụng hoặc Ngừng sử dụng; bỏ trống = Tất cả) — tham số lọc tên `IsActive`.
4. KHÔNG có ô tìm nhanh riêng ngoài lưới (UI-02-16-5, luật L4); "tìm theo `Code` hoặc `Name`" của luồng Xem vẫn làm được bằng hai ô ở tiêu đề cột.
5. Chỉ trả kho của khách sạn đang làm việc (R-02-16-1).

**Business behavior — Sort:** mặc định `Code` tăng dần (R-02-16-19); `SortBy` không hợp lệ ⇒ rơi về mặc định, không báo lỗi.

**Outcomes:**
- Trả danh sách phân trang kèm tổng số dòng và thông tin trang.
- Cột hiển thị: STT · Mã (kho `KHO_CHINH` kèm pill «Kho mặc định») · Tên · Trạng thái · Ngày tạo · Ngày sửa (F-02-16, bảng Tác động bảng — SELECT).
- Danh sách không bao giờ trống khi khách sạn đã có Kho chính (K77); rỗng do lọc ⇒ câu riêng + «Xóa bộ lọc».

**Edge cases:** 9.5 · 9.16

---

### 5.2 Count
**`GET /api/main/Warehouse/Count`** · Permission: Index

**Why exist:** hàng chip trạng thái «Tất cả · Sử dụng · Ngừng sử dụng» kèm số đếm ở đầu danh sách (M1) — số bản ghi theo từng giá trị `IsActive`.

**Input fields:** cùng bộ lọc với SearchPaged, TRỪ cột Trạng thái (`IsActive` — chính cột chip) và phân trang.

**Business behavior:**
1. Áp bộ lọc Mã / Tên đang có (nếu người dùng đã gõ ở tiêu đề cột).
2. Đếm số bản ghi theo Sử dụng, Ngừng sử dụng TRONG khách sạn đang làm việc; «Tất cả» = tổng hai nhóm. Cột chip là cờ bool tên `IsActive` ⇒ khoá đếm `x => x.IsActive` (KHÔNG phải GAP: `generate-module` Rule 16 «kể cả cột không tên `Status`»; `x.Status` trong khung chỉ là ví dụ).

**Outcomes:** trả hai số đếm (Sử dụng, Ngừng sử dụng) + tổng.

---

### 5.3 GetById
**`GET /api/main/Warehouse/GetById/{id}`** · Permission: Index

**Input fields:** `id` (int, bắt buộc).

**Business behavior:** nạp lại bản ghi MỚI NHẤT theo Id trước khi mở hộp sửa (F-02-16 — luồng Sửa bước 1).

**Outcomes:**
- Có bản ghi → trả đủ Mã, Tên, Trạng thái (`IsActive`), các cột kiểm toán.
- Không còn bản ghi → báo "Dữ liệu không tồn tại" (NOT_FOUND).
- Bản ghi thuộc khách sạn KHÁC → từ chối ở máy chủ, không trả dữ liệu (R-02-16-1, HOTEL_MISMATCH; kể cả gọi thẳng API).

**Edge cases:** 9.5 · 9.11

---

### 5.4 Create
**`POST /api/main/Warehouse/Create`** · Permission: Edit

**Input fields:**
| Field | Type | Required | Validation | Nguồn |
|---|---|---|---|---|
| Code | string | yes | bỏ khoảng trắng đầu / cuối rồi mới kiểm; ≤ 50; duy nhất theo khách sạn; KHÔNG được là `KHO_CHINH` (không phân biệt hoa thường) | R-02-16-2, R-02-16-3, R-02-16-4, R-02-16-5; BR-M02-170, BR-M02-005 |
| Name | string | yes | bỏ khoảng trắng đầu / cuối; ≤ **200** (tính sau khi bỏ khoảng trắng); duy nhất theo khách sạn | R-02-16-2, R-02-16-3, R-02-16-4; BR-M02-170, BR-M02-006 |
| IsActive | bool | no | mặc định bật (Sử dụng) | R-02-16-10; BR-M02-009 |

**Business behavior:**
1. Bỏ khoảng trắng đầu / cuối của Mã và Tên, rồi kiểm bắt buộc, độ dài (kiểm ở máy chủ, kể cả gọi thẳng API).
2. Kiểm trùng Mã rồi trùng Tên với MỌI kho CỦA KHÁCH SẠN ĐANG LÀM VIỆC, kể cả kho Ngừng sử dụng, không phân biệt hoa thường (R-02-16-3, R-02-16-4). Mã `KHO_CHINH` (kể cả "kho_chinh") bị từ chối với kho thường: thường là trùng với Kho chính đã có; nếu khách sạn chưa có dòng Kho chính vẫn từ chối như trùng Mã `[AI-PROPOSED: mã dành riêng — R-02-16-5; Kho chính chỉ do K77 / lệnh lưu sản phẩm tạo, không do endpoint này]`.
3. Ghi `HotelId` = khách sạn của vai trò (KHÔNG nhận từ giao diện — R-02-16-1); điền ngày tạo / người tạo (người đang đăng nhập); người dùng không nhập (R-02-16-17).
4. Ghi bản ghi; ghi nhật ký thao tác cùng giao dịch, MỘT dòng cho mỗi trường (R-02-16-18, A-67).
5. Hộp thoại đóng và danh sách nạp lại (UI-02-16-6).

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Mã / Tên rỗng → "Mã không được để trống" / "Tên không được để trống" dưới đúng ô (REQUIRED).
- Vượt độ dài → "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" (LENGTH).
- Mã trùng / Tên trùng → DUPLICATE dưới đúng ô, không ghi — câu là CÂU CỦA LÕI («Mã kho 'X' đã tồn tại» / «Tên kho 'X' đã tồn tại», `DuplicateValidator`), KHÔNG phải câu rút gọn «Mã đã tồn tại» của F-02-16 (cùng ý, cùng ô — DEVIATION D6).

**Edge cases:** 9.1 · 9.3 · 9.5

---

### 5.5 Edit
**`PUT /api/main/Warehouse/Edit`** · Permission: Edit

**Input fields:** như Create + `Id` (bắt buộc) + `ExpectedUpdatedDate` (mốc lúc mở hộp = `UpdatedDate ?? CreatedDate`, bắt buộc — A-140 C2: thiếu ⇒ từ chối; lệch hoặc người khác ghi chen trước lần lưu ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi…», `field = ExpectedUpdatedDate`, KHÔNG ghi). Không có trường xác nhận phụ.

**Business behavior** (thứ tự kiểm `[AI-PROPOSED]`: NOT_FOUND / khách sạn → định dạng → Kho chính khoá Mã → trùng → ngừng sử dụng):
1. Nạp bản ghi theo Id; không còn ⇒ báo không tồn tại; thuộc khách sạn khác ⇒ từ chối (R-02-16-1).
2. Bỏ khoảng trắng đầu / cuối, kiểm như Create; kiểm trùng LOẠI TRỪ chính bản ghi đang sửa (R-02-16-4). `HotelId` KHÔNG đổi (R-02-16-1).
3. **Kho chính** (`Code` = `KHO_CHINH`, không phân biệt hoa thường): `Name` sửa được; ĐỔI `Code` (kể cả chỉ đổi hoa thường) ⇒ CHẶN MAIN_WAREHOUSE_CODE_LOCKED "Mã của Kho chính không đổi được" (Field Code); `IsActive` true → false ⇒ CHẶN MAIN_WAREHOUSE_NO_DEACTIVATE "Kho chính là kho mặc định, không ngừng sử dụng được" (Field IsActive) — không đếm gì thêm (R-02-16-8, R-02-16-11a).
4. **Kho thường:** `Code`, `Name` sửa được; đổi không đổi tham chiếu (R-02-16-9). Đổi Mã sang `KHO_CHINH` ⇒ như 5.4 bước 2.
5. `IsActive` đổi true → false, theo thứ tự (R-02-16-11): (a) Kho chính ⇒ bước 3; (b) kho là kho xuất (`Service.WarehouseId` = id) của ≥ 1 dịch vụ đang `Status` true ⇒ CHẶN USED_BY_ACTIVE_SERVICE "Kho đang là kho xuất của dịch vụ [Code]; hãy đổi kho của dịch vụ trước", nêu TỐI ĐA 10 mã dịch vụ đầu theo `Code` (phân tách bằng dấu phẩy) kèm «và N dịch vụ khác» khi vượt 10, Field IsActive; (c) còn lại: giao diện đếm DC-12 (5.7): đếm > 0 ⇒ cảnh báo M4 nêu số theo từng bảng, chỉ ghi khi người dùng xác nhận (R-02-16-12) — bước của giao diện, máy chủ KHÔNG ép cờ xác nhận `[AI-PROPOSED; NEEDS CONFIRMATION: Q2]`; đếm = 0 ⇒ ghi ngay. Đổi false → true: không điều kiện (R-02-16-13).
6. Ghi người sửa / ngày sửa (R-02-16-17); ghi nhật ký MỘT dòng cho mỗi trường đổi (R-02-16-18, A-67).
7. Đóng hộp thoại, nạp lại danh sách.

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Bản ghi không còn → "Dữ liệu không tồn tại" (NOT_FOUND).
- Trùng / sai định dạng → như Create.
- Đổi Mã của Kho chính → MAIN_WAREHOUSE_CODE_LOCKED `[AI-PROPOSED câu chữ — F-02-16 ghi «thông điệp do AI soạn, SRS chưa nêu»]`.
- Ngừng sử dụng Kho chính → MAIN_WAREHOUSE_NO_DEACTIVATE.
- Ngừng sử dụng kho đang là kho xuất của dịch vụ đang dùng → USED_BY_ACTIVE_SERVICE.

**Edge cases:** 9.1 · 9.4 · 9.6 · 9.7 · 9.8 · 9.11 · 9.19

---

### 5.6 Delete
**`DELETE /api/main/Warehouse/Delete/{id}`** · Permission: Delete

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Nạp bản ghi; không còn ⇒ báo không tồn tại; thuộc khách sạn khác ⇒ từ chối.
2. Kho chính ⇒ CHẶN MAIN_WAREHOUSE_NO_DELETE "Kho chính là kho mặc định, không xoá được" KỂ CẢ khi chưa có tham chiếu (R-02-16-8, R-02-16-14).
3. Đếm bản ghi `Service`, `TransactionItem`, `StockMovement`, `StockCount`, `StockTransfer` (hai cột kho) tham chiếu kho (DC-12, R-02-16-12 / R-02-16-14) — MỌI trạng thái, không chỉ đang Sử dụng.
4. Tổng > 0 ⇒ CHẶN, giữ bản ghi; người dùng chỉ còn cách Ngừng sử dụng (theo 5.5 bước 5).
5. Tổng = 0 ⇒ xoá THẬT một dòng (không xoá mềm), ghi nhật ký cùng giao dịch (R-02-16-18). Giao diện luôn hiện hộp xác nhận M3 trước khi gọi (R-02-16-14).
6. Mã / Tên của kho đã xoá thật được dùng lại (R-02-16-4).

**Outcomes:**
- Xoá được → trả bản ghi vừa xoá; đóng hộp thoại, nạp lại danh sách.
- Còn tham chiếu → "Không thể xoá vì đã có N bản ghi khác sử dụng" (IN_USE; N = cộng số bản ghi các bảng).
- Kho chính → MAIN_WAREHOUSE_NO_DELETE.
- Không còn → "Dữ liệu không tồn tại".

**Edge cases:** 9.6 · 9.10 · 9.11 · 9.19

---

### 5.7 CountReferences ⭐
**`GET /api/main/Warehouse/CountReferences/{id}`** · Permission: Index `[AI-PROPOSED]` — xem QUESTION Q1

**Why exist:** F-02-16 buộc giao diện biết số tham chiếu TRƯỚC khi hiện hộp: (a) Xoá — đếm trước, có tham chiếu thì chặn và KHÔNG hiện xác nhận xoá (luồng Xoá bước 1–3); (b) đổi Trạng thái bật → tắt rồi Lưu — nếu kho là kho xuất của dịch vụ đang dùng thì hiện thông báo chặn nêu ≤ 10 mã (UI-02-16-3); nếu chỉ còn tham chiếu khác thì hiện cảnh báo M4 kèm số theo từng bảng (R-02-16-12, UI-02-16-4). Máy chủ Delete / Edit vẫn tự đếm lại (không tin giao diện).

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Nạp kho theo `id` qua repository có phạm vi (`ExistsAsync`) TRƯỚC khi đếm — hàm THEO ID của entity theo khách sạn (`A-84 §3`): Id của kho khách sạn KHÁC ⇒ từ chối 403 (`HotelAccessDeniedException`, R-02-16-1), KHÔNG đếm, KHÔNG trả số; Id không còn ⇒ danh sách rỗng (không báo lỗi).
2. Sau khi bản ghi đã nạp được: đếm `Service` (`WarehouseId` = id), `TransactionItem`, `StockMovement`, `StockCount` (cột `WarehouseId`) và `StockTransfer` (`FromWarehouseId` = id HOẶC `ToWarehouseId` = id) TRONG khách sạn đang làm việc (bốn bảng mới qua repository có phạm vi; `Service` đếm theo `WarehouseId`).
3. Trả danh sách (tên bảng, tổng số lượng, số đang Sử dụng, mã dịch vụ đang dùng) — một phần tử cho mỗi bảng có tổng > 0; chỉ dòng `Service` mang `ActiveCount` (số dịch vụ `Status` = true, nuôi luật chặn R-02-16-11b) và `ActiveCodes` (≤ 10 mã dịch vụ đang dùng làm kho xuất, theo `Code`); các bảng khác `ActiveCount` = 0, `ActiveCodes` rỗng `[AI-PROPOSED — hình dạng DTO do AI đề xuất, cùng khuôn #8 / #13 thêm danh sách mã]`. Danh sách rỗng = không bị cản; N của IN_USE = cộng các tổng.
4. Nguồn mã đếm: R-02-16-11 (đếm kho xuất đang dùng), R-02-16-12 / R-02-16-14 (DC-12). Thêm bảng tham chiếu khác về sau không đổi giao diện (QP-5).

**Outcomes:** trả danh sách tham chiếu theo từng bảng; tổng = 0 nghĩa là xoá / ngừng sử dụng không bị cản và không cảnh báo; `Service.ActiveCount` > 0 nghĩa là Ngừng sử dụng sẽ bị chặn (USED_BY_ACTIVE_SERVICE); Id không còn ⇒ danh sách rỗng; Id khách sạn khác ⇒ 403, không có số đếm (HOTEL_MISMATCH).

**Performance:** năm phép đếm có chỉ mục (`IX_Service_WarehouseId`, `IX_TransactionItem_WarehouseId`, `IX_StockMovement_WarehouseId`, `IX_StockCount_WarehouseId`, `IX_StockTransfer_FromWarehouseId` + `IX_StockTransfer_ToWarehouseId`).
**Security:** chỉ đọc, chỉ số đếm theo bảng + mã dịch vụ của CHÍNH khách sạn đang làm việc; không lộ dữ liệu khách sạn khác. **Edge cases:** 9.7 · 9.8 · 9.10 · 9.15

---

### 5.8 CountReferencesBatch ⭐
**`POST /api/main/Warehouse/CountReferencesBatch`** · Permission: Index `[AI-PROPOSED]` — xem QUESTION Q1

**Why exist:** M6 cần MỘT hộp xác nhận chung nêu TỔNG số bản ghi đang tham chiếu và số của TỪNG dòng đã chọn, kể cả dòng sẽ bị chặn; gọi `CountReferences/{id}` N lần (≤ 100 dòng một trang) là N cuộc gọi — nên khai một hàm đếm theo lô `[AI-PROPOSED — prep-prompt chỉ nêu hành vi, không nêu hàm; mẫu Zone #8 / ServiceType #13]`.

**Input fields:** thân yêu cầu = danh sách Id đã chọn (kiểu `BatchActionRequest` của lõi, chỉ dùng `SelectedIds`); POST vì danh sách Id dài.

**Business behavior:**
1. Nạp các dòng đã chọn qua repository có phạm vi (`GetByIdsAsync`) TRƯỚC khi đếm — hàm THEO ID (`A-84 §3`): trong `SelectedIds` có BẤT KỲ Id thuộc khách sạn KHÁC ⇒ từ chối CẢ lô 403 (`HotelAccessDeniedException`, R-02-16-1), không trả một phần, không đếm; Id không còn ⇒ bị bỏ qua.
2. Chỉ xét các dòng đang `IsActive` = true trong số đã nạp (dòng đã Ngừng sử dụng hoặc không còn bị bỏ qua).
3. MỘT `GROUP BY` gom mỗi bảng cho cả lô (không N truy vấn); `Service` đếm thêm số đang `Status` = true.
4. Trả danh sách (Id, Mã, Tên, số tham chiếu, số dịch vụ đang dùng làm kho xuất, cờ `IsMain`) — một phần tử cho mỗi dòng thoả MỘT trong: số tham chiếu > 0 · là Kho chính · có dịch vụ đang dùng làm kho xuất. Hộp M6 tính MỌI dòng trong danh sách vào tổng, KỂ CẢ dòng sẽ bị chặn; riêng dòng bị chặn nêu thêm «sẽ bị chặn (…)» ngay tại dòng — lý do: «Kho chính là kho mặc định» hoặc «còn N dịch vụ đang dùng làm kho xuất» — máy chủ vẫn chặn ở bảng kết quả hàng loạt dù người dùng xác nhận `[điều phối 2026-11-22; thống nhất Zone #8 / RoomType #10 / ServiceType #13]`. Danh sách rỗng ⇒ giao diện KHÔNG hiện M6 mà gọi thẳng `BatchDeactivate`.

**Outcomes:** danh sách tham chiếu theo từng dòng; số Id vượt `maxBatchSize` (100) ⇒ bị từ chối như các hàm lô khác; có Id khách sạn khác ⇒ 403 cả lô (HOTEL_MISMATCH); Id không còn ⇒ bỏ qua.
**Performance:** năm truy vấn `COUNT … GROUP BY` có chỉ mục. **Security:** chỉ số đếm theo dòng, trong khách sạn của vai trò; Id khách sạn khác bị từ chối trước khi đếm.

---

### 5.9 BatchDelete ⭐
**`POST /api/main/Warehouse/BatchDelete`** · Permission: Delete

**Input fields:** `BatchActionRequest` của lõi — `SelectedIds` (Id đã chọn, chỉ trong trang hiện tại, ≤ 100), `ConfirmIrreversible` (đặt true sau ô "Tôi hiểu…" của hộp xác nhận lõi), `DryRun?`, `IdempotencyKey?`.

**Business behavior:**
1. Chưa có `ConfirmIrreversible = true` ⇒ bộ thực thi lô từ chối, không xoá gì.
2. Kiểm TỪNG dòng độc lập, theo thứ tự như Delete đơn: không còn (hoặc thuộc khách sạn khác — không thấy được) ⇒ NOT_FOUND; Kho chính ⇒ MAIN_WAREHOUSE_NO_DELETE; còn tham chiếu ⇒ IN_USE "Không thể xoá vì đã có N bản ghi khác sử dụng" (R-02-16-14) — kiểm bằng MỘT truy vấn gom mỗi bảng cho cả lô (cùng luật với Delete đơn).
3. Dòng hợp lệ (không phải Kho chính, không tham chiếu) được xoá THẬT; dòng bị chặn GIỮ NGUYÊN; các dòng khác vẫn xoá.
4. Trả bảng kết quả từng dòng (thành công / lỗi + lý do) cho hộp kết quả hàng loạt của lõi.

**Outcomes:** kết quả lô (tổng thành công, tổng lỗi, danh sách dòng lỗi + lý do).
**Nhật ký:** xem 9.18. **Edge cases:** 9.6 · 9.10 · 9.17 · 9.18 · 9.19

---

### 5.10 BatchActivate
**`POST /api/main/Warehouse/BatchActivate`** · Permission: Edit

**Input fields:** `BatchActionRequest` — `SelectedIds` (≤ 100).

**Business behavior:**
1. Đặt `IsActive = true` cho TỪNG dòng; không còn ⇒ NOT_FOUND (ghi lý do vào kết quả dòng đó, các dòng khác vẫn xử lý).
2. Dòng đã Sử dụng (gồm Kho chính — luôn Sử dụng) ⇒ coi là xong (không đổi, không ghi lại).
3. Điền `UpdatedDate` / `UpdatedUser` cho dòng đổi (R-02-16-17).
4. KHÔNG cần xác nhận (bật lại làm được ngay, R-02-16-13). Trả bảng kết quả từng dòng.

**Outcomes:** kết quả lô như 5.9. **Edge cases:** 9.9 · 9.18

---

### 5.11 BatchDeactivate ⭐
**`POST /api/main/Warehouse/BatchDeactivate`** · Permission: Edit

**Input fields:** `BatchActionRequest` — `SelectedIds` (≤ 100).

**Business behavior:**
1. Đặt `IsActive = false` cho TỪNG dòng; không còn ⇒ NOT_FOUND; dòng đã Ngừng sử dụng ⇒ coi là xong.
2. Mỗi dòng áp ĐÚNG luật như Edit đơn, theo thứ tự (R-02-16-11): Kho chính ⇒ dòng đó BỊ CHẶN (MAIN_WAREHOUSE_NO_DEACTIVATE); kho là kho xuất của dịch vụ đang Sử dụng ⇒ BỊ CHẶN (USED_BY_ACTIVE_SERVICE, nêu ≤ 10 mã dịch vụ); các dòng khác vẫn xử lý. Kiểm bằng MỘT truy vấn gom cho cả lô (`Validate`, R53.R).
3. Bước CẢNH BÁO nằm ở giao diện (M6): giao diện gọi 5.8 trước; danh sách trả về không rỗng ⇒ hiện MỘT hộp xác nhận chung (tổng số bản ghi đang tham chiếu + số từng dòng, R-02-16-12; dòng sẽ bị chặn nêu «sẽ bị chặn (…)» `[điều phối 2026-11-22]`); Xác nhận ⇒ gọi hàm này cho MỌI dòng đã chọn; Từ chối ⇒ KHÔNG gọi, không ghi gì. Danh sách rỗng ⇒ gọi thẳng, không hộp.
4. Máy chủ KHÔNG ép cờ xác nhận ở đây `[AI-PROPOSED — cùng lựa chọn với Edit đơn, 5.5 bước 5; NEEDS CONFIRMATION: Q2]`.
5. Điền `UpdatedDate` / `UpdatedUser`. Trả bảng kết quả từng dòng.

**Outcomes:** kết quả lô như 5.9 (dòng bị chặn nằm ở danh sách lỗi với mã MAIN_WAREHOUSE_NO_DEACTIVATE hoặc USED_BY_ACTIVE_SERVICE).
**Edge cases:** 9.6 · 9.7 · 9.17 · 9.18

## 6. Validation rules

| Field | Rules | Source |
|---|---|---|
| HotelId | máy chủ gán từ vai trò (A-83) · KHÔNG nhận từ giao diện · bất biến sau khi tạo · mọi truy vấn lọc theo nó; bản ghi khách sạn khác ⇒ từ chối | R-02-16-1; BR-M02-001/002/003/173; A-10, A-83, A-84; DDL `Warehouse.HotelId` |
| Code | bắt buộc · bỏ khoảng trắng đầu / cuối trước khi kiểm và lưu · ≤ 50 · duy nhất THEO KHÁCH SẠN không phân biệt hoa thường, tính cả kho Ngừng sử dụng · `KHO_CHINH` (kể cả "kho_chinh") dành riêng cho Kho chính — kho khác không dùng · kho thường SỬA ĐƯỢC; Kho chính KHOÁ | R-02-16-2, R-02-16-3, R-02-16-4, R-02-16-5, R-02-16-8, R-02-16-9; BR-M02-169/170/005/008; DDL `CK_Warehouse_Code`, `UX_Warehouse_HotelId_Code` |
| Name | bắt buộc · bỏ khoảng trắng đầu / cuối · ≤ **200** (đếm sau khi bỏ khoảng trắng) · duy nhất theo khách sạn như Code · sửa được kể cả Kho chính | R-02-16-2, R-02-16-3, R-02-16-4, R-02-16-8; BR-M02-170/006/008; DDL `CK_Warehouse_Name`, `UX_Warehouse_HotelId_Name` |
| IsActive | bit · mặc định true (Sử dụng) CHỈ khi thêm (lệnh Sửa không có mặc định) · true → false: Kho chính chặn; kho xuất của dịch vụ đang Sử dụng chặn; còn tham chiếu khác ⇒ cảnh báo · phân loại bật / tắt, KHÔNG vòng đời · Kho chính luôn true | R-02-16-8, R-02-16-10, R-02-16-11, R-02-16-12, R-02-16-13; BR-M02-009/012/171; A-60; DDL `DF_Warehouse_IsActive` |
| CreatedDate / CreatedUser | máy chủ điền khi tạo; dữ liệu nạp ghi `CreatedUser = 0`; Kho chính do K77 / lệnh lưu sản phẩm tạo ghi người đang đăng nhập (không phải 0) | R-02-16-17; A-59 |
| UpdatedDate / UpdatedUser | để trống tới lần sửa đầu; máy chủ điền mỗi lần sửa (kể cả bật / tắt hàng loạt) | R-02-16-17 |

Câu báo lỗi: theo bảng "Ngoại lệ & mã lỗi" của F-02-16 (rỗng, vượt độ dài, trùng, đổi Mã Kho chính, ngừng / xoá Kho chính, kho xuất của dịch vụ đang dùng, còn tham chiếu, khách sạn lệch, không còn) — câu cụ thể ở 5.4 / 5.5 / 5.6 / 5.9. Tên mã (REQUIRED, LENGTH, DUPLICATE, MAIN_WAREHOUSE_CODE_LOCKED, MAIN_WAREHOUSE_NO_DEACTIVATE, MAIN_WAREHOUSE_NO_DELETE, USED_BY_ACTIVE_SERVICE, IN_USE, HOTEL_MISMATCH, NOT_FOUND) là tên GỢI Ý `[AI đề xuất]` của F-02-16 — "mã lỗi kỹ thuật chốt ở GĐ 6"; PRD này dùng làm nhãn truy vết, KHÔNG đặt chuỗi mã vào hợp đồng (xem §10).

## 7. Permission matrix

Tên quyền = `Controller/Action` ở SSO (A-09, R67); mã `M02-F16-VIEW/-ADD/-EDIT/-DELETE` của SRS chỉ là cột truy vết (hàng loạt chưa có mã SRS).

| Endpoint | Permission |
|---|---|
| SearchPaged · Count · GetById · CountReferences · CountReferencesBatch | `[AuthorizePermission("Index")]` |
| Create · Edit · BatchActivate · BatchDeactivate | `[AuthorizePermission("Edit")]` |
| Delete · BatchDelete | `[AuthorizePermission("Delete")]` |

Quyền cần seed ở SSO (`permission_registry: sso`, `@AppCode = hms`; dev tự chạy; script dự kiến `scripts/sql/2026-11-22_sso-071_warehouse.sql`, việc của bước BE — nhóm menu `CHKS` «Cấu hình khách sạn» đã có): `Warehouse/Index`, `Warehouse/Edit`, `Warehouse/Delete` — **KHÔNG `Warehouse/Export`** (không có Xuất Excel), **KHÔNG `Warehouse/Detail`** (bộ mặc định cũ của prompt 14 có `Detail` nhưng KHÔNG endpoint nào dùng — màn xem riêng không có; đã bỏ khỏi script 2026-12-03, A-145; gỡ dòng cũ trên CSDL SSO: khối «Gỡ Detail thừa» cuối script). Gợi ý cấp quyền (F-02-16 «Phạm vi dữ liệu & quyền»): khi lập vai trò Quản lý kho, cho xem danh mục kho cùng quyền xem sản phẩm; thêm / sửa / xoá kho chỉ cấp khi quản trị quyết định `[AI đề xuất của F-02-16]`.

## 8. State machine

_(không có)_ — `IsActive` là bit phân loại Sử dụng / Ngừng sử dụng, không có chuyển trạng thái ràng buộc (A-60). Đổi bật → tắt kèm chặn «Kho chính» (9.6), chặn «kho xuất của dịch vụ đang dùng» (9.7) và cảnh báo tham chiếu (9.8, 9.17); đổi tắt → bật không điều kiện (9.9). Kho chính là bản ghi ĐẶC BIỆT (nhận biết bằng mã `KHO_CHINH`, không có cột đánh dấu) — không phải trạng thái.

## 9. Edge cases

### 9.1 Mã hoặc Tên trùng
- **Trigger:** thêm / sửa với Mã (hoặc Tên) đã có TRONG CÙNG KHÁCH SẠN — kể cả khác hoa thường ("kho_a" ↔ "KHO_A"), kể cả kho đã Ngừng sử dụng; hoặc kho thường dùng mã `KHO_CHINH` / "kho_chinh".
- **Detection:** App-layer pre-check trùng Mã, trùng Tên (loại trừ chính bản ghi khi sửa) qua repository có phạm vi khách sạn + DB UNIQUE `UX_Warehouse_HotelId_Code`, `UX_Warehouse_HotelId_Name` bắt race condition; kiểm riêng mã `KHO_CHINH` `[AI-PROPOSED]`.
- **Handling:** Reject DUPLICATE dưới đúng ô Mã / Tên; không ghi (R-02-16-4, R-02-16-5). Câu là câu của `DuplicateValidator` của lõi (DEVIATION D6).
- **Confidence:** ✅ Cert
- **Why/Alternative considered:** Mã / Tên của kho chỉ ngừng sử dụng KHÔNG được dùng lại; của kho đã xoá thật thì được (R-02-16-4). Khách sạn khác dùng lại cùng Mã / Tên không vướng (duy nhất theo cặp `(HotelId, …)`).

### 9.2 Dùng lại Mã / Tên sau khi xoá
- **Trigger:** tạo kho mới trùng Mã / Tên với kho đã xoá thật.
- **Detection:** chỉ mục duy nhất chỉ xét các dòng còn tồn tại.
- **Handling:** cho phép (R-02-16-4).
- **Confidence:** ✅ Cert

### 9.3 Mã / Tên rỗng hoặc vượt độ dài
- **Trigger:** chuỗi rỗng hoặc toàn khoảng trắng; Mã > 50 hoặc Tên > 200 ký tự (sau khi bỏ khoảng trắng) — gọi thẳng API bỏ qua giao diện.
- **Detection:** Validator-layer ở máy chủ + DB CHECK `CK_Warehouse_Code` / `CK_Warehouse_Name` làm lưới an toàn.
- **Handling:** Reject dưới đúng ô: "Mã không được để trống" / "Tên không được để trống" · "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" (R-02-16-2).
- **Confidence:** ✅ Cert

### 9.4 Đổi Mã hoặc Tên kho thường khi bản ghi khác đang tham chiếu
- **Trigger:** sửa Mã / Tên của kho đã có dịch vụ / giao dịch / biến động / kiểm kê / chuyển kho.
- **Detection:** không phát hiện — các bảng khác lưu `WarehouseId`, không lưu Mã / Tên.
- **Handling:** cho phép, KHÔNG cảnh báo; liên kết không vỡ (R-02-16-9). Kho chính chỉ đổi Tên được (9.6).
- **Confidence:** ✅ Cert

### 9.5 Khách sạn khác / đơn vị chưa gán khách sạn
- **Trigger:** gọi thẳng API với `Id` của kho khách sạn khác; đơn vị của vai trò chưa gán khách sạn nào.
- **Detection:** repository có phạm vi (H1, `A-84 §3`): hàm theo Id (`GetById` / `Find` / `Exists` / `GetByIds`) gặp bản ghi khách sạn khác ⇒ từ chối 403 — gồm cả `CountReferences(id)` và `CountReferencesBatch` (đếm chỉ chạy SAU khi bản ghi nạp được qua repository có phạm vi; Id không còn ⇒ danh sách rỗng / bỏ qua); hàm theo điều kiện chỉ LỌC (không thấy); thiếu ngữ cảnh khách sạn ⇒ fail-closed.
- **Handling:** từ chối ở máy chủ, không ghi, không trả dữ liệu (R-02-16-1, HOTEL_MISMATCH; test M15 số 4 của SRS: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B). `HotelId` do giao diện gửi lên (nếu có) bị bỏ — luôn lấy từ vai trò.
- **Confidence:** ✅ Cert (luật) · ⚠️ Verify (hành vi H1 chạy thật — bước BE có test)

### 9.6 Kho chính
- **Trigger:** thao tác trên kho có `Code` = `KHO_CHINH` (không phân biệt hoa thường) — sửa Mã, tắt Trạng thái, xoá, hàng loạt Ngừng sử dụng / Xoá.
- **Detection:** so mã ở máy chủ (hằng `Warehouse.MainWarehouseCode`); giao diện nhận biết bằng cùng mã (không có cột đánh dấu).
- **Handling:** `Name` sửa được; ĐỔI `Code` ⇒ MAIN_WAREHOUSE_CODE_LOCKED; tắt `IsActive` ⇒ MAIN_WAREHOUSE_NO_DEACTIVATE (không đếm gì thêm); xoá ⇒ MAIN_WAREHOUSE_NO_DELETE KỂ CẢ khi chưa có tham chiếu (R-02-16-8, R-02-16-11a, R-02-16-14). Nhờ vậy khách sạn luôn còn đúng một Kho chính đang Sử dụng. Giao diện (M2): ô Mã + công tắc Trạng thái khoá thật (disabled) kèm lý do, ẨN nút Xoá, `g-note` «Kho chính là kho mặc định: mã không đổi được, không ngừng sử dụng, không xoá»; M1: pill «Kho mặc định» cạnh Mã (UI-02-16-2). Hàng loạt: dòng Kho chính BỊ CHẶN theo dòng (9.17). Kho chính do K77 của Hotel #7 tạo (R-02-16-6) — module này KHÔNG tạo.
- **Confidence:** ✅ Cert (luật) · ⚠️ Verify (thông điệp MAIN_WAREHOUSE_CODE_LOCKED do AI soạn — F-02-16; khoá ô theo dữ liệu dòng là FE dựng tay — GAP G3)

### 9.7 Ngừng sử dụng kho đang là kho xuất của dịch vụ đang Sử dụng
- **Trigger:** sửa, công tắc Trạng thái đổi bật → tắt, bấm Lưu (hoặc `Đặt Ngừng sử dụng` hàng loạt); còn `Service` có `WarehouseId` = Id và `Status` = true.
- **Detection:** máy chủ đếm dịch vụ đang Sử dụng + lấy ≤ 10 mã đầu theo `Code`; giao diện đọc `Service.ActiveCount` / `ActiveCodes` từ 5.7.
- **Handling:** CHẶN "Kho đang là kho xuất của dịch vụ [Code]; hãy đổi kho của dịch vụ trước", liệt kê TỐI ĐA 10 mã dạng nhãn ngay trong hộp sửa kèm «và N dịch vụ khác» khi vượt 10, KHÔNG liên kết điều hướng (R-02-16-11b, UI-02-16-3, USED_BY_ACTIVE_SERVICE); người dùng đổi kho của dịch vụ trước rồi mới ngừng kho. Dịch vụ đã Ngừng sử dụng KHÔNG chặn (chỉ vào bộ đếm DC-12 ở 9.8). Hàng loạt: chỉ dòng bị chặn thất bại, dòng khác vẫn xử lý.
- **Confidence:** ✅ Cert

### 9.8 Ngừng sử dụng khi chỉ còn tham chiếu khác
- **Trigger:** công tắc bật → tắt, kho KHÔNG phải Kho chính và KHÔNG là kho xuất của dịch vụ đang Sử dụng, nhưng đếm DC-12 > 0 (còn dịch vụ đã ngừng, dòng giao dịch, biến động kho, kiểm kê hoặc chuyển kho).
- **Detection:** giao diện gọi 5.7; tổng > 0 và `Service.ActiveCount` = 0.
- **Handling:** hiện cảnh báo M4 nêu hậu quả (kho ẩn khỏi các ô chọn kho khi tạo mới, dữ liệu cũ giữ nguyên) + số theo từng bảng (Dịch vụ n · Giao dịch n · Biến động kho n · Kiểm kê n · Chuyển kho n) + dòng «Nên chuyển hết tồn của kho sang kho khác ở MOD-12 trước; nếu còn tồn thì vẫn chuyển ra được sau khi kho Ngừng sử dụng»; Xác nhận ⇒ ghi; Từ chối ⇒ không ghi, giữ hộp thoại sửa (R-02-16-12, UI-02-16-4). Tổng = 0 ⇒ ghi thẳng, không cảnh báo. MOD-02 không đọc tồn nên không tự biết kho còn tồn hay không.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (máy chủ KHÔNG ép cờ xác nhận — chỉ giao diện chặn; xem 5.5 bước 5)
- **Why/Alternative considered:** ép cờ xác nhận ở máy chủ cần thêm trường lệnh — nguồn không yêu cầu `[NEEDS CONFIRMATION: Q2 — mặc định KHÔNG]`.

### 9.9 Bật lại kho Ngừng sử dụng
- **Trigger:** công tắc tắt → bật, hoặc `Đặt Sử dụng` hàng loạt.
- **Detection:** `IsActive` false → true.
- **Handling:** làm được ngay, không điều kiện, không cảnh báo (R-02-16-13); kho hiện lại ở các ô chọn kho. Kho đã Ngừng sử dụng vẫn là kho nguồn của Chuyển kho ở MOD-12 (kho đích phải đang Sử dụng).
- **Confidence:** ✅ Cert

### 9.10 Xoá khi còn tham chiếu
- **Trigger:** bấm Xoá trong hộp sửa, hoặc `Xoá hàng loạt`, còn bản ghi `Service` / `TransactionItem` / `StockMovement` / `StockCount` / `StockTransfer` (mọi trạng thái) trỏ tới kho.
- **Detection:** đếm tham chiếu trước khi hiện xác nhận (giao diện, một dòng) và đếm lại ở máy chủ khi xoá (một dòng và từng dòng của lô).
- **Handling:** Reject với message "Không thể xoá vì đã có N bản ghi khác sử dụng"; giữ bản ghi; người dùng chỉ còn Ngừng sử dụng (theo 9.7 / 9.8) (R-02-16-14, BR-M02-172). Xoá hàng loạt: dòng bị chặn giữ nguyên + báo IN_USE ở bảng kết quả, các dòng khác vẫn xoá.
- **Confidence:** ✅ Cert

### 9.11 Sửa hoặc xoá bản ghi không còn
- **Trigger:** hai người thao tác cùng bản ghi; bản ghi đã bị xoá; dòng đã chọn ở trang bị xoá trước khi bấm hàng loạt.
- **Detection:** nạp theo Id không thấy.
- **Handling:** Reject với message "Dữ liệu không tồn tại"; ở thao tác hàng loạt ghi NOT_FOUND vào kết quả dòng đó, các dòng khác vẫn xử lý.
- **Confidence:** ✅ Cert

### 9.12 Kho Ngừng sử dụng ở module khác
- **Trigger:** ô chọn kho khi TẠO MỚI ở module khác (ô kho xuất của dịch vụ F-02-10, các ô chọn kho của MOD-12).
- **Detection:** bản ghi `IsActive` = false.
- **Handling:** bị ẩn khỏi ô chọn khi tạo mới; vẫn hiển thị đúng ở dữ liệu cũ và báo cáo đã gắn nó; NGOẠI LỆ: ô Kho nguồn của Chuyển kho (F-12-07) vẫn liệt kê kho đã ngừng kèm nhãn «(đã ngừng)», ô Kho đích chỉ nhận kho đang Sử dụng (R-02-16-10, R-02-16-13). Module này KHÔNG công bố `categoryData` (entity theo khách sạn — A-84 mục 4) và KHÔNG làm ô chọn cho module khác: VW-07 (R-02-16-16) là việc của module dùng (#15 Service, MOD-08, MOD-12) qua API có phạm vi.
- **Confidence:** ⚠️ Verify `[AI-PROPOSED]` — cách nạp ô chọn là việc của module dùng.

### 9.13 Dịch vụ không khai kho xuất
- **Trigger:** `Service.WarehouseId` NULL (= Kho chính, BR-M02-166) hoặc `TransactionItem.WarehouseId` NULL.
- **Detection:** cột NULL.
- **Handling:** KHÔNG tính vào bộ đếm của kho nào (đếm theo `WarehouseId = id`); Kho chính không ngừng / xoá được nên không cần đếm các tham chiếu NULL `[AI-PROPOSED]`.
- **Confidence:** ⚠️ Verify

### 9.14 Không có dữ liệu khởi tạo ở module này
- **Trigger:** khách sạn mới.
- **Detection:** —
- **Handling:** module KHÔNG seed, KHÔNG script nạp: Kho chính do K77 (Hotel #7, đã làm) tạo cùng giao dịch với khách sạn (R-02-16-6); khi lưu sản phẩm `UseWarehouse` true ở khách sạn chưa có kho nào, module Sản phẩm tạo Kho chính (R-02-16-7) — KHÔNG làm lại ở đây. Danh sách không bao giờ trống nên không có trạng thái rỗng «chưa có dữ liệu» (UI-02-16-1 «M1»).
- **Confidence:** ✅ Cert

### 9.15 Đếm tham chiếu khi bảng chưa có trong CSDL
- **Trigger:** triển khai F-02-16 trước khi bảng `StockCount` / `StockMovement` / `StockTransfer` (MOD-12) và `TransactionItem` (MOD-08) được tạo trong CSDL.
- **Detection:** bảng thiếu khi đếm.
- **Handling:** theo luật B2, model + repository của bốn bảng do module này tạo (chỉ đọc; module sau DÙNG NGUYÊN); bảng vật lý do script cài đặt của MOD-08 / MOD-12. Thứ tự cài đặt: tạo bốn bảng trước khi bật Xoá / Ngừng sử dụng `[AI-PROPOSED]`.
- **Confidence:** ⚠️ Verify

### 9.16 Cỡ trang mặc định 50, tối đa 100
- **Trigger:** mở danh sách; người dùng đổi số dòng / trang.
- **Detection:** tham số PageSize ngoài 1…100.
- **Handling:** mặc định 50 dòng; vượt 100 ⇒ cắt về 100 (R-02-16-19, `[AI đề xuất, theo BR-M01-040]`). Khai ở `model.yaml → root.listStandard.pageSize: { default: 50, max: 100 }` (R83 LS8). Chọn dòng để thao tác hàng loạt chỉ trong trang hiện tại ⇒ tối đa 100 dòng một lô (`batchActions.maxBatchSize: 100`).
- **Confidence:** ✅ Cert

### 9.17 Hàng loạt: Ngừng sử dụng (M6), Xoá và dòng bị chặn
- **Trigger:** chọn ≥ 1 dòng → `Đặt Ngừng sử dụng` hoặc `Xoá hàng loạt`.
- **Detection:** `Đặt Ngừng sử dụng`: giao diện gọi 5.8; danh sách trả về không rỗng (có dòng còn tham chiếu, dòng Kho chính, dòng là kho xuất của dịch vụ đang Sử dụng). Ngoại lệ (đồng bộ mã — decisions #27, drift #1): helper lõi `createGuardedBulkConfirm` LỌC dòng đếm 0 ⇒ chọn RIÊNG Kho chính (0 tham chiếu) thì KHÔNG hiện M6 mà đi thẳng 5.8; máy chủ chặn MAIN_WAREHOUSE_NO_DEACTIVATE và lý do hiện ở bảng kết quả từng dòng.
- **Handling:** hiện MỘT hộp xác nhận chung M6 nêu tổng số bản ghi đang tham chiếu (tính CẢ dòng sẽ bị chặn) và số của từng dòng; dòng bị chặn nêu thêm «sẽ bị chặn (…)» với lý do (Kho chính · còn N dịch vụ đang dùng làm kho xuất) `[điều phối 2026-11-22]`; Xác nhận ⇒ áp cho MỌI dòng đã chọn; Từ chối ⇒ không ghi gì. Dòng Kho chính và dòng kho xuất của dịch vụ đang Sử dụng luôn bị chặn ở máy chủ dù đã xác nhận — hiện ở bảng kết quả hàng loạt, các dòng khác vẫn xử lý. Danh sách rỗng ⇒ ghi thẳng. `Xoá hàng loạt`: dùng hộp xác nhận của lõi (ô «Tôi hiểu…») + bảng kết quả; Kho chính và dòng còn tham chiếu thất bại, dòng khác vẫn xoá. Phương án khác (xác nhận từng dòng, bỏ qua dòng bị chặn) KHÔNG chọn — dev chốt MỘT hộp chung.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (khung chưa có bước xác nhận cho bật / tắt hàng loạt — phương án gần nhất ở §10, helper `createGuardedBulkConfirm` của lõi)

### 9.18 Nhật ký của thao tác hàng loạt
- **Trigger:** `Xoá hàng loạt`, `Đặt Sử dụng`, `Đặt Ngừng sử dụng`.
- **Detection:** nguồn: "mỗi thao tác … sinh nhật ký" (R-02-16-18, A-67) — viết cho thao tác đơn.
- **Handling:** bộ thực thi lô của khung ghi ĐÚNG MỘT dòng nhật ký tổng kết cho cả lô (số dòng, số thành công / lỗi), và cấm ghi nhật ký từng dòng trong bước xử lý dòng ⇒ nhật ký từng trường theo từng dòng KHÔNG làm được trong khung hiện tại; phương án = MỘT dòng tổng kết của lô `[điều phối chốt 2026-11-22; DEVIATION D7]`.
- **Confidence:** ✅ Cert (đã chốt) · ⚠️ Verify

### 9.19 Có tham chiếu mới giữa lúc đếm và lúc ghi / xoá
- **Trigger:** dịch vụ / giao dịch / phiếu kho mới trỏ tới kho ngay sau lần đếm, trước khi Xoá / Ngừng sử dụng / hàng loạt.
- **Detection:** máy chủ đếm lại ngay trước khi ghi, trong cùng giao dịch.
- **Handling:** nếu lúc đếm lại đã vi phạm ⇒ chặn như 9.7 / 9.10. Sửa (tắt kho): đếm dịch vụ đang dùng kho + ghi trong MỘT giao dịch SERIALIZABLE (A-145); Xoá đơn: đếm + xoá trong MỘT giao dịch SERIALIZABLE; Xoá hàng loạt: đếm ở bước `ValidateInTransaction` của lô (giao dịch SERIALIZABLE của lõi) — tham chiếu chen vào giữa lúc kiểm và lúc xoá bị chặn (IN_USE), không lọt; hai lượt tranh chấp có thể bế tắc ⇒ cả lượt bị huỷ, người dùng làm lại (A-140 C3, lessons #26). Ngừng sử dụng hàng loạt (lô từng dòng độc lập — lõi chỉ cho `ValidateInTransaction` ở lô atomic): bước kiểm của lô đếm gom cho cả lô để báo sớm, rồi MỖI dòng tự bọc MỘT giao dịch SERIALIZABLE, ĐẾM LẠI dịch vụ đang Sử dụng dùng kho làm kho xuất và ghi trong cùng giao dịch — dịch vụ chen vào sau bước kiểm ⇒ dòng bị chặn USED_BY_ACTIVE_SERVICE, không lọt (A-145, khuôn Service A-143). Mọi lượt bị chọn làm nạn nhân bế tắc 1205 ⇒ báo «ghi cùng lúc» (`ConcurrentWrite` / dòng `CONCURRENT_WRITE`), không ghi.
- **Confidence:** ✅ Cert (A-140, A-145)

### 9.20 Không có Xuất / Nhập Excel
- **Trigger:** người dùng tìm nút `Xuất Excel` / `Nhập Excel` / mục «Xuất đã chọn».
- **Detection:** —
- **Handling:** KHÔNG có (dev chốt 2026-11-22: «ko có xuất nhập excel»; UI-02-16-5): `listStandard.exclude: [export, import]`, không endpoint `Export` / `ImportTemplate` / `Import`, không quyền `Export`, không màn M5, không `Export/Warehouse/export.json`. Muốn bật lại về sau: bỏ `exclude`, thêm endpoint + quyền + màn M5 theo khuôn #8 / #13.
- **Confidence:** ✅ Cert (dev chốt); LS3w (WARN) của spec-lint nhắc «tắt Xuất cần dev duyệt» — đã có duyệt, ghi ở `reason` và `decisions.md`.

## 10. Notes

- **Nguồn quy tắc:** `F-02-16-danh-muc-kho.md` R-02-16-1…19 (dẫn BR-M02-xxx ở cột nguồn từng dòng §6 / §9). R-02-16-6 (K77 tạo Kho chính), R-02-16-7 (dự phòng khi lưu sản phẩm), R-02-16-15 (module chỉ lưu danh mục) và R-02-16-16 (công bố VW-07) KHÔNG sinh endpoint ở module này.
- **DEV CHỐT 2026-11-22 (khác tệp chức năng / prompt module):** (1) màn RIÊNG route `warehouse` trong menu «Cấu hình khách sạn», M1 là màn lưới (thay hộp `dialog-lg` ở tab 7 — UI-02-16-1); (2) KHÔNG Xuất / Nhập Excel nhưng GIỮ ô chọn dòng + hàng loạt; (3) cột trạng thái `IsActive` ở mọi nơi (DTO / lệnh / lưới / chip); (4) Kho chính khoá Mã + không ngừng + không xoá, ẩn Xoá, pill «Kho mặc định»; (5) thứ tự kiểm Ngừng sử dụng (Kho chính → kho xuất của dịch vụ → DC-12); (6) M2 3 ô, không nợ UI/UX.
- **Tên module = tên entity = `Warehouse`:** không cần `rootEntity`; controller `WarehouseController` (route `api/main/Warehouse`, tên quyền `Warehouse/…`); dịch vụ / DTO / lệnh theo entity (`IWarehouseService`, `WarehouseDTO`, `CreateWarehouseCommand`…). Không có enum.
- **THEO KHÁCH SẠN (H1):** entity `Warehouse` có cột `HotelId` ⇒ `IHotelScoped`, repository kế thừa `HotelScopedRepository<,>` (conventions §3, A-84): KHÔNG `[CategorySql]` / `ICategoryCacheService`; KHÔNG `UpdateWhereAsync` / `ExecuteUpdate` (nạp bản ghi có phạm vi rồi cập nhật theo dõi + `SaveChangesAsync`); dịch vụ KHÔNG tiêm `IPmsDbContext` / gọi `Database()`; đếm bốn bảng mới qua repository có phạm vi. `HotelId` suy từ vai trò (A-83), KHÔNG do giao diện gửi — khác câu «client gửi `HotelId` trong mỗi request» ở «Tiền điều kiện» của F-02-16 (DEVIATION D4). Đường ghi hẹp H1b (`AllowNewHotelWrites`) của `WarehouseRepository` GIỮ NGUYÊN — chỉ K77 dùng.
- **Cột trạng thái `IsActive` (GAP G2):** khung viết giả định `Status` ở ví dụ (`CountByKeyAsync(x => x.Status)`, `command.Status = null`) nhưng chip trạng thái (Rule 16 «kể cả cột không tên `Status`»; `screens-check` C38 nhận cột tên chứa «active») và mẫu FE khai theo tên cột ⇒ `statusChips: { field: isActive }`, `Count` đếm `x => x.IsActive`. Bộ đặt sẵn `Activate` / `Deactivate` của hàng loạt gắn cứng cột `Status` kiểu enum (`batch-action-presets.yaml` `fieldDetect: "Status"`) ⇒ khai tầng 3 với đột biến `IsActive` (bool).
- **Duy nhất theo (HotelId, …):** `model.yaml` khai hai chỉ mục `UX_Warehouse_HotelId_Code` / `UX_Warehouse_HotelId_Name` ở `indexes` + `module.yaml → validation.uniqueFields` (Code, Name) để kiểm trùng đi qua `DuplicateValidator` trên repository có phạm vi và báo lỗi dưới đúng ô; KHÔNG `unique: true` ở trường (sẽ sinh chỉ mục một cột toàn hệ thống — sai DDL) (GAP G5).
- **Mã lỗi** (REQUIRED, LENGTH, DUPLICATE, MAIN_WAREHOUSE_CODE_LOCKED, MAIN_WAREHOUSE_NO_DEACTIVATE, MAIN_WAREHOUSE_NO_DELETE, USED_BY_ACTIVE_SERVICE, IN_USE, HOTEL_MISMATCH, NOT_FOUND): tên gợi ý của F-02-16; khung KHÔNG có sổ mã lỗi chuỗi cho module — `APIResponse.ErrorCode` là enum đóng của lõi, FE phân biệt lỗi nghiệp vụ bằng `Status` + `Message` (+ khoá trường `field` cho lỗi dưới đúng ô). Hợp đồng ghi đúng CÂU báo; tên mã giữ làm nhãn truy vết; riêng mã lô `BatchActionFailure.Code` (MAIN_WAREHOUSE_NO_DEACTIVATE, MAIN_WAREHOUSE_NO_DELETE, USED_BY_ACTIVE_SERVICE, IN_USE, NOT_FOUND) dùng chuỗi UPPER_SNAKE (GAP G1).
- **Danh sách (list):** đầu trang: `Thêm mới` (chính), `Lịch sử` (nút lõi), trợ giúp; KHÔNG `Xuất Excel` / `Nhập Excel`; ô chọn dòng ĐẦU TIÊN (trước STT); chọn xong hiện menu `Hành động (N)` + `✕ Bỏ chọn` (Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt — KHÔNG «Xuất đã chọn»); hàng chip trạng thái; lưới ≤ 8 cột; tìm ở TIÊU ĐỀ CỘT, không ô tìm nhanh (UI-02-16-5); rỗng do lọc: câu riêng + «Xóa bộ lọc»; lỗi tải: «Thử lại»; dòng mô tả dưới tiêu đề trang «Kho xuất mặc định của dịch vụ gắn sản phẩm là Kho chính» (chuyển từ đầu hộp M1 cũ) `[AI-PROPOSED]`. Xoá MỘT bản ghi = nút `Xoá` ở footer hộp Sửa (batch_gate) — đúng F-02-16 M2.
- **`listStandard`:** `exclude: [export, import]` + `reason` nêu «dev duyệt 2026-11-22» (R83 LS3 / LS3w); `pageSize: { default: 50, max: 100 }` (R83 LS8; R-02-16-19). KHÔNG khối `backend.export`, KHÔNG action Export / ImportTemplate / Import.
- **Thao tác hàng loạt:** `BatchDelete` theo `ICrudServiceSplit` của lõi (quyền Delete, bắt `ConfirmIrreversible`, kiểm Kho chính + tham chiếu từng dòng bằng `Validate` gom); `BatchActivate` / `BatchDeactivate` (quyền Edit) khai ở `model.yaml → root.batchActions.actions` kiểu tuỳ chỉnh (tầng 3; đột biến `IsActive` kiểu bool; `BatchDeactivate` thêm `preflight` kiểm Kho chính + kho xuất đang dùng bằng `Validate` gom) (GAP G2). Không có bước xác nhận trong bộ đặt sẵn ⇒ M6 là hộp `confirm` bespoke (extraScreens, STUB, `trigger: bulk`) gọi `CountReferencesBatch` rồi `BatchDeactivate` (GAP G4; helper lõi `createGuardedBulkConfirm`, recipe B24).
- **Hàm đếm DC-12:** biết đúng năm tham chiếu `Service.WarehouseId`, `TransactionItem.WarehouseId`, `StockMovement.WarehouseId`, `StockCount.WarehouseId`, `StockTransfer.FromWarehouseId` + `ToWarehouseId` (F-02-16 «Tác động bảng»); danh sách tham chiếu logic chưa chốt nơi giữ — QP-5 ở `MODULES.md` ⇒ tạm theo từng quy tắc `R-02-16-x` của chức năng `[NEEDS CONFIRMATION: QP-5]`.
- **Nhật ký:** một dòng `adm.Log` cho mỗi trường đổi, dạng "trường: cũ → mới" (A-67), `DepartmentId` = khách sạn; thêm, sửa, Ngừng sử dụng, bật lại, xoá đều ghi cùng giao dịch (R-02-16-18); thao tác hàng loạt: xem 9.18.
- **Phát sự kiện:** KHÔNG (R-02-16-15).
- **Quyền SSO & script SQL:** seed quyền (`Warehouse/Index · Edit · Delete` — Detail đã bỏ, A-145) là việc chạy tay của dev (script khuôn `sso-register-functions.sql`, `@AppCode = hms`, dự kiến `scripts/sql/2026-11-22_sso-071_warehouse.sql`); không chạy trên CSDL thật khi chưa duyệt (`14-Warehouse.md`). KHÔNG script dữ liệu khởi tạo.
- **Collation:** đề xuất `Vietnamese_100_CI_AS` (A-60 ◐) — CSDL thật phải không phân biệt hoa thường ⇒ `[NEEDS CONFIRMATION: dev xác nhận collation — A-60]`.

## 11. CategoryData

- **Enums:** _(không có)_ — module không có enum.
- **sqlCache:** _(không có)_ — `Warehouse` có `HotelId` ⇒ entity theo khách sạn KHÔNG được `[CategorySql]` / `ICategoryCacheService` (cache lõi theo tên kiểu, dùng chung mọi khách sạn — conventions §3 mục 4, A-84); khác prompt `14-Warehouse.md` («Cần kiểm»: «ô chọn nạp qua `categoryData`») — DEVIATION D1. Module Dịch vụ / MOD-08 / MOD-12 nạp ô chọn kho qua API có phạm vi.

## 12. Screen inventory

**5 màn** (đã `[dev duyệt 2026-11-21]`; chi tiết ở mục Giao diện của F-02-16 — M1–M4; M6 thêm theo quyết định dev 2026-11-22; BỎ M5 Nhập Excel): 2 màn top-level + 3 hộp xác nhận bespoke (extraScreens, STUB) + hộp xoá hàng loạt / kết quả là hộp của LÕI (không khai thành màn). Feature dựng ở `features/main/warehouse` — MÀN RIÊNG route FE `warehouse` (route BE `api/main/Warehouse`).

| Màn hình | Loại | Chức năng | API dùng | Quan hệ |
|---|---|---|---|---|
| `WarehouseList` (M1) | `list` | Danh sách phân trang 50 dòng (tối đa 100); ô chọn dòng đầu tiên (chỉ trang hiện tại); tìm ở tiêu đề cột (Mã, Tên, Trạng thái); hàng chip trạng thái (Tất cả · Sử dụng · Ngừng sử dụng, kèm số đếm); sắp theo Mã tăng dần; Kho chính kèm pill «Kho mặc định» cạnh Mã; nút trang: `Thêm mới`, `Lịch sử` (KHÔNG Xuất / Nhập); nút dòng: `Sửa` (bấm đúp dòng cũng mở); menu `Hành động (N)` + `✕ Bỏ chọn`: Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (mục phá huỷ CUỐI; KHÔNG «Xuất đã chọn»); rỗng do lọc: câu riêng + «Xóa bộ lọc»; lỗi tải: «Thử lại» | SearchPaged, Count, BatchDelete, BatchActivate, BatchDeactivate | — |
| `WarehouseForm` (M2) | `form-dialog` · dual · `md` | Thêm / sửa. Mã* (chữ, ≤ 50) · Tên* (chữ, ≤ 200) · Trạng thái (công tắc `IsActive`, bật sẵn). Kho chính: ô Mã + công tắc khoá thật (`disabled`) kèm lý do, `g-note` «Kho chính là kho mặc định: mã không đổi được, không ngừng sử dụng, không xoá», ẨN nút `Xoá`. Khi tắt công tắc bị chặn vì kho xuất của dịch vụ: thông báo lỗi trong hộp nêu ≤ 10 mã dịch vụ dạng nhãn kèm «và N dịch vụ khác», giữ hộp (UI-02-16-3). Nút: `Lưu` (chính; khoá khi form chưa hợp lệ hoặc đang xử lý), `Đóng` (luôn hiện), `Xoá` (chỉ khi sửa kho thường), biểu tượng hợp lệ; lỗi hiện dưới đúng ô | GetById, Create, Edit, Delete | — |
| `WarehouseDeleteConfirm` (M3) | `confirm` · `sm` | Xác nhận xoá "Xoá kho [Mã]?" — CHỈ hiện khi đếm tham chiếu = 0 (câu "Kho chưa có dịch vụ, giao dịch, biến động, kiểm kê hay chuyển kho nào; xoá xong mã và tên dùng lại được"); còn tham chiếu thì hiện lỗi "Không thể xoá vì đã có N bản ghi khác sử dụng" thay cho hộp này; nút `Xoá` (nguy hiểm, không nhận focus mặc định) / `Huỷ` | CountReferences, Delete | mở từ nút `Xoá` của M2 (không có ở Kho chính) |
| `WarehouseDeactivateConfirm` (M4) | `confirm` · `md` | Cảnh báo ngừng sử dụng khi còn tham chiếu: "Ngừng sử dụng kho?" nêu hậu quả (kho ẩn khỏi các ô chọn kho khi tạo mới, dữ liệu cũ giữ nguyên) + số theo từng bảng (Dịch vụ n · Giao dịch n · Biến động kho n · Kiểm kê n · Chuyển kho n) + dòng «Nên chuyển hết tồn của kho sang kho khác ở MOD-12 trước; nếu còn tồn thì vẫn chuyển ra được sau khi kho Ngừng sử dụng»; nút `Xác nhận` / `Từ chối`; Từ chối giữ hộp sửa | CountReferences, Edit | mở khi `Lưu` ở M2 với Trạng thái bật → tắt (khi không phải Kho chính và không là kho xuất của dịch vụ đang Sử dụng) |
| `WarehouseDeactivateBulkConfirm` (M6) | `confirm` · `md` | Xác nhận đặt Ngừng sử dụng hàng loạt: MỘT hộp chung nêu tổng số bản ghi đang tham chiếu + số của từng dòng; dòng bị chặn (Kho chính · kho xuất của dịch vụ đang Sử dụng) vẫn tính vào tổng và nêu «sẽ bị chặn (…)» ở chính dòng đó (máy chủ chặn ở bảng kết quả) `[điều phối 2026-11-22]`; nút `Xác nhận` / `Từ chối`; Từ chối không ghi gì; chỉ hiện khi danh sách đếm không rỗng | CountReferencesBatch, BatchDeactivate | mở từ menu hàng loạt của M1 |
| (hộp xoá hàng loạt + kết quả) | hộp của LÕI (`bulkDelete()` / `BulkResultDialog`) | Hộp xác nhận có ô "Tôi hiểu…" + bảng kết quả từng dòng — không tự thiết kế | BatchDelete | mở từ menu hàng loạt của M1 |

**Bố cục form (bằng lời):** ba ô xếp dọc — Mã, Tên, Trạng thái (công tắc) — MỘT khối `kind: form` không tiêu đề nhóm (3 ô < 5 ⇒ luật chia nhóm C30 KHÔNG áp dụng; M2 đơn giản ⇒ KHÔNG có nợ UI/UX). Các hành vi theo DỮ LIỆU DÒNG (khoá ô Mã + công tắc, `g-note`, ẩn nút `Xoá` ở Kho chính) và thông báo chặn «kho xuất của dịch vụ» là phần FE dựng tay (không có khoá trong `screens.yaml` — GAP G3). `Lịch sử` ở M1 là nút lõi (popup nhật ký) — không khai.

**Cột lưới M1:** ô chọn dòng · STT · Mã (đậm, tìm; Kho chính kèm pill «Kho mặc định») · Tên (tìm) · Trạng thái (cột icon `cell: status`, preset `active`, tìm kiểu bool; chip; dữ liệu cột = `IsActive`) · Ngày tạo · Ngày sửa. Trạng thái dùng cột bool chuẩn của khung (biểu tượng ✓ / ✗) như #1–#13 `[dev chốt cột icon]`; F-02-16 M1 viết "pill có viền («Sử dụng» / «Ngừng sử dụng»)" ⇒ DEVIATION D5 (điểm mở chung của các danh mục, nếu đổi: `cell: boolPill` + `onText` / `offText`, chữ nguyên văn không qua i18n).

**Hàng chip trạng thái:** một cột chính = Trạng thái (bit sử dụng / không sử dụng, tên `IsActive`) ⇒ chip CHỌN ĐƠN, kèm số đếm (5.2): `statusChips: { field: isActive }`.

**Danh sách (R83):** `exclude: [export, import]` (dev chốt); cỡ trang 50 / 100 ở `pageSize` (9.16).

## 📋 Dev verify checklist

- [x] Mục đích section đúng business intent? (dev đã chốt prep-prompt 2026-11-22)
- [x] Vocabulary shorthand đúng? (audit standard · permission standard, không Export · volume small · scope hotel)
- [x] Không Xuất / Nhập Excel, giữ chọn dòng + hàng loạt, màn riêng `warehouse`, cột `IsActive`? (dev chốt 2026-11-22)
- [ ] **CountReferences / CountReferencesBatch** (5.7, 5.8): quyền `Index`? (Q1) Máy chủ có ép xác nhận khi ngừng sử dụng còn tham chiếu (9.8, 9.17) — mặc định KHÔNG? (Q2)
- [ ] **Mã `KHO_CHINH` cho kho thường** (5.4 bước 2): chặn kể cả khi khách sạn chưa có dòng Kho chính? (Q4 — mặc định CÓ)
- [ ] **Thông điệp** MAIN_WAREHOUSE_CODE_LOCKED «Mã của Kho chính không đổi được» (do AI soạn — F-02-16): giữ? (Q3)
- [ ] **DTO đếm** (5.7): dòng `Service` mang `ActiveCount` + `ActiveCodes` (≤ 10 mã) — hình dạng do AI đề xuất (Q5)
- [ ] **Nhật ký lô** (9.18): MỘT dòng tổng kết cho cả lô (điều phối đã chốt; DEVIATION D7)
- [ ] Edge cases ⚠️ Verify: 9.5, 9.6, 9.8, 9.12, 9.13, 9.15, 9.17, 9.18, 9.19
- [ ] CategoryData: không enum, không sqlCache (H1)?

Đã `status: reviewed` (dev chốt 2026-11-22) → chạy `/analyst Module:Warehouse`.
