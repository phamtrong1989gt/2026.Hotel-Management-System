---
module: RoomType
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-22
generator: /spec-prep
status: reviewed
---

# PRD — RoomType (Loại phòng)

> Đầu vào: `prep-prompt.md` (dev chốt `/sql-interview` 2026-11-22, KHÔNG sửa) · chức năng `_architecture/features/F-02-04-loai-phong.md` (giao diện `[dev duyệt 2026-11-21]`, M1–M4; R-02-04-1…20) · DDL `_architecture/sql-table/RoomType.sql` (+ 7 bảng chỉ đọc) · `_architecture/_session/conventions.md` §3 (H1, A-83, A-84) · `_plan/prompts/10-RoomType.md` · `MODULES.md` §9.10.
> `status: reviewed` vì dev đã nói «chốt hết» cho mọi điểm của prep-prompt; mọi điều AI suy thêm gắn `[AI-PROPOSED]`, điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION: …]`.
> Mẫu cùng loại để đối chiếu cấu trúc: `BookingStatus` (#3: bộ list chuẩn ĐẦY ĐỦ — Xuất / Nhập Excel + ô chọn dòng + hàng loạt + hai hàm đếm tham chiếu). KHÁC mẫu: bảng THEO KHÁCH SẠN (có `HotelId` ⇒ H1: `IHotelScoped` + `HotelScopedRepository`), form 5 ô chia 2 nhóm, hai ô số có miền, `Order` điền sẵn bằng hàm máy chủ, TÁM bảng tham chiếu (7 bảng chỉ đọc, 8 cột), ngừng sử dụng bị CHẶN khi còn phòng đang Sử dụng.
> **Khác tệp chức năng / prompt module (dev chốt 2026-11-22 — nêu ở «KHÁC VỚI BẢN DEV ĐÃ OK» khi gọi chuỗi):** (1) màn RIÊNG route `room-type`, KHÔNG phải tab 5 của hộp khách sạn (UI-02-04-6 phương án khác); (2) CÓ Xuất Excel · Nhập Excel · ô chọn dòng · hàng loạt (trái UI-02-04-3 / điểm chung C3 và dòng «KHÔNG Export / Import» của prompt module — luật A-81, `MODULES.md` §9.10 «CRUD + Export/Import»); (3) DDL thật có **11 cột** (prompt module ghi 10) — theo DDL; (4) prompt module ghi «ô chọn nạp qua `categoryData` (cache của lõi)» — KHÔNG làm được với bảng theo khách sạn (conventions §3 mục 4, A-84): không `[CategorySql]` / `ICategoryCacheService`.

## 0. Executive Summary

- **Mục đích module:** danh mục các hạng phòng của MỘT khách sạn (Standard, Deluxe…): đơn vị cấu hình giá ở MOD-04 và là thứ khách chọn khi đặt phòng theo hạng ở MOD-06; độc lập với khu vực và tầng (F-02-04 «Mục tiêu»).
- **Stakeholders:** Quản trị viên (sửa danh mục của khách sạn đang mở) · chức năng Phòng (F-02-05, `Room.RoomTypeId`) · MOD-04 bảng giá · MOD-06 đặt phòng-lưu trú · MOD-11 đóng ngày (đều CHỈ được đếm tham chiếu ở đây).
- **Giá trị:** mỗi khách sạn có danh mục loại phòng riêng, không lẫn sang khách sạn khác; thứ tự hiển thị (`Order`) và sức chứa mặc định (`GuestNumber`) cấu hình được.
- **Độ phức tạp:** Simple về dữ liệu (1 entity, 5 cột nghiệp vụ + `HotelId` + 4 cột kiểm toán, không bảng con) — nhưng Medium về luật: (a) bảng theo khách sạn (H1: máy chủ suy `HotelId` từ vai trò, từ chối khách sạn khác); (b) hai chỉ mục duy nhất THEO `(HotelId, …)`; (c) ngừng sử dụng bị chặn khi còn phòng đang Sử dụng + cảnh báo theo số tham chiếu; (d) đếm tham chiếu trên 8 cột của 7 bảng; (e) bộ list chuẩn đầy đủ (Xuất / Nhập Excel, hàng loạt).
- **Rủi ro chính:** (1) danh sách tham chiếu logic DC-12 chưa chốt nơi giữ — QP-5 `[NEEDS CONFIRMATION: QP-5]` (tạm theo R-02-04-20); (2) bảy bảng chi-doc CHƯA có model / repository trong mã (`Room` do chuỗi Zone #8 tạo trước — dùng nguyên, không sinh lại); (3) Nhập Excel đi qua lớp H1 chỉ được kiểm bằng đọc mã, chưa chạy thật (xem 9.17); (4) nhật ký thao tác hàng loạt: nguồn đòi từng dòng, khung ghi MỘT dòng tổng kết (xem 9.19).
- **Ngoài phạm vi:** tab «Loại phòng» nhúng trong hộp khách sạn (làm ở «phần 2» của Hotel #7); ô chọn loại phòng cho Phòng / Đặt phòng / Bảng giá (làm ở module đó, nạp qua API có phạm vi); sao chép danh mục từ khách sạn khác (F-02-15); kênh bán (R-02-04-10: ánh xạ ở bảng riêng của module kết nối kênh bán).

## 1. Mục đích

Quản lý các hạng phòng của khách sạn đang mở: thêm / sửa / xoá, nhập từ Excel, xuất ra Excel, thao tác nhiều dòng một lần. Các bảng `Room`, `ReservationRoom`, `RoomMoveHistory`, `TicketPriceForDay`, `TicketPriceForHour`, `TicketPriceEALCheckIn`, `NightAuditAvailability` tham chiếu loại phòng theo `Id`. Danh mục THEO KHÁCH SẠN: mọi thao tác chỉ xử lý khách sạn đang mở; `HotelId` do máy chủ suy từ vai trò, bất biến sau khi tạo (R-02-04-1, A-10, A-83).

## 2. Schema attributes (vocabulary)

```yaml
audit: standard            # CreatedDate, CreatedUser, UpdatedDate, UpdatedUser (R-02-04-15, A-59)
naturalKey: (không dùng shorthand Code)   # F-02-04 KHÔNG đặt luật tập ký tự cho Mã (R-02-04-2) → xem §10
permission: standard+export  # Index / Edit / Delete + Export; Import & hàng loạt theo quyền hành động đơn (prep-prompt)
volume: small              # vài chục bản ghi MỖI khách sạn — NHƯNG KHÔNG sqlCache vì bảng THEO KHÁCH SẠN (conventions §3 mục 4, A-84) → §11
crud: standard             # + Count (hàng chip) + GetNextOrder + CountReferences / CountReferencesBatch + BatchDelete / BatchActivate / BatchDeactivate + Export + ImportTemplate / Import
```

**Auto-extras** (từ `vocabulary.crud.autoExtras`): `GetByCode` KHÔNG sinh — nơi khác tham chiếu theo Id (cùng #3) `[AI-PROPOSED]`; `Edit{Entity}StatusCommand` KHÔNG sinh — `Status` là bit đi cùng form sửa (A-60); `Reorder` KHÔNG sinh dù có cột `Order`: nguồn không có thao tác kéo-thả sắp xếp, người dùng sửa số ở ô Thứ tự (R-02-04-8, R-02-04-9) `[AI-PROPOSED]`; bật / tắt hàng loạt = `BatchActivate` / `BatchDeactivate` (5.11, 5.12).

## 3. SQL DDL

**Bảng sở hữu:** `RoomType` · Nguồn DDL: `{app_contracts}/_architecture/sql-table/RoomType.sql` (bản chép dưới đây chỉ để đọc — nguồn sự thật là tệp bảng, rules.md A3).

```sql
CREATE TABLE dbo.RoomType (
    Id                            int             IDENTITY(1,1) NOT NULL,
    HotelId                       int             NOT NULL, -- khách sạn (A-10); bất biến sau khi tạo (BR-M02-002)
    Code                          nvarchar(50)    NOT NULL,
    Name                          nvarchar(200)   NOT NULL,
    GuestNumber                   int             NOT NULL CONSTRAINT DF_RoomType_GuestNumber DEFAULT (2), -- sức chứa mặc định 1..20 (BR-M02-030)
    [Order]                       int             NOT NULL, -- 0..9999
    Status                        bit             NOT NULL CONSTRAINT DF_RoomType_Status DEFAULT (1),
    CreatedDate                   datetime2       NOT NULL,
    CreatedUser                   int             NOT NULL, -- 0 = Hệ thống (A-59)
    UpdatedDate                   datetime2       NULL,
    UpdatedUser                   int             NULL,
    CONSTRAINT PK_RoomType PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_RoomType_Code CHECK (LEN(Code) > 0 AND Code = LTRIM(RTRIM(Code))),
    CONSTRAINT CK_RoomType_Name CHECK (LEN(Name) > 0 AND Name = LTRIM(RTRIM(Name))),
    CONSTRAINT CK_RoomType_GuestNumber CHECK (GuestNumber BETWEEN 1 AND 20),
    CONSTRAINT CK_RoomType_Order CHECK ([Order] BETWEEN 0 AND 9999)
);
CREATE UNIQUE NONCLUSTERED INDEX UX_RoomType_HotelId_Code ON dbo.RoomType (HotelId, Code);
CREATE UNIQUE NONCLUSTERED INDEX UX_RoomType_HotelId_Name ON dbo.RoomType (HotelId, Name);
```

> Chỉ mục duy nhất là chỉ mục THƯỜNG, THEO `(HotelId, …)`, không lọc theo `Status`; so hoa thường theo collation CSDL (A-60) — nên "std" trùng "STD" trong CÙNG khách sạn, bản ghi Ngừng sử dụng vẫn giữ chỗ, còn hai khách sạn khác nhau dùng cùng Mã / Tên được (R-02-04-4). Không có `Description`, không mã loại phòng của kênh bán (R-02-04-10, D54).

### Bảng dùng chung (tự tạo nếu thiếu)

| Entity | Vai trò | Nguồn DDL | Tạo | Dùng để |
|---|---|---|---|---|
| `Room` | `(lookup, external)` — chỉ đọc; chức năng Phòng F-02-05 (module #11) sở hữu | `{app_contracts}/_architecture/sql-table/Room.sql` | model + repository (B2) — **do chuỗi Zone #8 tạo TRƯỚC**: dùng NGUYÊN nếu đã có, KHÔNG sinh lại, KHÔNG ghi đè (entity-reuse-check 2026-11-22: CHƯA CÓ) | đếm `Room.RoomTypeId` (R-02-04-20) + đếm phòng ĐANG Sử dụng (`Status = 1`) để chặn Ngừng sử dụng (R-02-04-11). Có `HotelId` ⇒ `IHotelScoped`. Có `IX_Room_RoomTypeId`. |
| `ReservationRoom` | `(lookup, external)` — MOD-06 sở hữu | `…/sql-table/ReservationRoom.sql` | model + repository (B2; CHƯA có) | đếm `RoomTypeId` — phòng-đơn kể cả lịch sử (R-02-04-13). Có `HotelId`. Có `IX_ReservationRoom_RoomTypeId`. |
| `RoomMoveHistory` | `(lookup, external)` — MOD-06 sở hữu | `…/sql-table/RoomMoveHistory.sql` | model + repository (B2; CHƯA có) | đếm `FromRoomTypeId` VÀ `ToRoomTypeId` (hai cột `int NULL` — hàng NULL không tính). Có `HotelId`. Có `IX_RoomMoveHistory_FromRoomTypeId`, `IX_RoomMoveHistory_ToRoomTypeId`. |
| `TicketPriceForDay` | `(lookup, external)` — MOD-04 sở hữu | `…/sql-table/TicketPriceForDay.sql` | model + repository (B2; CHƯA có) | đếm `RoomTypeId` — dòng bảng giá theo ngày. Có `HotelId`. Có `IX_TicketPriceForDay_RoomTypeId`. |
| `TicketPriceForHour` | `(lookup, external)` — MOD-04 sở hữu | `…/sql-table/TicketPriceForHour.sql` | model + repository (B2; CHƯA có) | đếm `RoomTypeId` — dòng bảng giá theo giờ. Có `HotelId`. Có `IX_TicketPriceForHour_RoomTypeId`. |
| `TicketPriceEALCheckIn` | `(lookup, external)` — MOD-04 sở hữu | `…/sql-table/TicketPriceEALCheckIn.sql` | model + repository (B2; CHƯA có) | đếm `RoomTypeId` — dòng phụ phí đến sớm / về muộn. Có `HotelId`. Có `IX_TicketPriceEALCheckIn_RoomTypeId`. |
| `NightAuditAvailability` | `(lookup, external)` — MOD-11 sở hữu | `…/sql-table/NightAuditAvailability.sql` | model + repository (B2; CHƯA có) | đếm `RoomTypeId` — dòng số phòng trống đã chốt khi đóng ngày. **KHÔNG có `HotelId`, KHÔNG có `Id`** (khoá chính ghép `(NightAuditLogId, RoomTypeId)`, DDL `◐ [CẦN XÁC NHẬN]`) ⇒ KHÔNG `IHotelScoped`; đếm theo `RoomTypeId` an toàn vì `RoomType.Id` duy nhất toàn hệ thống `[AI-PROPOSED]`. Có `IX_NightAuditAvailability_RoomTypeId`. |
| `ApplicationUser` | `(lookup, external)` Core | — | không (lõi) | cột kiểm toán `CreatedUser` / `UpdatedUser` — gắn tên qua dịch vụ ánh xạ người dùng của lõi. |

Mỗi bảng chi-doc: CHỈ model + repository (rules.md B1–B2), KHÔNG controller / dịch vụ / DTO, KHÔNG dán DDL vào PRD, KHÔNG sửa DDL. Entity có cột `HotelId` (6 bảng đầu) PHẢI cài `IHotelScoped` + repository kế thừa `HotelScopedRepository<,>` (gate `HotelScopeArchitectureTests`; conventions §3 mục 1; README PMS mục H1).

## 4. Entity tree

```
RoomType (root, IAggregateRoot, IHotelScoped)       — single-entity, no children; module = controller = entity = RoomType; theo khách sạn
├── (đọc) Room@Main                                 — lookup, external, IHotelScoped: đếm Room.RoomTypeId + đếm phòng Status = 1
├── (đọc) ReservationRoom@Main                      — lookup, external, IHotelScoped: đếm RoomTypeId
├── (đọc) RoomMoveHistory@Main                      — lookup, external, IHotelScoped: đếm FromRoomTypeId + ToRoomTypeId
├── (đọc) TicketPriceForDay@Main                    — lookup, external, IHotelScoped: đếm RoomTypeId
├── (đọc) TicketPriceForHour@Main                   — lookup, external, IHotelScoped: đếm RoomTypeId
├── (đọc) TicketPriceEALCheckIn@Main                — lookup, external, IHotelScoped: đếm RoomTypeId
└── (đọc) NightAuditAvailability@Main               — lookup, external, KHÔNG HotelId: đếm RoomTypeId
```

**Atomic API scopes:**
- Create → INSERT `RoomType` với `HotelId` suy từ vai trò (+ nhật ký từng trường)
- Edit → UPDATE `RoomType` (+ nhật ký MỘT dòng mỗi trường đổi); `HotelId` KHÔNG đổi; `Status` true → false: xem 9.7, 9.8
- Delete → REJECT khi DC-12 > 0 (đếm ở dịch vụ, KHÔNG có FK / DB cascade), ngược lại DELETE thật một dòng; KHÔNG xoá mềm (R-02-04-13)
- BatchDelete → như Delete nhưng TỪNG dòng: dòng còn tham chiếu bị loại (IN_USE), dòng khác vẫn xoá
- BatchActivate / BatchDeactivate → UPDATE `Status`, `UpdatedDate`, `UpdatedUser` từng dòng; BatchDeactivate loại từng dòng còn phòng đang Sử dụng (CHILD_ACTIVE)
- Import → INSERT từng dòng hợp lệ của tệp Excel qua `Create` (cùng guard, cùng lớp H1)

## 5. Functions / Endpoints

**Quick nav:** [SearchPaged](#51-searchpaged) · [Count](#52-count) · [GetById](#53-getbyid) · [GetNextOrder ⭐](#54-getnextorder) · [Create](#55-create) · [Edit](#56-edit) · [Delete](#57-delete) · [CountReferences ⭐](#58-countreferences) · [CountReferencesBatch ⭐](#59-countreferencesbatch) · [BatchDelete ⭐](#510-batchdelete) · [BatchActivate](#511-batchactivate) · [BatchDeactivate ⭐](#512-batchdeactivate) · [Export ⭐](#513-export) · [ImportTemplate](#514-importtemplate) · [Import ⭐](#515-import)

**Phạm vi khách sạn (áp cho MỌI hàm):** chỉ xử lý khách sạn đang mở của vai trò đang dùng (A-83); client KHÔNG gửi `HotelId`; Id của loại phòng thuộc khách sạn khác bị TỪ CHỐI (không phải «không tìm thấy») kể cả gọi thẳng API (R-02-04-1; conventions §3 mục 3). **Hàm THEO ID (`GetById`, `Edit`, `Delete`, `CountReferences`, `CountReferencesBatch`) theo `A-84 §3` `[điều phối 2026-11-22]`:** Id không còn ⇒ NOT_FOUND (riêng `CountReferences` ⇒ danh sách rỗng; `CountReferencesBatch` ⇒ bỏ qua Id đó); Id của khách sạn khác ⇒ 403 (`HotelAccessDeniedException`) — với `CountReferencesBatch` BẤT KỲ Id khách sạn khác ⇒ 403 CẢ LÔ, không trả số nào. Mọi phép đếm tham chiếu chỉ chạy SAU khi bản ghi đã qua phạm vi ⇒ không lộ số của khách sạn khác (kể cả `NightAuditAvailability` không có `HotelId`). `GetNextOrder` không nhận Id: theo khách sạn của vai trò.

---

### 5.1 SearchPaged
**`GET /api/main/RoomType/SearchPaged`** · Permission: Index

**Input fields:**
| Field | Type | Required | Default | Note |
|---|---|---|---|---|
| PageIndex | int | no | 1 | 1-based |
| PageSize | int | no | **50** (R-02-04-17) | tối đa **100** (`listStandard.pageSize`, spec-lint R83 LS8) — xem 9.15 |
| SortBy / SortType | string | no | `Order` tăng dần rồi `Code` tăng dần | cho phép sắp theo: Id, Order, Code, Name, GuestNumber, Status, CreatedDate, UpdatedDate (Id: điều phối 2026-11-22, khớp Zone) |
| Code | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Mã — UI-02-04-2) |
| Name | string | no | — | tìm chứa (ô tìm ở tiêu đề cột Tên) |
| GuestNumber | int | no | — | khớp đúng giá trị (ô tìm ở tiêu đề cột Sức chứa) |
| Status | bool | no | — | lọc Sử dụng / Ngừng sử dụng (ô tìm ở cột Trạng thái + hàng chip, xem 5.2) |

**Business behavior — Filter:**
1. Chỉ trả loại phòng của khách sạn đang mở, KỂ CẢ loại phòng Ngừng sử dụng.
2. Tìm theo Mã / Tên (chứa chuỗi, không phân biệt hoa thường); theo Sức chứa (đúng số); theo Trạng thái (một giá trị; trống = Tất cả).
3. KHÔNG có ô tìm nhanh riêng ngoài lưới (UI-02-04-2, luật L4); «tìm theo `Code` hoặc `Name`» của luồng Xem làm được bằng hai ô ở tiêu đề cột.

**Business behavior — Sort:** mặc định `Order` tăng dần rồi `Code` tăng dần (R-02-04-17; SRS OQ-M02-022 còn mở nhưng không đổi `trang_thai`); `SortBy` không hợp lệ ⇒ rơi về mặc định, không báo lỗi. Cột «Thứ tự» KHÔNG khai là cột sắp mặc định phía giao diện (sẽ ghi đè thứ tự hai khoá của máy chủ).

**Outcomes:**
- Trả danh sách phân trang kèm tổng số dòng và thông tin trang.
- Cột hiển thị: STT · Thứ tự · Mã · Tên · Sức chứa · Trạng thái · Ngày tạo · Ngày sửa (F-02-04, bảng Tác động bảng — SELECT).

**Edge cases:** [9.15](#915-cỡ-trang-mặc-định-50-tối-đa-100)

---

### 5.2 Count
**`GET /api/main/RoomType/Count`** · Permission: Index

**Why exist:** hàng chip trạng thái «Tất cả · Sử dụng · Ngừng sử dụng» kèm số đếm ở đầu danh sách (M1).

**Input fields:** cùng bộ lọc với SearchPaged, TRỪ cột Trạng thái (chính cột chip) và phân trang.

**Business behavior:**
1. Áp bộ lọc Mã / Tên / Sức chứa đang có (nếu người dùng đã gõ ở tiêu đề cột), chỉ trong khách sạn đang mở.
2. Đếm số bản ghi theo Sử dụng, Ngừng sử dụng; «Tất cả» = tổng hai nhóm.

**Outcomes:** trả hai số đếm (Sử dụng, Ngừng sử dụng) + tổng. Nhãn chip do khung quy định `[NOT VERIFIED: khung có ghi «Không sử dụng» thay cho «Ngừng sử dụng» của F-02-04 không]`.

---

### 5.3 GetById
**`GET /api/main/RoomType/GetById/{id}`** · Permission: Index `[AI-PROPOSED]` — như #3 (quyền `Detail` ĐÃ BỎ 2026-12-03 — A-145, xem §7)

**Input fields:** `id` (int, bắt buộc).

**Business behavior:** nạp lại bản ghi MỚI NHẤT theo Id trước khi mở hộp sửa (F-02-04 — luồng Sửa bước 1). Id của khách sạn khác ⇒ 403 (`HotelAccessDeniedException`; R-02-04-1, `A-84 §3` `[điều phối 2026-11-22]`).

**Outcomes:**
- Có bản ghi (cùng khách sạn) → trả đủ Mã, Tên, Sức chứa, Thứ tự, Trạng thái, các cột kiểm toán.
- Không còn bản ghi → báo «Dữ liệu không tồn tại» (NOT_FOUND).
- Khác khách sạn → từ chối truy cập (HOTEL_MISMATCH, tên mã do AI đặt — F-02-04).

---

### 5.4 GetNextOrder ⭐
**`GET /api/main/RoomType/GetNextOrder`** · Permission: Index `[AI-PROPOSED]` — hàm do AI thêm vì prep-prompt chỉ nêu hành vi «điền sẵn Thứ tự = lớn nhất + 1», không nêu hàm

**Why exist:** R-02-04-9 — khi mở hộp THÊM, ô Thứ tự phải điền sẵn bằng `Order` lớn nhất của các loại phòng cùng khách sạn cộng 1 (1 khi chưa có loại phòng); số này chỉ máy chủ biết (danh sách giao diện có thể chỉ là một trang).

**Input fields:** không có (khách sạn suy từ vai trò).

**Business behavior:**
1. Lấy `Order` lớn nhất trong MỌI loại phòng của khách sạn đang mở, KỂ CẢ Ngừng sử dụng (F-02-04 nói «các loại phòng cùng khách sạn», không lọc `Status`) `[AI-PROPOSED]`; chưa có loại phòng nào ⇒ kết quả = 1.
2. Kết quả = lớn nhất + 1; nếu vượt 9999 (đã có loại phòng `Order` = 9999) ⇒ trả 9999 (trần của miền) `[AI-PROPOSED]` — xem 9.5.
3. Chỉ ĐỌC, không ghi gì. KHÔNG phải bộ đếm: lưu hộp THÊM không tự tăng, và hai hộp mở cùng lúc có thể nhận cùng một số (`Order` không bắt buộc duy nhất, R-02-04-8).

**Outcomes:** một số nguyên 0…9999 để giao diện điền sẵn vào ô Thứ tự khi MỞ hộp thêm (người dùng sửa được; xoá trắng ⇒ Lưu khoá, KHÔNG điền lại — R-02-04-9).

**Edge cases:** [9.5](#95-điền-sẵn-thứ-tự-và-ô-thứ-tự-để-trống)

---

### 5.5 Create
**`POST /api/main/RoomType/Create`** · Permission: Edit

**Input fields:**
| Field | Type | Required | Validation | Nguồn |
|---|---|---|---|---|
| Code | string | yes | bỏ khoảng trắng đầu / cuối rồi mới kiểm; ≤ 50; duy nhất theo khách sạn | R-02-04-2, R-02-04-4; BR-M02-005/151 |
| Name | string | yes | bỏ khoảng trắng đầu / cuối; ≤ 200 (tính sau khi bỏ khoảng trắng); duy nhất theo khách sạn | R-02-04-3, R-02-04-4; BR-M02-006/151 |
| GuestNumber | int | yes | số nguyên 1–20; giao diện điền sẵn 2 | R-02-04-7; BR-M02-030/151 |
| Order | int | yes | số nguyên 0–9999; KHÔNG bắt buộc duy nhất | R-02-04-8; BR-M02-031/151 |
| Status | bool | no | mặc định bật (Sử dụng) | R-02-04-14, BR-M02-009 |

`HotelId` KHÔNG nằm trong lệnh: máy chủ đặt từ khách sạn đang mở (R-02-04-1, A-83). Lệnh không mang `Id`, cột kiểm toán.

**Business behavior:**
1. Bỏ khoảng trắng đầu / cuối của Mã và Tên, rồi kiểm bắt buộc, độ dài, miền của Sức chứa và Thứ tự (kiểm ở MÁY CHỦ, kể cả gọi thẳng API; ô số bị bỏ trống / không nguyên / ngoài miền đều bị từ chối, KHÔNG âm thầm lấy 0).
2. Kiểm trùng Mã rồi trùng Tên với MỌI loại phòng CỦA KHÁCH SẠN ĐANG MỞ, kể cả Ngừng sử dụng, không phân biệt hoa thường (R-02-04-4, R-02-04-6).
3. Gán `HotelId` = khách sạn đang mở; điền ngày tạo / người tạo (người đang đăng nhập); người dùng không nhập (R-02-04-15).
4. Ghi bản ghi; ghi nhật ký thao tác cùng giao dịch (R-02-04-16, A-67). KHÔNG phát sự kiện (R-02-04-18).
5. Hộp thoại đóng và danh sách nạp lại (F-02-04 luồng Thêm bước 4).

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Mã / Tên rỗng → «Mã không được để trống» / «Tên không được để trống» dưới đúng ô (REQUIRED).
- Vượt độ dài → «Mã tối đa 50 ký tự» / «Tên tối đa 200 ký tự» (LENGTH, câu chữ do AI đề xuất — F-02-04).
- Sức chứa ngoài 1..20 / không nguyên → «Sức chứa phải là số nguyên từ 1 đến 20» (GUEST_NUMBER_INVALID).
- Thứ tự trống / ngoài 0..9999 / không nguyên → «Thứ tự phải là số nguyên từ 0 đến 9999» (ORDER_INVALID).
- Mã trùng → «Mã đã tồn tại»; Tên trùng → «Tên đã tồn tại» (DUPLICATE; dưới đúng ô, không ghi — R-02-04-6). Câu thật do bộ kiểm trùng của khung đặt theo nhãn «Mã loại phòng» / «Tên loại phòng» — cùng ý, cùng đặt dưới đúng ô `[AI-PROPOSED]`.

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng) · [9.3](#93-mã-hoặc-tên-rỗng--vượt-độ-dài) · [9.4](#94-sức-chứa-hoặc-thứ-tự-ngoài-miền) · [9.6](#96-loại-phòng-của-khách-sạn-khác)

---

### 5.6 Edit
**`PUT /api/main/RoomType/Edit`** · Permission: Edit

**Input fields:** như Create + `Id` (bắt buộc). `HotelId` KHÔNG sửa được (bất biến, R-02-04-1) và không nằm trong lệnh. KHÔNG có trường xác nhận phụ.

**Business behavior:**
**Thứ tự kiểm (máy chủ, dừng ở lỗi đầu tiên) `[điều phối 2026-11-22; mã BE đã áp]`:** NOT_FOUND / 403 → `Status` bắt buộc → miền Sức chứa / Thứ tự (cùng bắt buộc + độ dài Mã / Tên `[AI-PROPOSED: vị trí]`) → trùng Mã / Tên → CHILD_ACTIVE.
**Thứ tự này là ở TẦNG DỊCH VỤ.** Qua HTTP, `[ApiController]` chạy `[Required]` / `[Range]` / `[MaxLength]` của lệnh TRƯỚC khi vào dịch vụ, nên lỗi định dạng / thiếu trường / ngoài miền có thể trả 400 (ModelState) ĐỨNG TRƯỚC NOT_FOUND / 403 — không rò dữ liệu của khách sạn khác vì lỗi 400 chỉ nói về chính nội dung lệnh, chưa tra bản ghi `[điều phối chốt 2026-11-22]`.

1. Nạp bản ghi theo Id bằng hàm THEO ID có phạm vi (`A-84 §3`): không còn ⇒ NOT_FOUND «Dữ liệu không tồn tại»; khác khách sạn ⇒ 403 (`HotelAccessDeniedException`).
2. `Status` BẮT BUỘC ở lệnh Sửa: client không gửi ⇒ từ chối, không ghi (lệnh Sửa KHÔNG có mặc định cho bool — thuộc tính `bool?` + `[Required]`, để client bỏ trường không âm thầm BẬT LẠI loại phòng đang Ngừng sử dụng; mặc định true chỉ ở lệnh Thêm — R-02-04-14).
3. Bỏ khoảng trắng đầu / cuối, kiểm bắt buộc, độ dài, miền Sức chứa 1–20 và Thứ tự 0–9999 như Create (R-02-04-2/3/7/8); rồi kiểm trùng Mã, trùng Tên LOẠI TRỪ chính bản ghi đang sửa (R-02-04-6). Mã và Tên đều sửa được sau khi tạo (nguồn không đặt luật bất biến; nơi khác tham chiếu theo `Id`) `[AI-PROPOSED]`.
4. `Status` đổi true → false: (a) còn `Room` có `Status = 1` thuộc loại này ⇒ CHẶN, nêu số phòng đang Sử dụng (CHILD_ACTIVE, R-02-04-11) — máy chủ LUÔN kiểm, không tin giao diện; (a2) MỚI 2026-12-26 (đề bài «tồn phòng», dev «ok làm theo mặc định»; R-02-04-11): trong cùng giao dịch ghi, ĐẦU giao dịch lấy khoá tồn của khách sạn (`IRoomStockLock`, cùng khoá với lệnh tạo đơn) rồi sau CHILD_ACTIVE đếm phòng-đơn `Booked` / `Checkin` có `RoomTypeId` = loại này — > 0 ⇒ CHẶN dưới ô `Status`, không ghi: «Không ngừng sử dụng được: loại phòng đang có [n] phòng đã đặt hoặc đang ở» (STAY_ACTIVE); phép đếm dùng chung với chặn đổi ô «Không lưu trú» (R-02-04-23); chờ khoá quá hạn ⇒ ERR-BUSY; (b) không còn phòng đang Sử dụng nhưng DC-12 > 0 ⇒ cảnh báo M4 nêu số theo từng bảng — bước cảnh báo là của GIAO DIỆN (đặt trước Lưu), máy chủ KHÔNG đòi cờ xác nhận `[điều phối chốt 2026-11-22 — như #3]` (R-02-04-12).
5. Ghi người sửa / ngày sửa (R-02-04-15); ghi nhật ký MỘT dòng cho mỗi trường đổi (R-02-04-16, A-67). KHÔNG phát sự kiện (R-02-04-18).
6. Đóng hộp thoại, nạp lại danh sách.

**Outcomes:**
- Hợp lệ → trả bản ghi đã lưu.
- Bản ghi không còn → «Dữ liệu không tồn tại» (NOT_FOUND); khác khách sạn → 403, từ chối truy cập (HOTEL_MISMATCH là nhãn truy vết).
- Thiếu `Status` → từ chối, không ghi.
- Còn phòng đang Sử dụng mà tắt → «Loại phòng còn N phòng đang Sử dụng, không thể ngừng sử dụng» (CHILD_ACTIVE; khớp mã + test BE — điều phối chốt 2026-11-22; câu chữ do AI đề xuất `[AI-PROPOSED]` như F-02-04 bảng Ngoại lệ). Người dùng ngừng sử dụng lần lượt từng phòng rồi mới tới loại phòng (R-02-04-11).
- Trùng / ngoài miền → như Create.

**Edge cases:** [9.1](#91-mã-hoặc-tên-trùng) · [9.4](#94-sức-chứa-hoặc-thứ-tự-ngoài-miền) · [9.7](#97-ngừng-sử-dụng-khi-còn-phòng-đang-sử-dụng) · [9.8](#98-ngừng-sử-dụng-khi-còn-tham-chiếu-khác) · [9.10](#910-sửa-hoặc-xoá-bản-ghi-không-còn) · [9.11](#911-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá)

---

### 5.7 Delete
**`DELETE /api/main/RoomType/Delete/{id}`** · Permission: Delete

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. Nạp bản ghi bằng hàm THEO ID có phạm vi (`A-84 §3`): không còn ⇒ báo không tồn tại; khác khách sạn ⇒ 403 (`HotelAccessDeniedException`).
2. Đếm tham chiếu DC-12 trên 8 cột của 7 bảng (R-02-04-13, R-02-04-20): `Room.RoomTypeId`, `ReservationRoom.RoomTypeId`, `RoomMoveHistory.FromRoomTypeId` + `ToRoomTypeId`, `TicketPriceForDay.RoomTypeId`, `TicketPriceForHour.RoomTypeId`, `TicketPriceEALCheckIn.RoomTypeId`, `NightAuditAvailability.RoomTypeId`.
3. Tổng > 0 ⇒ CHẶN, giữ bản ghi; người dùng chỉ còn cách Ngừng sử dụng (R-02-04-13).
4. Tổng = 0 ⇒ xoá THẬT một dòng (không xoá mềm), ghi nhật ký cùng giao dịch (R-02-04-16). KHÔNG phát sự kiện.
5. Mã / Tên của bản ghi đã xoá thật được dùng lại (R-02-04-5).

**Outcomes:**
- Xoá được → trả bản ghi vừa xoá; đóng hộp thoại, nạp lại danh sách.
- Còn tham chiếu → «Không thể xoá vì đã có N bản ghi khác sử dụng» (IN_USE; N = tổng số bản ghi tham chiếu, đếm theo HÀNG — xem 5.8 bước 3).
- Không còn → «Dữ liệu không tồn tại».

**Edge cases:** [9.9](#99-xoá-khi-còn-tham-chiếu) · [9.10](#910-sửa-hoặc-xoá-bản-ghi-không-còn) · [9.11](#911-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá)

---

### 5.8 CountReferences ⭐
**`GET /api/main/RoomType/CountReferences/{id}`** · Permission: Index `[AI-PROPOSED; điều phối chốt 2026-11-22]`

**Why exist:** giao diện cần biết số tham chiếu TRƯỚC khi hiện hộp xác nhận: (a) Xoá — đếm trước, có tham chiếu thì chặn và KHÔNG hiện xác nhận xoá (luồng Xoá bước 1–3); (b) đổi Trạng thái bật → tắt rồi Lưu — nếu còn phòng đang Sử dụng thì báo chặn ngay dưới công tắc (R-02-04-11), nếu tổng > 0 thì hiện cảnh báo M4 kèm số theo từng bảng (R-02-04-12). Máy chủ Edit / Delete vẫn tự kiểm lại (không tin giao diện).

**Input fields:** `id` (int, bắt buộc).

**Business behavior:**
1. **Phạm vi trước, đếm sau** (`A-84 §3`, `[điều phối 2026-11-22]`): kiểm loại phòng qua `ExistsAsync` CÓ PHẠM VI — Id của khách sạn khác ⇒ 403 (`HotelAccessDeniedException`); Id không còn ⇒ trả danh sách RỖNG (không báo lỗi). Phép đếm chỉ chạy SAU khi bản ghi đã qua phạm vi ⇒ không lộ số của khách sạn khác, kể cả `NightAuditAvailability` (không có `HotelId`).
2. Đếm trên 8 cột của 7 bảng (danh sách ở 5.7 bước 2) — các bảng có `HotelId` chỉ trong khách sạn đang mở (loại phòng và mọi bảng tham chiếu cùng khách sạn: BR-M04 INV-16, BR-M06-001); `NightAuditAvailability` đếm theo `RoomTypeId` `[AI-PROPOSED]`.
3. Trả danh sách (tên bảng, số lượng, số phòng đang Sử dụng) — MỘT phần tử cho mỗi bảng có số đếm > 0; danh sách rỗng = không bị cản. Số phòng đang Sử dụng (`Room.Status = 1`) chỉ điền ở phần tử `Room`, nơi khác để trống `[AI-PROPOSED]`.
4. Số đếm theo HÀNG: `RoomMoveHistory` đếm số dòng có `FromRoomTypeId` HOẶC `ToRoomTypeId` bằng Id (một dòng đổi phòng giữa hai phòng cùng loại chỉ tính MỘT) `[điều phối chốt 2026-11-22]`; tổng N = cộng các số đếm.
5. Thêm bảng tham chiếu khác về sau không đổi giao diện (QP-5).

**Outcomes:** trả danh sách tham chiếu theo từng bảng; tổng = 0 (hoặc loại phòng không còn) nghĩa là xoá / ngừng sử dụng không bị cản và không cảnh báo; Id khách sạn khác ⇒ 403, không có số nào.

**Performance:** 8 truy vấn đếm có chỉ mục `IX_*_RoomTypeId` (đã có trong DDL của cả 7 bảng) — mỗi bảng MỘT truy vấn, riêng `RoomMoveHistory` chạy HAI (From / To); tổng `CountReferences` = 1 `ExistsAsync` + 8 truy vấn đếm `[điều phối chốt 2026-11-22]`. **Security:** chỉ đọc, chỉ số đếm, không lộ dữ liệu đơn / giá. **Edge cases:** [9.6](#96-loại-phòng-của-khách-sạn-khác) · [9.7](#97-ngừng-sử-dụng-khi-còn-phòng-đang-sử-dụng) · [9.8](#98-ngừng-sử-dụng-khi-còn-tham-chiếu-khác) · [9.9](#99-xoá-khi-còn-tham-chiếu) · [9.14](#914-đếm-tham-chiếu-khi-bảng-tham-chiếu-chưa-có-trong-mã--csdl)

---

### 5.9 CountReferencesBatch ⭐
**`POST /api/main/RoomType/CountReferencesBatch`** · Permission: Index `[AI-PROPOSED; điều phối chốt 2026-11-22]`

**Why exist:** M6 cần MỘT hộp xác nhận chung nêu TỔNG số bản ghi đang tham chiếu và số của TỪNG dòng đã chọn (prep-prompt «HÀNG LOẠT»); `CountReferences/{id}` đếm một dòng, gọi N lần (≤ 100 dòng một trang) là N cuộc gọi `[AI-PROPOSED — cùng #3]`.

**Input fields:** thân yêu cầu = danh sách Id đã chọn (kiểu `BatchActionRequest` của lõi, chỉ dùng `SelectedIds`); POST vì danh sách Id dài.

**Business behavior:**
1. **Phạm vi trước, đếm sau** (`A-84 §3`, `[điều phối 2026-11-22]`): nạp các Id đã chọn qua `GetByIdsAsync` CÓ PHẠM VI — BẤT KỲ Id của khách sạn khác ⇒ 403 (`HotelAccessDeniedException`) CẢ LÔ, không trả số nào; Id không còn ⇒ bỏ qua. Đếm chỉ chạy SAU khi cả lô đã qua phạm vi ⇒ không lộ số của khách sạn khác.
2. Chỉ xét các dòng đang `Status = true` trong số đã nạp (dòng đã Ngừng sử dụng bị bỏ qua).
3. Gom theo lô: 8 truy vấn đếm `GROUP BY RoomTypeId` cho cả lô — mỗi bảng MỘT, riêng `RoomMoveHistory` chạy HAI `GROUP BY` (From / To) rồi gộp theo hàng — không N × 8 truy vấn.
4. Trả danh sách (Id, Mã, Tên, số lượng, số phòng đang Sử dụng) — MỘT phần tử cho mỗi dòng có số đếm > 0; tổng N = cộng số đếm. Danh sách rỗng ⇒ giao diện KHÔNG hiện M6 mà gọi thẳng `BatchDeactivate`.

**Outcomes:** danh sách tham chiếu theo từng dòng; số Id vượt `maxBatchSize` (100) ⇒ bị từ chối như các hàm lô khác; có Id khách sạn khác ⇒ 403 cả lô.
**Performance:** `CountReferencesBatch` = 1–2 truy vấn nạp (`GetByIdsAsync`, + nạp dòng đang Sử dụng nếu tách) + 8 truy vấn đếm gom `[điều phối chốt 2026-11-22]`. **Security:** chỉ số đếm theo dòng; Id khách sạn khác ⇒ 403 cả lô. **Edge cases:** [9.6](#96-loại-phòng-của-khách-sạn-khác) · [9.18](#918-ngừng-sử-dụng-hàng-loạt)

---

### 5.10 BatchDelete ⭐
**`POST /api/main/RoomType/BatchDelete`** · Permission: Delete

**Input fields:** `BatchActionRequest` của lõi — `SelectedIds` (chỉ trong trang hiện tại, ≤ 100), `ConfirmIrreversible` (đặt true sau ô «Tôi hiểu…» của hộp xác nhận lõi), `DryRun?`, `IdempotencyKey?`.

**Business behavior:**
1. Chưa có `ConfirmIrreversible = true` ⇒ bộ thực thi lô từ chối, không xoá gì.
2. Kiểm TỪNG dòng độc lập: không còn / của khách sạn khác ⇒ NOT_FOUND; còn tham chiếu (DC-12 > 0) ⇒ IN_USE «Không thể xoá vì đã có N bản ghi khác sử dụng» — gom MỘT truy vấn cho cả lô trên mỗi bảng (cùng luật với Delete đơn, đối xứng R57).
3. Dòng hợp lệ (không tham chiếu) được xoá THẬT; dòng bị chặn GIỮ NGUYÊN; các dòng khác vẫn xoá.
4. Trả bảng kết quả từng dòng (thành công / lỗi + lý do) cho hộp kết quả hàng loạt của lõi.

**Outcomes:** kết quả lô (tổng thành công, tổng lỗi, danh sách dòng lỗi + lý do). **Nhật ký:** xem 9.19. **Edge cases:** [9.9](#99-xoá-khi-còn-tham-chiếu) · [9.11](#911-có-tham-chiếu-mới-giữa-lúc-đếm-và-lúc-ghi--xoá) · [9.19](#919-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.11 BatchActivate
**`POST /api/main/RoomType/BatchActivate`** · Permission: Edit

**Input fields:** `BatchActionRequest` — `SelectedIds` (≤ 100).

**Business behavior:**
1. Đặt `Status = true` cho TỪNG dòng; không còn / khách sạn khác ⇒ NOT_FOUND (ghi lý do vào kết quả dòng đó, các dòng khác vẫn xử lý).
2. Dòng đã Sử dụng ⇒ coi là xong (không đổi, không ghi lại).
3. Điền `UpdatedDate` / `UpdatedUser` cho dòng đổi (R-02-04-15). KHÔNG cần xác nhận. Trả bảng kết quả từng dòng.

**Outcomes:** kết quả lô như 5.10. **Edge cases:** [9.19](#919-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.12 BatchDeactivate ⭐
**`POST /api/main/RoomType/BatchDeactivate`** · Permission: Edit

**Input fields:** `BatchActionRequest` — `SelectedIds` (≤ 100).

**Business behavior:**
1. Đặt `Status = false` cho TỪNG dòng độc lập; không còn ⇒ NOT_FOUND; dòng đã Ngừng sử dụng ⇒ coi là xong.
2. MỖI dòng áp ĐÚNG luật như thao tác đơn: còn phòng đang Sử dụng ⇒ dòng đó bị CHẶN (CHILD_ACTIVE, R-02-04-11) và giữ nguyên, các dòng khác vẫn đổi — kiểm bằng MỘT truy vấn gom đếm `Room` có `Status = 1` cho cả lô. MỚI 2026-12-26 (đề bài «tồn phòng»): trong giao dịch riêng của dòng, lấy khoá tồn của khách sạn rồi, sau CHILD_ACTIVE, còn phòng-đơn `Booked` / `Checkin` của loại ⇒ dòng Lỗi `STAY_ACTIVE` «Không ngừng sử dụng được: loại phòng đang có [n] phòng đã đặt hoặc đang ở»; chờ khoá quá hạn ⇒ dòng Lỗi `ERR-BUSY`, dòng khác chạy tiếp.
3. Bước CẢNH BÁO nằm ở giao diện (M6): giao diện gọi 5.9 trước; tổng đếm > 0 ⇒ hiện MỘT hộp xác nhận chung (tổng số bản ghi tham chiếu + số từng dòng, R-02-04-12); Xác nhận ⇒ gọi hàm này cho MỌI dòng đã chọn; Từ chối ⇒ KHÔNG gọi, không ghi gì. Tổng = 0 ⇒ gọi thẳng, không hộp.
4. Máy chủ KHÔNG ép cờ xác nhận ở đây `[AI-PROPOSED — cùng lựa chọn với Edit đơn, 5.6 bước 4; điều phối chốt 2026-11-22]`.
5. Điền `UpdatedDate` / `UpdatedUser` cho dòng đổi. Trả bảng kết quả từng dòng.

**Outcomes:** kết quả lô như 5.10. **Edge cases:** [9.7](#97-ngừng-sử-dụng-khi-còn-phòng-đang-sử-dụng) · [9.18](#918-ngừng-sử-dụng-hàng-loạt) · [9.19](#919-nhật-ký-của-thao-tác-hàng-loạt)

---

### 5.13 Export ⭐
**`POST /api/main/RoomType/Export`** · Permission: Export (quyền RIÊNG, không dùng `Index`)

**Input fields:** `ExportRequest<RoomTypeSearchPagedCommand>` của lõi — HAI chế độ trong một endpoint: (a) bộ lọc / tìm kiếm / thứ tự đang áp (nút `Xuất Excel` ở đầu trang); (b) `SelectedIds` (mục `Xuất đã chọn` của menu hàng loạt).

**Business behavior:**
1. Chế độ (a): xuất TOÀN BỘ loại phòng của khách sạn đang mở khớp bộ lọc và tìm kiếm đang áp (KHÔNG chỉ trang đang xem), theo thứ tự đang sắp. Chế độ (b): xuất đúng các Id đã chọn (của khách sạn đang mở).
2. Cột: Mã · Tên · Sức chứa · Thứ tự · Trạng thái · Ngày tạo · Ngày sửa `[AI-PROPOSED: prep-prompt «XUẤT EXCEL» — không STT, không «Người tạo»]`. Trạng thái xuất chữ «Sử dụng» / «Ngừng sử dụng» `[AI-PROPOSED]`.
3. Tên tệp tải về do lõi nối `_yyyyMMddHHmmss`. Cấu hình cột ở `model.yaml → root.backend.export`.

**Outcomes:** tệp Excel; không có bản ghi nào khớp ⇒ tệp chỉ có đầu cột. **Edge cases:** [9.16](#916-xuất-excel-theo-bộ-lọc-và-theo-dòng-đã-chọn)

---

### 5.14 ImportTemplate
**`GET /api/main/RoomType/ImportTemplate`** · Permission: Edit (khung #3 — Nhập dùng `Edit`)

**Business behavior:** trả tệp mẫu Excel năm cột **Mã · Tên · Sức chứa · Thứ tự · Trạng thái** (sinh từ khai báo nhập của module, khung lõi `CatalogImportBase`), kèm ghi chú luật nhập (Mã ≤ 50; Tên ≤ 200; Sức chứa 1–20 để trống = 2; Thứ tự 0–9999 BẮT BUỘC; Trạng thái để trống = Sử dụng) và một dòng ví dụ.

---

### 5.15 Import ⭐
**`POST /api/main/RoomType/Import`** (tệp `.xlsx` + tham số `dryRun`) · Permission: Edit

**Input fields:** tệp Excel theo mẫu 5.14; `dryRun` (true = chỉ kiểm, không ghi).

**Business behavior:**
1. Hộp thoại nhập của lõi: tải mẫu · chọn tệp · MÔ PHỎNG (`dryRun = true`) kiểm TOÀN BỘ tệp, báo lỗi theo số dòng · người dùng xác nhận thì mới ghi (`dryRun = false`) (M5).
2. Mọi dòng được nhập vào KHÁCH SẠN ĐANG MỞ (không có cột khách sạn trong tệp).
3. Mỗi dòng áp ĐÚNG R-02-04-2 đến R-02-04-8: bỏ khoảng trắng đầu / cuối, bắt buộc, độ dài, Sức chứa 1–20, Thứ tự 0–9999, KHÔNG trùng `Code` / `Name` với CSDL của khách sạn đó (kể cả Ngừng sử dụng) VÀ KHÔNG trùng giữa các dòng trong tệp (không phân biệt hoa thường). Lượt mô phỏng phải báo trùng như lượt nhập thật (RD-76 / R85).
4. `GuestNumber` để trống = 2 `[AI-PROPOSED — prep-prompt; chờ coder chốt — nghiệp vụ]`; `Order` để trống = LỖI dòng (BẮT BUỘC, KHÔNG tự điền lại — R-02-04-9); `Status` để trống = true `[như #3; điều phối chốt 2026-11-22]`.
5. CHỈ THÊM mới — không cập nhật bản ghi có sẵn; mỗi dòng ghi qua `Create` (cùng guard với hộp Thêm): gán `HotelId`, điền `CreatedDate` / `CreatedUser`, ghi nhật ký như thêm tay (R-02-04-16).
6. Lỗi cấp tệp: tệp rỗng / sai mẫu / vượt trần số dòng (2.000, mặc định của khung) ⇒ «Tệp không đúng mẫu hoặc không có dữ liệu» (IMPORT_FILE_INVALID).

**Outcomes:**
- Trả kết quả từng dòng (số dòng 1-based của Excel, đúng / sai + lý do — REQUIRED / LENGTH / GUEST_NUMBER_INVALID / ORDER_INVALID / DUPLICATE) + tổng thành công / thất bại (IMPORT_ROW_INVALID).
- Lượt mô phỏng không ghi dòng nào. Lượt nhập thật: khung lõi ghi từng dòng hợp lệ, bỏ qua dòng lỗi và báo số dòng — F-02-04 không nói tệp còn dòng lỗi có bị chặn cả tệp không `[AI-PROPOSED — như #3; điều phối chốt 2026-11-22]`.

**Edge cases:** [9.17](#917-nhập-excel)

## 6. Validation rules

| Field | Rules | Source |
|---|---|---|
| HotelId | KHÔNG do client gửi; máy chủ suy từ vai trò; bất biến sau khi tạo; bản ghi khách sạn khác bị từ chối | R-02-04-1; BR-M02-001/002; A-10, A-83; DDL `HotelId int NOT NULL` |
| Code | bắt buộc · bỏ khoảng trắng đầu / cuối trước khi kiểm và lưu · ≤ 50 · KHÔNG luật tập ký tự · duy nhất THEO khách sạn, không phân biệt hoa thường, tính cả Ngừng sử dụng · sửa được sau khi tạo | R-02-04-2, R-02-04-4, R-02-04-5, R-02-04-6; BR-M02-005/151; DDL `CK_RoomType_Code`, `UX_RoomType_HotelId_Code` |
| Name | bắt buộc · bỏ khoảng trắng đầu / cuối · ≤ **200** (đếm sau khi bỏ khoảng trắng) · duy nhất theo khách sạn như Code | R-02-04-3, R-02-04-4; BR-M02-006/151; DDL `CK_RoomType_Name`, `UX_RoomType_HotelId_Name` |
| GuestNumber | bắt buộc · số nguyên 1–20 · mặc định 2 (điền sẵn ở giao diện; nhập Excel trống = 2) · kiểm ở giao diện LẪN máy chủ | R-02-04-7; BR-M02-030/151; DDL `DF_RoomType_GuestNumber`, `CK_RoomType_GuestNumber` |
| Order | bắt buộc · số nguyên 0–9999 · KHÔNG bắt buộc duy nhất · điền sẵn lớn nhất + 1 khi mở hộp thêm, KHÔNG tự tăng khi lưu, KHÔNG điền lại khi xoá trắng · kiểm ở giao diện LẪN máy chủ | R-02-04-8, R-02-04-9; BR-M02-031/151; OQ-M02-050 (đã đóng, D91); DDL `CK_RoomType_Order` |
| Status | bit · mặc định true (Sử dụng) · phân loại, KHÔNG vòng đời · true → false bị chặn khi còn phòng đang Sử dụng | R-02-04-11, R-02-04-14; BR-M02-009/012/032; A-60; DDL `DF_RoomType_Status` |
| CreatedDate / CreatedUser | máy chủ điền khi tạo (kể cả khi nhập Excel); dữ liệu nạp ghi `CreatedUser = 0` | R-02-04-15; BR-M02-013; A-59 |
| UpdatedDate / UpdatedUser | để trống tới lần sửa đầu; máy chủ điền mỗi lần sửa (kể cả bật / tắt hàng loạt) | R-02-04-15 |

Câu báo lỗi: theo bảng «Ngoại lệ & mã lỗi» của F-02-04 (REQUIRED, LENGTH, GUEST_NUMBER_INVALID, ORDER_INVALID, DUPLICATE, HOTEL_MISMATCH, NOT_FOUND, CHILD_ACTIVE, STAY_ACTIVE [mới 2026-12-26, R-02-04-11], IN_USE) + hai mã của nhập Excel (IMPORT_ROW_INVALID, IMPORT_FILE_INVALID) — câu cụ thể ở 5.5 / 5.6 / 5.7 / 5.10 / 5.15. Tên mã là tên GỢI Ý `[AI đề xuất]` của F-02-04 («mã lỗi kỹ thuật chốt ở GĐ 6»); PRD này dùng làm nhãn truy vết, KHÔNG đặt chuỗi mã vào hợp đồng (xem §10).

## 7. Permission matrix

Tên quyền = `Controller/Action` ở SSO (A-09, R67); mã `M02-F04-VIEW/-ADD/-EDIT/-DELETE` của SRS chỉ là cột truy vết (xuất / nhập / hàng loạt chưa có mã SRS).

| Endpoint | Permission |
|---|---|
| SearchPaged · Count · GetById · GetNextOrder · CountReferences · CountReferencesBatch | `[AuthorizePermission("Index")]` |
| Create · Edit · ImportTemplate · Import · BatchActivate · BatchDeactivate | `[AuthorizePermission("Edit")]` |
| Delete · BatchDelete | `[AuthorizePermission("Delete")]` |
| Export (cả dòng đã chọn) | `[AuthorizePermission("Export")]` |

Quyền cần seed ở SSO (`permission_registry: sso`, `@AppCode = hms`; dev tự chạy): `RoomType/Index`, `RoomType/Edit`, `RoomType/Delete`, `RoomType/Export` (bộ prep-prompt nêu thêm `Detail` — ĐÃ BỎ 2026-12-03, A-145). KHÔNG có quyền `Import` riêng: khung dùng `Edit` cho `Import` / `ImportTemplate` (R67) nên KHÔNG có điểm lệch với prep-prompt «Import theo khung» `[AI-PROPOSED]`. `RoomType/Detail` ĐÃ BỎ 2026-12-03 (A-145, dev chốt): KHÔNG endpoint nào dùng (GetById dùng `Index` như #3; màn xem riêng không có — danh mục, D11); CSDL SSO đã chạy bản cũ gỡ bằng khối «A-145 — gỡ Detail thừa» cuối sso-067. Phân quyền theo khách sạn giai đoạn 1: luồng phẳng, vai trò quản trị có mọi quyền (A-56, A-57, D12); phạm vi dữ liệu theo khách sạn do lớp H1 canh, không phải do quyền.

## 8. State machine

_(không có)_ — `Status` là bit phân loại Sử dụng / Ngừng sử dụng, không có chuyển trạng thái ràng buộc ngoài hai điều kiện chặn / cảnh báo khi tắt (9.7, 9.8). Đổi tắt → bật không điều kiện (R-02-04-14). Không thuộc key nào ở tệp luồng (F-02-04 «Mục tiêu»).

## 9. Edge cases

### 9.1 Mã hoặc Tên trùng
- **Trigger:** thêm / sửa / nhập Excel với Mã (hoặc Tên) đã có TRONG CÙNG khách sạn — kể cả khác hoa thường («std» ↔ «STD»), kể cả loại phòng đã Ngừng sử dụng.
- **Detection:** App-layer pre-check trùng Mã, trùng Tên (loại trừ chính bản ghi khi sửa; phạm vi = khách sạn đang mở) + DB UNIQUE `UX_RoomType_HotelId_Code`, `UX_RoomType_HotelId_Name` bắt race condition.
- **Handling:** Reject với message «Mã đã tồn tại» / «Tên đã tồn tại» dưới đúng ô; không ghi (R-02-04-6). Khách sạn khác dùng cùng Mã / Tên thì KHÔNG phải trùng (R-02-04-4).
- **Confidence:** ✅ Cert

### 9.2 Dùng lại Mã / Tên sau khi xoá
- **Trigger:** tạo loại phòng mới trùng Mã / Tên với loại phòng đã xoá thật.
- **Detection:** chỉ mục duy nhất chỉ xét các dòng còn tồn tại.
- **Handling:** cho phép; loại phòng chỉ Ngừng sử dụng thì KHÔNG dùng lại được (R-02-04-5, BR-M02-007).
- **Confidence:** ✅ Cert

### 9.3 Mã hoặc Tên rỗng / vượt độ dài
- **Trigger:** chuỗi rỗng hoặc toàn khoảng trắng; Mã > 50 hoặc Tên > 200 ký tự (sau khi bỏ khoảng trắng); gọi thẳng API bỏ qua giao diện.
- **Detection:** Validator-layer ở máy chủ + DB CHECK `CK_RoomType_Code` / `CK_RoomType_Name` làm lưới an toàn.
- **Handling:** Reject với message dưới đúng ô: «Mã không được để trống» / «Tên không được để trống» · «Mã tối đa 50 ký tự» / «Tên tối đa 200 ký tự». KHÔNG có luật tập ký tự (R-02-04-2, R-02-04-3).
- **Confidence:** ✅ Cert

### 9.4 Sức chứa hoặc Thứ tự ngoài miền
- **Trigger:** Sức chứa < 1 hoặc > 20, không nguyên (vd 2,5), để trống, là chữ; Thứ tự < 0 hoặc > 9999, không nguyên, để trống; gọi thẳng API bỏ qua giao diện; dòng nhập Excel.
- **Detection:** kiểm miền ở GIAO DIỆN (ô số, nút Lưu khoá) LẪN MÁY CHỦ (không tin giao diện) + DB CHECK `CK_RoomType_GuestNumber` / `CK_RoomType_Order`; trường lệnh phải phân biệt «không gửi» với 0 (không âm thầm nhận 0).
- **Handling:** Reject «Sức chứa phải là số nguyên từ 1 đến 20» / «Thứ tự phải là số nguyên từ 0 đến 9999» dưới đúng ô; không ghi (R-02-04-7, R-02-04-8).
- **Confidence:** ✅ Cert

### 9.5 Điền sẵn Thứ tự và ô Thứ tự để trống
- **Trigger:** mở hộp THÊM; người dùng xoá trắng ô Thứ tự; đã có loại phòng `Order` = 9999.
- **Detection:** giao diện gọi 5.4 khi mở hộp thêm; ô trống ⇒ form không hợp lệ.
- **Handling:** điền sẵn = lớn nhất + 1 (1 khi chưa có loại phòng); người dùng sửa được; xoá trắng ⇒ nút Lưu khoá, hệ thống KHÔNG điền lại; lưu KHÔNG tự tăng (R-02-04-9, UI-02-04-5). Khi lớn nhất = 9999 ⇒ hàm trả 9999 (không trả 10000 ngoài miền) `[AI-PROPOSED]`. Hai người mở hộp cùng lúc có thể nhận cùng số — chấp nhận vì không bắt buộc duy nhất.
- **Confidence:** ✅ Cert (luật điền sẵn) · ⚠️ Verify (trần 9999; tính cả loại phòng Ngừng sử dụng — `[AI-PROPOSED]`)

### 9.6 Loại phòng của khách sạn khác
- **Trigger:** gọi thẳng API với Id loại phòng thuộc khách sạn khác (xem, sửa, xoá, đổi trạng thái, hàng loạt, xuất đã chọn); client gửi kèm `HotelId` tuỳ ý.
- **Detection:** lớp H1 ở máy chủ (`A-84 §3`): truy vấn theo ĐIỀU KIỆN chỉ thấy khách sạn đang mở; hàm THEO ID (`GetById` / `Exists` / `GetByIds`) với Id khác khách sạn ⇒ 403 (`HotelAccessDeniedException`); `HotelId` là concurrency token + kiểm lúc lưu.
- **Handling:** từ chối, không ghi (HOTEL_MISMATCH = nhãn truy vết, thực tế 403): `GetById`, `Edit`, `Delete`, `CountReferences` ⇒ 403; `CountReferencesBatch` ⇒ BẤT KỲ Id khách sạn khác ⇒ 403 CẢ LÔ (không trả số nào, Id không còn thì bỏ qua); đếm tham chiếu chỉ chạy SAU khi bản ghi đã qua phạm vi nên không lộ số của khách sạn khác (kể cả `NightAuditAvailability` không có `HotelId`) `[điều phối 2026-11-22]`. Thao tác hàng loạt do bộ thực thi lô nạp (BatchDelete / BatchActivate / BatchDeactivate): dòng khác khách sạn không thấy ⇒ NOT_FOUND ở dòng đó, các dòng khác vẫn xử lý (README PMS mục H1). `HotelId` do client gửi bị bỏ qua (R-02-04-1; conventions §3 mục 3).
- **Confidence:** ✅ Cert (luật) · ⚠️ Verify (test «người dùng khách sạn A không đọc / sửa được bản ghi khách sạn B» — prompt «Chạy tay sau khi sinh»)

### 9.7 Ngừng sử dụng khi còn phòng đang Sử dụng
- **Trigger:** sửa, công tắc Trạng thái đổi từ bật sang tắt, bấm Lưu; hoặc `Đặt Ngừng sử dụng` hàng loạt; còn ít nhất một `Room` thuộc loại phòng có `Status = 1`.
- **Detection:** giao diện gọi 5.8 (số phòng đang Sử dụng ở phần tử `Room`); máy chủ LUÔN đếm lại ngay trước khi ghi.
- **Handling:** CHẶN, không ghi: hộp M2 giữ mở, `g-note` dưới công tắc nêu số phòng đang Sử dụng, người dùng ngừng sử dụng lần lượt từng phòng rồi mới tới loại phòng (R-02-04-11, BR-M02-012/032; CHILD_ACTIVE). Hàng loạt: dòng đó bị CHILD_ACTIVE, các dòng khác vẫn đổi. KHÔNG hiện cảnh báo M4 khi đã bị chặn.
- **Confidence:** ✅ Cert

### 9.8 Ngừng sử dụng khi còn tham chiếu khác
- **Trigger:** công tắc Trạng thái bật → tắt, Lưu; KHÔNG còn phòng đang Sử dụng nhưng DC-12 > 0 (phòng đã ngừng, phòng-đơn lịch sử, lịch sử đổi phòng, dòng bảng giá, dòng số phòng trống đã chốt khi đóng ngày).
- **Detection:** giao diện gọi 5.8; tổng > 0.
- **Handling:** hiện cảnh báo M4 «Ngừng sử dụng loại phòng [Tên]?» nêu số bản ghi theo từng bảng; Xác nhận ⇒ ghi; Từ chối ⇒ không ghi, giữ hộp sửa (R-02-04-12, BR-M02-010; DC-12). Tổng = 0 ⇒ ghi thẳng, không cảnh báo.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (máy chủ KHÔNG ép cờ xác nhận ngừng sử dụng — chỉ giao diện chặn; xem 5.6 bước 4)
- **Why/Alternative considered:** ép cờ xác nhận ở máy chủ (an toàn hơn khi gọi thẳng API) cần thêm trường lệnh — nguồn không yêu cầu `[điều phối chốt 2026-11-22: KHÔNG ép]`.

### 9.9 Xoá khi còn tham chiếu
- **Trigger:** bấm Xoá trong hộp sửa, hoặc `Xoá hàng loạt`, còn bản ghi ở một trong 7 bảng tham chiếu loại phòng.
- **Detection:** đếm tham chiếu trước khi hiện xác nhận (giao diện, một dòng) và đếm lại ở máy chủ khi xoá (một dòng và từng dòng của lô).
- **Handling:** Reject «Không thể xoá vì đã có N bản ghi khác sử dụng»; giữ bản ghi; người dùng chỉ còn cách Ngừng sử dụng (R-02-04-13, BR-M02-032/010/011; IN_USE). Xoá hàng loạt: dòng bị chặn giữ nguyên + báo IN_USE ở bảng kết quả, các dòng khác vẫn xoá. Tổng = 0 ⇒ hộp xác nhận M3 rồi xoá thật.
- **Confidence:** ✅ Cert

### 9.10 Sửa hoặc xoá bản ghi không còn
- **Trigger:** hai quản trị viên thao tác cùng bản ghi; bản ghi đã bị xoá; dòng đã chọn ở trang bị xoá trước khi bấm hàng loạt.
- **Detection:** nạp theo Id không thấy.
- **Handling:** Reject «Dữ liệu không tồn tại»; ở thao tác hàng loạt ghi NOT_FOUND vào kết quả dòng đó, các dòng khác vẫn xử lý (F-02-04 bảng Ngoại lệ).
- **Confidence:** ✅ Cert

### 9.11 Có tham chiếu mới giữa lúc đếm và lúc ghi / xoá
- **Trigger:** `Room` / `ReservationRoom` / dòng bảng giá… mới trỏ tới loại phòng ngay sau lần đếm, trước khi Xoá / Ngừng sử dụng / hàng loạt.
- **Detection:** máy chủ đếm lại ngay trước khi ghi, TRONG CHÍNH giao dịch ghi ở mức `Serializable` (A-140 C3, lessons #26): Xoá đơn, Sửa (kể cả Ngừng sử dụng) mở giao dịch `IsolationLevel.Serializable`; Xoá hàng loạt (Atomic) đếm trong `ValidateInTransaction` của bộ chạy lô (giao dịch lô `Serializable`) — KHÔNG đếm ở bước kiểm trước giao dịch.
- **Handling:** nếu lúc đếm lại đã > 0 ⇒ chặn như 9.9 / 9.7. Không có khoá ngoại vật lý (A-60): khoá khoảng của phép đếm giữ tới khi commit nên bản ghi tham chiếu chen vào phải CHỜ (không còn khe hở); hai giao dịch tranh chấp có thể bế tắc ⇒ một bên bị huỷ cả lượt, KHÔNG ghi gì, người dùng làm lại (sửa 2026-12-01 theo A-140 C3).
- **Confidence:** ⚠️ Verify

### 9.12 Loại phòng Ngừng sử dụng trong module khác
- **Trigger:** ô chọn loại phòng khi TẠO MỚI phòng, đơn đặt phòng, bảng giá.
- **Detection:** bản ghi `Status = false`.
- **Handling:** bị ẩn khỏi ô chọn khi tạo mới; vẫn hiển thị đúng ở dữ liệu lịch sử đã gắn nó (R-02-04-14, BR-M02-009). Ô chọn nạp qua API CÓ PHẠM VI do module dùng dựng — module này KHÔNG công bố `categoryData` (§11).
- **Confidence:** ⚠️ Verify `[AI-PROPOSED]` — cách lọc phía module dùng (không phải module này).

### 9.13 Chưa có dữ liệu khởi tạo
- **Trigger:** khách sạn mới tạo, chưa có loại phòng nào.
- **Detection:** danh sách rỗng, chưa lọc.
- **Handling:** KHÔNG có dữ liệu khởi tạo cho `RoomType`; quản trị viên tự tạo (hoặc sao chép từ khách sạn khác ở F-02-15) (R-02-04-19, A-58). Màn hiện «Chưa có loại phòng» + nút «Thêm loại phòng». Không có script nạp.
- **Confidence:** ✅ Cert

### 9.14 Đếm tham chiếu khi bảng tham chiếu chưa có trong mã / CSDL
- **Trigger:** triển khai module này khi một trong 7 bảng chi-doc chưa có model / repository (hoặc bảng vật lý chưa tạo).
- **Detection:** entity-reuse-check; bảng thiếu khi đếm.
- **Handling:** theo luật B2, model + repository của bảng thiếu do module này tạo (chỉ đọc); `Room` do chuỗi Zone #8 tạo trước ⇒ dùng nguyên. Bảng vật lý do script cài đặt của module sở hữu — tạo bảng trước khi bật Xoá / Ngừng sử dụng `[AI-PROPOSED]`. Danh sách bảng tham chiếu logic chưa chốt nơi giữ (QP-5) — tạm theo R-02-04-20 `[NEEDS CONFIRMATION: QP-5]`.
- **Confidence:** ⚠️ Verify

### 9.15 Cỡ trang mặc định 50, tối đa 100
- **Trigger:** mở danh sách; người dùng đổi số dòng / trang.
- **Detection:** tham số PageSize ngoài 1…100.
- **Handling:** mặc định 50 dòng; vượt 100 ⇒ cắt về 100 (R-02-04-17, LF-M02-01, DC-14). Khai ở `model.yaml → root.listStandard.pageSize: { default: 50, max: 100 }` (R83 LS8). Chọn dòng để thao tác hàng loạt chỉ trong trang hiện tại ⇒ tối đa 100 dòng một lô (`batchActions.maxBatchSize: 100`).
- **Confidence:** ✅ Cert

### 9.16 Xuất Excel theo bộ lọc và theo dòng đã chọn
- **Trigger:** bấm `Xuất Excel` (đầu trang) hoặc `Xuất đã chọn` (menu hàng loạt).
- **Detection:** yêu cầu mang bộ lọc / tìm kiếm / sắp xếp đang áp, hoặc danh sách Id đã chọn.
- **Handling:** `Xuất Excel` xuất TOÀN BỘ khớp bộ lọc (không chỉ trang xem), `Xuất đã chọn` xuất đúng các Id; cả hai chỉ trong khách sạn đang mở; cần quyền `Export` (prep-prompt). Trần số dòng đọc là trần của lõi (50.000) — danh mục nhỏ nên không chạm. Không có cột tra cứu (`*Object`) ⇒ chế độ dòng đã chọn không bị cột rỗng (R47.K không áp).
- **Confidence:** ✅ Cert

### 9.17 Nhập Excel
- **Trigger:** `Nhập Excel` → chọn tệp.
- **Detection:** lượt mô phỏng đọc toàn bộ tệp: tiêu đề cột, từng dòng.
- **Handling:** mỗi dòng áp R-02-04-2…8; trùng trong CSDL của khách sạn đó VÀ giữa các dòng trong tệp (không phân biệt hoa thường; dòng sau trùng dòng trước ⇒ lỗi ở dòng sau) ⇒ DUPLICATE; Mã / Tên toàn khoảng trắng ⇒ REQUIRED; vượt độ dài ⇒ LENGTH; Sức chứa ngoài 1–20 ⇒ GUEST_NUMBER_INVALID (trống = 2); Thứ tự trống / ngoài 0–9999 ⇒ ORDER_INVALID; tệp rỗng / sai mẫu / thiếu cột ⇒ IMPORT_FILE_INVALID; chỉ THÊM — dòng có Mã trùng bản ghi sẵn có là LỖI chứ không cập nhật. Lượt mô phỏng không ghi gì.
- **Khung có đi qua được lớp H1 không (prep-prompt điểm 2):** theo ĐỌC MÃ — CÓ: `CatalogImportBase` ghi mỗi dòng qua `IRoomTypeService.Create` (cùng guard, `HotelId` từ ngữ cảnh) và `WithDuplicateCheck` nhận `IEntityBaseRepository<RoomType>` mà `HotelScopedRepository<,>` đã cài; bộ kiểm trùng chạy trên repository CÓ PHẠM VI nên «duy nhất theo khách sạn» tự đúng (chú thích khung «chỉ cho cột UNIQUE TOÀN BẢNG» nói về ràng buộc phụ thuộc ô KHÁC của dòng — ở đây phạm vi lấy từ ngữ cảnh, không từ ô). ⇒ KHÔNG `exclude: [import]`. `[NOT VERIFIED: chưa biên dịch / chạy — bước BE xác nhận bằng test nhập thật; nếu không qua ⇒ chuyển `exclude: [import]` + GAP]`.
- **Confidence:** ✅ Cert (luật dòng) · ⚠️ Verify (đường nhập qua H1; tệp còn dòng lỗi khi xác nhận nhập; giá trị chữ cột Trạng thái — như #3, điều phối chốt)

### 9.18 Ngừng sử dụng hàng loạt
- **Trigger:** chọn ≥ 1 dòng đang Sử dụng → `Đặt Ngừng sử dụng`.
- **Detection:** giao diện gọi 5.9; tổng đếm > 0.
- **Handling:** hiện MỘT hộp xác nhận chung M6 nêu tổng số bản ghi đang tham chiếu và số của từng dòng; Xác nhận ⇒ áp cho MỌI dòng đã chọn — riêng dòng còn phòng đang Sử dụng vẫn bị CHILD_ACTIVE ở bảng kết quả (xem 5.12 bước 2); Từ chối ⇒ không ghi gì. Tổng = 0 ⇒ ghi thẳng. Phương án khác (xác nhận từng dòng, hoặc bỏ qua dòng còn tham chiếu) KHÔNG chọn — mẫu #3.
- **Confidence:** ✅ Cert (nghiệp vụ) · ⚠️ Verify (khung chưa có bước xác nhận cho bật / tắt hàng loạt — phương án gần nhất ở §10; M6 tính cả dòng còn phòng đang Sử dụng vào tổng và nêu «sẽ bị chặn» cho dòng đó — `[điều phối 2026-11-22]`, `_session/decisions.md` #4)

### 9.19 Nhật ký của thao tác hàng loạt
- **Trigger:** `Xoá hàng loạt`, `Đặt Sử dụng`, `Đặt Ngừng sử dụng`.
- **Detection:** nguồn của dòng hàng loạt (prep-prompt «HÀNG LOẠT»; mẫu #3 R-01-04-20): mỗi dòng áp đúng luật như thao tác đơn — kể cả nhật ký.
- **Handling:** bộ thực thi lô của khung ghi ĐÚNG MỘT dòng nhật ký tổng kết cho cả lô và cấm ghi nhật ký từng dòng trong bước xử lý dòng — nên nhật ký từng trường theo từng dòng (A-67) KHÔNG làm được trong khung hiện tại; phương án gần nhất = một dòng tổng kết của lô `[DEVIATION D2 — như #3; điều phối chốt 2026-11-22]`.
- **Confidence:** ⚠️ Verify

### 9.20 Sửa bản ghi người khác vừa đổi (ERR-STATE)
- **Trigger:** hai người cùng mở hộp Sửa cùng một loại phòng; người thứ nhất Lưu (hoặc Đặt Sử dụng / Ngừng sử dụng hàng loạt chạy) trước khi người thứ hai Lưu.
- **Detection:** lệnh Sửa mang `ExpectedUpdatedDate` = mốc `UpdatedDate` (chưa sửa ⇒ `CreatedDate`) lúc mở hộp; máy chủ so theo tick với mốc đang lưu, và `UpdatedDate` là concurrency token nên người khác ghi chen giữa lúc so và lúc lưu cũng bị bắt (A-140 C2).
- **Handling:** Reject ERR-STATE «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại» (trường `ExpectedUpdatedDate`), KHÔNG ghi, KHÔNG nhật ký; giao diện báo câu đó và nạp lại bản mới nhất vào hộp. «Lưu» giữ hộp mở dùng mốc của bản vừa lưu nên lần lưu thứ hai của CHÍNH người dùng không bị chặn. Thiếu mốc ⇒ 400 «Thiếu mốc thời gian…». Bị chọn làm nạn nhân deadlock (1205) ở giao dịch SERIALIZABLE của Sửa / Xoá (Thêm không dùng SERIALIZABLE, nhánh bắt deadlock ở Thêm giữ lại vì vô hại) ⇒ «Dữ liệu vừa được người khác đổi cùng lúc — chưa ghi gì. Hãy tải lại rồi thử lại.», không ghi; hàng loạt: dòng mang mã CONCURRENT_WRITE (deadlock) / ERR-STATE (ghi chen).
- **Khe hàng loạt — ĐÃ ĐÓNG 2026-12-03 (A-145, dev chốt):** Đặt Ngừng sử dụng HÀNG LOẠT vẫn chạy từng dòng (không atomic) nhưng MỖI dòng một giao dịch SERIALIZABLE (PerRow) ĐẾM LẠI phòng đang Sử dụng ngay trước khi ghi ⇒ phòng được bật / thêm chen vào giữa bước kiểm của bộ chạy lô và lúc ghi vẫn bị chặn CHILD_ACTIVE; mốc lô = `CatalogEditStamp.Next(…, ctx.Now)` (luôn tăng). Xoá: người khác sửa / bật-tắt bản ghi giữa lúc nạp và lúc xoá (concurrency token) ⇒ đọc lại: còn ⇒ ERR-STATE (không xoá, giao diện nạp lại), mất ⇒ «Dữ liệu không tồn tại».
- **Confidence:** ✅ Cert (A-140, dev «chốt hết theo đề xuất»; review N1 / N8)

## 10. Notes

- **Nguồn quy tắc:** `F-02-04-loai-phong.md` R-02-04-1…20 (dẫn BR-M02-xxx ở cột nguồn từng dòng §6 / §9) + prep-prompt (dev chốt 2026-11-22) cho Xuất / Nhập Excel, hàng loạt, `GetNextOrder`.
- **Tên module = tên entity = `RoomType`**: không cần `rootEntity` riêng; controller `RoomTypeController` (route `api/main/RoomType`, tên quyền `RoomType/…`); dịch vụ / DTO / lệnh theo entity (`IRoomTypeService`, `RoomTypeDTO`, `CreateRoomTypeCommand`, `EditRoomTypeCommand`, `RoomTypeSearchPagedCommand`, `RoomTypeCountCommand`, `RoomTypeNextOrderDTO`, `RoomTypeReferenceCountDTO`, `RoomTypeBatchReferenceCountDTO`, `RoomTypeImportService`).
- **THEO KHÁCH SẠN (H1, A-83, A-84 — conventions §3):** (1) `RoomType` cài `IHotelScoped`, `RoomTypeRepository` kế thừa `HotelScopedRepository<RoomType, IRoomTypeRepository>`; điểm chặn trung tâm là `OperationalContext` (bộ lọc truy vấn `HotelScope` + `HotelId` làm concurrency token + kiểm lúc lưu) nên đường qua `BatchActionExecutor` / `AddLogAsync` cũng bị chặn; (2) KHÔNG `[CategorySql]` / `ICategoryCacheService` — entity theo khách sạn; (3) dịch vụ KHÔNG tiêm `IPmsDbContext` / gọi `Database()` / `UnitOfWork.SaveEntitiesAsync()`; mọi hàm đếm tham chiếu là hàm của repository tương ứng; (4) KHÔNG `UpdateWhereAsync` / `ExecuteUpdate`: bật / tắt hàng loạt NẠP bản ghi có phạm vi rồi cập nhật THEO DÕI + `SaveChangesAsync`; (5) `HotelId` là trường `serverComputed` (không có trong lệnh); (6) mọi bảng chi-doc CÓ `HotelId` cũng cài `IHotelScoped` + `HotelScopedRepository` (gate); (7) khoá ngoại GHI: module này KHÔNG nhận khoá ngoại tới entity theo khách sạn khác ⇒ không cần `RequireSameHotelAsync`.
- **Code là khoá tự nhiên NHƯNG KHÔNG dùng shorthand `naturalKey: Code`:** vocabulary ép `^[a-z0-9-]+$` và `GetByCode`; F-02-04 KHÔNG đặt luật tập ký tự cho Mã (R-02-04-2), nơi khác tham chiếu theo Id ⇒ không `pattern`, không `GetByCode`.
- **Hai chỉ mục duy nhất THEO `(HotelId, …)`:** khai bằng `model.yaml → root.indexes` (tên `UX_RoomType_HotelId_Code`, `UX_RoomType_HotelId_Name`, khớp DDL — R79) KHÔNG dùng `unique: true` ở trường (sẽ sinh chỉ mục một cột, lệch DDL); kiểm trùng ở dịch vụ khai ở `module.yaml → validation.uniqueFields` (bộ kiểm chạy trên repository có phạm vi). R48: ≥ 2 UNIQUE ⇒ phân biệt Mã / Tên bằng `DuplicateValidator.ValidateFields` pre-check, `catch` chỉ là lưới an toàn.
- **Tên cột `Order`:** trùng từ khoá SQL — DDL viết `[Order]`; EF tự đặt dấu ngoặc. Tên thuộc tính lọc `Order` không được đụng khoá của lõi `SearchPagedCommand` `[NOT VERIFIED — bước BE kiểm khi sinh lệnh]`.
- **Trường lệnh bắt buộc kiểu số:** `GuestNumber` và `Order` là `int` NOT NULL nhưng lệnh Thêm / Sửa phải TỪ CHỐI khi client không gửi (không âm thầm 0): thuộc tính lệnh `int?` + `[Required]` + `[Range]` — cùng cách `Hotel.Status` (module.yaml của #7) `[AI-PROPOSED]`. Mặc định 2 của Sức chứa chỉ là giá trị ĐIỀN SẴN ở giao diện / nhập Excel (R-02-04-7), không phải mặc định ngầm của máy chủ.
- **`GetNextOrder`:** hàm AI thêm, quyền `Index`; không đổi dữ liệu (xem 5.4).
- **Thao tác hàng loạt:** `BatchDelete` theo `ICrudServiceSplit` của lõi (quyền Delete, bắt `ConfirmIrreversible`, `Validate` đếm tham chiếu gom truy vấn theo bảng, dòng còn tham chiếu ⇒ IN_USE); `BatchActivate` / `BatchDeactivate` (quyền Edit) khai ở `model.yaml → root.batchActions.actions` kiểu tuỳ chỉnh (tầng 3) với đột biến `Status` bool — bộ đặt sẵn `Activate / Deactivate` đòi cờ trạng thái enum 2 giá trị (GAP G2, như #3); `BatchDeactivate` thêm `Validate` đếm `Room.Status = 1` ⇒ CHILD_ACTIVE từng dòng (R53.R) + đếm lại trong giao dịch SERIALIZABLE của từng dòng (PerRow, A-145). Không có bước xác nhận trong bộ đặt sẵn ⇒ M6 là hộp `confirm` bespoke (extraScreens, STUB, `trigger: bulk`) gọi `CountReferencesBatch` rồi `BatchDeactivate` (GAP G3, như #3).
- **Nhập Excel:** khung lõi `CatalogImportBase<CreateRoomTypeCommand>` — `Application/Import/RoomTypeImportService.cs` (mỗi lớp một tệp), đăng ký keyed `"RoomType"` (= tên controller); `GetImportSpec()` năm cột Mã · Tên · Sức chứa (`DefaultValue "2"`) · Thứ tự (BẮT BUỘC, không mặc định) · Trạng thái (`DefaultValue "1"`); `BuildImportSpec(dryRun)` gọi `WithDuplicateCheck` cho Code và Name (R85 / RD-76 — không dùng `RD-76-OPTOUT`: phạm vi khách sạn lấy từ repository có phạm vi).
- **Công bố cho module khác (VW):** KHÔNG có `categoryData` / `sqlCache` (H1). Ô chọn loại phòng của Phòng / Đặt phòng / Bảng giá lấy qua API có phạm vi do module đó dựng; giao diện DI giữa các module BE (A-08) KHÔNG nằm trong 4 tệp spec ⇒ `[NEEDS CONFIRMATION: cách công bố loại phòng cho module khác — làm ở lượt module dùng]`.
- **Hàm đếm tham chiếu DC-12:** biết đúng 8 cột của 7 bảng (R-02-04-20); danh sách tham chiếu logic chưa chốt nơi giữ — QP-5 ở `MODULES.md` (tệp `sql-table/_config.json` chưa có khoá cho danh sách) ⇒ tạm theo R-02-04-20 `[NEEDS CONFIRMATION: QP-5]`.
- **Nhật ký:** một dòng `adm.Log` cho mỗi trường đổi, dạng «trường: cũ → mới» (A-67), `DepartmentId` = khách sạn; thêm, sửa, xoá, nhập đều ghi cùng giao dịch (R-02-04-16); thao tác hàng loạt: xem 9.19. KHÔNG phát sự kiện (R-02-04-18); KHÔNG dữ liệu khởi tạo (R-02-04-19).
- **Giờ hệ thống:** ngày kiểm toán lấy từ đồng hồ ứng dụng.
- **Quyền SSO & script SQL:** seed quyền (`RoomType/Index · Edit · Delete · Export` — Detail bỏ, A-145) là việc chạy tay của dev (script khuôn `sso-register-functions.sql`, `@AppCode = hms`); không chạy trên CSDL thật khi chưa duyệt. Không có script nạp dữ liệu.
- **Mẫu Excel xuất:** `Export/RoomType/export.json` do bộ sinh tạo; `export.xlsx` (mẫu có tiêu đề + độ rộng) là tệp dev cung cấp — thiếu thì lõi sinh trang tính trần (R47.G WARN, không chặn).
- **Collation:** đề xuất `Vietnamese_100_CI_AS` (A-60 ◐) ⇒ `[NEEDS CONFIRMATION: dev xác nhận collation — A-60]`.

## 11. CategoryData

- **Enums:** _(không có)_ — `Status` là bit thật, không enum.
- **sqlCache:** _(không có)_ — `RoomType` là bảng THEO KHÁCH SẠN: cache của lõi theo tên kiểu, dùng chung mọi khách sạn nên KHÔNG được `[CategorySql]` / `ICategoryCacheService<RoomType>` (conventions §3 mục 4, A-84). `vocabulary.volume: small` thường ⇒ sqlCache nhưng bị luật H1 loại trừ. Ô chọn loại phòng cho module khác nạp qua API có phạm vi (làm ở module đó). R51 không áp.

## 12. Screen inventory

**6 màn** (đã `[dev duyệt 2026-11-21]` cho M1–M4; M5–M6 thêm theo quyết định dev 2026-11-22 = hộp chuẩn của khung, mẫu #3): 2 màn top-level + 3 hộp xác nhận bespoke (extraScreens, STUB) + hộp Nhập Excel là hộp của LÕI (không khai thành màn) + hộp xoá hàng loạt / kết quả là hộp của LÕI. Feature dựng ở `features/main/room-type` (route FE `room-type`, route BE `api/main/RoomType`). **MÀN RIÊNG trong menu**, KHÔNG phải tab của hộp khách sạn (dev chốt 2026-11-22, điểm 1).

| Màn hình | Loại | Chức năng | API dùng | Quan hệ |
|---|---|---|---|---|
| `RoomTypeList` (M1) | `list` | Danh sách phân trang 50 dòng (tối đa 100); ô chọn dòng đầu tiên (chỉ trang hiện tại); tìm ở tiêu đề cột (Mã, Tên, Sức chứa, Trạng thái); hàng chip trạng thái (Tất cả · Sử dụng · Ngừng sử dụng, kèm số đếm); sắp `Order` tăng dần rồi `Code`; nút trang: `Thêm mới`, `Xuất Excel`, `Nhập Excel`, `Lịch sử`; nút dòng: `Sửa` (bấm đúp dòng cũng mở); menu `Hành động (N)` + `✕ Bỏ chọn`: Xuất đã chọn · Đặt Sử dụng · Đặt Ngừng sử dụng · Xoá hàng loạt (mục phá huỷ CUỐI). Rỗng chưa có dữ liệu: «Chưa có loại phòng» + «Thêm loại phòng»; rỗng do lọc: câu riêng + «Xóa bộ lọc»; lỗi tải: «Thử lại» | SearchPaged, Count, Export, ImportTemplate, Import, BatchDelete, BatchActivate, BatchDeactivate | — |
| `RoomTypeForm` (M2) | `form-dialog` · dual · `md` | Thêm / sửa, 5 ô chia 2 nhóm có tiêu đề: nhóm «Thông tin chính» — Mã* (chữ, ≤ 50), Tên* (chữ, ≤ 200); nhóm «Thiết lập» — Sức chứa* (số nguyên 1–20, nút tăng giảm, điền sẵn 2), Thứ tự* (số nguyên 0–9999, điền sẵn lớn nhất + 1, xoá trắng thì Lưu khoá), Trạng thái (công tắc, bật sẵn). Còn phòng đang Sử dụng mà tắt công tắc ⇒ `g-note` nêu số phòng. Nút: `Lưu` (chính; khoá khi chưa hợp lệ / đang xử lý), `Đóng`, `Xoá` (chỉ khi sửa), biểu tượng hợp lệ. Lỗi hiện dưới đúng ô | GetById, GetNextOrder, Create, Edit, Delete | — |
| `RoomTypeDeleteConfirm` (M3) | `confirm` · `sm` | «Xoá loại phòng [Tên]?» + hậu quả «Loại phòng chưa có phòng, đơn hay bảng giá nào tham chiếu; xoá xong mã và tên dùng lại được»; nút `Xoá` / `Huỷ` — CHỈ hiện khi đếm tham chiếu = 0; còn tham chiếu thì hiện lỗi «Không thể xoá vì đã có N bản ghi khác sử dụng» thay cho hộp này | CountReferences, Delete | mở từ nút `Xoá` của M2 |
| `RoomTypeDeactivateConfirm` (M4) | `confirm` · `md` | Cảnh báo ngừng sử dụng khi còn tham chiếu: «Ngừng sử dụng loại phòng [Tên]?» nêu số bản ghi theo từng bảng; nút `Ngừng sử dụng` / `Huỷ` (F-02-04) — Huỷ giữ hộp sửa. CHỈ hiện khi không còn phòng đang Sử dụng (còn thì chặn ở M2) | CountReferences, Edit | mở khi `Lưu` ở M2 với Trạng thái bật → tắt |
| (M5) Nhập Excel | hộp nhập của LÕI (`GImportDialog`) | Tải tệp mẫu (Mã · Tên · Sức chứa · Thứ tự · Trạng thái) · chọn tệp · bảng kiểm lỗi theo số dòng · nút xác nhận nhập — KHÔNG tự thiết kế; mở bởi nút `Nhập Excel` của M1 | ImportTemplate, Import (khai ở `uses` của M1) | mở từ M1 |
| `RoomTypeDeactivateBulkConfirm` (M6) | `confirm` · `md` | Xác nhận đặt Ngừng sử dụng hàng loạt: MỘT hộp chung nêu tổng số bản ghi đang tham chiếu + số của từng dòng; nút `Xác nhận` / `Từ chối`; Từ chối không ghi gì; chỉ hiện khi tổng > 0 | CountReferencesBatch, BatchDeactivate | mở từ menu hàng loạt của M1 |
| (hộp xoá hàng loạt + kết quả) | hộp của LÕI (`bulkDelete()` / `BulkResultDialog`) | Hộp xác nhận có ô «Tôi hiểu…» + bảng kết quả từng dòng — không tự thiết kế | BatchDelete | mở từ menu hàng loạt của M1 |

**Bố cục form (bằng lời):** form 5 ô ≥ 5 nên luật chia nhóm C30 (SLS 3.4.0) áp dụng: HAI khối `kind: form` có tiêu đề — «Thông tin chính» (2 ô) và «Thiết lập» (3 ô), mỗi ô một hàng như hình phác M2 (dialog-md, một cột); ô có điền sẵn: Sức chứa = 2 (tĩnh), Trạng thái bật; Thứ tự điền sẵn bằng hàm 5.4 (giá trị ĐỘNG — SLS chỉ có `default` tĩnh: GAP G1). `Lịch sử` ở M1 và ở đầu hộp sửa là nút lõi — không khai. Không có ô phụ thuộc, không ô chọn từ danh mục ⇒ KHÔNG nợ UI/UX (dev chốt 2026-11-22, điểm 4; bước 1b bỏ qua).

**Cột lưới M1 (đúng thứ tự):** ô chọn dòng · STT · Thứ tự · Mã (đậm, tìm) · Tên (tìm) · Sức chứa (tìm) · Trạng thái (tìm; chip) · Ngày tạo · Ngày sửa — 8 cột hiện, không ẩn cột nào (F-02-04 M1). F-02-04 M1 viết «Trạng thái (pill có viền)» nhưng điều phối chốt 2026-11-22 (Q7) dùng ICON ⇒ `cell: status, preset: active, find: bool` (biểu tượng ✓ / ✗ — cột bool chuẩn của khung) như BookingStatus #3 (quyết định 12) và Zone #8, để ba module danh mục THEO KHÁCH SẠN giống nhau (DEVIATION D6: «F-02-04 M1 viết pill có viền → dùng icon như #1–#3»).

**Hàng chip trạng thái:** một cột chính = Trạng thái (bit sử dụng / không sử dụng) ⇒ chip CHỌN ĐƠN, kèm số đếm (5.2); các cột còn lại giữ ô lọc cột.

**Danh sách (R83):** Excel mặc định «có» ⇒ KHÔNG khai `exclude` (CÓ Xuất + Nhập — dev chốt 2026-11-22, đảo UI-02-04-3); cỡ trang 50 / 100 ở `pageSize` (9.15).

## 📋 Dev verify checklist

- [x] Mục đích section đúng business intent? (dev đã chốt prep-prompt 2026-11-22)
- [x] Vocabulary shorthand đúng? (audit standard · permission standard + Export · volume small nhưng KHÔNG sqlCache vì theo khách sạn)
- [x] **Nhật ký lô** (9.19): MỘT dòng tổng kết cho cả lô thay vì từng dòng (DEVIATION D2, như #3) — điều phối chấp nhận mặc định 2026-11-22 (Q1)
- [x] **CountReferences / CountReferencesBatch / GetNextOrder** (5.8, 5.9, 5.4): quyền `Index`; máy chủ KHÔNG ép cờ xác nhận ngừng sử dụng (9.8, 9.18) — điều phối chấp nhận mặc định 2026-11-22 (Q2, Q3)
- [x] **RoomMoveHistory** đếm theo HÀNG (một dòng đổi phòng giữa hai phòng cùng loại tính MỘT) (5.8 bước 3) — điều phối chấp nhận mặc định 2026-11-22 (Q4)
- [x] **Nhập Excel** (5.15): như #3 (Thứ tự BẮT BUỘC trong tệp; Sức chứa trống = 2) — điều phối chấp nhận 2026-11-22 (Q5); còn ⚠️ đường nhập qua H1 (9.17) — chạy thật ở bước BE
- [x] **M6** (9.18): tổng M6 CÓ tính cả dòng còn phòng đang Sử dụng + nêu «sẽ bị chặn» (Q6) — `[điều phối 2026-11-22]`, `_session/decisions.md` #4 «đã chốt 2026-11-22»
- [x] **Cột Trạng thái** dùng ICON (`cell: status, preset: active`) như #3 / Zone #8 — điều phối chốt 2026-11-22 (Q7); DEVIATION D6
- [ ] **Trần Thứ tự** (9.5): khi lớn nhất = 9999 hàm trả 9999 — chấp nhận?
- [ ] Edge cases ⚠️ Verify: 9.5, 9.6, 9.8, 9.11, 9.12, 9.14, 9.17, 9.18, 9.19

Đã `status: reviewed` (dev chốt 2026-11-22) → chạy `/analyst Module:RoomType`.
