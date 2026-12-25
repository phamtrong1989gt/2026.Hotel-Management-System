---
id: SRS-ACTION-CODES
type: appendix
title: Phụ lục mã hành động của 16 module
version: 0.1
status: draft
updated: 2026-11-20
---

# Phụ lục mã hành động của 16 module

- File này do công cụ `SRS/_session/tools/gen-action-appendix.js` sinh từ các bảng Hành động của file module; không sửa tay. Chạy lại công cụ sau mỗi lần sửa file module.
- Mã hành động có dạng `Mxx-Fnn-ĐỘNG_TỪ` (CR-04). Core dùng danh sách này để cấu hình quyền theo nút khi bật phân quyền. Giai đoạn 1 luồng phẳng (D12). Hành động nhạy cảm và quy tắc kế thừa quyền (`inherit_from`, `default: deny`) ghi ở mục 12 của hợp đồng luồng và ở mục 2 của từng module.
- Tổng: 485 mã hành động ở 16 module.

## MOD-01 Danh mục dùng chung (29 mã)

| Mã hành động | Chức năng |
|---|---|
| `M01-F01-ADD` | M01-F01 Quốc tịch |
| `M01-F01-DELETE` | M01-F01 Quốc tịch |
| `M01-F01-EDIT` | M01-F01 Quốc tịch |
| `M01-F01-VIEW` | M01-F01 Quốc tịch |
| `M01-F02-ADD` | M01-F02 Hạng khách |
| `M01-F02-DELETE` | M01-F02 Hạng khách |
| `M01-F02-EDIT` | M01-F02 Hạng khách |
| `M01-F02-VIEW` | M01-F02 Hạng khách |
| `M01-F03-ADD` | M01-F03 Đơn vị tính |
| `M01-F03-DELETE` | M01-F03 Đơn vị tính |
| `M01-F03-EDIT` | M01-F03 Đơn vị tính |
| `M01-F03-VIEW` | M01-F03 Đơn vị tính |
| `M01-F04-ADD` | M01-F04 Nguồn đặt phòng |
| `M01-F04-DELETE` | M01-F04 Nguồn đặt phòng |
| `M01-F04-EDIT` | M01-F04 Nguồn đặt phòng |
| `M01-F04-VIEW` | M01-F04 Nguồn đặt phòng |
| `M01-F05-ADD` | M01-F05 Ghi chú nâng cao |
| `M01-F05-DELETE` | M01-F05 Ghi chú nâng cao |
| `M01-F05-EDIT` | M01-F05 Ghi chú nâng cao |
| `M01-F05-SAVE_AND_NEW` | M01-F05 Ghi chú nâng cao |
| `M01-F05-VIEW` | M01-F05 Ghi chú nâng cao |
| `M01-F06-ADD` | M01-F06 Loại khiếu nại |
| `M01-F06-DELETE` | M01-F06 Loại khiếu nại |
| `M01-F06-EDIT` | M01-F06 Loại khiếu nại |
| `M01-F06-VIEW` | M01-F06 Loại khiếu nại |
| `M01-F07-ADD` | M01-F07 Hình thức thanh toán |
| `M01-F07-DELETE` | M01-F07 Hình thức thanh toán |
| `M01-F07-EDIT` | M01-F07 Hình thức thanh toán |
| `M01-F07-VIEW` | M01-F07 Hình thức thanh toán |

## MOD-02 Cấu hình khách sạn và danh mục bán (64 mã)

| Mã hành động | Chức năng |
|---|---|
| `M02-F01-ADD` | M02-F01 Khách sạn |
| `M02-F01-EDIT` | M02-F01 Khách sạn |
| `M02-F01-SETTING_EDIT` | M02-F01 Khách sạn |
| `M02-F01-VIEW` | M02-F01 Khách sạn |
| `M02-F02-ADD` | M02-F02 Khu vực |
| `M02-F02-DELETE` | M02-F02 Khu vực |
| `M02-F02-EDIT` | M02-F02 Khu vực |
| `M02-F02-VIEW` | M02-F02 Khu vực |
| `M02-F03-ADD` | M02-F03 Tầng |
| `M02-F03-DELETE` | M02-F03 Tầng |
| `M02-F03-EDIT` | M02-F03 Tầng |
| `M02-F03-VIEW` | M02-F03 Tầng |
| `M02-F04-ADD` | M02-F04 Loại phòng |
| `M02-F04-DELETE` | M02-F04 Loại phòng |
| `M02-F04-EDIT` | M02-F04 Loại phòng |
| `M02-F04-VIEW` | M02-F04 Loại phòng |
| `M02-F05-ADD` | M02-F05 Phòng |
| `M02-F05-ADD_RANGE` | M02-F05 Phòng |
| `M02-F05-BULK_BLOCK` | M02-F05 Phòng |
| `M02-F05-BULK_CHANGE_TYPE` | M02-F05 Phòng |
| `M02-F05-BULK_DISABLE` | M02-F05 Phòng |
| `M02-F05-BULK_NOTE` | M02-F05 Phòng |
| `M02-F05-DELETE` | M02-F05 Phòng |
| `M02-F05-EDIT` | M02-F05 Phòng |
| `M02-F05-IMPORT` | M02-F05 Phòng |
| `M02-F05-VIEW` | M02-F05 Phòng |
| `M02-F06-ADD` | M02-F06 Khoá phòng |
| `M02-F06-CLOSE` | M02-F06 Khoá phòng |
| `M02-F06-EXTEND` | M02-F06 Khoá phòng |
| `M02-F06-VIEW` | M02-F06 Khoá phòng |
| `M02-F07-ADD` | M02-F07 Phòng thông nhau |
| `M02-F07-DELETE` | M02-F07 Phòng thông nhau |
| `M02-F07-VIEW` | M02-F07 Phòng thông nhau |
| `M02-F08-ADD` | M02-F08 Ghi chú nâng cao gắn phòng |
| `M02-F08-DELETE` | M02-F08 Ghi chú nâng cao gắn phòng |
| `M02-F08-VIEW` | M02-F08 Ghi chú nâng cao gắn phòng |
| `M02-F09-ADD` | M02-F09 Loại dịch vụ |
| `M02-F09-DELETE` | M02-F09 Loại dịch vụ |
| `M02-F09-EDIT` | M02-F09 Loại dịch vụ |
| `M02-F09-VIEW` | M02-F09 Loại dịch vụ |
| `M02-F10-ADD` | M02-F10 Dịch vụ |
| `M02-F10-DELETE` | M02-F10 Dịch vụ |
| `M02-F10-EDIT` | M02-F10 Dịch vụ |
| `M02-F10-EDIT_PRICING` | M02-F10 Dịch vụ |
| `M02-F10-VIEW` | M02-F10 Dịch vụ |
| `M02-F11-ADD` | M02-F11 Sản phẩm và liên kết với dịch vụ |
| `M02-F11-DELETE` | M02-F11 Sản phẩm và liên kết với dịch vụ |
| `M02-F11-EDIT` | M02-F11 Sản phẩm và liên kết với dịch vụ |
| `M02-F11-EDIT_PRICING` | M02-F11 Sản phẩm và liên kết với dịch vụ |
| `M02-F11-VIEW` | M02-F11 Sản phẩm và liên kết với dịch vụ |
| `M02-F12-ADD` | M02-F12 Gán dịch vụ cấu hình |
| `M02-F12-DELETE` | M02-F12 Gán dịch vụ cấu hình |
| `M02-F12-EDIT` | M02-F12 Gán dịch vụ cấu hình |
| `M02-F12-VIEW` | M02-F12 Gán dịch vụ cấu hình |
| `M02-F13-ADD` | M02-F13 Thuế và phí |
| `M02-F13-DELETE` | M02-F13 Thuế và phí |
| `M02-F13-EDIT` | M02-F13 Thuế và phí |
| `M02-F13-VIEW` | M02-F13 Thuế và phí |
| `M02-F14-VIEW` | M02-F14 Kiểm tra sẵn sàng khách sạn |
| `M02-F15-COPY` | M02-F15 Sao chép danh mục từ khách sạn khác |
| `M02-F16-ADD` | M02-F16 Danh mục kho |
| `M02-F16-DELETE` | M02-F16 Danh mục kho |
| `M02-F16-EDIT` | M02-F16 Danh mục kho |
| `M02-F16-VIEW` | M02-F16 Danh mục kho |

