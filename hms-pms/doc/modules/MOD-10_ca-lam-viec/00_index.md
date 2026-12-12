---
id: MOD-10
type: module-spec
title: Ca làm việc
version: 0.12
status: draft
contract: SRS-FLOWS@0.4.0
phase: 1
hotel_scope: per_hotel
depends_on: [MOD-02, MOD-08]
used_by: []
actors: [Lễ tân, Thu ngân, Quản lý, Kế toán, Quản trị viên, Hệ thống]
functions: [M10-F01, M10-F02, M10-F03, M10-F04, M10-F05, M10-F06, M10-F07, M10-F08, M10-F09]
sources:
  - _session/sources/docs/M14_VanHanhThucChien.md.md
  - _session/sources/QUYET_DINH_CAN_CHOT.md.md
  - _session/sources/docs/M0_TongQuan.md.md
  - _session/sources/LO_TRINH_TRIEN_KHAI.md.md
  - _session/sources/docs/M10_KeToanTaiChinh.md.md
  - _session/sources/docs/DB_CoSoDuLieu.md__1.md
  - _session/sources/docs/DB_CoSoDuLieu.md__3.md
  - _session/sources/docs/DB_CoSoDuLieu.md__5.md
  - _session/sources/docs/UX_PhanTichManHinh.md__1.md
  - _session/sources/docs/UX_PhanTichManHinh.md__2.md
  - _session/sources/docs/UX_PhanTichManHinh.md__3.md
  - _session/sources/docs/UX_PhanTichManHinh.md__4.md
updated: 2026-11-20
---

