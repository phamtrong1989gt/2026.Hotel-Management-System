---
id: MOD-04
type: module-spec
title: Bảng giá
version: 0.14
status: draft
contract: SRS-FLOWS@0.4.0
phase: 1
hotel_scope: per_hotel
depends_on: [MOD-02, MOD-03]
used_by: [MOD-06, MOD-08, MOD-16]
actors: [GM, Quản trị viên]
functions: [M04-F01, M04-F02, M04-F03]
sources:
  - _session/sources/docs/04_BangGia/00_TongQuan.md.md
  - _session/sources/docs/04_BangGia/01_GiaTheoNgay.md.md
  - _session/sources/docs/04_BangGia/02_GiaTheoGio.md.md
  - _session/sources/docs/04_BangGia/03_PhuPhiEAL.md.md
  - _session/sources/docs/DB_CoSoDuLieu.md__1.md
  - _session/sources/docs/DB_CoSoDuLieu.md__2.md
  - _session/sources/docs/DB_CoSoDuLieu.md__5.md
  - _session/sources/docs/M16_OnboardingHotelMoi.md.md
  - _session/sources/docs/UX_PhanTichManHinh.md__4.md
  - _session/sources/docs/M9_QuyTacValidate.md.md
  - _session/sources/docs/M15_QA_KeHoachKiemThu.md.md
  - _session/sources/QUYET_DINH_CAN_CHOT.md.md
updated: 2026-11-20
---

# MOD-04 Bảng giá

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Mục đích | Quản lý ba bộ giá phòng độc lập theo hình thức thuê: giá theo ngày (có Sao chép giá; giá luôn là giá NET, đã gồm thuế phí, nên ô giá ngày, mốc giờ và mốc phụ phí ghi mới đều mang `IsNET` true; Lưu tạm nhập được giá riêng cho từng loại phòng), giá theo giờ (có tham số giá giờ CF-18), phụ phí đến sớm và về muộn. Cả ba bộ cùng áp theo cặp loại phòng và nhóm nguồn khách, và mọi thay đổi giá ghi `AuditLog` giá trị cũ và mới (INV-21). Module công bố khung nhìn tra giá `GetPrice` (VW-08) để MOD-06 và MOD-08 đọc giá hoặc nhận lý do thiếu giá; từ bản 0.6 khung nhìn có thêm dạng khoảng ngày cho giá theo ngày (nhiều loại phòng, tối đa 720 ngày một lần gọi) để MOD-16 tra giá cả cửa sổ đồng bộ kênh bán mà không gọi từng ngày. |
| Phạm vi dữ liệu | Riêng theo khách sạn đã chọn (D13): sáu bảng (`TicketPriceForDay`, `TicketPriceForHour`, `TicketPriceForHourItem`, `TicketPriceEALCheckIn`, `TicketPriceEALCheckInItem`, `TicketPriceHourSetting`) đều thuộc một khách sạn, `HotelId` không đổi sau khi tạo (bảng mốc thuộc khách sạn của tiêu đề cha). Nhóm nguồn khách (`PartnerGroup`) của MOD-03 thuộc đúng khách sạn của bảng giá (D75): cột `PartnerGroupId` của ba bảng `TicketPriceForDay`, `TicketPriceForHour` và `TicketPriceEALCheckIn` chỉ trỏ nhóm cùng `HotelId` (BR-M04-077, INV-37); hai khách sạn có nhóm riêng và bảng giá riêng, không chia sẻ. |
| Tác nhân | GM và quản trị viên. Quyền gán theo nút trong core, giai đoạn này luồng phẳng (D12). |
| Phụ thuộc | MOD-02 (loại phòng của khách sạn, danh sách khách sạn, phút ân hạn `MinutesBlock` của khách sạn, đọc qua VW-07), MOD-03 (nhóm nguồn khách của khách sạn đang chọn, đọc qua VW-09 kèm `HotelId`, chỉ nhóm (a), BR-M04-083). MOD-04 không đọc ngày hệ thống của MOD-11: ngày tra giá do bên gọi truyền vào. |
| Được dùng bởi | MOD-06 (chốt giá từng đêm lúc tạo đơn, thêm phòng, đổi ngày, đổi nhóm nguồn khách, Check-in) và MOD-08 (tính tiền phòng theo giờ và phụ phí đến sớm, về muộn) qua VW-08. Từ giai đoạn 2, MOD-16 (kết nối kênh bán) đọc giá theo ngày của nhiều loại phòng và nhiều ngày qua VW-08 dạng khoảng ngày (BR-M04-073). |
| Không làm | Không có Rate Plan, số đêm tối thiểu, ngừng bán (điểm gắn về sau: EP-05). Không có giá hiệu lực theo khoảng thời gian. Không có đa tiền tệ (chỉ VND). Không chọn dịch vụ ghi tiền, không tính thuế, phí, chiết khấu (thuộc MOD-08). Không có giá nền: Sao chép giá tạo ô giá độc lập ở nhóm đích và không giữ liên kết với nhóm nguồn; không sao chép giá giữa loại phòng; giá giờ và phụ phí không có Sao chép giá. Không đưa vào hai thực thể còn sót ở bản cũ `RoomTypePricePerDay` và `RoomTypePricePerHour` (có mô hình và API nhưng không có giao diện nào dùng). Không có xuất file hay in. |
| Bản gần nhất | Bản 0.14 (R10b, hợp đồng 0.4.44): đóng OQ-M04-024 (VW-08 ghi rõ phụ phí có số giờ tính 0 bị từ chối) và OQ-M04-022 (tên tiêu đề giữ duy nhất theo khách sạn, Xoá giá nhiều ô gọi DC-12 theo lô tối đa 100 mã, AC-M04-117); lưới giá ngày thuộc ngoại lệ (a) của DC-14. Bản 0.13 (D91, R10, hợp đồng 0.4.43, duyệt lại R9): tiêu đề giá giờ và phụ phí mới luôn tắt và bật khi đã có mốc; ràng buộc duy nhất có điều kiện cho tiêu đề bật; `Minutes` cắt giây và số giờ tính 0 chỉ áp cho giá giờ; ba nút của lưới giá ngày theo ngữ cảnh lần Tìm kiếm gần nhất, Áp dụng so và ghi cùng giao dịch; Sao chép giá kiểm mã băm xem trước; bảng thông điệp theo trường và cảnh báo giá bất thường. Số liệu: 3 chức năng, 94 quy tắc BR, 117 điều kiện AC, 24 điểm mở OQ |

