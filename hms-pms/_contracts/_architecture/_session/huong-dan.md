# Hướng dẫn: làm việc với kiến trúc Property Management System, từng giai đoạn

> Sinh ngày 2026-11-20 bởi `/arch-init`. Mỗi bước ghi rõ công cụ nào đã có.
> **Chạy công cụ:** các lệnh `node scripts/…` và `scripts/sql-table/verify.ps1` dưới đây chạy ở thư mục **DỰ ÁN** (thư mục chứa `workspace.json`, thường là thư mục anh em của repo phần mềm), KHÔNG phải ở repo phần mềm (repo phần mềm không có `scripts/features`, `scripts/sql-table`). Truyền `--app <Mã>` (`verify.ps1`: `-App <Mã>`; `<Mã>` = `code` trong `app.yaml` của repo này) — không truyền thì dự án nhiều phần mềm tự rơi về phần mềm mặc định (BDS), dễ đọc nhầm hồ sơ phần mềm khác. Kho gộp cũ chưa tách: chạy ở gốc kho.
> Quy trình: *khung (`/arch-init`) → mở phiên + cấp tài liệu → thiết kế (nếu chưa có tài liệu) → chốt dữ liệu → danh mục chức năng → chia module + prompt module → `/gen-module NN`*.

## Tổng quan

| GĐ | Mục tiêu | Ai làm | Đầu ra | Công cụ |
|---|---|---|---|---|
| 0 | Dựng khung `_architecture` + `_session` | `/arch-init` | thư mục có luật, khuôn, công cụ | **đã xong** (đang đọc tệp do nó sinh) |
| 1 | Mở phiên, cấp tài liệu | dev + AI | `resume.md` + tài liệu đầu vào | không cần |
| 2 | Thiết kế (nếu chưa có tài liệu) | AI tư vấn, dev quyết | yêu cầu · vai trò / quy trình · mô hình dữ liệu · API | câu mẫu bên dưới |
| 3 | Chốt dữ liệu | dev + AI | `sql-table/` + `enums.md` | `build-install-script.mjs`, `verify.ps1` |
| 4 | Danh mục chức năng (dựng TỪ key của tệp luồng) | AI đề xuất, dev chốt | `features/` | `check-features.mjs` + `check-flow-keys.mjs` |
| 5 | Chia module + prompt module | `/plan-modules` + dev | `_plan/MODULES.md` + `_plan/prompts/NN-*.md` (khuôn v2) | `/plan-modules` + `check-features.mjs` |
| 6 | Sinh từng module | `/gen-module NN` | spec + BE + FE | có |

## Giai đoạn 1 — Mở phiên, cấp tài liệu
1. Mở [`resume.md`](resume.md): điền **mục tiêu dự án**, **tài liệu đã có** (đường dẫn), **vai trò dev đảm nhận** (chủ dự án / BA / DBA …), **phạm vi giai đoạn này**.
2. Bỏ tài liệu vào `_contracts/_architecture/` (`.md .txt .sql .csv .pdf`; `.docx .xlsx` xuất sang `.md` / `.csv` trước vì AI có thể không đọc được). Thêm mỗi tài liệu vào bảng "Thứ tự đọc" ở [`../README.md`](../README.md).
3. Nói với AI (mẫu):
> Đọc `_contracts/_architecture/_session/resume.md` và `rules.md`, rồi mọi tài liệu trong `_contracts/_architecture` (bỏ `sql-table`, `features`). **Chưa viết gì.** Báo: (1) bạn hiểu bài toán thế nào, (2) mâu thuẫn giữa các tài liệu, (3) câu hỏi cần tôi trả lời — đánh số, tối đa 10, kèm mặc định bạn đề xuất.
4. Trả lời câu hỏi; AI ghi quyết định vào [`decisions.md`](decisions.md) (nhãn ✅ dev chốt · ◐ AI đề xuất, chờ dev · ⚠ còn mở).

