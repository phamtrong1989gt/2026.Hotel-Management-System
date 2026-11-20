# Luật làm việc — kiến trúc nghiệp vụ Property Management System

> Luật cấp **hệ thống nghiệp vụ** (bảng, module, prompt), KHÔNG phải luật của framework `_bmad`. Phần cần `_bmad` thực thi thì ghi thành prompt trong `_bmad/_pending/`.
> Nhãn: ✅ dev chốt · 💡 mặc định của bộ khung `/arch-init` (2026-11-20), chờ dev xác nhận hoặc đổi — đổi luật nào thì ghi một dòng vào [decisions.md](decisions.md) và sửa nhãn ở đây.
> **Chạy công cụ:** các lệnh `node scripts/…` và `scripts/sql-table/verify.ps1` dưới đây chạy ở thư mục **DỰ ÁN** (thư mục chứa `workspace.json`, thường là thư mục anh em của repo phần mềm), KHÔNG phải ở repo phần mềm (repo phần mềm không có `scripts/features`, `scripts/sql-table`). Truyền `--app <Mã>` (`verify.ps1`: `-App <Mã>`; `<Mã>` = `code` trong `app.yaml` của repo này) — không truyền thì dự án nhiều phần mềm tự rơi về phần mềm mặc định (BDS), dễ đọc nhầm hồ sơ phần mềm khác. Kho gộp cũ chưa tách: chạy ở gốc kho.

## A. Nguồn bảng (SQL)

| # | Luật | Nhãn |
|---|---|---|
| A1 | Mỗi bảng MỘT tệp [`sql-table/<Bảng>.sql`](../sql-table/_index.md) — nguồn DDL cho mọi module. Prompt module ghi **đường dẫn** tệp thay vì dán nguyên câu `CREATE TABLE`; dán nguyên văn vẫn được (không bỏ cách cũ). | 💡 |
| A2 | Mọi prompt module PHẢI có mục **"Bảng liên quan"** (front matter `tables:`): MỌI bảng quy trình của module đụng tới (kể cả bảng của module khác), mỗi bảng một đường dẫn kèm vai trò: *chủ định nghĩa* · *đọc-ghi* · *chỉ đọc*. | 💡 |
| A3 | Đổi DDL ⇒ sửa tệp bảng ở `sql-table/` + viết script migration theo ngày ở `scripts/sql/` của repo phần mềm (đường dẫn LOGIC `src/Apps/<Mã>/scripts/sql/`; ghi đường dẫn LOGIC đó vào `scripts/sql-table/migrations.txt` ở thư mục dự án nếu đã có CSDL chạy thật); chạy `scripts/sql-table/verify.ps1 -App <Mã>` tới khi khớp. Không sửa DDL chỉ ở prompt. | 💡 |
| A4 | Tệp `sql-table/` chỉ có `CREATE TABLE` + chỉ mục của đúng bảng đó (+ seed nếu có). Cần `SET QUOTED_IDENTIFIER ON; SET ANSI_NULLS ON` khi chạy tay. | 💡 |
| A5 | Giá trị enum tra ở [`enums.md`](../enums.md) (tên trong tài liệu ↔ tên trong mã). Thêm / đổi enum ⇒ sửa `enums.md` trước, rồi mã. | 💡 |

## B. Entity / repository dùng chung

| # | Luật | Nhãn |
|---|---|---|
| B1 | Trước khi sinh một module, với MỖI bảng ở "Bảng liên quan": kiểm **entity**, **cấu hình EF**, **repository**, **`DbSet`** trong DbContext của module chủ, **đăng ký** trong module DI. | 💡 |
| B2 | Chưa có ⇒ **TẠO** theo `sql-table`. Đã có ⇒ **DÙNG NGUYÊN**, không ghi đè, không sinh lại — để không ảnh hưởng tiến trình của module khác. | 💡 |
| B3 | Các module cùng cấp **không dùng chung** controller, dịch vụ, DTO, màn hình — chỉ chung lớp entity + repository. Lý do: giao mỗi dev một module, không chờ nhau. **Ngoại lệ của dự án này ([A-08](decisions.md)):** các điểm hợp đồng liên module mà SRS đã khai (khung nhìn VW, lệnh CMD, cổng GATE, sự kiện EV — `hms-pms/doc/03_luong-xuyen-module.md` mục 3 và 6) là interface do module tầng thấp (chủ) công bố; module tầng cao gọi hoặc đăng ký qua DI; EV bất đồng bộ dùng outbox + job nền. Ngoài các điểm đó B3 giữ nguyên. | ✅ |
| B4 | "Đã có chưa" kiểm theo **tên lớp + tên bảng trong cấu hình EF** (`ToTable`), không theo tên tệp. Cùng một bảng có hai entity ⇒ lỗi mô hình EF. Nên có một gate kiểm mọi entity có tệp bảng, không trùng bảng, cột / null / độ dài khớp. | 💡 |
| B5 | Tệp nối chung (đăng ký module, mapping, DbContext, route FE, i18n, nhật ký tài liệu) mỗi module đều sửa ⇒ xung đột khi nhiều dev song song. **Chưa xác định cho dự án này** — xem [shared-files.md](shared-files.md); quyết định khi có từ hai dev trở lên. | ⚠ |

