---
part_of: MOD-11
file: 01_quy-tac-chung.md
kind: rules
read_first: 00_index.md
---
## 3. Quy tắc nghiệp vụ chung

Các quy tắc dưới đây áp dụng cho cả sáu chức năng. Nội dung đầy đủ chỉ nằm ở bảng này; mỗi khối chức năng liệt kê mã quy tắc áp dụng.

| Mã | Từ khoá | Quy tắc | Nguồn |
|---|---|---|---|
| BR-M11-001 | PHẢI | Mọi chức năng của MOD-11 chỉ xử lý một khách sạn đã chọn. Mọi lệnh và truy vấn mang `HotelId`; máy chủ đối chiếu `HotelId` của bản ghi với `HotelId` của lệnh và từ chối khi sai, kể cả khi gọi thẳng API không qua giao diện. | D13; DC-02; INV-05; `M15_QA_KeHoachKiemThu.md` test 4 |
| BR-M11-002 | PHẢI | Mỗi khách sạn có đúng một dòng `TimeSystem`; `HotelId` là ràng buộc duy nhất của bảng. | INV-24; `01_DongNgay.md` mục 2 |
| BR-M11-003 | PHẢI | Ngày hệ thống của khách sạn là `TimeSystem.Date`, kiểu ngày thuần: phần giờ luôn 00:00:00. Mọi so sánh theo ngày của nghiệp vụ dùng giá trị này, không dùng ngày đồng hồ; ngày hệ thống có thể trễ hơn ngày đồng hồ khi chưa đóng ngày. | DC-01; INV-04; `01_DongNgay.md` mục 1; DB Bảng thuật ngữ |
| BR-M11-004 | KHÔNG ĐƯỢC | `TimeSystem.Date` KHÔNG ĐƯỢC đổi bằng đường nào khác ngoài ba lệnh của MOD-11: Đóng ngày (tăng đúng một ngày), Mở lại ngày (lùi đúng một ngày) và Sửa ngày hệ thống (đặt về ngày N có điều kiện chặn, M11-F05). KHÔNG có màn hình hay lệnh nào khác đổi ngày; KHÔNG xoá dòng `TimeSystem`. Ngày bắt đầu nhập sai, hoặc ngày vận hành thật dời lại sau khi tạo khách sạn, sửa bằng M11-F05 khi các ngày bị ảnh hưởng chưa có dữ liệu nghiệp vụ. | `01_DongNgay.md` mục 3 và mục 5; INV-24; SM-03; XF-31; TX-18; OQ-M11-003 (đã đóng bằng M11-F05); 0.4.0; M2-04; S4-11. M9 mục 7 dòng 4 ghi `TimeSystem` không bao giờ sửa, lệch với việc `Date` đổi ở Đóng ngày: hợp đồng chỉ định `Date` đổi qua TX-08 và TX-18, hợp đồng thắng |
| BR-M11-005 | KHÔNG ĐƯỢC | `NightAuditLog` chỉ ghi thêm: ứng dụng KHÔNG ĐƯỢC sửa hoặc xoá dòng nào, kể cả người có quyền cao nhất. Chỉ cho phép phân vùng hoặc lưu trữ theo năm tài chính khi truy vết giữ nguyên. | INV-01; GAP-32; M9 mục 7 dòng 4; DB Phần C Nguyên tắc 3 |
| BR-M11-006 | PHẢI | Giờ trong ngày (`CreatedDate` của `NightAuditLog`, ngày đồng hồ hiển thị) theo giờ Việt Nam UTC+7. Không có cột múi giờ. | D28; DC-01; INV-04 |
| BR-M11-007 | PHẢI | Khách sạn chưa có dòng `TimeSystem`: VW-01 không trả dòng nào cho khách sạn đó; chức năng hiện "Khách sạn chưa có ngày hệ thống"; Đóng ngày, Mở lại ngày và Sửa ngày hệ thống bị khoá. Khách sạn chưa có ngày hệ thống thì chưa Check-in được (việc chặn Check-in thuộc MOD-06). | GAP-01; XF-31 |
| BR-M11-008 | PHẢI | Mỗi thao tác ghi của MOD-11 (tạo dòng `TimeSystem`, Đóng ngày, Mở lại ngày, Sửa ngày hệ thống) sinh nhật ký thao tác do core ghi, kèm người thực hiện (DC-07) và `HotelId`. Đóng ngày, Mở lại ngày và Sửa ngày hệ thống kèm ngày hệ thống trước và sau; Mở lại ngày và Sửa ngày hệ thống kèm lý do. Nhật ký của core không xoá, không che (D32). | D14; D32; hợp đồng mục 12 và mục 14; XF-31 bước 3 (ghi `AuditLog`); 0.4.0 |
| BR-M11-009 | KHÔNG ĐƯỢC | MOD-11 KHÔNG ĐƯỢC xây cơ chế khoá kỳ kế toán tháng hay quý riêng. Đóng ngày hằng ngày là cơ chế khoá kỳ, vì Mở lại ngày chỉ áp dụng cho ngày vừa đóng gần nhất; mở lại ngày thuộc tháng hay quý đã qua không có đường nào. | QĐ #4; `M10_KeToanTaiChinh.md` mục 2 dòng 4; `00_TongQuan.md` mục 1 và 3 |

