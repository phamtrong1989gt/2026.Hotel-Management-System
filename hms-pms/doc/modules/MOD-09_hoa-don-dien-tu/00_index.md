---
id: MOD-09
type: module-spec
title: Hoá đơn điện tử
version: 0.23
status: draft
contract: SRS-FLOWS@0.4.0
phase: 1
hotel_scope: per_hotel
depends_on: [MOD-01, MOD-02, MOD-03, MOD-06, MOD-08, MOD-11]
used_by: [MOD-15]
actors: [Kế toán, Quản lý, Quản trị viên, Hệ thống]
functions: [M09-F01, M09-F02, M09-F03, M09-F04, M09-F05, M09-F06]
sources:
  - _session/sources/docs/M12_PhapLyTuanThu.md.md
  - _session/sources/QUYET_DINH_CAN_CHOT.md.md
  - _session/sources/docs/DB_CoSoDuLieu.md__1.md
  - _session/sources/docs/DB_CoSoDuLieu.md__2.md
  - _session/sources/docs/DB_CoSoDuLieu.md__3.md
  - _session/sources/docs/DB_CoSoDuLieu.md__5.md
  - _session/sources/docs/M9_QuyTacValidate.md.md
  - _session/sources/docs/M10_KeToanTaiChinh.md.md
  - _session/sources/docs/M11_BaoMat.md.md
  - _session/sources/docs/M15_QA_KeHoachKiemThu.md.md
  - _session/sources/docs/M19_ThongBaoTuDong.md.md
  - _session/sources/docs/M16_OnboardingHotelMoi.md.md
  - _session/sources/docs/M7_PhuLuc.md.md
  - _session/sources/docs/06_GiaoDichHoaDon/00_TongQuan.md.md
  - _session/sources/code/HDDT_Minvoice_ma-nguon-nguoi-dung.md
  - _session/sources/code/HDDT_FAST_Export_ma-nguon-nguoi-dung.md
  - _session/sources/code/HDDT_Viettel_ma-nguon-nguoi-dung.md
  - _session/sources/code/HDDT_Viettel_ma-nguon-nguoi-dung__1.md
  - _session/sources/code/HDDT_Viettel_ma-nguon-nguoi-dung__2.md
updated: 2026-11-20
---

# MOD-09 Hoá đơn điện tử

## 1. Tóm tắt