## C. Prompt module (`_contracts/_plan/prompts/NN-*.md`)

| # | Luật | Nhãn |
|---|---|---|
| C1 | Khối `SQL:` có thể là đường dẫn (`sql-table/…`) hoặc câu `CREATE TABLE` dán nguyên văn. | 💡 |
| C2 | Mục "Bảng liên quan" (A2) có mặt ở cả module **không sở hữu bảng**: các module này vẫn phải kể bảng mà chúng đọc-ghi. | 💡 |
| C3 | Không dán DDL trùng giữa các prompt: một bảng chỉ có một bản DDL (ở `sql-table/`). | 💡 |
| C4 | Prompt module viết theo **khuôn v2** (front matter + mười mục — [prompts/README.md](../../_plan/prompts/README.md)); bảng và chức năng của prompt phải khớp các tệp ở `features/`. Kiểm: `node scripts/features/check-features.mjs --app <Mã>`. | 💡 |
| C5 | Mỗi chức năng MỘT tệp ở [`features/`](../features/README.md): ai dùng · bảng nào · logic từng bước, mỗi quy tắc có mã và nguồn. Chức năng của các module cùng cấp giống nhau vẫn viết riêng. | 💡 |

## D. Giao diện (UI/UX) — mục `## Giao diện` của tệp chức năng

