# Resume — kiến trúc nghiệp vụ Property Management System

> **Điểm vào khi mất phiên.** Chạy `node scripts/arch-session/arch-session-tool.mjs brief --app PMS (chạy ở thư mục DỰ ÁN hms)` (≈ 1K token) rồi đọc tệp này; KHÔNG đọc nguyên [decisions.md](decisions.md) (~150 KB): dùng `get A-45` / `find <từ>` / `open`, hoặc [decisions.index.md](decisions.index.md) (máy sinh). Luật: [rules.md](rules.md); quy ước đã chốt gom ở [conventions.md](conventions.md). Hướng dẫn từng bước: [huong-dan.md](huong-dan.md). Lịch sử cũ của tệp này: [log/2026-11-21_resume-cu-gd0-gd2.md](log/2026-11-21_resume-cu-gd0-gd2.md).
> Cuối mỗi phiên: sửa đè "Tiến độ" và "Việc kế tiếp" (giữ tệp ≤ 8 KB; việc đã xong xoá khỏi đây, đã có ở `decisions.md`), chạy `arch-session-tool index` rồi `check`.

## Thông tin dự án (dev điền / sửa)
- **Mục tiêu dự án:** ✅ *(AI trích từ SRS, dev xác nhận 2026-11-20 — A-05)* Phần mềm quản lý khách sạn (PMS; SRS gọi là PT.Hotel) cho MỘT công ty sở hữu và vận hành NHIỀU khách sạn quy mô nhỏ và vừa trên một hệ thống và một CSDL (phân biệt bằng `HotelId`), một loại tiền VND, vận hành trực tiếp qua lễ tân. Giai đoạn 1 gồm 15 module: danh mục, cấu hình khách sạn, khách hàng, bảng giá, sơ đồ phòng, đặt phòng – lưu trú, khai báo lưu trú, giao dịch – folio, hoá đơn điện tử, ca làm việc, đóng ngày, kho, khiếu nại – đền bù, thông báo tự động, báo cáo – dashboard; MOD-16 kết nối kênh bán (Hotel Link) thuộc giai đoạn 2 của sản phẩm. Đăng nhập và phân quyền dùng core (SSO), không thuộc phạm vi.
- **Tài liệu đã có:** bộ SRS PT.Hotel ở `hms-pms/doc/` (từ `_architecture/` là `../../doc/`) — **đọc tại chỗ, KHÔNG chép vào `_architecture/`** (A-03). Thứ tự đọc: `README.md` → `00_danh-sach-module.md` → `01_tong-quan-va-quy-uoc.md`; `02_chuan-md.md` chỉ tra khi cần; `03_luong-xuyen-module.md` (~680KB) **chỉ đọc theo mục cần, không nạp cả tệp**; `modules/MOD-xx_*/` đọc `00_index.md` trước rồi chỉ tệp chức năng cần; `04_…`, `05_…`, `06_ke-hoach-code/` đọc khi cần. Bảng đầy đủ ở [README](../README.md) "Thứ tự đọc". SRS là **bản nháp, chưa người dùng duyệt từng module**.
- **Vai trò dev đảm nhận trong phiên:** Chủ dự án (người quyết định) — AI tư vấn, không tự chốt
- **Module nghiệp vụ (moduleName):** Main — route `api/main/<controller>`
- **Phạm vi giai đoạn hiện tại:** 15 module giai đoạn 1 (MOD-01…MOD-15); MOD-16 mở lại (A-201, A-211). xem "Tiến độ" và "Việc kế tiếp".