| Mục | Nội dung |
|---|---|
| Mục đích | Lập hoá đơn điện tử bằng cách chọn một hoặc nhiều bill (một trang `Page` của một Folio, DC-15) của một hoặc nhiều đơn hoàn tất (DC-16) cùng khách sạn; hoá đơn gồm các giao dịch Revenue của bill đã chọn (D35). Ký và phát hành qua nhà cung cấp hoá đơn đã cấu hình (một thao tác Ký và phát hành khi bộ chuyển đổi ký luôn, hai thao tác Ký rồi Phát hành khi bộ chuyển đổi tạo nháp rồi ký; xem trước hoá đơn nháp và xem hoá đơn đã phát hành bằng file do nhà cung cấp dựng, D86), rồi điều chỉnh, thay thế hoặc huỷ hoá đơn đã phát hành theo máy trạng thái SM-02, bảo đảm một bill không nằm trong hai hoá đơn còn hiệu lực (INV-13). Không gắn cứng với nhà cung cấp nào: nhà cung cấp là một dòng cấu hình cộng một bộ chuyển đổi (EP-02); đổi nhà cung cấp chỉ bằng chọn lại `ProviderCode` ở cấu hình của khách sạn, không sửa mã module, vì mỗi bộ chuyển đổi khai một bảng khả năng mà module điều khiển giao diện và kiểm trước theo bảng đó (DC-21, D81); ba bộ chuyển đổi đầu tiên là `MINVOICE`, `FAST`, `VIETTEL`. |
| Phạm vi dữ liệu | Theo khách sạn (`per_hotel`). Mười một bảng do MOD-09 làm chủ: sáu bảng theo từ điển dữ liệu Phần B.7 (`EInvoice`, `EInvoiceItem`, `EInvoiceReservation` kiêm khoá bill, `EInvoiceTaxSummary`, `EInvoiceProviderLog`, `EInvoiceProviderConfig`) cộng năm bảng mới `EInvoiceItemSource` (giao dịch nguồn của dòng gộp), `EInvoiceTaxRateMap` (ánh xạ mức thuế sang `TaxRateType`) và `EInvoiceSetting` (thiết lập của module: CF-14, CF-23, số lần thử phát hành, CF-09), `EInvoiceProviderConfigValue` (giá trị các khoá riêng của nhà cung cấp, lưu nguyên văn) và `EInvoiceProviderRef` (mã định danh nhà cung cấp trả về ngoài mã chính). Mọi bảng có `HotelId` bất biến. Giao dịch, bill, đơn, khách, đối tác, phòng không do MOD-09 làm chủ: MOD-09 chỉ đọc qua VW-05, VW-22, VW-03, VW-04, VW-21, VW-09, VW-18, VW-07, VW-10, VW-01. |
| Tác nhân | Kế toán (lập, xem trước nháp, ký, ký và phát hành, phát hành, điều chỉnh, thay thế, tra cứu, xem hoá đơn đã phát hành, ánh xạ mức thuế). Quản lý (huỷ hoá đơn đã phát hành, tra cứu, xem hoá đơn đã phát hành). Quản trị viên (cấu hình nhà cung cấp, kiểm tra kết nối và thiết lập, ánh xạ mức thuế). Hệ thống (trả lời kiểm tra của cổng GATE-05, GATE-06, GATE-07, GATE-09, GATE-11, GATE-12; nhận EV-11, EV-24 và EV-30; phát EV-12). Vai trò nào dùng mã hành động nào do core cấu hình sau, giai đoạn này luồng phẳng (D12). |
| Phụ thuộc | `depends_on`: MOD-01 (tên đơn vị tính qua VW-10), MOD-02 (số hoặc mã phòng và mã dịch vụ qua VW-07), MOD-03 (đối tác và khách qua VW-09 với danh sách cột nêu ở mỗi lời gọi và không xin số giấy tờ, BR-M09-154, số giấy tờ qua VW-18, cả hai kèm `HotelId` của hoá đơn; hồ sơ khách và đối tác tách theo khách sạn nên người mua phải cùng khách sạn với hoá đơn, INV-37, D75), MOD-06 (đơn qua VW-04, phòng-đơn và ngày hoàn tất đơn qua VW-03, khách của phòng-đơn qua VW-21), MOD-08 (giao dịch qua VW-05, bill của đơn và thông tin khách nhập tay của bill qua VW-22), MOD-11 (ngày hệ thống qua VW-01). Làm chủ GATE-10 (MOD-06, MOD-08 và MOD-03 đăng ký kiểm). Đăng ký kiểm tra vào GATE-05 (kiểm NA-30) và GATE-06 (MOD-11 làm chủ cả hai), GATE-07 và GATE-09 (MOD-08 làm chủ), GATE-11 (MOD-03 làm chủ), GATE-12 (MOD-06 làm chủ). Nhận EV-11, EV-24 và EV-30; phát EV-12. |
| Được dùng bởi | MOD-15 đọc VW-12 (bill nằm trong hoá đơn còn hiệu lực, tổng theo `TaxRateType`, `LegalInvoiceDate`) cho đối chiếu doanh thu và hoá đơn; báo cáo khác về hoá đơn thêm sau qua EP-06. MOD-14 nhận EV-12 (mã hoá đơn, số hoá đơn, tên và email người mua, mã tra cứu `LookupCode`, mã khách của người mua nếu có) để gửi hoá đơn tới email người mua. MOD-11, MOD-08, MOD-06 và MOD-03 chạy kiểm tra của MOD-09 trong GATE-05, GATE-06, GATE-07, GATE-09, GATE-12 và GATE-11. |
| Không làm | Không tự sinh số hoá đơn (số do nhà cung cấp cấp). Không gửi email hoá đơn (MOD-14 làm khi nhận EV-12). Không dựng, không in, không lưu bản thể hiện hoá đơn của riêng phần mềm: file hoá đơn do nhà cung cấp dựng, phần mềm chỉ hiển thị file đó khi xem trước nháp và khi xem hoá đơn đã phát hành (BR-M09-131, BR-M09-132). Không tính lại thuế phí của giao dịch (số tiền chép từ sổ giao dịch, DC-04 do MOD-08 thực hiện). Không ghi, sửa hay huỷ giao dịch, bill, đơn, khách, đối tác. Không lập hoá đơn cho giao dịch thanh toán, đặt cọc, hoàn tiền. Không lập hoá đơn cho đơn chưa hoàn tất, không lập sớm và không chọn từng giao dịch lẻ (D35; CF-06 đã bỏ). Không có dòng nhập tay ở hoá đơn điều chỉnh (KT-4). Không có hoá đơn riêng cho khoản đền bù. Không có loại người mua "không lấy hoá đơn" và không có hoá đơn tổng cuối ngày (OQ-M09-023). Không quy định định dạng hay API riêng của nhà cung cấp: do bộ chuyển đổi quyết định, bảng khả năng của ba nhà cung cấp đầu tiên ở mục 6 (OQ-M09-001). Không có nút in hay tải xuống file hoá đơn của phần mềm (OQ-M09-035 đã đóng theo D86). Không xuất danh sách hoá đơn ra file. Không phân quyền (core làm). |
| Thứ tự triển khai (D87) | Người dùng chốt hoá đơn điện tử chưa ưu tiên. Đợt 1: dựng đủ khung dữ liệu của 11 bảng (mục 5) cùng thao tác thêm, sửa, xoá hoá đơn nháp (M09-F01), cấu hình nhà cung cấp và ánh xạ mức thuế (M09-F04, M09-F05), danh sách và chi tiết hoá đơn (M09-F06, trừ xem file). Đợt sau, nâng cấp mềm không đổi cấu trúc dữ liệu: ký và phát hành (M09-F02, gồm Ký và phát hành một lệnh), điều chỉnh, thay thế, huỷ (M09-F03), xem trước nháp và xem file hoá đơn của nhà cung cấp (`M09-F01-PREVIEW_DRAFT`, `M09-F06-VIEW_FILE`). Phần đặc tả đợt sau giữ nguyên làm đích nâng cấp. Ghi nhận cho đợt sau: nhà cung cấp hai bước như `MINVOICE` cần xem nháp trước khi ký để kiểm dữ liệu (người dùng, 2026-11-19), chưa đặc tả (OQ-M09-061). |
| Phạm vi đợt 1: bộ chuyển đổi và cấu hình (R6-09-01) | Bảng khả năng 20 mục và danh sách khoá riêng của ba bộ chuyển đổi `MINVOICE`, `FAST`, `VIETTEL` (mục 6) là dữ liệu khai báo thuộc đợt 1: ô `ProviderCode` của M09-F04 có đủ ba giá trị, ô khoá riêng hiện theo bộ đã chọn, cấu hình lưu được và nút Kiểm tra của M09-F01 chạy được các kiểm theo bảng khả năng mà không gọi mạng (BR-M09-144). Phần gọi nhà cung cấp qua mạng (Phát hành, Tra cứu, Huỷ, Điều chỉnh, Thay thế, Xem trước nháp, Xem hoá đơn đã phát hành, Kiểm tra kết nối) thuộc đợt sau: đợt 1 chưa có nút `M09-F01-PREVIEW_DRAFT`, `M09-F04-TEST_CONNECTION`, `M09-F06-VIEW_FILE` và chưa có M09-F02, M09-F03. |
| Phạm vi đợt 1: cổng và kiểm (R6-09-01) | MOD-09 làm chủ GATE-10 và đăng ký GATE-11, chạy đầy đủ cho nháp. GATE-05 (kiểm NA-30, kiểm bắt buộc của Đóng ngày nên PHẢI trả một dòng kết quả), GATE-06, GATE-07, GATE-09 và GATE-12 đăng ký ngay từ đợt 1 và trả không vướng cho tới khi có hoá đơn Signed hoặc bill khoá (`IsLocked` true): ở đợt 1 NA-30 luôn trả một dòng Đạt, phần (a) và (b) chưa có dữ liệu, phần (c) `HOA_DON_NHAP_TON` chưa chạy vì chưa có lối ký (BR-M09-145; hợp đồng 0.4.41 NA-30 đã ghi phần (c) chỉ chạy khi module có chức năng ký, OQ-M09-066 đã đóng). |
| Phạm vi đợt 1: sự kiện (R6-09-01) | Nhận EV-11 (đặt cờ Cần kiểm lại), EV-24 (che nháp) và EV-30 (đổi mã khách của nháp) từ đợt 1; EV-12 (hoá đơn được phát hành, do M09-F02 phát) thuộc đợt sau. |
| Phạm vi đợt 1: điều kiện nghiệm thu (R6-09-01) | Mọi AC của `07_nghiem-thu_F01.md`, `07_nghiem-thu_F04.md`, `07_nghiem-thu_F05.md` và `07_nghiem-thu_F06.md` thuộc đợt 1, trừ các mã thuộc đợt sau: ở F01 là AC-M09-192, AC-M09-193, AC-M09-194, AC-M09-195, AC-M09-196, AC-M09-197, AC-M09-198 (xem trước nháp); ở F04 là AC-M09-163 (kiểm tra kết nối); ở F05 là AC-M09-190 (phát hành qua ba bộ chuyển đổi); ở F06 là AC-M09-207, AC-M09-208, AC-M09-209, AC-M09-210, AC-M09-211, AC-M09-212, AC-M09-213, AC-M09-214, AC-M09-215, AC-M09-216, AC-M09-217 (xem hoá đơn đã phát hành). Mọi AC của `07_nghiem-thu_F02.md` và `07_nghiem-thu_F03.md` thuộc đợt sau, trừ AC-M09-027 và AC-M09-129 (đợt 1, qua nút Kiểm tra). Ở `07_nghiem-thu.md`: AC-M09-032, AC-M09-108, AC-M09-109, AC-M09-249 thuộc đợt 1, AC-M09-062 và AC-M09-110 thuộc đợt sau. AC đợt 1 mà Cho trước hoặc Khi có bước ký, phát hành, xem trước hoặc hoá đơn Signed trở đi thì ở đợt 1 chỉ kiểm phần nháp, cấu hình hoặc danh sách và bỏ vế ký, vì hoá đơn Signed chỉ có từ đợt sau; từng AC cần cắt, vế phải cắt và cách kiểm ở đợt 1 liệt kê trong bảng ngay dưới bảng này (R9-09-03). Mã AC mới của đợt R10 gồm AC-M09-242, AC-M09-243, AC-M09-244, AC-M09-248, AC-M09-251 (F01), AC-M09-245, AC-M09-246, AC-M09-247 (F04), AC-M09-250 (F06) và AC-M09-249 (chung), tất cả thuộc đợt 1. |
| Bản gần nhất | Bản 0.23 (R13b, hợp đồng 0.4.47): AC-M09-043 đặt CF-30 là 24 giờ ở phần Cho (mặc định 0 chặn Mở lại ngày); không đổi BR hay OQ. Bản 0.22 (R13, hợp đồng 0.4.46, D92, D93): người mua mặc định là đối tác của đơn khi nhóm nguồn khách là OTA (`PartnerGroup.IsOta`), đứng trước điền sẵn từ thông tin khách của bill (BR-M09-156, BR-M09-154 thêm lời gọi đọc nhóm, AC-M09-255); thuế suất dịch vụ chỉ 0, 5, 8, 10 nên bill không còn mức lạ và báo cáo đối chiếu của MOD-15 gộp ba loại 0% (BR-M09-080, AC-M09-256, OQ-M09-003 vẫn mở chờ kế toán thuế). Bản 0.21 (R11, hợp đồng 0.4.45, báo cáo kiểm lại K4-06): `RequestId` sinh một lần cho mỗi ý định thao tác (BR-M09-009); mức thuế 0 chỉ ánh xạ được một trong ba loại giữ nguyên thiết kế, OQ-M09-003 giữ mở chờ kế toán thuế vì có thể sai pháp lý. Bản 0.20 (R10b, hợp đồng 0.4.44): danh sách cột VW-09 và không xin số giấy tờ ở VW-09 (BR-M09-154, AC-M09-253); phong bì EV-11, EV-24, EV-30 thiếu trường (BR-M09-155, AC-M09-254); `ApiUsername` của `FAST` bắt buộc theo ND-5 (BR-M09-151, OQ-M09-069). |