| # | Luật | Nhãn |
|---|---|---|
| D1 | Chức năng nào có màn hình, khối hoặc nút (mục `## Giao diện` khác "Không áp dụng") PHẢI kèm **đề xuất UI/UX đủ để dev xem và chỉnh**: loại màn trong khung FE (+ cỡ hộp thoại) · luồng giữa các màn · bố cục khối / tab · danh sách ô (nhãn, bắt buộc hay không, loại ô) · nút (kiểu, khi nào hiện / khoá) · trạng thái rỗng, lỗi, chế độ đọc · thông báo lỗi và hộp xác nhận · hình phác bằng chữ. Chỉ liệt kê tên khối là **chưa đủ**. | 💡 |
| D2 | Đề xuất do AI viết mang nhãn `[AI đề xuất — chờ dev duyệt, O-x]` ở dòng đầu mục. **Dev duyệt hoặc yêu cầu chỉnh TRƯỚC khi `/gen-module` chạy module đó.** Duyệt xong đổi nhãn thành `[dev duyệt YYYY-MM-DD]` và đóng câu hỏi. Còn nhãn chờ duyệt thì AI không tự chốt các điểm giao diện còn mở. | 💡 |
| D3 | Mỗi điểm giao diện chưa chắc (khung màn, cách lưu, thứ tự thao tác…) là một dòng trong bảng **"Điểm cần dev quyết"** gồm *mã · đề xuất mặc định · phương án khác kèm hệ quả*; đăng ký thành câu hỏi `O-x` ở [decisions.md](decisions.md) và ghi vào `open:` của chức năng. | 💡 |
| D4 | Đề xuất chỉ chọn trong thứ khung FE có (catalog, các loại màn, công thức mẫu, mẫu sống). Thứ khung chưa có tiền lệ phải nói rõ và kèm phương án thay thế. **Không viết "khung không làm được" khi chưa đọc công thức và chưa thử qua gate** — ghi "chưa kiểm". | 💡 |
| D5 | Giao diện **phải khớp logic**: luồng, quy tắc, API của chức năng. Thấy lệch thì nêu và sửa chức năng liên quan — không để hai nơi nói khác nhau. | 💡 |
| D6 | Module cùng cấp dùng chung bố cục vẫn **viết mô tả riêng** từng module (B3); module sau ghi "cùng bố cục #N, khác ở: …". | 💡 |
| D7 | Prompt module: mục `Màn hình` là danh mục màn hình (D9); mục `Còn mở` nhắc câu hỏi giao diện chưa duyệt (C4). | 💡 |
| D8 | Máy kiểm: `node scripts/features/check-features.mjs --app <Mã>` cảnh báo khi dòng đầu mục Giao diện thiếu nhãn `[AI đề xuất` / `[dev duyệt` (và khi prompt thiếu danh mục màn hình, D9; khi prompt `loai` ≠ `danh-muc` không có dòng màn xem lẫn dòng `Màn xem:`, D11). Mức báo đặt ở `sql-table/_config.json → uiProposal`: `warn` (mặc định) · `error` · `off`. | 💡 |
| D9 | **Mỗi module có "danh mục màn hình"** ở mục `Màn hình` của prompt module — bảng *# · màn · loại · khung FE (+ cỡ) · chức năng · đề xuất UI/UX*, các dòng đánh số M1, M2… Các loại màn: **danh sách** · **chi tiết** (nếu có — màn riêng hay chế độ đọc của form sửa, nói rõ) · **tạo mới** · **sửa** (tạo và sửa dùng chung một form hay tách, nói rõ) · **màn nâng cao khác** (form phụ cho bản ghi con, hộp xác nhận / lý do, xem ảnh, nhập / xuất…). **Số màn và số form tuỳ độ phức tạp của module**, không có số cố định: danh mục phẳng thường 1 danh sách + 1 form dùng chung tạo / sửa; module chỉ xem: 1 danh sách (+ chi tiết nếu bản ghi lớn); module nghiệp vụ có quy trình và bản ghi con: danh sách + tạo + sửa (+ đọc) + form phụ + màn nâng cao. Không thêm màn thừa, không gộp thứ khung tách riêng. Màn chưa có đề xuất đủ D1 đánh ⚠. | 💡 |
| D10 | Mỗi đề xuất ghi **căn cứ**: (a) nhãn và nhóm ô lấy từ từ điển trường của dự án khi có; (b) loại màn / cỡ / nút / thông báo lấy từ khung FE; (c) luồng và quy tắc lấy từ chính chức năng. Nói rõ điều **không có nguồn** (không có mockup hay yêu cầu giao diện) — khi đó bố cục là thiết kế mới của AI. | 💡 |
| D11 | **Màn XEM thông tin — khi tài liệu thiết kế KHÔNG nhắc có hay không, AI tự đề xuất** (UNRELEASED 2026-10-21; dev: "thiết kế không nhắc form view thì tự đề xuất, không muốn thì bỏ qua"). Module KHÔNG phải danh mục (`loai` ≠ `danh-muc`) mà mục `Màn hình` và mục `## Giao diện` không nói tới màn xem ⇒ `/sql-interview` bày thêm dòng "Xem thông tin" `[AI đề xuất — chờ dev duyệt]` khi thoả **≥ 2** trong: (a) bản ghi nhiều trường hơn lưới hiện mặc định (> ~8 trường); (b) người dùng chủ yếu đọc / đối chiếu / quyết định; (c) có dữ liệu con 1-N; (d) quyền xem ≠ quyền sửa; (e) có hành động nghiệp vụ gắn bản ghi (Duyệt / Trả về / Khoá…); (f) được mở từ nơi khác. Mặc định theo `loai`: `xem` ⇒ có; `danh-muc` ≤ ~8 trường ⇒ không (form Sửa là đủ); sửa là thao tác chính ⇒ gộp xem + sửa một hộp (chế độ đọc). Không đạt ⇒ im lặng, KHÔNG hỏi. Dev bác ⇒ bỏ và ghi `Màn xem: không có — dev bỏ YYYY-MM-DD` ở mục `Màn hình` (không đề xuất lại); đã có dòng `Màn xem: có | không có …` hoặc dòng màn chi tiết ⇒ theo tài liệu. Tiêu chí đầy đủ + khuôn / cỡ: khung FE `ux/kinds/detail-dialog.md` mục "Khi nào CÓ màn xem thông tin". Ngưỡng là ƯỚC LƯỢNG. Máy kiểm: `check-features.mjs` D11 (cảnh báo). | 💡 |

## E. Lưu đồ quy trình và danh sách key (tệp [`16_NEW_BusinessFlow.md`](../16_NEW_BusinessFlow.md))

