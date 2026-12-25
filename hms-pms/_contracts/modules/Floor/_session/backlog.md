# Backlog — Floor

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

- [x] BE `FloorService` / `FloorController` / lệnh / DTO / test + hàm `IRoomRepository.CountByFloorAsync` + script SSO `sso-070` (bước `/gen-module 09` 3b) · VIBE · BE
- [x] FE `features/main/floor` — màn danh sách + hộp Thêm/Sửa + hộp xác nhận M3/M4/M6 (bước `/fe-developer` của `/gen-module 09`) · VIBE · FE
- [ ] Lối «Ngừng sử dụng các phòng của tầng» (R-02-03-12; nút ở hộp Sửa + menu dòng, chuyển sang màn Phòng đã lọc khu vực + tầng, chọn sẵn phòng đang Sử dụng, tự chia lô) làm ở phần 2 cùng #11 Phòng · VIBE · BE+FE
- [ ] Tab «Tầng» nhúng trong hộp khách sạn (UI-02-03-7) làm ở phần 2 của Hotel #7 · VIBE · FE
- [ ] API CÓ PHẠM VI nạp ô chọn tầng cho module Phòng (giữ cả Ngừng sử dụng cho dữ liệu lịch sử; ẩn khi tạo mới — R-02-03-15) — làm ở module Phòng #11 · VIBE · BE
- [ ] Danh sách tham chiếu logic DC-12 chưa chốt nơi giữ (QP-5): `FloorReferenceCounts` hard-code MỘT cột (`Room.FloorId`); thêm bảng tham chiếu mới là thêm MỘT dòng · SPEC · BE
- [ ] **LÕI (đề xuất — điều phối xác minh rồi mới nộp `_pending`):** (G1) lọc CHỌN NHIỀU cho khoá ngoại tới danh mục THEO KHÁCH SẠN ở cột danh sách (hiện chỉ `find: select-api` chọn MỘT) · (G2) khoá hàng cha khi ghi con có phạm vi khách sạn (A-85 chặn `UpdateWhereAsync`) · (G6) khoá `uniqueFields` có phạm vi theo cột cha («duy nhất theo (HotelId, ZoneId)») · (G7) R26 chế độ «id + tên phẳng» · (G3 / G9) `default` động + ghi chú có điều kiện ở field node · LÕI · spec — **Kết quả Bước 6 (2026-11-22):** đã báo `_pending` cho (G1) lọc chọn nhiều theo API cho khoá ngoại (`loc-chon-nhieu-theo-api-cho-khoa-ngoai`) và ca gặp thêm của khoá SLS theo điều kiện (G3 / G9); **KHÔNG báo** (đã xác minh): (G2) race A-85 — `HotelScopedRepository` + A-83 / A-84 / A-85 là mã và quyết định của PMS, không phải lõi; phantom là giả thuyết chưa có PoC ⇒ theo dõi Ở ĐÂY; (G6) trùng Tên theo cột cha — khung đã có `compositeUnique` / `indexes … uniqueIndex`, Floor tự pre-check là đặc thù dự án; (G7) `ZoneName` phẳng — tiền lệ `ParentName` (R47.A); `g-empty-state` không cần `actionDisabled` (cờ `noActiveZone` ba trạng thái đủ).
- [ ] **XEM BẰNG MẮT (chưa ai mở trình duyệt):** màn danh sách + hộp M2 + hộp M3 / M4 / M6; mọi điều «CHƯA thấy bằng mắt» ở `logs`/báo cáo FE chốt ở đây · VIBE · FE
- [ ] **Chờ dev chọn:** nhãn nút hộp M4 chưa thống nhất giữa các module (Zone / ServiceType «Xác nhận / Từ chối» ↔ Floor / RoomType «Ngừng sử dụng / Huỷ») — chọn MỘT rồi sửa các module lệch · SPEC · FE
- [ ] **Sửa chữ spec:** câu báo trùng Mã / Tên là câu CỦA LÕI («{nhãn} 'X' đã tồn tại», khoá trường `Code` / `Name`) — sửa PRD / tệp chức năng cho khớp thay vì câu rút gọn · SPEC · spec
- [ ] **Dọn chú thích BE:** 8 chỗ còn nói «chỉ model + repository» trái với service / controller đã có; chữ remark `SortType` (`FloorService.Read.cs:27`); spec nói `NormalizePageSize` nhưng mã dùng `ListStandard.ClampPageSize` · FIX nhỏ · BE + spec
- [ ] **TEST thêm (đột biến sống sót ở review BE):** `AddLogAsync` của Create / Edit; lần đọc lại khu vực trong giao dịch Create; nhánh Sửa không đổi gì · VIBE · BE test
- [ ] **Ô chọn Khu vực:** `SearchActiveZones` trần 20 khu vực (chấp nhận); nếu một khách sạn > 20 khu vực thì ô chọn phải gõ ≥ 2 ký tự để tìm tiếp · SPEC · BE + FE
- [ ] **[VIBE] Liên kết sang «Khu vực» ở màn Tầng khi chưa có khu vực (trạng thái rỗng)** — VIBE — FE — D-review UX 2026-12-24 — CHƯA làm (kèm Room).
- [ ] **[BE] `SearchZones` trần 20 dòng cho ô lọc nạp sẵn** — BE — BE/FE — Khách sạn có hơn 20 khu vực thì ô lọc quay về gõ-tìm; nếu cần nạp sẵn đủ thì BE cho `pageSize` lớn hơn.