Các luồng chuẩn của module (mỗi luồng là một bảng). Luồng riêng của từng chức năng nằm ở khối Luồng của chức năng đó.

Luồng LF-M11-01: Chạy cổng chặn (dùng cho GATE-05 của Đóng ngày và của Rà soát dữ liệu ở chế độ `Scan`, GATE-06 của Mở lại ngày và GATE-06 của Sửa ngày hệ thống).

| Bước | Chủ thể | Hành động | Kết quả hoặc nhánh lỗi |
|---|---|---|---|
| 1 | MOD-11 | Nhận yêu cầu kiểm với `HotelId`, loại cổng và (với GATE-06) `FromDate`; chạy kiểm sẵn của MOD-11 | GATE-05: kiểm sẵn so ngày hệ thống sau khi đóng với ngày đồng hồ UTC+7 cộng một ngày (BR-M11-056), NA-32 thiếu kiểm bắt buộc (BR-M11-083) và NA-33 sự kiện chưa giao (BR-M11-084); GATE-06 của Mở lại ngày: kiểm dòng `NightAuditLog` mới nhất là Close (BR-M11-033) và còn trong thời hạn mở lại CF-30 kể từ thời điểm Close (BR-M11-075); GATE-06 của Sửa ngày hệ thống: không có kiểm sẵn của cổng, ngày N đã kiểm ở BR-M11-065, BR-M11-066, BR-M11-067 |
| 2 | MOD-11 | Chạy song song mọi kiểm tra đã đăng ký vào cổng, mỗi kiểm nhận ngữ cảnh gồm D, `LastCloseAt`, `DayStartAt`, `DayEndAt` (BR-M11-099); mỗi kiểm tra viết dạng tập, chỉ đọc dữ liệu của khách sạn đó và phải trả lời trong CF-12 giây, cả lần chạy tối đa CF-31 giây (BR-M11-058, BR-M11-081) | Mỗi kiểm tra trả một dòng kết quả kể cả khi đạt (BR-M11-077), tổng số vướng, tối đa 200 dòng chi tiết nhóm theo đơn hoặc tầng (mã vướng, thông điệp, mức, nhóm, số vướng, người thực hiện, thời điểm ghi, liên kết sửa) và đường dẫn xem đầy đủ có phân trang (BR-M11-057, BR-M11-088) |
| 3 | MOD-11 | Một kiểm tra không trả kết quả: lỗi, hoặc quá hạn CF-12 hoặc CF-31 | Coi là một vướng mức Chặn với thông điệp "Không kiểm tra được điều kiện của [module]"; mã `KIEM_TRA_LOI` khi lỗi, mã `QUA_THOI_GIAN` khi quá hạn; các kiểm tra còn lại vẫn chạy |
| 4 | MOD-11 | Gộp mọi vướng, ghi kèm module đăng ký | Có ít nhất một vướng mức Chặn: dừng, trả tổng số vướng cùng các dòng chi tiết gồm cả vướng mức Cảnh báo cần lý do, Cảnh báo và Cảnh báo cao (GATE-05: trong TX-08 dừng ở vướng Chặn đầu tiên rồi chạy lại xem trước, BR-M11-082) |
| 5 | MOD-11 | Chỉ có vướng mức Cảnh báo, hoặc không có vướng | Cho tiếp tục; vướng mức Cảnh báo được hiện để người dùng xác nhận (chỉ GATE-05 có đủ bốn mức: Cảnh báo cần lý do buộc nhập lý do theo mã kiểm, BR-M11-080; Cảnh báo cao báo quản lý, BR-M11-087) |

