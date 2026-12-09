---
module: Zone
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-22
generator: /spec-prep
status: reviewed
---

# PRD — Zone (Khu vực)

> Đầu vào: `prep-prompt.md` (dev chốt 2026-11-22, KHÔNG sửa) · chức năng `_architecture/features/F-02-02-khu-vuc.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M4; R-02-02-1…19) · DDL `_architecture/sql-table/Zone.sql` (+ `Floor.sql`, `Room.sql` chỉ đọc) · `_architecture/enums.md` (`EZoneType`) · `_plan/prompts/08-Zone.md` · `MODULES.md` §9.8 · `_architecture/_session/conventions.md` §3 (H1: A-83, A-84).
> `status: reviewed` vì dev nói «chốt hết» cho mọi điểm của prep-prompt (2026-11-22); điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`.
> Mẫu cùng loại đã sinh để đối chiếu cấu trúc: `BookingStatus` (#3 — bộ list chuẩn đầy đủ: Xuất · Nhập · ô chọn dòng · hàng loạt · hộp M5/M6). KHÁC #3: bảng THEO KHÁCH SẠN (H1: có `HotelId` ⇒ `IHotelScoped`), có enum `Type`, chặn «còn con đang Sử dụng» (CHILD_ACTIVE) và «còn phòng khi đổi Type» (ZONE_HAS_ROOMS), HAI bảng chi-doc (`Floor`, `Room`), không có luật tập ký tự của `Code`, không seed.

## 0. Executive Summary

- **Mục đích module:** danh mục khu vực của MỘT khách sạn (khu phòng nghỉ, bếp, SPA, khu khác). Chỉ khu vực loại `Hotel` đang Sử dụng mới gán được cho phòng và hiện trên sơ đồ phòng; khách sạn cần ít nhất một khu vực loại `Hotel` trước khi tạo phòng (F-02-02 «Mục tiêu», R-02-02-9).
- **Stakeholders:** Quản trị viên (sửa danh mục) · module Tầng F-02-03 và Phòng F-02-05 (`Floor.ZoneId`, `Room.ZoneId`; đếm tham chiếu, chặn «còn con») · sơ đồ phòng (chỉ `Type = 0`).
- **Giá trị:** danh mục cấu hình theo khách sạn, tách bạch giữa các khách sạn ngay ở máy chủ (A-10, H1) — người dùng khách sạn A không đọc / sửa được khu vực khách sạn B.
- **Độ phức tạp:** Simple về dữ liệu (1 entity, 4 cột nghiệp vụ + `HotelId` + 4 cột kiểm toán, không bảng con) — nhưng là danh mục THEO KHÁCH SẠN ĐẦU TIÊN sinh bằng bộ sinh với H1 thật (`HotelScopedRepository`), có HAI bảng chi-doc (`Floor`, `Room`), ba loại chặn khi ghi (ZONE_HAS_ROOMS · CHILD_ACTIVE · IN_USE) và đủ bộ list chuẩn (Xuất · Nhập · hàng loạt).
- **Rủi ro chính:** (1) danh sách tham chiếu logic (DC-12) chưa chốt nơi giữ — QP-5 `[NEEDS CONFIRMATION: QP-5]`; (2) `Floor` và `Room` CHƯA có model / repository — chuỗi Zone TẠO (module #10 RoomType dùng lại `Room`) (xem 9.15); (3) nhật ký của thao tác hàng loạt: nguồn đòi từng dòng, khung ghi MỘT dòng tổng kết (xem 9.19); (4) Nhập Excel đi qua lớp phạm vi khách sạn H1 nhờ mỗi dòng gọi `Create` của dịch vụ — CHƯA chạy thật, bước BE phải có test (xem 9.17).
- **Ngoài phạm vi:** nút / menu / chuyển màn «Ngừng sử dụng các phòng của khu vực» (dev chốt 2026-11-22 — làm ở phần 2 cùng module Phòng #11; backlog); tab «Khu vực» nhúng trong hộp khách sạn (làm ở phần 2 của Hotel #7); ô chọn khu vực cho Tầng / Phòng (làm ở module đó, nạp qua API có phạm vi); dữ liệu khởi tạo (R-02-02-19: KHÔNG seed); phát sự kiện (không có).

## 1. Mục đích

Quản lý khu vực của khách sạn đang làm việc: thêm / sửa / xoá, ngừng sử dụng, nhập từ Excel, xuất ra Excel và thao tác nhiều dòng một lần. Mỗi khu vực thuộc đúng MỘT khách sạn; `HotelId` KHÔNG do giao diện gửi — máy chủ suy từ vai trò đang dùng (A-83) và ghi lúc tạo, bất biến sau đó (R-02-02-1). `Floor.ZoneId` và `Room.ZoneId` tham chiếu khu vực theo `Id` (không khoá ngoại vật lý — A-60).

Màn hình là MÀN RIÊNG trong menu (route `zone`), KHÔNG phải tab 3 của hộp khách sạn (dev chốt 2026-11-22, khác UI-02-02-6).

## 2. Schema attributes (vocabulary)

```yaml
audit: standard            # CreatedDate, CreatedUser, UpdatedDate, UpdatedUser (R-02-02-16, A-59)
naturalKey: (không dùng shorthand Code)   # Code KHÔNG có luật tập ký tự, sửa được sau khi tạo → xem §10
permission: standard+export  # Index / Edit / Delete + Export; Import dùng Edit (R67); hàng loạt theo quyền hành động đơn
volume: small              # vài khu vực / khách sạn (≪ 5000) — NHƯNG KHÔNG categoryData (entity theo khách sạn, A-84 mục 4)
crud: standard             # + Count (hàng chip) + CountReferences / CountReferencesBatch + BatchDelete / BatchActivate / BatchDeactivate + Export + ImportTemplate / Import
scope: hotel               # IHotelScoped (HotelId) — repository kế thừa HotelScopedRepository<,> (H1, A-84)
```

**Auto-extras** (từ `vocabulary.crud.autoExtras`): `GetByCode` KHÔNG sinh — module khác tham chiếu theo `Id`, không tra theo `Code` `[AI-PROPOSED]`; `EditZoneStatusCommand` KHÔNG sinh — `Status` là bit bật / tắt đi cùng form sửa (A-60); bật / tắt hàng loạt là `BatchActivate` / `BatchDeactivate` (5.10, 5.11).

## 3. SQL DDL

**Bảng sở hữu:** `Zone` · Nguồn DDL: `{app_contracts}/_architecture/sql-table/Zone.sql` (bản chép dưới đây chỉ để đọc — nguồn sự thật là tệp bảng, rules.md A3).

```sql
-- ────────────────────────────────────────────────────────────────────────────
-- 1. Zone — Khu vực (root, THEO KHÁCH SẠN; MOD-02 F02)
-- ────────────────────────────────────────────────────────────────────────────
CREATE TABLE dbo.Zone (
    Id            int            IDENTITY(1,1) NOT NULL,
    HotelId       int            NOT NULL,   -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(200)  NOT NULL,
    Type          tinyint        NOT NULL CONSTRAINT DF_Zone_Type DEFAULT (3),   -- EZoneType: 0 Hotel, 1 Kitchen, 2 SPA, 3 Other
    Status        bit            NOT NULL CONSTRAINT DF_Zone_Status DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (A-59)
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_Zone PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Zone_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Zone_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Zone_Type CHECK (Type IN (0, 1, 2, 3))
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Zone_HotelId_Code ON dbo.Zone (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Zone_HotelId_Name ON dbo.Zone (HotelId, Name);
```

> Hai chỉ mục duy nhất là chỉ mục THƯỜNG theo cặp `(HotelId, …)`, không lọc theo `Status`; so hoa thường theo collation CSDL (A-60) — nên "a1" trùng "A1" TRONG CÙNG khách sạn và bản ghi Ngừng sử dụng vẫn giữ chỗ (R-02-02-4). Khách sạn khác dùng lại cùng Mã / Tên được.

### Bảng dùng chung (tự tạo nếu thiếu)

| Entity | Vai trò | Nguồn DDL | Tạo | Dùng để |
|---|---|---|---|---|
| `Floor` | `(lookup, external)` — chỉ đọc, F-02-03 (module Tầng) sở hữu | `{app_contracts}/_architecture/sql-table/Floor.sql` | model + repository (B2; hiện CHƯA có — entity-reuse-check 2026-11-22) | ĐẾM tầng đang Sử dụng theo `ZoneId` (chặn Ngừng sử dụng, R-02-02-11) và đếm tham chiếu `Floor.ZoneId` (DC-12; có `IX_Floor_ZoneId`). Có `HotelId` ⇒ cài `IHotelScoped`, repository kế thừa `HotelScopedRepository<,>`. KHÔNG controller / dịch vụ / DTO; KHÔNG dán DDL vào PRD; KHÔNG sửa DDL. |
| `Room` | `(lookup, external)` — chỉ đọc, F-02-05 (module Phòng) sở hữu | `{app_contracts}/_architecture/sql-table/Room.sql` | model + repository (B2; hiện CHƯA có; module #10 RoomType cũng cần — chuỗi Zone tạo TRƯỚC) | ĐẾM phòng đang Sử dụng theo `ZoneId` (R-02-02-11), đếm phòng khi đổi `Type` (R-02-02-10) và đếm tham chiếu `Room.ZoneId` (DC-12; có `IX_Room_ZoneId`). Có `HotelId` ⇒ như `Floor`. KHÔNG controller / dịch vụ / DTO; KHÔNG sửa DDL. |
| `ApplicationUser` | `(lookup, external)` Core | — | không (lõi) | cột kiểm toán `CreatedUser` / `UpdatedUser` — gắn tên qua dịch vụ ánh xạ người dùng của lõi. |

## 4. Entity tree

```
Zone (root, IAggregateRoot, IHotelScoped)         — no children (single-entity); module = controller = entity = Zone
├── (đọc) Floor@Main                              — lookup, external, IHotelScoped; chỉ đếm Floor.ZoneId (không con, không cascade)
└── (đọc) Room@Main                               — lookup, external, IHotelScoped; chỉ đếm Room.ZoneId (không con, không cascade)
```

**Atomic API scopes:**
- Create → INSERT `Zone` (+ nhật ký từng trường); `HotelId` do máy chủ gán từ ngữ cảnh
- Edit → UPDATE `Zone` (+ nhật ký MỘT dòng mỗi trường đổi); đổi `Type`: xem 9.6; `Status` true → false: xem 9.7, 9.8
- Delete → REJECT khi còn `Floor` / `Room` tham chiếu (đếm ở dịch vụ, KHÔNG có FK / DB cascade), ngược lại DELETE thật một dòng; KHÔNG xoá mềm (R-02-02-14)
- BatchDelete → như Delete nhưng TỪNG dòng: dòng còn tham chiếu bị loại (IN_USE), các dòng khác vẫn xoá
- BatchActivate / BatchDeactivate → UPDATE `Status`, `UpdatedDate`, `UpdatedUser` từng dòng; BatchDeactivate: dòng còn tầng / phòng đang Sử dụng bị chặn (CHILD_ACTIVE)
- Import → INSERT từng dòng hợp lệ của tệp Excel (qua `Create`, cùng guard với hộp Thêm — trong CÙNG phạm vi khách sạn)

## 5. Functions / Endpoints

**Quick nav:** [SearchPaged](#51-searchpaged) · [Count](#52-count) · [GetById](#53-getbyid) · [Create](#54-create) · [Edit](#55-edit) · [Delete](#56-delete) · [CountReferences ⭐](#57-countreferences) · [CountReferencesBatch ⭐](#58-countreferencesbatch) · [BatchDelete ⭐](#59-batchdelete) · [BatchActivate](#510-batchactivate) · [BatchDeactivate ⭐](#511-batchdeactivate) · [Export ⭐](#512-export) · [ImportTemplate](#513-importtemplate) · [Import ⭐](#514-import)

Mọi endpoint chỉ xử lý khách sạn đang làm việc (suy từ vai trò — A-83; KHÔNG có tham số `HotelId`). Đơn vị của vai trò chưa gán khách sạn ⇒ máy chủ từ chối cả module (fail-closed của H1) `[AI-PROPOSED: câu chữ do lõi H1 quyết]`.

---

### 5.1 SearchPaged
**`GET /api/main/Zone/SearchPaged`** · Permission: Index

**Input fields:**
| Field | Type | Required | Default | Note |
|---|---|---|---|---|
| PageIndex | int | no | 1 | 1-based |
| PageSize | int | no | **50** (R-02-02-18) | tối đa **100** (`listStandard.pageSize`, spec-lint R83 LS8) — xem 9.16 |
| SortBy / SortType | string | no | `Code` / tăng dần (R-02-02-18) | cho phép sắp theo: Id, Code, Name, Type, Status, CreatedDate, UpdatedDate |
| Code | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Mã) |
| Name | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Tên) |
| Type | list | no | — | lọc theo Loại, CHỌN NHIỀU (ô tìm ở tiêu đề cột Loại) |
| Status | bool | no | — | lọc Sử dụng / Ngừng sử dụng (ô tìm ở cột Trạng thái + hàng chip, xem 5.2) |

**Business behavior — Filter:**
1. Tìm theo Mã (chứa chuỗi, không phân biệt hoa thường).
2. Tìm theo Tên (chứa chuỗi, không phân biệt hoa thường).
3. Lọc theo Loại: một hay nhiều giá trị trong {Khu phòng nghỉ, Bếp, SPA, Khác}; bỏ trống = mọi loại.
4. Lọc theo Trạng thái (một giá trị: Sử dụng hoặc Ngừng sử dụng; bỏ trống = Tất cả).
5. KHÔNG có ô tìm nhanh riêng ngoài lưới (UI-02-02-2, luật L4); "tìm theo `Code` hoặc `Name`" của luồng Xem vẫn làm được bằng hai ô ở tiêu đề cột.
6. Chỉ trả khu vực của khách sạn đang làm việc (R-02-02-1).

**Business behavior — Sort:** mặc định `Code` tăng dần (R-02-02-18, OQ-M02-022 còn mở — dùng mặc định); `SortBy` không hợp lệ ⇒ rơi về mặc định, không báo lỗi.

**Outcomes:**
- Trả danh sách phân trang kèm tổng số dòng và thông tin trang.
- Cột hiển thị: STT · Mã · Tên · Loại · Trạng thái · Ngày tạo · Ngày sửa (F-02-02, bảng Tác động bảng — SELECT).

**Edge cases:** [9.5](#95-khách-sạn-khác--đơn-vị-chưa-gán-khách-sạn) · [9.16](#916-cỡ-trang-mặc-định-50-tối-đa-100)

---

### 5.2 Count
**`GET /api/main/Zone/Count`** · Permission: Index

**Why exist:** hàng chip trạng thái "Tất cả · Sử dụng · Ngừng sử dụng" kèm số đếm ở đầu danh sách (M1) — số bản ghi theo từng giá trị Trạng thái.

**Input fields:** cùng bộ lọc với SearchPaged, TRỪ cột Trạng thái (chính cột chip) và phân trang.

**Business behavior:**
1. Áp bộ lọc Mã / Tên / Loại đang có (nếu người dùng đã gõ ở tiêu đề cột).
2. Đếm số bản ghi theo Sử dụng, Ngừng sử dụng TRONG khách sạn đang làm việc; "Tất cả" = tổng hai nhóm.

**Outcomes:** trả hai số đếm (Sử dụng, Ngừng sử dụng) + tổng.

---

### 5.3 GetById
**`GET /api/main/Zone/GetById/{id}`** · Permission: Index

**Input fields:** `id` (int, bắt buộc).

**Business behavior:** nạp lại bản ghi MỚI NHẤT theo Id trước khi mở hộp sửa (F-02-02 — luồng Sửa bước 1).

**Outcomes:**
- Có bản ghi → trả đủ Mã, Tên, Loại, Trạng thái, các cột kiểm toán.
- Không còn bản ghi → báo "Dữ liệu không tồn tại" (NOT_FOUND).
- Bản ghi thuộc khách sạn KHÁC → từ chối ở máy chủ, không trả dữ liệu (R-02-02-1, HOTEL_MISMATCH; kể cả gọi thẳng API).

**Edge cases:** [9.5](#95-khách-sạn-khác--đơn-vị-chưa-gán-khách-sạn) · [9.10](#910-sửa-hoặc-xoá-bản-ghi-không-còn)

---

### 5.4 Create
**`POST /api/main/Zone/Create`** · Permission: Edit

**Input fields:**
| Field | Type | Required | Validation | Nguồn |
|---|---|---|---|---|
| Code | string | yes | bỏ khoảng trắng đầu / cuối rồi mới kiểm; ≤ 50; duy nhất theo khách sạn | R-02-02-2, R-02-02-4; BR-M02-005, BR-M02-151 |
| Name | string | yes | bỏ khoảng trắng đầu / cuối; ≤ **200** (tính sau khi bỏ khoảng trắng); duy nhất theo khách sạn | R-02-02-3, R-02-02-4; BR-M02-006, BR-M02-151 |
| Type | enum | yes | chỉ 0 Hotel · 1 Kitchen · 2 SPA · 3 Other; mặc định 3; máy chủ kiểm miền | R-02-02-7; BR-M02-023 |
| Status | bool | no | mặc định bật (Sử dụng) | R-02-02-15; BR-M02-009 |

**Business behavior:**
1. Bỏ khoảng trắng đầu / cuối của Mã và Tên, rồi kiểm bắt buộc, độ dài, miền của Loại (kiểm ở máy chủ, kể cả gọi thẳng API).
2. Kiểm trùng Mã rồi trùng Tên với MỌI khu vực CỦA KHÁCH SẠN ĐANG LÀM VIỆC, kể cả khu vực Ngừng sử dụng, không phân biệt hoa thường (R-02-02-4).
3. Ghi `HotelId` = khách sạn của vai trò (KHÔNG nhận từ giao diện — R-02-02-1); điền ngày tạo / người tạo (người đang đăng nhập); người dùng không nhập (R-02-02-16).
4. Ghi bản ghi; ghi nhật ký thao tác cùng giao dịch (R-02-02-17, A-67).
5. Hộp thoại đóng và danh sách nạp lại; nếu Loại = Khác thì giao diện hiện thêm toast cảnh báo mềm (9.11; máy chủ KHÔNG chặn).

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Mã / Tên rỗng → "Mã không được để trống" / "Tên không được để trống" dưới đúng ô (REQUIRED).
- Vượt độ dài → "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" (LENGTH) `[AI đề xuất câu chữ — F-02-02]`.
- Loại ngoài miền → "Loại khu vực không hợp lệ" dưới ô Loại (TYPE_INVALID) `[AI đề xuất câu chữ — F-02-02]`.
- Mã trùng → "Mã đã tồn tại"; Tên trùng → "Tên đã tồn tại" (DUPLICATE; dưới đúng ô, không ghi — R-02-02-6).

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng) · [9.3](#93-mã--tên-rỗng--vượt-độ-dài--loại-ngoài-miền) · [9.5](#95-khách-sạn-khác--đơn-vị-chưa-gán-khách-sạn) · [9.11](#911-cảnh-báo-mềm-khi-loại-là-khác)

---

### 5.5 Edit
**`PUT /api/main/Zone/Edit`** · Permission: Edit

**Input fields:** như Create + `Id` (bắt buộc). Không có trường xác nhận phụ.

**Business behavior:**
1. Nạp bản ghi theo Id; không còn ⇒ báo không tồn tại; thuộc khách sạn khác ⇒ từ chối (R-02-02-1).
2. Bỏ khoảng trắng đầu / cuối, kiểm như Create; kiểm trùng LOẠI TRỪ chính bản ghi đang sửa (R-02-02-6). `Code` sửa được sau khi tạo; `HotelId` KHÔNG đổi (R-02-02-1).
3. Đổi `Type` sang giá trị khác `Hotel` khi khu vực còn phòng (`Room.ZoneId` = Id, mọi trạng thái) ⇒ CHẶN "Khu vực đang có phòng, không thể đổi sang loại khác Hotel" dưới ô Loại (R-02-02-10, ZONE_HAS_ROOMS; OQ-M02-013 — mặc định chặn cứng). Chỉ kiểm khi giá trị `Type` ĐỔI `[AI-PROPOSED]`.
4. `Status` đổi true → false: (a) còn tầng HOẶC phòng đang Sử dụng ⇒ CHẶN, nêu số tầng + số phòng đang Sử dụng (R-02-02-11, CHILD_ACTIVE; KHÔNG nút chuyển màn — quyết định 3); (b) không còn nhưng đếm tham chiếu (DC-12: `Floor.ZoneId` + `Room.ZoneId`) > 0 ⇒ cảnh báo M4 nêu số theo từng bảng, chỉ ghi khi người dùng xác nhận (R-02-02-13) — bước của giao diện, máy chủ KHÔNG ép cờ xác nhận `[AI-PROPOSED; NEEDS CONFIRMATION: Q3]`. Đổi false → true: không điều kiện.
5. Ghi người sửa / ngày sửa (R-02-02-16); ghi nhật ký MỘT dòng cho mỗi trường đổi (R-02-02-17, A-67).
6. Đóng hộp thoại, nạp lại danh sách.

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Bản ghi không còn → "Dữ liệu không tồn tại" (NOT_FOUND).
- Trùng / sai định dạng → như Create.
- Đổi Loại khi còn phòng → ZONE_HAS_ROOMS (câu ở bước 3).
- Ngừng sử dụng khi còn tầng / phòng đang Sử dụng → CHILD_ACTIVE: "Khu vực còn N tầng và M phòng đang Sử dụng, không thể ngừng sử dụng" `[AI đề xuất câu chữ — F-02-02]`.

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng) · [9.4](#94-đổi-mã-khi-bản-ghi-khác-đang-tham-chiếu) · [9.6](#96-đổi-loại-sang-khác-hotel-khi-còn-phòng) · [9.7](#97-ngừng-sử-dụng-khi-còn-tầng-hoặc-phòng-đang-sử-dụng) · [9.8](#98-ngừng-sử-dụng-khi-chỉ-còn-tham-chiếu-đã-ngừng) · [9.10](#910-sửa-hoặc-xoá-bản-ghi-không-còn) · [9.20](#920-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá)

---

### 5.6 Delete
**`DELETE /api/main/Zone/Delete/{id}`** · Permission: Delete

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Nạp bản ghi; không còn ⇒ báo không tồn tại; thuộc khách sạn khác ⇒ từ chối.
2. Đếm bản ghi `Floor` và `Room` đang tham chiếu `ZoneId` (DC-12, R-02-02-14) — MỌI trạng thái, không chỉ đang Sử dụng.
3. Tổng > 0 ⇒ CHẶN, giữ bản ghi; người dùng chỉ còn cách Ngừng sử dụng (theo điều kiện 5.5 bước 4).
4. Tổng = 0 ⇒ xoá THẬT một dòng (không xoá mềm), ghi nhật ký cùng giao dịch (R-02-02-17).
5. Mã / Tên của bản ghi đã xoá thật được dùng lại (R-02-02-5).

**Outcomes:**
- Xoá được → trả bản ghi vừa xoá; đóng hộp thoại, nạp lại danh sách.
- Còn tham chiếu → "Không thể xoá vì đã có N bản ghi khác sử dụng" (IN_USE; N = số `Floor` + số `Room`).
- Không còn → "Dữ liệu không tồn tại".

**Edge cases:** [9.9](#99-xoá-khi-còn-tham-chiếu) · [9.10](#910-sửa-hoặc-xoá-bản-ghi-không-còn) · [9.20](#920-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá)

---

### 5.7 CountReferences ⭐
**`GET /api/main/Zone/CountReferences/{id}`** · Permission: Index `[AI-PROPOSED]` — xem QUESTION Q2

**Why exist:** F-02-02 buộc giao diện biết số tham chiếu TRƯỚC khi hiện hộp: (a) Xoá — đếm trước, có tham chiếu thì chặn và KHÔNG hiện xác nhận xoá (luồng Xoá bước 1–3); (b) đổi Trạng thái bật → tắt rồi Lưu — nếu còn tầng / phòng đang Sử dụng thì hiện `g-note` nêu số (R-02-02-11); nếu chỉ còn tham chiếu đã ngừng thì hiện cảnh báo M4 kèm số theo từng bảng (R-02-02-13). Máy chủ Delete / Edit vẫn tự đếm lại (không tin giao diện).

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Nạp khu vực theo `id` qua repository có phạm vi (`ExistsAsync`) TRƯỚC khi đếm — hàm THEO ID của entity theo khách sạn (`A-84 §3` `[điều phối 2026-11-22]`): Id của khu vực khách sạn KHÁC ⇒ từ chối 403 (`HotelAccessDeniedException`, R-02-02-1), KHÔNG đếm, KHÔNG trả số; Id không còn ⇒ danh sách rỗng (không báo lỗi).
2. Sau khi bản ghi đã nạp được: đếm `Floor` có `ZoneId` = id và `Room` có `ZoneId` = id TRONG khách sạn đang làm việc (hai bảng chi-doc `Floor` / `Room` — repository có phạm vi).
3. Trả danh sách (tên bảng, tổng số lượng, số đang Sử dụng) — một phần tử cho mỗi bảng có tổng > 0 (`Floor`, `Room`); danh sách rỗng = không bị cản (hoặc Id không còn); N của IN_USE = cộng các tổng `[AI-PROPOSED — cùng hình dạng với #3, thêm số đang Sử dụng cho CHILD_ACTIVE]`.
4. Nguồn mã đếm: R-02-02-10 (đếm `Room` khi đổi Type), R-02-02-11 (đếm đang Sử dụng), R-02-02-13 / R-02-02-14 (DC-12). Thêm bảng tham chiếu khác về sau không đổi giao diện (QP-5).

**Outcomes:** trả danh sách tham chiếu theo từng bảng; tổng = 0 nghĩa là xoá / ngừng sử dụng không bị cản và không cảnh báo; số đang Sử dụng > 0 nghĩa là Ngừng sử dụng sẽ bị chặn (CHILD_ACTIVE); Id không còn ⇒ danh sách rỗng; Id khách sạn khác ⇒ 403, không có số đếm (HOTEL_MISMATCH — `A-84 §3` `[điều phối 2026-11-22]`).

**Performance:** hai phép đếm có chỉ mục `IX_Floor_ZoneId`, `IX_Room_ZoneId` (đã có trong DDL).
**Security:** chỉ đọc, chỉ số đếm theo bảng, không lộ dữ liệu tầng / phòng; chỉ trong khách sạn của vai trò. **Edge cases:** [9.7](#97-ngừng-sử-dụng-khi-còn-tầng-hoặc-phòng-đang-sử-dụng) · [9.8](#98-ngừng-sử-dụng-khi-chỉ-còn-tham-chiếu-đã-ngừng) · [9.9](#99-xoá-khi-còn-tham-chiếu) · [9.15](#915-đếm-tham-chiếu-khi-bảng-floor--room-chưa-có)

---

### 5.8 CountReferencesBatch ⭐
**`POST /api/main/Zone/CountReferencesBatch`** · Permission: Index `[AI-PROPOSED]` — xem QUESTION Q2

**Why exist:** M6 cần MỘT hộp xác nhận chung nêu TỔNG số bản ghi đang tham chiếu và số của TỪNG dòng đã chọn; gọi `CountReferences/{id}` N lần (≤ 100 dòng một trang) là N cuộc gọi — nên khai một hàm đếm theo lô `[AI-PROPOSED — prep-prompt chỉ nêu hành vi, không nêu hàm; mẫu BookingStatus #3]`.

**Input fields:** thân yêu cầu = danh sách Id đã chọn (kiểu `BatchActionRequest` của lõi, chỉ dùng `SelectedIds`); POST vì danh sách Id dài, giống `Export` chế độ dòng đã chọn.

**Business behavior:**
1. Nạp các dòng đã chọn qua repository có phạm vi (`GetByIdsAsync`) TRƯỚC khi đếm — hàm THEO ID (`A-84 §3` `[điều phối 2026-11-22]`): trong `SelectedIds` có BẤT KỲ Id thuộc khách sạn KHÁC ⇒ từ chối CẢ lô 403 (`HotelAccessDeniedException`, R-02-02-1), không trả một phần, không đếm; Id không còn ⇒ bị bỏ qua.
2. Chỉ xét các dòng đang `Status = true` trong số đã nạp; dòng đã Ngừng sử dụng hoặc không còn bị bỏ qua.
3. Một truy vấn gom `Floor` và một truy vấn gom `Room` theo `ZoneId` cho cả lô (không N truy vấn).
4. Trả danh sách (Id, Mã, Tên, số tham chiếu, số đang Sử dụng) — một phần tử cho mỗi dòng có số tham chiếu > 0. Hộp M6 tính MỌI dòng trong danh sách vào tổng, KỂ CẢ dòng có số đang Sử dụng > 0; riêng dòng đó nêu thêm «sẽ bị chặn» ngay tại dòng (còn N tầng / phòng đang Sử dụng (tổng, DTO lô chỉ có một ActiveCount)) — máy chủ vẫn chặn CHILD_ACTIVE ở bảng kết quả hàng loạt dù người dùng xác nhận `[điều phối 2026-11-22; thống nhất với RoomType #10 / ServiceType #13]`. Danh sách rỗng ⇒ giao diện KHÔNG hiện M6 mà gọi thẳng `BatchDeactivate`.

**Outcomes:** danh sách tham chiếu theo từng dòng; số Id vượt `maxBatchSize` (100) ⇒ bị từ chối như các hàm lô khác; có Id khách sạn khác ⇒ 403 cả lô (HOTEL_MISMATCH); Id không còn ⇒ bỏ qua.
**Performance:** hai `COUNT … GROUP BY ZoneId` có chỉ mục. **Security:** chỉ số đếm theo dòng, trong khách sạn của vai trò; Id khách sạn khác bị từ chối trước khi đếm (không dò được số tầng / phòng của khách sạn khác).

---

### 5.9 BatchDelete ⭐
**`POST /api/main/Zone/BatchDelete`** · Permission: Delete

**Input fields:** `BatchActionRequest` của lõi — `SelectedIds` (Id đã chọn, chỉ trong trang hiện tại, ≤ 100), `ConfirmIrreversible` (đặt true sau ô "Tôi hiểu…" của hộp xác nhận lõi), `DryRun?`, `IdempotencyKey?`.

**Business behavior:**
1. Chưa có `ConfirmIrreversible = true` ⇒ bộ thực thi lô từ chối, không xoá gì.
2. Kiểm TỪNG dòng độc lập: không còn (hoặc thuộc khách sạn khác — không thấy được) ⇒ NOT_FOUND; còn `Floor` / `Room` tham chiếu ⇒ IN_USE "Không thể xoá vì đã có N bản ghi khác sử dụng" (R-02-02-14) — kiểm bằng MỘT truy vấn gom mỗi bảng cho cả lô (cùng luật với Delete đơn, đối xứng child-guard R57).
3. Dòng hợp lệ (không tham chiếu) được xoá THẬT; dòng bị chặn GIỮ NGUYÊN; các dòng khác vẫn xoá.
4. Trả bảng kết quả từng dòng (thành công / lỗi + lý do) cho hộp kết quả hàng loạt của lõi.

**Outcomes:** kết quả lô (tổng thành công, tổng lỗi, danh sách dòng lỗi + lý do).
**Nhật ký:** xem 9.19. **Edge cases:** [9.9](#99-xoá-khi-còn-tham-chiếu) · [9.19](#919-nhật-ký-của-thao-tác-hàng-loạt) · [9.20](#920-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá)

---

### 5.10 BatchActivate
**`POST /api/main/Zone/BatchActivate`** · Permission: Edit

**Input fields:** `BatchActionRequest` — `SelectedIds` (≤ 100).

**Business behavior:**
1. Đặt `Status = true` cho TỪNG dòng; không còn ⇒ NOT_FOUND (ghi lý do vào kết quả dòng đó, các dòng khác vẫn xử lý).
2. Dòng đã Sử dụng ⇒ coi là xong (không đổi, không ghi lại).
3. Điền `UpdatedDate` / `UpdatedUser` cho dòng đổi (R-02-02-16).
4. KHÔNG cần xác nhận (bật lại làm được ngay). Trả bảng kết quả từng dòng.

**Outcomes:** kết quả lô như 5.9. **Edge cases:** [9.19](#919-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.11 BatchDeactivate ⭐
**`POST /api/main/Zone/BatchDeactivate`** · Permission: Edit

**Input fields:** `BatchActionRequest` — `SelectedIds` (≤ 100).

**Business behavior:**
1. Đặt `Status = false` cho TỪNG dòng; không còn ⇒ NOT_FOUND; dòng đã Ngừng sử dụng ⇒ coi là xong.
2. Mỗi dòng áp ĐÚNG luật như Edit đơn: còn tầng HOẶC phòng đang Sử dụng ⇒ dòng đó BỊ CHẶN (CHILD_ACTIVE, nêu số tầng + số phòng đang Sử dụng), các dòng khác vẫn xử lý (R-02-02-11). Kiểm bằng MỘT truy vấn gom mỗi bảng cho cả lô (`Validate`, R53.R).
3. Bước CẢNH BÁO nằm ở giao diện (M6): giao diện gọi 5.8 trước; danh sách trả về không rỗng ⇒ hiện MỘT hộp xác nhận chung (tổng số bản ghi đang tham chiếu + số từng dòng, R-02-02-13; dòng còn tầng / phòng đang Sử dụng được nêu «sẽ bị chặn» `[điều phối 2026-11-22]`); Xác nhận ⇒ gọi hàm này cho MỌI dòng đã chọn; Từ chối ⇒ KHÔNG gọi, không ghi gì. Danh sách rỗng ⇒ gọi thẳng, không hộp.
4. Máy chủ KHÔNG ép cờ xác nhận ở đây `[AI-PROPOSED — cùng lựa chọn với Edit đơn, 5.5 bước 4; NEEDS CONFIRMATION: Q3]`.
5. Điền `UpdatedDate` / `UpdatedUser`. Trả bảng kết quả từng dòng.

**Outcomes:** kết quả lô như 5.9 (dòng bị chặn nằm ở danh sách lỗi với mã CHILD_ACTIVE).
**Edge cases:** [9.7](#97-ngừng-sử-dụng-khi-còn-tầng-hoặc-phòng-đang-sử-dụng) · [9.18](#918-ngừng-sử-dụng-hàng-loạt) · [9.19](#919-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.12 Export ⭐
**`POST /api/main/Zone/Export`** · Permission: Export (quyền RIÊNG, không dùng `Index`)

**Input fields:** `ExportRequest<ZoneSearchPagedCommand>` của lõi — HAI chế độ trong một endpoint: (a) bộ lọc / tìm kiếm / thứ tự đang áp (nút `Xuất Excel` ở đầu trang); (b) `SelectedIds` (mục `Xuất đã chọn` của menu hàng loạt).

**Business behavior:**
1. Chế độ (a): xuất TOÀN BỘ bản ghi khớp bộ lọc và tìm kiếm đang áp (KHÔNG chỉ trang đang xem), theo thứ tự đang sắp, CHỈ của khách sạn đang làm việc. Chế độ (b): xuất đúng các Id đã chọn (Id thuộc khách sạn khác không thấy được).
2. Cột: Mã · Tên · Loại · Trạng thái · Ngày tạo · Ngày sửa `[AI-PROPOSED: prep-prompt chốt đúng sáu cột này, không STT, không «Người tạo»]`. Loại xuất nhãn tiếng Việt của enum (Khu phòng nghỉ / Bếp / SPA / Khác); Trạng thái xuất chữ "Sử dụng" / "Ngừng sử dụng" `[AI-PROPOSED]`.
3. Tên tệp tải về do lõi nối `_yyyyMMddHHmmss`. Cấu hình cột ở `model.yaml → root.backend.export`.

**Outcomes:** tệp Excel; không có bản ghi nào khớp ⇒ tệp chỉ có đầu cột. **Edge cases:** [9.17](#917-xuất-excel-theo-bộ-lọc-và-theo-dòng-đã-chọn)

---

### 5.13 ImportTemplate
**`GET /api/main/Zone/ImportTemplate`** · Permission: Edit (R67)

**Business behavior:** trả tệp mẫu Excel bốn cột **Mã · Tên · Loại · Trạng thái** (sinh từ khai báo nhập của module, khung lõi `CatalogImportBase`), kèm ghi chú luật nhập (Mã ≤ 50; Tên ≤ 200; Loại nhận tên / nhãn / số — Hotel · Kitchen · SPA · Other / Khu phòng nghỉ · Bếp · SPA · Khác / 0–3, để trống = Khác; Trạng thái để trống = Sử dụng) và một dòng ví dụ `[AI-PROPOSED: cột và giá trị trống theo prep-prompt]`.

---

### 5.14 Import ⭐
**`POST /api/main/Zone/Import`** (tệp `.xlsx` + tham số `dryRun`) · Permission: Edit (R67; prompt module 08 liệt kê `Import` nhưng khung không có quyền Import riêng — xem DEVIATION D4)

**Input fields:** tệp Excel theo mẫu 5.13; `dryRun` (true = chỉ kiểm, không ghi).

**Business behavior:**
1. Hộp thoại nhập của lõi: tải mẫu · chọn tệp · MÔ PHỎNG (`dryRun = true`) kiểm TOÀN BỘ tệp, báo lỗi theo số dòng · người dùng xác nhận thì mới ghi (`dryRun = false`) (M5).
2. Mỗi dòng áp ĐÚNG R-02-02-2 đến R-02-02-7: bỏ khoảng trắng đầu / cuối, bắt buộc, độ dài, miền của Loại, KHÔNG trùng `Code` / `Name` với CSDL của CÙNG KHÁCH SẠN (kể cả bản ghi Ngừng sử dụng) VÀ KHÔNG trùng giữa các dòng trong tệp (không phân biệt hoa thường). Lượt mô phỏng phải báo trùng như lượt nhập thật (RD-76 / R85).
3. `Loại` để trống = Khác; `Trạng thái` để trống = true `[giá trị chữ khác 1/0 — NEEDS CONFIRMATION: Q4]`.
4. CHỈ THÊM mới — không cập nhật bản ghi có sẵn; mỗi dòng ghi qua `Create` (cùng guard với hộp Thêm): `HotelId` do máy chủ gán từ vai trò — tệp KHÔNG có cột khách sạn; điền `CreatedDate` / `CreatedUser`, ghi nhật ký như thêm tay (R-02-02-17).
5. Lỗi cấp tệp: tệp rỗng / sai mẫu / vượt trần số dòng (2.000, mặc định của khung) ⇒ "Tệp không đúng mẫu hoặc không có dữ liệu", không ghi.

**Outcomes:**
- Trả kết quả từng dòng (số dòng 1-based của Excel, đúng / sai + lý do — REQUIRED / LENGTH / TYPE_INVALID / DUPLICATE) + tổng thành công / thất bại.
- Lượt mô phỏng không ghi dòng nào. Lượt nhập thật: khung lõi ghi từng dòng hợp lệ, bỏ qua dòng lỗi và báo số dòng — F-02-02 không nói tệp còn dòng lỗi có bị chặn cả tệp không `[AI-PROPOSED; NEEDS CONFIRMATION: Q4]`.

**Edge cases:** [9.17](#917-nhập-excel-trong-phạm-vi-khách-sạn)

## 6. Validation rules

| Field | Rules | Source |
|---|---|---|
| HotelId | máy chủ gán từ vai trò (A-83) · KHÔNG nhận từ giao diện / tệp nhập · bất biến sau khi tạo · mọi truy vấn lọc theo nó; bản ghi khách sạn khác ⇒ từ chối | R-02-02-1; BR-M02-001/002; A-10, A-83, A-84; DDL `Zone.HotelId` |
| Code | bắt buộc · bỏ khoảng trắng đầu / cuối trước khi kiểm và lưu · ≤ 50 · KHÔNG có luật tập ký tự (khác BookingStatus) · duy nhất THEO KHÁCH SẠN không phân biệt hoa thường, tính cả bản ghi Ngừng sử dụng · SỬA ĐƯỢC sau khi tạo | R-02-02-2, R-02-02-4, R-02-02-5, R-02-02-6; BR-M02-005/008/151; DDL `CK_Zone_Code`, `UX_Zone_HotelId_Code` |
| Name | bắt buộc · bỏ khoảng trắng đầu / cuối · ≤ **200** (đếm sau khi bỏ khoảng trắng) · duy nhất theo khách sạn như Code | R-02-02-3, R-02-02-4, R-02-02-5, R-02-02-6; BR-M02-006/008/151; DDL `CK_Zone_Name`, `UX_Zone_HotelId_Name` |
| Type | bắt buộc · chỉ 0 (Hotel), 1 (Kitchen), 2 (SPA), 3 (Other) · mặc định 3 · máy chủ kiểm miền (giá trị số ngoài 0–3 vẫn đọc được từ JSON ⇒ phải kiểm tường minh) · đổi sang khác 0 khi còn phòng ⇒ chặn | R-02-02-7, R-02-02-10; BR-M02-023/026; DDL `DF_Zone_Type`, `CK_Zone_Type`; enums.md `EZoneType` |
| Status | bit · mặc định true (Sử dụng) CHỈ khi thêm (lệnh Sửa không có mặc định) · true → false: chặn khi còn tầng / phòng đang Sử dụng; còn tham chiếu khác ⇒ cảnh báo · phân loại bật / tắt, KHÔNG vòng đời | R-02-02-11, R-02-02-13, R-02-02-15; BR-M02-009/012/010; A-60; DDL `DF_Zone_Status` |
| CreatedDate / CreatedUser | máy chủ điền khi tạo (kể cả khi nhập Excel); dữ liệu nạp ghi `CreatedUser = 0` (không có seed — R-02-02-19) | R-02-02-16, A-59 |
| UpdatedDate / UpdatedUser | để trống tới lần sửa đầu; máy chủ điền mỗi lần sửa (kể cả bật / tắt hàng loạt) | R-02-02-16 |

Câu báo lỗi: theo bảng "Ngoại lệ & mã lỗi" của F-02-02 (rỗng, vượt độ dài, Loại ngoài miền, trùng, khách sạn lệch, không còn, đổi Loại khi còn phòng, ngừng sử dụng khi còn con, còn tham chiếu) — câu cụ thể ở 5.4 / 5.5 / 5.6 / 5.9. Tên mã (REQUIRED, LENGTH, TYPE_INVALID, DUPLICATE, HOTEL_MISMATCH, NOT_FOUND, ZONE_HAS_ROOMS, CHILD_ACTIVE, IN_USE) là tên GỢI Ý `[AI đề xuất]` của F-02-02 — "mã lỗi kỹ thuật chốt ở GĐ 6"; PRD này dùng làm nhãn truy vết, KHÔNG đặt chuỗi mã vào hợp đồng (xem §10).

## 7. Permission matrix

Tên quyền = `Controller/Action` ở SSO (A-09, R67); mã `M02-F02-VIEW/-ADD/-EDIT/-DELETE` của SRS chỉ là cột truy vết (xuất / nhập / hàng loạt chưa có mã SRS).

| Endpoint | Permission |
|---|---|
| SearchPaged · Count · GetById · CountReferences · CountReferencesBatch | `[AuthorizePermission("Index")]` |
| Create · Edit · ImportTemplate · Import · BatchActivate · BatchDeactivate | `[AuthorizePermission("Edit")]` |
| Delete · BatchDelete | `[AuthorizePermission("Delete")]` |
| Export (cả dòng đã chọn) | `[AuthorizePermission("Export")]` |

Quyền cần seed ở SSO (`permission_registry: sso`, `@AppCode = hms`; dev tự chạy): `Zone/Index`, `Zone/Detail`, `Zone/Edit`, `Zone/Delete`, `Zone/Export` — theo bộ mặc định. `Detail` được seed nhưng KHÔNG endpoint nào dùng (màn xem riêng không có — danh mục, D11) `[AI-PROPOSED]`. Prompt `08-Zone.md` liệt kê thêm `Zone/Import`: khung (R67) quy `Import` / `ImportTemplate` về `Edit` nên KHÔNG đăng ký quyền `Import` riêng (DEVIATION D4).

## 8. State machine

_(không có)_ — `Status` là bit phân loại Sử dụng / Ngừng sử dụng, không có chuyển trạng thái ràng buộc (A-60). Đổi bật → tắt kèm chặn «còn con đang Sử dụng» (9.7) và cảnh báo tham chiếu (9.8, 9.18); đổi tắt → bật không điều kiện. `Type` là phân loại, KHÔNG phải vòng đời (không `stateMachine`); chỉ có ràng buộc «còn phòng thì không rời khỏi `Hotel`» (9.6).

## 9. Edge cases

### 9.1 Mã hoặc Tên trùng
- **Trigger:** thêm / sửa / nhập Excel với Mã (hoặc Tên) đã có TRONG CÙNG KHÁCH SẠN — kể cả khác hoa thường ("a1" ↔ "A1"), kể cả bản ghi đã Ngừng sử dụng.
- **Detection:** App-layer pre-check trùng Mã, trùng Tên (loại trừ chính bản ghi khi sửa) qua repository có phạm vi khách sạn + DB UNIQUE `UX_Zone_HotelId_Code`, `UX_Zone_HotelId_Name` bắt race condition.
- **Handling:** Reject với message "Mã đã tồn tại" / "Tên đã tồn tại" dưới đúng ô; không ghi (R-02-02-6).
- **Confidence:** ✅ Cert
- **Why/Alternative considered:** Mã / Tên của khu vực chỉ ngừng sử dụng KHÔNG được dùng lại; của khu vực đã xoá thật thì được (R-02-02-5). Khách sạn khác dùng lại cùng Mã / Tên không vướng (duy nhất theo cặp `(HotelId, …)`).

### 9.2 Dùng lại Mã / Tên sau khi xoá
- **Trigger:** tạo khu vực mới trùng Mã / Tên với khu vực đã xoá thật.
- **Detection:** chỉ mục duy nhất chỉ xét các dòng còn tồn tại.
- **Handling:** cho phép (R-02-02-5).
- **Confidence:** ✅ Cert

### 9.3 Mã / Tên rỗng / vượt độ dài / Loại ngoài miền
- **Trigger:** chuỗi rỗng hoặc toàn khoảng trắng; Mã > 50 hoặc Tên > 200 ký tự (sau khi bỏ khoảng trắng); `Type` ngoài 0–3 (gọi thẳng API bỏ qua giao diện, hoặc cột Loại của tệp Excel sai).
- **Detection:** Validator-layer ở máy chủ + DB CHECK `CK_Zone_Code` / `CK_Zone_Name` / `CK_Zone_Type` làm lưới an toàn.
- **Handling:** Reject với message dưới đúng ô: "Mã không được để trống" / "Tên không được để trống" · "Mã tối đa 50 ký tự" / "Tên tối đa 200 ký tự" · "Loại khu vực không hợp lệ".
- **Confidence:** ✅ Cert (luật) · ⚠️ Verify (câu chữ LENGTH / TYPE_INVALID là `[AI đề xuất]`)

### 9.4 Đổi Mã khi bản ghi khác đang tham chiếu
- **Trigger:** sửa Mã của khu vực đã có tầng / phòng.
- **Detection:** không phát hiện — `Floor` / `Room` lưu `ZoneId`, không lưu Mã.
- **Handling:** cho phép, KHÔNG cảnh báo; liên kết không vỡ (BR-M02-008 — `Code` sửa được). Đổi Tên cũng không cảnh báo.
- **Confidence:** ✅ Cert

### 9.5 Khách sạn khác / đơn vị chưa gán khách sạn
- **Trigger:** gọi thẳng API với `Id` của khu vực khách sạn khác; đơn vị của vai trò chưa gán khách sạn nào.
- **Detection:** repository có phạm vi (H1, `A-84 §3`): hàm theo Id (`GetById` / `Find` / `Exists` / `GetByIds`) gặp bản ghi khách sạn khác ⇒ từ chối 403 — gồm cả `CountReferences(id)` và `CountReferencesBatch` (đếm chỉ chạy SAU khi bản ghi nạp được qua repository có phạm vi; Id không còn ⇒ danh sách rỗng / bỏ qua) `[điều phối 2026-11-22]`; hàm theo điều kiện chỉ LỌC (không thấy); thiếu ngữ cảnh khách sạn ⇒ fail-closed.
- **Handling:** từ chối ở máy chủ, không ghi, không trả dữ liệu (R-02-02-1, HOTEL_MISMATCH; test M15 số 4 của SRS: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B). `HotelId` do giao diện / tệp gửi lên (nếu có) bị bỏ — luôn lấy từ vai trò.
- **Confidence:** ✅ Cert (luật) · ⚠️ Verify (hành vi H1 chạy thật — bước BE có test)

### 9.6 Đổi Loại sang khác Hotel khi còn phòng
- **Trigger:** sửa khu vực đang có `Room.ZoneId` = Id (mọi trạng thái), đổi `Type` sang 1 / 2 / 3.
- **Detection:** máy chủ đếm `Room` theo `ZoneId` khi giá trị `Type` ĐỔI và giá trị mới ≠ 0.
- **Handling:** CHẶN "Khu vực đang có phòng, không thể đổi sang loại khác Hotel" dưới ô Loại; không ghi (R-02-02-10, ZONE_HAS_ROOMS; mặc định chặn cứng — OQ-M02-013).
- **Confidence:** ⚠️ Verify — SRS còn mở OQ-M02-013, dùng mặc định `[NEEDS CONFIRMATION: OQ-M02-013 — dev chốt 2026-11-22 theo mặc định]`.

### 9.7 Ngừng sử dụng khi còn tầng hoặc phòng đang Sử dụng
- **Trigger:** sửa, công tắc Trạng thái đổi bật → tắt, bấm Lưu (hoặc `Đặt Ngừng sử dụng` hàng loạt); còn `Floor` hoặc `Room` có `ZoneId` = Id và `Status = true`.
- **Detection:** máy chủ đếm tầng + phòng đang Sử dụng; giao diện đọc số từ 5.7 để hiện `g-note`.
- **Handling:** CHẶN, nêu số tầng và số phòng đang Sử dụng (R-02-02-11, CHILD_ACTIVE); người dùng ngừng sử dụng lần lượt từng con rồi mới tới khu vực. KHÔNG nút «Ngừng sử dụng các phòng của khu vực» / chuyển màn Phòng trong lượt này (dev chốt 2026-11-22; làm ở phần 2 cùng #11 — `backlog`). Hàng loạt: chỉ dòng bị chặn thất bại, dòng khác vẫn xử lý.
- **Confidence:** ✅ Cert

### 9.8 Ngừng sử dụng khi chỉ còn tham chiếu đã ngừng
- **Trigger:** công tắc bật → tắt, không còn tầng / phòng đang Sử dụng nhưng đếm DC-12 > 0 (còn tầng / phòng đã Ngừng sử dụng).
- **Detection:** giao diện gọi 5.7; tổng > 0 và số đang Sử dụng = 0.
- **Handling:** hiện cảnh báo M4 nêu số theo từng bảng (Tầng n; Phòng n); Xác nhận ⇒ ghi; Từ chối ⇒ không ghi, giữ hộp thoại sửa (R-02-02-13). Tổng = 0 ⇒ ghi thẳng, không cảnh báo.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (máy chủ KHÔNG ép cờ xác nhận — chỉ giao diện chặn; xem 5.5 bước 4)
- **Why/Alternative considered:** ép cờ xác nhận ở máy chủ cần thêm trường lệnh — nguồn không yêu cầu `[NEEDS CONFIRMATION: Q3 — mặc định KHÔNG]`.

### 9.9 Xoá khi còn tham chiếu
- **Trigger:** bấm Xoá trong hộp sửa, hoặc `Xoá hàng loạt`, còn `Floor` / `Room` (mọi trạng thái) trỏ tới khu vực.
- **Detection:** đếm tham chiếu trước khi hiện xác nhận (giao diện, một dòng) và đếm lại ở máy chủ khi xoá (một dòng và từng dòng của lô).
- **Handling:** Reject với message "Không thể xoá vì đã có N bản ghi khác sử dụng"; giữ bản ghi; người dùng chỉ còn Ngừng sử dụng (theo 9.7 / 9.8) (R-02-02-14, BR-M02-010/011). Xoá hàng loạt: dòng bị chặn giữ nguyên + báo IN_USE ở bảng kết quả, các dòng khác vẫn xoá.
- **Confidence:** ✅ Cert

### 9.10 Sửa hoặc xoá bản ghi không còn
- **Trigger:** hai quản trị viên thao tác cùng bản ghi; bản ghi đã bị xoá; dòng đã chọn ở trang bị xoá trước khi bấm hàng loạt.
- **Detection:** nạp theo Id không thấy.
- **Handling:** Reject với message "Dữ liệu không tồn tại"; ở thao tác hàng loạt ghi NOT_FOUND vào kết quả dòng đó, các dòng khác vẫn xử lý. Xoá đơn mà DELETE chạm 0 dòng vì concurrency token (người khác vừa sửa / bật-tắt bản ghi) ⇒ máy chủ đọc lại: bản ghi còn ⇒ ERR-STATE «dữ liệu đã đổi» (giao diện nạp lại), không còn ⇒ "Dữ liệu không tồn tại" (A-145).
- **Confidence:** ✅ Cert

### 9.11 Cảnh báo mềm khi Loại là Khác
- **Trigger:** mở / lưu hộp thoại với `Type` = 3 (Other).
- **Detection:** giao diện: giá trị ô Loại; máy chủ không phát hiện gì.
- **Handling:** dải `g-note` tông cảnh báo dưới ô Loại "Khu vực loại khác Hotel sẽ không hiện trên sơ đồ phòng" (không chặn); lưu thành công với Loại Khác ⇒ thêm toast cảnh báo cùng câu; `Type` 0, 1, 2 không hiện (R-02-02-8; OQ-M02-051 — mặc định CHỈ cho loại Khác; muốn thêm Kitchen / SPA chỉ đổi điều kiện hiện).
- **Confidence:** ⚠️ Verify — OQ-M02-051 còn mở, dùng mặc định `[NEEDS CONFIRMATION: OQ-M02-051 — dev chốt 2026-11-22 theo mặc định]`; ghi chú có điều kiện dưới ô không có khoá trong `screens.yaml` ⇒ FE dựng tay theo mô tả này (GAP G4).

### 9.12 Khu vực Ngừng sử dụng ở module khác
- **Trigger:** ô chọn khu vực khi TẠO MỚI tầng / phòng (F-02-03, F-02-05).
- **Detection:** bản ghi `Status = false` (hoặc `Type` ≠ 0 cho phòng).
- **Handling:** bị ẩn khỏi ô chọn khi tạo mới; vẫn hiển thị đúng ở dữ liệu lịch sử đã gắn nó (R-02-02-15); chỉ khu vực `Type` = 0 và `Status` = true chọn được cho phòng (R-02-02-9 — áp ở module Phòng). Module này KHÔNG công bố `categoryData` (entity theo khách sạn — A-84 mục 4): module Tầng / Phòng nạp ô chọn qua API có phạm vi của chính chúng.
- **Confidence:** ⚠️ Verify `[AI-PROPOSED]` — cách nạp ô chọn là việc của module dùng.

### 9.13 Bật lại khu vực Ngừng sử dụng
- **Trigger:** công tắc tắt → bật, hoặc `Đặt Sử dụng` hàng loạt.
- **Detection:** `Status` false → true.
- **Handling:** làm được ngay, không điều kiện, không cảnh báo.
- **Confidence:** ✅ Cert

### 9.14 Không có dữ liệu khởi tạo
- **Trigger:** khách sạn mới, chưa có khu vực.
- **Detection:** danh sách rỗng, chưa lọc.
- **Handling:** KHÔNG seed (R-02-02-19, A-58) — quản trị viên tự tạo; trạng thái rỗng "Chưa có khu vực" + nút "Thêm khu vực" + câu nhắc "Cần ít nhất một khu vực loại Hotel để tạo phòng".
- **Confidence:** ✅ Cert

### 9.15 Đếm tham chiếu khi bảng Floor / Room chưa có
- **Trigger:** triển khai F-02-02 trước khi bảng `Floor` / `Room` (module Tầng #9 / Phòng #11) được tạo trong CSDL.
- **Detection:** bảng thiếu khi đếm.
- **Handling:** theo luật B2, model + repository của `Floor` và `Room` do module này tạo (chỉ đọc; module #10 RoomType dùng lại `Room`); bảng vật lý do script cài đặt của MOD-02 F03 / F05. Thứ tự cài đặt: tạo bảng `Floor`, `Room` trước khi bật Xoá / Ngừng sử dụng `[AI-PROPOSED]`.
- **Confidence:** ⚠️ Verify

### 9.16 Cỡ trang mặc định 50, tối đa 100
- **Trigger:** mở danh sách; người dùng đổi số dòng / trang.
- **Detection:** tham số PageSize ngoài 1…100.
- **Handling:** mặc định 50 dòng; vượt 100 ⇒ cắt về 100 (R-02-02-18). Khai ở `model.yaml → root.listStandard.pageSize: { default: 50, max: 100 }` (R83 LS8). Chọn dòng để thao tác hàng loạt chỉ trong trang hiện tại ⇒ tối đa 100 dòng một lô (`batchActions.maxBatchSize: 100`).
- **Confidence:** ✅ Cert

### 9.17 Xuất Excel theo bộ lọc và theo dòng đã chọn / Nhập Excel trong phạm vi khách sạn
- **Trigger:** bấm `Xuất Excel` (đầu trang) hoặc `Xuất đã chọn` (menu hàng loạt); `Nhập Excel` → chọn tệp.
- **Detection:** xuất: yêu cầu mang bộ lọc / tìm kiếm / sắp xếp đang áp, hoặc danh sách Id đã chọn. Nhập: lượt mô phỏng đọc toàn bộ tệp — tiêu đề cột, từng dòng.
- **Handling:** `Xuất Excel` xuất TOÀN BỘ khớp bộ lọc (không chỉ trang xem), theo thứ tự đang sắp; `Xuất đã chọn` xuất đúng các Id; cần quyền `Export` cho cả hai; chỉ dữ liệu khách sạn đang làm việc. Nhập: mỗi dòng áp R-02-02-2…7; trùng trong CSDL của CÙNG khách sạn VÀ giữa các dòng trong tệp (dòng sau trùng dòng trước ⇒ lỗi ở dòng sau) ⇒ DUPLICATE; Loại sai ⇒ TYPE_INVALID; tệp rỗng / sai mẫu / thiếu cột ⇒ lỗi cấp tệp; chỉ THÊM — dòng có Mã trùng bản ghi sẵn có là LỖI chứ không cập nhật. Phạm vi khách sạn: mỗi dòng ghi qua `Create` của dịch vụ ⇒ qua repository có phạm vi (H1), `HotelId` từ vai trò — tệp không có cột khách sạn; bước kiểm trùng của lượt mô phỏng cũng đi qua repository có phạm vi nên so trong khách sạn đang làm việc.
- **Confidence:** ✅ Cert (luật dòng) · ⚠️ Verify (đường nhập đi qua H1 — suy từ mã `CatalogImportBase` + `HotelScopedRepository`, CHƯA chạy; tệp còn dòng lỗi khi xác nhận nhập; giá trị chữ của cột Trạng thái — Q4)

### 9.18 Ngừng sử dụng hàng loạt
- **Trigger:** chọn ≥ 1 dòng đang Sử dụng → `Đặt Ngừng sử dụng`.
- **Detection:** giao diện gọi 5.8; danh sách trả về không rỗng (có dòng còn tham chiếu, kể cả dòng còn tầng / phòng đang Sử dụng).
- **Handling:** hiện MỘT hộp xác nhận chung M6 nêu tổng số bản ghi đang tham chiếu (tính cả dòng còn tầng / phòng đang Sử dụng) và số của từng dòng; dòng còn tầng / phòng đang Sử dụng nêu thêm «sẽ bị chặn» tại chính dòng đó (R-02-02-13) `[điều phối 2026-11-22]`; Xác nhận ⇒ áp cho MỌI dòng đã chọn; Từ chối ⇒ không ghi gì. Dòng còn tầng / phòng đang Sử dụng luôn bị chặn ở máy chủ (CHILD_ACTIVE) dù đã xác nhận — hiện ở bảng kết quả hàng loạt, các dòng khác vẫn xử lý. Danh sách rỗng ⇒ ghi thẳng. Phương án khác (xác nhận từng dòng, bỏ qua dòng còn tham chiếu) KHÔNG chọn — dev chốt MỘT hộp chung.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (khung chưa có bước xác nhận cho bật / tắt hàng loạt — phương án gần nhất ở §10; cách M6 tính dòng bị chặn đã được điều phối chốt 2026-11-22)

### 9.19 Nhật ký của thao tác hàng loạt
- **Trigger:** `Xoá hàng loạt`, `Đặt Sử dụng`, `Đặt Ngừng sử dụng`.
- **Detection:** nguồn (kế thừa chuẩn #3): "mỗi dòng đổi ghi nhật ký như thao tác đơn" (A-67, R-02-02-17).
- **Handling:** bộ thực thi lô của khung ghi ĐÚNG MỘT dòng nhật ký tổng kết cho cả lô (số dòng, số thành công / lỗi), và cấm ghi nhật ký từng dòng trong bước xử lý dòng — nên nhật ký từng trường theo từng dòng KHÔNG làm được trong khung hiện tại; phương án gần nhất = một dòng tổng kết của lô `[DEVIATION D2; NEEDS CONFIRMATION: Q1]`.
- **Confidence:** ⚠️ Verify

### 9.20 Có tham chiếu mới giữa lúc đếm và lúc ghi / xoá
- **Trigger:** `Floor` / `Room` mới trỏ tới khu vực ngay sau lần đếm, trước khi Xoá / Ngừng sử dụng / hàng loạt.
- **Detection:** máy chủ đếm lại ngay trước khi ghi, TRONG CHÍNH giao dịch ghi ở mức `Serializable` (A-140 C3, lessons #26): Xoá đơn, Sửa (kể cả Ngừng sử dụng) mở giao dịch `IsolationLevel.Serializable`; Xoá hàng loạt (Atomic) đếm trong `ValidateInTransaction` của bộ chạy lô (giao dịch lô `Serializable`) — KHÔNG đếm ở bước kiểm trước giao dịch. Ngừng sử dụng hàng loạt (không Atomic): bước xử lý từng dòng TỰ mở giao dịch `Serializable`, đếm lại tầng / phòng đang Sử dụng rồi mới ghi (A-145 — đóng nợ «Ngừng hàng loạt ↔ thêm con»; Thêm tầng / phòng đọc lại Trạng thái khu vực trong giao dịch `Serializable` của nó).
- **Handling:** nếu lúc đếm lại đã vi phạm ⇒ chặn như 9.7 / 9.9. Không có khoá ngoại vật lý (A-60): khoá khoảng của phép đếm giữ tới khi commit nên bản ghi tham chiếu chen vào phải CHỜ (không còn khe hở); hai giao dịch tranh chấp có thể bế tắc ⇒ một bên bị huỷ cả lượt, KHÔNG ghi gì, người dùng làm lại (sửa 2026-12-01 theo A-140 C3).
- **Confidence:** ⚠️ Verify

### 9.21 Sửa bản ghi người khác vừa đổi (ERR-STATE)
- **Trigger:** hai người cùng mở hộp Sửa cùng một khu vực; người thứ nhất Lưu (hoặc Đặt Sử dụng / Ngừng sử dụng hàng loạt chạy) trước khi người thứ hai Lưu.
- **Detection:** lệnh Sửa mang `ExpectedUpdatedDate` = mốc `UpdatedDate` (chưa sửa ⇒ `CreatedDate`) lúc mở hộp; máy chủ so theo tick với mốc đang lưu, và `UpdatedDate` là concurrency token nên người khác ghi chen giữa lúc so và lúc lưu cũng bị bắt (A-140 C2).
- **Handling:** Reject ERR-STATE «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại» (trường `ExpectedUpdatedDate`), KHÔNG ghi, KHÔNG nhật ký; giao diện báo câu đó và nạp lại bản mới nhất vào hộp. «Lưu» giữ hộp mở dùng mốc của bản vừa lưu nên lần lưu thứ hai của CHÍNH người dùng không bị chặn. Thiếu mốc ⇒ 400 «Thiếu mốc thời gian…». Bị chọn làm nạn nhân deadlock (1205) ở giao dịch SERIALIZABLE của Thêm / Sửa / Xoá ⇒ «Dữ liệu vừa được người khác đổi cùng lúc — chưa ghi gì. Hãy tải lại rồi thử lại.», không ghi; hàng loạt: dòng mang mã CONCURRENT_WRITE (deadlock) / ERR-STATE (ghi chen).
- **Nợ đã biết:** Đặt Ngừng sử dụng HÀNG LOẠT chạy từng dòng (không atomic) nên KHÔNG đóng khe với lượt «thêm con» chen vào giữa bước kiểm của bộ chạy lô và lúc ghi dòng — chấp nhận, ghi nợ (điều phối chốt sau review A-140, mặc định reviewer); Sửa / Ngừng từng bản ghi đã đóng khe bằng SERIALIZABLE.
- **Confidence:** ✅ Cert (A-140, dev «chốt hết theo đề xuất»; review N1 / N8)

## 10. Notes

- **Nguồn quy tắc:** `F-02-02-khu-vuc.md` R-02-02-1…19 (dẫn BR-M02-xxx ở cột nguồn từng dòng §6 / §9). Số `R-02-02-12` (lối «Ngừng sử dụng các phòng của khu vực») KHÔNG làm lượt này (dev chốt 2026-11-22).
- **DEV CHỐT 2026-11-22 (khác tệp chức năng):** (1) màn RIÊNG route `zone` thay tab 3 (UI-02-02-6); (2) bộ list chuẩn ĐẦY ĐỦ — CÓ Xuất · Nhập · ô chọn dòng · hàng loạt, trái UI-02-02-3 / điểm chung C3 (luật A-81); (3) không nút «Ngừng sử dụng các phòng của khu vực»; (4) OQ-M02-013 = chặn cứng đổi `Type`, OQ-M02-051 = cảnh báo mềm chỉ loại Khác; (5) M2 4 ô một khối ⇒ không nợ UI/UX.
- **Tên module = tên entity = `Zone`:** không cần `rootEntity`; controller `ZoneController` (route `api/main/Zone`, tên quyền `Zone/…`); dịch vụ / DTO / lệnh theo entity (`IZoneService`, `ZoneDTO`, `CreateZoneCommand`…); enum `EZoneType` (`E{Entity}{Concept}`).
- **THEO KHÁCH SẠN (H1):** entity `Zone` có cột `HotelId` ⇒ cài `IHotelScoped`, repository kế thừa `HotelScopedRepository<,>` (conventions §3, A-84): KHÔNG `[CategorySql]` / `ICategoryCacheService`; KHÔNG `UpdateWhereAsync` / `ExecuteUpdate` (nạp bản ghi có phạm vi rồi cập nhật theo dõi + `SaveChangesAsync`); dịch vụ KHÔNG tiêm `IPmsDbContext` / gọi `Database()`; đếm `Floor` / `Room` qua repository có phạm vi (`IFloorRepository`, `IRoomRepository`). `HotelId` suy từ vai trò (A-83), KHÔNG do giao diện gửi — khác câu «client gửi HotelId trong mỗi request» ở «Tiền điều kiện» của F-02-02 (DEVIATION D6).
- **Duy nhất theo (HotelId, …):** `model.yaml` khai hai chỉ mục `UX_Zone_HotelId_Code` / `UX_Zone_HotelId_Name` ở `indexes` + `module.yaml → validation.uniqueFields` (Code, Name) để kiểm trùng đi qua `DuplicateValidator` trên repository có phạm vi và báo lỗi dưới đúng ô; KHÔNG `unique: true` ở trường (sẽ sinh chỉ mục một cột toàn hệ thống — sai DDL) (GAP G5).
- **Mã lỗi** (REQUIRED, LENGTH, TYPE_INVALID, DUPLICATE, HOTEL_MISMATCH, NOT_FOUND, ZONE_HAS_ROOMS, CHILD_ACTIVE, IN_USE): tên gợi ý của F-02-02; khung KHÔNG có sổ mã lỗi chuỗi cho module — `APIResponse.ErrorCode` là enum đóng của lõi, FE phân biệt lỗi nghiệp vụ bằng `Status` + `Message` (+ khoá trường `field` cho lỗi dưới đúng ô). Hợp đồng ghi đúng CÂU báo; tên mã giữ làm nhãn truy vết; riêng mã lô `BatchActionFailure.Code` (IN_USE, CHILD_ACTIVE, NOT_FOUND) dùng chuỗi UPPER_SNAKE (GAP G1).
- **Danh sách (list):** đầu trang: `Thêm mới` (chính), `Xuất Excel`, `Nhập Excel`, `Lịch sử` (nút lõi), trợ giúp; ô chọn dòng ĐẦU TIÊN (trước STT); chọn xong hiện menu `Hành động (N)` + `✕ Bỏ chọn`; hàng chip trạng thái; lưới ≤ 8 cột; tìm ở TIÊU ĐỀ CỘT, không ô tìm nhanh (UI-02-02-2); rỗng chưa có dữ liệu: "Chưa có khu vực" + nút "Thêm khu vực" + câu nhắc "Cần ít nhất một khu vực loại Hotel để tạo phòng"; rỗng do lọc: câu riêng + "Xóa bộ lọc"; lỗi tải: "Thử lại" (F-02-02 mục Giao diện M1). Xoá MỘT bản ghi = nút `Xoá` ở footer hộp Sửa (batch_gate) — khác F-02-02 M1 «menu ⋮: Lịch sử, Xoá» (DEVIATION D8).
- **`listStandard`:** KHÔNG khai `exclude` (CÓ xuất + nhập — R83 mặc định CÓ); `pageSize: { default: 50, max: 100 }` (R83 LS8; R-02-02-18). Nhập Excel KHÔNG tắt: đường nhập đi qua H1 (9.17) — nếu bước BE chứng minh khung `CatalogImportBase` không qua được lớp phạm vi thì chuyển `exclude: [import]` + GAP (điều kiện của quyết định 2).
- **Thao tác hàng loạt:** `BatchDelete` theo `ICrudServiceSplit` của lõi (quyền Delete, bắt `ConfirmIrreversible`, kiểm tham chiếu từng dòng bằng `Validate` gom); `BatchActivate` / `BatchDeactivate` (quyền Edit) khai ở `model.yaml → root.batchActions.actions` kiểu tuỳ chỉnh (tầng 3; đột biến `Status` kiểu bool — bộ đặt sẵn `Activate / Deactivate` đòi cờ trạng thái enum 2 giá trị; `BatchDeactivate` thêm `preflight` kiểm CHILD_ACTIVE bằng `Validate` gom) (GAP G2). Không có bước xác nhận trong bộ đặt sẵn ⇒ M6 là hộp `confirm` bespoke (extraScreens, STUB, `trigger: bulk`) gọi `CountReferencesBatch` rồi `BatchDeactivate` (GAP G3).
- **Nhập Excel:** khung lõi `CatalogImportBase<CreateZoneCommand>` — `Application/Import/ZoneImportService.cs` (mỗi lớp một tệp), đăng ký keyed `"Zone"` (= tên controller); `GetImportSpec()` bốn cột Mã · Tên · Loại · Trạng thái (`Loại` mặc định `3`, `Trạng thái` mặc định `1`); `BuildImportSpec(dryRun)` gọi `WithDuplicateCheck` cho Code và Name trên `IZoneRepository` có phạm vi (R85 / RD-76 — không dùng `RD-76-OPTOUT`). Hộp nhập khung nhận enum bằng tên / nhãn / số (`ImportHints.EnumChoices`).
- **Hàm đếm tham chiếu DC-12:** biết đúng hai tham chiếu `Floor.ZoneId`, `Room.ZoneId` (F-02-02 «Tác động bảng»: theo DDL hiện tại chỉ hai bảng mang `ZoneId`); danh sách tham chiếu logic chưa chốt nơi giữ — QP-5 ở `MODULES.md` ⇒ tạm theo từng quy tắc `R-02-02-x` của chức năng `[NEEDS CONFIRMATION: QP-5]`.
- **Nhật ký:** một dòng `adm.Log` cho mỗi trường đổi, dạng "trường: cũ → mới" (A-67), `DepartmentId` = khách sạn; thêm, sửa, xoá, nhập đều ghi cùng giao dịch (R-02-02-17); thao tác hàng loạt: xem 9.19.
- **Phát sự kiện:** KHÔNG (F-02-02: «Không phát sự kiện»).
- **Quyền SSO & script SQL:** seed quyền (`Zone/Index · Detail · Edit · Delete · Export`) là việc chạy tay của dev (script khuôn `sso-register-functions.sql`, `@AppCode = hms`); không chạy trên CSDL thật khi chưa duyệt (`08-Zone.md`). KHÔNG script dữ liệu khởi tạo (R-02-02-19).
- **Mẫu Excel xuất:** `Export/Zone/export.json` do bộ sinh tạo; `export.xlsx` (mẫu có tiêu đề + độ rộng) là tệp dev cung cấp — thiếu thì lõi sinh trang tính trần (R47.G WARN, không chặn).
- **Collation:** đề xuất `Vietnamese_100_CI_AS` (A-60 ◐) — CSDL thật phải không phân biệt hoa thường ⇒ `[NEEDS CONFIRMATION: dev xác nhận collation — A-60]`.

## 11. CategoryData

- **Enums:** `ZoneTypes` ← `EZoneType` (`byte`: 0 Hotel · 1 Kitchen · 2 SPA · 3 Other; nhãn: Khu phòng nghỉ · Bếp · SPA · Khác) — nuôi ô lọc Loại ở tiêu đề cột và ô chọn Loại ở hộp Thêm / Sửa (enum luôn được vào danh mục — không phụ thuộc khách sạn).
- **sqlCache:** _(không có)_ — `Zone` có `HotelId` ⇒ entity theo khách sạn KHÔNG được `[CategorySql]` / `ICategoryCacheService` (cache lõi theo tên kiểu, dùng chung mọi khách sạn — conventions §3 mục 4, A-84); khác prompt `08-Zone.md` («ô chọn nạp qua `categoryData`») — DEVIATION D1. Module Tầng / Phòng nạp ô chọn khu vực qua API có phạm vi.

## 12. Screen inventory

**5 màn** (đã `[dev duyệt 2026-11-21]`; chi tiết ở mục Giao diện của F-02-02; M5–M6 thêm theo quyết định dev 2026-11-22): 2 màn top-level + 3 hộp xác nhận bespoke (extraScreens, STUB) + hộp Nhập Excel và hộp xoá hàng loạt là hộp của LÕI (không khai thành màn). Feature dựng ở `features/main/zone` — MÀN RIÊNG route FE `zone` (route BE `api/main/Zone`).

| Màn hình | Loại | Chức năng | API dùng | Quan hệ |
|---|---|---|---|---|
| `ZoneList` (M1) | `list` | Danh sách phân trang 50 dòng (tối đa 100); ô chọn dòng đầu tiên (chỉ trang hiện tại); tìm ở tiêu đề cột (Mã, Tên, Loại chọn nhiều, Trạng thái); hàng chip trạng thái (Tất cả · Sử dụng · Ngừng sử dụng, kèm số đếm); sắp theo Mã tăng dần; nút trang: `Thêm mới`, `Xuất Excel`, `Nhập Excel`, `Lịch sử`; nút dòng: `Sửa` (bấm đúp dòng cũng mở); menu `Hành động (N)` + `✕ Bỏ chọn`: Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (mục phá huỷ CUỐI); rỗng: "Chưa có khu vực" + "Thêm khu vực" + câu nhắc loại Hotel | SearchPaged, Count, Export, ImportTemplate, Import, BatchDelete, BatchActivate, BatchDeactivate | — |
| `ZoneForm` (M2) | `form-dialog` · dual · `md` | Thêm / sửa. Mã* (chữ, ≤ 50) · Tên* (chữ, ≤ 200) · Loại* (ô chọn: Khu phòng nghỉ (Hotel) · Bếp (Kitchen) · SPA · Khác (Other); mặc định Khác) · Trạng thái (công tắc, bật sẵn). Khi Loại = Khác: `g-note` tông cảnh báo dưới ô Loại + toast sau khi lưu. Khi sửa: đổi Loại bị chặn ⇒ lỗi dưới ô Loại; tắt công tắc bị chặn ⇒ `g-note` nêu số tầng, số phòng đang Sử dụng (KHÔNG nút chuyển màn). Nút: `Lưu` (chính), `Đóng`, `Xoá` (chỉ khi sửa) | GetById, Create, Edit, Delete | — |
| `ZoneDeleteConfirm` (M3) | `confirm` · `sm` | Xác nhận xoá "Xoá khu vực [Mã]?" — CHỈ hiện khi đếm tham chiếu = 0 (câu "Khu vực chưa có tầng hay phòng nào; xoá xong mã và tên dùng lại được"); còn tham chiếu thì hiện lỗi "Không thể xoá vì đã có N bản ghi khác sử dụng" thay cho hộp này; nút `Xoá` (nguy hiểm, không nhận focus mặc định) / `Huỷ` | CountReferences, Delete | mở từ nút `Xoá` của M2 |
| `ZoneDeactivateConfirm` (M4) | `confirm` · `md` | Cảnh báo ngừng sử dụng khi còn tham chiếu: "Ngừng sử dụng khu vực [Mã]?" nêu số theo từng bảng (Tầng n; Phòng n); nút `Ngừng sử dụng` / `Huỷ` (Xác nhận / Từ chối); Từ chối giữ hộp sửa | CountReferences, Edit | mở khi `Lưu` ở M2 với Trạng thái bật → tắt (khi không còn tầng / phòng đang Sử dụng) |
| (M5) Nhập Excel | hộp nhập của LÕI (`GImportDialog`) | Tải tệp mẫu (Mã · Tên · Loại · Trạng thái) · chọn tệp · bảng kiểm lỗi theo số dòng · nút xác nhận nhập — KHÔNG tự thiết kế; mở bởi nút `Nhập Excel` của M1 | ImportTemplate, Import (khai ở `uses` của M1) | mở từ M1 |
| `ZoneDeactivateBulkConfirm` (M6) | `confirm` · `md` | Xác nhận đặt Ngừng sử dụng hàng loạt: MỘT hộp chung nêu tổng số bản ghi đang tham chiếu + số của từng dòng; dòng còn tầng / phòng đang Sử dụng vẫn tính vào tổng và nêu «sẽ bị chặn» ở chính dòng đó (máy chủ chặn CHILD_ACTIVE ở bảng kết quả) `[điều phối 2026-11-22]`; nút `Xác nhận` / `Từ chối`; Từ chối không ghi gì; chỉ hiện khi danh sách đếm không rỗng | CountReferencesBatch, BatchDeactivate | mở từ menu hàng loạt của M1 |
| (hộp xoá hàng loạt + kết quả) | hộp của LÕI (`bulkDelete()` / `BulkResultDialog`) | Hộp xác nhận có ô "Tôi hiểu…" + bảng kết quả từng dòng — không tự thiết kế | BatchDelete | mở từ menu hàng loạt của M1 |

**Bố cục form (bằng lời):** bốn ô xếp dọc — Mã, Tên, Loại (ô chọn), Trạng thái (công tắc) — MỘT khối `kind: form` không tiêu đề nhóm (4 ô < 5 ⇒ luật chia nhóm C30 KHÔNG áp dụng; M2 đơn giản ⇒ KHÔNG có nợ UI/UX). Dải `g-note` cảnh báo ngay dưới ô Loại khi Loại = Khác và `g-note` số tầng / phòng khi tắt công tắc bị chặn là phần FE dựng tay (không có khoá trong `screens.yaml` — GAP G4). `Lịch sử` ở M1 là nút lõi (popup nhật ký) — không khai.

**Cột lưới M1:** ô chọn dòng · STT · Mã (đậm, tìm) · Tên (tìm) · Loại (pill; tìm chọn nhiều) · Trạng thái (tìm; chip) · Ngày tạo · Ngày sửa. Loại hiện bằng cột `category` của khung (pill nhãn tiếng Việt từ danh mục `ZoneTypes`); F-02-02 M1 mô tả «pill xám có icon» — tông màu / icon do FE-gen chọn, không có khoá trong `screens.yaml` `[AI-PROPOSED]`. Trạng thái dùng cột bool chuẩn của khung (`cell: status`, preset `active`: biểu tượng ✓ / ✗) như #1–#3; F-02-02 M1 viết "pill có viền «Sử dụng» / «Ngừng sử dụng»" ⇒ điểm mở CHUNG của các danh mục `[NEEDS CONFIRMATION: Q5 — icon hay pill chữ]` (DEVIATION D7).

**Hàng chip trạng thái:** một cột chính = Trạng thái (bit sử dụng / không sử dụng) ⇒ chip CHỌN ĐƠN, kèm số đếm (5.2). Cột Loại là phân loại (không phải trạng thái) nên không phải cột chip — ghi lý do để C38 không đòi chip thứ hai.

**Danh sách (R83):** Excel mặc định "có" ⇒ KHÔNG khai `exclude`; cỡ trang 50 / 100 ở `pageSize` (9.16).

## 📋 Dev verify checklist

- [x] Mục đích section đúng business intent? (dev đã chốt prep-prompt 2026-11-22)
- [x] Vocabulary shorthand đúng? (audit standard · permission standard + Export · volume small · scope hotel)
- [ ] **Nhật ký lô** (9.19): chấp nhận MỘT dòng tổng kết cho cả lô thay vì từng dòng (DEVIATION D2)?
- [ ] **CountReferences / CountReferencesBatch** (5.7, 5.8): quyền `Index`? Máy chủ có ép xác nhận khi ngừng sử dụng còn tham chiếu (9.8, 9.18) — mặc định KHÔNG? (cách M6 tính dòng còn con đang Sử dụng: đã chốt, điều phối 2026-11-22)
- [ ] **Nhập Excel** (5.14, 9.17): đường nhập đi qua H1 nhờ gọi `Create` — bước BE có test? Giá trị chữ cột Trạng thái; tệp còn dòng lỗi khi xác nhận nhập có bị chặn cả tệp không?
- [ ] **Cột Trạng thái** hiện icon (như #1–#3 — đang dùng) hay pill chữ «Sử dụng / Ngừng sử dụng» (đúng chữ F-02-02 M1)?
- [ ] Edge cases ⚠️ Verify: 9.3, 9.5, 9.6, 9.8, 9.11, 9.12, 9.15, 9.17, 9.18, 9.19, 9.20
- [ ] CategoryData: chỉ enum `ZoneTypes` — không sqlCache (H1)?

Đã `status: reviewed` (dev chốt 2026-11-22) → chạy `/analyst Module:Zone`.
