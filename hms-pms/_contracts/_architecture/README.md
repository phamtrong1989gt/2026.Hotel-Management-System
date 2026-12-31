# _architecture — Kiến trúc nghiệp vụ Property Management System

> Dựng ngày 2026-11-20 bằng `/arch-init`. Mục tiêu dự án: phần mềm quản lý khách sạn cho một công ty vận hành nhiều khách sạn nhỏ và vừa — đầy đủ ở [`_session/resume.md`](_session/resume.md) (AI trích từ SRS, dev xác nhận 2026-11-20, A-05).
> **Chạy công cụ:** các lệnh `node scripts/…` và `scripts/sql-table/verify.ps1` dưới đây chạy ở thư mục **DỰ ÁN** (thư mục chứa `workspace.json`, thường là thư mục anh em của repo phần mềm), KHÔNG phải ở repo phần mềm (repo phần mềm không có `scripts/features`, `scripts/sql-table`). Truyền `--app <Mã>` (`verify.ps1`: `-App <Mã>`; `<Mã>` = `code` trong `app.yaml` của repo này) — không truyền thì dự án nhiều phần mềm tự rơi về phần mềm mặc định (BDS), dễ đọc nhầm hồ sơ phần mềm khác. Kho gộp cũ chưa tách: chạy ở gốc kho.

`_contracts/_architecture` là **kiến trúc của cả hệ thống nghiệp vụ**: bảng, quy trình, API, danh mục chức năng. Làm **trước** khi chia module và sinh mã.

## Cấu trúc thư mục

| Mục | Vai trò | Ai ghi |
|---|---|---|
| `_session/` | Làm việc với kiến trúc: [luật](_session/rules.md) · [quyết định](_session/decisions.md) · [resume](_session/resume.md) (điểm vào khi mất phiên; mở phiên bằng `arch-session-tool brief`) · [quy ước đã chốt](_session/conventions.md) · [chỉ mục quyết định](_session/decisions.index.md) (máy sinh) · [hướng dẫn](_session/huong-dan.md) | dev + AI |
| `enums.md` | Giá trị và ý nghĩa mọi enum (tên trong tài liệu ↔ tên trong mã) | dev + AI |
| [`sql-table/`](sql-table/_index.md) | **DDL từng bảng, MỘT tệp một bảng** — nguồn để prompt module ghi đường dẫn thay vì dán `CREATE TABLE` | AI viết, dev duyệt |
| [`sql/`](sql/README.md) | Script chạy (tạo CSDL một lần): `sql-table/` → script cài đặt hiện hành sinh bằng `node scripts/sql-table/build-install-script.mjs --app <Mã>` | công cụ |
| [`features/`](features/README.md) | **Danh mục chức năng, MỘT chức năng MỘT tệp**: ai dùng · bảng nào · logic từng bước (nguồn của prompt module) | AI đề xuất, dev chốt |
| [`16_NEW_BusinessFlow.md`](16_NEW_BusinessFlow.md) | **Lưu đồ quy trình đủ mọi tác nhân + danh sách key** — nguồn DUY NHẤT của luồng và của số key (luật E). **Đã điền đủ 13 luồng ở Giai đoạn 2** (80 key; §3 ∪ §4 = 127 chức năng của 15 module giai đoạn 1); kiểm bằng `node scripts/features/check-flow-keys.mjs --app <Mã>` | dev + AI |
| Tài liệu đầu vào / thiết kế | Yêu cầu, quy trình, mô hình dữ liệu, đặc tả API … (đặt tên `NN_Tên.md`, thêm vào bảng "Thứ tự đọc" dưới) | dev + AI |

Phân vai ba thư mục của `_contracts/`: `_architecture/` = hệ thống nghiệp vụ **là gì** · `_plan/` = chia module và thứ tự làm (`prompts/` = prompt sinh từng module, khuôn v2) · `modules/` = spec sinh ra cho từng module.

## Thứ tự đọc

