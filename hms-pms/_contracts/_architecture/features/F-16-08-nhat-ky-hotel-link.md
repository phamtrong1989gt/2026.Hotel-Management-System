---
id: F-16-08
name: Nhật ký Hotel Link
module: Channel
module_no: 16
actor: QUAN_LY — Quản lý khách sạn; Quản trị viên
trang_thai: chot
ma: da-sinh
sources: [doc/modules/MOD-16_ket-noi-kenh-ban/04_F08_theo-doi-nhat-ky-va-doi-soat.md, A-206, A-207, A-255]
tables:
  - sql-table/ChannelSyncLog.sql | doc-ghi
  - sql-table/Hotel.sql | chi-doc
enums: [EChannelSyncOp, EChannelSyncResult]
open: []
---

# F-16-08 — Nhật ký Hotel Link

## Mục tiêu
Xem lại PMS đã gửi gì, Hotel Link trả gì, và chép được dữ liệu gửi nhận để gửi cho bộ phận hỗ trợ của Hotel Link.

## Tiền điều kiện
- Có quyền xem màn Đồng bộ.

## Luồng chính
1. Ở màn Đồng bộ bấm «Nhật ký Hotel Link»: hộp danh sách phân trang, mới nhất trước.
2. Bấm «Dữ liệu gửi nhận» ở dòng: xem hai khối gửi và nhận, chép cả hai.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-16-08-1 | Một dòng mỗi lượt việc: đẩy có ô thay đổi hoặc lỗi; nhận có đơn mới hoặc lỗi; báo đã nhận; lấy loại phòng; kiểm tra kết nối. Lượt tự động không có gì mới thì không ghi. | A-255 |
| R-16-08-2 | Lỗi tự động lặp lại giống hệt (cùng việc, cùng mã lỗi, cùng câu) chỉ ghi tối đa một dòng mỗi giờ cho một khách sạn. | BR-M16-022 |
| R-16-08-3 | Dữ liệu gửi nhận bỏ `Credential`, mã thông báo, và che tên, điện thoại, email, địa chỉ của khách bằng «***». Mỗi khối cắt ở 100.000 ký tự, cắt thì ghi «(đã cắt)». | BR-M16-021 |
| R-16-08-4 | Danh sách không trả hai cột dữ liệu gửi nhận; chỉ trả khi mở từng dòng. | DC-14 |
| R-16-08-5 | Lọc theo việc, người chạy (gồm «Tự động»), kết quả, phạm vi, ghi chú, khoảng thời gian; phân trang 20 / 50 / 100 ở máy chủ. | UI bản mẫu |
| R-16-08-6 | Giữ 90 ngày; dọn mỗi ngày một lần trong job đẩy. Không có nút xoá. | BR-M16-022, CF-37 |

## Ngoại lệ & mã lỗi
| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Dòng đã bị dọn khi đang mở | NOT_FOUND | «Dữ liệu không tồn tại» |

## Phạm vi dữ liệu & quyền
- `ChannelSync/Index` xem danh sách; `ChannelSync/Detail` xem dữ liệu gửi nhận. Chỉ dòng của khách sạn đang mở.

## Tác động bảng
| Bảng | Thao tác | Cột |
|---|---|---|
| `ChannelSyncLog` | SELECT / DELETE | mọi cột; xoá dòng quá 90 ngày |
| `Hotel` | SELECT | khách sạn đang mở |

## Giao diện
[dev duyệt 2026-12-30] Hộp `dialog-2xl` «Nhật ký Hotel Link» và hộp `dialog-lg` «Dữ liệu gửi nhận» của bản mẫu `/sample/channel-sync`.

## Còn mở
- Không có.
