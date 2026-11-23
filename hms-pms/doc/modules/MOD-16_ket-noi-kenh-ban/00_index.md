---
id: MOD-16
type: module-spec
title: Kết nối kênh bán
version: 0.16
status: draft
contract: SRS-FLOWS@0.4.0
phase: 2
hotel_scope: per_hotel
depends_on: [MOD-01, MOD-02, MOD-03, MOD-04, MOD-06, MOD-11]
used_by: []
actors: [Quản trị viên, Quản lý khách sạn, Lễ tân, Hệ thống]
functions: [M16-F01, M16-F02, M16-F03, M16-F04, M16-F05, M16-F06, M16-F07, M16-F08]
sources:
  - _session/sources/HOTELLINK_tai-lieu-cong-khai.md
  - _session/sources/docs/M8_ChuanQuocTe_SoSanh.md.md
  - _session/sources/docs/DB_CoSoDuLieu.md__2.md
  - _session/sources/code/HOTELLINK_ma-nguon-nguoi-dung.md
updated: 2026-11-20
---

# MOD-16 Kết nối kênh bán

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Mục đích | Nối phần mềm với Hotel Link (nhà cung cấp trung gian, channel manager) để bán phòng qua các đại lý trực tuyến: đẩy số phòng trống, giá cơ bản và Stop Sell của từng loại phòng lên kênh bằng bảng thay đổi riêng và job tách khỏi luồng chính (giá và Stop Sell chỉ chạy khi bộ chuyển đổi khai khả năng đó, với Hotel Link hiện chỉ đẩy số phòng trống), tự gọi API kéo đơn mới, đơn sửa, đơn huỷ về khi ứng dụng chạy nền (hoặc khi nhân viên bấm Kéo ngay), kiểm còn phòng rồi áp vào đơn đặt phòng theo cách áp Tự động hoặc Duyệt tay (D53), và cho nhân viên theo dõi lỗi, thử lại, đối soát và xử lý thủ công các đơn chưa áp. Module bật hoặc tắt theo từng khách sạn bằng cấu hình đặt ở MOD-02; tắt thì không ghi hàng đợi, không chạy job, không gọi kênh và ẩn mọi màn hình (INV-31). Lớp giao tiếp với Hotel Link tách thành bộ chuyển đổi khai bảng khả năng theo DC-21; đặc tả chỉ mô tả dữ liệu theo nghĩa nghiệp vụ vì chưa có tài liệu API chính thức, và đã đối chiếu với mã Hotel Link do người dùng tự làm (D82). |
| Phạm vi dữ liệu | `per_hotel`. Mọi bảng mang `HotelId` bắt buộc và bất biến: `ChannelConnection` (một dòng mỗi khách sạn), `ChannelConnectionState`, `ChannelCredential`, `ChannelCatalog`, `ChannelRoomMap`, `ChannelSourceMap`, `ChannelStopSell`, `ChannelChange`, `ChannelAriState`, `ChannelInbox`, `ChannelInboxRoom`, `ChannelInboxRoomNight`, `ChannelInboxExtra`, `ChannelSyncLog`, `ChannelJobLease`. Chức năng chỉ xử lý một khách sạn đã chọn, chọn rồi không đổi (D13). Job nền chạy từng khách sạn một và chỉ cho khách sạn bật CF-33. |
| Tác nhân | Quản trị viên (cấu hình kết nối, ánh xạ, chuyển chạy thật); Quản lý khách sạn (đóng bán, đồng bộ thủ công, theo dõi, đối soát); Lễ tân (xem và xử lý đơn kênh Cần xử lý); Hệ thống (nhận sự kiện, job đẩy, kéo, áp, đối soát, dọn dẹp). Tác nhân là đề xuất của người viết; quyền gán theo nút trong core, giai đoạn này luồng phẳng (D12). |
| Phụ thuộc | `depends_on`: MOD-01 (đọc VW-10: nguồn đặt phòng, hình thức thanh toán, tiền tệ và tỷ giá của quốc tịch), MOD-02 (đọc VW-07: loại phòng, phòng, cờ CF-33, `Hotel.ChannelSyncChangedAt`, dịch vụ `ROOM_DAY` đã gán với thuế suất và phí), MOD-03 (đọc VW-09 kèm `HotelId` của kết nối kênh: nhóm nguồn khách và đối tác của đúng khách sạn đó, D75), MOD-04 (đọc VW-08: giá kèm `IsNET`, kể cả dạng khoảng ngày), MOD-06 (đọc VW-02, VW-03, VW-04; ghi đơn bằng CMD-08), MOD-11 (đọc VW-01: ngày hệ thống). Sự kiện từ MOD-06 (EV-01, EV-04, EV-08, EV-09, EV-20, EV-27, EV-28), MOD-02 (EV-21, EV-31) và MOD-04 (EV-22) đi bằng bên nhận sự kiện, không khai phụ thuộc (CR-05, CR-06). Module thuộc tầng 3 Vệ tinh (mục 3.1 của hợp đồng). |
| Được dùng bởi | Không module nào (`used_by` rỗng). MOD-15 có thể thêm báo cáo theo kênh bán sau qua EP-06, đọc VW-04 (`OnlineCode`, nguồn đặt phòng). MOD-14 nhận EV-32 để báo quản lý khi đơn vào danh sách xử lý thủ công vì hết phòng (đề xuất, OQ-M16-036); EV-33 chưa có bên nhận (EP-04). |
| Không làm | Không gọi kênh trong luồng đặt phòng, đổi phòng, huỷ hay bất kỳ luồng nghiệp vụ nào khác (D50). Không viết định dạng truyền tin hay tên điểm gọi của Hotel Link (HL-1, OQ-M16-001). Không đẩy số đêm tối thiểu và tối đa, CTA, CTD, release period, gói giá nhiều bậc (EP-22, OQ-M16-015); không xử lý tiền kênh thu hộ, thẻ ảo, hoàn huỷ theo từng kênh và không ghi thanh toán, cọc, hoá đơn cho đơn kênh (EP-23, GAP-50, OQ-M16-016). Không tạo hồ sơ khách (`Customer`) và không ghi danh sách khách trong phòng từ đơn kênh (OQ-M16-019). Không ghi khoản phạt, dịch vụ thêm, phí thanh toán, đặt cọc, giảm giá hay thuế phí thu tại khách sạn của đơn kênh thành giao dịch (GAP-50, OQ-M16-047, OQ-M16-050). Không chạy đẩy giá và đẩy Stop Sell khi bộ chuyển đổi chưa khai khả năng đó, hiện là trường hợp của Hotel Link (BR-M16-139, OQ-M16-048). Không xếp phòng cho đơn kênh: đơn tạo ra chưa có phòng, lễ tân xếp bằng chức năng đặt phòng. Số phòng giữ lại không bán qua kênh chỉ là một số cố định cho mỗi loại phòng (`ReserveRooms`); chưa giữ lại theo ngày, theo mùa hay theo đại lý (OQ-M16-014, D55). Không chờ kênh đẩy đơn sang (D53). Không giữ phòng tạm cho đơn chờ duyệt (GAP-52, OQ-M16-032). Không kết nối từng đại lý trực tuyến riêng (D50). Không hỗ trợ nhiều nhà cung cấp cùng lúc ở một khách sạn (EP-21). Không ánh xạ dịch vụ vì "mã dịch vụ" của Hotel Link chưa rõ (HL-5, OQ-M16-010). Không phân quyền, core làm (OQ-M16-030). |
| Hợp đồng 0.4.44 (R10b; module version 0.14) | `ERR-BUSY` của CMD-08 khớp XF-35 bước 6 và TX-24 của hợp đồng, OQ-M16-059 đóng (BR-M16-160); phong bì sự kiện thiếu mã đối tượng hoặc thời điểm thì không xử lý và ghi nhật ký vận hành (BR-M16-060, AC-M16-166); `HeldRooms` của VW-02 gồm cả phòng-đơn của phòng ngoài tập cho thuê nên số phòng trống đẩy lên có thể thấp hơn ô Trống của sơ đồ phòng (BR-M16-016, AC-M16-167). |
| Hợp đồng 0.4.45 (R11; module version 0.15) | Hợp đồng 0.4.45 không đổi mã nào của MOD-16; chỉ rà chữ `RequestId` mỗi lần bấm thành một lần cho mỗi ý định thao tác (BR-M16-005, AC-M16-006). Đã đọc 167 AC (ô quá dài chỉ đọc khoảng 900 ký tự đầu), F03 và F05, tính lại số học (cửa sổ 720 ngày, giá gồm thuế phí, tỷ giá EUR, giãn cách thử lại, chia lô 10 ngày) và không thấy lỗi. |
| Hợp đồng 0.4.47 (R13b; module version 0.16) | EV-01 mang thêm `IsHold` và Xác nhận đặt phòng phát lại EV-01 mang `IsHold` false; MOD-16 không đổi hành vi (đơn tạm giữ vẫn giữ phòng nên số phòng trống trên kênh vẫn giảm lúc tạo), chỉ ghi chú ở `06_tich-hop` hàng EV-01 (BR-M16-059, BR-M16-061); không đổi mã BR, AC hay OQ. |