Danh mục kiểm Đóng ngày (NA) theo module (GATE-05, hợp đồng 0.4.10 mục 3.5). MOD-11 là chủ danh mục: giữ mã kiểm, chạy, gộp và hiển thị; điều kiện chi tiết của từng kiểm do module đăng ký viết thành quy tắc của module đó. D là ngày hệ thống trước khi đóng (ngày vừa đóng). Chữ (a), (b), (c), (d) là phần của một kiểm có mức hoặc mã vướng riêng. Cột Rà soát cho biết kiểm chạy ở M11-F06 theo từng ngày (Theo ngày), một lần theo trạng thái hiện tại (Hiện tại) hay không dùng (Không). Cột Bắt buộc cho biết cặp (mã kiểm, module) có trong danh sách kiểm bắt buộc của NA-32 (BR-M11-083). Quy tắc liên quan: BR-M11-076, BR-M11-077, BR-M11-079, BR-M11-083, BR-M11-084, BR-M11-100.

| Mã kiểm | Module đăng ký | Mức | Mã vướng | Điều kiện tóm tắt | Người thực hiện | Rà soát | Bắt buộc |
|---|---|---|---|---|---|---|---|
| NA-01 | MOD-11 (kiểm sẵn) | (a) Chặn; (b) Cảnh báo | (a) `NGAY_SAU_DONG_VUOT_DONG_HO`; (b) `DONG_TRUOC_NUA_DEM` | Ngày sau khi đóng so với ngày đồng hồ UTC+7 cộng một ngày (BR-M11-056) | Trống | Không | Không |
| NA-02 | MOD-06 | Chặn | `PHONG_DEN_HAN_TRA` | Còn phòng-đơn Checkin có ngày trả không sau D | Người cập nhật | Không | Có |
| NA-03 | MOD-06 | Chặn | `KHACH_CHUA_DEN` | Phòng-đơn Booked có ngày nhận không sau D (khách chưa đến, kể cả đơn tạm giữ); nâng từ Cảnh báo lên Chặn ở hợp đồng 0.4.46 (D92) | Người ghi | Không | Có |
| NA-04 | MOD-06 | Cảnh báo | `GIU_PHONG_QUA_HAN` | Phòng-đơn Booked của đơn tạm giữ (`IsHold` true) có `HoldUntil` đã quá hạn; `HoldUntil` chỉ để nhắc, không tự nhả (hợp đồng 0.4.46, D93) | Người ghi | Không | Có |
| NA-05 | MOD-07 | Cảnh báo | `KHAI_BAO_QUA_HAN` | Hồ sơ khai báo lưu trú quá hạn | Trống | Không | Có |
| NA-06 | MOD-08 | Chặn | `THIEU_TIEN_PHONG` | Phòng-đơn Checkin thuê ngày chưa có tiền phòng của D | Trống | Theo ngày | Có |
| NA-07 | MOD-08 | Chặn | `SO_DU_DON_KHAC_0` | Đơn đã vào trạng thái Cuối trong D không thoả DC-16 | Người ghi | Theo ngày | Có |
| NA-08 | MOD-10 | Chặn (từ decisions Shift #47; trước đó (a) Chặn, (b) Cảnh báo) | `CA_CON_MO` | Ca chưa đóng của người dùng khác: luôn Chặn, không còn CF-24 hay ngưỡng giờ | Chủ ca | Không | Có |
| NA-09 | MOD-11 (kiểm sẵn) | Chặn | `KIEM_TRA_LOI` | Một kiểm không trả được kết quả | Trống | Không | Không |
| NA-10 | MOD-11 (kiểm sẵn) | Chặn | `QUA_THOI_GIAN` | Một kiểm vượt CF-12 giây hoặc chưa trả lời khi hết CF-31 giây | Trống | Không | Không |
| NA-11 | MOD-10 | Chặn | `TIEN_MAT_KHONG_CA` | Giao dịch tiền mặt ngày D không có `ShiftId` | Người ghi | Theo ngày | Có |
| NA-12 | MOD-10 | (a) Cảnh báo cần lý do; (b) Cảnh báo | (a) `GIAO_DICH_GAN_CA_SAI`; (b) `GIAO_DICH_KHAC_CHU_CA` | Giao dịch ngày D gắn ca đã đóng trước thời điểm ghi hoặc ca khác khách sạn; giao dịch gắn ca của người khác | Người ghi | Theo ngày | Có |
| NA-13 | MOD-10 | (a) Cảnh báo cần lý do; (b), (c) Cảnh báo | (a) `CA_DONG_LECH_SO_LIEU`; (b) `CA_THIEU_GIAI_TRINH`; (c) `CA_GHI_SAU_DEM_DAU` | Ca có `ClosedAt` trong (`DayStartAt`, `DayEndAt`] (khoảng nửa mở, BR-M11-099): (a) số liệu lưu lệch số tính lại (bỏ dòng sửa sổ không có tiền thật); (b) ca đóng thường thiếu giải trình chênh lệch; (c) (c1) ca đóng thường có khoản Nộp két, Chi hoặc Sửa tiền đầu ca ghi sau lần đếm đầu, (c2) mọi ca đóng kể cả đóng cưỡng bức có số đếm lần đầu khác số đếm cuối (số đếm lần đầu chỉ có khi chủ ca đã Xem chênh lệch; dấu vết đếm lại, D89, D91) | Chủ ca | Theo ngày | Có |
| NA-14 | MOD-10 | Chặn (từ decisions Shift #47; trước đó Cảnh báo) | `CA_CUA_MINH_CON_MO` | Ca chưa đóng của chính người đóng ngày: luôn Chặn, không còn điều kiện quá giờ (mã vướng đổi từ `CA_NGUOI_DONG_QUA_24H` ở decisions Shift #48) | Chủ ca | Không | Có |
| NA-15 | MOD-08 | Chặn | `TIEN_PHONG_TRUNG` | Tiền phòng ghi trùng (INV-28); không tính dòng điều chỉnh một phần và dòng đảo dấu của nó (D91) | Người ghi | Theo ngày | Có |
| NA-16 | MOD-08 | Chặn | `GIAO_DICH_SAI_SO` | Giao dịch sai số học, sai dấu (Revenue và Refund không âm, Payment, Deposit và Receivable không dương; `Total` bằng 0 hợp lệ; Revenue âm chỉ ở các trường hợp hợp đồng nêu) hoặc số lượng bằng 0 (D91) | Người ghi | Theo ngày | Có |
| NA-17 | MOD-08 | Chặn | `TRANG_100_KHONG_CAN` | Giao dịch ở trang 100 không cân hoặc thiếu cặp | Người ghi | Theo ngày | Có |
| NA-18 | MOD-08 | Chặn | `THAM_CHIEU_CHEO` | Tham chiếu chéo khách sạn hoặc chéo đơn | Người ghi | Theo ngày | Có |
| NA-19 | MOD-08 | Chặn (a, b) | (a) `SO_DU_FOLIO_PHONG_CUOI`; (b) `THIEU_TIEN_PHONG_PHONG_CUOI` | Phòng-đơn nhóm Cuối còn bill khác 0 hoặc thiếu tiền phòng (thuê ngày ra trong ngày nhận phòng có 0 đêm nên không thiếu, D83; đêm tặng bằng điều chỉnh giảm về 0 tính là đủ, D91) | Người cập nhật gần nhất | Theo ngày | Có |
| NA-20 | MOD-08 | Cảnh báo cần lý do | `SO_DU_DON_KHAC_0` | Đơn Cuối từ trước D có giao dịch ngày D còn số dư | Người ghi | Theo ngày | Có |
| NA-21 | MOD-08 (sổ cái, phiếu thu); MOD-12 (kho, mọi kho từ hợp đồng 0.4.46), mỗi module một dòng kết quả | Cảnh báo cần lý do | `GHI_SAI_NGAY` | Ngày ghi lớn hơn D hoặc ghi lùi sau đóng; trừ giao dịch ở trang 100, dòng đảo dấu, phiếu đảo, phiếu thu gốc đã có phiếu đảo và cặp dòng kho tự sinh của giao dịch bán đã huỷ mang ngày của một ngày đã được Mở lại (hợp đồng 0.4.46 và 0.4.47) | Người ghi | Theo ngày | Có, hai cặp |
| NA-22 | MOD-08 | Cảnh báo | `TIEN_PHONG_LECH_GIA_CHOT` | Tiền phòng khác giá chốt của đêm | Người ghi | Theo ngày | Có |
| NA-23 | MOD-08 | Cảnh báo | `CONG_NO_DOI_TAC_LECH` | Phiếu thu hoặc phân bổ công nợ đối tác lệch | Người ghi | Theo ngày | Có |
| NA-24 | MOD-08 | Cảnh báo cần lý do | `THIEU_GAN_ROOM_DAY` | Thiếu tiền phòng vì khách sạn chưa gán dịch vụ `ROOM_DAY` | Trống | Không | Có |
| NA-25 | MOD-06 | (a, b) Chặn; (c, d) Cảnh báo | (a) `PHONG_CHECKIN_TRUNG`; (b) `CHECKIN_THIEU_PHONG`; (c) `LICH_PHONG_GIAO_NHAU`; (d) `CHECKIN_PHONG_KHOA` | Hai phòng-đơn Checkin cùng phòng; Checkin không có phòng; lịch giao nhau; Checkin ở phòng bị khoá | Người cập nhật | Hiện tại | Có |
| NA-26 | MOD-06 | Cảnh báo cần lý do | `TRANG_THAI_DON_LECH` | Trạng thái đơn đổi trong ngày D hoặc được tạo sau `LastCloseAt` lệch giá trị tính theo SM-01 | Người cập nhật | Theo ngày | Có |
| NA-27 | MOD-12 | Cảnh báo | `KIEM_KE_TREO` | Phiếu kiểm kê Chờ duyệt hoặc Nháp quá ngày (thông điệp do MOD-12 viết, nên kèm hướng dẫn xử lý phiếu Chờ duyệt lập từ ngày trước, OQ-M11-024) | Người cập nhật | Không | Có |
| NA-28 | MOD-12 | Cảnh báo | `TON_AM` | Sản phẩm bật kho có tồn nhỏ hơn 0 | Trống | Hiện tại | Có |
| NA-29 | MOD-12 | Cảnh báo | `KHO_LECH_GIAO_DICH` | Dòng chi tiết giao dịch ngày D lệch biến động kho | Người ghi | Theo ngày | Có |
| NA-30 | MOD-09 | Cảnh báo | (a) `HOA_DON_LECH_NGUON`; (b) `HOA_DON_KY_CHUA_PHAT_HANH`; (c) `HOA_DON_NHAP_TON` | Hoá đơn ký trong (`DayStartAt`, `DayEndAt`] lệch nguồn; ký quá 24 giờ chưa phát hành; hoá đơn nháp tồn của đơn hoàn tất | Người cập nhật | Theo ngày | Có |
| NA-31 | MOD-07 | Cảnh báo | `KHAI_BAO_THIEU_HO_SO` | Phòng Checkin chưa có hồ sơ khai báo (bỏ qua phòng-đơn Check-in trong 15 phút gần nhất; hồ sơ lỗi thời tính là thiếu) | Trống | Không | Có |
| NA-32 | MOD-11 (kiểm sẵn) | Chặn | `KIEM_TRA_KHONG_DANG_KY` | Thiếu dòng kết quả của cặp kiểm bắt buộc (BR-M11-083) | Trống | Không | Không |
| NA-33 | MOD-11 (kiểm sẵn, qua DC-18) | Cảnh báo | `SU_KIEN_CHUA_GIAO` | Sự kiện chưa giao quá 15 phút, không tính sự kiện không có bên nhận (BR-M11-084) | Trống | Không | Không |
| NA-34 | MOD-08 | Cảnh báo cao | `NIEM_PHONG_LECH` | Niêm phong ngày đóng lần trước lệch sổ cái; trả bốn giá trị niêm phong của D | Trống | Theo ngày | Có |
| NA-35 | MOD-05 | Cảnh báo | `KHOA_PHONG_QUA_HAN` | Khoá phòng `OutOfOrder` quá ngày mở lại dự kiến (từ hợp đồng 0.4.46, D92, `PlannedEndDate` bắt buộc với khoá này nên mọi khoá tạm thời quá hạn đều bị bắt) | Người ghi | Không | Có |
| NA-36 | MOD-16 (giai đoạn 2) | Cảnh báo | `DON_KENH_CHO_XU_LY` | Đơn kênh còn ở danh sách Cần xử lý quá `ManualHandlingWarnHours` giờ (CF-41, mặc định 12) tính từ lúc vào trạng thái đó tới thời điểm chạy; khách sạn tắt kết nối kênh bán thì Đạt, không áp dụng (BR-M11-100) | Người cập nhật (người xử lý lần cuối) | Hiện tại | Không |
| NA-37 | MOD-11 (kiểm sẵn) | Cảnh báo cần lý do | `NGAY_HE_THONG_TRE` | Ngày đồng hồ UTC+7 trừ ngày hệ thống trước khi đóng từ 2 ngày trở lên (BR-M11-108); chỉ cảnh báo, không chặn | Trống | Không | Không |

Giá trị cột Người thực hiện: Người ghi là `CreatedUser` và `CreatedDate` của bản ghi vi phạm; Người cập nhật là `UpdatedUser` và `UpdatedDate`; Chủ ca là `Shift.UserId` và thời điểm mở hoặc đóng ca; Trống là không có bản ghi vi phạm cụ thể (hiện "Không xác định").

