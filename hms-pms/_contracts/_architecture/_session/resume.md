# Resume — kiến trúc nghiệp vụ Property Management System

> **Điểm vào khi mất phiên.** Đọc: [rules.md](rules.md) → [decisions.md](decisions.md) → tệp này. Cuối mỗi phiên cập nhật mục "Đã làm" và "Việc kế tiếp".
> Hướng dẫn từng bước: [huong-dan.md](huong-dan.md).

## Thông tin dự án (dev điền / sửa)
- **Mục tiêu dự án:** ◐ *(AI trích từ SRS, chờ dev xác nhận — A-02)* Phần mềm quản lý khách sạn (PMS; SRS gọi là PT.Hotel) cho MỘT công ty sở hữu và vận hành NHIỀU khách sạn quy mô nhỏ và vừa trên một hệ thống và một CSDL (phân biệt bằng `HotelId`), một loại tiền VND, vận hành trực tiếp qua lễ tân. Giai đoạn 1 gồm 15 module: danh mục, cấu hình khách sạn, khách hàng, bảng giá, sơ đồ phòng, đặt phòng – lưu trú, khai báo lưu trú, giao dịch – folio, hoá đơn điện tử, ca làm việc, đóng ngày, kho, khiếu nại – đền bù, thông báo tự động, báo cáo – dashboard; MOD-16 kết nối kênh bán (Hotel Link) thuộc giai đoạn 2 của sản phẩm. Đăng nhập và phân quyền dùng core (SSO), không thuộc phạm vi.
- **Tài liệu đã có:** bộ SRS PT.Hotel ở `hms-pms/doc/` (từ `_architecture/` là `../../doc/`) — **đọc tại chỗ, KHÔNG chép vào `_architecture/`** (A-03). Thứ tự đọc: `README.md` → `00_danh-sach-module.md` → `01_tong-quan-va-quy-uoc.md`; `02_chuan-md.md` chỉ tra khi cần; `03_luong-xuyen-module.md` (~680KB) **chỉ đọc theo mục cần, không nạp cả tệp**; `modules/MOD-xx_*/` đọc `00_index.md` trước rồi chỉ tệp chức năng cần; `04_…`, `05_…`, `06_ke-hoach-code/` đọc khi cần. Bảng đầy đủ ở [README](../README.md) "Thứ tự đọc". SRS là **bản nháp, chưa người dùng duyệt từng module**.
- **Vai trò dev đảm nhận trong phiên:** Chủ dự án (người quyết định) — AI tư vấn, không tự chốt
- **Module nghiệp vụ (moduleName):** Main — route `api/main/<controller>`
- **Phạm vi giai đoạn hiện tại:** GĐ 1 — đọc SRS có sẵn ở `hms-pms/doc/`, nêu mâu thuẫn và câu hỏi mở; **chưa** dựng bảng, **chưa** lập danh mục chức năng, **chưa** điền tệp luồng.

## Giai đoạn hiện tại
**GĐ 1 — Mở phiên, cấp tài liệu** (xem [huong-dan.md](huong-dan.md)). Các giai đoạn: 1 mở phiên · 2 thiết kế · 3 chốt dữ liệu · 4 danh mục chức năng · 5 chia module + prompt module · 6 sinh module.

## Đã làm
- 2026-11-20: dựng khung bằng `/arch-init` (thư mục, luật mặc định, mẫu, công cụ). Kiểm khung rỗng: `node scripts/features/check-features.mjs --app <Mã>` (chạy ở thư mục DỰ ÁN, không phải ở repo phần mềm — xem [README](../README.md)) báo đúng một lỗi "không có tệp chức năng nào" — đúng vì chưa có chức năng.
- 2026-11-20: điền "Mục tiêu dự án" (trích từ SRS, ◐), ghi đường dẫn và thứ tự đọc của bộ SRS ở `hms-pms/doc/`, thêm các tài liệu vào bảng "Thứ tự đọc" của [README](../README.md); ghi A-02, A-03, A-04 ở [decisions.md](decisions.md). Chưa thiết kế gì.

## Việc kế tiếp
1. Dev xác nhận hoặc sửa "Mục tiêu dự án" (A-02) và cách đọc tài liệu tại chỗ (A-03) — xem "Còn mở" ở [decisions.md](decisions.md).
2. **GĐ 1:** nhờ AI đọc `resume.md` + `rules.md` + SRS ở `hms-pms/doc/` **theo thứ tự đọc ở trên** (không phải "mọi tài liệu trong `_architecture`" như mẫu câu gốc, vì SRS nằm ngoài thư mục này) và báo: hiểu bài toán thế nào · mâu thuẫn giữa tài liệu · tối đa 10 câu hỏi kèm mặc định (mẫu câu ở [huong-dan.md](huong-dan.md) GĐ 1).
3. **Điền khuôn luồng** [`../16_NEW_BusinessFlow.md`](../16_NEW_BusinessFlow.md) + khối `"flow"` ở [`../sql-table/_config.json`](../sql-table/_config.json) (luật E; A-04) — làm sau GĐ 1, từ hợp đồng luồng `03_luong-xuyen-module.md`, dev duyệt từng phần. `check-flow-keys.mjs` còn báo "khuôn chưa điền" cho tới khi xong.
4. Nội dung ngoài `_architecture/`: chưa phải chuyển gì. Nếu sau này muốn AI đọc tài liệu không có sẵn ở repo thì chép vào `_architecture/` (`.docx .xlsx` xuất sang `.md` / `.csv` trước).

## Không đụng
- `_bmad/**` (chỉ ghi `_bmad/_pending/` khi cần `_bmad` đổi), lõi khung (`PTCore.*`, `platform/**`), CSDL thật.