## 2. Danh sách chức năng

| Mã chức năng | Tên | Tác nhân | Bảng dữ liệu | Mã hành động |
|---|---|---|---|---|
| M16-F01 | Cấu hình kết nối kênh | Quản trị viên; Hệ thống | `ChannelConnection`; `ChannelConnectionState`; `ChannelCredential` | M16-F01-VIEW; M16-F01-EDIT; M16-F01-SET_MODES; M16-F01-SET_CREDENTIAL; M16-F01-CLEAR_CREDENTIAL; M16-F01-TEST_CONNECTION; M16-F01-PAUSE; M16-F01-RESUME; M16-F01-GO_LIVE; M16-F01-BACK_TO_TEST |
| M16-F02 | Ánh xạ loại phòng, gói giá và nguồn đặt phòng | Quản trị viên | `ChannelCatalog`; `ChannelRoomMap`; `ChannelSourceMap` | M16-F02-VIEW; M16-F02-FETCH_CATALOG; M16-F02-ADD; M16-F02-EDIT; M16-F02-UNMAP; M16-F02-SOURCE_ADD; M16-F02-SOURCE_EDIT; M16-F02-SOURCE_REMOVE |
| M16-F03 | Đóng bán (Stop Sell) | Quản lý khách sạn | `ChannelStopSell` | M16-F03-VIEW; M16-F03-ADD; M16-F03-EDIT; M16-F03-REOPEN |
| M16-F04 | Hàng đợi thay đổi đi và job đẩy lên kênh | Hệ thống; Quản lý khách sạn | `ChannelChange`; `ChannelAriState`; `ChannelJobLease`; `ChannelConnectionState` | M16-F04-VIEW; M16-F04-RUN_NOW; M16-F04-RETRY; M16-F04-SKIP |
| M16-F05 | Đồng bộ thủ công lên kênh | Quản lý khách sạn; Quản trị viên | `ChannelChange`; `ChannelAriState`; `ChannelConnectionState` | M16-F05-PREVIEW; M16-F05-PUSH_DIFF; M16-F05-PUSH_ALL; M16-F05-FULL_SYNC |
| M16-F06 | Nhận đơn từ kênh | Hệ thống; Quản lý khách sạn; Lễ tân | `ChannelInbox`; `ChannelInboxRoom`; `ChannelInboxRoomNight`; `ChannelInboxExtra`; `ChannelConnectionState` | M16-F06-VIEW; M16-F06-PULL_NOW |
| M16-F07 | Áp đơn kênh vào đặt phòng và danh sách Cần xử lý | Hệ thống; Lễ tân; Quản lý khách sạn | `ChannelInbox` | M16-F07-VIEW; M16-F07-APPROVE; M16-F07-APPROVE_MANY; M16-F07-REJECT; M16-F07-RETRY; M16-F07-APPLY_OVERBOOK; M16-F07-MARK_HANDLED; M16-F07-IGNORE |
| M16-F08 | Theo dõi, nhật ký và đối soát | Quản lý khách sạn; Quản trị viên | `ChannelSyncLog`; `ChannelAriState` | M16-F08-VIEW; M16-F08-VIEW_LOG; M16-F08-RECONCILE; M16-F08-EXPORT |