Bảng AC đợt 1 cần cắt vế ký (R9-09-03). Quy ước: "dựng sẵn" là ghi thẳng vào cơ sở dữ liệu kiểm thử một hoá đơn ở trạng thái cần có (kèm dòng `EInvoiceReservation` có `IsLocked` true khi hoá đơn Signed, Issued hoặc Adjusted, và dòng `EInvoiceProviderLog` khi cần), không qua lệnh Ký, Phát hành hay cuộc gọi nhà cung cấp; "cắt" là bỏ vế đó khỏi phép thử của đợt 1, vế đó kiểm lại ở đợt sau cùng M09-F02, M09-F03 và nút xem file. Mọi AC của `07_nghiem-thu_F02.md` và `07_nghiem-thu_F03.md` thuộc đợt sau nên không liệt kê, trừ AC-M09-129 ở bảng này (AC-M09-027 không cần cắt vì chỉ dùng nút Kiểm tra). AC-M09-226 và AC-M09-143 đã đúng với đợt 1 (NA-30 trả một dòng Đạt).

| Tệp nghiệm thu | Mã AC | Vế phải cắt ở đợt 1 | Cách kiểm ở đợt 1 |
|---|---|---|---|
| `07_nghiem-thu.md` | AC-M09-108 | "ký hoặc huỷ" trong bước Khi (đợt 1 chưa có lệnh Ký và Huỷ hoá đơn) | Gọi thẳng API xem, sửa, xoá nháp, cấu hình và ánh xạ của H2: bị từ chối vì `HotelId` khác |
| `07_nghiem-thu.md` | AC-M09-109 | "hoặc ký" trong bước Khi | Tạo nháp hoặc bấm Kiểm tra: GATE-10 trả vướng Chặn "Không kiểm tra được điều kiện của MOD-06, vui lòng thử lại" và không ghi gì |
| `07_nghiem-thu_F01.md` | AC-M09-005 | Cho trước "hoá đơn Signed" | Dựng sẵn hoá đơn Signed; kiểm bill hiện xám `DA_TRONG_HOA_DON` |
| `07_nghiem-thu_F01.md` | AC-M09-024 | Cho trước "nháp vừa được người khác ký" | Dựng sẵn bằng đổi `Status` của nháp sang Signed ngoài giao diện; kiểm Lưu nhận `ERR-STATE` |
| `07_nghiem-thu_F01.md` | AC-M09-025 | Cho trước và vế xoá "hoá đơn Signed" | Dựng sẵn hoá đơn Signed; kiểm xoá hai nháp được, xoá hoá đơn Signed nhận `ERR-STATE` |
| `07_nghiem-thu_F01.md` | AC-M09-029 | Cho trước "hoá đơn Issued I1" | Dựng sẵn hoá đơn Issued; kiểm GATE-11 không vướng vì hoá đơn đó |
| `07_nghiem-thu_F01.md` | AC-M09-030 | Cho trước "hoá đơn Issued I1" | Dựng sẵn hoá đơn Issued; kiểm EV-24 che nháp N1 và giữ hoá đơn Issued nguyên |
| `07_nghiem-thu_F01.md` | AC-M09-043 | Vế "Kế toán bấm Ký N" và "ký chạy lại GATE-10" | Bấm Kiểm tra N: GATE-10 chạy lại, MOD-06 báo phòng-đơn chưa ở trạng thái cuối, N giữ Draft |
| `07_nghiem-thu_F01.md` | AC-M09-044 | Vế "Bấm Ký" và "thì ký được" | Bấm Kiểm tra: vướng Chặn nêu "Người mua của hoá đơn nháp đã ẩn danh hoá, hãy nhập lại người mua"; nhập lại người mua thì hết vướng |
| `07_nghiem-thu_F01.md` | AC-M09-087 | Vế "nháp đã có vẫn ký được" | Kiểm giá trị hợp lệ và không hợp lệ của thiết lập; trần mới áp từ lần lập hoặc sửa nháp sau |
| `07_nghiem-thu_F01.md` | AC-M09-112 | Cả AC: danh sách bill điều chỉnh thuộc M09-F03-EDIT_ADJUSTMENT (đợt sau) | Dựng sẵn hoá đơn Issued; kiểm bill nằm trong hoá đơn còn hiệu lực hiện xám `DA_TRONG_HOA_DON` và bill không có Revenue hiện xám `BILL_KHONG_CO_DOANH_THU` ở danh sách bill của M09-F01 |
| `07_nghiem-thu_F01.md` | AC-M09-113 | Cho trước "hoá đơn Issued I1" | Dựng sẵn hoá đơn Issued; kiểm thẻ Bill chưa lập hoá đơn |
| `07_nghiem-thu_F01.md` | AC-M09-117 | Vế "không chặn ký" | Kiểm cảnh báo hiện khi nhập, lưu nháp và Kiểm tra, không chặn lưu |
| `07_nghiem-thu_F01.md` | AC-M09-125 | Cho trước "hoá đơn Issued I1" | Dựng sẵn hoá đơn Issued; kiểm EV-30 đổi `BuyerSourceId` của nháp và giữ hoá đơn Issued |
| `07_nghiem-thu_F01.md` | AC-M09-126 | Cho trước "hoá đơn Issued I1" | Dựng sẵn hoá đơn Issued; kiểm GATE-11 không vướng vì hoá đơn đó |
| `07_nghiem-thu_F01.md` | AC-M09-127 | Cho trước hoá đơn Issued của khách K và K2 | Dựng sẵn hai hoá đơn Issued kèm `LegalInvoiceDate`; kiểm vướng `CON_THOI_HAN_LUU` |
| `07_nghiem-thu_F01.md` | AC-M09-140 | Cho trước "hoá đơn Signed H1" và vế "rồi ký N", "N ký được", "mỗi bill có đúng một dòng `IsLocked` true" | Dựng sẵn hoá đơn H1; lập nháp N rồi bấm Kiểm tra: không bill nào của N bị coi là `DA_TRONG_HOA_DON` |
| `07_nghiem-thu_F01.md` | AC-M09-156 | Vế ký, Phát hành, ba bộ chuyển đổi `FAST`, `VIETTEL`, `MINVOICE` và nội dung gửi đi | Chỉ kiểm dữ liệu sau lập nháp: hai dòng `IsDiscountLine` true, `AmountBeforeTax` -105,000 và -90,909, `TaxAmount` -10,500 và -9,091, dòng "Ăn sáng" `IsDiscountLine` false, `TotalAmount` 939,500 |
| `07_nghiem-thu_F01.md` | AC-M09-188 | Vế "ký sau khi có cấu hình" và "sau khi ký `ItemCode` không sửa được" | Kiểm chụp mã hàng, gộp dòng, sửa mã, độ dài 51 ký tự và dịch vụ không đọc được |
| `07_nghiem-thu_F01.md` | AC-M09-224 | Cho trước hoá đơn gốc G Issued và vế tạo hoá đơn thay thế R, hoá đơn điều chỉnh A (thuộc M09-F03, đợt sau) | Chỉ kiểm vế lập nháp mới từ bill của hai đơn "Cty DEF": người mua điền sẵn bị chặn tới khi điền địa chỉ |
| `07_nghiem-thu_F02.md` | AC-M09-129 | Vế "mở hộp thoại ký" và "vẫn ký được" | Bấm Kiểm tra: H1 và H3 hiện cảnh báo lập chậm, H2 không cảnh báo |
| `07_nghiem-thu_F04.md` | AC-M09-080 | Cho trước "hoá đơn H1 đã ký bằng A" và vế "huỷ H1 vẫn dùng cấu hình A" | Dựng sẵn H1 có `ProviderConfigId` bằng A; kiểm A có `EffectiveTo` 2026-12-01 và B hiệu lực |
| `07_nghiem-thu_F04.md` | AC-M09-082 | Cho trước dòng A "đã được hoá đơn dùng" | Dựng sẵn một `EInvoice` có `ProviderConfigId` bằng A; kiểm các ô khoá và hoá đơn không đổi |
| `07_nghiem-thu_F04.md` | AC-M09-085 | Vế "bấm Ký một nháp" và "Ký bị chặn" | Bấm Kiểm tra: cảnh báo "Chưa có bộ chuyển đổi cho nhà cung cấp ABCX, chưa ký và phát hành được"; sửa `ApiUsername` lưu được; lệnh thêm cấu hình bị từ chối |
| `07_nghiem-thu_F04.md` | AC-M09-086 | Vế "thử lại phát hành nhiều lần" | Chỉ kiểm giá trị mặc định ở màn thiết lập: 100 dòng, 20 đơn, `MaxIssueAttempts` 5, thời hạn lưu 10 năm, cảnh báo lập chậm 3 ngày, cờ gửi số giấy tờ tắt, không có đường lập sớm |
| `07_nghiem-thu_F04.md` | AC-M09-088 | Vế "màn Ký và phát hành" | Chỉ màn Lập hoá đơn nháp hiện thanh cảnh báo kèm nút sang cấu hình |
| `07_nghiem-thu_F04.md` | AC-M09-161 | Vế "ký một nháp", "phát hành lần đầu", "phát hành một hoá đơn khác", hộp thoại ký, `ProviderEnvironment` và cột Môi trường | Chỉ kiểm thanh cảnh báo đỏ ở màn Lập hoá đơn nháp và màn Cấu hình khi nhãn Thử, và thanh biến mất khi đổi nhãn sang Thật |
| `07_nghiem-thu_F04.md` | AC-M09-162 | Cho trước hoá đơn Issued mang `ProviderEnvironment` 0 | Dựng sẵn hoá đơn Issued; kiểm Lưu khoá khi chưa chọn Môi trường, nhãn trống coi là Thử, VW-12 không loại hoá đơn Thử |
| `07_nghiem-thu_F04.md` | AC-M09-164 | Vế "phát hành Nháp số 21" và "ký Nháp số 30" | Dựng sẵn hai hoá đơn Signed số 21 và 22; kiểm hộp xác nhận có cảnh báo và vẫn lưu được cấu hình `VIETTEL`, thêm cấu hình cùng `ProviderCode` thì không có cảnh báo |
| `07_nghiem-thu_F04.md` | AC-M09-236 | Vế "không chặn ký" | Kiểm ô cảnh báo lập chậm, dòng thiết lập tạo ra có 3 và cảnh báo hiện khi Kiểm tra, không chặn lưu |
| `07_nghiem-thu_F05.md` | AC-M09-093 | Cho trước hoá đơn I1 đã ký và vế "ký N" | Dựng sẵn I1; kiểm lưu nháp N bị chặn `MUC_THUE_CHUA_ANH_XA` và I1 giữ `TaxRateType` |
| `07_nghiem-thu_F05.md` | AC-M09-094 | Vế "rồi ký N" và "khi ký" | Đổi ánh xạ rồi lưu nháp N: N lấy loại mới khi lưu (BR-M09-083); hoá đơn đã ký trước đó dựng sẵn giữ `Percent0` |
| `07_nghiem-thu_F06.md` | AC-M09-070 | Cho trước hoá đơn điều chỉnh Issued và gốc Adjusted | Dựng sẵn hai hoá đơn; kiểm GATE-07 chặn huỷ và chuyển, GATE-09 chặn ghi |
| `07_nghiem-thu_F06.md` | AC-M09-097 | Cho trước hoá đơn mọi trạng thái, kể cả Cancelled | Dựng sẵn 30 hoá đơn; kiểm lọc, phân trang và cột Người huỷ |
| `07_nghiem-thu_F06.md` | AC-M09-098 | Vế "nút Xem hoá đơn chỉ hiện theo BR-M09-139" | Kiểm chi tiết hoá đơn dựng sẵn, số giấy tờ nguyên văn, không có nút in hay tải |
| `07_nghiem-thu_F06.md` | AC-M09-099 | Cho trước 40 dòng `EInvoiceProviderLog` | Dựng sẵn 40 dòng log (đợt 1 chưa có cuộc gọi nhà cung cấp); kiểm lọc và phân trang |
| `07_nghiem-thu_F06.md` | AC-M09-100 | Cho trước dòng log có payload | Dựng sẵn dòng log có payload; kiểm cắt 20000 ký tự và nhật ký xem |
| `07_nghiem-thu_F06.md` | AC-M09-101 | Cho trước hoá đơn Issued I1 | Dựng sẵn hoá đơn Issued; kiểm thẻ Bill đã lập hoá đơn |
| `07_nghiem-thu_F06.md` | AC-M09-102 | Cho trước hoá đơn Issued | Dựng sẵn hoá đơn Issued; kiểm GATE-07 chặn huỷ giao dịch T |
| `07_nghiem-thu_F06.md` | AC-M09-104 | Cho trước hoá đơn Cancelled và Replaced | Dựng sẵn hai hoá đơn; kiểm GATE-07 không vướng |
| `07_nghiem-thu_F06.md` | AC-M09-105 | Cho trước hoá đơn có người mua, payload và bill nằm trong hoá đơn còn hiệu lực | Dựng sẵn hoá đơn; kiểm VW-12 không có cột `Buyer*`, `AmountInWords`, payload |
| `07_nghiem-thu_F06.md` | AC-M09-107 | Vế "nhật ký xem file và dòng `EInvoiceProviderLog` của lần xem file" | Kiểm không có nút xuất, in, sửa, xoá; chỉ có nhật ký xem payload |
| `07_nghiem-thu_F06.md` | AC-M09-131 | Cho trước hoá đơn Signed và Cancelled | Dựng sẵn hai hoá đơn; kiểm GATE-09 chặn ghi vào bill B, không vướng với bill C và D |
| `07_nghiem-thu_F06.md` | AC-M09-132 | Cho trước hoá đơn Issued | Dựng sẵn hoá đơn Issued; kiểm GATE-12 chặn ở ba `Operation` |
| `07_nghiem-thu_F06.md` | AC-M09-141 | Cả AC: kiểm NA-30 phần (a) lệch nguồn | Đợt sau cùng M09-F02: đợt 1 NA-30 chỉ trả một dòng Đạt (BR-M09-145) |
| `07_nghiem-thu_F06.md` | AC-M09-142 | Cả AC: NA-30 phần (a) với hoá đơn gộp, Signed, Adjusted | Đợt sau cùng M09-F02 (BR-M09-145) |
| `07_nghiem-thu_F06.md` | AC-M09-143 | Cho trước "hai hoá đơn ký trong ngày D" của H2 | Dựng sẵn hai hoá đơn; kiểm một dòng Đạt, tổng vướng 0 (BR-M09-145) |
| `07_nghiem-thu_F06.md` | AC-M09-144 | Cả AC: NA-30 phần (b) hoá đơn Signed quá 24 giờ | Đợt sau cùng M09-F02 (BR-M09-145) |
| `07_nghiem-thu_F06.md` | AC-M09-145 | Cả AC: NA-30 phần (c) nháp tồn | Đợt sau cùng M09-F02: đợt 1 phần (c) không chạy (BR-M09-145) |
| `07_nghiem-thu_F06.md` | AC-M09-146 | Cả AC: ba loại vướng NA-30 trong hộp xác nhận Đóng ngày | Đợt sau cùng M09-F02; đợt 1 Đóng ngày không có vướng của MOD-09 (AC-M09-226) |
| `07_nghiem-thu_F06.md` | AC-M09-147 | Cả AC: 250 vướng `HOA_DON_NHAP_TON` | Đợt sau cùng M09-F02 (BR-M09-145) |
| `07_nghiem-thu_F06.md` | AC-M09-148 | Vế "khách sạn có vướng ở cả ba phần" | Kiểm xem trước và chạy trong TX-08 không ghi `EInvoiceProviderLog` và không gọi nhà cung cấp; NA-30 trả lời chậm 20 giây bị chủ cổng ghi `QUA_THOI_GIAN` |
| `07_nghiem-thu_F06.md` | AC-M09-149 | Cả AC: Rà soát dữ liệu, NA-30 phần (a) | Đợt sau cùng M09-F02 (BR-M09-145) |
| `07_nghiem-thu_F06.md` | AC-M09-150 | Cả AC: người thực hiện của vướng NA-30 | Đợt sau cùng M09-F02 (BR-M09-145) |
| `07_nghiem-thu_F06.md` | AC-M09-191 | Cho trước hoá đơn Issued kèm `EInvoiceProviderRef` và vế "nút Xem hoá đơn hiện file" | Dựng sẵn hai hoá đơn; kiểm cột Môi trường, bộ lọc Thử, chi tiết bốn cặp khoá chỉ đọc |
| `07_nghiem-thu_F06.md` | AC-M09-235 | Cho trước 30 hoá đơn Issued, Cancelled, Signed, Adjusted | Dựng sẵn 30 hoá đơn; kiểm VW-12 lọc theo khoảng `LegalInvoiceDate`, `Status` và danh sách tối đa 100 mã đơn |
| `07_nghiem-thu_F06.md` | AC-M09-240 | Cả AC: Rà soát dữ liệu, khoảng nửa mở của NA-30 phần (a) | Đợt sau cùng M09-F02 (BR-M09-145) |

