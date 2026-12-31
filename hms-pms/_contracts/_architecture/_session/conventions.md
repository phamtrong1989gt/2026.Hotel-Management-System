# Quy ước đã chốt — kiến trúc nghiệp vụ PMS (gom từ decisions.md)

> Tệp GOM để agent và phiên mới đọc ~5 KB thay vì tìm trong `decisions.md` (~150 KB). **Mỗi dòng dẫn mã quyết định** (xem hàng đầy đủ: `arch-session-tool get A-nn`). Mâu thuẫn thì `decisions.md` thắng. Đổi quy ước = thêm hàng `A-nn` mới ở `decisions.md` RỒI sửa dòng ở đây. Máy kiểm: `arch-session-tool check` (mã dẫn phải có thật; dòng không dẫn mã bị cảnh báo).
> Nhãn: ✅ dev chốt · ◐ AI đề xuất, chờ dev xác nhận.

## 1. Nguồn và phạm vi
- Bộ SRS ở `hms-pms/doc/` **đọc tại chỗ, không chép** vào `_architecture/`; tệp `03_luong-xuyen-module.md` (~680 KB) chỉ đọc theo mục (A-03, A-07). ✅
- SRS là nguồn nghiệp vụ chính; OQ còn mở chỉ ghi lại, đi tiếp bằng mặc định của SRS, **không chặn** thiết kế (A-06). Điểm chờ thuế / pháp chế / nhà cung cấp hoá đơn / Hotel Link / lõi: gắn `[CẦN XÁC NHẬN: …]` và nhãn ◐ (A-12). ✅
- Phạm vi: 15 module giai đoạn 1 (MOD-01…MOD-15); MOD-16 Hotel Link mở lại, bản đầu ba màn (A-255, thay phần hoãn của A-05). Thứ tự đợt theo SRS (A-14). ✅

## 2. Mã hoá và quyền
- Chức năng `F-<số MOD>-<số Fnn>` giữ nguyên số của SRS; mỗi chức năng một tệp; quy tắc `R-…` ghi `BR-Mxx-nnn` ở cột Nguồn, **không chép nguyên văn** (A-13). ✅
- Mã trạng thái: danh sách phẳng cho cả hệ thống, **có tiền tố đối tượng** (`RR.…`) (A-17). Key = tạo hồ sơ hoặc đổi trạng thái; thao tác hàng loạt là thao tác con, không là key riêng (A-18). ✅
- Quyền đăng ký theo `Controller/Action` ở SSO; luồng phẳng = cấp mọi quyền cho một vai trò quản trị. Mã hành động SRS (`Mxx-Fnn-ĐỘNG_TỪ`) chỉ là cột **truy vết**, không là tên quyền (A-09). ✅
- Tác nhân của PMS và cách đặt mã vai trò: A-16. ✅

