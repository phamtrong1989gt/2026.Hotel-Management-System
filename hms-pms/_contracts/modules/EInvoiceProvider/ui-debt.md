---
module: EInvoiceProvider
trang_thai: da-tra         # no | dang-lam | da-tra
ghi_ngay: 2026-11-28
tra_ngay: 2026-12-15       # điền khi da-tra
---
# Nợ UI/UX — EInvoiceProvider

> Dev chốt 2026-11-28 (prep-prompt mục DEV CHỐT): thiết kế UI/UX của màn PHỨC TẠP được HOÃN, sinh bản CƠ BẢN theo `ux/kinds` + control có sẵn, không CSS riêng. Tệp này là sổ nợ; chạy `/ui-design EInvoiceProvider --tra-no` khi trả.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE |
|---|---|---|---|---|
| (không còn) | — | — | — | Cả ba màn đã TRẢ 2026-12-15: M1 trang cấu hình · M2 hộp Thêm / Sửa · M5 / M6 hộp Bảng khả năng (số đo cũ của hộp khả năng: 22 dòng · 5 nhóm · 0 ô nhập). |

> M1 đã TRẢ 2026-12-15 (dev chốt bản mẫu bố cục A, decisions #41). **M2 đã TRẢ 2026-12-15** (dev «chốt UI, dựng hộp thật đi», decisions #43; hộp thật dựng theo `ui-design.md`, bản mẫu đã xoá). Hộp Bảng khả năng (M5 / M6) — **đã TRẢ 2026-12-15** (dev «chốt UI, dựng hộp khả năng thật đi», decisions #45; bản mẫu `features/sample/einvoice-provider-capability` đã xoá).
> **ĐÓNG NỢ 2026-12-15:** dev «đóng nợ giao diện einvoice-provider» (decisions #46) ⇒ `trang_thai: da-tra`, `tra_ngay: 2026-12-15`, dòng D-76 ở `_plan/MODULES.md`.
> M2 (đã trả): trạng thái «Đã đặt» / «Chưa đặt» nay nằm CẠNH ô (cột Trạng thái của bảng «Tài khoản và khoá»); khoá theo `dataType` (hiện chỉ có khoá chữ) và lỗi máy chủ của ô chọn / ngày giờ (mục 3, 4 bên dưới) giữ nguyên.

## Điểm bản cơ bản chưa đạt mục Giao diện (xử khi trả nợ)
Ghi 2026-11-28 sau lượt FE; chưa xem trên trình duyệt.
**Lúc đóng nợ (2026-12-15):** mục 1–5 còn tồn như mô tả (kiểm lại trong mã: model còn `updatedUser` là Id, cột «Kiểu phát hành» của thẻ Bộ chuyển đổi vẫn là câu khả năng, khoá riêng toàn ô chữ, lỗi máy chủ của ô chọn / ngày giờ ở ghi chú đầu hộp, hộp xác nhận lõi cho danh sách hoá đơn chưa phát hành) — KHÔNG xử trong đợt trả nợ này, không chặn đóng. Mục 6–8 thuộc màn Ánh xạ mức thuế, xử theo sổ của màn đó (decisions #40 / #44).
1. M1 thẻ Thiết lập: dòng «Cập nhật lần cuối» không có «bởi [tên]» — hợp đồng chỉ trả `updatedUser` (Id), không trả tên.
2. M1 thẻ Bộ chuyển đổi: cột «Kiểu phát hành» và «Xem file hoá đơn» vẫn là câu mô tả khả năng (1) / (20) (nay xuống dòng, không cắt «…») thay vì «một bước / hai bước», «Có / Không» — bảng khả năng không có cờ cấu trúc cho hai mục này.
3. M2: mọi khoá riêng là ô chữ (chưa dựng ô số / công tắc theo `dataType`; ba bộ hiện khai toàn khoá chữ). (Trạng thái «Đã đặt» / «Chưa đặt» đã chuyển cạnh ô 2026-12-15.)
4. M2: lỗi của máy chủ ở ô chọn và ô ngày giờ hiện ở ghi chú đầu hộp (control lõi không vẽ lỗi máy chủ dưới ô).
5. M3: danh sách hoá đơn đã ký chưa phát hành là câu chữ trong hộp xác nhận của lõi, chưa phải `g-note` riêng cuộn được.
6. Màn Ánh xạ mức thuế, xác nhận xoá: hộp xác nhận của `g-dialog-footer` (câu hỏi + hậu quả, nút «Đồng ý» / «Không», không tiêu đề riêng) thay cho `dialog-sm` có tiêu đề và nút «Xoá» / «Huỷ».
7. Màn Ánh xạ mức thuế: lỗi máy chủ của ô «Mức thuế» / «Loại thuế suất» hiện ở đầu hộp; nút «Thêm ba mức phổ biến» ở đầu trang chỉ khoá khi đang chạy, không quay (nút đầu trang của lõi không có trạng thái nạp).
8. Tệp FE của màn Ánh xạ mức thuế (không nợ UI phức tạp): `FE/src/app/features/main/einvoice-tax-rate-map/`.

## Trả nợ
1. `/ui-design EInvoiceProvider --tra-no` → viết `ui-design.md`; `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe`. GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`.
