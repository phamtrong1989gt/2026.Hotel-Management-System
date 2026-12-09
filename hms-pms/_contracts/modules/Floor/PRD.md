---
module: Floor
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-22
generator: /spec-prep
status: reviewed
---

# PRD — Floor (Tầng)

> Đầu vào: `prep-prompt.md` (dev chốt 2026-11-22, KHÔNG sửa) · chức năng `_architecture/features/F-02-03-tang.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M4; R-02-03-1…19) · DDL `_architecture/sql-table/Floor.sql` (+ `Zone.sql`, `Room.sql` chỉ đọc) · `_plan/prompts/09-Floor.md` · `_architecture/_session/conventions.md` §3 (H1: A-83, A-84, A-85).
> `status: reviewed` vì dev nói «Đồng ý và ko có xuất nhập excel» cho bản tóm tắt prep-prompt (2026-11-22); điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`. MỘT điểm prep-prompt LỆCH tệp chức năng (khu vực có đổi được khi sửa không) đã áp theo tệp chức năng — xem 9.8 + DEVIATION D1 + checklist cuối.
> Mẫu cùng loại đã sinh để đối chiếu cấu trúc: `Zone` (#8 — THEO KHÁCH SẠN + chặn «còn con đang Sử dụng» + hàng loạt + hộp M6) và `RoomType` (#10 — `GetNextOrder` + Thứ tự điền sẵn). KHÁC cả hai: KHÔNG Xuất / Nhập Excel (dev chốt), có KHOÁ NGOẠI LOGIC tới Zone (`ZoneId`, cùng khách sạn, bất biến), `Name` duy nhất theo (khách sạn, khu vực), bật lại tầng bị chặn khi khu vực cha đang Ngừng sử dụng.

## 0. Executive Summary

- **Mục đích module:** danh mục tầng của MỘT khu vực trong khách sạn đang làm việc; tầng là cấp trung gian giữa khu vực và phòng, thứ tự hiển thị do `Order` quyết định (F-02-03 «Mục tiêu»).
- **Stakeholders:** Quản trị viên (sửa danh mục) · module Phòng F-02-05 (`Room.FloorId` — đếm tham chiếu, chặn «còn phòng đang Sử dụng») · module Khu vực F-02-02 (chặn Ngừng sử dụng khu vực khi còn tầng đang Sử dụng — đã làm ở #8).
- **Giá trị:** cấu hình theo khách sạn, tách bạch giữa các khách sạn ngay ở máy chủ (A-10, H1); không thêm được tầng dưới khu vực đã ngừng, không ngừng được tầng còn phòng đang dùng.
- **Độ phức tạp:** Simple về dữ liệu (1 entity, 5 cột nghiệp vụ gồm `ZoneId` + `HotelId` + 4 cột kiểm toán, không bảng con) — nhưng là danh mục THEO KHÁCH SẠN ĐẦU TIÊN có KHOÁ NGOẠI LOGIC tới danh mục theo khách sạn khác (Zone): phải kiểm cùng khách sạn (`RequireSameHotelAsync`, A-84) và cùng trạng thái; bốn loại chặn khi ghi (PARENT_INACTIVE · CHILD_ACTIVE · IN_USE · trùng theo khu vực).
- **Rủi ro chính:** (1) khoá hàng khu vực «tới khi ghi xong» (R-02-03-11) không làm trọn được trong khung — A-85 chặn `UpdateWhereAsync` / `ExecuteUpdate` (xem 9.19, GAP G2); (2) ô lọc Khu vực ở cột chỉ CHỌN MỘT (khung không có lọc chọn nhiều cho khoá ngoại tới danh mục theo khách sạn — GAP G1); (3) danh sách tham chiếu logic (DC-12) chưa chốt nơi giữ — QP-5 `[NEEDS CONFIRMATION: QP-5]`; (4) nhật ký của thao tác hàng loạt: nguồn đòi từng dòng, khung ghi MỘT dòng tổng kết (9.18).
- **Ngoài phạm vi:** Xuất / Nhập Excel (dev chốt 2026-11-22); lối «Ngừng sử dụng các phòng của tầng» / chuyển màn Phòng (R-02-03-12, hoãn cùng #11); tab «Tầng» nhúng trong hộp khách sạn (làm ở phần 2 của Hotel #7); ô chọn tầng cho Phòng (làm ở module Phòng, nạp qua API có phạm vi); dữ liệu khởi tạo (R-02-03-19: KHÔNG seed); phát sự kiện (không có).

## 1. Mục đích

Quản lý tầng của khách sạn đang làm việc: thêm / sửa / xoá, ngừng sử dụng và thao tác nhiều dòng một lần. Mỗi tầng thuộc đúng MỘT khách sạn và đúng MỘT khu vực của khách sạn đó; `HotelId` KHÔNG do giao diện gửi — máy chủ suy từ vai trò đang dùng (A-83) và ghi lúc tạo, bất biến sau đó (R-02-03-1); `ZoneId` do người dùng chọn lúc thêm, phải là khu vực cùng khách sạn đang Sử dụng, và KHÔNG đổi được sau khi tạo (R-02-03-2). `Room.FloorId` tham chiếu tầng theo `Id` (không khoá ngoại vật lý — A-60).

Màn hình là MÀN RIÊNG trong menu «Cấu hình khách sạn» (route `floor`), KHÔNG phải tab 4 của hộp khách sạn (dev chốt 2026-11-22, khác UI-02-03-7).

## 2. Schema attributes (vocabulary)

```yaml
audit: standard            # CreatedDate, CreatedUser, UpdatedDate, UpdatedUser (R-02-03-16, A-59)
naturalKey: (không dùng shorthand Code)   # Code KHÔNG có luật tập ký tự, sửa được sau khi tạo → xem §10
permission: standard       # Index / Edit / Delete (Detail BỎ 2026-12-03 — A-145) — KHÔNG Export (dev chốt 2026-11-22); hàng loạt theo quyền hành động đơn
volume: small              # vài chục tầng / khách sạn (≪ 5000) — NHƯNG KHÔNG categoryData (entity theo khách sạn, A-84 mục 4)
crud: standard             # + Count (hàng chip) + GetNextOrder + SearchZones / SearchActiveZones + CountReferences / CountReferencesBatch + BatchDelete / BatchActivate / BatchDeactivate
scope: hotel               # IHotelScoped (HotelId) — repository kế thừa HotelScopedRepository<,> (H1, A-84)
```

**Auto-extras** (từ `vocabulary.crud.autoExtras`): `GetByCode` KHÔNG sinh — module khác tham chiếu theo `Id` `[AI-PROPOSED]`; `EditFloorStatusCommand` KHÔNG sinh — `Status` là bit bật / tắt đi cùng form sửa (A-60); bật / tắt hàng loạt là `BatchActivate` / `BatchDeactivate` (5.13, 5.14).

## 3. SQL DDL

**Bảng sở hữu:** `Floor` · Nguồn DDL: `{app_contracts}/_architecture/sql-table/Floor.sql` (bản chép dưới đây chỉ để đọc — nguồn sự thật là tệp bảng, rules.md A3). 11 cột theo DDL (prompt module 09 ghi «10 cột» — đếm lại theo tệp: Id · HotelId · ZoneId · Code · Name · Order · Status + 4 cột AUD4).

```sql
-- ────────────────────────────────────────────────────────────────────────────
-- 1. Floor — Tầng (root, THEO KHÁCH SẠN; MOD-02 F03)
-- ────────────────────────────────────────────────────────────────────────────
CREATE TABLE dbo.Floor (
    Id            int            IDENTITY(1,1) NOT NULL,
    HotelId       int            NOT NULL,   -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    ZoneId        int            NOT NULL,   -- tham chiếu Zone cùng khách sạn (không khoá ngoại)
    Code          nvarchar(50)   NOT NULL,
    Name          nvarchar(200)  NOT NULL,
    [Order]       int            NOT NULL,   -- 0..9999, không bắt buộc duy nhất
    Status        bit            NOT NULL CONSTRAINT DF_Floor_Status DEFAULT (1),
    CreatedDate   datetime2      NOT NULL,
    CreatedUser   int            NOT NULL,   -- 0 = Hệ thống (A-59)
    UpdatedDate   datetime2      NULL,
    UpdatedUser   int            NULL,
    CONSTRAINT PK_Floor PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Floor_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_Floor_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_Floor_Order CHECK ([Order] BETWEEN 0 AND 9999)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_Floor_HotelId_Code ON dbo.Floor (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_Floor_HotelId_ZoneId_Name ON dbo.Floor (HotelId, ZoneId, Name);
CREATE NONCLUSTERED INDEX IX_Floor_ZoneId ON dbo.Floor (ZoneId);
```

Floor KHÔNG có cột `Type` (R-02-03-10). Model + EF + repository của `Floor` ĐÃ CÓ (chuỗi Zone #8 tạo): DÙNG NGUYÊN, KHÔNG ghi đè — chỉ THÊM service / controller / DTO / test.

### Bảng dùng chung (tự tạo nếu thiếu)

| Entity | Vai trò | Nguồn DDL | Tạo | Dùng để |
|---|---|---|---|---|
| `Zone` | `(lookup, external)` — chỉ đọc, F-02-02 (module Khu vực) sở hữu | `{app_contracts}/_architecture/sql-table/Zone.sql` | KHÔNG (đã có đầy đủ module #8: entity · EF · `IZoneRepository`) — dùng nguyên | nạp ô chọn Khu vực (ô thêm + ô lọc), kiểm `ZoneId` cùng khách sạn (`RequireSameHotelAsync`) và `Status` (R-02-03-11), lấy tên khu vực gắn vào dòng lưới. Có `HotelId` ⇒ repository có phạm vi. KHÔNG sửa Zone / ZoneController / spec Zone. |
| `Room` | `(lookup, external)` — chỉ đọc, F-02-05 (module Phòng) sở hữu | `{app_contracts}/_architecture/sql-table/Room.sql` | KHÔNG (model + repository đã có — Zone #8 / RoomType #10) — THÊM MỘT hàm đọc `CountByFloorAsync` vào `IRoomRepository` / `RoomRepository` (tổng + đang Sử dụng theo `FloorId`, MỘT `GROUP BY`, trong khách sạn của request; chỉ THÊM, không đổi thành viên khác) | ĐẾM phòng đang Sử dụng theo `FloorId` (chặn Ngừng sử dụng, R-02-03-12) và đếm tham chiếu `Room.FloorId` (DC-12; có `IX_Room_FloorId`). KHÔNG controller / dịch vụ / DTO; KHÔNG sửa DDL. |
| `ApplicationUser` | `(lookup, external)` Core | — | không (lõi) | cột kiểm toán `CreatedUser` / `UpdatedUser` — gắn tên qua dịch vụ ánh xạ người dùng của lõi. |

## 4. Entity tree

```
Floor (root, IAggregateRoot, IHotelScoped)        — no children (single-entity); module = controller = entity = Floor
├── (đọc) Zone@Main                               — lookup, external, IHotelScoped; nạp ô chọn + kiểm ZoneId cùng khách sạn / đang Sử dụng (không con, không cascade)
└── (đọc) Room@Main                               — lookup, external, IHotelScoped; chỉ đếm Room.FloorId (không con, không cascade)
```

**Atomic API scopes:**
- Create → INSERT `Floor` (+ nhật ký từng trường); `HotelId` do máy chủ gán từ ngữ cảnh; `ZoneId` phải cùng khách sạn và đang Sử dụng
- Edit → UPDATE `Floor` (+ nhật ký MỘT dòng mỗi trường đổi); KHÔNG đổi `HotelId` / `ZoneId`; `Status` false → true: khu vực cha phải đang Sử dụng (9.7); true → false: xem 9.9, 9.10
- Delete → REJECT khi còn `Room` tham chiếu (đếm ở dịch vụ, KHÔNG có FK / DB cascade), ngược lại DELETE thật một dòng; KHÔNG xoá mềm (R-02-03-14)
- BatchDelete → như Delete nhưng TỪNG dòng: dòng còn phòng tham chiếu bị loại (IN_USE), các dòng khác vẫn xoá
- BatchActivate / BatchDeactivate → UPDATE `Status`, `UpdatedDate`, `UpdatedUser` từng dòng; BatchActivate: dòng dưới khu vực Ngừng sử dụng bị chặn (PARENT_INACTIVE); BatchDeactivate: dòng còn phòng đang Sử dụng bị chặn (CHILD_ACTIVE)

## 5. Functions / Endpoints

**Quick nav:** [SearchPaged](#51-searchpaged) · [Count](#52-count) · [GetById](#53-getbyid) · [GetNextOrder ⭐](#54-getnextorder) · [SearchZones ⭐](#55-searchzones) · [SearchActiveZones ⭐](#56-searchactivezones) · [Create](#57-create) · [Edit](#58-edit) · [Delete](#59-delete) · [CountReferences ⭐](#510-countreferences) · [CountReferencesBatch ⭐](#511-countreferencesbatch) · [BatchDelete ⭐](#512-batchdelete) · [BatchActivate ⭐](#513-batchactivate) · [BatchDeactivate ⭐](#514-batchdeactivate)

Mọi endpoint chỉ xử lý khách sạn đang làm việc (suy từ vai trò — A-83; KHÔNG có tham số `HotelId`). Đơn vị của vai trò chưa gán khách sạn ⇒ máy chủ từ chối cả module (fail-closed của H1) `[AI-PROPOSED: câu chữ do lõi H1 quyết]`. KHÔNG có endpoint Xuất / Nhập Excel (dev chốt 2026-11-22).

---

### 5.1 SearchPaged
**`GET /api/main/Floor/SearchPaged`** · Permission: Index

**Input fields:**
| Field | Type | Required | Default | Note |
|---|---|---|---|---|
| PageIndex | int | no | 1 | 1-based |
| PageSize | int | no | **50** (R-02-03-18) | tối đa **100** (`listStandard.pageSize`, spec-lint R83 LS8) — xem 9.16 |
| SortBy / SortType | string | no | `Order` tăng dần rồi `Code` tăng dần (R-02-03-18) | cho phép sắp theo: Id, Order, Code, Name, ZoneId, Status, CreatedDate, UpdatedDate |
| ZoneId | int | no | — | lọc theo Khu vực — CHỌN MỘT (ô lọc ở tiêu đề cột Khu vực; GAP G1) |
| Code | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Mã) |
| Name | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Tên) |
| Status | bool | no | — | lọc Sử dụng / Ngừng sử dụng (ô tìm ở cột Trạng thái + hàng chip, xem 5.2) |

**Business behavior — Filter:**
1. Lọc theo Khu vực (một khu vực); bỏ trống = mọi khu vực.
2. Tìm theo Mã (chứa chuỗi, không phân biệt hoa thường).
3. Tìm theo Tên (chứa chuỗi, không phân biệt hoa thường).
4. Lọc theo Trạng thái (một giá trị: Sử dụng hoặc Ngừng sử dụng; bỏ trống = Tất cả).
5. KHÔNG có ô tìm nhanh riêng ngoài lưới (UI-02-03-3, luật L4); «tìm theo `Code` hoặc `Name`» của luồng Xem làm được bằng hai ô ở tiêu đề cột.
6. Chỉ trả tầng của khách sạn đang làm việc (R-02-03-1); hiện MỌI tầng kể cả Ngừng sử dụng và tầng dưới khu vực đã ngừng.

**Business behavior — Sort:** mặc định `Order` tăng dần rồi `Code` tăng dần (R-02-03-18, OQ-M02-022 còn mở — dùng mặc định); `SortBy` không hợp lệ ⇒ rơi về mặc định, không báo lỗi.

**Outcomes:**
- Trả danh sách phân trang kèm tổng số dòng và thông tin trang; mỗi dòng mang `ZoneId` + TÊN khu vực (gắn theo lô một truy vấn — 9.12).
- Cột hiển thị: STT · Khu vực · Thứ tự · Mã · Tên · Trạng thái · Ngày tạo · Ngày sửa (F-02-03, bảng Tác động bảng — SELECT).

**Edge cases:** [9.5](#95-khách-sạn-khác--đơn-vị-chưa-gán-khách-sạn) · [9.16](#916-cỡ-trang-mặc-định-50-tối-đa-100)

---

### 5.2 Count
**`GET /api/main/Floor/Count`** · Permission: Index

**Why exist:** hàng chip trạng thái «Tất cả · Sử dụng · Ngừng sử dụng» kèm số đếm ở đầu danh sách (M1) — số bản ghi theo từng giá trị Trạng thái.

**Input fields:** cùng bộ lọc với SearchPaged, TRỪ cột Trạng thái (chính cột chip) và phân trang.

**Business behavior:**
1. Áp bộ lọc Khu vực / Mã / Tên đang có (nếu người dùng đã chọn / gõ ở tiêu đề cột).
2. Đếm số bản ghi theo Sử dụng, Ngừng sử dụng TRONG khách sạn đang làm việc; «Tất cả» = tổng hai nhóm.

**Outcomes:** trả hai số đếm (Sử dụng, Ngừng sử dụng) + tổng.

---

### 5.3 GetById
**`GET /api/main/Floor/GetById/{id}`** · Permission: Index

**Input fields:** `id` (int, bắt buộc).

**Business behavior:** nạp lại bản ghi MỚI NHẤT theo Id trước khi mở hộp sửa (F-02-03 — luồng Sửa bước 1).

**Outcomes:**
- Có bản ghi → trả đủ Khu vực (Id + tên), Mã, Tên, Thứ tự, Trạng thái, các cột kiểm toán.
- Không còn bản ghi → báo «Dữ liệu không tồn tại» (NOT_FOUND).
- Bản ghi thuộc khách sạn KHÁC → từ chối ở máy chủ, không trả dữ liệu (R-02-03-1, HOTEL_MISMATCH; kể cả gọi thẳng API; hàm THEO ID — A-84 §3).

**Edge cases:** [9.5](#95-khách-sạn-khác--đơn-vị-chưa-gán-khách-sạn) · [9.12](#912-sửa-hoặc-xoá-bản-ghi-không-còn)

---

### 5.4 GetNextOrder ⭐
**`GET /api/main/Floor/GetNextOrder?zoneId=…`** · Permission: Index `[AI-PROPOSED]` — tên hàm + quyền (đọc nông) do AI đặt; prep-prompt nêu hành vi (Thứ tự điền sẵn theo khu vực), không nêu hàm

**Why exist:** M2 điền sẵn ô Thứ tự khi mở hộp THÊM (R-02-03-9) và tính lại khi người dùng đổi khu vực trong hộp thêm mà chưa sửa tay Thứ tự (UI-02-03-5 `[AI đề xuất]`, dev duyệt 2026-11-21). Khung không có giá trị mặc định ĐỘNG cho ô (GAP G3) ⇒ giao diện gọi hàm này rồi điền.

**Input fields:** `zoneId` (int, bắt buộc).

**Business behavior:**
1. Khu vực phải thuộc khách sạn đang làm việc: khách sạn KHÁC ⇒ từ chối (HOTEL_MISMATCH); không còn ⇒ báo «Dữ liệu không tồn tại» (hàm THEO ID — A-84 §3).
2. Trả `Order` lớn nhất của MỌI tầng cùng khu vực (kể cả Ngừng sử dụng) + 1; khu vực chưa có tầng ⇒ 1; lớn nhất = 9999 ⇒ trả 9999 (trần miền 0–9999) `[AI-PROPOSED: phép tính kể cả Ngừng sử dụng + trần; nguồn chỉ nói «lớn nhất của các tầng cùng khu vực cộng 1 (1 khi chưa có tầng)»]`.

**Outcomes:** một số nguyên. Chỉ ĐỌC — KHÔNG tự tăng khi lưu, KHÔNG điền lại khi người dùng xoá trắng ô (R-02-03-9); hai hộp mở cùng lúc có thể nhận cùng số — Thứ tự không bắt buộc duy nhất (R-02-03-8). Chế độ sửa KHÔNG gọi.

**Edge cases:** [9.13](#913-thứ-tự-điền-sẵn-xoá-trắng-và-trần-9999)

---

### 5.5 SearchZones ⭐
**`GET /api/main/Floor/SearchZones?key=…`** · Permission: Index `[AI-PROPOSED]` — đặt TRONG controller Floor, KHÔNG sửa ZoneController (điều phối chốt 2026-11-22)

**Why exist:** ô lọc Khu vực ở tiêu đề cột M1 (UI-02-03-2). Khu vực của khách sạn phụ thuộc khách sạn nên KHÔNG vào danh mục dùng chung (`categoryData` — A-84 mục 4) ⇒ nạp qua API có phạm vi.

**Input fields:** `key` (chuỗi, tuỳ chọn) — gõ vào ô tìm.

**Business behavior:** trả khu vực CỦA KHÁCH SẠN đang làm việc có Mã hoặc Tên chứa `key` (trống ⇒ đầu danh sách theo Mã), MỌI trạng thái (tầng còn nằm dưới khu vực đã ngừng nên vẫn lọc được), tối đa 20 mục `[AI-PROPOSED: trần theo SearchDepartments của Hotel]`; mỗi mục chỉ Id + Mã + Tên + nhãn hiển thị «Mã - Tên».

**Outcomes:** danh sách rút gọn; không lộ cột khác của khu vực (Loại, kiểm toán).

---

### 5.6 SearchActiveZones ⭐
**`GET /api/main/Floor/SearchActiveZones?key=…`** · Permission: Index `[AI-PROPOSED]`

**Why exist:** ô chọn Khu vực ở hộp Thêm chỉ nhận khu vực đang Sử dụng (M2; R-02-03-11 — thêm dưới khu vực đang Ngừng sử dụng bị từ chối). Tách khỏi 5.5 vì ô tìm của khung chỉ gửi `key` (không có tham số «chỉ Sử dụng») `[AI-PROPOSED]`.

**Business behavior:** như 5.5 nhưng CHỈ khu vực `Status = true`. Máy chủ vẫn kiểm lại ở Create (5.7 bước 4) — không tin ô chọn.

**Outcomes:** như 5.5.

---

### 5.7 Create
**`POST /api/main/Floor/Create`** · Permission: Edit

**Input fields:**
| Field | Type | Required | Validation | Nguồn |
|---|---|---|---|---|
| ZoneId | int | yes | khu vực CÙNG khách sạn, đang Sử dụng; KHÔNG đổi được sau khi tạo | R-02-03-2, R-02-03-11; BR-M02-003/027/152 |
| Code | string | yes | bỏ khoảng trắng đầu / cuối rồi mới kiểm; ≤ 50; duy nhất theo khách sạn | R-02-03-3, R-02-03-4; BR-M02-005, BR-M02-151 |
| Name | string | yes | bỏ khoảng trắng đầu / cuối; ≤ **200** (tính sau khi bỏ khoảng trắng); duy nhất theo (khách sạn, khu vực) | R-02-03-5, R-02-03-6; BR-M02-006/095/151; INV-10 |
| Order | int | yes | số nguyên 0–9999; KHÔNG bắt buộc duy nhất; bỏ trống ⇒ từ chối (không âm thầm 0) | R-02-03-8; BR-M02-028/151 |
| Status | bool | no | mặc định bật (Sử dụng) | R-02-03-15; BR-M02-009 |

**Business behavior:**
1. Bỏ khoảng trắng đầu / cuối của Mã và Tên, rồi kiểm bắt buộc, độ dài, miền của Thứ tự (kiểm ở máy chủ, kể cả gọi thẳng API).
2. `ZoneId` phải là khu vực của khách sạn đang làm việc: khách sạn KHÁC ⇒ từ chối 403 (HOTEL_MISMATCH); không tồn tại ⇒ báo không tìm thấy khu vực (R-02-03-1; A-84 §2).
3. Khu vực đang Ngừng sử dụng ⇒ CHẶN «Khu vực [Mã] đã ngừng sử dụng» dưới ô Khu vực (R-02-03-11, PARENT_INACTIVE).
4. Kiểm trùng Mã với MỌI tầng CỦA KHÁCH SẠN ĐANG LÀM VIỆC, rồi trùng Tên với MỌI tầng CỦA KHU VỰC ĐÃ CHỌN — kể cả tầng Ngừng sử dụng, không phân biệt hoa thường (R-02-03-4, R-02-03-6, R-02-03-7).
5. Ghi `HotelId` = khách sạn của vai trò (KHÔNG nhận từ giao diện — R-02-03-1); điền ngày tạo / người tạo (người đang đăng nhập); người dùng không nhập (R-02-03-16).
6. Ghi bản ghi; ghi nhật ký thao tác cùng giao dịch (R-02-03-17, A-67). Đọc lại `Status` của khu vực TRONG CHÍNH giao dịch ghi — khoảng hở còn lại ở 9.19.
7. Hộp thoại đóng và danh sách nạp lại.

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Mã / Tên rỗng → «Mã không được để trống» / «Tên không được để trống» dưới đúng ô (REQUIRED).
- Vượt độ dài → «Mã tối đa 50 ký tự» / «Tên tối đa 200 ký tự» (LENGTH) `[AI đề xuất câu chữ — F-02-03]`.
- Thứ tự trống / ngoài 0–9999 / không nguyên → «Thứ tự phải là số nguyên từ 0 đến 9999» dưới ô Thứ tự (ORDER_INVALID).
- Mã trùng → «Mã đã tồn tại»; Tên trùng → «Tên đã tồn tại» (DUPLICATE; dưới đúng ô, không ghi — R-02-03-7).
- Khu vực khách sạn khác → từ chối, không ghi (HOTEL_MISMATCH). Khu vực đã ngừng → PARENT_INACTIVE (bước 3).

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng) · [9.3](#93-mã--tên-rỗng--vượt-độ-dài--thứ-tự-ngoài-miền--thiếu-khu-vực) · [9.5](#95-khách-sạn-khác--đơn-vị-chưa-gán-khách-sạn) · [9.6](#96-thêm-tầng-dưới-khu-vực-ngừng-sử-dụng) · [9.19](#919-khu-vực-đổi-trạng-thái-giữa-lúc-kiểm-và-lúc-ghi)

---

### 5.8 Edit
**`PUT /api/main/Floor/Edit`** · Permission: Edit

**Input fields:** `Id` (bắt buộc) + Mã · Tên · Thứ tự · Trạng thái như Create. KHÔNG có `ZoneId` (bất biến — R-02-03-2) và KHÔNG có trường xác nhận phụ. Lệnh Sửa KHÔNG có giá trị mặc định cho Trạng thái (client bỏ trường ⇒ từ chối, không lặng lẽ bật lại tầng đang Ngừng sử dụng).

**Business behavior:**
1. Nạp bản ghi theo Id; không còn ⇒ báo không tồn tại; thuộc khách sạn khác ⇒ từ chối (R-02-03-1).
2. Bỏ khoảng trắng đầu / cuối, kiểm như Create; kiểm trùng LOẠI TRỪ chính bản ghi: Mã theo khách sạn, Tên theo khu vực HIỆN CỦA tầng (R-02-03-7). `Code` sửa được sau khi tạo; `HotelId` và `ZoneId` KHÔNG đổi (R-02-03-1, R-02-03-2).
3. `Status` đổi false → true: khu vực cha PHẢI đang Sử dụng, nếu không ⇒ CHẶN «Hãy dùng lại khu vực [Mã] trước» (R-02-03-11, PARENT_INACTIVE).
4. `Status` đổi true → false: (a) còn phòng ĐANG Sử dụng (`Room.FloorId` = Id, `Status` = true) ⇒ CHẶN, nêu số phòng đang Sử dụng (R-02-03-12, CHILD_ACTIVE; KHÔNG nút chuyển màn Phòng — dev chốt 2026-11-22); (b) không còn nhưng đếm tham chiếu (DC-12: `Room.FloorId`, mọi trạng thái) > 0 ⇒ cảnh báo M4 nêu số phòng, chỉ ghi khi người dùng xác nhận (R-02-03-13) — bước của giao diện, máy chủ KHÔNG ép cờ xác nhận `[AI-PROPOSED; NEEDS CONFIRMATION: Q3]`.
5. Ghi người sửa / ngày sửa (R-02-03-16); ghi nhật ký MỘT dòng cho mỗi trường đổi (R-02-03-17, A-67).
6. Đóng hộp thoại, nạp lại danh sách.

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Bản ghi không còn → «Dữ liệu không tồn tại» (NOT_FOUND).
- Trùng / sai định dạng → như Create.
- Bật lại dưới khu vực ngừng → «Hãy dùng lại khu vực [Mã] trước» (PARENT_INACTIVE).
- Ngừng sử dụng khi còn phòng đang Sử dụng → CHILD_ACTIVE: «Tầng còn N phòng đang Sử dụng, không thể ngừng sử dụng» `[AI đề xuất câu chữ — F-02-03]`.

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng) · [9.4](#94-đổi-mã-khi-phòng-đang-tham-chiếu) · [9.7](#97-bật-lại-tầng-khi-khu-vực-ngừng-sử-dụng) · [9.8](#98-khu-vực-không-đổi-được-sau-khi-tạo) · [9.9](#99-ngừng-sử-dụng-khi-còn-phòng-đang-sử-dụng) · [9.10](#910-ngừng-sử-dụng-khi-chỉ-còn-phòng-đã-ngừng) · [9.12](#912-sửa-hoặc-xoá-bản-ghi-không-còn) · [9.19](#919-khu-vực-đổi-trạng-thái-giữa-lúc-kiểm-và-lúc-ghi)

---

### 5.9 Delete
**`DELETE /api/main/Floor/Delete/{id}`** · Permission: Delete

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Nạp bản ghi; không còn ⇒ báo không tồn tại; thuộc khách sạn khác ⇒ từ chối.
2. Đếm bản ghi `Room` đang tham chiếu `FloorId` (DC-12, R-02-03-14) — MỌI trạng thái, không chỉ đang Sử dụng.
3. Tổng > 0 ⇒ CHẶN, giữ bản ghi; người dùng chỉ còn cách Ngừng sử dụng (theo điều kiện 5.8 bước 4).
4. Tổng = 0 ⇒ xoá THẬT một dòng (không xoá mềm), ghi nhật ký cùng giao dịch (R-02-03-17).
5. Mã / Tên của bản ghi đã xoá thật được dùng lại (R-02-03-7).

**Outcomes:**
- Xoá được → trả bản ghi vừa xoá; đóng hộp thoại, nạp lại danh sách.
- Còn tham chiếu → «Không thể xoá vì đã có N bản ghi khác sử dụng» (IN_USE; N = số `Room`).
- Không còn → «Dữ liệu không tồn tại».

**Edge cases:** [9.11](#911-xoá-khi-còn-tham-chiếu) · [9.12](#912-sửa-hoặc-xoá-bản-ghi-không-còn) · [9.19](#919-khu-vực-đổi-trạng-thái-giữa-lúc-kiểm-và-lúc-ghi)

---

### 5.10 CountReferences ⭐
**`GET /api/main/Floor/CountReferences/{id}`** · Permission: Index `[AI-PROPOSED]` — xem QUESTION Q2 (cùng lựa chọn Zone / RoomType)

**Why exist:** F-02-03 buộc giao diện biết số tham chiếu TRƯỚC khi hiện hộp: (a) Xoá — đếm trước, có tham chiếu thì chặn và KHÔNG hiện xác nhận xoá (luồng Xoá bước 1–3); (b) đổi Trạng thái bật → tắt rồi Lưu — nếu còn phòng đang Sử dụng thì hiện câu chặn nêu số GẮN VÀO công tắc Trạng thái (lõi tự hiện lỗi của ô; R-02-03-12); nếu chỉ còn phòng đã ngừng thì hiện cảnh báo M4 kèm số (R-02-03-13). Máy chủ Delete / Edit vẫn tự đếm lại (không tin giao diện).

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Nạp tầng theo `id` qua repository có phạm vi (`ExistsAsync`) TRƯỚC khi đếm — hàm THEO ID (A-84 §3): Id của tầng khách sạn KHÁC ⇒ từ chối 403 (R-02-03-1), KHÔNG đếm, KHÔNG trả số; Id không còn ⇒ danh sách rỗng (không báo lỗi).
2. Sau khi bản ghi nạp được: đếm `Room` có `FloorId` = id TRONG khách sạn đang làm việc (bảng chi-doc `Room` — repository có phạm vi).
3. Trả danh sách (tên bảng, tổng số lượng, số đang Sử dụng) — một phần tử cho `Room` khi tổng > 0; N của IN_USE = tổng `[AI-PROPOSED — cùng hình dạng với Zone / RoomType]`.
4. Nguồn mã đếm: R-02-03-12 (đếm đang Sử dụng), R-02-03-13 / R-02-03-14 (DC-12). Theo DDL hiện tại chỉ `Room` mang `FloorId` (F-02-03 «Tác động bảng»); thêm bảng tham chiếu khác về sau không đổi giao diện (QP-5).

**Outcomes:** danh sách tham chiếu; rỗng = không bị cản (hoặc Id không còn); số đang Sử dụng > 0 nghĩa là Ngừng sử dụng sẽ bị chặn (CHILD_ACTIVE); Id khách sạn khác ⇒ 403, không có số đếm.

**Performance:** MỘT phép đếm gom theo `FloorId` có chỉ mục `IX_Room_FloorId` (đã có trong DDL). **Security:** chỉ đọc, chỉ số đếm, không lộ dữ liệu phòng; không dò được số của khách sạn khác. **Edge cases:** [9.9](#99-ngừng-sử-dụng-khi-còn-phòng-đang-sử-dụng) · [9.10](#910-ngừng-sử-dụng-khi-chỉ-còn-phòng-đã-ngừng) · [9.11](#911-xoá-khi-còn-tham-chiếu)

---

### 5.11 CountReferencesBatch ⭐
**`POST /api/main/Floor/CountReferencesBatch`** · Permission: Index `[AI-PROPOSED]` — xem QUESTION Q2

**Why exist:** M6 cần MỘT hộp xác nhận chung nêu TỔNG số phòng đang tham chiếu và số của TỪNG dòng đã chọn; gọi `CountReferences/{id}` N lần (≤ 100 dòng một trang) là N cuộc gọi `[AI-PROPOSED — prep-prompt nêu hành vi, không nêu hàm; mẫu Zone / RoomType]`.

**Input fields:** thân yêu cầu = danh sách Id đã chọn (kiểu `BatchActionRequest` của lõi, chỉ dùng `SelectedIds`); POST vì danh sách Id dài.

**Business behavior:**
1. Nạp các dòng đã chọn qua repository có phạm vi (`GetByIdsAsync`) TRƯỚC khi đếm — hàm THEO ID (A-84 §3): trong `SelectedIds` có BẤT KỲ Id thuộc khách sạn KHÁC ⇒ từ chối CẢ lô 403, không trả một phần, không đếm; Id không còn ⇒ bị bỏ qua.
2. Chỉ xét các dòng đang `Status = true` trong số đã nạp; dòng đã Ngừng sử dụng hoặc không còn bị bỏ qua.
3. MỘT truy vấn gom `Room` theo `FloorId` cho cả lô (không N truy vấn).
4. Trả danh sách (Id, Mã, Tên, số tham chiếu, số phòng đang Sử dụng) — một phần tử cho mỗi dòng có số tham chiếu > 0. Hộp M6 tính MỌI dòng trong danh sách vào tổng, KỂ CẢ dòng có số phòng đang Sử dụng > 0; riêng dòng đó nêu thêm «sẽ bị chặn (còn N phòng đang Sử dụng)» ngay tại dòng — máy chủ vẫn chặn CHILD_ACTIVE ở bảng kết quả hàng loạt dù người dùng xác nhận `[điều phối 2026-11-22; thống nhất Zone #8 / RoomType #10 / ServiceType #13]`. Danh sách rỗng ⇒ giao diện KHÔNG hiện M6 mà gọi thẳng `BatchDeactivate`.

**Outcomes:** danh sách tham chiếu theo từng dòng; số Id vượt `maxBatchSize` (100) ⇒ bị từ chối như các hàm lô khác; có Id khách sạn khác ⇒ 403 cả lô.
**Performance:** một `COUNT … GROUP BY FloorId` có chỉ mục. **Security:** chỉ số đếm theo dòng, trong khách sạn của vai trò; Id khách sạn khác bị từ chối trước khi đếm.

---

### 5.12 BatchDelete ⭐
**`POST /api/main/Floor/BatchDelete`** · Permission: Delete

**Input fields:** `BatchActionRequest` của lõi — `SelectedIds` (Id đã chọn, chỉ trong trang hiện tại, ≤ 100), `ConfirmIrreversible` (đặt true sau ô «Tôi hiểu…» của hộp xác nhận lõi), `DryRun?`, `IdempotencyKey?`.

**Business behavior:**
1. Chưa có `ConfirmIrreversible = true` ⇒ bộ thực thi lô từ chối, không xoá gì.
2. Kiểm TỪNG dòng độc lập: không còn (hoặc thuộc khách sạn khác — không thấy được) ⇒ NOT_FOUND; còn `Room` tham chiếu ⇒ IN_USE «Không thể xoá vì đã có N bản ghi khác sử dụng» (R-02-03-14) — kiểm bằng MỘT truy vấn gom cho cả lô (cùng luật với Delete đơn, đối xứng child-guard R57).
3. Dòng hợp lệ (không tham chiếu) được xoá THẬT; dòng bị chặn GIỮ NGUYÊN; các dòng khác vẫn xoá.
4. Trả bảng kết quả từng dòng (thành công / lỗi + lý do) cho hộp kết quả hàng loạt của lõi.

**Outcomes:** kết quả lô (tổng thành công, tổng lỗi, danh sách dòng lỗi + lý do).
**Nhật ký:** xem 9.18. **Edge cases:** [9.11](#911-xoá-khi-còn-tham-chiếu) · [9.18](#918-nhật-ký-của-thao-tác-hàng-loạt) · [9.19](#919-khu-vực-đổi-trạng-thái-giữa-lúc-kiểm-và-lúc-ghi)

---

### 5.13 BatchActivate ⭐
**`POST /api/main/Floor/BatchActivate`** · Permission: Edit

**Input fields:** `BatchActionRequest` — `SelectedIds` (≤ 100).

**Business behavior:**
1. Đặt `Status = true` cho TỪNG dòng; không còn ⇒ NOT_FOUND (ghi lý do vào kết quả dòng đó, các dòng khác vẫn xử lý).
2. Dòng đã Sử dụng ⇒ coi là xong (không đổi, không ghi lại).
3. Dòng đang Ngừng sử dụng mà khu vực cha CŨNG đang Ngừng sử dụng ⇒ BỊ CHẶN theo dòng «Hãy dùng lại khu vực [Mã] trước» (R-02-03-11, PARENT_INACTIVE; prep-prompt «Đặt Sử dụng hàng loạt: tầng dưới khu vực đang Ngừng sử dụng bị CHẶN theo dòng»); kiểm bằng MỘT truy vấn gom trạng thái các khu vực của cả lô (không N truy vấn); các dòng khác vẫn xử lý.
4. Điền `UpdatedDate` / `UpdatedUser` cho dòng đổi (R-02-03-16). KHÔNG cần xác nhận. Trả bảng kết quả từng dòng.

**Outcomes:** kết quả lô như 5.12 (dòng bị chặn nằm ở danh sách lỗi với mã PARENT_INACTIVE). **Edge cases:** [9.7](#97-bật-lại-tầng-khi-khu-vực-ngừng-sử-dụng) · [9.18](#918-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.14 BatchDeactivate ⭐
**`POST /api/main/Floor/BatchDeactivate`** · Permission: Edit

**Input fields:** `BatchActionRequest` — `SelectedIds` (≤ 100).

**Business behavior:**
1. Đặt `Status = false` cho TỪNG dòng; không còn ⇒ NOT_FOUND; dòng đã Ngừng sử dụng ⇒ coi là xong.
2. Mỗi dòng áp ĐÚNG luật như Edit đơn: còn phòng ĐANG Sử dụng ⇒ dòng đó BỊ CHẶN (CHILD_ACTIVE, nêu số phòng đang Sử dụng), các dòng khác vẫn xử lý (R-02-03-12). Kiểm bằng MỘT truy vấn gom cho cả lô (`Validate`, R53.R).
3. Bước CẢNH BÁO nằm ở giao diện (M6): giao diện gọi 5.11 trước; danh sách trả về không rỗng ⇒ hiện MỘT hộp xác nhận chung (tổng số phòng đang tham chiếu + số từng dòng, R-02-03-13; dòng còn phòng đang Sử dụng được nêu «sẽ bị chặn» `[điều phối 2026-11-22]`); Xác nhận ⇒ gọi hàm này cho MỌI dòng đã chọn; Từ chối ⇒ KHÔNG gọi, không ghi gì. Danh sách rỗng ⇒ gọi thẳng, không hộp.
4. Máy chủ KHÔNG ép cờ xác nhận ở đây `[AI-PROPOSED — cùng lựa chọn với Edit đơn, 5.8 bước 4; NEEDS CONFIRMATION: Q3]`.
5. Điền `UpdatedDate` / `UpdatedUser`. Trả bảng kết quả từng dòng.

**Outcomes:** kết quả lô như 5.12 (dòng bị chặn nằm ở danh sách lỗi với mã CHILD_ACTIVE).
**Edge cases:** [9.9](#99-ngừng-sử-dụng-khi-còn-phòng-đang-sử-dụng) · [9.17](#917-ngừng-sử-dụng-hàng-loạt) · [9.18](#918-nhật-ký-của-thao-tác-hàng-loạt)

## 6. Validation rules

| Field | Rules | Source |
|---|---|---|
| HotelId | máy chủ gán từ vai trò (A-83) · KHÔNG nhận từ giao diện · bất biến sau khi tạo · mọi truy vấn lọc theo nó; bản ghi khách sạn khác ⇒ từ chối | R-02-03-1; BR-M02-001/002; A-10, A-83, A-84; DDL `Floor.HotelId` |
| ZoneId | bắt buộc khi thêm · khu vực CÙNG `HotelId` (kiểm `RequireSameHotelAsync`) và đang Sử dụng · KHÔNG đổi được sau khi tạo (lệnh Sửa không có trường này) · khoá ngoại LOGIC, không khoá ngoại vật lý | R-02-03-2, R-02-03-11; BR-M02-003/027/152; A-60, A-84; DDL `Floor.ZoneId`, `IX_Floor_ZoneId` |
| Code | bắt buộc · bỏ khoảng trắng đầu / cuối trước khi kiểm và lưu · ≤ 50 · KHÔNG có luật tập ký tự · duy nhất THEO KHÁCH SẠN (không theo khu vực) không phân biệt hoa thường, tính cả tầng Ngừng sử dụng · SỬA ĐƯỢC sau khi tạo | R-02-03-3, R-02-03-4, R-02-03-7; BR-M02-005/008/151; OQ-M02-028; DDL `CK_Floor_Code`, `UX_Floor_HotelId_Code` |
| Name | bắt buộc · bỏ khoảng trắng đầu / cuối · ≤ **200** (đếm sau khi bỏ khoảng trắng) · duy nhất THEO (khách sạn, khu vực) không phân biệt hoa thường, tính cả tầng Ngừng sử dụng («TẦNG 5 » trùng «Tầng 5»); hai khu vực có thể cùng có «Tầng 5» | R-02-03-5, R-02-03-6, R-02-03-7; BR-M02-006/095/151; INV-10; DDL `CK_Floor_Name`, `UX_Floor_HotelId_ZoneId_Name` |
| Order | bắt buộc · số nguyên 0–9999 · KHÔNG bắt buộc duy nhất · kiểm ở giao diện LẪN máy chủ · điền sẵn lớn nhất của khu vực + 1 (không tự tăng khi lưu, không điền lại khi xoá trắng) | R-02-03-8, R-02-03-9; BR-M02-028/151; OQ-M02-050; DDL `CK_Floor_Order` |
| Status | bit · mặc định true (Sử dụng) CHỈ khi thêm (lệnh Sửa không có mặc định) · false → true: khu vực cha phải đang Sử dụng · true → false: chặn khi còn phòng đang Sử dụng; còn tham chiếu khác ⇒ cảnh báo · phân loại bật / tắt, KHÔNG vòng đời | R-02-03-11, R-02-03-12, R-02-03-13, R-02-03-15; BR-M02-009/010/012/152; A-60; DDL `DF_Floor_Status` |
| CreatedDate / CreatedUser | máy chủ điền khi tạo; dữ liệu nạp ghi `CreatedUser = 0` (không có seed — R-02-03-19) | R-02-03-16, A-59 |
| UpdatedDate / UpdatedUser | để trống tới lần sửa đầu; máy chủ điền mỗi lần sửa (kể cả bật / tắt hàng loạt) | R-02-03-16 |

Câu báo lỗi: theo bảng «Ngoại lệ & mã lỗi» của F-02-03 (rỗng, vượt độ dài, Thứ tự sai, trùng, khách sạn lệch, khu vực đổi, khu vực ngừng, không còn, ngừng sử dụng khi còn phòng, còn tham chiếu) — câu cụ thể ở 5.7 / 5.8 / 5.9 / 5.12. Tên mã (REQUIRED, LENGTH, ORDER_INVALID, DUPLICATE, HOTEL_MISMATCH, ZONE_IMMUTABLE, PARENT_INACTIVE, NOT_FOUND, CHILD_ACTIVE, IN_USE) là tên GỢI Ý `[AI đề xuất]` của F-02-03 — «mã lỗi kỹ thuật chốt ở GĐ 6»; PRD này dùng làm nhãn truy vết, KHÔNG đặt chuỗi mã vào hợp đồng (xem §10).

## 7. Permission matrix

Tên quyền = `Controller/Action` ở SSO (A-09, R67); mã `M02-F03-VIEW/-ADD/-EDIT/-DELETE` của SRS chỉ là cột truy vết (hàng loạt chưa có mã SRS).

| Endpoint | Permission |
|---|---|
| SearchPaged · Count · GetById · GetNextOrder · SearchZones · SearchActiveZones · CountReferences · CountReferencesBatch | `[AuthorizePermission("Index")]` |
| Create · Edit · BatchActivate · BatchDeactivate | `[AuthorizePermission("Edit")]` |
| Delete · BatchDelete | `[AuthorizePermission("Delete")]` |

Quyền cần seed ở SSO (`permission_registry: sso`, `@AppCode = hms`; dev tự chạy; script dự kiến `scripts/sql/2026-11-22_sso-070_floor.sql`, nhóm menu `CHKS` «Cấu hình khách sạn» đã có ở sso-064): `Floor/Index`, `Floor/Edit`, `Floor/Delete` — KHÔNG `Floor/Export`, KHÔNG `Floor/Import` (dev chốt 2026-11-22 «ko có xuất nhập excel»; prompt `09-Floor.md` liệt kê thêm Export · Import — DEVIATION D6). `Floor/Detail` ĐÃ BỎ 2026-12-03 (A-145, dev chốt): KHÔNG endpoint nào dùng (màn xem riêng không có — danh mục, D11); CSDL SSO đã chạy bản cũ gỡ bằng khối «A-145 — gỡ Detail thừa» cuối sso-070. Gợi ý menu: «Tầng», route `floor`, thứ tự 3 (giữa Khu vực 2 và Loại phòng 4), icon `stairs` — script quyết (điều phối chốt).

## 8. State machine

_(không có)_ — `Status` là bit phân loại Sử dụng / Ngừng sử dụng, không có chuyển trạng thái ràng buộc (A-60). Đổi bật → tắt kèm chặn «còn phòng đang Sử dụng» (9.9) và cảnh báo tham chiếu (9.10, 9.17); đổi tắt → bật chỉ khi khu vực cha đang Sử dụng (9.7).

## 9. Edge cases

### 9.1 Mã hoặc Tên trùng
- **Trigger:** thêm / sửa với Mã đã có TRONG CÙNG KHÁCH SẠN, hoặc Tên đã có TRONG CÙNG KHU VỰC — kể cả khác hoa thường («a1» ↔ «A1»), kể cả tầng đã Ngừng sử dụng.
- **Detection:** App-layer pre-check trùng Mã (theo khách sạn), trùng Tên (theo khu vực; loại trừ chính bản ghi khi sửa) qua repository có phạm vi khách sạn + DB UNIQUE `UX_Floor_HotelId_Code`, `UX_Floor_HotelId_ZoneId_Name` bắt race condition.
- **Handling:** Reject với message «Mã đã tồn tại» / «Tên đã tồn tại» dưới đúng ô; không ghi (R-02-03-7).
- **Confidence:** ✅ Cert
- **Why/Alternative considered:** hai khu vực của cùng khách sạn có thể cùng có tầng «Tầng 5» nhưng KHÔNG được trùng Mã (khách sạn nhiều toà đặt Mã có tiền tố toà) — OQ-M02-028 theo MẶC ĐỊNH, dev chốt 2026-11-22; muốn Mã duy nhất theo khu vực phải sửa chỉ mục ở `Floor.sql` + R-02-03-4.

### 9.2 Dùng lại Mã / Tên sau khi xoá
- **Trigger:** tạo tầng mới trùng Mã / Tên với tầng đã xoá thật.
- **Detection:** chỉ mục duy nhất chỉ xét các dòng còn tồn tại.
- **Handling:** cho phép (R-02-03-7); của tầng chỉ Ngừng sử dụng thì KHÔNG.
- **Confidence:** ✅ Cert

### 9.3 Mã / Tên rỗng / vượt độ dài / Thứ tự ngoài miền / thiếu Khu vực
- **Trigger:** chuỗi rỗng hoặc toàn khoảng trắng; Mã > 50 hoặc Tên > 200 ký tự (sau khi bỏ khoảng trắng); Thứ tự trống, ngoài 0–9999 hoặc không nguyên (gọi thẳng API bỏ qua giao diện); `ZoneId` không gửi.
- **Detection:** Validator-layer ở máy chủ + DB CHECK `CK_Floor_Code` / `CK_Floor_Name` / `CK_Floor_Order` làm lưới an toàn.
- **Handling:** Reject với message dưới đúng ô: «Mã không được để trống» / «Tên không được để trống» · «Mã tối đa 50 ký tự» / «Tên tối đa 200 ký tự» · «Thứ tự phải là số nguyên từ 0 đến 9999» · thiếu khu vực ⇒ lỗi bắt buộc dưới ô Khu vực (không âm thầm khu vực 0).
- **Confidence:** ✅ Cert (luật) · ⚠️ Verify (câu chữ LENGTH là `[AI đề xuất]`)

### 9.4 Đổi Mã khi phòng đang tham chiếu
- **Trigger:** sửa Mã của tầng đã có phòng.
- **Detection:** không phát hiện — `Room` lưu `FloorId`, không lưu Mã.
- **Handling:** cho phép, KHÔNG cảnh báo; liên kết không vỡ (BR-M02-008 — `Code` sửa được). Đổi Tên cũng không cảnh báo.
- **Confidence:** ✅ Cert

### 9.5 Khách sạn khác / đơn vị chưa gán khách sạn
- **Trigger:** gọi thẳng API với `Id` của tầng khách sạn khác; gửi `ZoneId` của khu vực khách sạn khác; đơn vị của vai trò chưa gán khách sạn nào.
- **Detection:** repository có phạm vi (H1, A-84 §3): hàm theo Id (`GetById` / `Find` / `Exists` / `GetByIds`) gặp bản ghi khách sạn khác ⇒ từ chối 403 — gồm cả `CountReferences(id)`, `CountReferencesBatch` và `GetNextOrder?zoneId` (đếm / tính chỉ chạy SAU khi bản ghi nạp được qua repository có phạm vi); khoá ngoại tới khu vực đi qua `RequireSameHotelAsync` (khác khách sạn ⇒ 403; không tồn tại ⇒ lỗi tham chiếu); hàm theo điều kiện chỉ LỌC (không thấy); thiếu ngữ cảnh khách sạn ⇒ fail-closed.
- **Handling:** từ chối ở máy chủ, không ghi, không trả dữ liệu (R-02-03-1, HOTEL_MISMATCH; test M15 số 4 của SRS: người dùng khách sạn A KHÔNG đọc / sửa được bản ghi khách sạn B). `HotelId` do giao diện gửi lên (nếu có) bị bỏ — luôn lấy từ vai trò.
- **Confidence:** ✅ Cert (luật) · ⚠️ Verify (hành vi H1 chạy thật — bước BE có test)

### 9.6 Thêm tầng dưới khu vực Ngừng sử dụng
- **Trigger:** thêm tầng với `ZoneId` là khu vực `Status = false` (chọn được nếu gọi thẳng API, hoặc khu vực bị ngừng trong lúc hộp đang mở).
- **Detection:** máy chủ đọc `Status` của khu vực trong chính giao dịch ghi (R-02-03-11); ô chọn Khu vực ở hộp Thêm đã CHỈ liệt kê khu vực đang Sử dụng (5.6).
- **Handling:** CHẶN «Khu vực [Mã] đã ngừng sử dụng» dưới ô Khu vực; không ghi (PARENT_INACTIVE).
- **Confidence:** ✅ Cert (luật) · ⚠️ Verify (khoá hàng — 9.19)

### 9.7 Bật lại tầng khi khu vực Ngừng sử dụng
- **Trigger:** công tắc tắt → bật ở hộp Sửa, hoặc `Đặt Sử dụng` hàng loạt, mà khu vực cha đang Ngừng sử dụng.
- **Detection:** `Status` false → true + khu vực cha `Status = false`.
- **Handling:** CHẶN «Hãy dùng lại khu vực [Mã] trước»; không ghi (R-02-03-11, PARENT_INACTIVE). Hàng loạt: chặn THEO DÒNG, dòng dưới khu vực đang Sử dụng vẫn được bật. Khu vực cha đang Sử dụng ⇒ bật được ngay, không điều kiện khác.
- **Confidence:** ✅ Cert

### 9.8 Khu vực không đổi được sau khi tạo
- **Trigger:** mở hộp Sửa; hoặc gọi thẳng API Sửa kèm `ZoneId` khác.
- **Detection:** ô Khu vực chỉ đọc ở hộp Sửa (dòng gợi ý «Không đổi được sau khi tạo»); lệnh Sửa KHÔNG có trường `ZoneId` ⇒ giá trị client gửi kèm (nếu có) bị bỏ qua, không thể đổi `Floor.ZoneId` qua API.
- **Handling:** tầng giữ nguyên khu vực suốt vòng đời (R-02-03-2, BR-M02-003/027). Lý do nghiệp vụ: `Room.sql` ghi «`FloorId` — tầng thuộc `ZoneId`» — đổi khu vực của tầng đang có phòng làm lệch khu vực của phòng. Mã lỗi `ZONE_IMMUTABLE` của F-02-03 («Gửi lệnh sửa có đổi ZoneId ⇒ từ chối») KHÔNG có đường kích hoạt vì lệnh không mang trường — phương án gần nhất = bỏ qua (DEVIATION D5).
- **Confidence:** ✅ Cert (luật R-02-03-2) · ⚠️ Verify (LỆCH prep-prompt: bản tóm tắt viết «KHÔNG nêu cấm ⇒ cho đổi» — sai so với R-02-03-2; áp theo tệp chức năng, DEVIATION D1 `[NEEDS CONFIRMATION: Q1]`)
- **Why/Alternative considered:** cho đổi khu vực khi sửa (đúng chữ prep-prompt) cần thêm `ZoneId` vào lệnh Sửa + kiểm cùng khách sạn + Tên duy nhất theo khu vực mới + xử lý phòng đang gắn tầng (tách khỏi khu vực của phòng); nguồn không đặt các luật đó.

### 9.9 Ngừng sử dụng khi còn phòng đang Sử dụng
- **Trigger:** sửa, công tắc Trạng thái đổi bật → tắt, bấm Lưu (hoặc `Đặt Ngừng sử dụng` hàng loạt); còn `Room` có `FloorId` = Id và `Status = true`.
- **Detection:** máy chủ đếm phòng đang Sử dụng; giao diện đọc số từ 5.10 để hiện `g-note` dưới công tắc.
- **Handling:** CHẶN, nêu số phòng đang Sử dụng (R-02-03-12, CHILD_ACTIVE); người dùng ngừng sử dụng lần lượt từng phòng rồi mới tới tầng. KHÔNG nút «Ngừng sử dụng các phòng của tầng» / chuyển màn Phòng trong lượt này (dev chốt 2026-11-22; làm ở phần 2 cùng #11 — `backlog`). Hàng loạt: chỉ dòng bị chặn thất bại, dòng khác vẫn xử lý.
- **Confidence:** ✅ Cert

### 9.10 Ngừng sử dụng khi chỉ còn phòng đã ngừng
- **Trigger:** công tắc bật → tắt, không còn phòng đang Sử dụng nhưng đếm DC-12 > 0 (còn phòng đã Ngừng sử dụng).
- **Detection:** giao diện gọi 5.10; tổng > 0 và số đang Sử dụng = 0.
- **Handling:** hiện cảnh báo M4 nêu số phòng; Xác nhận ⇒ ghi; Từ chối ⇒ không ghi, giữ hộp thoại sửa (R-02-03-13). Tổng = 0 ⇒ ghi thẳng, không cảnh báo.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (máy chủ KHÔNG ép cờ xác nhận — chỉ giao diện chặn; xem 5.8 bước 4)
- **Why/Alternative considered:** ép cờ xác nhận ở máy chủ cần thêm trường lệnh — nguồn không yêu cầu `[NEEDS CONFIRMATION: Q3 — mặc định KHÔNG]`.

### 9.11 Xoá khi còn tham chiếu
- **Trigger:** bấm Xoá trong hộp sửa, hoặc `Xoá hàng loạt`, còn `Room` (mọi trạng thái) trỏ tới tầng.
- **Detection:** đếm tham chiếu trước khi hiện xác nhận (giao diện, một dòng) và đếm lại ở máy chủ khi xoá (một dòng và từng dòng của lô).
- **Handling:** Reject với message «Không thể xoá vì đã có N bản ghi khác sử dụng»; giữ bản ghi; người dùng chỉ còn Ngừng sử dụng (theo 9.9 / 9.10) (R-02-03-14, BR-M02-010/011). Xoá hàng loạt: dòng bị chặn giữ nguyên + báo IN_USE ở bảng kết quả, các dòng khác vẫn xoá.
- **Confidence:** ✅ Cert

### 9.12 Sửa hoặc xoá bản ghi không còn
- **Trigger:** hai quản trị viên thao tác cùng bản ghi; bản ghi đã bị xoá; dòng đã chọn ở trang bị xoá trước khi bấm hàng loạt.
- **Detection:** nạp theo Id không thấy.
- **Handling:** Reject với message «Dữ liệu không tồn tại»; ở thao tác hàng loạt ghi NOT_FOUND vào kết quả dòng đó, các dòng khác vẫn xử lý. Tên khu vực gắn vào dòng lưới: khu vực không còn thì ô Khu vực để trống (khu vực không xoá được khi còn tầng — R-02-02-14 — nên chỉ gặp với dữ liệu lệch) `[AI-PROPOSED]`.
- **Confidence:** ✅ Cert

### 9.13 Thứ tự điền sẵn, xoá trắng và trần 9999
- **Trigger:** mở hộp THÊM; đổi khu vực trong hộp thêm khi chưa sửa tay Thứ tự; người dùng xoá trắng ô Thứ tự; khu vực đã có tầng Thứ tự 9999.
- **Detection:** giao diện gọi 5.4 khi mở hộp thêm (khu vực điền sẵn theo bộ lọc lưới nếu lưới đang lọc đúng MỘT khu vực) và mỗi lần đổi khu vực chừng nào người dùng CHƯA sửa tay Thứ tự.
- **Handling:** điền sẵn = lớn nhất của khu vực + 1 (1 khi chưa có tầng; 9999 khi lớn nhất đã 9999); người dùng sửa được; xoá trắng ⇒ Lưu bị khoá và KHÔNG điền lại; KHÔNG tự tăng khi lưu (R-02-03-9; UI-02-03-5 `[AI đề xuất]`). Chưa chọn khu vực ⇒ ô Thứ tự để trống. Chế độ sửa KHÔNG gọi 5.4.
- **Confidence:** ✅ Cert (luật R-02-03-9) · ⚠️ Verify (tính lại khi đổi khu vực là UI-02-03-5 `[AI đề xuất]`, dev duyệt cả bảng 2026-11-21; trần 9999 `[AI-PROPOSED]`)

### 9.14 Tầng Ngừng sử dụng ở module khác
- **Trigger:** ô chọn tầng khi TẠO MỚI phòng (F-02-05).
- **Detection:** bản ghi `Status = false`.
- **Handling:** bị ẩn khỏi ô chọn khi tạo mới; vẫn hiển thị đúng ở dữ liệu lịch sử đã gắn nó (R-02-03-15). Module này KHÔNG công bố `categoryData` (entity theo khách sạn — A-84 mục 4): module Phòng nạp ô chọn tầng qua API có phạm vi của chính nó.
- **Confidence:** ⚠️ Verify `[AI-PROPOSED]` — cách nạp ô chọn là việc của module dùng.

### 9.15 Không dữ liệu khởi tạo / khách sạn chưa có khu vực
- **Trigger:** khách sạn mới, chưa có tầng; khách sạn chưa có khu vực đang Sử dụng.
- **Detection:** danh sách rỗng, chưa lọc; ô chọn Khu vực của hộp Thêm không có mục nào.
- **Handling:** KHÔNG seed (R-02-03-19, A-58) — quản trị viên tự tạo; trạng thái rỗng «Chưa có tầng» + nút «Thêm tầng»; nếu khách sạn chưa có khu vực đang Sử dụng thì nút khoá kèm «Hãy tạo khu vực trước» (F-02-03 M1; điều kiện đọc từ 5.6 — nội dung FE).
- **Confidence:** ✅ Cert (R-02-03-19) · ⚠️ Verify (điều kiện khoá nút — nội dung FE)

### 9.16 Cỡ trang mặc định 50, tối đa 100
- **Trigger:** mở danh sách; người dùng đổi số dòng / trang.
- **Detection:** tham số PageSize ngoài 1…100.
- **Handling:** mặc định 50 dòng; vượt 100 ⇒ cắt về 100 (R-02-03-18). Khai ở `model.yaml → root.listStandard.pageSize: { default: 50, max: 100 }` (R83 LS8). Chọn dòng để thao tác hàng loạt chỉ trong trang hiện tại ⇒ tối đa 100 dòng một lô (`batchActions.maxBatchSize: 100`).
- **Confidence:** ✅ Cert

### 9.17 Ngừng sử dụng hàng loạt
- **Trigger:** chọn ≥ 1 dòng đang Sử dụng → `Đặt Ngừng sử dụng`.
- **Detection:** giao diện gọi 5.11; danh sách trả về không rỗng (có dòng còn phòng tham chiếu, kể cả dòng còn phòng đang Sử dụng).
- **Handling:** hiện MỘT hộp xác nhận chung M6 nêu tổng số phòng đang tham chiếu (tính cả dòng còn phòng đang Sử dụng) và số của từng dòng; dòng còn phòng đang Sử dụng nêu thêm «sẽ bị chặn (còn N phòng đang Sử dụng)» tại chính dòng đó (R-02-03-13) `[điều phối 2026-11-22]`; Xác nhận ⇒ áp cho MỌI dòng đã chọn; Từ chối ⇒ không ghi gì. Dòng còn phòng đang Sử dụng luôn bị chặn ở máy chủ (CHILD_ACTIVE) dù đã xác nhận — hiện ở bảng kết quả hàng loạt, các dòng khác vẫn xử lý. Danh sách rỗng ⇒ ghi thẳng.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (khung chưa có bước xác nhận cho bật / tắt hàng loạt — phương án gần nhất ở §10; cách M6 tính dòng bị chặn đã được điều phối chốt 2026-11-22)

### 9.18 Nhật ký của thao tác hàng loạt
- **Trigger:** `Xoá hàng loạt`, `Đặt Sử dụng`, `Đặt Ngừng sử dụng`.
- **Detection:** nguồn (kế thừa chuẩn Zone / RoomType): «mỗi dòng đổi ghi nhật ký như thao tác đơn» (A-67, R-02-03-17).
- **Handling:** bộ thực thi lô của khung ghi ĐÚNG MỘT dòng nhật ký tổng kết cho cả lô (số dòng, số thành công / lỗi), và cấm ghi nhật ký từng dòng trong bước xử lý dòng — nên nhật ký từng trường theo từng dòng KHÔNG làm được trong khung hiện tại; phương án gần nhất = một dòng tổng kết của lô (điều phối chốt 2026-11-22; DEVIATION D2).
- **Confidence:** ⚠️ Verify

### 9.19 Khu vực đổi trạng thái giữa lúc kiểm và lúc ghi
- **Trigger:** quản trị viên khác đặt khu vực Ngừng sử dụng NGAY SAU khi hộp Thêm / bật lại đã được kiểm, trước khi ghi xong; hoặc `Room` mới trỏ tới tầng ngay sau lần đếm, trước khi Xoá / Ngừng sử dụng.
- **Detection:** máy chủ đọc lại `Status` của khu vực / đếm lại phòng ngay trước khi ghi, TRONG CHÍNH giao dịch ghi ở mức `Serializable` (A-140 C3, lessons #26; decisions #15 bản 2026-12-01): Thêm, Sửa, Xoá đơn mở giao dịch `IsolationLevel.Serializable`; Xoá hàng loạt (Atomic) đếm trong `ValidateInTransaction` của bộ chạy lô.
- **Handling:** nếu lúc đọc lại đã vi phạm ⇒ chặn như 9.6 / 9.7 / 9.9 / 9.11. R-02-03-11 còn đòi «giữ khoá hàng khu vực tới khi ghi xong» — khung KHÔNG có đường khoá hàng cho entity theo khách sạn (A-85 chặn `UpdateWhereAsync` / `ExecuteUpdate`) ⇒ phương án trong khung = nạp khu vực CÓ PHẠM VI, kiểm `Status`, rồi ghi tầng trong CÙNG giao dịch `Serializable`: khoá đọc trên dòng khu vực giữ tới khi commit, nên lệnh Ngừng khu vực chen vào phải CHỜ rồi bị CHILD_ACTIVE chặn vì tầng mới (Zone #8 Sửa / Ngừng cũng `Serializable`); hai bên tranh chấp có thể bế tắc ⇒ một bên bị huỷ cả lượt, không ghi gì, làm lại. Không có khoá ngoại vật lý (A-60) `[GAP G2; DEVIATION D4 — sửa 2026-12-01 theo A-140 C3]`.
- **Confidence:** ⚠️ Verify

### 9.20 Sửa bản ghi người khác vừa đổi (ERR-STATE)
- **Trigger:** hai người cùng mở hộp Sửa cùng một tầng; người thứ nhất Lưu (hoặc Đặt Sử dụng / Ngừng sử dụng hàng loạt chạy) trước khi người thứ hai Lưu.
- **Detection:** lệnh Sửa mang `ExpectedUpdatedDate` = mốc `UpdatedDate` (chưa sửa ⇒ `CreatedDate`) lúc mở hộp; máy chủ so theo tick với mốc đang lưu, và `UpdatedDate` là concurrency token nên người khác ghi chen giữa lúc so và lúc lưu cũng bị bắt (A-140 C2).
- **Handling:** Reject ERR-STATE «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại» (trường `ExpectedUpdatedDate`), KHÔNG ghi, KHÔNG nhật ký; giao diện báo câu đó và nạp lại bản mới nhất vào hộp. «Lưu» giữ hộp mở dùng mốc của bản vừa lưu nên lần lưu thứ hai của CHÍNH người dùng không bị chặn. Thiếu mốc ⇒ 400 «Thiếu mốc thời gian…». Bị chọn làm nạn nhân deadlock (1205) ở giao dịch SERIALIZABLE của Thêm / Sửa / Xoá ⇒ «Dữ liệu vừa được người khác đổi cùng lúc — chưa ghi gì. Hãy tải lại rồi thử lại.», không ghi; hàng loạt: dòng mang mã CONCURRENT_WRITE (deadlock) / ERR-STATE (ghi chen).
- **Khe hàng loạt — ĐÃ ĐÓNG 2026-12-03 (A-145, dev chốt):** Đặt Sử dụng / Ngừng sử dụng HÀNG LOẠT vẫn chạy từng dòng (không atomic) nhưng MỖI dòng một giao dịch SERIALIZABLE (PerRow) ĐỌC LẠI Status khu vực cha / ĐẾM LẠI phòng đang Sử dụng ngay trước khi ghi ⇒ khu vực bị ngừng / phòng được bật chen vào giữa bước kiểm của bộ chạy lô và lúc ghi vẫn bị chặn PARENT_INACTIVE / CHILD_ACTIVE; mốc lô = `CatalogEditStamp.Next(…, ctx.Now)` (luôn tăng). Xoá: người khác sửa / bật-tắt bản ghi giữa lúc nạp và lúc xoá (concurrency token) ⇒ đọc lại: còn ⇒ ERR-STATE (không xoá, giao diện nạp lại), mất ⇒ «Dữ liệu không tồn tại».
- **Confidence:** ✅ Cert (A-140, dev «chốt hết theo đề xuất»; review N1 / N8)

## 10. Notes

- **Nguồn quy tắc:** `F-02-03-tang.md` R-02-03-1…19 (dẫn BR-M02-xxx ở cột nguồn từng dòng §6 / §9). Lối «Ngừng sử dụng các phòng của tầng» (R-02-03-12) KHÔNG làm lượt này (dev chốt 2026-11-22).
- **Bảng mã DEVIATION (D) / GAP (G) dùng trong PRD + YAML** (chi tiết + trạng thái: `_session/decisions.md`; báo cáo bàn giao của agent spec):
  D1 khu vực đổi được khi sửa? (prep-prompt «cho đổi» ≠ R-02-03-2) · D2 nhật ký lô MỘT dòng tổng kết ≠ từng dòng (A-67) · D3 ô lọc Khu vực chọn MỘT ≠ «chọn nhiều» · D4 «giữ khoá hàng khu vực» (R-02-03-11) không làm trọn · D5 ZONE_IMMUTABLE không có đường kích hoạt (lệnh Sửa không mang ZoneId) · D6 prompt `09-Floor.md` «Export · Import» + «categoryData» ≠ dev chốt + H1 · D7 «đối chiếu HotelId của lệnh» (R-02-03-1) ≠ A-83 (HotelId từ vai trò) · D8 menu ⋮ của dòng (Ngừng sử dụng các phòng / Lịch sử / Xoá) → Xoá ở footer hộp Sửa · D9 cột Trạng thái icon ≠ «pill có viền».
  G1 lọc chọn nhiều cho khoá ngoại tới danh mục theo khách sạn · G2 khoá hàng cha vs A-85 · G3 giá trị điền sẵn ĐỘNG (Thứ tự theo khu vực, Khu vực theo bộ lọc) · G4 preset Activate / Deactivate đòi enum · G5 bước xác nhận cho bật / tắt hàng loạt · G6 duy nhất theo cột cha (Tên theo khu vực) · G7 R26 «id + tên phẳng» · G8 mã lỗi chuỗi · G9 ghi chú có điều kiện dưới công tắc.
- **DEV CHỐT 2026-11-22 (khác tệp chức năng / prompt module):** (1) màn RIÊNG route `floor` thay tab 4 (UI-02-03-7); (2) KHÔNG Xuất / Nhập Excel (khớp UI-02-03-4 / điểm chung C3 «không có» nhưng trái prompt `09-Floor.md` «Quyền cần seed … Export · Import» và luật A-81 «SRS không đòi ≠ cấm» — dev nói rõ nên được tắt) ⇒ `listStandard.exclude: [export, import]`; CÒN ô chọn dòng + hàng loạt; (3) không nút «Ngừng sử dụng các phòng của tầng»; (4) ô chọn Khu vực chỉ khu vực cùng khách sạn, `Status = true` khi thêm; (5) OQ-M02-028 theo mặc định (Mã theo khách sạn, Tên theo khu vực); (6) M2 5 ô, 2 nhóm ⇒ không nợ UI/UX.
- **Tên module = tên entity = `Floor`:** không cần `rootEntity`; controller `FloorController` (route `api/main/Floor`, tên quyền `Floor/…`); dịch vụ / DTO / lệnh theo entity (`IFloorService`, `FloorDTO`, `CreateFloorCommand`…). Entity `Floor` ĐÃ có trong mã (chuỗi Zone #8 tạo); tên controller `FloorController` kiểm duy nhất ở R74 (xem logs/spec-lint).
- **THEO KHÁCH SẠN (H1):** entity `Floor` có cột `HotelId` ⇒ cài `IHotelScoped`, repository kế thừa `HotelScopedRepository<,>` (conventions §3, A-84): KHÔNG `[CategorySql]` / `ICategoryCacheService`; KHÔNG `UpdateWhereAsync` / `ExecuteUpdate` (A-85: nạp bản ghi có phạm vi rồi cập nhật theo dõi + `SaveChangesAsync`); dịch vụ KHÔNG tiêm `IPmsDbContext` / gọi `Database()`; khoá ngoại `ZoneId` qua `RequireSameHotelAsync`; đếm `Room` qua `IRoomRepository` có phạm vi. `HotelId` suy từ vai trò (A-83), KHÔNG do giao diện gửi — khác «máy chủ đối chiếu `HotelId` của lệnh với bản ghi» của R-02-03-1 (DEVIATION D7, như Zone D6).
- **Duy nhất:** `model.yaml` khai ba chỉ mục `UX_Floor_HotelId_Code` / `UX_Floor_HotelId_ZoneId_Name` / `IX_Floor_ZoneId` ở `indexes` (tên khớp DDL — R79); `module.yaml → validation.uniqueFields` chỉ có `Code` (kiểm trùng đi qua `DuplicateValidator` trên repository có phạm vi, báo dưới ô Mã). Trùng TÊN theo (khách sạn, khu vực) KHÔNG đưa vào `uniqueFields` (nó kiểm Tên trên cả khách sạn — sai) và KHÔNG dùng `compositeUnique` (sinh thêm chỉ mục (ZoneId, Name) lệch DDL) ⇒ dịch vụ tự pre-check theo điều kiện `ZoneId == … && Name == …` loại trừ chính nó, báo dưới ô Tên (GAP G6).
- **Khu vực ở dòng lưới:** `ZoneId` là khoá ngoại LOGIC tới `Zone` (`fk: Zone`); lưới và hộp Sửa cần TÊN khu vực ⇒ DTO có thuộc tính chuỗi PHẲNG `ZoneName` do dịch vụ gắn theo lô (một truy vấn `IZoneRepository.GetByIdsAsync` mỗi trang), theo tiền lệ `ParentName` (spec-lint R47.A); KHÔNG `MinZoneDTO` / `ZoneObject` (spec Zone không có Min DTO và không sửa Zone) — `lookupHydration` khai `id-only` (GAP G7).
- **Ô lọc / ô chọn Khu vực:** nạp qua `SearchZones` (lọc — mọi khu vực) và `SearchActiveZones` (hộp Thêm — chỉ Sử dụng), đặt trong `FloorController`, KHÔNG sửa `ZoneController` (điều phối chốt 2026-11-22). Điều khiển `select-api` của khung (gõ tìm, CHỌN MỘT) là phương án gần nhất — khung không có lọc chọn nhiều cho khoá ngoại tới danh mục theo khách sạn (GAP G1; F-02-03 / prep-prompt viết «lọc chọn nhiều»).
- **Mã lỗi** (REQUIRED, LENGTH, ORDER_INVALID, DUPLICATE, HOTEL_MISMATCH, ZONE_IMMUTABLE, PARENT_INACTIVE, NOT_FOUND, CHILD_ACTIVE, IN_USE): tên gợi ý của F-02-03; khung KHÔNG có sổ mã lỗi chuỗi cho module — `APIResponse.ErrorCode` là enum đóng của lõi, FE phân biệt lỗi nghiệp vụ bằng `Status` + `Message` (+ khoá trường `field` cho lỗi dưới đúng ô). Hợp đồng ghi đúng CÂU báo; tên mã giữ làm nhãn truy vết, riêng mã lô `BatchActionFailure.Code` (IN_USE, CHILD_ACTIVE, PARENT_INACTIVE, NOT_FOUND) dùng chuỗi UPPER_SNAKE (GAP G8).
- **Danh sách (list):** đầu trang: `Thêm mới` (chính), `Lịch sử` (nút lõi), trợ giúp — KHÔNG `Xuất Excel` / `Nhập Excel`; ô chọn dòng ĐẦU TIÊN (trước STT); chọn xong hiện menu `Hành động (N)` + `✕ Bỏ chọn` (Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt, mục phá huỷ CUỐI — KHÔNG «Xuất đã chọn»); hàng chip trạng thái; lưới ≤ 8 cột; tìm ở TIÊU ĐỀ CỘT, không ô tìm nhanh (UI-02-03-3); rỗng chưa có dữ liệu: «Chưa có tầng» + nút «Thêm tầng» (khoá kèm «Hãy tạo khu vực trước» khi chưa có khu vực đang Sử dụng); rỗng do lọc: câu riêng + «Xóa bộ lọc»; lỗi tải: «Thử lại» (F-02-03 mục Giao diện M1). Xoá MỘT bản ghi = nút `Xoá` ở footer hộp Sửa (batch_gate) — khác F-02-03 M1 «menu ⋮: Ngừng sử dụng các phòng của tầng, Lịch sử, Xoá» (DEVIATION D8).
- **`listStandard`:** `exclude: [export, import]` + `reason` «dev chốt 2026-11-22» (tập con hợp lệ; spec-lint R83 LS3w sẽ báo WARN vì tắt Xuất — chấp nhận, có «dev duyệt» + dòng ở `_session/decisions.md`); `pageSize: { default: 50, max: 100 }` (R83 LS8; R-02-03-18).
- **Thao tác hàng loạt:** `BatchDelete` theo `ICrudServiceSplit` của lõi (quyền Delete, bắt `ConfirmIrreversible`, kiểm tham chiếu từng dòng bằng `Validate` gom); `BatchActivate` / `BatchDeactivate` (quyền Edit) khai ở `model.yaml → root.batchActions.actions` kiểu tuỳ chỉnh (tầng 3; đột biến `Status` kiểu bool — bộ đặt sẵn `Activate / Deactivate` đòi cờ trạng thái enum 2 giá trị) (GAP G4); `BatchActivate` thêm `preflight` kiểm khu vực cha đang Sử dụng, `BatchDeactivate` thêm `preflight` kiểm không còn phòng đang Sử dụng — cả hai cài bằng `Validate` gom VÀ đọc lại / đếm lại trong giao dịch SERIALIZABLE của từng dòng (PerRow, A-145). Không có bước xác nhận trong bộ đặt sẵn ⇒ M6 là hộp `confirm` bespoke (extraScreens, STUB, `trigger: bulk`) gọi `CountReferencesBatch` rồi `BatchDeactivate` (GAP G5).
- **Hàm đọc thêm vào `IRoomRepository`:** `CountByFloorAsync(floorIds)` — tổng + đang Sử dụng theo `FloorId`, MỘT `GROUP BY`, trong khách sạn của request; kiểu giá trị trả về do BE chọn (có thể dùng lại kiểu đếm sẵn có) `[AI-PROPOSED]`. Chỉ THÊM (khuôn `CountByZoneAsync` / `CountByRoomTypeAsync`).
- **Hàm đếm tham chiếu DC-12:** biết đúng MỘT tham chiếu `Room.FloorId` (F-02-03 «Tác động bảng»: theo DDL hiện tại chỉ `Room` mang `FloorId`); danh sách tham chiếu logic chưa chốt nơi giữ — QP-5 ở `MODULES.md` ⇒ tạm theo từng quy tắc `R-02-03-x` của chức năng `[NEEDS CONFIRMATION: QP-5]`.
- **Nhật ký:** một dòng `adm.Log` cho mỗi trường đổi, dạng «trường: cũ → mới» (A-67), `DepartmentId` = khách sạn; thêm, sửa, xoá đều ghi cùng giao dịch (R-02-03-17); thao tác hàng loạt: xem 9.18.
- **Phát sự kiện:** KHÔNG (F-02-03: «Không phát sự kiện»).
- **Quyền SSO & script SQL:** seed quyền (`Floor/Index · Edit · Delete` — Detail bỏ, A-145) là việc chạy tay của dev (script khuôn `sso-register-functions.sql`, `@AppCode = hms`); không chạy trên CSDL thật khi chưa duyệt (`09-Floor.md`). KHÔNG script dữ liệu khởi tạo (R-02-03-19). KHÔNG `Export/Floor/export.json` (không Xuất Excel).
- **Collation:** đề xuất `Vietnamese_100_CI_AS` (A-60 ◐) — CSDL thật phải không phân biệt hoa thường ⇒ `[NEEDS CONFIRMATION: dev xác nhận collation — A-60]`.

## 11. CategoryData

- **Enums:** _(không có)_ — `Status` là bit thật; `Floor` KHÔNG có cột `Type` (R-02-03-10).
- **sqlCache:** _(không có)_ — `Floor` có `HotelId` ⇒ entity theo khách sạn KHÔNG được `[CategorySql]` / `ICategoryCacheService` (cache lõi theo tên kiểu, dùng chung mọi khách sạn — conventions §3 mục 4, A-84); khác prompt `09-Floor.md` («ô chọn nạp qua `categoryData`») — DEVIATION D6. Ô chọn Khu vực nạp qua `SearchZones` / `SearchActiveZones`; module Phòng nạp ô chọn tầng qua API có phạm vi của nó.

## 12. Screen inventory

**5 màn** (đã `[dev duyệt 2026-11-21]`; chi tiết ở mục Giao diện của F-02-03; M6 thêm theo quyết định dev 2026-11-22, BỎ M5 Nhập Excel): 2 màn top-level + 3 hộp xác nhận bespoke (extraScreens, STUB) + hộp xoá hàng loạt / kết quả là hộp của LÕI (không khai thành màn). Feature dựng ở `features/main/floor` — MÀN RIÊNG route FE `floor` (route BE `api/main/Floor`).

| Màn hình | Loại | Chức năng | API dùng | Quan hệ |
|---|---|---|---|---|
| `FloorList` (M1) | `list` | Danh sách phân trang 50 dòng (tối đa 100); ô chọn dòng đầu tiên (chỉ trang hiện tại); tìm ở tiêu đề cột (Khu vực — chọn một, Mã, Tên, Trạng thái); hàng chip trạng thái (Tất cả · Sử dụng · Ngừng sử dụng, kèm số đếm); sắp theo Thứ tự rồi Mã tăng dần; nút trang: `Thêm mới`, `Lịch sử` (KHÔNG Xuất / Nhập Excel); nút dòng: `Sửa` (bấm đúp dòng cũng mở); menu `Hành động (N)` + `✕ Bỏ chọn`: Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (mục phá huỷ CUỐI); rỗng: «Chưa có tầng» + «Thêm tầng» | SearchPaged, Count, SearchZones, BatchDelete, BatchActivate, BatchDeactivate | — |
| `FloorForm` (M2) | `form-dialog` · dual · `md` | Thêm / sửa, hai nhóm. «Thông tin chính»: Khu vực* (ô chọn tìm qua API, CHỈ khu vực đang Sử dụng; điền sẵn theo bộ lọc khu vực của lưới nếu lọc đúng MỘT khu vực; CHỈ ĐỌC khi sửa, gợi ý «Không đổi được sau khi tạo») · Mã* (chữ, ≤ 50) · Tên* (chữ, ≤ 200). «Thiết lập»: Thứ tự* (số 0–9999; điền sẵn qua GetNextOrder; xoá trắng thì Lưu khoá) · Trạng thái (công tắc, bật sẵn). Khi sửa mà tắt công tắc bị chặn ⇒ câu chặn nêu số phòng đang Sử dụng hiện NGAY DƯỚI công tắc (lỗi gắn ô Trạng thái, lõi tự hiện; KHÔNG nút chuyển màn). Nút: `Lưu` (chính), `Đóng`, `Xoá` (chỉ khi sửa) | GetById, GetNextOrder, SearchActiveZones, Create, Edit, Delete | — |
| `FloorDeleteConfirm` (M3) | `confirm` · `sm` | Xác nhận xoá «Xoá tầng [Tên] của [Khu vực]?» — CHỈ hiện khi đếm tham chiếu = 0 (câu «Tầng chưa có phòng nào; xoá xong mã và tên dùng lại được»); còn tham chiếu thì hiện lỗi «Không thể xoá vì đã có N bản ghi khác sử dụng» thay cho hộp này; nút `Xoá` (nguy hiểm, không nhận focus mặc định) / `Huỷ` | CountReferences, Delete | mở từ nút `Xoá` của M2 |
| `FloorDeactivateConfirm` (M4) | `confirm` · `md` | Cảnh báo ngừng sử dụng khi còn tham chiếu: «Ngừng sử dụng tầng [Tên]?» nêu số phòng (Phòng n); nút `Ngừng sử dụng` / `Huỷ` (Xác nhận / Từ chối); Từ chối giữ hộp sửa | CountReferences, Edit | mở khi `Lưu` ở M2 với Trạng thái bật → tắt (khi không còn phòng đang Sử dụng) |
| `FloorDeactivateBulkConfirm` (M6) | `confirm` · `md` | Xác nhận đặt Ngừng sử dụng hàng loạt: MỘT hộp chung nêu tổng số phòng đang tham chiếu + số của từng dòng; dòng còn phòng đang Sử dụng vẫn tính vào tổng và nêu «sẽ bị chặn (còn N phòng đang Sử dụng)» ở chính dòng đó (máy chủ chặn CHILD_ACTIVE ở bảng kết quả) `[điều phối 2026-11-22]`; nút `Xác nhận` / `Từ chối`; Từ chối không ghi gì; chỉ hiện khi danh sách đếm không rỗng | CountReferencesBatch, BatchDeactivate | mở từ menu hàng loạt của M1 |
| (hộp xoá hàng loạt + kết quả) | hộp của LÕI (`bulkDelete()` / `BulkResultDialog`) | Hộp xác nhận có ô «Tôi hiểu…» + bảng kết quả từng dòng — không tự thiết kế | BatchDelete | mở từ menu hàng loạt của M1 |

**Bố cục form (bằng lời):** hai khối `kind: form` có tiêu đề (5 ô ≥ 5 ⇒ luật chia nhóm C30 buộc ≥ 2 nhóm): «Thông tin chính» (Khu vực, Mã, Tên) và «Thiết lập» (Thứ tự, Trạng thái); mỗi ô một hàng (dialog-md = một cột); M2 đơn giản (5 ô, không ô phụ thuộc phức tạp) ⇒ KHÔNG có nợ UI/UX. Phần FE dựng tay (không có khoá trong `screens.yaml`): điền sẵn Khu vực theo bộ lọc lưới, điền / tính lại Thứ tự bằng GetNextOrder (GAP G3), câu chặn «còn N phòng đang Sử dụng» dưới công tắc khi bị chặn (lỗi gắn ô Trạng thái; GAP G9); ghi chú dưới ô Khu vực / Thứ tự bằng `ct-field [note]` của lõi. `Lịch sử` ở M1 là nút lõi (popup nhật ký) — không khai.

**Cột lưới M1:** ô chọn dòng · STT · Khu vực (tên; ô lọc chọn một qua API) · Thứ tự · Mã (đậm, tìm) · Tên (tìm) · Trạng thái (tìm; chip) · Ngày tạo · Ngày sửa (đúng thứ tự prep-prompt; 8 cột hiện). Trạng thái dùng cột bool chuẩn của khung (`cell: status`, preset `active`: biểu tượng ✓ / ✗) — dev chốt «cột icon» (prep-prompt), như Zone #8 / RoomType #10; F-02-03 M1 viết «pill có viền» ⇒ DEVIATION D9.

**Hàng chip trạng thái:** một cột chính = Trạng thái (bit sử dụng / không sử dụng) ⇒ chip CHỌN ĐƠN, kèm số đếm (5.2). Không có cột trạng thái nào khác (Khu vực là phân loại, không phải trạng thái).

**Danh sách (R83):** Xuất / Nhập Excel TẮT CÓ CHỦ Ý (dev chốt 2026-11-22) ⇒ `exclude: [export, import]` + `reason`; CÓ ô chọn dòng + hàng loạt; cỡ trang 50 / 100 ở `pageSize` (9.16).

## 📋 Dev verify checklist

- [x] Mục đích section đúng business intent? (dev đã chốt prep-prompt 2026-11-22)
- [x] Vocabulary shorthand đúng? (audit standard · permission standard KHÔNG Export · volume small · scope hotel)
- [ ] **Khu vực có đổi được khi sửa?** (9.8, DEVIATION D1) — prep-prompt viết «KHÔNG nêu cấm ⇒ cho đổi», nhưng R-02-03-2 (BR-M02-003/027) VÀ giao diện đã duyệt («chỉ đọc khi sửa») nói KHÔNG đổi — PRD áp tệp chức năng (mặc định an toàn: phòng gắn tầng + khu vực)
- [ ] **Nhật ký lô** (9.18): chấp nhận MỘT dòng tổng kết cho cả lô thay vì từng dòng (DEVIATION D2)?
- [ ] **CountReferences / CountReferencesBatch / GetNextOrder / SearchZones / SearchActiveZones** (5.4–5.6, 5.10, 5.11): quyền `Index`? Máy chủ có ép xác nhận khi ngừng sử dụng còn tham chiếu (9.10, 9.17) — mặc định KHÔNG?
- [ ] **Khoá hàng khu vực** (9.19, GAP G2): chấp nhận khoảng hở nhỏ khi không có khoá hàng?
- [ ] **Ô lọc Khu vực chọn MỘT** thay «chọn nhiều» (GAP G1)?
- [ ] Edge cases ⚠️ Verify: 9.3, 9.5, 9.6, 9.8, 9.10, 9.13, 9.14, 9.15, 9.17, 9.18, 9.19
- [ ] CategoryData: không enum, không sqlCache (H1)?

Đã `status: reviewed` (dev chốt 2026-11-22) → chạy `/analyst Module:Floor`.
