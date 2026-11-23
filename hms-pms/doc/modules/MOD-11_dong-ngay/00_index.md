---
id: MOD-11
type: module-spec
title: Đóng ngày (Night Audit)
version: 0.15
status: draft
contract: SRS-FLOWS@0.4.0
phase: 1
hotel_scope: per_hotel
depends_on: [MOD-02]
used_by: [MOD-05, MOD-06, MOD-07, MOD-08, MOD-09, MOD-12, MOD-13, MOD-14, MOD-15, MOD-16]
actors: [Nhân viên ca đêm, Quản lý, Kế toán, Quản trị viên, Kỹ thuật viên, Hệ thống]
functions: [M11-F01, M11-F02, M11-F03, M11-F04, M11-F05, M11-F06]
sources:
  - _session/sources/docs/07_VanHanhHeThong/00_TongQuan.md.md
  - _session/sources/docs/07_VanHanhHeThong/01_DongNgay.md.md
  - _session/sources/docs/DB_CoSoDuLieu.md__1.md
  - _session/sources/docs/DB_CoSoDuLieu.md__3.md
  - _session/sources/docs/DB_CoSoDuLieu.md__5.md
  - _session/sources/docs/M9_QuyTacValidate.md.md
  - _session/sources/docs/M10_KeToanTaiChinh.md.md
  - _session/sources/docs/M14_VanHanhThucChien.md.md
  - _session/sources/docs/M15_QA_KeHoachKiemThu.md.md
  - _session/sources/docs/M16_OnboardingHotelMoi.md.md
  - _session/sources/docs/M18_BaoCaoDashboard.md.md
  - _session/sources/docs/UX_PhanTichManHinh.md__2.md
  - _session/sources/QUYET_DINH_CAN_CHOT.md.md
updated: 2026-11-20
---