## 2. Danh sách chức năng

| Mã chức năng | Tên | Tác nhân | Bảng dữ liệu | Mã hành động |
|---|---|---|---|---|
| M09-F01 | Lập hoá đơn nháp | Kế toán; Hệ thống | `EInvoice`; `EInvoiceItem`; `EInvoiceItemSource`; `EInvoiceReservation`; `EInvoiceTaxSummary` | M09-F01-VIEW; M09-F01-VIEW_UNINVOICED; M09-F01-ADD; M09-F01-EDIT; M09-F01-DELETE; M09-F01-VALIDATE; M09-F01-LOAD_ID_CARD; M09-F01-PREVIEW_DRAFT |
| M09-F02 | Ký và phát hành | Kế toán; Hệ thống | `EInvoice`; `EInvoiceReservation`; `EInvoiceProviderLog`; `EInvoiceProviderRef` | M09-F02-VIEW; M09-F02-SIGN; M09-F02-SIGN_ISSUE; M09-F02-ISSUE; M09-F02-RETRY; M09-F02-RECONCILE; M09-F02-CANCEL_SIGNED |
| M09-F03 | Điều chỉnh, thay thế và huỷ hoá đơn đã phát hành | Kế toán; Quản lý | `EInvoice`; `EInvoiceItem`; `EInvoiceItemSource`; `EInvoiceReservation`; `EInvoiceProviderLog` | M09-F03-VIEW; M09-F03-ADJUST; M09-F03-EDIT_ADJUSTMENT; M09-F03-REPLACE; M09-F03-CANCEL |
| M09-F04 | Cấu hình nhà cung cấp và thiết lập | Quản trị viên | `EInvoiceProviderConfig`; `EInvoiceProviderConfigValue`; `EInvoiceSetting` | M09-F04-VIEW; M09-F04-ADD; M09-F04-EDIT; M09-F04-EDIT_SETTING; M09-F04-TEST_CONNECTION |
| M09-F05 | Ánh xạ mức thuế | Kế toán; Quản trị viên | `EInvoiceTaxRateMap` | M09-F05-VIEW; M09-F05-ADD; M09-F05-EDIT; M09-F05-DELETE; M09-F05-SEED_DEFAULT |
| M09-F06 | Tra cứu hoá đơn và nhật ký nhà cung cấp | Kế toán; Quản lý; Hệ thống | `EInvoice`; `EInvoiceItem`; `EInvoiceItemSource`; `EInvoiceTaxSummary`; `EInvoiceProviderLog`; `EInvoiceProviderRef`; `EInvoiceReservation` | M09-F06-VIEW; M09-F06-VIEW_LOG; M09-F06-VIEW_PAYLOAD; M09-F06-VIEW_LOCKS; M09-F06-VIEW_FILE |