## 3. Khách sạn, lõi và liên module
- `HotelId`: KHÔNG do client gửi — suy từ `DepartmentId` của vai trò đang dùng qua `Hotel.DepartmentMappingId` (A-83); backend lọc và **từ chối** bản ghi khách sạn khác (H1 `HotelContext`, repository kế thừa `HotelScopedRepository<T>`); mọi bảng theo khách sạn có `HotelId int NOT NULL`, trừ MOD-01 (A-10, A-60). ✅
- `HotelId` — luật cho MODULE SINH SAU (H1, A-84; ◐): (1) entity có cột `HotelId` cài `IHotelScoped` / `ISharedOrHotelScoped`, repository kế thừa `HotelScopedRepository<,>`; điểm chặn trung tâm là `OperationalContext` (bộ lọc truy vấn + `HotelId` làm concurrency token + kiểm lúc lưu) nên đường không qua repository (`BatchActionExecutor`, `AddLogAsync`) cũng bị chặn; (2) **khoá ngoại tới entity theo khách sạn PHẢI kiểm cùng khách sạn** trước khi lưu (không có khoá ngoại vật lý) bằng `await repo.RequireSameHotelAsync(id)` (KHUYẾN NGHỊ — NÉM: khác khách sạn ⇒ 403, không tồn tại ⇒ `HotelReferenceNotFoundException`) hoặc `if (!await repo.ExistsInSameHotelAsync(id))` (trả `bool`; khác khách sạn vẫn ném 403; gate CHẶN gọi nó như câu lệnh trần — bỏ kết quả); (3) hàm THEO ID (`GetById` / `Find` / `Exists` / `GetByIds`) ⇒ 403 cho bản ghi khách sạn khác, truy vấn THEO ĐIỀU KIỆN ⇒ lọc (không thấy); (4) entity theo khách sạn KHÔNG được `[CategorySql]` / `ICategoryCacheService<T>` (cache lõi theo tên kiểu, dùng chung mọi khách sạn) — nạp ô chọn qua API có phạm vi; (5) dịch vụ không tiêm `IPmsDbContext` / gọi `Database()` / `UnitOfWork.SaveEntitiesAsync()`; đọc chéo khách sạn chỉ qua `GetAllFromHotelAsync`. `UpdateWhereAsync` bị CHẶN trên repository có phạm vi (R55 unlink / archive / cascade-soft, R88 khoá hàng cha: NẠP bản ghi có phạm vi rồi cập nhật THEO DÕI + `SaveChangesAsync`, KHÔNG `ExecuteUpdate`) — **chờ dev quyết** có cho `UpdateWhereAsync` có phạm vi không (A-84 vòng bốn mục 4). Gate `HotelScopeArchitectureTests` canh các điểm trên (kể cả `ExistsInSameHotelAsync` bỏ kết quả, dịch vụ / controller đi vòng repository). ◐
- `HotelId` — GHI HẸP cho khách sạn MỚI (H1b, mở rộng A-84; 2026-11-22; dev chốt «bổ sung đường ghi hẹp vào H1», không nới bộ lọc; `[A-86 ◐ — dev xác nhận phần gia cố]`; mở rộng A-95, dev chốt 2026-11-26): chỉ TRONG giao dịch K77 «Thêm khách sạn», ghi bản ghi mang `HotelId` = khách sạn VỪA TẠO bằng `ICrossHotelWriteRepository<T>.AddForNewHotelAsync(hotel, entity)` — đúng HAI người gọi, ràng THEO CẶP: `HotelService` (#7) → `TaxAndServiceCharge` / `Warehouse`; `NightAuditHotelCreatedHandler` (#24, bên nhận EV-18) → `TimeSystem` (A-95). MỘT giao dịch, chỉ INSERT, chỉ Id khách sạn vừa INSERT trong chính giao dịch / request đó, `Hotel` cài `IHotelRoot`; mẫu dùng + điều không được làm: README module PMS, mục «GHI HẸP cho khách sạn MỚI» (gate canh người gọi, đích và cặp; thêm nữa là quyết định mới). ◐
- Khách sạn ↔ `Department` của lõi: `Hotel.Code` = mã đơn vị; **nối bằng `Hotel.DepartmentMappingId` = `adm.Department.Id`** (không khoá ngoại sang lõi; A-83 thay nối bằng mã); đơn vị tạo ở lõi trước, K77 chọn và kiểm; PMS không ghi lõi; giai đoạn 1 không ép phân quyền theo khách sạn (A-56, A-57). ✅
- Quốc tịch và đơn vị do SSO đồng bộ; PMS **không** có bảng `Nationality`, F-01-01 chỉ xem (A-58). Khách trong nước = quốc tịch có `IsMainCurrency` (A-15, đã thay A-11). ✅
- Sự kiện bất đồng bộ (EV) dùng **outbox dùng chung ở lõi** (dev làm); PMS không tự dựng `EventOutbox` / `EventInbox`, hai bảng này **chờ** (A-55, A-61). ✅
- Liên module giữ luật B3, trừ điểm hợp đồng VW, CMD, GATE, EV: interface do module tầng thấp công bố, gọi qua DI (A-08). ✅

## 4. Bảng và DDL
- Schema `dbo`; `Id int IDENTITY`; `Status bit`; **không khoá ngoại vật lý** (A-60). ✅
- Bốn cột kiểm toán AUD4: `CreatedDate datetime2 NOT NULL`, `CreatedUser int NOT NULL`, `UpdatedDate datetime2 NULL`, `UpdatedUser int NULL`; **dữ liệu nạp ghi `CreatedUser = 0`** (= Hệ thống) (A-59). ✅
- Chỉ mục duy nhất theo SRS là chỉ mục thường, **không lọc theo `Status`**; tên ràng buộc `PK_` `UX_` `IX_` `DF_` `CK_`; thêm `CHECK` "không rỗng, đã bỏ khoảng trắng" cho `Code`, `Name` (A-60). ✅
- Kiểu và độ dài lấy từ bảng Trường dữ liệu của SRS; chỗ SRS không nêu thì ghi ◐ + `[CẦN XÁC NHẬN]`, không đoán (A-60). ✅
- Dữ liệu khởi tạo nằm cuối tệp bảng; nâng cấp về sau là script riêng ở GĐ 6 (A-60). ✅
- **Tệp bảng độc lập nhau:** mỗi tệp chỉ ghi vào CHÍNH bảng của nó, kể cả seed; dòng `SeedLedger` nằm ở `SeedLedger.sql` (A-64). ◐
- Collation đề xuất `Vietnamese_100_CI_AS` (khớp BR-M01-004, BR-M01-050); CSDL thật phải dùng collation không phân biệt hoa thường — dev xác nhận (A-60). ◐
- Bảng nền tảng `CommandRequest`, `BatchOperation`, `BatchOperationItem`, `ContractVersion`: tên cột chốt thật khi một module dùng (A-61, A-63). ✅

## 5. Nhật ký, ngày và hiển thị
- Nhật ký đổi giá trị từng trường ghi vào `adm.Log` của lõi, **một dòng mỗi trường** ("trường: cũ → mới"), `DepartmentId` = khách sạn; không thêm bảng `AuditLog`, không sửa lõi (A-67). ✅
- Ngày hệ thống là **dữ liệu** (`TimeSystem`), không là trạng thái (A-26). ✅
- Đọc ngày hệ thống: module khác đọc qua VW-01 `ITimeSystemView` (F-11-01 R-11-01-18; A-08). Ngoại lệ tạm: `RoomBlockService` (#12) và `ServiceService` (#15) còn đọc thẳng `ITimeSystemRepository`, chuyển bằng `/vibe` sau (A-96). ✅
- Nhãn sơ đồ phòng (trống, đang ở, đã đặt…) là quy tắc hiển thị, **không có mã trạng thái** (A-45). ✅

## 6. Mặc định ◐ của AI đang áp, chờ dev (chưa phải quyết định)
- Bộ quy ước chung C1–C15 và M1–M5 của đợt soát chéo (mã lỗi `NO_SYSTEM_DATE`, `CA_CHUA_MO`, `CA_CHO_DUYET`…; DC-12 đếm qua danh sách tham chiếu logic; ai là `CreatedUser` của dữ liệu do ứng dụng tạo; bộ điểm chung giao diện báo cáo MOD-15…): xem hàng Q-73 mục (1) và A-77. ◐
- Cột dữ liệu cá nhân chỉ ghi "Tên trường: đã đổi" vào nhật ký, bí mật nhà cung cấp không vào nhật ký: Q-62, Q-71, Q-72. ◐
- Giao diện của 127 tệp là **đề xuất** chờ dev duyệt (đợt 1 đã duyệt ở A-67; đợt 2 đến 5: Q-60…Q-71). ◐

## 7. Giữ tài liệu khớp mã: quyết định của module, key đã bỏ, sổ nợ
- **Quyết định của module mà đổi một quy tắc của `_architecture` thì CÙNG LƯỢT phải sửa tệp chức năng `features/F-*.md` (quy tắc `R-…`, bảng lỗi, mục Giao diện) và tệp luồng `16_NEW_BusinessFlow.md`** (key, trạng thái, quyền), ghi ngay tại chỗ sửa số quyết định, ví dụ «ĐỔI 2026-12-11, Folio #68». Chưa sửa được thì ghi một mục ở sổ nợ của module đó; không để hai nơi nói ngược nhau (A-238). ✅
- Quyết định của module bị thay HẲN: chuyển chữ gốc sang `decisions-archive.md` cạnh đó, để lại một dòng cùng số với trạng thái `**thay bởi #n**`. Bị thay MỘT PHẦN: để nguyên chữ, thêm dòng vào bảng «Bị thay một phần» của tệp lưu. Không đổi số, không dùng lại số (A-238). ✅
- Key của tệp luồng đã bỏ (ví dụ K18): GIỮ hàng để số key liên tục (`check-flow-keys` đòi), chữ gạch ngang + «ĐÃ BỎ ngày, quyết định nào», quyền `—`, tình trạng `hoan`; gỡ khỏi sơ đồ và khỏi số đếm «đang dùng» (A-238). ✅
- Dấu ở sổ nợ `_session/backlog.md`: `[ ]` còn mở · `[x]` xong, kèm bằng chứng · `[→]` theo dõi ở nơi khác, dòng phải ghi nơi đó (sổ của module chủ, hoặc nhóm trong `_plan/de-nghi-loi.md`). Một việc chỉ mở ở MỘT nơi; đề nghị gửi lõi chỉ đếm ở `_plan/de-nghi-loi.md` (A-238). ✅