## Giai đoạn 2 — Thiết kế khi chưa có tài liệu (AI tư vấn)
Nói với AI (mẫu):
> Tôi là chủ dự án (người quyết định). Bạn đóng vai **Solution Architect + BA + DBA + Security** tư vấn. Chưa có tài liệu, hãy đề xuất lần lượt: **(a)** yêu cầu và tác nhân; **(b)** vai trò, quy trình, bảng chuyển trạng thái — kèm **lưu đồ quy trình đủ mọi tác nhân, mỗi nhóm chức năng một lưu đồ** và **danh sách key** (điền khuôn [`../16_NEW_BusinessFlow.md`](../16_NEW_BusinessFlow.md), luật E); **(c)** mô hình dữ liệu; **(d)** đặc tả API. Mỗi phần hỏi tôi các câu then chốt kèm mặc định. **Không tự chốt thay tôi**: mọi quyết định ghi vào `decisions.md` với nhãn ✅ ◐ ⚠. Dừng sau mỗi phần chờ tôi duyệt.

Mỗi phần AI viết ra thành một tài liệu `NN_Tên.md` trong `_architecture/` và thêm vào bảng "Thứ tự đọc" (riêng phần (b) **điền thẳng khuôn `16_NEW_BusinessFlow.md`** và khối `"flow"` của [`sql-table/_config.json`](../sql-table/_config.json): tác nhân, mã trạng thái, enum nhật ký, thư mục mã). Có thể nhờ nhiều "vai chuyên gia" rà lại (kiến trúc, DBA, bảo mật, BA/QA) thành một tài liệu review. **Xong GĐ 2 khi:** không còn ⚠ chặn việc dựng bảng; tên bảng, enum, vai trò, luồng chính đã ✅ hoặc ◐ có mặc định; tệp luồng đã điền hết dấu ⟦…⟧ và `node scripts/features/check-flow-keys.mjs --app <Mã>` báo 0 lỗi (khi dự án CÓ quy trình nhiều tác nhân / nhiều trạng thái; chỉ CRUD thì ghi quyết định bỏ luật E vào `decisions.md`).

