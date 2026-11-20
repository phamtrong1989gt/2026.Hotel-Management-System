# features/ — danh mục chức năng (MỘT chức năng, MỘT tệp)

> **Tầng giữa** *kiến trúc* (bảng, quy trình, API) và *module* (đơn vị sinh mã). Mỗi chức năng nói rõ: ai dùng · dùng **bảng nào** (đường dẫn `sql-table/`) · logic nghiệp vụ **từng bước**. Prompt module (`_contracts/_plan/prompts/NN-*.md`) chỉ **trỏ** vào đây, không chép lại.
> **Chạy công cụ:** các lệnh `node scripts/…` dưới đây chạy ở thư mục **DỰ ÁN** (thư mục chứa `workspace.json`, thường là thư mục anh em của repo phần mềm), KHÔNG phải ở repo phần mềm (repo phần mềm không có `scripts/features`, `scripts/sql-table`). Truyền `--app <Mã>` (`<Mã>` = `code` trong `app.yaml` của repo này) — không truyền thì dự án nhiều phần mềm tự rơi về phần mềm mặc định (BDS), dễ đọc nhầm hồ sơ phần mềm khác. Kho gộp cũ chưa tách: chạy ở gốc kho.
> Kiểm khuôn bằng `node scripts/features/check-features.mjs --app <Mã>`; sinh chỉ mục bằng `--index`; gợi ý khối cho prompt module bằng `--suggest <số module>`; chứng minh bộ kiểm không "xanh giả" bằng `--selftest`.

## Tên tệp & mã
`F-<số module 2 chữ số>-<số thứ tự 2 chữ số>-<slug>.md`, ví dụ `F-02-03-gui-duyet.md`. `id` trong front matter = phần `F-NN-NN` của tên tệp.

## Front matter (bắt buộc đủ — máy đọc được)
```
---
id: F-02-03
name: Gửi duyệt đơn
module: OrderApproval             # = thư mục spec = module: = tên controller (một tên duy nhất)
module_no: 2
actor: STAFF — Nhân viên
trang_thai: chot                  # chot | de-xuat | cho-quyet | khung | hoan
ma: chua-sinh                     # chua-sinh | da-sinh | tam-dong   (mã của chức năng này đã có chưa)
sources: [08 §4, 14 §2.1.5]       # tệp § mục trong _architecture hoặc quyết định A-xx / yêu cầu R-x
tables:                           # MỖI bảng chức năng đụng tới — đường dẫn tương đối từ _architecture/
  - sql-table/Order.sql | doc-ghi
  - sql-table/OrderAction.sql | ghi
enums: [EOrderStatus]             # tên trong enums.md (cột "Tên trong tài liệu")
open: []                          # mã câu hỏi còn mở (O-x, Q-xx) — rỗng nếu không còn
---
```
- `trang_thai`: **chot** = nguồn đã ✅ hoặc dev chốt · **de-xuat** = ◐ theo đề xuất, chờ xác nhận · **cho-quyet** = ⚠ còn mở, chưa sinh mã · **khung** = chỉ dựng khung / nút giữ chỗ (đã chốt hành vi "đang xây dựng"), logic thật làm sau · **hoan** = ⏸ ngoài phạm vi đợt này, không sinh.
- vai trò bảng trong chức năng: **chi-doc** · **ghi** (chỉ INSERT/UPDATE, không đọc để trả ra) · **doc-ghi**. (Ở prompt module còn có **chu-dinh-nghia** = module giữ entity + cấu hình EF + repository của bảng.)

## Thân tệp — chín mục, ĐÚNG THỨ TỰ, mục không áp dụng thì ghi "Không áp dụng"
1. `## Mục tiêu` — 1–3 câu.
2. `## Tiền điều kiện` — trạng thái dữ liệu / quyền cần có.
3. `## Luồng chính` — bước đánh số (người dùng làm gì → hệ thống làm gì).
4. `## Quy tắc nghiệp vụ` — bảng `| Mã | Quy tắc | Nguồn |`; mã `R-<mod>-<stt>-<k>` (ví dụ `R-02-03-3`), mỗi quy tắc MỘT dòng, kiểm được.
5. `## Ngoại lệ & mã lỗi` — bảng `| Tình huống | Mã lỗi | Hành vi |`.
6. `## Phạm vi dữ liệu & quyền` — ai thấy dòng nào; hành động quyền cần gán.
7. `## Tác động bảng` — bảng `| Bảng | Thao tác | Cột |`: INSERT / UPDATE / SELECT cột nào.
8. `## Giao diện` — chức năng thuần BE ghi "Không áp dụng". Chức năng **có màn / khối / nút** phải có **đề xuất UI/UX đủ để dev xem và chỉnh trước khi sinh mã** (luật D1–D3, [rules.md](../_session/rules.md)): loại màn trong khung FE và cỡ hộp thoại · luồng giữa các màn · bố cục khối / tab · ô (nhãn, bắt buộc hay không, loại ô) · nút (kiểu, khi nào hiện / khoá) · trạng thái rỗng, lỗi, chế độ đọc · thông báo lỗi và xác nhận · hình phác bằng chữ · bảng "Điểm cần dev quyết" (mã · đề xuất · phương án khác). Dòng đầu mục có nhãn `[AI đề xuất — chờ dev duyệt, O-x]` cho tới khi dev duyệt (rồi đổi thành `[dev duyệt YYYY-MM-DD]`). Chỉ mô tả hành vi và giao diện, không viết mã.
9. `## Còn mở` — câu hỏi, giả định đang dùng.

## Nguyên tắc viết
- **Bám nguồn:** mỗi quy tắc có nguồn (`08 §4`, `A-08`…). Chưa có nguồn thì ghi `[AI đề xuất]` và đặt `trang_thai: de-xuat`.
- **Giao diện phải có đề xuất (luật D):** liệt kê tên khối không đủ. Chọn trong thứ khung FE có (catalog, các loại màn, công thức mẫu); thứ chưa có tiền lệ phải nói rõ kèm phương án thay thế; không viết "khung không làm được" khi chưa kiểm. Giao diện phải khớp luồng và quy tắc của chính chức năng.
- **Một sự thật một chỗ:** DDL ở `sql-table/`, giá trị enum ở `enums.md`, chức năng ở đây. Không chép cột / giá trị sang tệp này — chỉ nêu tên.
- **Độc lập giữa module:** chức năng của các module cùng cấp giống nhau vẫn viết riêng, không "xem F-NN-xx" (để giao mỗi dev một module, không chờ nhau).
- Đổi quy tắc ⇒ sửa tệp này trước, rồi mới sửa mã / prompt.

[Chỉ mục](_index.md) (sinh tự động bởi `scripts/features/check-features.mjs --app <Mã> --index`).