| Tệp | Nội dung | Trạng thái | Ưu tiên |
|---|---|---|---|
| [`16_NEW_BusinessFlow.md`](16_NEW_BusinessFlow.md) | Lưu đồ quy trình + danh sách key: 13 luồng, 80 key, bảng trạng thái, 127 chức năng (điền ở GĐ 2) | ✅ đã điền (A-16…A-54); công cụ kiểm còn báo "F-xx không có tệp" tới GĐ 4 | Cao — đọc TRƯỚC khi lập danh mục chức năng |
| [`../../doc/README.md`](../../doc/README.md) | Mục lục và số liệu bộ SRS PT.Hotel (15 module giai đoạn 1, 127 chức năng; MOD-16 giai đoạn 2). **Đọc tại chỗ, không chép vào đây** (A-03) | ◐ bản nháp, chưa người dùng duyệt từng module | Cao — đọc ĐẦU TIÊN |
| [`../../doc/00_danh-sach-module.md`](../../doc/00_danh-sach-module.md) | Danh sách module và chức năng, tầng, phụ thuộc, đợt xây dựng, các quyết định đã chốt của SRS | ◐ | Cao |
| [`../../doc/01_tong-quan-va-quy-uoc.md`](../../doc/01_tong-quan-va-quy-uoc.md) | Phạm vi, giả định, nguyên tắc thiết kế, thuật ngữ (bill, đơn hoàn tất, lô, Folio…) | ◐ | Cao |
| [`../../doc/03_luong-xuyen-module.md`](../../doc/03_luong-xuyen-module.md) | Hợp đồng luồng xuyên module: máy trạng thái, sự kiện, giao dịch và khoá, bất biến. **~680KB — chỉ đọc theo mục cần, không nạp cả tệp.** Nguồn để điền tệp luồng ở GĐ 2 (A-04) | ◐ | Cao — theo mục |
| [`../../doc/modules/`](../../doc/modules/) (`MOD-01_*` … `MOD-16_*`) | Đặc tả từng module, mỗi module một thư mục nhiều tệp: đọc `00_index.md` trước, rồi chỉ tệp chức năng cần cùng `01_quy-tac-chung.md` và `05_du-lieu.md` | ◐ | Theo module đang làm |
| [`../../doc/02_chuan-md.md`](../../doc/02_chuan-md.md) | Chuẩn viết module của SRS (khung, bảng, quy ước mã) | ◐ | Thấp — tra khi cần |
| [`../../doc/04_phu-luc-ma-hanh-dong.md`](../../doc/04_phu-luc-ma-hanh-dong.md) | Phụ lục 485 mã hành động `Mxx-Fnn-ĐỘNG_TỪ` (do công cụ của SRS sinh, không sửa tay) | ◐ | Thấp — khi cấu hình quyền theo nút |
| [`../../doc/05_de-xuat-giai-doan-2.md`](../../doc/05_de-xuat-giai-doan-2.md) | Đề xuất nâng cao cho **giai đoạn 2 của sản phẩm** (không phải GĐ 2 của quy trình `_architecture`); chưa phải đặc tả | ⏸ hoãn | Thấp |
| [`../../doc/06_ke-hoach-code/`](../../doc/06_ke-hoach-code/) | Kế hoạch code theo SRS (lộ trình theo đợt, kế hoạch từng module, 989 story). **Chỉ tham khảo** mô hình dữ liệu và API đề xuất; không dùng story / đợt BMAD của nó (A-07) | ◐ | Thấp — tra khi làm GĐ 3 (bảng) và GĐ 4 (chức năng) |

Ký hiệu trạng thái: ✅ đã chốt · ◐ AI đề xuất, **chờ chủ dự án xác nhận** · ⚠ còn mở · ⏸ hoãn · ⨯ ngoài phạm vi.