## MOD-03 Khách hàng và đối tác (20 mã)

| Mã hành động | Chức năng |
|---|---|
| `M03-F01-ADD` | M03-F01 Nhóm nguồn khách |
| `M03-F01-DELETE` | M03-F01 Nhóm nguồn khách |
| `M03-F01-EDIT` | M03-F01 Nhóm nguồn khách |
| `M03-F01-VIEW` | M03-F01 Nhóm nguồn khách |
| `M03-F02-ADD` | M03-F02 Đối tác |
| `M03-F02-DELETE` | M03-F02 Đối tác |
| `M03-F02-EDIT` | M03-F02 Đối tác |
| `M03-F02-LOOKUP_TAX` | M03-F02 Đối tác |
| `M03-F02-VIEW` | M03-F02 Đối tác |
| `M03-F03-ADD` | M03-F03 Khách hàng |
| `M03-F03-CREATE_PARTNER` | M03-F03 Khách hàng |
| `M03-F03-DELETE` | M03-F03 Khách hàng |
| `M03-F03-EDIT` | M03-F03 Khách hàng |
| `M03-F03-VIEW` | M03-F03 Khách hàng |
| `M03-F04-EDIT` | M03-F04 Đồng ý nhận thông báo |
| `M03-F04-VIEW` | M03-F04 Đồng ý nhận thông báo |
| `M03-F05-ANONYMIZE` | M03-F05 Ẩn danh hoá khách |
| `M03-F05-ANONYMIZE_BATCH` | M03-F05 Ẩn danh hoá khách |
| `M03-F07-MERGE` | M03-F07 Gộp khách |
| `M03-F08-COPY` | M03-F08 Sao chép hồ sơ khách từ khách sạn khác |

## MOD-04 Bảng giá (22 mã)

| Mã hành động | Chức năng |
|---|---|
| `M04-F01-APPLY` | M04-F01 Giá theo ngày |
| `M04-F01-COPY_PRICE` | M04-F01 Giá theo ngày |
| `M04-F01-DELETE` | M04-F01 Giá theo ngày |
| `M04-F01-STAGE` | M04-F01 Giá theo ngày |
| `M04-F01-VIEW` | M04-F01 Giá theo ngày |
| `M04-F02-ADD` | M04-F02 Giá theo giờ |
| `M04-F02-DELETE` | M04-F02 Giá theo giờ |
| `M04-F02-EDIT` | M04-F02 Giá theo giờ |
| `M04-F02-ITEM_ADD` | M04-F02 Giá theo giờ |
| `M04-F02-ITEM_DELETE` | M04-F02 Giá theo giờ |
| `M04-F02-ITEM_EDIT` | M04-F02 Giá theo giờ |
| `M04-F02-ITEM_VIEW` | M04-F02 Giá theo giờ |
| `M04-F02-SETTING_EDIT` | M04-F02 Giá theo giờ |
| `M04-F02-VIEW` | M04-F02 Giá theo giờ |
| `M04-F03-ADD` | M04-F03 Phụ phí đến sớm và về muộn |
| `M04-F03-DELETE` | M04-F03 Phụ phí đến sớm và về muộn |
| `M04-F03-EDIT` | M04-F03 Phụ phí đến sớm và về muộn |
| `M04-F03-ITEM_ADD` | M04-F03 Phụ phí đến sớm và về muộn |
| `M04-F03-ITEM_DELETE` | M04-F03 Phụ phí đến sớm và về muộn |
| `M04-F03-ITEM_EDIT` | M04-F03 Phụ phí đến sớm và về muộn |
| `M04-F03-ITEM_VIEW` | M04-F03 Phụ phí đến sớm và về muộn |
| `M04-F03-VIEW` | M04-F03 Phụ phí đến sớm và về muộn |

## MOD-05 Sơ đồ phòng và buồng phòng (16 mã)

