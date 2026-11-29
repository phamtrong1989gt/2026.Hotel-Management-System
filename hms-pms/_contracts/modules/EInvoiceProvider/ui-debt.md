---
module: EInvoiceProvider
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-11-28
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — EInvoiceProvider

> Dev chốt 2026-11-28 (prep-prompt mục DEV CHỐT): thiết kế UI/UX của màn PHỨC TẠP được HOÃN, sinh bản CƠ BẢN theo `ux/kinds` + control có sẵn, không CSS riêng. Tệp này là sổ nợ; chạy `/ui-design EInvoiceProvider --tra-no` khi trả.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE |
|---|---|---|---|---|
| M2 — Hộp thêm / sửa cấu hình nhà cung cấp | form-dialog `dialog-lg` | 9 ô chung + tới 5 khoá riêng đổi theo nhà cung cấp · 2 nhóm · ô phụ thuộc: khoá ô khi dòng đã dùng, trạng thái «Đã đặt» / «Xoá giá trị» · 0 lưới con | ô phụ thuộc, ≥ 5 ô và ≥ 2 nhóm | `FE/src/app/features/main/einvoice-provider/form/einvoice-provider-form.component.{ts,html}` |
| M1 — Trang cấu hình hoá đơn điện tử | `settings-page` ba thẻ | lưới cấu hình + form thiết lập 6 ô + bảng khả năng | trang nhiều nhóm | `FE/src/app/features/main/einvoice-provider/einvoice-provider.component.{ts,html}` · bảng khả năng `capability/` |

## Điểm bản cơ bản chưa đạt mục Giao diện (xử khi trả nợ)
Ghi 2026-11-28 sau lượt FE; chưa xem trên trình duyệt.
1. M1 thẻ Thiết lập: dòng «Cập nhật lần cuối» không có «bởi [tên]» — hợp đồng chỉ trả `updatedUser` (Id), không trả tên.
2. M1 thẻ Bộ chuyển đổi: cột «Kiểu phát hành» và «Xem file hoá đơn» hiện nguyên câu mô tả khả năng (1) / (20) thay vì «một bước / hai bước», «Có / Không» — bảng khả năng không có cờ cấu trúc cho hai mục này.
3. M2: mọi khoá riêng là ô chữ (chưa dựng ô số / công tắc theo `dataType`; ba bộ hiện khai toàn khoá chữ). Trạng thái «Đã đặt» / «Chưa đặt» nằm ở ghi chú dưới ô, chưa cạnh ô.
4. M2: lỗi của máy chủ ở ô chọn và ô ngày giờ hiện ở ghi chú đầu hộp (control lõi không vẽ lỗi máy chủ dưới ô).
5. M3: danh sách hoá đơn đã ký chưa phát hành là câu chữ trong hộp xác nhận của lõi, chưa phải `g-note` riêng cuộn được.
6. Màn Ánh xạ mức thuế, xác nhận xoá: hộp xác nhận của `g-dialog-footer` (câu hỏi + hậu quả, nút «Đồng ý» / «Không», không tiêu đề riêng) thay cho `dialog-sm` có tiêu đề và nút «Xoá» / «Huỷ».
7. Màn Ánh xạ mức thuế: lỗi máy chủ của ô «Mức thuế» / «Loại thuế suất» hiện ở đầu hộp; nút «Thêm ba mức phổ biến» ở đầu trang chỉ khoá khi đang chạy, không quay (nút đầu trang của lõi không có trạng thái nạp).
8. Tệp FE của màn Ánh xạ mức thuế (không nợ UI phức tạp): `FE/src/app/features/main/einvoice-tax-rate-map/`.

## Trả nợ
1. `/ui-design EInvoiceProvider --tra-no` → viết `ui-design.md`; `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe`. GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`.
