# Đề xuất sửa LÕI — quy trình thiết kế UI form nghiệp vụ (2026-12-03, từ PMS #28)

**Sự cố.** Form «Tạo đơn đặt phòng»: dev nhờ thiết kế lại 3 lần, kết quả gần như nhau, phải tự yêu cầu đổi vị trí ô 5–6 lần (mỗi vòng ~0,5–1 triệu token). Bản vẽ trên Claude Design (canvas) chia khối tốt hơn hẳn. Lõi KHÔNG khoá bố cục (có `.g-card.g-fg`, `.g-sidebar`, `.g-grid-2`, `.g-badge`…); lỗi nằm ở 4 chỗ của QUY TRÌNH dưới đây.

Áp ở phiên LÕI (phiên dự án không ghi lõi). Mỗi mục: tệp · chỗ · thay bằng.

---

## S1. `_bmad/custom/prompts/gen-module.prompt.md` — Bước 1b: bỏ «MẶC ĐỊNH HOÃN» cho form NGHIỆP VỤ

**Chỗ:** mục `## BƯỚC 1b — UI/UX cho màn PHỨC TẠP: MẶC ĐỊNH = HOÃN…`, điểm 2 «Rẽ nhánh (MẶC ĐỊNH = HOÃN)».

**Thay bằng (giữ HOÃN cho danh mục, BẮT BUỘC cho nghiệp vụ):**
> 2. **Rẽ nhánh:**
>    - **Màn DANH MỤC / CRUD đơn giản** (form-dialog ≤ 12 ô, một nhóm, không bảng dòng): HOÃN như cũ, ghi nợ `ui-debt.md`.
>    - **Màn NGHIỆP VỤ PHỨC TẠP** (có bảng dòng con / chọn nhiều dòng, ≥ 2 khối, > 12 ô, hoặc là màn nhập liệu chính của nghiệp vụ — vd tạo đơn, check-in, thu tiền): **KHÔNG hoãn**. Giao `pt-ui` NGAY ở Bước 1b; dev DUYỆT bản NHÌN ĐƯỢC (S3) cùng «chốt» Bước 1; FE (Bước 4) dựng SÁT bản duyệt (chia khối, cột, thứ tự đọc, ô luôn thấy). Không có bản duyệt ⇒ Bước 4 không chạy cho màn đó.

**Lý do:** sinh từ khuôn rồi sửa bằng mắt là vòng tốn token nhất; thiết kế trước rẻ hơn nhiều.

---

## S2. `.claude/agents/pt-ui.md` — Boundaries dòng 25–26: bố cục TRƯỚC, control SAU

**Chỗ:** hai gạch đầu dòng bắt đầu «Design inside the framework: every element maps to a control that really exists…» và «Prefer what the core already has…».

**Thay bằng:**
> - **Layout first, controls second.** Design the screen from the user's task: information blocks (bordered boxes), columns, reading order, which required inputs are always visible without scrolling, a summary panel when the user must quote totals. Build that layout with the core's layout classes (`.g-card.g-fg`, `.g-sidebar`, `.g-grid-2`, `.g-form-row--N`, `.g-cluster--between`, `.g-badge` numbering, `g-note`, `ct-info`) — the core does NOT restrict layout.
> - **Then map controls**: (a) an existing core control (read the newest `src/Core/FE/platform/CHANGELOG.md` section), (b) core classes and tokens, (c) if the core lacks a control, use the NEAREST core control and add a "proposals for the core" entry. **Never make the layout poorer because a control is missing.** A small shared component in the app (`features/shared`, scss using core tokens only) may be proposed when no core class composes the block; the developer decides.
> - Never hard-coded colours or sizes, `!important`, outside UI libraries.

**Thêm (mục mới «Inputs from the developer»):**
> Before drawing, return ONE round of QUESTIONS (each with a default): the 3–5 most important inputs and their entry order, blocks that must always be visible, legacy screenshots (`legacy/*.png`). Keep and update the section «Yêu cầu UI của dev (tích luỹ)» of `ui-design.md`: every developer remark from every round, one row each with a status; a new version must satisfy ALL rows and report the check row by row.

---

## S3. `_bmad/custom/prompts/ui-design.prompt.md` + khuôn `_bmad/custom/templates/gen-module/ui-design.md` — bản giao NHÌN ĐƯỢC

**Chỗ:** `## Quy trình` và `## Đầu ra`.

