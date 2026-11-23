---
id: MOD-12
type: module-spec
title: Kho tối thiểu
version: 0.11
status: draft
contract: SRS-FLOWS@0.4.0
phase: 1
hotel_scope: per_hotel
depends_on: [MOD-01, MOD-02, MOD-08, MOD-11]
used_by: [MOD-15]
actors: [Nhân viên kho, Thu ngân, Quản lý, Hệ thống]
functions: [M12-F01, M12-F02, M12-F03, M12-F04, M12-F05, M12-F06, M12-F07]
sources:
  - _session/sources/docs/07_VanHanhHeThong/00_TongQuan.md.md
  - _session/sources/docs/07_VanHanhHeThong/02_Kho.md.md
  - _session/sources/docs/DB_CoSoDuLieu.md__2.md
  - _session/sources/docs/DB_CoSoDuLieu.md__3.md
  - _session/sources/docs/DB_CoSoDuLieu.md__5.md
  - _session/sources/docs/06_GiaoDichHoaDon/01_Transaction.md.md
  - _session/sources/docs/02_DanhMuc/01_Hotel.md.md
  - _session/sources/docs/M13_HaTangDevOps.md.md
  - _session/sources/docs/M9_QuyTacValidate.md.md
  - _session/sources/docs/M15_QA_KeHoachKiemThu.md.md
  - _session/sources/docs/M18_BaoCaoDashboard.md.md
  - _session/sources/docs/UX_PhanTichManHinh.md__3.md
  - _session/sources/QUYET_DINH_CAN_CHOT.md.md
updated: 2026-11-20
---

