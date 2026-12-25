---
module: Room
trang_thai: no            # no | dang-lam | da-tra
ghi_ngay: 2026-11-23
tra_ngay:                 # điền khi da-tra
---
# Nợ UI/UX — Room

> Dev chốt 2026-11-22 (prep-prompt mục 9, `decisions.md` #9): hộp M2 «Thêm / sửa phòng» và hộp M3 «Tạo theo dải» là màn PHỨC TẠP ⇒ thiết kế UI/UX HOÃN, lượt này sinh bản CƠ BẢN theo `ux/kinds` (không `pt-ui`). Tệp này là sổ nợ; chạy `/ui-design Room --tra-no` khi trả. Cả ba module của lượt (`Room`, `RoomConnection`, `RoomAdvancedNote`) chung MỘT màn FE nên MỘT sổ nợ ở đây.

> Cập nhật 2026-12-09 (đợt «dễ nhập», decisions #37): hộp M2 gộp còn hai nhóm «Thông tin phòng» · «Tuỳ chọn khác»; hộp M3 còn ba nhóm «Vị trí và loại» · «Cách đặt mã» · «Tuỳ chọn khác»; hộp Thêm bỏ hai khối con bị khoá (một dòng gợi ý); «Xem trước» không khoá theo lỗi. Số đo bảng dưới là của bản cơ bản ban đầu.

## Màn còn nợ
| Màn | Loại khung FE | Số đo (ô · nhóm · ô phụ thuộc · lưới con · tab) | Tiêu chí chạm | Tệp FE đã sinh |
|---|---|---|---|---|
| M2 — Hộp thêm / sửa phòng | form-dialog (Thêm `dialog-lg`, Sửa `dialog-xl` vì có hai khối con) | 6 ô nhập (Khu vực · Tầng · Loại phòng · Mã · Thứ tự · Trạng thái) + 3 ô buồng phòng chỉ hiện · 0 nhóm có tiêu đề · 1 ô phụ thuộc (Tầng theo Khu vực, `select-api` + `filterParam`) · 2 lưới con nhỏ có nút ghi (Phòng thông nhau, Ghi chú nâng cao — hiện khi Sửa) · 0 tab · khoá khi sửa: ô Mã khi DC-12 > 0 | ô phụ thuộc + lưới con trong form (hai khối con dựng bằng `g-simple-table` + ô tuỳ biến — ngoài từ vựng, đã báo `_pending`) | `FE/src/app/features/main/room/edit/**`, `room/blocks/**` |
| M3 — Hộp tạo theo dải | form-dialog nhiều bước (Nhập → Xem trước → Kết quả) | 8 ô (Khu vực · Tầng · Loại phòng · Tiền tố · Số bắt đầu · Số lượng · Bước nhảy · Số chữ số) + bảng xem trước (Hợp lệ / Bỏ qua / Chặn) + bảng kết quả phân trang 100 · 1 ô phụ thuộc (Tầng theo Khu vực) · 2 bảng trong hộp · 3 bước | hộp nhiều bước + bảng kết quả trong hộp | `FE/src/app/features/main/room/range/**` |
| M4 — Hộp hàng loạt (Đổi loại phòng / Gán ghi chú) | form-dialog hai chế độ + bảng kết quả (lõi) | 1 ô chọn mỗi chế độ · 0 nhóm | (không phức tạp — ghi để đối chiếu khi trả nợ M2 / M3) | `FE/src/app/features/main/room/bulk/**` |

## Gợi ý sớm
- **ĐÃ TRẢ MỘT PHẦN 2026-12-24 (review UX S7):** FE nạp sẵn danh sách Khu vực / Tầng / Loại phòng cho ô lọc (Tầng nạp theo từng khu vực, nhãn «Khu · Tầng» khi tên tầng trùng) nên Tầng không còn phải lọc Khu vực trước; chỉ khi một danh sách chạm trần 20 dòng thì FE quay về cách cũ dưới đây (BE vẫn chưa nhận lọc tầng không kèm khu vực — việc BE, xem backlog). — Ô Tầng phụ thuộc Khu vực ở LƯỚI chỉ lọc được sau khi lọc Khu vực (FE dựng lại `find.apiUrl` kèm `?zoneId=`) — khi thiết kế lại, nếu muốn lọc Tầng độc lập cần BE nhận lọc tầng không kèm khu vực (hỏi dev; xem `_pending` «ô chọn phụ thuộc select-api»).
- Hộp «Vẫn lưu» / «Chặn» của cổng GATE-08 ở nút Lưu (Sửa) dùng `ConfirmationDialogComponent` + `countConfirmDialogConfig` (decisions #13 / #23) — giữ một xác nhận cho cả cảnh báo đếm tham chiếu lẫn cảnh báo cổng.
- Hai khối con cùng nằm trong hộp Sửa, mỗi khối một lưới nhỏ + nút Thêm / Gỡ; không route / menu riêng.
- «Chọn tất cả N phòng khớp bộ lọc» chưa có (BE chỉ nhận `SelectedIds`) — việc khác UI, cần quyết định riêng.

## Trả nợ
1. `/ui-design Room --tra-no` → viết `ui-design.md` (có mục 8 «VIỆC ÁP DỤNG»); `trang_thai: dang-lam`.
2. Dev duyệt → áp bằng `/vibe` (`spec-update` nếu đổi `screens.yaml`, `pt-dev` FE, `fe-review`, `pt-rev` đối chiếu `ui-design.md`). GIỮ route / API / tên trường.
3. Sạch ⇒ `trang_thai: da-tra`, điền `tra_ngay`, thêm dòng `D-xx` ở `MODULES.md`.