| Mã hành động | Chức năng |
|---|---|
| `M05-F01-OPEN_CREATE_FORM` | M05-F01 Lịch phòng (kiểu A) |
| `M05-F01-OPEN_RESERVATION` | M05-F01 Lịch phòng (kiểu A) |
| `M05-F01-VIEW` | M05-F01 Lịch phòng (kiểu A) |
| `M05-F02-OPEN_RESERVATION` | M05-F02 Bảng phòng theo tầng (kiểu B) |
| `M05-F02-VIEW` | M05-F02 Bảng phòng theo tầng (kiểu B) |
| `M05-F02-VIEW_ROOM` | M05-F02 Bảng phòng theo tầng (kiểu B) |
| `M05-F03-EDIT` | M05-F03 Cập nhật trạng thái buồng phòng |
| `M05-F03-EDIT_BULK` | M05-F03 Cập nhật trạng thái buồng phòng |
| `M05-F03-EDIT_QUICK` | M05-F03 Cập nhật trạng thái buồng phòng |
| `M05-F03-RESUME_BULK` | M05-F03 Cập nhật trạng thái buồng phòng |
| `M05-F03-RETRY_BULK` | M05-F03 Cập nhật trạng thái buồng phòng |
| `M05-F03-VIEW` | M05-F03 Cập nhật trạng thái buồng phòng |
| `M05-F04-ADD` | M05-F04 Tạo đơn kéo thả cho khách vãng lai |
| `M05-F04-ADD_AND_OPEN` | M05-F04 Tạo đơn kéo thả cho khách vãng lai |
| `M05-F04-SELECT_RANGE` | M05-F04 Tạo đơn kéo thả cho khách vãng lai |
| `M05-F04-SET_MANUAL_PRICE` | M05-F04 Tạo đơn kéo thả cho khách vãng lai |

## MOD-06 Đặt phòng và lưu trú (53 mã)

| Mã hành động | Chức năng |
|---|---|
| `M06-F01-EXPORT` | M06-F01 Xem và tìm đơn |
| `M06-F01-VIEW` | M06-F01 Xem và tìm đơn |
| `M06-F01-VIEW_DETAIL` | M06-F01 Xem và tìm đơn |
| `M06-F02-ADD` | M06-F02 Tạo đơn |
| `M06-F02-ADD_AND_OPEN` | M06-F02 Tạo đơn |
| `M06-F02-ADD_ORDERER` | M06-F02 Tạo đơn |
| `M06-F02-CREATE_BY_ROOM` | M06-F02 Tạo đơn |
| `M06-F02-OVERRIDE_PRICE_GROUP` | M06-F02 Tạo đơn |
| `M06-F02-SET_MANUAL_PRICE` | M06-F02 Tạo đơn |
| `M06-F03-ASSIGN` | M06-F03 Xếp phòng và gán phòng |
| `M06-F03-VIEW` | M06-F03 Xếp phòng và gán phòng |
| `M06-F04-ADD_ROOM` | M06-F04 Sửa đơn |
| `M06-F04-CHANGE_PARTNER` | M06-F04 Sửa đơn |
| `M06-F04-CHANGE_PRICE_GROUP` | M06-F04 Sửa đơn |
| `M06-F04-CHANGE_RENTAL_TYPE` | M06-F04 Sửa đơn |
| `M06-F04-CHANGE_ROOM_TYPE` | M06-F04 Sửa đơn |
| `M06-F04-CONFIRM_HOLD` | M06-F04 Sửa đơn |
| `M06-F04-EDIT` | M06-F04 Sửa đơn |
| `M06-F04-EDIT_ACTUAL_CHECKIN` | M06-F04 Sửa đơn |
| `M06-F04-EDIT_ROOM` | M06-F04 Sửa đơn |
| `M06-F04-EDIT_ROOM_PRICE` | M06-F04 Sửa đơn |
| `M06-F04-SHORTEN_STAY` | M06-F04 Sửa đơn |
| `M06-F05-CHECKIN` | M06-F05 Check-in |
| `M06-F06-MOVE_ROOM` | M06-F06 Đổi phòng |
| `M06-F06-VIEW` | M06-F06 Đổi phòng |
| `M06-F07-CHECKOUT` | M06-F07 Check-out |
| `M06-F07-EDIT_ACTUAL_CHECKOUT` | M06-F07 Check-out |
| `M06-F07-MANUAL_HOUR_PRICE` | M06-F07 Check-out |
| `M06-F07-SHORTEN_STAY` | M06-F07 Check-out |
| `M06-F08-CANCEL` | M06-F08 Huỷ và NoShow |
| `M06-F08-CANCEL_HOLD_ANY` | M06-F08 Huỷ và NoShow |
| `M06-F08-CHARGE_CANCEL_FEE` | M06-F08 Huỷ và NoShow |
| `M06-F08-NOSHOW` | M06-F08 Huỷ và NoShow |
| `M06-F09-ADD` | M06-F09 Khách trong phòng |
| `M06-F09-ADD_NEW` | M06-F09 Khách trong phòng |
| `M06-F09-EDIT` | M06-F09 Khách trong phòng |
| `M06-F09-REMOVE` | M06-F09 Khách trong phòng |
| `M06-F09-TOGGLE_NO_ID` | M06-F09 Khách trong phòng |
| `M06-F09-VIEW` | M06-F09 Khách trong phòng |
| `M06-F10-UNDO_CHECKIN` | M06-F10 Hoàn tác Check-in |
| `M06-F11-OPEN` | M06-F11 Thao tác hàng loạt trên phòng-đơn |
| `M06-F11-PREVIEW` | M06-F11 Thao tác hàng loạt trên phòng-đơn |
| `M06-F11-RESUME` | M06-F11 Thao tác hàng loạt trên phòng-đơn |
| `M06-F11-RETRY` | M06-F11 Thao tác hàng loạt trên phòng-đơn |
| `M06-F11-RUN` | M06-F11 Thao tác hàng loạt trên phòng-đơn |
| `M06-F11-VIEW_LOG` | M06-F11 Thao tác hàng loạt trên phòng-đơn |
| `M06-F12-APPLY` | M06-F12 Xếp phòng tự động |
| `M06-F12-SUGGEST` | M06-F12 Xếp phòng tự động |
| `M06-F13-APPLY` | M06-F13 Nhập danh sách khách từ file |
| `M06-F13-PREVIEW` | M06-F13 Nhập danh sách khách từ file |
| `M06-F13-UPLOAD` | M06-F13 Nhập danh sách khách từ file |
| `M06-F14-UNDO_CHECKOUT` | M06-F14 Hoàn tác Check-out |
| `M06-F15-UNDO_CANCEL` | M06-F15 Hoàn tác Huỷ hoặc NoShow |