# MOD-11 Đóng ngày (Night Audit)

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Mục đích | Giữ ngày hệ thống (ngày kinh doanh) của từng khách sạn và công bố cho mọi module đọc. Cho nhân viên ca đêm Đóng ngày để cắt kỳ kế toán theo ngày kinh doanh, cho quản lý Mở lại ngày vừa đóng khi ngày mới không còn giao dịch hiệu lực hay Check-in, Check-out, Huỷ, NoShow nào (giao dịch ở trang 100, đã huỷ theo INV-25, không tính; Đổi phòng không tính, D91; D45) và còn trong thời hạn mở lại (CF-30), và cho quản trị viên hoặc quản lý Sửa ngày hệ thống khi các ngày bị ảnh hưởng chưa có dữ liệu nghiệp vụ. Ghi nhật ký mỗi lần đóng, mở lại hoặc sửa ngày, không sửa không xoá. Khi Đóng ngày chạy bộ kiểm toàn vẹn dữ liệu (danh mục NA ở mục 3), lưu kết quả kiểm và số liệu niêm phong vào dòng Close; cho quản lý, kế toán, kỹ thuật viên Rà soát dữ liệu của các ngày đã qua bằng cùng bộ kiểm (chỉ đọc). |
| Phạm vi dữ liệu | Theo khách sạn (`per_hotel`). Ba bảng: `TimeSystem` (đúng một dòng mỗi khách sạn, cột `Date` đổi qua Đóng ngày, Mở lại ngày và Sửa ngày hệ thống), `NightAuditLog` (chỉ ghi thêm; dòng Close có thêm cột kết quả kiểm và niêm phong, mục 5) và `NightAuditAvailability` (số phòng khả dụng theo loại phòng chốt lúc Đóng ngày, chỉ ghi thêm). `TimeSystem` và `NightAuditLog` có `HotelId` bắt buộc; `NightAuditAvailability` gắn khách sạn qua `NightAuditLogId`. Mỗi chức năng chỉ xử lý một khách sạn đã chọn, chọn rồi không đổi (D13). |
| Tác nhân | Nhân viên ca đêm (lễ tân hoặc thu ngân) đóng ngày. Quản lý (GM) mở lại ngày. Quản trị viên hoặc quản lý sửa ngày hệ thống (D34). Kế toán xem nhật ký. Quản lý, kế toán hoặc kỹ thuật viên Rà soát dữ liệu. Hệ thống tạo ngày hệ thống khi nhận EV-18. Vai trò nào được dùng mã hành động nào do core cấu hình sau, giai đoạn này luồng phẳng (D12). |
| Phụ thuộc | `depends_on` chỉ có MOD-02 (khách sạn, sự kiện EV-18, dữ liệu phòng và tham số CF-12, CF-30, CF-31, CF-32 đọc qua VW-07). MOD-06 (đơn đặt phòng, phòng-đơn), MOD-07 (khai báo lưu trú), MOD-08 (giao dịch, tiền phòng), MOD-09 (hoá đơn điện tử), MOD-10 (ca làm việc) và MOD-12 (kho) KHÔNG nằm trong `depends_on`: họ đăng ký kiểm tra vào cổng GATE-05 và GATE-06 do MOD-11 làm chủ; MOD-11 chỉ chạy các kiểm tra đã đăng ký và gộp kết quả (mục 3.1 và 3.4 của hợp đồng luồng). Số sự kiện chưa giao đọc qua DC-18 của nền tảng ứng dụng, không tạo phụ thuộc giữa module. |
| Được dùng bởi | Mọi module đọc ngày hệ thống qua VW-01; module dùng thực tế: MOD-05, MOD-06, MOD-07, MOD-08, MOD-09, MOD-10, MOD-12, MOD-13, MOD-14, MOD-15, MOD-16. MOD-05 và MOD-10 nhận EV-10 (MOD-05 chỉ xử lý khi CF-27 bật), MOD-10 và MOD-09 nhận EV-11, MOD-14 nhận EV-10 (kèm `WarningCount`, `HighWarningCount`) và EV-23, MOD-15 đọc VW-14; MOD-16 đăng ký kiểm NA-36 vào GATE-05 (không bắt buộc). |
| Không làm | Không có báo cáo Night Audit (thuộc MOD-15). Không xây cơ chế khoá kỳ kế toán tháng hay quý riêng (QĐ #4). Không tự kiểm điều kiện về phòng, tiền, ca, kho, hoá đơn, khai báo lưu trú: các module đó đăng ký kiểm tra vào cổng. Không tự ghi tiền phòng khi Đóng ngày (EP-15 chưa làm): dòng vướng thiếu tiền phòng chỉ mở màn tính tiền phòng của MOD-08. Không có đóng ngày tự động theo giờ: Đóng ngày là nút do người dùng bấm. Không có đường đổi ngày hệ thống nào ngoài Đóng ngày, Mở lại ngày và Sửa ngày hệ thống có điều kiện chặn (M11-F05). Không phân quyền (core làm). Không sửa dữ liệu vi phạm do bộ kiểm tìm ra: chỉ hiện vướng, người thực hiện và đường dẫn mở chỗ sửa; vướng Chặn không sửa được bằng giao diện thì kỹ thuật viên sửa ngoài ứng dụng, quy trình là việc vận hành ngoài SRS (D85, OQ-M11-017). Không xuất file và không in ngoài chức năng xuất kết quả của Rà soát dữ liệu (M11-F06-EXPORT). |
| Bản gần nhất | Bản 0.15 (R13b, hợp đồng 0.4.47, kiểm lại V5 và V6): TX-28 (Chuyển kho của MOD-12) thêm vào danh sách giao dịch giữ khoá chia sẻ `TimeSystem` ở BR-M11-014, BR-M11-016, BR-M11-037, BR-M11-070, BR-M11-101 và `06_tich-hop` (K5-05, AC-M11-206); GATE-06 phần MOD-12: cặp dòng kho là hai dòng cùng dòng chi tiết gốc mà cả hai mang ngày từ `FromDate`, dòng Import đứng riêng vẫn tính (K5-02, BR-M11-041, AC-M11-205); NA-21 miễn thêm phiếu thu gốc đã đảo và cặp dòng kho huỷ của ngày đã Mở lại (bảng NA của `01_quy-tac-chung`); sửa chữ cũ "mặc định 24 giờ" ở `09_truy-vet` (K6-08); mã mới AC-M11-205, AC-M11-206, không đổi BR và OQ. Bản 0.14 (R13, hợp đồng 0.4.46, D92 và D93): NA-03 là Chặn và NA-04 chỉ đơn tạm giữ (BR-M11-019, BR-M11-076, AC-M11-026, AC-M11-081, AC-M11-117, AC-M11-119, AC-M11-129, AC-M11-130, AC-M11-201); kiểm sẵn mới NA-37 ngày hệ thống trễ từ hai ngày đồng hồ, mức Cảnh báo cần lý do, mã vướng `NGAY_HE_THONG_TRE`, không bắt buộc, không rà soát, K là 36 khi có MOD-16 và 35 khi chưa có (BR-M11-108 mới, BR-M11-056, BR-M11-076, BR-M11-077, BR-M11-099, BR-M11-100, AC-M11-202, AC-M11-116, AC-M11-158); lý do của mã kiểm Cảnh báo cần lý do từ 10 đến 500 ký tự (BR-M11-080, AC-M11-121, AC-M11-203); CF-30 mặc định 0 nên Mở lại ngày mặc định không dùng được, thông điệp nêu cách bật, mọi AC dùng Mở lại ngày đặt rõ CF-30 lớn hơn 0 (BR-M11-075, AC-M11-200 mới, OQ-M11-031 mới, OQ-M11-016); GATE-06 phần MOD-12 đếm mọi kho và bỏ cặp dòng kho đối ứng (BR-M11-041, AC-M11-204 mới), phần MOD-10 miễn ca mở trước Close của mọi người dùng (BR-M11-042, AC-M11-054); CF-27 mặc định Bật ghi ở `06_tich-hop`; OQ-M11-032 mới (NA-03 Chặn, chờ người dùng xem); mã mới BR-M11-108, AC-M11-200, AC-M11-201, AC-M11-202, AC-M11-203, AC-M11-204, OQ-M11-031, OQ-M11-032. Bản 0.13 (R11, hợp đồng 0.4.45, kiểm lại V3 và V4): CF-31 là số nguyên từ 5 đến 295 và không nhỏ hơn CF-12 (K4-11, BR-M11-016, BR-M11-081, BR-M11-101); cận dưới 2000-01-01 của ngày hệ thống bắt đầu theo hợp đồng, OQ-M11-025 đóng theo hợp đồng (K4-03, BR-M11-011, BR-M11-055); TX-18 ghi `ERR-BUSY` (K4-07, BR-M11-101); `ExpectedDate` thiếu hoặc sai trả `ERR-INPUT` và bỏ giới hạn 64 ký tự của `RequestId` (K3-06, BR-M11-106, AC-M11-172, OQ-M11-029, OQ-M11-030 mới); AC-M11-199 dựng được với CF-12 bằng 5 và thêm ca CF-31 bằng 295 (K3-05); `RequestId` một lần cho mỗi ý định thao tác (K4-01, BR-M11-031); đã đọc thêm `09_truy-vet` và `10_kiem-tra`. Bản 0.12 (D91, R10b, hợp đồng 0.4.44): khoảng giá trị của CF-31 (số nguyên từ 5 đến 300 và không nhỏ hơn CF-12) ghi đúng ở mọi chỗ, danh sách giao dịch TX-11 nhận `ERR-BUSY` đủ sáu thao tác của MOD-02 (BR-M11-016, BR-M11-101); nhật ký core trong cùng TX-08 và nguyên nhân `GHI_LOI` gồm core từ chối ghi (BR-M11-025, BR-M11-032); Mở lại ngày không hoàn tác việc đặt Dirty của MOD-05, đóng OQ-M11-028 (BR-M11-045); GATE-06 của MOD-08 chỉ tính phiếu thu gốc chưa bị đảo (BR-M11-039); phạm vi mã `ERR-INPUT` (BR-M11-106, BR-M11-107, OQ-M11-029 đã đóng); ba AC mới AC-M11-197, AC-M11-198, AC-M11-199. Bản 0.11 (D91, R10, hợp đồng 0.4.43, duyệt lại R9): Đổi phòng không còn chặn Mở lại ngày; tra `RequestId` trước mọi so sánh `Expected`; TX-08 và TX-18 chờ khoá độc quyền tối đa CF-31 giây rồi trả `ERR-BUSY`; khoá `CheckReasons` là mã kiểm NA-nn; `LastCloseAt` và đối soát NA-34 theo dòng Close mới nhất chưa bị Mở lại; bỏ cờ lùi quá 31 ngày ở Sửa ngày hệ thống; ba mã nguyên nhân của EV-23; cận dưới 2000-01-01 cho ngày hệ thống bắt đầu; kiểm đầu vào ở máy chủ cho Mở lại ngày, Sửa ngày hệ thống và Rà soát; thêm AC thuê ngày ra trong ngày nhận (D83) và AC tính niêm phong từ giao dịch thô. Số liệu: 6 chức năng, 107 quy tắc BR, 206 điều kiện AC, 32 điểm mở OQ (11 mở, 21 đã đóng) |

## 2. Danh sách chức năng

| Mã chức năng | Tên | Tác nhân | Bảng dữ liệu | Mã hành động |
|---|---|---|---|---|
| M11-F01 | Ngày hệ thống | Nhân viên ca đêm; Quản lý; Kế toán; Hệ thống | `TimeSystem` | M11-F01-VIEW |
| M11-F02 | Đóng ngày | Nhân viên ca đêm | `TimeSystem`; `NightAuditLog`; `NightAuditAvailability` | M11-F02-VIEW; M11-F02-CLOSE_DAY |
| M11-F03 | Mở lại ngày | Quản lý | `TimeSystem`; `NightAuditLog` | M11-F03-VIEW; M11-F03-REOPEN_DAY |
| M11-F04 | Nhật ký đóng ngày | Kế toán; Quản lý | `NightAuditLog`; `NightAuditAvailability` | M11-F04-VIEW |
| M11-F05 | Sửa ngày hệ thống | Quản trị viên; Quản lý | `TimeSystem`; `NightAuditLog` | M11-F05-VIEW; M11-F05-SET_DATE |
| M11-F06 | Rà soát dữ liệu | Quản lý; Kế toán; Kỹ thuật viên | không ghi bảng nào; đọc kết quả kiểm của các module qua GATE-05 chế độ `Scan` | M11-F06-VIEW; M11-F06-RUN_SCAN; M11-F06-EXPORT |

<!-- file-map:start -->
## Bản đồ file của module (thư mục)

Module này là một thư mục gồm nhiều file nhỏ (D47). Đọc `00_index.md` trước, rồi chỉ đọc file của chức năng cần làm cùng `01_quy-tac-chung.md` và `05_du-lieu.md`. Mã BR, AC, OQ, LF và mã hành động giữ nguyên, không phụ thuộc file. Ghép thành một file để đọc trọn hoặc xuất Word: `node SRS/_session/tools/build-module.js <thư mục module>`.

| File | Nội dung | Đọc khi |
|---|---|---|
| `00_index.md` | Khối YAML, tóm tắt, danh sách chức năng, bản đồ file này | Luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Mục 3: quy tắc nghiệp vụ chung của module | Làm bất kỳ chức năng nào |
| `04_F01_ngay-he-thong.md` | M11-F01 Ngày hệ thống: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F02_dong-ngay.md` | M11-F02 Đóng ngày: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F03_mo-lai-ngay.md` | M11-F03 Mở lại ngày: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F04_nhat-ky-dong-ngay.md` | M11-F04 Nhật ký đóng ngày: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F05_sua-ngay-he-thong.md` | M11-F05 Sửa ngày hệ thống: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F06_ra-soat-du-lieu.md` | M11-F06 Rà soát dữ liệu: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `05_du-lieu.md` | Mục 5: bảng và cột dữ liệu | Khi cần cấu trúc dữ liệu |
| `06_tich-hop.md` | Mục 6: tích hợp, đối chiếu hợp đồng luồng, phụ thuộc module khác | Khi làm việc xuyên module |
| `07_nghiem-thu.md` | Mục 7: điều kiện nghiệm thu chung (không gắn riêng một chức năng) | Khi viết kiểm thử |
| `07_nghiem-thu_F01.md` | Điều kiện nghiệm thu của M11-F01 (13 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F02.md` | Điều kiện nghiệm thu của M11-F02 (97 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F03.md` | Điều kiện nghiệm thu của M11-F03 (44 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F04.md` | Điều kiện nghiệm thu của M11-F04 (10 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F05.md` | Điều kiện nghiệm thu của M11-F05 (17 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F06.md` | Điều kiện nghiệm thu của M11-F06 (17 dòng AC) | Khi viết kiểm thử chức năng này |
| `08_diem-mo.md` | Mục 8: điểm mở (OQ) | Khi duyệt hoặc chốt điểm mở |
| `09_truy-vet.md` | Mục 9: truy vết nguồn và hợp đồng | Khi đối chiếu nguồn |
| `10_kiem-tra.md` | Mục 10: danh sách kiểm tra và ô duyệt | Khi duyệt module |
<!-- file-map:end -->