# MOD-12 Kho tối thiểu

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Mục đích | Ghi mọi biến động hàng hoá của sản phẩm có bật theo dõi kho vào một sổ chỉ ghi thêm (`StockMovement`) và tính tồn từ sổ đó theo (kho, sản phẩm), không lưu số tồn; nhập kho vào một kho và chuyển hàng giữa các kho (từ hợp đồng 0.4.46, D93). Cho nhân viên kho nhập kho và kiểm kê bằng phiếu nhiều dòng (nhập số đếm, hệ thống tính lệch, phiếu có dòng với giá trị lệch vượt ngưỡng CF-21 cần người thứ hai duyệt); tự trừ kho khi bán sản phẩm, tự trả kho khi trả hàng hoặc huỷ giao dịch. Cảnh báo quản lý khi tồn nhỏ hơn 0 nhưng không chặn bán, và báo cho người đóng ngày khi kho lệch giao dịch, tồn âm, phiếu kiểm kê treo hoặc có dòng ghi sai ngày. |
| Phạm vi dữ liệu | Theo khách sạn (`per_hotel`). Năm bảng do MOD-12 làm chủ: `StockMovement` (chỉ ghi thêm, mỗi dòng có `HotelId` bất biến và `WarehouseId` bắt buộc), `StockCount` và `StockCountLine` (phiếu kiểm kê nhiều dòng, bản 0.4.0, mỗi phiếu một kho), `StockTransfer` (phiếu chuyển kho một sản phẩm, bản 0.4.46), `StockSetting` (ngưỡng duyệt CF-21 của khách sạn). Sản phẩm, danh mục kho (`Warehouse`), đơn vị tính, giao dịch và ngày hệ thống không do MOD-12 làm chủ: MOD-12 chỉ đọc qua VW-07, VW-10, VW-05, VW-01 và VW-14. Mỗi chức năng chỉ xử lý một khách sạn đã chọn, chọn rồi không đổi (D13). |
| Tác nhân | Nhân viên kho (nhập kho, lập và ghi phiếu kiểm kê, tra cứu). Thu ngân (nhập kho). Quản lý (lập phiếu kiểm kê, duyệt hoặc từ chối phiếu kiểm kê với tư cách người thứ hai, đặt ngưỡng duyệt, đối soát, nhận cảnh báo tồn âm). Hệ thống (ghi dòng kho khi nhận EV-05 và EV-06, phát EV-13, trả lời kiểm tra của GATE-05 và GATE-06). Vai trò nào dùng mã hành động nào do core cấu hình sau, giai đoạn này luồng phẳng (D12). |
| Phụ thuộc | `depends_on`: MOD-01 (tên đơn vị tính qua VW-10), MOD-02 (sản phẩm, cờ `UseWarehouse` và `Price`, danh mục kho `Warehouse` và `Service.WarehouseId` qua VW-07), MOD-08 (dòng chi tiết giao dịch qua VW-05; nhận EV-05 và EV-06 đồng bộ), MOD-11 (ngày hệ thống qua VW-01 và dòng Close theo ngày qua VW-14). Chiều ngược lên đi bằng sự kiện và cổng: MOD-08 phát EV-05 và EV-06 đồng bộ vào MOD-12; MOD-12 đăng ký kiểm tra vào GATE-05 (bốn kiểm toàn vẹn kho) và GATE-06 của MOD-11; MOD-12 phát EV-13 cho MOD-14. |
| Được dùng bởi | MOD-08 (gọi bộ xử lý EV-05 và EV-06 trong giao dịch ghi tiền và huỷ giao dịch), MOD-11 (chạy kiểm tra của MOD-12 ở GATE-05, GATE-06 và Rà soát dữ liệu XF-33), MOD-14 (nhận EV-13 để gửi cảnh báo tồn âm), MOD-15 (đọc VW-13 cho báo cáo tồn kho và báo cáo kiểm soát điều chỉnh kiểm kê). |
| Không làm | Không đặt hàng nhà cung cấp, không FIFO hay FEFO, không giá vốn, không lô và hạn dùng (EP-07 giữ chỗ cho mở rộng sau; EP-20 kiểm minibar trước Check-out và theo dõi tổn thất chưa làm). Không chặn bán khi thiếu tồn (GAP-09). Không tạo sản phẩm và không đặt cờ `UseWarehouse` (thuộc MOD-02). Không báo cáo tồn kho (thuộc MOD-15, đọc VW-13). Không phiếu nhập hàng nhiều dòng: Nhập kho mỗi lần lưu là một dòng của một sản phẩm vào một kho; Chuyển kho mỗi phiếu một sản phẩm giữa hai kho; chỉ kiểm kê là phiếu nhiều dòng, mỗi phiếu một kho. Không quy đổi đơn vị: Nhập kho theo đúng đơn vị tính của sản phẩm (BR-M12-026), người nhập tự đổi thùng ra lon; hao hụt, hỏng, hết hạn và dùng nội bộ đi qua phiếu kiểm kê, không có loại xuất riêng (EP-20 chưa làm; OQ-M12-020 đã đóng). Không xuất file, không in. Không chuyển dữ liệu kho từ hệ thống cũ (QĐ #31, #35). Không phân quyền (core làm). Không có kho riêng cho tủ minibar của phòng [CẦN XÁC NHẬN: OQ-M12-013]. MOD-12 làm chủ máy trạng thái SM-10 (phiếu kiểm kê, BR-M12-049) và không gọi lệnh `CMD-nn`; MOD-12 làm chủ cấu hình CF-21 (ngưỡng duyệt phiếu kiểm kê). Bốn kiểm toàn vẹn kho của Đóng ngày chỉ đọc và báo, không sửa dòng kho và không tự ghi điều chỉnh (BR-M12-065). |
| Hợp đồng 0.4.41 (R7b) | SM-10 đã có hai kích hoạt Nháp sang Đã ghi (Bỏ dòng cuối cùng cần ghi, Ghi phiếu khi không còn dòng cần ghi) và điều kiện `CountDate` không nhỏ hơn ngày hệ thống cho gửi duyệt và Duyệt; tên trường lệnh `ExpectedStatus`, `ExpectedUpdatedDate` là tên của hợp đồng; mã lọc VW-05 là `TransactionItem.Id`; CF-21 so từng dòng, đặt 0 là mọi dòng Lệch khác 0 cần duyệt; phiếu Chờ duyệt không có người thứ hai giữ mặc định chờ người dùng (ND-4, BR-M12-078). |
| Hợp đồng 0.4.43 (R10, D91) | SM-10 có giá trị `Result` thứ năm Bỏ qua cho dòng của sản phẩm bị tắt theo dõi kho, tính như Khớp nên phiếu không kẹt ở Chờ duyệt (BR-M12-050, BR-M12-054, BR-M12-055, BR-M12-060); VW-13 có dạng tổng Nhập, Xuất, Điều chỉnh cho khoảng tối đa 366 ngày (BR-M12-045); GATE-06 ghi mã vướng `KHO_CO_BIEN_DONG_NGAY_MOI` (BR-M12-044); thứ tự khoá có `Partner` và `Complaint`, `RequestId` chỉ lưu kết quả Thành công và `ERR-STATE` (BR-M12-011, BR-M12-012); số đếm AC-M12-114 và AC-M12-115 sửa thành 118 dòng Khớp; module version 0.7, `contract` giữ `SRS-FLOWS@0.4.0` (CR-08). |
| Hợp đồng 0.4.44 (R10b) | Module version 0.8. Phong bì EV-05 hoặc EV-06 thiếu mã đối tượng hoặc thời điểm thì bộ xử lý không ghi kho và ghi nhật ký vận hành, thiếu người thực hiện thì vẫn ghi dòng kho với `CreatedUser` trống (BR-M12-079, AC-M12-140, OQ-M12-027); VW-13 dạng tổng và `Result` 4 `Skipped` của SM-10 khớp chữ hợp đồng (BR-M12-045, BR-M12-054, BR-M12-060); NA-21 nhận một lý do chung cho hai dòng kết quả và mã vướng GATE-06 `KHO_CO_BIEN_DONG_NGAY_MOI` đã ở BR-M12-066 và BR-M12-044. |
| Hợp đồng 0.4.45 (R11) | Module version 0.9. `RequestId` sinh một lần cho mỗi ý định thao tác (mở hộp thoại hoặc form), giữ khi bấm lại hoặc tải lại, lệnh không có hộp thoại riêng mỗi lần bấm là thao tác mới (BR-M12-012, AC-M12-138); `ExpectedDate` thiếu hoặc sai ở lệnh ghi kho nhận `ERR-INPUT` (BR-M12-011, AC-M12-141); OQ-M12-025 đóng vì MOD-01 đã làm cảnh báo đổi `Name` đơn vị tính (BR-M12-026); AC-M12-098 tách hai khoảng một ngày cho rõ số vướng. |
| Hợp đồng 0.4.46 (R13) | Module version 0.10 (D92, D93). Sổ tồn theo (kho, sản phẩm): `StockMovement.WarehouseId` bắt buộc, Kho chính là kho `KHO_CHINH` của MOD-02, dữ liệu cũ vào Kho chính (BR-M12-003, BR-M12-015, BR-M12-080); Nhập kho chọn một kho (BR-M12-083); phiếu kiểm kê thuộc một kho và `StockCountLine.UnitPrice` chép `Product.Price` lúc thêm dòng, giá trị lệch và ngưỡng CF-21 không đổi khi đổi giá bán (BR-M12-081, BR-M12-082); chức năng mới M12-F07 Chuyển kho với bảng `StockTransfer` và TX-28 (BR-M12-086, BR-M12-087, BR-M12-088, BR-M12-089); EV-05, EV-06 và EV-13 mang kho (BR-M12-085, BR-M12-013); GATE-06 đếm mọi kho và bỏ cặp dòng tự sinh của giao dịch bán đã huỷ (BR-M12-044); NA-21 phần kho, NA-28 và NA-29 theo từng kho (BR-M12-066, BR-M12-068, BR-M12-069); VW-13 theo kho (BR-M12-045, BR-M12-084); nhắc người thứ hai khi lưu CF-21 (BR-M12-062); AC-M12-034 đặt CF-30 lớn hơn 0; `contract` giữ `SRS-FLOWS@0.4.0` (CR-08). |
| Hợp đồng 0.4.47 (R13b) | Module version 0.11. NA-21 phần kho miễn cặp dòng kho tự sinh của giao dịch bán đã huỷ mà cả hai dòng mang ngày lớn hơn D, nên đóng lại ngày vừa Mở lại không báo `GHI_SAI_NGAY` (BR-M12-066, AC-M12-163, K5-02); Chuyển kho cho kho nguồn đã Ngừng sử dụng, kho đích phải đang Sử dụng, OQ-M12-031 đóng (BR-M12-086, AC-M12-166); BR-M12-080 nêu ngoại lệ Adjustment của phiếu đã lập (K5-10); AC cho huỷ và trả hàng vào kho đã ngừng, Ghi và Duyệt phiếu sau khi kho ngừng (AC-M12-164, AC-M12-165, K5-09); `Note` của dòng chuyển kho cắt ở 500 ký tự (BR-M12-087, AC-M12-167, K5-13); `StockCountLine.UnitPrice` khớp SM-10 và OQ-M12-028 đóng (K5-13); Tình trạng của VW-13 tính trên tập kho đang xem, dạng theo từng kho chỉ trả cặp có dòng, OQ-M12-030 đóng (BR-M12-019, BR-M12-045, AC-M12-142, K5-03); dạng tổng VW-13 có tham số `SplitTransfer` (BR-M12-045, AC-M12-168); EV-13 gộp theo (kho, sản phẩm, ngày) (BR-M12-013); tên cột `StockTransfer`, mã `KHO_CHINH` và `ERR-INPUT` của TX-28 khớp hợp đồng; `contract` giữ `SRS-FLOWS@0.4.0` (CR-08). |

## 2. Danh sách chức năng

| Mã chức năng | Tên | Tác nhân | Bảng dữ liệu | Mã hành động |
|---|---|---|---|---|
| M12-F01 | Tồn kho theo sản phẩm | Nhân viên kho; Thu ngân; Quản lý | `StockMovement` | M12-F01-VIEW |
| M12-F02 | Sổ biến động kho | Nhân viên kho; Thu ngân; Quản lý | `StockMovement` | M12-F02-VIEW |
| M12-F03 | Nhập kho | Nhân viên kho; Thu ngân | `StockMovement` | M12-F03-ADD |
| M12-F04 | Điều chỉnh kiểm kê (phiếu kiểm kê) | Nhân viên kho; Quản lý | `StockCount`; `StockCountLine`; `StockMovement` | M12-F04-VIEW; M12-F04-ADD; M12-F04-EDIT; M12-F04-DELETE; M12-F04-POST |
| M12-F05 | Ghi kho tự động và đối soát giao dịch | Hệ thống; Nhân viên kho; Quản lý | `StockMovement` | M12-F05-VIEW |
| M12-F06 | Duyệt phiếu kiểm kê | Quản lý | `StockCount`; `StockCountLine`; `StockSetting`; `StockMovement` | M12-F06-VIEW; M12-F06-APPROVE; M12-F06-REJECT; M12-F06-SETTING_EDIT |
| M12-F07 | Chuyển kho | Nhân viên kho; Thu ngân | `StockTransfer`; `StockMovement` | M12-F07-VIEW; M12-F07-ADD |

<!-- file-map:start -->
## Bản đồ file của module (thư mục)

Module này là một thư mục gồm nhiều file nhỏ (D47). Đọc `00_index.md` trước, rồi chỉ đọc file của chức năng cần làm cùng `01_quy-tac-chung.md` và `05_du-lieu.md`. Mã BR, AC, OQ, LF và mã hành động giữ nguyên, không phụ thuộc file. Ghép thành một file để đọc trọn hoặc xuất Word: `node SRS/_session/tools/build-module.js <thư mục module>`.

| File | Nội dung | Đọc khi |
|---|---|---|
| `00_index.md` | Khối YAML, tóm tắt, danh sách chức năng, bản đồ file này | Luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Mục 3: quy tắc nghiệp vụ chung của module | Làm bất kỳ chức năng nào |
| `04_F01_ton-kho-theo-san-pham.md` | M12-F01 Tồn kho theo sản phẩm: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F02_so-bien-dong-kho.md` | M12-F02 Sổ biến động kho: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F03_nhap-kho.md` | M12-F03 Nhập kho: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F04_dieu-chinh-kiem-ke-phieu-kiem-ke.md` | M12-F04 Điều chỉnh kiểm kê (phiếu kiểm kê): màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F05_ghi-kho-tu-dong-va-doi-soat-giao-dich.md` | M12-F05 Ghi kho tự động và đối soát giao dịch: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F06_duyet-phieu-kiem-ke.md` | M12-F06 Duyệt phiếu kiểm kê: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F07_chuyen-kho.md` | M12-F07 Chuyển kho: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `05_du-lieu.md` | Mục 5: bảng và cột dữ liệu | Khi cần cấu trúc dữ liệu |
| `06_tich-hop.md` | Mục 6: tích hợp, đối chiếu hợp đồng luồng, phụ thuộc module khác | Khi làm việc xuyên module |
| `07_nghiem-thu.md` | Mục 7: điều kiện nghiệm thu chung (không gắn riêng một chức năng; 14 dòng AC) | Khi viết kiểm thử |
| `07_nghiem-thu_F01.md` | Điều kiện nghiệm thu của M12-F01 (12 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F02.md` | Điều kiện nghiệm thu của M12-F02 (4 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F03.md` | Điều kiện nghiệm thu của M12-F03 (8 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F04.md` | Điều kiện nghiệm thu của M12-F04 (41 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F05.md` | Điều kiện nghiệm thu của M12-F05 (60 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F06.md` | Điều kiện nghiệm thu của M12-F06 (20 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F07.md` | Điều kiện nghiệm thu của M12-F07 (9 dòng AC) | Khi viết kiểm thử chức năng này |
| `08_diem-mo.md` | Mục 8: điểm mở (OQ) | Khi duyệt hoặc chốt điểm mở |
| `09_truy-vet.md` | Mục 9: truy vết nguồn và hợp đồng | Khi đối chiếu nguồn |
| `10_kiem-tra.md` | Mục 10: danh sách kiểm tra và ô duyệt | Khi duyệt module |
<!-- file-map:end -->
