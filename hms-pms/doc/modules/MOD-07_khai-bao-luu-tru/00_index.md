---
id: MOD-07
type: module-spec
title: Khai báo lưu trú
version: 0.18
status: draft
contract: SRS-FLOWS@0.4.0
phase: 1
hotel_scope: per_hotel
depends_on: [MOD-01, MOD-02, MOD-03, MOD-06, MOD-11]
used_by: [MOD-15]
actors: [Lễ tân, Quản lý khách sạn, Quản trị viên, Hệ thống]
functions: [M07-F01, M07-F02, M07-F03, M07-F04, M07-F05, M07-F06, M07-F07]
sources:
  - _session/sources/docs/M12_PhapLyTuanThu.md.md
  - _session/sources/docs/M7_PhuLuc.md.md
  - _session/sources/docs/M11_BaoMat.md.md
  - _session/sources/QUYET_DINH_CAN_CHOT.md.md
  - _session/sources/docs/05_DatPhongLuuTru/01_Reservation.md.md
  - _session/sources/docs/03_KhachHangDoiTac/03_Customer.md.md
  - _session/sources/docs/01_DanhMucDungChung/01_Nationality.md.md
  - _session/sources/docs/DB_CoSoDuLieu.md__2.md
updated: 2026-11-20
---

# MOD-07 Khai báo lưu trú

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Mục đích | Lập danh sách khách đã đến cần khai báo lưu trú với cơ quan công an theo giờ đến thực của phòng-đơn, theo dõi từng khách qua năm trạng thái (Chưa đủ, Sẵn sàng, Đã xuất, Đã khai báo, Lỗi) và xuất file XML đúng định dạng của cổng nhận khai báo (cổng công an khu vực theo người vận hành, D93) để người dùng nộp, kể cả khai báo lại khi khai báo sai. Nhắc khách chưa khai báo quá hạn theo cấu hình hạn của khách sạn (kể cả phòng đã Check-in mà chưa có khách) và cảnh báo khi đóng ngày về hai việc: còn hồ sơ quá hạn (NA-05) và còn phòng đã Check-in chưa có hồ sơ khai báo nào (NA-31). Lập danh sách khách lưu trú để giao cơ quan công an khi kiểm tra (xem, xuất Excel, in) và lưu số giấy tờ nguyên văn như khách đã khai (D90): hồ sơ khai báo lưu số đầy đủ, số hiện đầy đủ ở màn hình, file khai báo, tệp Excel và bản in cho người core cho vào màn đó; file khai báo tạm tự xoá sau thời hạn CF-04; hồ sơ được dọn dữ liệu cá nhân khi ẩn danh hoá và khi hết thời hạn lưu. |
| Phạm vi dữ liệu | Theo khách sạn (`per_hotel`). Bốn bảng mới do MOD-07 làm chủ (hợp đồng mục 2.1 và 2.3): `StayDeclaration` (hồ sơ khai báo lưu trú, một dòng cho mỗi khách trong mỗi phòng-đơn), `StayDeclarationExport` (lô xuất file), `StayDeclarationHistory` (lịch sử đổi trạng thái, chỉ ghi thêm), `StayDeclarationSetting` (cấu hình hạn CF-04 và thời hạn lưu hồ sơ CF-25). Cả bốn bảng có `HotelId` bắt buộc. Dữ liệu khách và phòng-đơn không do MOD-07 làm chủ: MOD-07 đọc qua VW-03, VW-04, VW-21, VW-09, VW-10, VW-18. M07-F07 không thêm bảng: chỉ đọc `StayDeclaration` cùng những khung nhìn đó và VW-07, VW-01, không ghi dữ liệu nghiệp vụ. |
| Tác nhân | Lễ tân (xem danh sách, xuất file, xác nhận, xử lý lỗi, khai báo lại, xem nhắc, dùng M07-F07). Quản lý khách sạn (dùng M07-F07: xem, xuất Excel và in danh sách khách lưu trú giao cơ quan công an). Quản trị viên (cấu hình hạn và thời hạn lưu, xem nhật ký dọn và hồ sơ hết thời hạn lưu). Hệ thống (làm mới hồ sơ khi nhận sự kiện, dọn khi ẩn danh hoá và khi hết thời hạn lưu, xoá file tạm, trả kết quả kiểm cho cổng đóng ngày, sửa ngày hệ thống, ẩn danh hoá và gộp khách). Vai trò nào dùng mã hành động nào do core cấu hình sau, giai đoạn này luồng phẳng (D12). |
| Phụ thuộc | `depends_on`: MOD-01 (quốc tịch và cờ `IsDomestic` qua VW-10), MOD-02 (số phòng qua VW-07), MOD-03 (khách qua VW-09 và VW-18, cả hai kèm `HotelId`; hồ sơ khách tách theo khách sạn, D75; VW-09 tra tối đa 100 mã khách mỗi lệnh nên MOD-07 chia lô 100 mã, BR-M07-100, và chỉ trả đúng các cột MOD-07 nêu ở mỗi lời gọi, BR-M07-102), MOD-06 (phòng-đơn qua VW-03, đầu đơn qua VW-04, khách theo phòng-đơn qua VW-21 kèm cờ Không có giấy tờ), MOD-11 (ngày hệ thống qua VW-01). Nhận sự kiện EV-03, EV-04, EV-08, EV-19, EV-20, EV-25, EV-27, EV-28 từ MOD-06 và EV-24, EV-29, EV-30 từ MOD-03 (ba sự kiện này mang `HotelId` của khách, hồ sơ khai báo chỉ trỏ tới khách cùng khách sạn, INV-37); đăng ký hai kiểm tra vào GATE-05 của MOD-11 (NA-05 hồ sơ quá hạn, NA-31 phòng Check-in chưa có hồ sơ), một kiểm tra vào GATE-06 của MOD-11 và một kiểm tra vào GATE-11 của MOD-03. M07-F07 đọc thêm tên, địa chỉ, mã số thuế của khách sạn qua VW-07 (MOD-02), họ tên, giới tính, ngày sinh, địa chỉ và loại giấy tờ của khách qua VW-09 (MOD-03) và số giấy tờ cùng loại giấy tờ qua VW-18 (đọc theo lô tối đa 5.000 mã khách mỗi lệnh, không mục đích đọc; OQ-M07-026 đã đóng). |
| Được dùng bởi | MOD-15 (đọc VW-15: trạng thái khai báo, `Deadline` và `IsPersonalDataCleared`; MOD-15 khai `depends_on` MOD-07 từ bản 0.4.0). MOD-03 chạy kiểm tra của MOD-07 trong GATE-11 khi ẩn danh hoá và gộp khách. MOD-11 chạy kiểm tra của MOD-07 trong GATE-05 khi đóng ngày và trong GATE-06 khi sửa ngày hệ thống. |
| Không làm | Không gửi dữ liệu trực tiếp tới cổng dịch vụ công (GAP-11): giai đoạn 1 chỉ xuất file. Không tự định nghĩa lược đồ XML của cổng vì chưa có lược đồ hoặc file mẫu (OQ-M07-001): bộ chuyển đổi mặc định chỉ chạy thử với tên phần tử tạm. Không tạo hay sửa khách, phòng-đơn, danh sách khách trong phòng (thuộc MOD-03 và MOD-06). Không gửi thông báo nhắc ra ngoài ứng dụng, không qua MOD-14. Số giấy tờ hiện nguyên văn ở M07-F01, M07-F03 và M07-F04 (bản chụp ở hồ sơ khai báo; hồ sơ có `ErasureRequestedAt` không hiện ở ba màn đó, BR-M07-099) và ở M07-F07 (đọc qua VW-18); không có hành động hay lý do riêng để xem số giấy tờ (BR-M07-004, BR-M07-098). Ẩn danh hoá thuộc MOD-03. M07-F07 không gửi danh sách cho cơ quan công an và không đổi trạng thái khai báo của hồ sơ. Không xoá dòng hồ sơ khai báo (hồ sơ Đã khai báo giữ tới hết CF-25, việc dọn chỉ làm trống cột cá nhân). Không huỷ khai báo đã nộp lên cổng: hồ sơ Cần huỷ khai báo xử lý ngoài hệ thống (OQ-M07-012). Các kiểm của cổng đóng ngày chỉ đọc: không tự tạo hồ sơ thiếu và không chặn đóng ngày (BR-M07-070, BR-M07-071). |
| Bản gần nhất | Bản 0.18 (R13b, hợp đồng 0.4.47): chỉ sửa chữ ở truy vết, hàng cũ về ngưỡng tuổi 14 gắn "đổi ở 0.4.46: 12 tuổi", không đổi BR, AC hay OQ. Bản 0.17 (R13, hợp đồng 0.4.46, D93): ngưỡng tuổi CF-47 mặc định 12 thay 14 (BR-M07-014, BR-M07-091, BR-M07-094, BR-M07-101, AC-M07-083, AC-M07-115, AC-M07-116, AC-M07-125, AC-M07-134, AC-M07-049, AC-M07-120, AC-M07-141); file khai báo là XML, bộ chuyển đổi mặc định chạy thử với tên phần tử tạm, lược đồ còn chờ (BR-M07-028, BR-M07-029, AC-M07-030, AC-M07-114, AC-M07-142, OQ-M07-001). Bản 0.16 (R11, hợp đồng 0.4.45, báo cáo kiểm lại K4-15): hồ sơ có `ErasureRequestedAt` vẫn tính vào vướng `KHAI_BAO_CO_DU_LIEU` của GATE-06 dù ba màn thường không hiện, chấp nhận có điều kiện vì XF-31 chỉ dùng khi chưa có dữ liệu nghiệp vụ, kèm hướng dẫn vận hành và nối PC-4 câu (e) (BR-M07-065, BR-M07-099, AC-M07-135, OQ-M07-038 mở); `RequestId` sinh một lần cho mỗi ý định thao tác (BR-M07-009). Bản 0.15 (R10b, hợp đồng 0.4.44): danh sách cột VW-09 theo ba loại lời gọi (BR-M07-102, AC-M07-138, AC-M07-139); phong bì thiếu trường (BR-M07-007, AC-M07-140); MOD-06 không phát EV-19 sau EV-30 (BR-M07-063, AC-M07-137); OQ-M07-036 khớp PC-4 câu (f). |