**Thay quy trình bằng 5 bước theo thứ tự:**
> 1. Danh sách «Yêu cầu UI của dev (tích luỹ)» (mới / cập nhật) + câu hỏi một vòng (S2).
> 2. Kiến trúc thông tin: khối · cột · thứ tự mắt đọc = thứ tự Tab · ô bắt buộc luôn thấy · trạng thái (rỗng / thiếu dữ liệu điều kiện — vd chưa chọn khoá giá thì ẩn bảng, hiện hộp yêu cầu).
> 3. **Bản NHÌN ĐƯỢC** cho dev duyệt — **MẶC ĐỊNH: trang mẫu chạy TRONG CHÍNH FE của phần mềm** (component thật của màn, dùng control / lớp / token lõi thật, nạp DỮ LIỆU GIẢ qua một nguồn dữ liệu thay thế chỉ bật ở môi trường dev, KHÔNG lọt vào bản phát hành). **Bản mẫu CHỈ làm FE** (dev 2026-12-03): dữ liệu giả là tệp / service giả phía FE theo hình DTO dự kiến; KHÔNG dựng endpoint, DTO, bảng, script SQL hay mã BE nào cho bản mẫu. BE chỉ làm SAU khi dev duyệt bản mẫu, theo hợp đồng dữ liệu rút ra từ chính bản mẫu. Duyệt xong chỉ thay nguồn giả bằng API ⇒ không dựng hai lần, không lệch giữa bản duyệt và màn thật. Agent tự chụp bằng ui-snap (cần tài khoản — hỏi ở đầu phiên, S4) và so với «Yêu cầu UI tích luỹ» trước khi báo dev. Dự phòng khi FE chưa chạy được / chưa có tài khoản ui-snap: canvas Claude Design (dựng từ Design System của lõi, S5) hoặc HTML tĩnh dùng giá trị token lõi; wireframe ASCII chỉ là phụ lục.
>    *(Thêm 2026-12-03, dev PMS: bản HTML tĩnh của hộp Chi tiết đơn tốn ~290 nghìn token rồi bỏ đi, FE vẫn phải dựng lại từ đầu; trang mẫu trong FE thật khớp hơn và rẻ hơn tính cả vòng.)*
> 4. Ánh xạ control (S2: bố cục trước, control sau; thiếu ⇒ gần nhất + đề xuất lõi).
> 5. Tự kiểm từng dòng «Yêu cầu UI tích luỹ» + ước lượng vừa màn 1366×768 (ô bắt buộc không cuộn).

**Khuôn `ui-design.md`:** thêm hai mục bắt buộc «Yêu cầu UI của dev (tích luỹ)» (bảng: # · yêu cầu · nguồn / vòng · trạng thái) và «Bản nhìn được» (đường dẫn canvas / HTML + ngày dev duyệt).

---

## S4. `_bmad/custom/fe/docs/fe-ui-snap.md` + `vibe.prompt.md` — agent TỰ NHÌN màn trước khi báo dev

**Chỗ:** `fe-ui-snap.md` §1 bảng «Khi nào chạy» và §2; `vibe.prompt.md` postflight khi đổi giao diện.

**Thay bằng:**
> - Đổi giao diện màn NGHIỆP VỤ (S1) ⇒ ui-snap **BẮT BUỘC** trước khi báo dev; so ảnh với «Bản nhìn được» + từng dòng «Yêu cầu UI tích luỹ»; ghi kết quả vào báo cáo. `ui-snap=skip` chỉ hợp lệ khi FE tắt.
> - Thiếu tài khoản ⇒ hỏi dev NGAY Ở ĐẦU PHIÊN (lần chạm giao diện đầu tiên), không đợi tới cuối.
> - **Điều phối:** dev chê BỐ CỤC ⇒ cập nhật «Yêu cầu UI tích luỹ» rồi QUAY LẠI S3 bước 2–3 (vẽ lại khối, dev duyệt), KHÔNG vá từng điểm trên bản đang chạy. Dev chê CHI TIẾT (chữ, độ rộng cột, căn chỉnh) ⇒ sửa thẳng, gom mọi điểm của cùng ảnh trong MỘT lượt.

---

## S5. (Khuyến nghị) Design System của lõi trên Claude Design

Dựng một Design System trên Claude Design từ lõi FE (token màu / khoảng cách / bo góc / chữ, ct-field, g-button, g-simple-table, cỡ hộp dialog, `.g-fg` / `.g-card`). Canvas vẽ từ đó dùng đúng hình và tên của lõi ⇒ FE dựng lại gần 1:1, không phải dịch tay. Đi kèm: đề nghị lõi thêm `stepper` (bộ chọn số −/+) và cỡ nút gọn cho khe tiêu đề (phiếu `yeu-cau-loi-2026-12-03-tu-pms.md` mục 8, 12, 15 — stepper mục 9 lõi đã có).

---

## Đã làm ở phía PMS (không cần lõi)
- `hms-pms/_contracts/_plan/lessons.md` #31 (pt-dev / pt-rev đọc đầu lượt).
- `hms-pms/_contracts/modules/Reservation/ui-design.md`: bảng «Yêu cầu UI của dev (tích luỹ)» 16 dòng cho form Tạo đơn.
- Bộ nhớ của trợ lý: bố cục theo canvas dev duyệt; lõi thiếu control ⇒ control gần nhất + phiếu lõi.