# MOD-10 Ca làm việc

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Mục đích | Quản lý ca làm việc của lễ tân và thu ngân: khai danh mục ca (ví dụ ca sáng, chiều, đêm) để chọn khi mở ca, mở ca với tiền mặt đầu ca, ghi nộp két và chi tiền mặt trong ca (khoản chi vượt hạn mức chờ người thứ hai xác nhận), đóng ca với tiền mặt cuối ca đếm thực tế và chênh lệch so với tiền mặt kỳ vọng tính từ giao dịch, đóng cưỡng bức ca quên đóng, duyệt chênh lệch vượt ngưỡng, in báo cáo bàn giao ca. Cho MOD-08 biết ca đang mở của người thực hiện khi ghi và huỷ tiền, và cho MOD-11 biết ca nào còn vướng (mức Chặn, decisions Shift #47) khi Đóng ngày, Mở lại ngày và Sửa ngày hệ thống. Đăng ký thêm vào bộ kiểm toàn vẹn Đóng ngày (D48) bốn kiểm về ca và giao dịch tiền mặt: NA-11 (giao dịch tiền mặt không gắn ca), NA-12 (giao dịch gắn ca sai hoặc của người khác), NA-13 (số liệu và giải trình của ca đã đóng trong ngày), NA-14 (ca của chính người đóng ngày mở quá 24 giờ), cùng kiểm NA-08 (ca của người dùng khác còn mở) đã có; ba kiểm NA-11, NA-12, NA-13 dùng lại cho Rà soát dữ liệu (XF-33) theo từng ngày. Mỗi vướng mang người thực hiện, thời điểm ghi và đường dẫn xem. Làm ngay ở giai đoạn 1 (QĐ #2). |
| Phạm vi dữ liệu | Theo khách sạn (`per_hotel`). Bảy bảng mới, không có trong từ điển dữ liệu cũ (58 bảng): `Shift` (ca), `ShiftDefinition` (danh mục ca: tên, giờ bắt đầu, giờ kết thúc, thứ tự, để chọn ca lúc Mở ca), `ShiftCloseRequest` (yêu cầu đóng ca chờ duyệt), `ShiftCashMovement` (khoản nộp két và chi tiền mặt, kể cả trạng thái xác nhận của khoản chi), `ShiftOpeningEdit` (lần sửa tiền đầu ca, chỉ ghi thêm), `ShiftDayCut` (mốc đóng ngày và mở lại ngày đã nhận), `ShiftSetting` (ngưỡng CF-05, hạn mức chi CF-19, số lần đếm lại tối đa CF-20, dùng két chung CF-44, số giờ tối đa của ca CF-45). Mọi bảng có `HotelId` bắt buộc. Mỗi chức năng chỉ xử lý một khách sạn đã chọn, chọn rồi không đổi (D13). Cột `Transaction.ShiftId` do MOD-08 ghi, MOD-10 không ghi. |
| Tác nhân | Lễ tân và Thu ngân mở ca, ghi nộp két và chi tiền mặt, đóng ca, sửa tiền đầu ca; Quản lý duyệt chênh lệch, xác nhận hoặc từ chối khoản chi vượt hạn mức của người khác, đóng cưỡng bức ca quên đóng, đặt ngưỡng cùng tham số kiểm soát; Kế toán xem danh sách ca và in báo cáo bàn giao; Quản trị viên đặt ngưỡng cùng tham số kiểm soát; Hệ thống trả lời kiểm tra cổng chặn, nhận sự kiện và công bố khung nhìn. Vai trò nào dùng mã hành động nào do core cấu hình sau, giai đoạn này luồng phẳng (D12). |
| Phụ thuộc | `depends_on`: MOD-02 (tên khách sạn và thời hạn chờ khoá CF-31 qua VW-07), MOD-08 (đọc sổ giao dịch theo `ShiftId` qua VW-05). MOD-11 KHÔNG nằm trong `depends_on`: MOD-10 nhận EV-10 và EV-11 do MOD-11 phát và đăng ký kiểm tra vào GATE-05 và GATE-06 do MOD-11 làm chủ. MOD-10 cũng đăng ký kiểm tra vào GATE-09 và GATE-07 do MOD-08 làm chủ. MOD-10 đọc VW-01 chỉ để chép ngày hệ thống vào sổ ca (hiển thị «ngày hệ thống + giờ trong ngày», decisions Shift #43, #45), không so, không chặn. |
| Được dùng bởi | Chưa có module đọc trực tiếp: VW-11 chưa có người đọc ở giai đoạn 1 (hợp đồng 0.4.0); báo cáo mới thêm sau qua EP-06 (MOD-15 truy vấn số liệu ca theo XF-12 bước 5) sẽ đọc VW-11. MOD-08 hỏi ca qua kiểm tra đăng ký ở GATE-09 và GATE-07, MOD-11 hỏi qua GATE-05 và GATE-06; hai module này không đọc VW-11 và không khai phụ thuộc. MOD-14 nhận EV-14 (không đồng bộ) để báo quản lý khi chênh lệch khác 0 (XF-17 bước 4); MOD-14 không đọc dữ liệu của MOD-10. |
| Không làm | Không ghi, sửa hay gỡ `Transaction.ShiftId` và không tạo giao dịch tiền (MOD-08). Không giữ ngày hệ thống và không đóng ca khi Đóng ngày (MOD-11). Không quản lý két hay quầy thu ngân: mỗi ca là một người với tiền mặt của mình, trừ khi khách sạn bật CF-44 (một két chung, mỗi khách sạn một ca chưa đóng tại một thời điểm, BR-M10-092). Khoản chi tiền mặt của ca chỉ để đối soát tiền mặt, không phải sổ chi phí và không có chứng từ, thuế. Không đóng ca tự động theo giờ. Không xuất file, chỉ in báo cáo bàn giao ca. Không có báo cáo tổng hợp nhiều khách sạn (D21). Không phân quyền (core làm). Không ghi thu công nợ đối tác vào ca: phiếu thu công nợ của MOD-08 chỉ dùng dịch vụ không tiền mặt, không phải giao dịch của ca và MOD-10 không đọc phiếu thu đó (BR-M10-009). Các kiểm toàn vẹn NA-08, NA-11, NA-12, NA-13, NA-14 chỉ đọc: không sửa ca, không gắn hay gỡ `ShiftId`, không đổi giao dịch, và ở chế độ Rà soát không khoá `TimeSystem` (BR-M10-083, BR-M10-089). Mở lại ngày vướng `CA_SAU_DONG_NGAY` cho mọi ca mở sau thời điểm Close, kể cả ca không có giao dịch nào (D45); từ hợp đồng 0.4.46 (D92) ca của bất kỳ người dùng nào mở từ trước thời điểm Close được miễn dù đóng sau Close, nên chỉ khi ca kế tiếp đã mở thì Mở lại ngày mới không dùng được dù còn trong thời hạn CF-30. |
| Bản gần nhất | Bản 0.12 (R13b, hợp đồng 0.4.47, kiểm lại V5 và V6): cột cờ `Shift.ThresholdAtCloseSet` theo hợp đồng, đóng OQ-M10-046 (BR-M10-106, BR-M10-087, `05_du-lieu`); chữ cũ "GATE-06 không miễn ca nào" ở OQ-M10-037 sửa theo DC-10 bản 0.4.47 và BR-M10-105 nêu cùng cách (K6-05); nhãn AC-M10-150 sửa thành ca Chờ duyệt đóng (K6-10); không đổi số BR và AC, không mã mới. Bản 0.11 (R13, hợp đồng 0.4.46, D92 và D93): thêm chức năng M10-F09 Danh mục ca (bảng `ShiftDefinition`: tên, giờ bắt đầu, giờ kết thúc, ca qua nửa đêm, thứ tự, ngừng dùng; năm mã hành động mới khai `inherit_from`) và Mở ca có ô chọn ca tuỳ chọn gợi ý theo giờ hiện tại, không ràng buộc giờ, lưu `Shift.ShiftDefinitionId`, VW-11 công bố cột này (BR-M10-107, BR-M10-108, BR-M10-109, BR-M10-110, BR-M10-111, BR-M10-112, BR-M10-113, BR-M10-114, BR-M10-115, AC-M10-152, AC-M10-153, AC-M10-154, AC-M10-155, AC-M10-156, AC-M10-157, AC-M10-158, AC-M10-159, AC-M10-161; OQ-M10-044 hoãn lịch phân ca, OQ-M10-045); NA-13 (b) so ngưỡng đã lưu `Shift.ThresholdAtClose` lúc đóng, ca cũ so CF-05 hiện hành, đóng OQ-M10-026 (BR-M10-106, BR-M10-087, AC-M10-094, AC-M10-150, AC-M10-151; cột nội bộ `ThresholdAtCloseSet` và OQ-M10-046); GATE-06 miễn ca mở từ trước Close của mọi người dùng, chỉ ca mở sau Close vướng (BR-M10-060, BR-M10-105, AC-M10-050, AC-M10-051, AC-M10-136, AC-M10-149); ghi nguồn cờ `IsCash` ở NA-11 (BR-M10-085, AC-M10-160); mọi AC dùng Mở lại ngày đặt CF-30 là 24 giờ; mã mới BR-M10-106, BR-M10-107, BR-M10-108, BR-M10-109, BR-M10-110, BR-M10-111, BR-M10-112, BR-M10-113, BR-M10-114, BR-M10-115, AC-M10-149, AC-M10-150, AC-M10-151, AC-M10-152, AC-M10-153, AC-M10-154, AC-M10-155, AC-M10-156, AC-M10-157, AC-M10-158, AC-M10-159, AC-M10-160, AC-M10-161, OQ-M10-044, OQ-M10-045, OQ-M10-046. Bản 0.10 (R11, hợp đồng 0.4.45, kiểm lại V3): `CommandRequest` có cột phụ do MOD-10 khai (mã nguyên nhân `EXPECTED_CASH_DOI` hoặc `SO_DEM_KHAC_LAN_XEM`, `ShiftId`, `CountedCash`, cờ đã dùng) và `ERR-STATE` do số đếm khác lần Xem cuối không miễn đếm lại (K3-04, BR-M10-093, BR-M10-102, AC-M10-148); một đường đọc cho sáu số của ca là dạng gom, dạng danh sách chỉ cho bảng (K3-03, LF-M10-01, BR-M10-072, AC-M10-086); chủ ca chưa Xem vẫn Đóng ca và NA-13 (c2) Đạt (BR-M10-095, AC-M10-140); chữ "ca đã đóng" theo `SourceShiftClosed` (BR-M10-012); `RequestId` sinh lúc mở hộp thoại ở các bước luồng; đã đọc thêm `04_F03`, `04_F06`, `09_truy-vet`, `10_kiem-tra`. Bản 0.9 (D91, R10b, hợp đồng 0.4.44): `SourceShiftClosed` đúng cả khi ca của giao dịch gốc Chờ duyệt đóng nên ô `HasRealCash` hiện cho ca Closed và PendingClose, ngữ cảnh GATE-07 và GATE-09 mang danh sách mã giao dịch gốc (BR-M10-012, BR-M10-058, BR-M10-091); nguồn đọc của bảng tổng hợp theo phương thức là dạng danh sách của VW-05 (BR-M10-046); đóng OQ-M10-038, OQ-M10-041, OQ-M10-042 theo hợp đồng; ghi nhãn hợp đồng 0.4.44 ở BR-M10-093, BR-M10-094, BR-M10-101, BR-M10-102; hai AC mới AC-M10-146, AC-M10-147. Bản 0.8 (D91, R10, hợp đồng 0.4.43, duyệt lại R9): Xem chênh lệch của quản lý ở Đóng cưỡng bức không ghi vào ca; điều kiện và `RequestId` của lệnh Xem; Đóng ca mang đúng số đã Xem; đếm mù chỉ ở màn Đóng ca; hai tổng tách dấu của báo cáo bàn giao ca và dòng Sửa sổ tách khỏi hàng tổng; lưu số bàn giao lúc Mở ca, chặn Mở ca khi CF-44 bật mà còn ca chưa đóng của người khác; máy chủ kiểm đầu vào; khoảng nửa mở của NA-13, NA-13 (c2) áp cho đóng cưỡng bức; ngoại lệ NA-12 của INV-05; thứ tự khoá; bỏ lọc ngày khi xem ca chưa đóng; sửa các AC tự mâu thuẫn. Số liệu: 9 chức năng, 115 quy tắc BR, 161 điều kiện AC, 46 điểm mở OQ (8 mở, 38 đã đóng) |

## 2. Danh sách chức năng

| Mã chức năng | Tên | Tác nhân | Bảng dữ liệu | Mã hành động |
|---|---|---|---|---|
| M10-F01 | Mở ca | Lễ tân; Thu ngân | `Shift`; `ShiftOpeningEdit` | M10-F01-VIEW; M10-F01-OPEN; M10-F01-EDIT_OPENING |
| M10-F02 | Đóng ca | Lễ tân; Thu ngân | `Shift`; `ShiftCloseRequest` | M10-F02-VIEW; M10-F02-CLOSE; M10-F02-WITHDRAW |
| M10-F03 | Duyệt chênh lệch ca | Quản lý | `ShiftCloseRequest`; `Shift` | M10-F03-VIEW; M10-F03-APPROVE; M10-F03-REJECT |
| M10-F04 | Đóng ca cưỡng bức | Quản lý | `Shift` | M10-F04-VIEW; M10-F04-FORCE_CLOSE |
| M10-F05 | Danh sách ca và báo cáo bàn giao ca | Lễ tân; Thu ngân; Quản lý; Kế toán | `Shift`; `ShiftCloseRequest`; `ShiftCashMovement`; `ShiftOpeningEdit`; `ShiftDayCut` | M10-F05-VIEW; M10-F05-VIEW_DETAIL; M10-F05-PRINT |
| M10-F06 | Ngưỡng chênh lệch và tham số kiểm soát ca | Quản lý; Quản trị viên | `ShiftSetting` | M10-F06-VIEW; M10-F06-EDIT |
| M10-F07 | Kiểm tra ca cho cổng chặn, mốc đóng ngày và khung nhìn ca | Hệ thống; Quản lý; Kế toán | `Shift`; `ShiftCashMovement`; `ShiftDayCut`; `ShiftSetting` | M10-F07-VIEW |
| M10-F08 | Nộp két và chi tiền mặt trong ca | Lễ tân; Thu ngân; Quản lý | `ShiftCashMovement` | M10-F08-VIEW; M10-F08-ADD; M10-F08-VOID; M10-F08-CONFIRM; M10-F08-REJECT |
| M10-F09 | Danh mục ca | Quản lý; Quản trị viên | `ShiftDefinition` | M10-F09-VIEW; M10-F09-ADD; M10-F09-EDIT; M10-F09-DEACTIVATE; M10-F09-REACTIVATE |

<!-- file-map:start -->
## Bản đồ file của module (thư mục)

Module này là một thư mục gồm nhiều file nhỏ (D47). Đọc `00_index.md` trước, rồi chỉ đọc file của chức năng cần làm cùng `01_quy-tac-chung.md` và `05_du-lieu.md`. Mã BR, AC, OQ, LF và mã hành động giữ nguyên, không phụ thuộc file. Ghép thành một file để đọc trọn hoặc xuất Word: `node SRS/_session/tools/build-module.js <thư mục module>`.

| File | Nội dung | Đọc khi |
|---|---|---|
| `00_index.md` | Khối YAML, tóm tắt, danh sách chức năng, bản đồ file này | Luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Mục 3: quy tắc nghiệp vụ chung của module | Làm bất kỳ chức năng nào |
| `04_F01_mo-ca.md` | M10-F01 Mở ca: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F02_dong-ca.md` | M10-F02 Đóng ca: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F03_duyet-chenh-lech-ca.md` | M10-F03 Duyệt chênh lệch ca: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F04_dong-ca-cuong-buc.md` | M10-F04 Đóng ca cưỡng bức: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F05_danh-sach-ca-va-bao-cao-ban-giao-ca.md` | M10-F05 Danh sách ca và báo cáo bàn giao ca: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F06_nguong-chenh-lech-va-tham-so-kiem-soat.md` | M10-F06 Ngưỡng chênh lệch và tham số kiểm soát ca: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F07_kiem-tra-ca-cho-cong-chan-moc-dong-ngay.md` | M10-F07 Kiểm tra ca cho cổng chặn, mốc đóng ngày và khung nhìn ca: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F08_nop-ket-va-chi-tien-mat-trong-ca.md` | M10-F08 Nộp két và chi tiền mặt trong ca: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F09_danh-muc-ca.md` | M10-F09 Danh mục ca: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `05_du-lieu.md` | Mục 5: bảng và cột dữ liệu | Khi cần cấu trúc dữ liệu |
| `06_tich-hop.md` | Mục 6: tích hợp, đối chiếu hợp đồng luồng, phụ thuộc module khác | Khi làm việc xuyên module |
| `07_nghiem-thu.md` | Mục 7: điều kiện nghiệm thu chung (không gắn riêng một chức năng) | Khi viết kiểm thử |
| `07_nghiem-thu_F01.md` | Điều kiện nghiệm thu của M10-F01 (17 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F02.md` | Điều kiện nghiệm thu của M10-F02 (20 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F03.md` | Điều kiện nghiệm thu của M10-F03 (6 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F04.md` | Điều kiện nghiệm thu của M10-F04 (9 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F05.md` | Điều kiện nghiệm thu của M10-F05 (14 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F06.md` | Điều kiện nghiệm thu của M10-F06 (12 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F07.md` | Điều kiện nghiệm thu của M10-F07 (49 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F08.md` | Điều kiện nghiệm thu của M10-F08 (14 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F09.md` | Điều kiện nghiệm thu của M10-F09 (6 dòng AC) | Khi viết kiểm thử chức năng này |
| `08_diem-mo.md` | Mục 8: điểm mở (OQ) | Khi duyệt hoặc chốt điểm mở |
| `09_truy-vet.md` | Mục 9: truy vết nguồn và hợp đồng | Khi đối chiếu nguồn |
| `10_kiem-tra.md` | Mục 10: danh sách kiểm tra và ô duyệt | Khi duyệt module |
<!-- file-map:end -->
