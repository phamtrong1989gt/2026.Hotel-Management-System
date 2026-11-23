---
part_of: MOD-01
file: 09_truy-vet.md
kind: trace
read_first: 00_index.md
---
## 9. Truy vết nguồn

| Mục nguồn | Nội dung | Mã đáp ứng |
|---|---|---|
| `01_DanhMucDungChung/00_TongQuan.md` mục 3 (chức năng CRUD chuẩn) | Danh sách, tìm nhanh, lọc, Thêm, Sửa, Xoá, kiểm tra trùng | LF-M01-01, LF-M01-02, LF-M01-03, LF-M01-04, BR-M01-006, BR-M01-007, BR-M01-008, BR-M01-012 |
| `01_DanhMucDungChung/00_TongQuan.md` mục 4 (ghi chú thiết kế chung) | Khuôn `Code`, `Name`, `Status`; audit; `Name` duy nhất; không có `HotelId` | BR-M01-001, BR-M01-003, BR-M01-004, BR-M01-013, BR-M01-015 |
| `01_DanhMucDungChung/01_Nationality.md` | Quốc tịch, `PrefixPhone`; bản cũ có `Currency`, `Exchange`, `IsMainCurrency`, `IsUseCurrency`, nay đưa lại hai cột đầu và bỏ hai cờ (D58) | M01-F01, BR-M01-016, BR-M01-017, BR-M01-018, BR-M01-042, BR-M01-043, BR-M01-044, BR-M01-045 |
| `01_DanhMucDungChung/02_GuestClass.md` | Hạng khách, `Note`, banner VIP | M01-F02, BR-M01-019, BR-M01-020, BR-M01-021, BR-M01-022, OQ-M01-002 |
| `01_DanhMucDungChung/03_Unit.md` | Đơn vị tính | M01-F03, BR-M01-023 |
| `01_DanhMucDungChung/04_BookingStatus.md` | Nguồn đặt phòng, nhãn không điều khiển logic | M01-F04, BR-M01-024, BR-M01-025 |
| `01_DanhMucDungChung/05_AdvancedNote.md` | Ghi chú nâng cao, `Type`, nút Lưu và tạo mới tiếp, điểm lệch cách lọc | M01-F05, BR-M01-026, BR-M01-027, OQ-M01-003 |
| `01_DanhMucDungChung/06_ComplaintCategory.md` | Loại khiếu nại | M01-F06, BR-M01-028 |
| `DB_CoSoDuLieu.md__5.md` Phần C Nguyên tắc 1 | Không xoá cứng bản ghi đã tham chiếu; `Code` và `Name` duy nhất vĩnh viễn; bản ghi ngừng sử dụng ẩn khỏi danh sách chọn | BR-M01-002, BR-M01-004, BR-M01-005, BR-M01-010 |
| `DB_CoSoDuLieu.md__5.md` Phần C Nguyên tắc 2 | Đếm tham chiếu trước khi xoá, thông báo số bản ghi | BR-M01-011 |
| `DB_CoSoDuLieu.md__5.md` Phần D | Điều kiện được xoá thật của từng danh mục | BR-M01-018, BR-M01-022, BR-M01-023, BR-M01-025, BR-M01-027, BR-M01-028 |
| `DB_CoSoDuLieu.md__2.md` mục B.1 | Kiểu và độ dài trường của `Nationality`, `GuestClass`, `Unit`, `BookingStatus`, `AdvancedNote` | Bảng Trường của M01-F01, M01-F02, M01-F03, M01-F04, M01-F05 |
| `M9_QuyTacValidate.md` mục 2 | Quy tắc duy nhất của `Code`, `Name` | BR-M01-002, BR-M01-004 |
| `QUYET_DINH_CAN_CHOT.md` #5 | Banner VIP khi mở đơn hoặc Check-in | BR-M01-021 |
| `QUYET_DINH_CAN_CHOT.md` #6 | Có bảng loại khiếu nại | M01-F06 |
| `11_THIET_KE_LAI_PHAN_LOAI_DICH_VU.md` điểm 4; D15 | Hình thức thanh toán là trường tham khảo | M01-F07, BR-M01-029, BR-M01-030, BR-M01-031, OQ-M01-006 |
| Mã bản cũ `PaymentController`, `IPaymentService` | Cấu trúc và hành vi danh mục thanh toán cũ | M01-F07 |
| D13, D14 | Không chọn khách sạn; nhật ký do core | BR-M01-015, BR-M01-014 |
| `M16_OnboardingHotelMoi.md` mục 2 (seed toàn hệ thống) | Dữ liệu khởi tạo dùng chung: quốc tịch, đơn vị tính, nguồn đặt phòng, hạng khách | Mục 6 (Dữ liệu khởi tạo), LF-M01-05, BR-M01-034, BR-M01-035, BR-M01-036, BR-M01-037, BR-M01-038, OQ-M01-007, OQ-M01-008, OQ-M01-009 |
| Hợp đồng 0.4.0: mục 2.3, VW-10, CF-04, XF-01 bước 1, XF-15 bước 1 | Cột `Nationality.IsDomestic` và `GuestClass.IsHighlighted` công bố qua VW-10; khách trong nước nhận biết bằng cờ | M01-F01, M01-F02, BR-M01-021, BR-M01-032, BR-M01-037, OQ-M01-002 |
| `DECISIONS.md` D58 (2026-11-18) | Người dùng chốt: tỷ giá quy đổi nằm ở bảng danh mục quốc tịch; cột `Currency` và `Exchange` đưa lại, VW-10 công bố, MOD-16 đọc để quy đổi giá ngoại tệ của đơn kênh sang VND | M01-F01, BR-M01-017, BR-M01-037, BR-M01-042, BR-M01-043, BR-M01-044, BR-M01-045, OQ-M01-011, OQ-M01-012 |
| Hợp đồng 0.4.1: XF-01 bước 1, XF-16 bước 1 | Loại khiếu nại và ghi chú nâng cao không có dữ liệu khởi tạo; chưa có loại khiếu nại Sử dụng thì chưa ghi được khiếu nại | M01-F06, BR-M01-041, AC-M01-048, OQ-M01-008 |
| Hợp đồng 0.4.0: DC-12, CF-04 | Cảnh báo kèm số tham chiếu khi Ngừng sử dụng và khi tắt cờ trong nước hoặc đổi mã `VN` | BR-M01-033, BR-M01-039 |
| Hợp đồng 0.4.0: INV-10 | `Code` so sánh không phân biệt hoa thường | BR-M01-002, OQ-M01-001 |
| Hợp đồng 0.4.0: CR-10, XF-01 bước 1 | Dữ liệu khởi tạo nạp lặp lại được, tìm theo `Code` trước khi tạo | LF-M01-05, BR-M01-034, BR-M01-035 |
| Hợp đồng 0.4.0: DC-14 (D31) | Danh sách phân trang, lọc, sắp xếp và đếm ở máy chủ | BR-M01-040, OQ-M01-010 |
| Hợp đồng 0.4.0: mục 3.2 (VW-10, cột Người đọc chính) | Người đọc VW-10 gồm MOD-05, MOD-09, MOD-12, MOD-15 | Mục 1, mục 6 |
| Rà soát 0.4.0 (`AdvancedNote.Type`) | Chưa có màn hình cho khách dùng `Type`; cho phép trống | M01-F05, BR-M01-026 |
| `DECISIONS.md` D75 (2026-11-18) | Hồ sơ khách và đối tác của MOD-03 tách theo khách sạn (bốn bảng mang `HotelId`); bảy danh mục của MOD-01 vẫn dùng chung, không có `HotelId`, không đổi. MOD-03 vẫn đọc quốc tịch và hạng khách qua VW-10; việc chặn xoá khi còn khách tham chiếu tính khách của mọi khách sạn vì hàm đếm DC-12 đếm qua mọi khoá ngoại | BR-M01-015, BR-M01-018, BR-M01-022, BR-M01-038 |
| `DECISIONS.md` D88 (2026-11-19) và hợp đồng 0.4.39: XF-01 bước 1 | Người dùng chọn đề xuất cho dữ liệu khởi tạo: Đơn vị tính 6 dòng, Hình thức thanh toán 3, Nguồn đặt phòng 4, Hạng khách 3 (VIP và VVIP nổi bật); `Code` ổn định viết hoa không dấu, ngăn từ bằng dấu gạch dưới; quốc tịch, tiền tệ, loại khiếu nại và ghi chú nâng cao giữ như cũ | Mục 6 (bảng dòng khởi tạo), BR-M01-034, BR-M01-046, AC-M01-053, AC-M01-054, AC-M01-055, OQ-M01-008 |
| `DECISIONS.md` D89 (2026-11-19), duyệt R6 mục R6-01-01: danh sách quốc tịch khởi tạo và `CreatedUser` của bản ghi nạp | Người dùng đồng ý sửa theo đề xuất: 31 dòng quốc tịch khởi tạo (`VN` cộng 30 quốc tịch khách thường gặp, `Code` ISO 3166-1 alpha-2); `CreatedUser` là người dùng hệ thống do core cấp, chưa có thì NULL riêng cho bản ghi nạp | Mục 6 (bảng dòng khởi tạo Quốc tịch), LF-M01-05, BR-M01-034, BR-M01-036, BR-M01-051, AC-M01-053, AC-M01-061, AC-M01-068, OQ-M01-007, OQ-M01-009 |
| `DECISIONS.md` D89, duyệt R6 mục R6-01-02: nạp một lần cho mỗi dòng khởi tạo | Bảng nội bộ `SeedLedger` ghi dòng đã nạp để không hồi sinh bản ghi đã xoá và không tạo bản thứ hai khi đổi cả `Code` lẫn `Name` | Mục 5 (`SeedLedger`), LF-M01-05, BR-M01-034, BR-M01-035, BR-M01-049, AC-M01-058, AC-M01-059, AC-M01-060, OQ-M01-014 |
| `DECISIONS.md` D89, duyệt R6 mục R6-01-03: kiểm dữ liệu đầu vào ở máy chủ | `Code`, `Name` bắt buộc, độ dài, bỏ khoảng trắng, tập ký tự của `Code`; `PrefixPhone` dấu cộng và 1 đến 4 chữ số; `Exchange` tối đa 1,000,000 và cảnh báo mềm khi đổi hơn 20 phần trăm | LF-M01-02, LF-M01-03, BR-M01-016, BR-M01-043, BR-M01-047, BR-M01-048, BR-M01-053, AC-M01-007, AC-M01-056, AC-M01-057, AC-M01-064, AC-M01-065, AC-M01-066, OQ-M01-013 |
| `DECISIONS.md` D89, duyệt R6 mục R6-01-04, R6-01-05, R6-01-07: tiền tệ của quốc tịch | Quốc tịch giữ `Currency` thì chặn xoá và cảnh báo khi Ngừng sử dụng; khoá `VND` theo `Currency` thay cho `Code`; bỏ ví dụ ở quy tắc `Currency` và chuyển sang nghiệm thu | BR-M01-018, BR-M01-039, BR-M01-042, BR-M01-044, BR-M01-052, AC-M01-049, AC-M01-067, AC-M01-069 |
| `DECISIONS.md` D89, duyệt R6 mục R6-01-06: danh sách chọn VW-10 | Danh sách chọn sắp theo `Name` tăng dần; danh sách chọn quốc tịch quá 100 dòng tìm theo từ khoá và tải thêm | LF-M01-01, BR-M01-040, BR-M01-050, AC-M01-062, AC-M01-063, OQ-M01-004, OQ-M01-010 |
| `DECISIONS.md` D89, duyệt R6 mục R6-01-08 và R6-01-09; hợp đồng 0.4.40 XF-01 bước 12 | Màn kiểm tra sẵn sàng của MOD-02 nhắc điều kiện loại khiếu nại và quốc tịch của MOD-01 (chỉ nhắc, không đọc dữ liệu); đơn vị tính "Lần" không thêm vào dữ liệu khởi tạo | Mục 6 (hàng MOD-02, hàng XF-01), BR-M01-038, BR-M01-041 |
| Rà soát khi sửa theo R6 (2026-11-19): `PrefixPhone` của quốc tịch | MOD-03 đọc `PrefixPhone` để gợi ý đầu số nhưng VW-10 chưa công bố cột này | Mục 5, mục 6 (hàng MOD-03), BR-M01-016, OQ-M01-015 |
| Hợp đồng luồng 0.4.41 (R7b, D89): mục 2.3 (`Nationality.PrefixPhone`), VW-10, DC-07, mục 14 CO-6, XF-01 bước 1, CF-04 | `PrefixPhone` là cột công bố qua VW-10 và MOD-03 dùng nguyên chuỗi làm gợi ý; thứ tự `Name` và phân trang của VW-10 đã ở hợp đồng; `CreatedUser` của bản ghi nạp là ngoại lệ có tên của DC-07 theo yêu cầu CO-6; mã khởi tạo chỉ có `VN` | M01-F01, BR-M01-016, BR-M01-036, BR-M01-037, BR-M01-040, BR-M01-050, BR-M01-051, BR-M01-054, BR-M01-055, OQ-M01-004, OQ-M01-007, OQ-M01-009, OQ-M01-010, OQ-M01-015, AC-M01-070, AC-M01-071 |
| `DECISIONS.md` D91 (2026-11-19), duyệt lại R9 mục R9-01-01 đến R9-01-08; hợp đồng 0.4.43 (R33: XF-01 bước 1, CF-04, mục 2.3 chỉ còn `VN`) | Dữ liệu khởi tạo quốc tịch chỉ có `VN`, bỏ nhánh nâng cấp theo mã khác; cận dưới 0.0001 của `Exchange`; tên tham số `ConfirmLargeRateChange`; bản ghi Ngừng sử dụng xoá trống được `Currency` và `Exchange`; cảnh báo xác nhận khi đổi `Name` của đơn vị tính còn tham chiếu (`ConfirmUnitRename`); hình thức thanh toán bắt buộc khi tạo đơn ghi ở mục 5; không nạp thêm quốc tịch ngoài 31 dòng | M01-F01, M01-F03, BR-M01-008, BR-M01-033, BR-M01-037, BR-M01-043, BR-M01-044, BR-M01-051, BR-M01-052, BR-M01-053, BR-M01-055, BR-M01-056, AC-M01-038, AC-M01-041, AC-M01-050, AC-M01-060, AC-M01-066, AC-M01-071, AC-M01-072, AC-M01-073, AC-M01-074, OQ-M01-007, OQ-M01-013, OQ-M01-016, OQ-M01-017 |
| Đọc lại toàn module sau đợt R10 và hợp đồng 0.4.44 (R10b; `R10b_viec-cheo-theo-module.md` và `R10b_viec-theo-module.md` không có việc cho MOD-01; `R10b_thay-doi-hop-dong.md`: không mã nào thuộc MOD-01) | Sửa ba chỗ chữ: quy tắc không trường nào bị khoá nay nêu ngoại lệ hai ô Tiền tệ và Tỷ giá của bản ghi `VND`; số 249 mã ISO 3166-1 là tổng, còn 218 mã chưa nạp; câu lỗi gõ ở OQ-M01-009 | BR-M01-008, BR-M01-044, BR-M01-051, OQ-M01-009 |