## Quy ước
- **Một sự thật một chỗ:** DDL ở `sql-table/`, enum ở `enums.md`, chức năng ở `features/`. Nơi khác chỉ **trỏ**, không chép.
- **Khi tài liệu lệch nhau:** ghi nguồn chuẩn của từng loại (CSDL / quy trình / API) ngay dưới đây khi đã chọn. Riêng **luồng và danh sách key theo [`16_NEW_BusinessFlow.md`](16_NEW_BusinessFlow.md)** (luật E7): đặc tả cũ lệch tệp luồng thì không sửa, chỉ ghi chỗ lệch vào mục "Đối chiếu với tài liệu cũ" của tệp luồng.
- Mỗi phiên kết thúc bằng việc cập nhật [`_session/resume.md`](_session/resume.md) (giữ ≤ 8 KB); quyết định ghi vào [`_session/decisions.md`](_session/decisions.md) (hàng mới ≤ 1500 ký tự; số kế tiếp: `arch-session-tool next`), rồi chạy `arch-session-tool index` và `check`. **Đầu phiên đừng đọc nguyên `decisions.md`** (~150 KB): `brief`, rồi `get A-nn` / `find <từ>`. Công cụ: `node scripts/arch-session/arch-session-tool.mjs <lệnh> --app PMS` (chạy ở thư mục DỰ ÁN `hms`; bản chuẩn ở bộ khung của lõi).
- Đổi bảng hoặc quy tắc ⇒ sửa **tệp bảng / tệp chức năng trước**, chạy lại `node scripts/features/check-features.mjs --app <Mã>` (và `scripts/sql-table/verify.ps1 -App <Mã>` nếu đổi DDL), rồi mới sửa mã. Đổi **luồng** (thêm / bỏ / đổi đích một bước) ⇒ sửa **tệp luồng trước**, chạy `node scripts/features/check-flow-keys.mjs --app <Mã>` (luật E4).

## Nguồn chuẩn khi tài liệu lệch nhau
Theo [A-07](_session/decisions.md), thứ tự ưu tiên khi lệch: **`_architecture`** (tệp luồng `16_NEW_BusinessFlow.md`, `sql-table/`, `features/`) **>** SRS (`../../doc/03_luong-xuyen-module.md`, rồi `../../doc/modules/`) **>** `../../doc/06_ke-hoach-code/` (chỉ tham khảo). Chỗ lệch của SRS ghi vào mục "Đối chiếu với tài liệu cũ" của tệp luồng (luật E7); SRS không sửa.

## Quyết định nền đã chốt
Chi tiết và lý do ở [`_session/decisions.md`](_session/decisions.md); dưới đây là tóm tắt các quyết định không được làm khác (dev xác nhận 2026-11-20):
- **Phạm vi:** 15 module giai đoạn 1 (MOD-01…MOD-15); MOD-16 Hotel Link mở lại 2026-12-30, bản đầu ba màn (A-255).
- **SRS:** đọc tại chỗ (A-03); điểm AI chốt hoặc OQ mở ghi ◐, không chặn thiết kế (A-06); thứ tự ưu tiên khi lệch ở mục trên (A-07).
- **Liên module:** luật B3 + ngoại lệ cho các điểm VW / CMD / GATE / EV của SRS, qua interface do module tầng thấp công bố (A-08).
- **Khách sạn ↔ đơn vị lõi:** mỗi khách sạn tương ứng một `Department` của lõi, PMS vẫn có bảng `Hotel`, vai trò gắn bằng mã; `Hotel.Code` = mã đơn vị và `Hotel.DepartmentMappingId` = `adm.Department.Id` (nối khách sạn ↔ đơn vị, A-83), quản trị tạo đơn vị ở lõi trước, K77 chọn và kiểm (A-56, A-57).
- **Sự kiện bất đồng bộ (EV):** dùng outbox + job nền dùng chung **thêm vào lõi** (dev tự làm); PMS không dựng outbox riêng (A-55).
- **Quyền:** `Controller/Action` ở SSO, vai trò quản trị có tất cả quyền (luồng phẳng, D12); mã hành động SRS chỉ để truy vết (A-09).
- **Khách sạn:** `HotelId` suy từ `DepartmentId` của vai trò đang dùng qua `Hotel.DepartmentMappingId` (client KHÔNG gửi; A-83), backend lọc và từ chối khách sạn khác; mọi bảng theo khách sạn có `HotelId`, trừ MOD-01 (A-10).
- **Quốc tịch:** dùng `Nationality` của lõi; "khách trong nước" = quốc tịch có `IsMainCurrency` (nội tệ), thay cho `IsDomestic` của SRS, không sửa lõi (A-15).
- **Chạy thật:** dùng mặc định của SRS cho các điểm thuế / pháp chế / hoá đơn / Hotel Link / core, gắn `[CẦN XÁC NHẬN]` (A-12).
- **Mã chức năng:** `F-<số MOD>-<số Fnn>` giữ số SRS; mỗi chức năng một tệp; quy tắc `R-…` trỏ `BR-Mxx-nnn` (A-13).
- **Nhịp làm:** lưu đồ cả 15 module từ cụm MOD-06/08/11; `sql-table` + `features` theo đợt SRS, đợt 1 = MOD-01, MOD-02 (A-14).
