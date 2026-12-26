---
module: Room
modulePrefix: App
dataContext: B
version: 1
bmad_artifact: PRD
format_version: 1
generated: 2026-11-22
generator: /spec-prep (pt-dev, gen-module #11)
status: reviewed
---

# PRD — Room (Phòng) — MOD-02 · F-02-05 (Quản trị viên)

> Đầu vào: `prep-prompt.md` «DEV CHỐT 2026-11-22» (THẮNG prompt module và mục Giao diện cũ) · `_architecture/features/F-02-05-phong.md` (R-02-05-1…45 — KHÔNG chép lại, trích mã) · decisions **A-90** (phạm vi BỘ SINH của #11) · DDL `sql-table/Room.sql` + bảng tham chiếu.
> Ba thư mục spec / ba controller trong MỘT lượt: **Room** (file này) · **RoomConnection** (F-02-07) · **RoomAdvancedNote** (F-02-08) — R35 (> 25 endpoint là lỗi) và quyền tách theo tác nhân. FE là MỘT màn `room`; hai khối con nằm trong hộp Sửa.
> Điều AI suy thêm gắn `[AI-PROPOSED]`; điều nguồn chưa chốt gắn `[NEEDS CONFIRMATION]`.

## 0. Executive Summary
- **Mục đích:** danh mục phòng vật lý của MỘT khách sạn — thêm lẻ, Tạo theo dải (Xem trước + Tạo), Nhập / Xuất Excel, sửa (khu vực · tầng · loại phòng · mã · thứ tự · trạng thái), xoá khi chưa có tham chiếu, ba thao tác hàng loạt (Đổi loại phòng · Gán ghi chú · Ngừng sử dụng).
- **Độ phức tạp:** Complex — 22 endpoint, cổng GATE-08, EV-31, đếm tham chiếu DC-12 ở tám bảng, Tạo theo dải, Nhập Excel, hàng loạt.
- **Rủi ro chính:** (1) ~~cổng GATE-08 chưa có bên đăng ký thật~~ — SỬA 2026-12-26: bản THẬT `ReservationRoomChangeGate` (MOD-06, R-06-03-18) đã đăng ký từ 2026-12-09; bản «cho qua» chỉ còn dùng ở test; (2) đổi loại / ngừng sử dụng / xoá phòng làm GIẢM phòng bán ⇒ phải đi qua cổng kiểm tồn theo loại phòng dưới khoá tồn của khách sạn (R-02-05-10, R-02-05-14, R-02-05-37; dev 2026-12-26 «ok làm theo mặc định»); (3) outbox sự kiện chờ A-55 — EV-31 hiện chỉ ghi log.

## 1. Mục đích
Màn `room` (menu «Phòng», nhóm «Cấu hình khách sạn»): lưới phòng lọc theo khu vực · tầng · loại phòng · trạng thái, tìm theo mã, sắp theo thứ tự rồi mã (R-02-05-19). Hộp Thêm / Sửa có ô Tầng phụ thuộc Khu vực; hộp Sửa nhúng hai khối con. Phòng thuộc khách sạn của vai trò (A-83); mọi khoá ngoại cùng khách sạn.

## 2. Schema (tóm tắt — DDL ở `sql-table/Room.sql`)
`Room(Id, HotelId, ZoneId, FloorId, RoomTypeId, Code nvarchar(50), HousekeepingStatus, HousekeepingNote, HousekeepingUpdatedAt, Order 0..9999, Status, CreatedDate/User, UpdatedDate/User)`; duy nhất `(HotelId, Code)` KHÔNG lọc Status (R-02-05-3); KHÔNG cột `Name`. Ba cột buồng phòng do MOD-05 ghi — MOD-02 chỉ đặt `Dirty` khi tạo, chỉ hiện (R-02-05-7). Model + EF + `IRoomRepository` ĐÃ CÓ (Zone #8): dùng nguyên, chỉ THÊM `CountByStatusAsync` · `GetMaxOrderByFloorAsync`.
Model + EF + repository TẠO MỚI ở #11: `RoomConnection` (sở hữu — module RoomConnection) và ba bảng chi-doc `ReservationRoomPrice` · `RoomBlock` · `StayDeclaration` (chỉ để ĐẾM theo `RoomId`, DC-12; KHÔNG controller / dịch vụ / DTO). KHÔNG tạo `BatchOperation` · `BatchOperationItem` · `CommandRequest`.

## 5. Functions / Endpoints (22 action)
| Action | Quyền | Luật |
|---|---|---|
| SearchPaged · Count · GetById | Index | R-02-05-19; GetById KHÔNG đếm tham chiếu (ô Mã luôn khoá — R-02-05-13; dev 2026-12-09 bỏ `ReferenceCount` khỏi RoomDTO) |
| GetNextOrder | Index | R-02-05-8 (lớn nhất cùng tầng + 1; 9999 trần) |
| SearchZones · SearchFloors · SearchRoomTypes · SearchAdvancedNotes | Index | ô chọn có phạm vi (R-02-05-5, R-02-05-38; ghi chú theo khách sạn — A-97); Tầng phụ thuộc Khu vực |
| CountReferences · CountReferencesBatch | Index | R-02-05-14/15, DC-12, recipe B24 |
| CheckGate | Edit | R-02-05-11/36 — xem trước GATE-08, không ghi |
| Create | Edit | R-02-05-2…8, 16 (EV-31 THEM_PHONG) |
| Edit | Edit | R-02-05-5, 9…13, 16…18 |
| Delete | Delete | R-02-05-14, 16/18 |
| PreviewRange · CreateRange | Edit | R-02-05-21…27 |
| BatchChangeRoomType · BatchAssignNote · BatchDeactivate | Edit | R-02-05-36/38/39 (A-90 mục 2) |
| Export | Export | A-90 mục 6; cột tra cứu qua `IExportRowsEnricher` (lessons #11) |
| ImportTemplate · Import | Edit | A-90 mục 5; R-02-05-23/25/28/29 |

## 6. Validation / 9. Edge cases
- **Mã:** trim, bắt buộc, ≤ 50; trùng THEO KHÁCH SẠN không phân biệt hoa thường kể cả phòng Ngừng sử dụng ⇒ lỗi dưới ô Mã «Mã phòng 'X' đã tồn tại» (R-02-05-3/4); mã phòng đã xoá thật dùng lại được. **Thứ tự:** 0..9999 «Thứ tự phải là số nguyên từ 0 đến 9999».
- **Khoá ngoại (R-02-05-5):** khác khách sạn ⇒ 403; không tồn tại ⇒ lỗi dưới ô; khu vực phải loại Hotel; tầng phải THUỘC khu vực («Tầng không thuộc khu vực đã chọn»); cha ĐỔI sang phải đang Sử dụng («Khu vực / Tầng / Loại phòng X đã ngừng sử dụng»). Đổi Khu vực ⇒ chọn lại Tầng. Đổi khu vực / tầng KHÔNG qua cổng, KHÔNG phát EV-31 (R-02-05-9/18).
- **Bật lại (R-02-05-12):** khu vực + tầng + loại phòng đang Sử dụng, đọc lại TRONG giao dịch ghi — «Hãy dùng lại [khu vực / tầng / loại phòng] [Mã] trước» dưới ô Trạng thái; không qua cổng. **Khoảng hở cũ ĐÃ ĐÓNG (review Room 2026-12-02, decisions #28):** Thêm, Sửa (đổi cha / bật lại), Tạo theo dải (từng phòng) đọc lại Status cha TRONG giao dịch SERIALIZABLE — cha ngừng chen vào giữa phải chờ rồi bị bản đọc lại chặn, hoặc bị chọn làm nạn nhân bế tắc 1205 ⇒ ConcurrentWrite «Dữ liệu vừa được người khác đổi cùng lúc…». **Còn lại:** lô hàng loạt (Đổi loại) đọc lại loại phòng đích trong giao dịch SERIALIZABLE của TỪNG phòng (dòng PARENT_INACTIVE), CHƯA bắt Serializable cho CẢ lô (dev chốt).
- **Khoá lạc quan / ERR-STATE (A-140 C2, review Room 2026-12-02):** lệnh Sửa mang `ExpectedUpdatedDate` ([Required], = `UpdatedDate ?? CreatedDate` lúc mở hộp); thiếu ⇒ «Thiếu mốc thời gian của bản ghi…»; lệch (sửa / ngừng sử dụng hàng loạt / đổi loại hàng loạt của người khác sau lúc mở) ⇒ ERR-STATE «Dữ liệu đã được người khác thay đổi — hãy tải lại rồi làm lại» (Field = `ExpectedUpdatedDate`), KHÔNG ghi; `UpdatedDate` là concurrency token ⇒ ghi chen sau bước so mốc: hàng còn ⇒ ERR-STATE, hàng mất ⇒ «Dữ liệu không tồn tại». Mốc mới luôn tăng (`CatalogEditStamp.Next`, cả ba lô). FE gửi `withEditStamp`, gặp ERR-STATE thì nạp lại bản ghi và giữ hộp. Cột buồng phòng (MOD-05) KHÔNG đụng `UpdatedDate` nên không va chạm với khoá này.
- **Thêm không nhận Status (decisions #29, chốt 2026-12-02; R-02-05-7):** phòng mới LUÔN Sử dụng — hộp Thêm ẩn công tắc Trạng thái, lệnh Thêm không có `Status` (JSON gửi `status` bị bỏ qua); phòng Ngừng sử dụng chỉ có qua Sửa / hàng loạt.
- **GATE-08 (R-02-05-10/11/36):** Sửa khi đổi loại / tắt: Chặn ⇒ không ghi, lỗi dưới ô RoomTypeId / Status với thông điệp bên đăng ký; Cảnh báo (đơn Booked giữ phòng, gộp theo đơn) + `ConfirmWarnings` ≠ true ⇒ không ghi, lỗi dưới ô ConfirmWarnings; cổng ném lỗi / trả null ⇒ MỌI phòng Chặn «Không kiểm tra được phòng này; hãy thử lại». Hàng loạt: cổng chạy MỘT lần cho phòng thực sự đổi; Chặn ⇒ dòng lỗi `GATE_BLOCKED` / `GATE_UNAVAILABLE`, Cảnh báo ⇒ vẫn chạy (xác nhận MỘT lần). ~~Bản mặc định cho qua (A-90 mục 4).~~ SỬA 2026-12-26 (đề bài «tồn phòng»; R-02-05-10, R-02-05-14, R-02-05-37, R-06-03-18 mục d): (a) bản THẬT của MOD-06 kiểm thêm TỒN THEO LOẠI PHÒNG bằng hàm chung `IReservationAvailability.CheckSupplyCutAsync` — ngừng sử dụng / đổi loại / xoá làm loại phòng thiếu chỗ cho đơn đã đặt ⇒ Chặn MỌI phòng của loại đó trong tập, câu «Loại phòng [tên loại] không còn đủ phòng cho các đơn đã đặt: thiếu [n] phòng từ ngày [dd/MM/yyyy]» (`GATE_BLOCKED`); ca «đơn đặt loại B xếp ở phòng loại A»: ngừng sử dụng / xoá phòng A làm đơn rơi về loại ĐÃ ĐẶT B nên loại B thiếu cũng chặn phòng A đó (đổi loại thì đơn đi theo phòng — không xét); (b) Sửa khi đổi loại / tắt Trạng thái lấy khoá tồn của khách sạn + khoá độc quyền hàng `Room` (`IRoomStockLock`: ngày hệ thống chia sẻ → khoá tồn → `Room`, cùng thứ tự với Đặt phòng) ĐẦU giao dịch, TRƯỚC khi chạy cổng; chỉ đổi Thứ tự / khu vực / tầng / bật lại ⇒ KHÔNG khoá; (c) Xoá phòng ĐANG Sử dụng: khoá đầu giao dịch, sau khi đếm tham chiếu = 0 chạy cổng (`Deactivate`) — Chặn ⇒ không xoá, giữ bản ghi; phòng đã Ngừng ⇒ không khoá, không cổng; (d) hàng loạt Đổi loại / Ngừng sử dụng: bước xem trước cả tập chặn MỌI phòng của loại thiếu, rồi trong giao dịch của TỪNG phòng: khoá → chạy LẠI cổng cho phòng đó → ghi (Ngừng sử dụng hàng loạt nay bọc giao dịch từng phòng); (e) chờ khoá quá hạn ⇒ lệnh đơn «Hệ thống đang đóng ngày, thử lại sau ít phút.» (`ERR-BUSY`), dòng lô ⇒ dòng Lỗi `ERR-BUSY`, phòng khác chạy tiếp; giao dịch bị CSDL huỷ khi lấy khoá ⇒ như bế tắc (ConcurrentWrite).
- **Ô Mã bất biến (R-02-05-13, dev 2026-12-09):** Mã gửi lên khác mã đang lưu ⇒ CODE_IMMUTABLE «Mã không đổi được sau khi tạo» dưới ô Code, kể cả phòng chưa có tham chiếu (thay luật cũ CODE_LOCKED «khoá khi đã dùng»; không còn đếm khi đổi Mã). **Xoá (R-02-05-14):** đếm 8 bảng + xoá trong MỘT giao dịch SERIALIZABLE (bế tắc ⇒ ConcurrentWrite); DC-12 > 0 ⇒ IN_USE «Không thể xoá vì đã có N bản ghi khác sử dụng»; = 0 ⇒ xoá thật cùng dòng RoomConnection / RoomAdvancedNote. Phòng thông nhau thêm chen với xoá phòng: rủi ro thấp, chấp nhận (decisions #10). DC-12 đếm 8 bảng (ReservationRoom · ReservationRoomPrice · RoomMoveHistory (From + To, một hàng một lần) · StayDeclaration · RoomBlock · Transaction · Complaint · BatchOperationItem (CHỈ dòng của lô Buồng phòng — OperationType bắt đầu «HousekeepingStatus.», TargetId = Id phòng; phiếu 2026-12-09, dev duyệt Hướng A)); KHÔNG đếm hai bảng nối.
- **Cảnh báo Ngừng sử dụng (R-02-05-15):** DC-12 > 0 ⇒ hộp cảnh báo nêu số theo bảng (đơn lẻ: `CountReferences`; hàng loạt: `CountReferencesBatch` + MỘT hộp B24) — bước của GIAO DIỆN, máy chủ không ép cờ xác nhận [AI-PROPOSED]; riêng cảnh báo mềm GATE-08 thì MÁY CHỦ ép (`ConfirmWarnings`).
- **Tạo theo dải (R-02-05-21…27):** mã = tiền tố (≤ 40) + (số bắt đầu + k × bước) đệm số 0 tới đủ số chữ số; số lượng 1–1000 (RANGE_TOO_LARGE «Tối đa 1000 phòng mỗi lần»); Order phòng thứ k = lớn nhất cùng tầng + 1 + k (không phụ thuộc dòng Bỏ qua [AI-PROPOSED]); Bỏ qua = mã đã có (kể cả Ngừng sử dụng, không phân biệt hoa thường) hoặc trùng trong dải; Chặn = cha sai / mã > 50 / Order > 9999. Có Chặn ⇒ không tạo phòng nào; mỗi phòng một giao dịch; lô con CF-11 = hằng 50.
- **Nhập Excel (A-90 mục 5):** cột Code · ZoneCode · FloorCode · RoomTypeCode · Order, ≤ 1000 dòng; quyền Edit; Order trống ⇒ tự tăng theo tầng, vượt 9999 ⇒ lỗi dòng. Tiêu đề cột của tệp mẫu dùng chữ tiếng Việt như Service / Zone (DEVIATION D6).
- **Hàng loạt (A-90 mục 2):** CHỈ Đổi loại phòng · Gán ghi chú · Ngừng sử dụng; tối đa 100 phòng một lô (= cỡ trang); mỗi phòng một giao dịch; phòng lỗi không hoàn lại phòng khác; nhật ký lô = MỘT dòng tổng kết. Gán ghi chú: phòng đã có ⇒ Bỏ qua «Đã gắn ghi chú này» (R-02-05-38; gắn lẻ ở F-02-08 dùng «Phòng đã có ghi chú này»). Đổi loại và Gán ghi chú: mỗi phòng MỘT giao dịch SERIALIZABLE đọc lại cha / ghi chú (Gán ghi chú: còn, cùng khách sạn, đang Sử dụng + cặp trùng — decisions #32) ngay trước khi ghi; ghi chú bị xoá / Ngừng giữa lô ⇒ dòng đó lỗi NOTE_INACTIVE, không dòng nối mồ côi; bế tắc ⇒ dòng CONCURRENT_WRITE.
- **Ghi chú nâng cao theo khách sạn (A-97, 2026-11-26; R-02-05-38):** ô chọn chỉ nhãn đang Sử dụng của khách sạn đang mở; máy chủ kiểm nhãn cùng khách sạn với các phòng TRƯỚC khi chạy lô — nhãn của khách sạn khác ⇒ từ chối CẢ thao tác (403), không ghi dòng nào; nhãn không còn ⇒ «Ghi chú không tồn tại» dưới ô.
- **Không làm ở #11:** R-02-05-31…37, 41, 42 (khung lô DC-13, `RequestId`, Thử lại, `ERR-DAY`, EV-26, `ERR-BUSY`); R-02-05-40 (khoá phòng hàng loạt → #12 RoomBlock — ĐÃ có trên FE: nút «Khoá phòng» ở menu dòng và thanh hàng loạt, quyền riêng của controller RoomBlock, decisions #3); xoá hàng loạt / bật lại hàng loạt (R-02-05-43, OQ-M02-046).

## 7. Permission matrix
`Room/Index · Edit · Delete · Export` (mỗi action ĐÚNG MỘT quyền — R67/R73; `Detail` ĐÃ BỎ 2026-12-03 — A-145: không endpoint dùng, khối «Gỡ Detail thừa» cuối script cho CSDL đã chạy bản cũ; Nhập Excel dùng `Edit` — khung không có quyền Import riêng như Zone). Script `scripts/sql/2026-11-22_sso-073_room.sql` (dev tự chạy): menu «Phòng» thứ tự 5 icon `meeting_room`; RoomConnection / RoomAdvancedNote đăng ký chức năng ẨN (IsShow = 0). Quản trị viên dùng Room; Quản lý khách sạn dùng hai controller con (A-90 mục 1).

## 10. Notes
Nhật ký: lõi ghi `adm.Log` MỘT dòng mỗi trường đổi cùng giao dịch (A-67); chữ nhật ký dùng `ChangeLogText`. Cỡ trang / cột sắp dùng `ListStandard`. Dịch vụ KHÔNG `UpdateWhereAsync` / `ExecuteUpdate`, KHÔNG `IPmsDbContext`. EV-31 qua `IEventPublisher` (H3). Cột buồng phòng chỉ hiện.

## 11. CategoryData
Chỉ enum `EHousekeepingStatus` → key `HousekeepingStatuses` (`[CategoryEnum]`). KHÔNG sqlCache (entity theo khách sạn).

## 12. Screen inventory
| Màn | Loại | uses |
|---|---|---|
| RoomList (M1; ô lọc Khu vực / Tầng / Loại phòng gửi `activeOnly=false`) | list + hàng chip + Xuất / Nhập Excel + hàng loạt | SearchPaged · Count · SearchZones · SearchFloors · SearchRoomTypes · SearchAdvancedNotes · CountReferencesBatch · CheckGate · Export · ImportTemplate · Import · BatchChangeRoomType · BatchAssignNote · BatchDeactivate |
| RoomForm (M2) | form-dialog·dual `dialog-lg` (+ hai khối con RoomConnection / RoomAdvancedNote) | GetById · GetNextOrder · SearchZones · SearchFloors · SearchRoomTypes · CheckGate · Create · Edit · Delete |
| RoomRangeForm (M3) | form-dialog nhiều bước | SearchZones · SearchFloors · SearchRoomTypes · PreviewRange · CreateRange |
| M4a/b/c, M2a/b | confirm (extraScreens) | hàng loạt Đổi loại / Gán ghi chú / Ngừng sử dụng (B24); Xoá; Ngừng sử dụng khi sửa (cảnh báo DC-12 + GATE-08) |

UI/UX của M2 (lưới con + ô Tầng phụ thuộc) và M3 (nhiều bước) **HOÃN** — nợ `ui-debt.md`; sinh bản cơ bản theo `ux/kinds`, không CSS riêng.

## 📋 Dev verify checklist
- [ ] Chạy `scripts/sql/2026-11-22_sso-073_room.sql` (DryRun trước) rồi cấp quyền cho vai trò.
- [ ] Tạo phòng thủ → Sửa đổi loại / tắt Trạng thái → thấy đúng cổng (mặc định cho qua).
- [ ] Tạo theo dải: Xem trước đủ Hợp lệ / Bỏ qua / Chặn; Tạo ghi đúng.
- [ ] Nhập Excel chạy thử rồi nhập; Xuất Excel đủ tên khu vực / tầng / loại phòng.
