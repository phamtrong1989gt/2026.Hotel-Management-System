# Resume — kiến trúc nghiệp vụ Property Management System

> **Điểm vào khi mất phiên.** Chạy `node scripts/arch-session/arch-session-tool.mjs brief --app PMS (chạy ở thư mục DỰ ÁN hms)` (≈ 1K token) rồi đọc tệp này; KHÔNG đọc nguyên [decisions.md](decisions.md) (~150 KB): dùng `get A-45` / `find <từ>` / `open`, hoặc [decisions.index.md](decisions.index.md) (máy sinh). Luật: [rules.md](rules.md); quy ước đã chốt gom ở [conventions.md](conventions.md). Hướng dẫn từng bước: [huong-dan.md](huong-dan.md). Lịch sử cũ của tệp này: [log/2026-11-21_resume-cu-gd0-gd2.md](log/2026-11-21_resume-cu-gd0-gd2.md).
> Cuối mỗi phiên: sửa đè "Tiến độ" và "Việc kế tiếp" (giữ tệp ≤ 8 KB; việc đã xong xoá khỏi đây, đã có ở `decisions.md`), chạy `arch-session-tool index` rồi `check`.

## Thông tin dự án (dev điền / sửa)
- **Mục tiêu dự án:** ✅ *(AI trích từ SRS, dev xác nhận 2026-11-20 — A-05)* Phần mềm quản lý khách sạn (PMS; SRS gọi là PT.Hotel) cho MỘT công ty sở hữu và vận hành NHIỀU khách sạn quy mô nhỏ và vừa trên một hệ thống và một CSDL (phân biệt bằng `HotelId`), một loại tiền VND, vận hành trực tiếp qua lễ tân. Giai đoạn 1 gồm 15 module: danh mục, cấu hình khách sạn, khách hàng, bảng giá, sơ đồ phòng, đặt phòng – lưu trú, khai báo lưu trú, giao dịch – folio, hoá đơn điện tử, ca làm việc, đóng ngày, kho, khiếu nại – đền bù, thông báo tự động, báo cáo – dashboard; MOD-16 kết nối kênh bán (Hotel Link) thuộc giai đoạn 2 của sản phẩm. Đăng nhập và phân quyền dùng core (SSO), không thuộc phạm vi.
- **Tài liệu đã có:** bộ SRS PT.Hotel ở `hms-pms/doc/` (từ `_architecture/` là `../../doc/`) — **đọc tại chỗ, KHÔNG chép vào `_architecture/`** (A-03). Thứ tự đọc: `README.md` → `00_danh-sach-module.md` → `01_tong-quan-va-quy-uoc.md`; `02_chuan-md.md` chỉ tra khi cần; `03_luong-xuyen-module.md` (~680KB) **chỉ đọc theo mục cần, không nạp cả tệp**; `modules/MOD-xx_*/` đọc `00_index.md` trước rồi chỉ tệp chức năng cần; `04_…`, `05_…`, `06_ke-hoach-code/` đọc khi cần. Bảng đầy đủ ở [README](../README.md) "Thứ tự đọc". SRS là **bản nháp, chưa người dùng duyệt từng module**.
- **Vai trò dev đảm nhận trong phiên:** Chủ dự án (người quyết định) — AI tư vấn, không tự chốt
- **Module nghiệp vụ (moduleName):** Main — route `api/main/<controller>`
- **Phạm vi giai đoạn hiện tại:** 15 module giai đoạn 1 (MOD-01…MOD-15); MOD-16 mở lại (A-201, A-211). **GĐ 1, 2, 3 (86 bảng) và 4 (127 chức năng) đã xong và đã soát chéo độc lập (A-76, A-77); đợt 2 đến 5 chờ dev duyệt** — xem "Tiến độ"; việc làm tiếp ở "Việc kế tiếp".