## 2. Danh sách chức năng

| Mã chức năng | Tên | Tác nhân | Bảng dữ liệu | Mã hành động |
|---|---|---|---|---|
| M07-F01 | Danh sách khách cần khai báo | Lễ tân; Hệ thống | `StayDeclaration`; `StayDeclarationHistory` | M07-F01-VIEW; M07-F01-REFRESH |
| M07-F02 | Xuất file khai báo | Lễ tân | `StayDeclarationExport`; `StayDeclaration`; `StayDeclarationHistory` | M07-F02-VIEW; M07-F02-EXPORT; M07-F02-DOWNLOAD |
| M07-F03 | Xác nhận đã khai báo, xử lý lỗi và khai báo lại | Lễ tân | `StayDeclaration`; `StayDeclarationHistory` | M07-F03-VIEW; M07-F03-CONFIRM; M07-F03-REPORT_ERROR; M07-F03-RETRY; M07-F03-REDECLARE |
| M07-F04 | Nhắc khai báo quá hạn | Lễ tân | `StayDeclaration`; `StayDeclarationSetting` | M07-F04-VIEW |
| M07-F05 | Hạn khai báo và thời hạn lưu | Quản trị viên | `StayDeclarationSetting` | M07-F05-VIEW; M07-F05-EDIT |
| M07-F06 | Dữ liệu cá nhân khi ẩn danh hoá và gộp khách | Hệ thống; Quản trị viên | `StayDeclaration`; `StayDeclarationExport`; `StayDeclarationHistory` | M07-F06-VIEW |
| M07-F07 | Danh sách khách lưu trú giao cơ quan công an | Lễ tân; Quản lý khách sạn | `StayDeclaration` | M07-F07-VIEW; M07-F07-EXPORT; M07-F07-PRINT |