## Giai đoạn 3 — Chốt dữ liệu
1. **Mỗi bảng một tệp** `sql-table/<Bảng>.sql` (`CREATE TABLE` + chỉ mục + seed nếu có). Nói với AI: *"Viết DDL từng bảng vào `sql-table/` theo mô hình đã chốt; thêm từng bảng vào `sql-table/_index.md`."* Thứ tự dòng trong `_index.md` = thứ tự trong script cài đặt.
2. **`enums.md`**: bảng tóm tắt (cột đầu là tên enum trong dấu `` ` ``, bắt đầu bằng `E`) + chi tiết từng enum — `check-features.mjs` kiểm tên enum của chức năng với cột đầu này.
3. Điền [`sql-table/_config.json`](../sql-table/_config.json) khi cần (collation, bảng chốt chặn, câu kiểm seed …).
4. Sinh script cài đặt: `node scripts/sql-table/build-install-script.mjs --app <Mã>` (thêm `--check` để kiểm tệp đã ghi còn đúng).
5. Đối chiếu CSDL tạm: `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/sql-table/verify.ps1 -App <Mã>` (cần LocalDB). **Xong GĐ 3 khi:** `verify.ps1` mã thoát 0.

## Giai đoạn 4 — Danh mục chức năng
Gõ **`/arch-features`** (đề xuất → dev chốt → viết tệp → `check-features`), hoặc nói với AI (mẫu):
> Đọc `_architecture/features/README.md` và **tệp luồng `16_NEW_BusinessFlow.md` TRƯỚC** (đếm key; mỗi key quy trình ít nhất một chức năng, mỗi chức năng đổi trạng thái đúng một key — luật E5). Từ các tài liệu đã chốt, đề xuất **danh mục chức năng**: mỗi chức năng MỘT tệp `F-<số module>-<stt>-<slug>.md`, đủ front matter và chín mục; mỗi quy tắc nghiệp vụ có mã `R-NN-NN-k` và **nguồn**; chỗ không có nguồn gắn `[AI đề xuất]` và `trang_thai: de-xuat`. Bảng dùng phải là đường dẫn `sql-table/…` có thật. Chạy `node scripts/features/check-features.mjs --app <Mã> --index` (ở thư mục dự án) tới khi 0 lỗi, rồi báo danh sách và các câu hỏi mở.

Dev review từng tệp, sửa quy tắc **ở tệp chức năng trước**, rồi mới sửa chỗ khác. **Xong GĐ 4 khi:** `check-features.mjs` **và `check-flow-keys.mjs`** 0 lỗi (mỗi key quy trình có chức năng; mỗi chức năng thuộc một key hoặc ở bảng "không đổi trạng thái"); mọi chức năng sẽ sinh ở `chot` / `de-xuat` / `khung`; chỗ `cho-quyet` đã có câu hỏi gắn mã; chức năng có màn hình đã có đề xuất UI/UX theo luật D (còn cảnh báo D8 thì ghi rõ chức năng nào chưa có).

## Giai đoạn 5 — Chia module và viết prompt module
1. Chạy `/plan-modules` với nguồn `_contracts/_architecture`: chốt danh sách module, thứ tự, phụ thuộc, ghi `_plan/MODULES.md`. Mỗi key quy trình của tệp luồng thuộc đúng MỘT module (luật E5).
2. Để có prompt module **khuôn v2**, nói với AI:
> Theo `_plan/prompts/README.md` (khuôn v2), viết `_plan/prompts/NN-<Module>.md` cho từng module đã chốt luồng. Lấy khối `tables` / `SQL` / `Chức năng` từ `node scripts/features/check-features.mjs --app <Mã> --suggest <số>`; chọn `chu-dinh-nghia` cho bảng module giữ entity. Module chưa chốt luồng thì **không** viết prompt. Kiểm bằng `check-features.mjs` tới khi 0 lỗi.
3. Luật dùng chung: bảng của module khác ghi `doc-ghi` / `chi-doc`; `/gen-module` kiểm-tạo entity + repo (B1–B2) nên module cùng cấp **không chờ nhau**.

## Giai đoạn 6 — Sinh từng module
1. Nếu `_bmad/_pending/` còn các mục `nguon-sql-table-va-kiem-tao-entity-repo` và `tang-chuc-nang-va-khuon-prompt-module-v2` thì chạy `/pending` cho từng mục (một lần cho mọi dự án) để `/gen-module` đọc được khuôn v2 và đường dẫn bảng.
2. `/gen-module NN` — trước khi sinh, key của module được đối chiếu với tệp luồng (tên quyền, từ → sang, chức năng; lệch ⇒ DỪNG hỏi); dev duyệt một lần ở `/sql-interview` (gõ "ok / chốt"); sau đó chạy liền tới review. Dừng giữa chừng thì gõ lại để nối tiếp.
3. Sau khi sinh: chạy script seed quyền SQL trên CORE, gán quyền, thử màn; phần nghiệp vụ bộ sinh không làm thì `/vibe` từng chức năng.
4. Đổi bảng hoặc quy tắc về sau ⇒ sửa **tệp chức năng / `sql-table` trước**, chạy lại `check-features.mjs` (và `verify.ps1` nếu đổi DDL), rồi mới sửa mã.

## Lưu ý
- `/bmad-create-architecture` và `/bmad-create-prd` **không** phải kiến trúc cả dự án: chúng là bí danh của `/analyst` và `/spec-prep` cho **một module**.
- Mỗi phiên kết thúc bằng việc cập nhật [`resume.md`](resume.md) — điểm vào khi mất phiên. **Luôn bắt AI ghi quyết định vào `decisions.md`.**
- **Mở phiên rẻ:** `node scripts/arch-session/arch-session-tool.mjs brief --app PMS` (chạy ở thư mục DỰ ÁN `hms`) in ≈ 1K token (việc kế tiếp, 5 quyết định mới nhất, câu hỏi mở). Cần chi tiết thì `get A-45`, `find <từ>`, `open`; quy ước đã chốt gom ở [conventions.md](conventions.md). Cuối phiên: `index` rồi `check`.
- `/arch-init` chỉ **thêm** tệp còn thiếu, không ghi đè; chạy lại không làm mất công việc đã làm.