## Tiến độ (2026-11-21): GĐ 3 xong cả 15 module; GĐ 4 ĐỦ 127 / 127 chức năng, cổng đóng đạt
- **Thứ tự đợt (A-14, SRS):** đợt 1 = MOD-01, MOD-02 (dev duyệt, A-65…A-67) · đợt 2 = MOD-03, MOD-04, MOD-11 · đợt 3 = MOD-06, MOD-08, MOD-05, MOD-07 · đợt 4 = MOD-10, MOD-12, MOD-13 · đợt 5 = MOD-09, MOD-14, MOD-15 — **đợt 2 đến 5 đã viết, CHỜ DEV DUYỆT** (Q-60…Q-71). MOD-16 hoãn (A-05).
- **GĐ 3 (bảng) — XONG:** 86 bảng (`sql-table/`), 50 enum, `verify.ps1 -App PMS` KHỚP (cột 1102, CHECK 359, chỉ mục 310, khoá ngoại 0). Commit: đợt 1 `495dc40`, 2 `133eb79`, 3 `a032918`, 4 `71990c6`, 5 `8593b7a`. MOD-05 và MOD-15 không có bảng riêng. Còn thiếu: `EventOutbox`, `EventInbox` chờ outbox của lõi (A-55); cột thiếu của `BatchOperation`, `BatchOperationItem`, `CommandRequest` (Q-65 điểm 2, Q-66, Q-68 điểm 3).
- **GĐ 4 (chức năng) — XONG:** **127 tệp**, 4172 quy tắc, 1158 điểm giao diện cần dev quyết, **127 chốt** (20 chốt trước + 107 chốt theo mặc định ở A-81) (A-65, A-66, A-69, A-71, A-73, A-75). `check-features` 0 lỗi, `check-flow-keys` 0 lỗi (80 key, 53 chức năng thuộc key + 74 xem / phụ trợ).
- **Quyết đã chốt:** nhật ký đổi giá trị từng trường = `adm.Log`, một dòng mỗi trường (A-67). **Đề xuất mặc định đang áp, CHỜ DEV duyệt (chưa phải quyết định):** cột cá nhân chỉ ghi "Tên trường: đã đổi" (Q-62 điểm 1, mở rộng ở Q-71 điểm 3 và Q-72 điểm 1); bí mật nhà cung cấp không vào nhật ký (Q-71 điểm 2); lọc lý do tự do (Q-72 điểm 2).
- **Còn mở:** chỉ **Q-05** (ẩn danh hoá khách mâu thuẫn với nhật ký bất biến — chờ pháp chế NĐ 13/2023, không chặn thiết kế; 13 chức năng giữ `Q-05` ở `open:`). Q-60…Q-73 và 272 điểm mở SRS (OQ) ĐÃ ĐÓNG theo mặc định ở **A-81** (2026-11-21, dev: «chốt theo mặc định toàn bộ»); **127/127 chức năng `chot`**.
- **Đã làm sau GĐ 4 (2026-11-21):** soát chéo độc lập 127 tệp bằng `pt-agent-arch-reviewer` (A-76, A-77): 2 blocker + 43 major + 70 minor, đã sửa ~85 tệp, bộ kiểm vẫn 0 lỗi; mặc định ◐ chờ dev ở **Q-72, Q-73**.
- **GĐ 5 — XONG (2026-11-21):** kế hoạch 48 module ở `_plan/MODULES.md` (A-80): 86 bảng mỗi bảng một ô (81 vào module, 5 hạ tầng), 127 chức năng, 80 key mỗi key một module; 10/48 module ✅ luồng, **10 prompt đã sinh**; khung sửa cùng lượt (khuôn prompt v2 `plan_no`, chữ S7).