## 2. Danh sách chức năng

| Mã chức năng | Tên | Tác nhân | Bảng dữ liệu | Mã hành động |
|---|---|---|---|---|
| M04-F01 | Giá theo ngày | GM, Quản trị viên | `TicketPriceForDay` | M04-F01-VIEW; M04-F01-STAGE; M04-F01-APPLY; M04-F01-COPY_PRICE; M04-F01-DELETE |
| M04-F02 | Giá theo giờ | GM, Quản trị viên | `TicketPriceForHour`; `TicketPriceForHourItem`; `TicketPriceHourSetting` | M04-F02-VIEW; M04-F02-ADD; M04-F02-EDIT; M04-F02-DELETE; M04-F02-ITEM_VIEW; M04-F02-ITEM_ADD; M04-F02-ITEM_EDIT; M04-F02-ITEM_DELETE; M04-F02-SETTING_EDIT |
| M04-F03 | Phụ phí đến sớm và về muộn | GM, Quản trị viên | `TicketPriceEALCheckIn`; `TicketPriceEALCheckInItem` | M04-F03-VIEW; M04-F03-ADD; M04-F03-EDIT; M04-F03-DELETE; M04-F03-ITEM_VIEW; M04-F03-ITEM_ADD; M04-F03-ITEM_EDIT; M04-F03-ITEM_DELETE |

<!-- file-map:start -->
## Bản đồ file của module (thư mục)

Module này là một thư mục gồm nhiều file nhỏ (D47). Đọc `00_index.md` trước, rồi chỉ đọc file của chức năng cần làm cùng `01_quy-tac-chung.md` và `05_du-lieu.md`. Mã BR, AC, OQ, LF và mã hành động giữ nguyên, không phụ thuộc file. Ghép thành một file để đọc trọn hoặc xuất Word: `node SRS/_session/tools/build-module.js <thư mục module>`.

| File | Nội dung | Đọc khi |
|---|---|---|
| `00_index.md` | Khối YAML, tóm tắt, danh sách chức năng, bản đồ file này | Luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Mục 3: quy tắc nghiệp vụ chung của module | Làm bất kỳ chức năng nào |
| `04_F01_gia-theo-ngay.md` | M04-F01 Giá theo ngày: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F02_gia-theo-gio.md` | M04-F02 Giá theo giờ: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F03_phu-phi-den-som-va-ve-muon.md` | M04-F03 Phụ phí đến sớm và về muộn: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `05_du-lieu.md` | Mục 5: bảng và cột dữ liệu | Khi cần cấu trúc dữ liệu |
| `06_tich-hop.md` | Mục 6: tích hợp, đối chiếu hợp đồng luồng, phụ thuộc module khác | Khi làm việc xuyên module |
| `07_nghiem-thu.md` | Mục 7: điều kiện nghiệm thu chung (không gắn riêng một chức năng) | Khi viết kiểm thử |
| `07_nghiem-thu_F01.md` | Điều kiện nghiệm thu của M04-F01 (37 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F02.md` | Điều kiện nghiệm thu của M04-F02 (31 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F03.md` | Điều kiện nghiệm thu của M04-F03 (27 dòng AC) | Khi viết kiểm thử chức năng này |
| `08_diem-mo.md` | Mục 8: điểm mở (OQ) | Khi duyệt hoặc chốt điểm mở |
| `09_truy-vet.md` | Mục 9: truy vết nguồn và hợp đồng | Khi đối chiếu nguồn |
| `10_kiem-tra.md` | Mục 10: danh sách kiểm tra và ô duyệt | Khi duyệt module |
<!-- file-map:end -->