## Tiến độ (2026-12-27): thiết kế xong từ 2026-11-21, đang ở GĐ 6 (có mã) và sửa theo hai lượt review
- **Thiết kế (GĐ 1–5) — XONG:** 127 / 127 chức năng `chot`, mọi câu hỏi đợt thiết kế đóng theo mặc định (A-81), 48 module ở [`../../_plan/MODULES.md`](../../_plan/MODULES.md) (A-80). Còn mở DUY NHẤT **Q-05** (ẩn danh hoá khách mâu thuẫn với nhật ký bất biến — chờ pháp chế NĐ 13/2023, không chặn).
- **Bảng:** `sql-table/` là nguồn chuẩn, `verify.ps1 -App PMS` KHỚP (cột 1166, CHECK 369, chỉ mục 319, khoá ngoại 0 — 27/12). `EventOutbox` / `EventInbox` chờ outbox dùng chung của lõi (A-55).
- **Nhật ký:** đổi giá trị từng trường = `adm.Log`, một dòng mỗi trường (A-67).
- **Review độc lập 25/12 (A-227):** 251 phát hiện, 3 mục «Chặn» đã sửa; phần còn lại và T1–T10 chờ dev (`.local/review-20261225/TONG-HOP.md`).
- **Review kiến trúc 25/12:** 124 phát hiện (`.local/review-kien-truc-20261225/TONG-HOP.md`). Ba gốc đã sửa, thử API thật đạt, đã commit: tồn phòng (A-231), tiền của bill (A-232), giờ thực tế (A-233); chặn lách trần hoàn qua Chuyển / Chia (A-235). Đợt A — việc trước khi lên máy thật: **A-236** (đã commit). Đợt B — 16 mục dev duyệt 27/12: **A-237**.
- **Kiểm luồng chính đầu-cuối (A-237 mục 15):** `scripts/e2e/e2e.mjs` cài CSDL trống `HMS.E2E`, chạy API thật ở cổng riêng 5711, đi hết hai ngày của một khách sạn mới (đặt phòng → nhận phòng → dịch vụ → thu tiền → đổi phòng, gia hạn → đóng ca → Đóng ngày → trả phòng → hoá đơn nháp). Chạy sau mỗi lần nâng lõi hoặc sửa luật tiền / ngày.

## Việc kế tiếp
1. **Vai trò theo việc (A-237 mục 1): XONG 27/12.** `sso-143` tạo sáu vai trò mẫu theo `_contracts/_plan/vai-tro-mau.json` (dev duyệt), đã chạy ở SSO dev (sao lưu `HMS.SSO_truoc-sso-143_20261227.bak`), đã thử từng vai trò trên `HMS.E2E`: Lễ tân đi trọn câu chuyện hai ngày, Thu ngân làm một ca, 96 màn của sáu vai trò mở được, 3.239 lệnh ngoài quyền và 80 lượt nhập Excel ngoài quyền đều trả 403. Chưa thử gửi từng lệnh GHI trong quyền của Kế toán, Quản lý, Buồng phòng, Kho. Chưa gán người dùng thật nào. Sửa bảng sau này: sửa cả vai trò ở màn Vai trò của SSO, script không ghi đè vai trò đã có. Mã thêm hành động mới thì phải tự cấp cho sáu vai trò bằng script mới.
2. **Chờ thông tin ngoài, chưa làm:** nhà cung cấp hoá đơn điện tử và thời điểm xuất hoá đơn khi khách trả trước · tệp mẫu của cổng khai báo lưu trú · thuế suất theo ngày hiệu lực · tên miền, Gateway, SSO chung hay riêng · bản quyền EPPlus / QuestPDF / DevExpress.
2b. **Đợt C (không cần quyết):** test khoá thật trên SQL Server (K1-5, K2-4, K2-2), phạm vi «Còn nợ» (K2-15), hợp đồng chung «danh mục đang được dùng» (K1-9), lối tắt dùng chung (K4-5), tách ba tệp giao diện lớn (K3-4), gom khung gửi lệnh ghi (K3-5), dọn tài liệu (K6-8, 9, 13, 20, 23).
3. **CSDL khác dev:** chạy `scripts/sql/kiem-thieu-script.sql` để biết thiếu script nào, chạy đủ TRƯỚC khi lên API mới; quy trình ở `docs/deploy/len-may-that.md` (dự án).
4. **Còn chờ:** Tồn kho Stock #28, #29 (A-192) · Nhà hàng hoãn (A-187) · gate S4 của lõi tính khoá theo cả phạm vi module nên đỏ ở 10 module (báo dev) · đối chiếu doanh thu – hoá đơn phải cấp hai quyền mới cho vai trò mới dùng được (A-215).
5. **Kiểm lõi / chờ ngoài:** `CreatedUser` của dữ liệu nạp (CO-6, Q-51); xuất file và thời hạn giữ nhật ký (CO-2); API người dùng theo đơn vị (CO-4).
6. **Dọn khi dev đồng ý:** [gd2-nhap-luong.md](gd2-nhap-luong.md) và [gd2-ghep-luong.mjs](gd2-ghep-luong.mjs) (công cụ của GĐ 2).

## Không đụng
- `_bmad/**` (chỉ ghi `_bmad/_pending/` khi cần `_bmad` đổi), lõi khung (`PTCore.*`, `platform/**`), CSDL thật.