> Nguồn: dự án Bản Đồ Số (A-22, dev 2026-10-22): "tài liệu đặc tả đang thiếu sơ đồ luồng nghiệp vụ đủ mọi actor … phải cho vào luật … từ các luồng ta biết có bao nhiêu key"; "sơ đồ gộp rất khó nhìn — tách theo nhóm chức năng". **Key** = một bước do một tác nhân (hoặc hệ thống) làm trên hồ sơ — một thao tác quy trình. Mặc định của bộ khung, chờ dev xác nhận; dự án KHÔNG có quy trình nhiều tác nhân / nhiều trạng thái (chỉ CRUD) thì ghi quyết định vào [decisions.md](decisions.md) và bỏ mục này.

| # | Luật | Nhãn |
|---|---|---|
| E1 | Bộ tài liệu đặc tả PHẢI có **lưu đồ quy trình đủ mọi tác nhân** ở một tệp riêng (`16_NEW_BusinessFlow.md`, dựng từ khuôn). **Tách theo nhóm chức năng — mỗi nhóm MỘT lưu đồ** (điểm bắt đầu · bước · rẽ nhánh · kết thúc, màu theo tác nhân); KHÔNG gộp mọi thứ vào một sơ đồ (Mermaid không có làn bơi — gộp thì rối). Một nhóm chỉ để XEM dữ liệu vẫn có mục riêng nhưng không có key. | 💡 |
| E2 | Mỗi bước do tác nhân làm trên hồ sơ = MỘT **key** `K01…`. Bảng key trong tệp luồng là **nguồn đếm**: key · luồng · tác nhân · thao tác · từ → sang · hành động nhật ký · chức năng `F-NN-NN` · quyền `Controller/Action` · tình trạng (`chot` / `hoan` / `he-thong`). Số key đọc từ bảng (mục "Đếm key"), không đếm từ chỗ khác. Thao tác chỉ xem (`Index` · `Detail` · `Export`) không phải key. | 💡 |
| E3 | **Khớp hai chiều**: mỗi key quy trình có ≥ 1 chức năng; mỗi chức năng ở `features/` thuộc MỘT key HOẶC nằm ở bảng "chức năng không đổi trạng thái" (không chức năng mồ côi, không key không chức năng); key `chot` có `[AuthorizePermission]` thật trong mã controller; mỗi key ghi thuộc luồng nào thì có mặt ở lưu đồ luồng đó và ngược lại; bảng trạng thái ↔ key đi ra suy từ cột "Từ → Sang". | 💡 |
| E4 | **Đổi luồng** (thêm / bỏ / đổi đích một bước) ⇒ sửa tệp luồng TRƯỚC (lưu đồ + bảng + đếm), rồi mới sửa chức năng, đặc tả API, `enums.md`, mã; ghi quyết định `A-nn`. Không sửa chức năng hay mã mà để lưu đồ nói khác. | 💡 |
| E5 | **Khi xử lý tài liệu đặc tả** (`/arch-features`, `/plan-modules`, kiểm trước `/gen-module`): đọc tệp luồng, đếm key, đối chiếu với `features/`, prompt module và mã; lệch ⇒ DỪNG, nêu chỗ lệch, không tự chọn bên nào. Danh sách chức năng và quyền của module dựng TỪ key, không dựng từ tên màn hình. | 💡 |
| E6 | **Máy kiểm**: `node scripts/features/check-flow-keys.mjs --app <Mã>` kiểm E3 (`--selftest` chứng minh bắt được từng kiểu phá); chạy cùng `check-features.mjs`. Cấu hình riêng dự án (tên tác nhân, mã trạng thái, enum nhật ký, thư mục mã) ở khối `"flow"` của `sql-table/_config.json`. Khuôn chưa điền ⇒ đúng MỘT lỗi "khuôn chưa điền". | 💡 |
| E7 | Tài liệu thiết kế cũ (yêu cầu, đặc tả API, sơ đồ trạng thái) lệch tệp luồng thì **không sửa** (giữ làm lịch sử yêu cầu); danh sách chỗ lệch nằm ở mục "Đối chiếu với tài liệu cũ" của tệp luồng. Khi lệch: theo tệp luồng. | 💡 |

## F. Làm việc với AI
- AI **không tự chốt** quyết định nghiệp vụ: đề xuất kèm mặc định, ghi vào [decisions.md](decisions.md) với nhãn ◐ (chờ dev) cho tới khi dev ✅.
- AI không chạy SQL trên CSDL thật; không sửa lõi khung (`PTCore.*`, `platform/**`); chỉ ghi vào `_bmad/_pending/` khi cần `_bmad` thay đổi.
- Cuối mỗi phiên: cập nhật [resume.md](resume.md) (đã làm / việc kế tiếp).