## MOD-07 Khai báo lưu trú (17 mã)

| Mã hành động | Chức năng |
|---|---|
| `M07-F01-REFRESH` | M07-F01 Danh sách khách cần khai báo |
| `M07-F01-VIEW` | M07-F01 Danh sách khách cần khai báo |
| `M07-F02-DOWNLOAD` | M07-F02 Xuất file khai báo |
| `M07-F02-EXPORT` | M07-F02 Xuất file khai báo |
| `M07-F02-VIEW` | M07-F02 Xuất file khai báo |
| `M07-F03-CONFIRM` | M07-F03 Xác nhận đã khai báo, xử lý lỗi và khai báo lại |
| `M07-F03-REDECLARE` | M07-F03 Xác nhận đã khai báo, xử lý lỗi và khai báo lại |
| `M07-F03-REPORT_ERROR` | M07-F03 Xác nhận đã khai báo, xử lý lỗi và khai báo lại |
| `M07-F03-RETRY` | M07-F03 Xác nhận đã khai báo, xử lý lỗi và khai báo lại |
| `M07-F03-VIEW` | M07-F03 Xác nhận đã khai báo, xử lý lỗi và khai báo lại |
| `M07-F04-VIEW` | M07-F04 Nhắc khai báo quá hạn |
| `M07-F05-EDIT` | M07-F05 Hạn khai báo và thời hạn lưu |
| `M07-F05-VIEW` | M07-F05 Hạn khai báo và thời hạn lưu |
| `M07-F06-VIEW` | M07-F06 Dữ liệu cá nhân khi ẩn danh hoá và gộp khách |
| `M07-F07-EXPORT` | M07-F07 Danh sách khách lưu trú giao cơ quan công an |
| `M07-F07-PRINT` | M07-F07 Danh sách khách lưu trú giao cơ quan công an |
| `M07-F07-VIEW` | M07-F07 Danh sách khách lưu trú giao cơ quan công an |

## MOD-08 Giao dịch, Folio và thanh toán (35 mã)

