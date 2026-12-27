# Backlog — Floor

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [x] BE `FloorService` / `FloorController` / lệnh / DTO / test + hàm `IRoomRepository.CountByFloorAsync` + script SSO `sso-070` (bước `/gen-module 09` 3b) · VIBE · BE
- [x] FE `features/main/floor` — màn danh sách + hộp Thêm/Sửa + hộp xác nhận M3/M4/M6 (bước `/fe-developer` của `/gen-module 09`) · VIBE · FE
- [ ] Lối «Ngừng sử dụng các phòng của tầng» (R-02-03-12; nút ở hộp Sửa + menu dòng, chuyển sang màn Phòng đã lọc khu vực + tầng, chọn sẵn phòng đang Sử dụng, tự chia lô) làm ở phần 2 cùng #11 Phòng · VIBE · BE+FE
- [→] Tab «Tầng» nhúng trong hộp khách sạn (UI-02-03-7) làm ở phần 2 của Hotel #7 · VIBE · FE ⟶ theo dõi ở sổ Hotel, mục F-02-14 + F-02-15 (hộp khách sạn nay một thân, không tab; chờ dev quyết có còn làm không).
- [x] API CÓ PHẠM VI nạp ô chọn tầng cho module Phòng (giữ cả Ngừng sử dụng cho dữ liệu lịch sử; ẩn khi tạo mới — R-02-03-15) — làm ở module Phòng #11 · VIBE · BE ⟶ ĐÓNG 2026-12-27 (A-238): ô chọn có phạm vi khách sạn đã có ở module Phòng (`RoomService.Read.cs`: `SearchFloors`, `SearchRoomTypes`).
- [x] Danh sách tham chiếu logic DC-12 chưa chốt nơi giữ (QP-5): `FloorReferenceCounts` hard-code MỘT cột (`Room.FloorId`); thêm bảng tham chiếu mới là thêm MỘT dòng · SPEC · BE ⟶ ĐÓNG 2026-12-27 (A-238 mục 3): vẫn khai tại chỗ nhưng nay có test canh `Architecture/CatalogReferenceColumnsTests.cs` — cột mới trỏ về danh mục mà quên khai thì test đỏ.
- [ ] Lõi đã có: lọc chọn NHIỀU theo API ở cột danh sách (7.2.0) và trùng Tên theo cột cha (`compositeUnique`). Việc của PMS: chuyển cột «Khu vực» sang chọn nhiều; theo dõi ca tranh chấp hàng cha khi ghi con (A-85, chưa có bằng chứng lỗi). Còn thiếu ở lõi: `default` động và ghi chú có điều kiện ở khoá `field` — nhóm 12 ở `_contracts/_plan/de-nghi-loi.md` · VIBE + LÕI
- [ ] **XEM BẰNG MẮT** — còn hộp xác nhận xoá / ngừng sử dụng (M3 / M4 / M6). Danh sách và hộp Thêm đã mở thật 25/12/2026 (`.local/review-20261225/snap/d-buong-phong/tang*.jpg`) · VIBE · FE
- [ ] **Chờ dev chọn:** nhãn nút hộp M4 chưa thống nhất giữa các module (Zone / ServiceType «Xác nhận / Từ chối» ↔ Floor / RoomType «Ngừng sử dụng / Huỷ») — chọn MỘT rồi sửa các module lệch · SPEC · FE
- [ ] **Sửa chữ spec:** câu báo trùng Mã / Tên là câu CỦA LÕI («{nhãn} 'X' đã tồn tại», khoá trường `Code` / `Name`) — sửa PRD / tệp chức năng cho khớp thay vì câu rút gọn · SPEC · spec
- [ ] **Dọn chú thích BE:** 8 chỗ còn nói «chỉ model + repository» trái với service / controller đã có; chữ remark `SortType` (`FloorService.Read.cs:27`); spec nói `NormalizePageSize` nhưng mã dùng `ListStandard.ClampPageSize` · FIX nhỏ · BE + spec
- [ ] **TEST thêm (đột biến sống sót ở review BE):** `AddLogAsync` của Create / Edit; lần đọc lại khu vực trong giao dịch Create; nhánh Sửa không đổi gì · VIBE · BE test
- [ ] **Ô chọn Khu vực:** `SearchActiveZones` trần 20 khu vực (chấp nhận); nếu một khách sạn > 20 khu vực thì ô chọn phải gõ ≥ 2 ký tự để tìm tiếp · SPEC · BE + FE
- [ ] **[VIBE] Liên kết sang «Khu vực» ở màn Tầng khi chưa có khu vực (trạng thái rỗng)** — VIBE — FE — D-review UX 2026-12-24 — CHƯA làm (kèm Room).
- [ ] **[BE] `SearchZones` trần 20 dòng cho ô lọc nạp sẵn** — BE — BE/FE — Khách sạn có hơn 20 khu vực thì ô lọc quay về gõ-tìm; nếu cần nạp sẵn đủ thì BE cho `pageSize` lớn hơn.
