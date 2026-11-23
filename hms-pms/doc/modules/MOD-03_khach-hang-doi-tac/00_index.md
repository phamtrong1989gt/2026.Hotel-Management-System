---
id: MOD-03
type: module-spec
title: Khách hàng và đối tác
version: 0.19
status: draft
contract: SRS-FLOWS@0.4.0
phase: 1
hotel_scope: per_hotel
depends_on: [MOD-01, MOD-02]
used_by: [MOD-04, MOD-05, MOD-06, MOD-07, MOD-08, MOD-09, MOD-14, MOD-15, MOD-16]
actors: [Lễ tân, Kế toán, Nhân viên chăm sóc khách hàng, Quản trị viên, Người phụ trách dữ liệu]
functions: [M03-F01, M03-F02, M03-F03, M03-F04, M03-F05, M03-F07, M03-F08]
sources:
  - _session/sources/docs/03_KhachHangDoiTac/00_TongQuan.md.md
  - _session/sources/docs/03_KhachHangDoiTac/01_PartnerGroup.md.md
  - _session/sources/docs/03_KhachHangDoiTac/02_Partner.md.md
  - _session/sources/docs/03_KhachHangDoiTac/03_Customer.md.md
  - _session/sources/docs/05_DatPhongLuuTru/01_Reservation.md.md
  - _session/sources/docs/DB_CoSoDuLieu.md__2.md
  - _session/sources/docs/DB_CoSoDuLieu.md__3.md
  - _session/sources/docs/DB_CoSoDuLieu.md__4.md
  - _session/sources/docs/DB_CoSoDuLieu.md__5.md
  - _session/sources/docs/M9_QuyTacValidate.md.md
  - _session/sources/docs/M11_BaoMat.md.md
  - _session/sources/docs/M12_PhapLyTuanThu.md.md
  - _session/sources/docs/M15_QA_KeHoachKiemThu.md.md
  - _session/sources/docs/M16_OnboardingHotelMoi.md.md
  - _session/sources/docs/M19_ThongBaoTuDong.md.md
  - _session/sources/docs/UX_PhanTichManHinh.md__2.md
  - _session/sources/docs/UX_PhanTichManHinh.md__3.md
  - _session/sources/docs/UX_PhanTichManHinh.md__4.md
  - _session/sources/QUYET_DINH_CAN_CHOT.md.md
updated: 2026-11-20
---