| Mã hành động | Chức năng |
|---|---|
| `M08-F01-CLEAR_PAGE_INFO` | M08-F01 Folio và sổ giao dịch của đơn |
| `M08-F01-EDIT_PAGE_INFO` | M08-F01 Folio và sổ giao dịch của đơn |
| `M08-F01-VIEW` | M08-F01 Folio và sổ giao dịch của đơn |
| `M08-F01-VIEW_DETAIL` | M08-F01 Folio và sổ giao dịch của đơn |
| `M08-F02-ADD` | M08-F02 Ghi dịch vụ và bán hàng sản phẩm |
| `M08-F02-ADD_COMPENSATION` | M08-F02 Ghi dịch vụ và bán hàng sản phẩm |
| `M08-F02-ADD_DISCOUNT` | M08-F02 Ghi dịch vụ và bán hàng sản phẩm |
| `M08-F02-ADJUST_PARTIAL` | M08-F02 Ghi dịch vụ và bán hàng sản phẩm (ĐÃ BỎ 2026-12-23, Folio #55 / #68) |
| `M08-F02-BATCH_ADD` | M08-F02 Ghi dịch vụ và bán hàng sản phẩm |
| `M08-F02-EDIT_PRICE` | M08-F02 Ghi dịch vụ và bán hàng sản phẩm |
| `M08-F02-SAVE_AND_NEW` | M08-F02 Ghi dịch vụ và bán hàng sản phẩm |
| `M08-F03-ADD` | M08-F03 Thanh toán, đặt cọc, hoàn tiền và ghi công nợ đối tác |
| `M08-F03-AUTO_ZERO` | M08-F03 Thanh toán, đặt cọc, hoàn tiền và ghi công nợ đối tác |
| `M08-F03-PAY_ALL_BILLS` | M08-F03 Thanh toán, đặt cọc, hoàn tiền và ghi công nợ đối tác |
| `M08-F03-PAY_ON_BEHALF` | M08-F03 Thanh toán, đặt cọc, hoàn tiền và ghi công nợ đối tác |
| `M08-F03-SAVE_AND_NEW` | M08-F03 Thanh toán, đặt cọc, hoàn tiền và ghi công nợ đối tác |
| `M08-F04-CANCEL` | M08-F04 Huỷ giao dịch |
| `M08-F04-REPLACE` | M08-F04 Huỷ giao dịch (ĐÃ BỎ 2026-12-23, Folio #68) |
| `M08-F05-MOVE_FOLIO` | M08-F05 Chuyển trang và chuyển Folio |
| `M08-F05-MOVE_PAGE` | M08-F05 Chuyển trang và chuyển Folio |
| `M08-F06-COMMIT` | M08-F06 Tính tiền phòng hàng loạt |
| `M08-F06-VIEW_DAY` | M08-F06 Tính tiền phòng hàng loạt |
| `M08-F06-VIEW_EAL_IN` | M08-F06 Tính tiền phòng hàng loạt |
| `M08-F06-VIEW_EAL_OUT` | M08-F06 Tính tiền phòng hàng loạt |
| `M08-F06-VIEW_HOUR` | M08-F06 Tính tiền phòng hàng loạt |
| `M08-F07-PRINT` | M08-F07 Phiếu thanh toán Folio |
| `M08-F07-VIEW` | M08-F07 Phiếu thanh toán Folio |
| `M08-F08-ADJUST` | M08-F08 Điều chỉnh sau Check-out hoặc sau đóng ngày |
| `M08-F08-VIEW` | M08-F08 Điều chỉnh sau Check-out hoặc sau đóng ngày |
| `M08-F09-VIEW` | M08-F09 Số dư và kiểm tra điều kiện của Folio |
| `M08-F10-EDIT` | M08-F10 Số trang Folio tối đa (kèm số lượng tối đa của một dòng giao dịch và công tắc nhập tay tiền giờ) |
| `M08-F10-VIEW` | M08-F10 Số trang Folio tối đa (kèm số lượng tối đa của một dòng giao dịch và công tắc nhập tay tiền giờ) |
| `M08-F11-ADD_RECEIPT` | M08-F11 Thu công nợ đối tác |
| `M08-F11-REVERSE` | M08-F11 Thu công nợ đối tác |
| `M08-F11-VIEW` | M08-F11 Thu công nợ đối tác |

## MOD-09 Hoá đơn điện tử (35 mã)

| Mã hành động | Chức năng |
|---|---|
| `M09-F01-ADD` | M09-F01 Lập hoá đơn nháp |
| `M09-F01-DELETE` | M09-F01 Lập hoá đơn nháp |
| `M09-F01-EDIT` | M09-F01 Lập hoá đơn nháp |
| `M09-F01-LOAD_ID_CARD` | M09-F01 Lập hoá đơn nháp |
| `M09-F01-PREVIEW_DRAFT` | M09-F01 Lập hoá đơn nháp |
| `M09-F01-VALIDATE` | M09-F01 Lập hoá đơn nháp |
| `M09-F01-VIEW` | M09-F01 Lập hoá đơn nháp |
| `M09-F01-VIEW_UNINVOICED` | M09-F01 Lập hoá đơn nháp |
| `M09-F02-CANCEL_SIGNED` | M09-F02 Ký và phát hành |
| `M09-F02-ISSUE` | M09-F02 Ký và phát hành |
| `M09-F02-RECONCILE` | M09-F02 Ký và phát hành |
| `M09-F02-RETRY` | M09-F02 Ký và phát hành |
| `M09-F02-SIGN` | M09-F02 Ký và phát hành |
| `M09-F02-SIGN_ISSUE` | M09-F02 Ký và phát hành |
| `M09-F02-VIEW` | M09-F02 Ký và phát hành |
| `M09-F03-ADJUST` | M09-F03 Điều chỉnh, thay thế và huỷ hoá đơn đã phát hành |
| `M09-F03-CANCEL` | M09-F03 Điều chỉnh, thay thế và huỷ hoá đơn đã phát hành |
| `M09-F03-EDIT_ADJUSTMENT` | M09-F03 Điều chỉnh, thay thế và huỷ hoá đơn đã phát hành |
| `M09-F03-REPLACE` | M09-F03 Điều chỉnh, thay thế và huỷ hoá đơn đã phát hành |
| `M09-F03-VIEW` | M09-F03 Điều chỉnh, thay thế và huỷ hoá đơn đã phát hành |
| `M09-F04-ADD` | M09-F04 Cấu hình nhà cung cấp và thiết lập |
| `M09-F04-EDIT` | M09-F04 Cấu hình nhà cung cấp và thiết lập |
| `M09-F04-EDIT_SETTING` | M09-F04 Cấu hình nhà cung cấp và thiết lập |
| `M09-F04-TEST_CONNECTION` | M09-F04 Cấu hình nhà cung cấp và thiết lập |
| `M09-F04-VIEW` | M09-F04 Cấu hình nhà cung cấp và thiết lập |
| `M09-F05-ADD` | M09-F05 Ánh xạ mức thuế |
| `M09-F05-DELETE` | M09-F05 Ánh xạ mức thuế |
| `M09-F05-EDIT` | M09-F05 Ánh xạ mức thuế |
| `M09-F05-SEED_DEFAULT` | M09-F05 Ánh xạ mức thuế |
| `M09-F05-VIEW` | M09-F05 Ánh xạ mức thuế |
| `M09-F06-VIEW` | M09-F06 Tra cứu hoá đơn và nhật ký nhà cung cấp |
| `M09-F06-VIEW_FILE` | M09-F06 Tra cứu hoá đơn và nhật ký nhà cung cấp |
| `M09-F06-VIEW_LOCKS` | M09-F06 Tra cứu hoá đơn và nhật ký nhà cung cấp |
| `M09-F06-VIEW_LOG` | M09-F06 Tra cứu hoá đơn và nhật ký nhà cung cấp |
| `M09-F06-VIEW_PAYLOAD` | M09-F06 Tra cứu hoá đơn và nhật ký nhà cung cấp |

## MOD-10 Ca làm việc (27 mã)

| Mã hành động | Chức năng |
|---|---|
| `M10-F01-EDIT_OPENING` | M10-F01 Mở ca |
| `M10-F01-OPEN` | M10-F01 Mở ca |
| `M10-F01-VIEW` | M10-F01 Mở ca |
| `M10-F02-CLOSE` | M10-F02 Đóng ca |
| `M10-F02-VIEW` | M10-F02 Đóng ca |
| `M10-F02-WITHDRAW` | M10-F02 Đóng ca |
| `M10-F03-APPROVE` | M10-F03 Duyệt chênh lệch ca |
| `M10-F03-REJECT` | M10-F03 Duyệt chênh lệch ca |
| `M10-F03-VIEW` | M10-F03 Duyệt chênh lệch ca |
| `M10-F04-FORCE_CLOSE` | M10-F04 Đóng ca cưỡng bức |
| `M10-F04-VIEW` | M10-F04 Đóng ca cưỡng bức |
| `M10-F05-PRINT` | M10-F05 Danh sách ca và báo cáo bàn giao ca |
| `M10-F05-VIEW` | M10-F05 Danh sách ca và báo cáo bàn giao ca |
| `M10-F05-VIEW_DETAIL` | M10-F05 Danh sách ca và báo cáo bàn giao ca |
| `M10-F06-EDIT` | M10-F06 Ngưỡng chênh lệch và tham số kiểm soát ca |
| `M10-F06-VIEW` | M10-F06 Ngưỡng chênh lệch và tham số kiểm soát ca |
| `M10-F07-VIEW` | M10-F07 Kiểm tra ca cho cổng chặn, mốc đóng ngày và khung nhìn ca |
| `M10-F08-ADD` | M10-F08 Nộp két và chi tiền mặt trong ca |
| `M10-F08-CONFIRM` | M10-F08 Nộp két và chi tiền mặt trong ca |
| `M10-F08-REJECT` | M10-F08 Nộp két và chi tiền mặt trong ca |
| `M10-F08-VIEW` | M10-F08 Nộp két và chi tiền mặt trong ca |
| `M10-F08-VOID` | M10-F08 Nộp két và chi tiền mặt trong ca |
| `M10-F09-ADD` | M10-F09 Danh mục ca |
| `M10-F09-DEACTIVATE` | M10-F09 Danh mục ca |
| `M10-F09-EDIT` | M10-F09 Danh mục ca |
| `M10-F09-REACTIVATE` | M10-F09 Danh mục ca |
| `M10-F09-VIEW` | M10-F09 Danh mục ca |

## MOD-11 Đóng ngày (Night Audit) (11 mã)

| Mã hành động | Chức năng |
|---|---|
| `M11-F01-VIEW` | M11-F01 Ngày hệ thống |
| `M11-F02-CLOSE_DAY` | M11-F02 Đóng ngày |
| `M11-F02-VIEW` | M11-F02 Đóng ngày |
| `M11-F03-REOPEN_DAY` | M11-F03 Mở lại ngày |
| `M11-F03-VIEW` | M11-F03 Mở lại ngày |
| `M11-F04-VIEW` | M11-F04 Nhật ký đóng ngày |
| `M11-F05-SET_DATE` | M11-F05 Sửa ngày hệ thống |
| `M11-F05-VIEW` | M11-F05 Sửa ngày hệ thống |
| `M11-F06-EXPORT` | M11-F06 Rà soát dữ liệu |
| `M11-F06-RUN_SCAN` | M11-F06 Rà soát dữ liệu |
| `M11-F06-VIEW` | M11-F06 Rà soát dữ liệu |

## MOD-12 Kho tối thiểu (15 mã)

| Mã hành động | Chức năng |
|---|---|
| `M12-F01-VIEW` | M12-F01 Tồn kho theo sản phẩm |
| `M12-F02-VIEW` | M12-F02 Sổ biến động kho |
| `M12-F03-ADD` | M12-F03 Nhập kho |
| `M12-F04-ADD` | M12-F04 Điều chỉnh kiểm kê (phiếu kiểm kê) |
| `M12-F04-DELETE` | M12-F04 Điều chỉnh kiểm kê (phiếu kiểm kê) |
| `M12-F04-EDIT` | M12-F04 Điều chỉnh kiểm kê (phiếu kiểm kê) |
| `M12-F04-POST` | M12-F04 Điều chỉnh kiểm kê (phiếu kiểm kê) |
| `M12-F04-VIEW` | M12-F04 Điều chỉnh kiểm kê (phiếu kiểm kê) |
| `M12-F05-VIEW` | M12-F05 Ghi kho tự động và đối soát giao dịch |
| `M12-F06-APPROVE` | M12-F06 Duyệt phiếu kiểm kê |
| `M12-F06-REJECT` | M12-F06 Duyệt phiếu kiểm kê |
| `M12-F06-SETTING_EDIT` | M12-F06 Duyệt phiếu kiểm kê |
| `M12-F06-VIEW` | M12-F06 Duyệt phiếu kiểm kê |
| `M12-F07-ADD` | M12-F07 Chuyển kho |
| `M12-F07-VIEW` | M12-F07 Chuyển kho |

## MOD-13 Khiếu nại và đền bù (14 mã)

| Mã hành động | Chức năng |
|---|---|
| `M13-F01-ADD` | M13-F01 Ghi khiếu nại |
| `M13-F01-EDIT` | M13-F01 Ghi khiếu nại |
| `M13-F02-COMPENSATE` | M13-F02 Đền bù bằng tiền |
| `M13-F02-LINK_COMPENSATION` | M13-F02 Đền bù bằng tiền |
| `M13-F02-UNLINK_COMPENSATION` | M13-F02 Đền bù bằng tiền |
| `M13-F02-VIEW` | M13-F02 Đền bù bằng tiền |
| `M13-F03-ASSIGN` | M13-F03 Theo dõi xử lý |
| `M13-F03-LINK_REFUND` | M13-F03 Theo dõi xử lý |
| `M13-F03-REOPEN` | M13-F03 Theo dõi xử lý |
| `M13-F03-RESOLVE` | M13-F03 Theo dõi xử lý |
| `M13-F03-START` | M13-F03 Theo dõi xử lý |
| `M13-F03-UNLINK_REFUND` | M13-F03 Theo dõi xử lý |
| `M13-F03-VIEW` | M13-F03 Theo dõi xử lý |
| `M13-F04-VIEW` | M13-F04 Danh sách và tìm kiếm khiếu nại |

## MOD-14 Thông báo tự động (25 mã)

| Mã hành động | Chức năng |
|---|---|
| `M14-F01-ADD` | M14-F01 Mẫu thông báo |
| `M14-F01-COPY_SHARED` | M14-F01 Mẫu thông báo |
| `M14-F01-DELETE` | M14-F01 Mẫu thông báo |
| `M14-F01-EDIT` | M14-F01 Mẫu thông báo |
| `M14-F01-PREVIEW` | M14-F01 Mẫu thông báo |
| `M14-F01-VIEW` | M14-F01 Mẫu thông báo |
| `M14-F02-ADD` | M14-F02 Quy tắc thông báo |
| `M14-F02-COPY_SHARED` | M14-F02 Quy tắc thông báo |
| `M14-F02-DELETE` | M14-F02 Quy tắc thông báo |
| `M14-F02-EDIT` | M14-F02 Quy tắc thông báo |
| `M14-F02-VIEW` | M14-F02 Quy tắc thông báo |
| `M14-F02-VIEW_EFFECTIVE` | M14-F02 Quy tắc thông báo |
| `M14-F03-ADD` | M14-F03 Cấu hình nhà cung cấp |
| `M14-F03-DELETE` | M14-F03 Cấu hình nhà cung cấp |
| `M14-F03-EDIT` | M14-F03 Cấu hình nhà cung cấp |
| `M14-F03-SETTING_EDIT` | M14-F03 Cấu hình nhà cung cấp |
| `M14-F03-VERIFY` | M14-F03 Cấu hình nhà cung cấp |
| `M14-F03-VIEW` | M14-F03 Cấu hình nhà cung cấp |
| `M14-F04-RESEND` | M14-F04 Gửi thông báo và nhật ký gửi |
| `M14-F04-RESEND_OTHER` | M14-F04 Gửi thông báo và nhật ký gửi |
| `M14-F04-VIEW` | M14-F04 Gửi thông báo và nhật ký gửi |
| `M14-F05-RUN_NOW` | M14-F05 Tác vụ theo lịch và nhắc |
| `M14-F05-VIEW` | M14-F05 Tác vụ theo lịch và nhắc |
| `M14-F06-MARK_SEEN` | M14-F06 Cảnh báo vận hành nội bộ |
| `M14-F06-VIEW` | M14-F06 Cảnh báo vận hành nội bộ |

## MOD-15 Báo cáo và Dashboard (58 mã)

| Mã hành động | Chức năng |
|---|---|
| `M15-F01-EXPORT` | M15-F01 Công suất phòng (Occupancy) |
| `M15-F01-PRINT` | M15-F01 Công suất phòng (Occupancy) |
| `M15-F01-VIEW` | M15-F01 Công suất phòng (Occupancy) |
| `M15-F01-VIEW_DETAIL` | M15-F01 Công suất phòng (Occupancy) |
| `M15-F02-EXPORT` | M15-F02 ADR (giá phòng bình quân thực thu) |
| `M15-F02-PRINT` | M15-F02 ADR (giá phòng bình quân thực thu) |
| `M15-F02-VIEW` | M15-F02 ADR (giá phòng bình quân thực thu) |
| `M15-F03-EXPORT` | M15-F03 RevPAR (doanh thu trên phòng khả dụng) |
| `M15-F03-PRINT` | M15-F03 RevPAR (doanh thu trên phòng khả dụng) |
| `M15-F03-VIEW` | M15-F03 RevPAR (doanh thu trên phòng khả dụng) |
| `M15-F04-EXPORT` | M15-F04 Doanh thu theo nhóm dịch vụ |
| `M15-F04-PRINT` | M15-F04 Doanh thu theo nhóm dịch vụ |
| `M15-F04-VIEW` | M15-F04 Doanh thu theo nhóm dịch vụ |
| `M15-F04-VIEW_DETAIL` | M15-F04 Doanh thu theo nhóm dịch vụ |
| `M15-F05-EXPORT` | M15-F05 Sổ công nợ đang mở (Guest Ledger, tiền cọc nhận trước và City Ledger) |
| `M15-F05-PRINT` | M15-F05 Sổ công nợ đang mở (Guest Ledger, tiền cọc nhận trước và City Ledger) |
| `M15-F05-VIEW` | M15-F05 Sổ công nợ đang mở (Guest Ledger, tiền cọc nhận trước và City Ledger) |
| `M15-F05-VIEW_DETAIL` | M15-F05 Sổ công nợ đang mở (Guest Ledger, tiền cọc nhận trước và City Ledger) |
| `M15-F06-EXPORT` | M15-F06 Danh sách khách đến và đi (Arrival và Departure) |
| `M15-F06-PRINT` | M15-F06 Danh sách khách đến và đi (Arrival và Departure) |
| `M15-F06-VIEW` | M15-F06 Danh sách khách đến và đi (Arrival và Departure) |
| `M15-F07-EXPORT` | M15-F07 Báo cáo nhanh cuối ngày của quản lý (Daily Flash) |
| `M15-F07-PRINT` | M15-F07 Báo cáo nhanh cuối ngày của quản lý (Daily Flash) |
| `M15-F07-VIEW` | M15-F07 Báo cáo nhanh cuối ngày của quản lý (Daily Flash) |
| `M15-F08-EXPORT` | M15-F08 Báo cáo Night Audit |
| `M15-F08-PRINT` | M15-F08 Báo cáo Night Audit |
| `M15-F08-VIEW` | M15-F08 Báo cáo Night Audit |
| `M15-F09-EXPORT` | M15-F09 Tồn kho |
| `M15-F09-PRINT` | M15-F09 Tồn kho |
| `M15-F09-VIEW` | M15-F09 Tồn kho |
| `M15-F09-VIEW_DETAIL` | M15-F09 Tồn kho |
| `M15-F10-VIEW` | M15-F10 Dashboard của quản lý khách sạn |
| `M15-F11-EXPORT` | M15-F11 Đối chiếu doanh thu và hoá đơn |
| `M15-F11-VIEW` | M15-F11 Đối chiếu doanh thu và hoá đơn |
| `M15-F12-EXPORT` | M15-F12 Báo cáo kiểm soát nội bộ |
| `M15-F12-VIEW` | M15-F12 Báo cáo kiểm soát nội bộ |
| `M15-F13-EXPORT` | M15-F13 Doanh thu và số đêm theo nhóm nguồn khách và đối tác |
| `M15-F13-PRINT` | M15-F13 Doanh thu và số đêm theo nhóm nguồn khách và đối tác |
| `M15-F13-VIEW` | M15-F13 Doanh thu và số đêm theo nhóm nguồn khách và đối tác |
| `M15-F14-EXPORT` | M15-F14 Khách theo quốc tịch và hạng khách |
| `M15-F14-PRINT` | M15-F14 Khách theo quốc tịch và hạng khách |
| `M15-F14-VIEW` | M15-F14 Khách theo quốc tịch và hạng khách |
| `M15-F15-EXPORT` | M15-F15 Tỷ lệ huỷ và NoShow |
| `M15-F15-PRINT` | M15-F15 Tỷ lệ huỷ và NoShow |
| `M15-F15-VIEW` | M15-F15 Tỷ lệ huỷ và NoShow |
| `M15-F16-EXPORT` | M15-F16 Số đêm lưu trú trung bình và số khách |
| `M15-F16-PRINT` | M15-F16 Số đêm lưu trú trung bình và số khách |
| `M15-F16-VIEW` | M15-F16 Số đêm lưu trú trung bình và số khách |
| `M15-F17-EXPORT` | M15-F17 Danh sách dịch vụ sử dụng |
| `M15-F17-PRINT` | M15-F17 Danh sách dịch vụ sử dụng |
| `M15-F17-VIEW` | M15-F17 Danh sách dịch vụ sử dụng |
| `M15-F18-EXPORT` | M15-F18 Báo cáo thanh toán của khách |
| `M15-F18-PRINT` | M15-F18 Báo cáo thanh toán của khách |
| `M15-F18-VIEW` | M15-F18 Báo cáo thanh toán của khách |
| `M15-F19-EXPORT` | M15-F19 Báo cáo theo đơn |
| `M15-F19-PRINT` | M15-F19 Báo cáo theo đơn |
| `M15-F19-VIEW` | M15-F19 Báo cáo theo đơn |
| `M15-F19-VIEW_DETAIL` | M15-F19 Báo cáo theo đơn |

## MOD-16 Kết nối kênh bán (44 mã)

| Mã hành động | Chức năng |
|---|---|
| `M16-F01-BACK_TO_TEST` | M16-F01 Cấu hình kết nối kênh |
| `M16-F01-CLEAR_CREDENTIAL` | M16-F01 Cấu hình kết nối kênh |
| `M16-F01-EDIT` | M16-F01 Cấu hình kết nối kênh |
| `M16-F01-GO_LIVE` | M16-F01 Cấu hình kết nối kênh |
| `M16-F01-PAUSE` | M16-F01 Cấu hình kết nối kênh |
| `M16-F01-RESUME` | M16-F01 Cấu hình kết nối kênh |
| `M16-F01-SET_CREDENTIAL` | M16-F01 Cấu hình kết nối kênh |
| `M16-F01-SET_MODES` | M16-F01 Cấu hình kết nối kênh |
| `M16-F01-TEST_CONNECTION` | M16-F01 Cấu hình kết nối kênh |
| `M16-F01-VIEW` | M16-F01 Cấu hình kết nối kênh |
| `M16-F02-ADD` | M16-F02 Ánh xạ loại phòng, gói giá và nguồn đặt phòng |
| `M16-F02-EDIT` | M16-F02 Ánh xạ loại phòng, gói giá và nguồn đặt phòng |
| `M16-F02-FETCH_CATALOG` | M16-F02 Ánh xạ loại phòng, gói giá và nguồn đặt phòng |
| `M16-F02-SOURCE_ADD` | M16-F02 Ánh xạ loại phòng, gói giá và nguồn đặt phòng |
| `M16-F02-SOURCE_EDIT` | M16-F02 Ánh xạ loại phòng, gói giá và nguồn đặt phòng |
| `M16-F02-SOURCE_REMOVE` | M16-F02 Ánh xạ loại phòng, gói giá và nguồn đặt phòng |
| `M16-F02-UNMAP` | M16-F02 Ánh xạ loại phòng, gói giá và nguồn đặt phòng |
| `M16-F02-VIEW` | M16-F02 Ánh xạ loại phòng, gói giá và nguồn đặt phòng |
| `M16-F03-ADD` | M16-F03 Đóng bán (Stop Sell) |
| `M16-F03-EDIT` | M16-F03 Đóng bán (Stop Sell) |
| `M16-F03-REOPEN` | M16-F03 Đóng bán (Stop Sell) |
| `M16-F03-VIEW` | M16-F03 Đóng bán (Stop Sell) |
| `M16-F04-RETRY` | M16-F04 Hàng đợi thay đổi đi và job đẩy lên kênh |
| `M16-F04-RUN_NOW` | M16-F04 Hàng đợi thay đổi đi và job đẩy lên kênh |
| `M16-F04-SKIP` | M16-F04 Hàng đợi thay đổi đi và job đẩy lên kênh |
| `M16-F04-VIEW` | M16-F04 Hàng đợi thay đổi đi và job đẩy lên kênh |
| `M16-F05-FULL_SYNC` | M16-F05 Đồng bộ thủ công lên kênh |
| `M16-F05-PREVIEW` | M16-F05 Đồng bộ thủ công lên kênh |
| `M16-F05-PUSH_ALL` | M16-F05 Đồng bộ thủ công lên kênh |
| `M16-F05-PUSH_DIFF` | M16-F05 Đồng bộ thủ công lên kênh |
| `M16-F06-PULL_NOW` | M16-F06 Nhận đơn từ kênh |
| `M16-F06-VIEW` | M16-F06 Nhận đơn từ kênh |
| `M16-F07-APPLY_OVERBOOK` | M16-F07 Áp đơn kênh vào đặt phòng và danh sách Cần xử lý |
| `M16-F07-APPROVE` | M16-F07 Áp đơn kênh vào đặt phòng và danh sách Cần xử lý |
| `M16-F07-APPROVE_MANY` | M16-F07 Áp đơn kênh vào đặt phòng và danh sách Cần xử lý |
| `M16-F07-IGNORE` | M16-F07 Áp đơn kênh vào đặt phòng và danh sách Cần xử lý |
| `M16-F07-MARK_HANDLED` | M16-F07 Áp đơn kênh vào đặt phòng và danh sách Cần xử lý |
| `M16-F07-REJECT` | M16-F07 Áp đơn kênh vào đặt phòng và danh sách Cần xử lý |
| `M16-F07-RETRY` | M16-F07 Áp đơn kênh vào đặt phòng và danh sách Cần xử lý |
| `M16-F07-VIEW` | M16-F07 Áp đơn kênh vào đặt phòng và danh sách Cần xử lý |
| `M16-F08-EXPORT` | M16-F08 Theo dõi, nhật ký và đối soát |
| `M16-F08-RECONCILE` | M16-F08 Theo dõi, nhật ký và đối soát |
| `M16-F08-VIEW` | M16-F08 Theo dõi, nhật ký và đối soát |
| `M16-F08-VIEW_LOG` | M16-F08 Theo dõi, nhật ký và đối soát |