<!-- file-map:start -->
## Bản đồ file của module (thư mục)

Module này là một thư mục gồm nhiều file nhỏ (D47). Đọc `00_index.md` trước, rồi chỉ đọc file của chức năng cần làm cùng `01_quy-tac-chung.md` và `05_du-lieu.md`. Mã BR, AC, OQ, LF và mã hành động giữ nguyên, không phụ thuộc file. Ghép thành một file để đọc trọn hoặc xuất Word: `node SRS/_session/tools/build-module.js <thư mục module>`.

| File | Nội dung | Đọc khi |
|---|---|---|
| `00_index.md` | Khối YAML, tóm tắt, danh sách chức năng, bản đồ file này | Luôn đọc đầu tiên |
| `01_quy-tac-chung.md` | Mục 3: quy tắc nghiệp vụ chung của module | Làm bất kỳ chức năng nào |
| `04_F01_lap-hoa-don-nhap.md` | M09-F01 Lập hoá đơn nháp: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F02_ky-va-phat-hanh.md` | M09-F02 Ký và phát hành: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F03_dieu-chinh-thay-the-va-huy-hoa-don-da.md` | M09-F03 Điều chỉnh, thay thế và huỷ hoá đơn đã phát hành: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F04_cau-hinh-nha-cung-cap-va-thiet-lap.md` | M09-F04 Cấu hình nhà cung cấp và thiết lập: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F05_anh-xa-muc-thue.md` | M09-F05 Ánh xạ mức thuế: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `04_F06_tra-cuu-hoa-don-va-nhat-ky-nha-cung-cap.md` | M09-F06 Tra cứu hoá đơn và nhật ký nhà cung cấp: màn hình, nút, trường, luồng và quy tắc của chức năng | Khi làm chức năng này |
| `05_du-lieu.md` | Mục 5: bảng và cột dữ liệu | Khi cần cấu trúc dữ liệu |
| `06_tich-hop.md` | Mục 6: tích hợp, đối chiếu hợp đồng luồng, phụ thuộc module khác, bảng khả năng của ba bộ chuyển đổi nhà cung cấp hoá đơn (DC-21) | Khi làm việc xuyên module |
| `07_nghiem-thu.md` | Mục 7: điều kiện nghiệm thu chung (không gắn riêng một chức năng) | Khi viết kiểm thử |
| `07_nghiem-thu_F01.md` | Điều kiện nghiệm thu của M09-F01 (92 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F02.md` | Điều kiện nghiệm thu của M09-F02 (63 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F03.md` | Điều kiện nghiệm thu của M09-F03 (22 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F04.md` | Điều kiện nghiệm thu của M09-F04 (25 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F05.md` | Điều kiện nghiệm thu của M09-F05 (10 dòng AC) | Khi viết kiểm thử chức năng này |
| `07_nghiem-thu_F06.md` | Điều kiện nghiệm thu của M09-F06 (38 dòng AC) | Khi viết kiểm thử chức năng này |
| `08_diem-mo.md` | Mục 8: điểm mở (OQ) | Khi duyệt hoặc chốt điểm mở |
| `09_truy-vet.md` | Mục 9: truy vết nguồn và hợp đồng | Khi đối chiếu nguồn |
| `10_kiem-tra.md` | Mục 10: danh sách kiểm tra và ô duyệt | Khi duyệt module |
<!-- file-map:end -->