# MOD-03 Khách hàng và đối tác

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Mục đích | Quản lý ba thực thể CRM của từng khách sạn: nhóm nguồn khách (`PartnerGroup`), đối tác (`Partner`) và khách hàng (`Customer`), cùng việc đồng ý nhận thông báo theo kênh của từng khách; mỗi bản ghi thuộc một khách sạn, khách và đối tác ở hai khách sạn là hai hồ sơ độc lập (D75). Bảo vệ dữ liệu cá nhân của khách: ghi loại giấy tờ đi kèm số giấy tờ (D88), lưu số giấy tờ nguyên văn và công bố qua VW-09 nhóm (c) và VW-18 theo lô (D90), ẩn danh hoá theo yêu cầu của chủ thể dữ liệu (NĐ 13/2023) hoặc theo lô khi hết thời hạn lưu, gộp hai hồ sơ khách trùng thành một, và sao chép thông tin nhận dạng và liên hệ của khách từ khách sạn khác thành hồ sơ mới độc lập (D77). Cung cấp cho module khác việc tìm khách và đối tác trong một khách sạn (kèm `HotelId`), lệnh tạo hoặc tìm khách (CMD-04), lệnh gộp khách (CMD-07), lệnh ghi đồng ý nhận thông báo (CMD-09), khung nhìn giấy tờ khách (VW-18) và cổng chặn ẩn danh hoá và gộp khách (GATE-11). |
| Phạm vi dữ liệu | Riêng theo khách sạn đã chọn (D13, D75). Bốn bảng `PartnerGroup`, `Partner`, `Customer`, `CustomerChannelConsent` đều có `HotelId` (tham chiếu `Hotel` của MOD-02), bất biến sau khi tạo; mọi chức năng yêu cầu chọn khách sạn khi mở, khách sạn chọn lúc mở là khách sạn ghi và không đổi (BR-M03-001); màn danh sách và tìm của M03-F01, M03-F02, M03-F03 có ô Khách sạn ở bộ lọc để xem hồ sơ của khách sạn khác, mỗi lần một khách sạn, ở chế độ chỉ đọc (BR-M03-138, D76). Ràng buộc duy nhất, cảnh báo trùng, tìm nhanh, ẩn danh hoá, gộp khách và lô ẩn danh hoá đều tính trong một khách sạn; khách hoặc đối tác ở hai khách sạn là hai hồ sơ độc lập, không tự liên kết, không gộp, không chia sẻ (BR-M03-136); cách duy nhất đưa thông tin khách sang khách sạn khác là sao chép thành hồ sơ mới độc lập bằng M03-F08 (D77). Danh sách chọn khách sạn chỉ có khách sạn Sử dụng, riêng M03-F05 có cả khách sạn Ngừng sử dụng (BR-M03-137, GAP-35). Bảy danh mục của MOD-01 vẫn dùng chung và không có `HotelId`. Thông tin khách nhập tay theo bill để in phiếu thanh toán (`FolioPageInfo`, D37) nằm ngoài hồ sơ khách: bảng do MOD-08 làm chủ, không có khoá khách, MOD-03 không đọc và không ghi (BR-M03-120). |
| Tác nhân | Lễ tân, Kế toán, Nhân viên chăm sóc khách hàng, Quản trị viên, Người phụ trách dữ liệu. Quyền gán theo nút trong core, giai đoạn này luồng phẳng (D12). |
| Phụ thuộc | MOD-01: `Nationality` (bắt buộc ở `Customer`) và `GuestClass` (không bắt buộc) qua khung nhìn VW-10. MOD-02: bảng `Hotel` (danh sách khách sạn để chọn khi vào chức năng, đích của cột `HotelId`) và tham số CF-10, CF-11 của khách sạn cho lô ẩn danh hoá, qua khung nhìn VW-07. Không phụ thuộc module nào khác; chiều từ module tầng cao xuống MOD-03 đi bằng khung nhìn VW-09 và VW-18, lệnh CMD-04, sự kiện EV-24, EV-29 và EV-30, cổng GATE-11, tất cả kèm `HotelId` của khách sạn. |
| Được dùng bởi | MOD-04 (nhóm nguồn khách là khoá tra bảng giá, đọc qua VW-09), MOD-05 (tìm đối tác, hiện nhóm nguồn khách, email và điện thoại của đối tác khi tạo đơn từ sơ đồ phòng, qua VW-09), MOD-06 (chọn đối tác, tìm và tạo khách cho phòng-đơn, đăng ký kiểm GATE-11, nhận EV-24 để che `Reservation.Orderer*` và EV-30 để đổi tham chiếu khách), MOD-07 (thông tin khách để khai báo lưu trú, số giấy tờ qua VW-18, nhận EV-24, EV-29 và EV-30, đăng ký kiểm GATE-11), MOD-08 (cột `IsDefault` của đối tác qua VW-09 để kiểm dịch vụ công nợ đối tác), MOD-09 (đối tác hoặc khách cá nhân làm người mua, số giấy tờ qua VW-18, nhận EV-24 và EV-30, đăng ký kiểm GATE-11), MOD-14 (đồng ý nhận thông báo, email và điện thoại nhận qua VW-09, nhận EV-24 và EV-30), MOD-15 (đọc qua VW-09 để báo cáo), MOD-16 (đọc nhóm nguồn khách và đối tác qua VW-09 để cấu hình kết nối kênh bán, giai đoạn 2). Người đọc VW-09 theo hợp đồng là đúng chín module này; mỗi lần đọc kèm `HotelId`, chỉ thấy hồ sơ của khách sạn đó (D75) và nêu danh sách cột cần, VW-09 chỉ trả đúng các cột đó trong phạm vi của người đọc (hợp đồng 0.4.44, BR-M03-182; MOD-14 không có số giấy tờ, MOD-15 không có nhóm (c)). MOD-13 không đọc VW-09 và không khai phụ thuộc vào MOD-03; MOD-13 chỉ nhận EV-24 và đăng ký kiểm GATE-11 (khiếu nại chưa đóng của khách: cảnh báo). |
| Không làm | Không có tài khoản và phân quyền (core đảm nhiệm). Không tính giá: giá theo nhóm nguồn khách do MOD-04 giữ. Không gán khách vào phòng-đơn và không ghi `ReservationRoomCustomer` (MOD-06, XF-23). Không cảnh báo khi số khách gán vào một phòng vượt sức chứa loại phòng: việc này thuộc MOD-06 [CẦN XÁC NHẬN: OQ-M03-015]. Không sửa hồ sơ khách từ màn hình của module khác: MOD-06 chỉ có lệnh tạo hoặc tìm khách (CMD-04), muốn sửa thì mở hồ sơ khách ở M03-F03 (OQ-M03-014 đã đóng). Không gửi thông báo (MOD-14). Không theo dõi công nợ đối tác (MOD-08). Không có xuất file, in, báo cáo; báo cáo hoặc file chứa số giấy tờ thuộc module chủ của báo cáo. Không chuyển dữ liệu khách cũ sang (QĐ #35). Không tự dọn bản sao dữ liệu cá nhân ở module khác: MOD-06, MOD-07, MOD-09, MOD-13, MOD-14 tự dọn khi nhận EV-24. Không lưu thông tin khách nhập tay theo bill (`FolioPageInfo`, D37): bảng do MOD-08 làm chủ, không có khoá khách, MOD-03 không đọc, không ghi và không xoá, chỉ dẫn lối tới chức năng xoá của MOD-08 (BR-M03-120, BR-M03-121). Không hoàn tác ẩn danh hoá và gộp khách. Không liên kết, không gộp và không chia sẻ hồ sơ khách hoặc đối tác giữa hai khách sạn (D75); không tìm gộp nhiều khách sạn một lần và không ghi khi đang xem khách sạn khác với khách sạn chọn lúc mở (D76); nhận diện khách quen xuyên khách sạn nếu sau này cần là yêu cầu thêm. Không sao đối tác, nhóm nguồn khách và đồng ý nhận thông báo sang khách sạn khác: M03-F08 chỉ sao hồ sơ khách thành hồ sơ mới độc lập, không liên kết với bản gốc (D77). Không tự tạo nhóm nguồn khách và đối tác Khách lẻ khi khách sạn mới được tạo: không nghe EV-18, quản trị viên tạo tay ở từng khách sạn (XF-01 bước 7, D75). |
| Bản gần nhất | Bản 0.19 (R13, hợp đồng 0.4.46, D93): thêm cờ `IsOta` của nhóm nguồn khách để MOD-09 đặt người mua mặc định cho đơn OTA (BR-M03-184, AC-M03-201); thêm nút Tạo đối tác từ khách này tạo đối tác loại cá nhân cho luồng khách bỏ đi còn nợ, mã hành động `M03-F03-CREATE_PARTNER` (BR-M03-183, AC-M03-199, AC-M03-200, OQ-M03-055); PC-8 ghi đã đóng và người vận hành xác nhận (OQ-M03-026). Bản 0.18 (R11, hợp đồng 0.4.45, báo cáo kiểm lại K1-06 và K4-10): form thêm khách không có nút Vẫn tạo mới khi trùng cả số giấy tờ và quốc tịch, cùng quy tắc với CMD-04 và sao chép hồ sơ khách (BR-M03-054, AC-M03-039, AC-M03-198, OQ-M03-054 mở); câu chữ VW-09 của MOD-14 và bên đọc chỉ nhóm (a) khớp bản 0.4.45 (BR-M03-114, BR-M03-182); `RequestId` của M03-F08 sinh một lần cho mỗi ý định sao chép (BR-M03-144). Bản 0.17 (R10b, hợp đồng 0.4.44): VW-09 chỉ trả đúng cột bên đọc nêu (BR-M03-182, AC-M03-196, AC-M03-197, OQ-M03-053); chữ bản sao khiếu nại khi nhận EV-24 khớp MOD-13 (BR-M03-095, BR-M03-116). |

## 2. Danh sách chức năng

| Mã chức năng | Tên | Tác nhân | Bảng dữ liệu | Mã hành động |
|---|---|---|---|---|
| M03-F01 | Nhóm nguồn khách | Quản trị viên | `PartnerGroup` | M03-F01-VIEW; M03-F01-ADD; M03-F01-EDIT; M03-F01-DELETE |
| M03-F02 | Đối tác | Lễ tân; Kế toán; Quản trị viên | `Partner` | M03-F02-VIEW; M03-F02-ADD; M03-F02-EDIT; M03-F02-DELETE; M03-F02-LOOKUP_TAX |
| M03-F03 | Khách hàng | Lễ tân; Nhân viên chăm sóc khách hàng | `Customer`, `Partner` | M03-F03-VIEW; M03-F03-ADD; M03-F03-EDIT; M03-F03-DELETE; M03-F03-CREATE_PARTNER |
| M03-F04 | Đồng ý nhận thông báo | Lễ tân; Nhân viên chăm sóc khách hàng | `CustomerChannelConsent` | M03-F04-VIEW; M03-F04-EDIT |
| M03-F05 | Ẩn danh hoá khách | Quản trị viên; Người phụ trách dữ liệu | `Customer`, `CustomerChannelConsent`, `BatchOperation`, `BatchOperationItem` | M03-F05-ANONYMIZE; M03-F05-ANONYMIZE_BATCH |
| M03-F07 | Gộp khách | Quản trị viên; Người phụ trách dữ liệu | `Customer`, `CustomerChannelConsent` | M03-F07-MERGE |
| M03-F08 | Sao chép hồ sơ khách từ khách sạn khác | Lễ tân; Nhân viên chăm sóc khách hàng | `Customer`, `CustomerChannelConsent` | M03-F08-COPY |

<!-- file-map:start -->
## Bản đồ file của module (thư mục)

Module này là một thư mục gồm nhiều file nhỏ (D47). Đọc `00_index.md` trước, rồi chỉ đọc file của chức năng cần làm cùng `01_quy-tac-chung.md` và `05_du-lieu.md`. Mã BR, AC, OQ, LF và mã hành động giữ nguyên, không phụ thuộc file. Ghép thành một file để đọc trọn hoặc xuất Word: `node SRS/_session/tools/build-module.js <thư mục module>`.

| File | Nội dung | Đọc khi |
|---|---|---|
| `00_index.md` | Khối YAML, tóm tắt, danh sách chức năng, bản đồ file này | Luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Mục 3: quy tắc nghiệp vụ chung của module | Làm bất kỳ chức năng nào |
| `04_F01_nhom-nguon-khach.md` | M03-F01 Nhóm nguồn khách: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F02_doi-tac.md` | M03-F02 Đối tác: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F03_khach-hang.md` | M03-F03 Khách hàng: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F04_dong-y-nhan-thong-bao.md` | M03-F04 Đồng ý nhận thông báo: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F05_an-danh-hoa-khach.md` | M03-F05 Ẩn danh hoá khách: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F07_gop-khach.md` | M03-F07 Gộp khách: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F08_sao-chep-ho-so-khach-tu-khach-san-khac.md` | M03-F08 Sao chép hồ sơ khách từ khách sạn khác: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `05_du-lieu.md` | Mục 5: bảng và cột dữ liệu | Khi cần cấu trúc dữ liệu |
| `06_tich-hop.md` | Mục 6: tích hợp, đối chiếu hợp đồng luồng, phụ thuộc module khác | Khi làm việc xuyên module |
| `07_nghiem-thu.md` | Mục 7: điều kiện nghiệm thu chung (không gắn riêng một chức năng) | Khi viết kiểm thử |
| `07_nghiem-thu_F01.md` | Điều kiện nghiệm thu của M03-F01 (12 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F02.md` | Điều kiện nghiệm thu của M03-F02 (23 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F03.md` | Điều kiện nghiệm thu của M03-F03 (73 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F04.md` | Điều kiện nghiệm thu của M03-F04 (14 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F05.md` | Điều kiện nghiệm thu của M03-F05 (35 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F07.md` | Điều kiện nghiệm thu của M03-F07 (17 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F08.md` | Điều kiện nghiệm thu của M03-F08 (13 dòng AC) | Khi viết kiểm thử chức năng này |
| `08_diem-mo.md` | Mục 8: điểm mở (OQ) | Khi duyệt hoặc chốt điểm mở |
| `09_truy-vet.md` | Mục 9: truy vết nguồn và hợp đồng | Khi đối chiếu nguồn |
| `10_kiem-tra.md` | Mục 10: danh sách kiểm tra và ô duyệt | Khi duyệt module |
<!-- file-map:end -->