<!-- file-map:start -->
## Bản đồ file của module (thư mục)

Module này là một thư mục gồm nhiều file nhỏ (D47). Đọc `00_index.md` trước, rồi chỉ đọc file của chức năng cần làm cùng `01_quy-tac-chung.md` và `05_du-lieu.md`. Mã BR, AC, OQ, LF và mã hành động giữ nguyên, không phụ thuộc file. Ghép thành một file để đọc trọn hoặc xuất Word: `node SRS/_session/tools/build-module.js <thư mục module>`.

| File | Nội dung | Đọc khi |
|---|---|---|
| `00_index.md` | Khối YAML, tóm tắt, danh sách chức năng, bản đồ file này | Luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Mục 3: quy tắc nghiệp vụ chung của module | Làm bất kỳ chức năng nào |
| `04_F01_cau-hinh-ket-noi-kenh.md` | M16-F01 Cấu hình kết nối kênh: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F02_anh-xa-loai-phong-goi-gia-va-nguon-dat.md` | M16-F02 Ánh xạ loại phòng, gói giá và nguồn đặt phòng: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F03_dong-ban-stop-sell.md` | M16-F03 Đóng bán (Stop Sell): màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F04_hang-doi-thay-doi-di-va-job-day-len-kenh.md` | M16-F04 Hàng đợi thay đổi đi và job đẩy lên kênh: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F05_dong-bo-thu-cong-len-kenh.md` | M16-F05 Đồng bộ thủ công lên kênh: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F06_nhan-don-tu-kenh.md` | M16-F06 Nhận đơn từ kênh: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F07_ap-don-kenh-vao-dat-phong-va-danh-sach.md` | M16-F07 Áp đơn kênh vào đặt phòng và danh sách Cần xử lý: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F08_theo-doi-nhat-ky-va-doi-soat.md` | M16-F08 Theo dõi, nhật ký và đối soát: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `05_du-lieu.md` | Mục 5: bảng và cột dữ liệu | Khi cần cấu trúc dữ liệu |
| `06_tich-hop.md` | Mục 6: tích hợp, đối chiếu hợp đồng luồng, phụ thuộc module khác | Khi làm việc xuyên module |
| `07_nghiem-thu.md` | Mục 7: điều kiện nghiệm thu chung (không gắn riêng một chức năng) | Khi viết kiểm thử |
| `07_nghiem-thu_F01.md` | Điều kiện nghiệm thu của M16-F01 (19 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F02.md` | Điều kiện nghiệm thu của M16-F02 (13 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F03.md` | Điều kiện nghiệm thu của M16-F03 (9 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F04.md` | Điều kiện nghiệm thu của M16-F04 (24 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F05.md` | Điều kiện nghiệm thu của M16-F05 (9 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F06.md` | Điều kiện nghiệm thu của M16-F06 (28 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F07.md` | Điều kiện nghiệm thu của M16-F07 (34 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F08.md` | Điều kiện nghiệm thu của M16-F08 (11 dòng AC) | Khi viết kiểm thử chức năng này |
| `08_diem-mo.md` | Mục 8: điểm mở (OQ) | Khi duyệt hoặc chốt điểm mở |
| `09_truy-vet.md` | Mục 9: truy vết nguồn và hợp đồng | Khi đối chiếu nguồn |
| `10_kiem-tra.md` | Mục 10: danh sách kiểm tra và ô duyệt | Khi duyệt module |
<!-- file-map:end -->