## Việc kế tiếp
- (A-215, 2026-12-20) Đối chiếu doanh thu – hoá đơn: đã có mã, chưa commit, chưa dùng thử trên màn; muốn dùng phải cấp hai quyền mới cho vai trò.
- (A-231 · A-232, 2026-12-26) Review kiến trúc 25/12: gốc «tồn phòng» ĐÃ sửa + thử API thật đạt, chưa commit; gốc «tiền của bill» (A-232) ĐÃ sửa (2 lượt + 2 review độc lập) + thử API thật đạt, chưa commit; lỗ lách qua Chuyển / Chia dòng thanh toán ĐÃ chặn (A-235, 27/12, thử API thật đạt, chưa commit); gốc «giờ thực tế» (A-233) ĐÃ sửa (3 lượt pt-dev + 3 review; A1-1 thu hẹp: 23:59 chỉ Check-in thuê ngày) + thử API thật đạt, chưa commit; gate S4 của lõi (tính khoá theo cả phạm vi module) đỏ ở 10 module — báo dev (`.local/review-kien-truc-20261225/TONG-HOP.md` mục 4).
- (A-227, 2026-12-25) Review độc lập: 3 mục «Chặn» đã sửa; mục «Chặn» còn lại + T1–T10 chờ dev (`.local/review-20261225/TONG-HOP.md`).
- (A-192) Tồn kho: chờ Stock #28, #29.
- (A-190 · A-193) Hội trường: đã có mã; SQL trước API. (A-187) Nhà hàng: hoãn.
- (A-182 · A-183) Phụ phí đến sớm / về muộn thu tại chỗ, đã thử màn thật. (A-189 · A-195) Hai bảng giá: đã commit.
- (A-169, 2026-12-11) Buồng phòng gọn lại + bộ lọc: đã chạy thật, chưa commit, chờ dev xem.
- (A-165, 2026-12-10) Reservation: danh sách đơn thêm mã phòng / lối tắt 6 / sắp theo ngày đến + chỉ mục `ReservationRoom`; môi trường khác dev phải chạy script chỉ mục 2026-12-10.
0. (A-149…A-166) RoomPlan lên màn thật, A-164 (Room đếm lô Buồng phòng): đã lên origin, chờ xem. Chỉ mục A-164 đã chạy ở dev; CSDL khác chạy TRƯỚC API. (A-151…A-154) Folio lên màn thật, chờ xem.
1. ✔ **XONG 2026-11-21 (A-81):** dev chốt đợt 2 đến 5 và Q-60…Q-73 theo mặc định toàn bộ; tệp luồng KHÔNG sửa; 127/127 `chot`; 38 prompt module còn lại đã sinh (48/48, `_plan/prompts/`, D-15 ở `MODULES.md`).
3. **Trước khi push:** thư mục SRS `hms-pms/doc/` chưa được git theo dõi trong khi tệp kiến trúc trỏ tới nó (repo GitHub công khai) — quyết có đưa vào repo không.
4. **GĐ 6:** kế hoạch ĐÃ chốt ở [`../../_plan/MODULES.md`](../../_plan/MODULES.md) (48 module; A-80). Việc kế: dựng hạ tầng H1–H5 (mục 6 của `MODULES.md`), sinh mã từng module bằng `/gen-module NN` — **đủ 48 prompt ở `_plan/prompts/`** (A-81 / D-15); đã sinh mã #1 GuestClass, #2 MeasureUnit, #3 BookingStatus (D-11, D-12, D-14); thứ tự theo lớp / phụ thuộc (mục 4 của `MODULES.md`).
5. **Còn phải kiểm lõi / chờ ngoài:** `CreatedUser` của dữ liệu nạp (CO-6, Q-51); xuất file và thời hạn giữ nhật ký (CO-2); API người dùng theo đơn vị (CO-4); Q-05 ẩn danh hoá so với nhật ký bất biến (chờ pháp chế, không chặn); `EventOutbox` / `EventInbox` chờ outbox dùng chung của lõi (A-55); đặt `flow.permissionSource` khi có mã controller.
6. **Dọn khi dev đồng ý:** [gd2-nhap-luong.md](gd2-nhap-luong.md) và [gd2-ghep-luong.mjs](gd2-ghep-luong.mjs) (công cụ làm việc của GĐ 2, xoá được).

## Không đụng
- `_bmad/**` (chỉ ghi `_bmad/_pending/` khi cần `_bmad` đổi), lõi khung (`PTCore.*`, `platform/**`), CSDL thật.