<!-- file-map:start -->
## Bản đồ file của module (thư mục)

Module này là một thư mục gồm nhiều file nhỏ (D47). Đọc `00_index.md` trước, rồi chỉ đọc file của chức năng cần làm cùng `01_quy-tac-chung.md` và `05_du-lieu.md`. Mã BR, AC, OQ, LF và mã hành động giữ nguyên, không phụ thuộc file. Ghép thành một file để đọc trọn hoặc xuất Word: `node SRS/_session/tools/build-module.js <thư mục module>`.

| File | Nội dung | Đọc khi |
|---|---|---|
| `00_index.md` | Khối YAML, tóm tắt, danh sách chức năng, bản đồ file này | Luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Mục 3: quy tắc nghiệp vụ chung của module | Làm bất kỳ chức năng nào |
| `04_F01_danh-sach-khach-can-khai-bao.md` | M07-F01 Danh sách khách cần khai báo: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F02_xuat-file-khai-bao.md` | M07-F02 Xuất file khai báo: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F03_xac-nhan-da-khai-bao-xu-ly-loi-va-khai.md` | M07-F03 Xác nhận đã khai báo, xử lý lỗi và khai báo lại: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F04_nhac-khai-bao-qua-han.md` | M07-F04 Nhắc khai báo quá hạn: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F05_han-khai-bao-va-thoi-han-luu.md` | M07-F05 Hạn khai báo và thời hạn lưu: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F06_du-lieu-ca-nhan-khi-an-danh-hoa-va-gop.md` | M07-F06 Dữ liệu cá nhân khi ẩn danh hoá và gộp khách: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F07_danh-sach-khach-luu-tru-giao-cong-an.md` | M07-F07 Danh sách khách lưu trú giao cơ quan công an: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `05_du-lieu.md` | Mục 5: bảng và cột dữ liệu | Khi cần cấu trúc dữ liệu |
| `06_tich-hop.md` | Mục 6: tích hợp, đối chiếu hợp đồng luồng, phụ thuộc module khác | Khi làm việc xuyên module |
| `07_nghiem-thu.md` | Mục 7: điều kiện nghiệm thu chung (không gắn riêng một chức năng) | Khi viết kiểm thử |
| `07_nghiem-thu_F01.md` | Điều kiện nghiệm thu của M07-F01 (53 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F02.md` | Điều kiện nghiệm thu của M07-F02 (18 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F03.md` | Điều kiện nghiệm thu của M07-F03 (8 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F04.md` | Điều kiện nghiệm thu của M07-F04 (18 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F05.md` | Điều kiện nghiệm thu của M07-F05 (8 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F06.md` | Điều kiện nghiệm thu của M07-F06 (14 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F07.md` | Điều kiện nghiệm thu của M07-F07 (20 dòng AC) | Khi viết kiểm thử chức năng này |
| `08_diem-mo.md` | Mục 8: điểm mở (OQ) | Khi duyệt hoặc chốt điểm mở |
| `09_truy-vet.md` | Mục 9: truy vết nguồn và hợp đồng | Khi đối chiếu nguồn |
| `10_kiem-tra.md` | Mục 10: danh sách kiểm tra và ô duyệt | Khi duyệt module |
<!-- file-map:end -->
