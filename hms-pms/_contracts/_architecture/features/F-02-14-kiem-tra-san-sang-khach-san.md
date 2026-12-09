---
id: F-02-14
name: Kiểm tra sẵn sàng khách sạn
module: HotelConfig
module_no: 2
actor: QUAN_TRI — Quản trị viên
trang_thai: chot
ma: chua-sinh
sources: [16_NEW_BusinessFlow §2.12 §4, doc/modules/MOD-02_cau-hinh-khach-san/04_F14_kiem-tra-san-sang-khach-san.md, XF-01 bước 12, CR-06, DC-14, D75, D89, D92, A-10, A-59, A-65, Q-56]
tables:
  - sql-table/Hotel.sql | chi-doc
  - sql-table/Zone.sql | chi-doc
  - sql-table/RoomType.sql | chi-doc
  - sql-table/Room.sql | chi-doc
  - sql-table/ServiceType.sql | chi-doc
  - sql-table/Service.sql | chi-doc
  - sql-table/HotelServiceBinding.sql | chi-doc
enums: [EZoneType, EServiceNature, EPaymentKind, EBindingCode]
open: []
---

# F-02-14 — Kiểm tra sẵn sàng khách sạn

> **Thuật ngữ:** «nhóm nguồn khách» (`PartnerGroup`) giữ trong đặc tả — **hiển thị: Nhóm đối tác** (dev chốt 2026-12-03, Q1 — `modules/Reservation/_session/decisions.md` #93; câu báo lỗi / nhật ký / tiêu đề cột xuất của BE đã đổi chữ, tên mã / mã lỗi / tên cột giữ nguyên).

## Mục tiêu
Cho quản trị viên xem khách sạn đang mở còn thiếu điều kiện cấu hình nào của MOD-02 trước khi chạy thật, để không phát hiện muộn khi lễ tân hoặc thu ngân đã thao tác (XF-01 bước 12). Chức năng **chỉ đọc** dữ liệu của chính MOD-02, không ghi và không chặn thao tác nào. Là tiện ích của luồng 12, không có vòng đời và không phải key quy trình.

## Tiền điều kiện
- Người dùng đã đăng nhập qua SSO và có vai trò Quản trị viên (quyền theo `Controller/Action` ở SSO, A-09; luồng phẳng D12).
- Khách sạn đang mở trong hộp thoại cấu hình khách sạn đã có `Id` (đã lưu ở tab 1 lần đầu).
- Mở được bất cứ lúc nào, kể cả khi khách sạn Ngừng sử dụng (khi đó hộp thoại chỉ dùng được tab 1, nên lối tới các tab 2 đến 7 không dùng được).
- Nút nằm ở tab 1 của hộp thoại khách sạn (vỏ hộp thuộc chức năng quản lý khách sạn).

## Luồng chính
1. Người dùng mở khách sạn bằng Sửa, vào tab 1, bấm **Kiểm tra sẵn sàng**: hệ thống đếm dữ liệu của khách sạn đang mở theo các điều kiện bên dưới và dựng bảng kết quả.
2. Bảng kết quả hiện dòng tóm tắt ("Còn thiếu N điều kiện bắt buộc" hoặc "Đủ điều kiện cấu hình của MOD-02") và 19 dòng điều kiện theo bốn mức, thứ tự cố định.
3. Người dùng bấm lối tới trên một dòng cần xử lý: hộp thoại chuyển sang tab xử lý điều kiện đó và bảng kết quả đóng.
4. Người dùng sửa cấu hình rồi bấm **Kiểm tra lại** (hoặc mở lại bằng nút ở bước 1 nếu bảng đã đóng ở bước 3): bảng dựng lại theo dữ liệu mới.
5. Người dùng bấm **Đóng**: không ghi gì; thao tác khác của khách sạn không bị chặn dù còn dòng Thiếu.

## Quy tắc nghiệp vụ
| Mã | Quy tắc | Nguồn |
|---|---|---|
| R-02-14-1 | Chỉ đọc dữ liệu của chính MOD-02 ở khách sạn đang mở: `Hotel`, `Zone`, `RoomType`, `Room`, `ServiceType`, `Service`, `HotelServiceBinding`. KHÔNG ghi dữ liệu nào, KHÔNG chặn thao tác nào của người dùng hay của module khác. | BR-M02-114, XF-01 bước 12 |
| R-02-14-2 | KHÔNG đọc dữ liệu của module khác: điều kiện thuộc MOD-01, MOD-03 và MOD-04 chỉ là dòng nhắc, vì MOD-02 là tầng Nền và MOD-03 phụ thuộc MOD-02 từ D75 (MOD-02 đọc MOD-03 sẽ tạo vòng phụ thuộc). Cảnh báo "đã có giao dịch Payment mà chưa có dịch vụ `IsCash`" KHÔNG thuộc chức năng này; không đọc bảng giao dịch. | BR-M02-114, CR-06, D75, OQ-M02-034 (đã đóng) |
| R-02-14-3 | Việc đọc dùng truy vấn đếm theo khách sạn, không tải danh sách. | BR-M02-114, DC-14 |
| R-02-14-4 | Mức Bắt buộc gồm 8 điều kiện, mỗi điều kiện có kết quả Đạt hoặc Thiếu; mỗi dòng Thiếu nêu hậu quả. Dịch vụ `Status` false không được tính. | BR-M02-115 |
| R-02-14-5 | `STD_TIMES`: `SettingCheckInTime` và `SettingCheckOutTime` của khách sạn đều có giá trị. Hậu quả khi thiếu: giờ chuẩn không có để sao vào phòng-đơn. Dòng này chỉ Thiếu với dữ liệu nạp bằng đường khác vì không tạo được khách sạn thiếu giờ chuẩn. | BR-M02-115, CF-07 |
| R-02-14-6 | `ZONE_HOTEL`: có ít nhất một khu vực `Type` Hotel (`EZoneType`) với `Status` true. Hậu quả khi thiếu: phòng không hiện trên sơ đồ phòng. | BR-M02-115 |
| R-02-14-7 | `ROOM_TYPE`: có ít nhất một loại phòng `Status` true. Hậu quả khi thiếu: không tạo được phòng. | BR-M02-115 |
| R-02-14-8 | `ROOM`: có ít nhất một phòng `Status` true. Hậu quả khi thiếu: không có phòng để đặt và Check-in. | BR-M02-115 |
| R-02-14-9 | `PAY_CASH`: có ít nhất một dịch vụ `Status` true thuộc loại `Nature` Payment với `PaymentKind` Payment và `IsCash` true. Hậu quả khi thiếu: không ghi được thanh toán tiền mặt gắn ca. | BR-M02-115 |
| R-02-14-10 | `PAY_DEPOSIT`: có ít nhất một dịch vụ `Status` true thuộc loại có `PaymentKind` Deposit. Hậu quả khi thiếu: không ghi được tiền đặt cọc. | BR-M02-115 |
| R-02-14-11 | `PAY_REFUND`: có ít nhất một dịch vụ `Status` true thuộc loại có `PaymentKind` Refund. Hậu quả khi thiếu: số dư âm lúc Check-out không có đường về 0. | BR-M02-115 |
| R-02-14-12 | `BIND_ROOM_DAY`: có dòng `HotelServiceBinding` cho `ROOM_DAY` (dịch vụ được gán còn `Status` true). Hậu quả khi thiếu: chặn tính tiền phòng theo ngày và chặn Check-in phòng-đơn thuê ngày với "Khách sạn chưa cấu hình dịch vụ Tiền phòng theo ngày" (kiểm của MOD-08 theo GATE-02, không chặn tạo đơn), không chặn biến thể khác. Là điều kiện bắt buộc duy nhất của nhóm gán dịch vụ. | BR-M02-115, CF-01, D89, D92 |
| R-02-14-13 | Mức Tuỳ chọn có năm điều kiện `BIND_ROOM_HOUR`, `BIND_EAL_IN`, `BIND_EAL_OUT`, `BIND_CANCEL_FEE`, `BIND_COMPENSATION`: có dòng `HotelServiceBinding` tương ứng thì Đạt, chưa có thì Chưa gán; KHÔNG tính vào số điều kiện Thiếu. Dịch vụ `Status` false không được tính cho cả năm điều kiện này [AI đề xuất, SRS chỉ nêu ở mức Bắt buộc]. | BR-M02-116, CF-01 |
| R-02-14-14 | Hậu quả khi Chưa gán: `BIND_ROOM_HOUR` — chặn tính tiền phòng theo giờ và chặn Check-in phòng-đơn thuê giờ; `BIND_EAL_IN` — chặn phụ phí đến sớm; `BIND_EAL_OUT` — chặn phụ phí về muộn; `BIND_CANCEL_FEE` — ô Phí huỷ của hộp thoại Huỷ hoặc NoShow bị khoá, chỉ huỷ khi mọi bill của Folio phòng-đơn bằng 0; `BIND_COMPENSATION` — không ghi được đền bù, cả ở Folio lẫn từ khiếu nại. | BR-M02-116, GATE-02, D92 |
| R-02-14-15 | Mức Nhắc trong module có hai dòng cố định, luôn hiện, kết quả Chỉ nhắc, không tính vào số Thiếu và không chặn gì. `REMIND_CASH_FLAG`: hệ thống KHÔNG kiểm; chỉ nhắc dịch vụ Đặt cọc và Hoàn tiền thu hoặc chi bằng tiền mặt phải có `IsCash` true (kết quả không đổi theo giá trị `IsCash`). Hậu quả khi thiếu cờ: tiền cọc hoặc tiền hoàn mặt không vào tiền kỳ vọng của ca. | BR-M02-116, BR-M02-063, BR-M02-162, AC-M02-202 |
| R-02-14-16 | `REMIND_COMPANY_INFO`: hệ thống đọc bốn cột `Address`, `CompanyReportTitle1`, `CompanyReportTitle2`, `Logo` của chính `Hotel`; `Description` nêu "Chưa nhập: [tên cột]" hoặc "Cả bốn thông tin đã có"; kết quả luôn là Chỉ nhắc dù cột trống hay đủ; `TargetTab` là 1. Hậu quả khi trống: tiêu đề của tệp Xuất và bản In của báo cáo (do MOD-15 dựng) thiếu dòng địa chỉ, tiêu đề hoặc logo; không chặn lưu khách sạn thiếu bốn trường này. | BR-M02-116, H-08, AC-M02-251 |
| R-02-14-17 | Mức Nhắc ngoài module có bốn dòng cố định, luôn hiện, kết quả Kiểm ở module khác, hệ thống KHÔNG đọc dữ liệu đó, `TargetTab` trống: `REMIND_PARTNER` (cần đối tác mặc định "Khách lẻ" của chính khách sạn này ở MOD-03; hậu quả: không tạo được đơn); `REMIND_PRICE` (cần bảng giá ở MOD-04 cho mọi loại phòng và nhóm nguồn khách; hậu quả: thiếu giá thì chặn tạo đơn và Check-in với đêm chưa có giá); `REMIND_COMPLAINT_TYPE` (cần ít nhất một loại khiếu nại đang Sử dụng ở MOD-01; hậu quả: chưa ghi được khiếu nại); `REMIND_NATIONALITY` (cần ít nhất một quốc tịch đang Sử dụng ở MOD-01; hậu quả: không tạo được khách và hồ sơ khai báo lưu trú không phân biệt được khách trong nước). | BR-M02-116, GAP-02, GAP-13, D75 |
| R-02-14-18 | Bảng kết quả có dòng tóm tắt "Còn thiếu N điều kiện bắt buộc" với N là số dòng mức Bắt buộc có kết quả Thiếu; N bằng 0 thì hiện "Đủ điều kiện cấu hình của MOD-02". Chỉ mức Bắt buộc tính vào N. | BR-M02-117 |
| R-02-14-19 | Thứ tự dòng cố định (19 dòng): 8 dòng mức Bắt buộc theo thứ tự `STD_TIMES`, `ZONE_HOTEL`, `ROOM_TYPE`, `ROOM`, `PAY_CASH`, `PAY_DEPOSIT`, `PAY_REFUND`, `BIND_ROOM_DAY`; rồi 5 dòng Tuỳ chọn; rồi 2 dòng Nhắc trong module (`REMIND_CASH_FLAG` rồi `REMIND_COMPANY_INFO`); rồi 4 dòng Nhắc ngoài module theo thứ tự ở R-02-14-17. | BR-M02-117 |
| R-02-14-20 | Mỗi dòng gồm mã điều kiện (`CheckCode`), mức, kết quả, mô tả bằng lời, hậu quả và tab xử lý (`TargetTab`, số tab 1 đến 7 của hộp thoại khách sạn). Đây là cột hiển thị dựng lại mỗi lần, không phải cột của bảng nào và không lưu. | M02-F14 Trường dữ liệu |
| R-02-14-21 | Lối tới: mỗi dòng Thiếu thuộc MOD-02 có lối tới tab xử lý: `STD_TIMES` và `BIND_*` về tab 1 (mục thông tin chung hoặc Gán dịch vụ cấu hình), `ZONE_HOTEL` về tab Khu vực, `ROOM_TYPE` về tab Loại phòng, `ROOM` về tab Phòng, `PAY_*` về tab Mã giao dịch - Dịch vụ; dòng Nhắc ngoài module không có lối tới. Lối tới cũng hiện ở dòng Chưa gán và ở `REMIND_COMPANY_INFO` (tab 1), và `REMIND_CASH_FLAG` về tab Mã giao dịch - Dịch vụ [AI đề xuất: SRS chỉ nói "dòng Thiếu"; bảng ánh xạ tab cũng do AI suy ra]. | BR-M02-117, M02-F14 Hành động và nút; [AI đề xuất] |
| R-02-14-22 | Kết quả dựng lại mỗi lần mở và mỗi lần Kiểm tra lại, chỉ có giá trị tại thời điểm dựng bảng; không lưu. | BR-M02-117 |
| R-02-14-23 | Phạm vi theo khách sạn đang mở: mọi truy vấn lọc theo `HotelId` của khách sạn đang mở; máy chủ đối chiếu `HotelId` và từ chối khách sạn khác. | BR-M02-001, BR-M02-002, A-10 |
| R-02-14-24 | Không thêm, sửa hay xoá nên không có nhật ký thao tác và không có cột kiểm toán nào được điền. | M02-F14 Hậu điều kiện, BR-M02-004 |

## Ngoại lệ & mã lỗi
Mã lỗi kỹ thuật chốt ở GĐ 6; cột 2 là tên gợi ý [AI đề xuất]. Chức năng chỉ đọc nên không có lỗi nhập.

| Tình huống | Mã lỗi | Hành vi |
|---|---|---|
| Khách sạn đang mở không còn | NOT_FOUND | "Dữ liệu không tồn tại"; không dựng bảng |
| Lỗi đọc dữ liệu khi dựng bảng | LOAD_FAILED | Hiện lỗi trong hộp và nút "Thử lại"; không ảnh hưởng thao tác khác |
| `HotelId` của lệnh khác khách sạn đang mở | CONTEXT_MISMATCH | Từ chối (A-10), không trả kết quả |
| Còn điều kiện Thiếu | — (không phải lỗi) | Chỉ hiện kết quả; KHÔNG chặn thao tác nào |

## Phạm vi dữ liệu & quyền
- Quản trị viên xem kết quả của khách sạn đang mở trong hộp thoại; không đọc khách sạn khác.
- Quyền theo `Controller/Action` ở SSO (A-09). Mã truy vết SRS (không dùng làm tên quyền): M02-F14-VIEW.

## Tác động bảng
Chỉ SELECT COUNT (hoặc EXISTS) theo `HotelId`, không tải danh sách (DC-14).

| Bảng | Thao tác | Cột |
|---|---|---|
| `Hotel` | SELECT | `SettingCheckInTime`, `SettingCheckOutTime` (điều kiện `STD_TIMES`); `Address`, `CompanyReportTitle1`, `CompanyReportTitle2`, `Logo` (dòng `REMIND_COMPANY_INFO`) |
| `Zone` | SELECT COUNT | `HotelId`, `Type`, `Status` |
| `RoomType` | SELECT COUNT | `HotelId`, `Status` |
| `Room` | SELECT COUNT | `HotelId`, `Status` |
| `ServiceType` | SELECT | `Id`, `HotelId`, `Nature`, `PaymentKind` |
| `Service` | SELECT COUNT | `HotelId`, `ServiceTypeId`, `IsCash`, `Status` |
| `HotelServiceBinding` | SELECT | `HotelId`, `BindingCode`, `ServiceId` (cùng `Service.Status` của dịch vụ được gán) |

Không đọc bảng nào của module khác (MOD-01, MOD-03, MOD-04, MOD-08). Không INSERT, UPDATE, DELETE; không phát sự kiện.

## Giao diện
[dev duyệt 2026-11-21] (Q-56, theo mặc định: chấp nhận điểm chung C1–C5 và các điểm đề xuất của từng bảng) Căn cứ: loại màn, cỡ hộp thoại, nút và thông báo lấy từ khung FE (`detail-dialog`, khối `readonly-table` trong `fe-ui-catalog.yaml`; `ux/kinds/detail-dialog.md`, `multi-tab-dialog.md`); nội dung cột lấy từ bảng Trường dữ liệu của SRS (`04_F14`). **SRS có mô tả bằng chữ** (nút ở tab 1, bảng kết quả có dòng tóm tắt, lối tới trên từng dòng Thiếu, nút Kiểm tra lại và Đóng, thứ tự dòng cố định) **nhưng không có mockup hay hình vẽ**, nên bố cục bảng là thiết kế mới của AI (D10). Hộp chỉ đọc nhưng có 19 dòng kết quả theo bốn mức, không phải "một bản ghi nhiều trường" nên chưa có mẫu sống sát hình dạng này: chọn `detail-dialog` cỡ `dialog-xl` làm vỏ chỉ đọc và `readonly-table` làm bảng [chưa kiểm bằng gate: bảng chỉ xem có hàng nhóm và nút trên dòng trong hộp `xl`].

**Màn và luồng.** M1 Hộp Kiểm tra sẵn sàng (`detail-dialog`, `dialog-xl`, có footer) mở **chồng** trên hộp khách sạn nhiều tab khi bấm nút `Kiểm tra sẵn sàng` ở tab 1 (nút chỉ hiện khi khách sạn đã có `Id`). Từ dòng kết quả bấm lối tới → M1 đóng và hộp khách sạn chuyển sang tab xử lý (nếu lối tới là tab 1 thì cuộn tới nhóm liên quan). Không có hộp thoại phụ, không có màn xem riêng.

**M1 — Hộp Kiểm tra sẵn sàng.** Đầu hộp: tiêu đề "Kiểm tra sẵn sàng — {Tên khách sạn}". Thân, từ trên xuống:
- Dải tóm tắt (`g-note`): "Còn thiếu N điều kiện bắt buộc" (tông cảnh báo) hoặc "Đủ điều kiện cấu hình của MOD-02" (tông thành công); kèm câu nhỏ "Kết quả tính tại thời điểm mở; bấm Kiểm tra lại để cập nhật."
- Bốn khối theo mức, mỗi khối một tiêu đề nhóm và một bảng chỉ xem (`readonly-table`), thứ tự và số dòng cố định: **Bắt buộc** (8 dòng) · **Tuỳ chọn** (5 dòng) · **Nhắc trong module** (2 dòng) · **Nhắc ngoài module** (4 dòng).
- Cột của mỗi bảng: Điều kiện (`Description`, mã điều kiện in nhỏ ở dòng dưới) · Kết quả (pill có viền: Đạt, Thiếu, Chưa gán, Chỉ nhắc, Kiểm ở module khác — màu theo quy ước trạng thái của khung) · Hậu quả khi thiếu (`Consequence`) · Lối tới (nút icon `sm` "Mở tab …" có tooltip và `ariaLabel`, chỉ hiện ở dòng có lối tới theo R-02-14-21). Dòng Thiếu nền nhẹ để thấy ngay.
- Footer (hộp `xl` có footer): `Kiểm tra lại` (phụ, quay vòng khi đang đọc), `Đóng` (luôn hiện). Không có nút Lưu, Xuất, In.

**Trạng thái và thông báo.** Đang dựng: `g-skeleton` ở dải tóm tắt và bốn bảng. Lỗi đọc: `g-error-state` + "Thử lại". Không có trạng thái rỗng (19 dòng luôn có). Không có xác nhận (chỉ đọc). Chế độ đọc là chế độ duy nhất.

**Hình phác.**
```
 M1  Kiểm tra sẵn sàng — KS Hải Đăng
 [!] Còn thiếu 3 điều kiện bắt buộc            (kết quả tính lúc 14:05)
 BẮT BUỘC
 Điều kiện                  Kết quả  Hậu quả khi thiếu                  Lối tới
 Giờ nhận, giờ trả chuẩn    Đạt      -                                  -
 Có khu vực loại Hotel      Thiếu    Phòng không hiện trên sơ đồ phòng  [>] Khu vực
 Có loại phòng đang dùng    Thiếu    Không tạo được phòng               [>] Loại phòng
 ...
 TUỲ CHỌN        (Chưa gán: Phụ phí đến sớm | ...)
 NHẮC TRONG MODULE  | NHẮC NGOÀI MODULE (Kiểm ở module khác)
                                                     [Kiểm tra lại] [Đóng]
```

**Điểm cần dev quyết** (dev đã duyệt cả bảng theo mặc định 2026-11-21, Q-56; điểm chung C1–C5 ở `decisions.md`)
| Mã | Đề xuất mặc định | Phương án khác (hệ quả) |
|---|---|---|
| UI-02-14-1 | Hộp chỉ đọc `dialog-xl` mở chồng trên hộp khách sạn, có footer `Kiểm tra lại` và `Đóng` | Hiện kết quả ngay trong tab 1 (khối riêng, không hộp): không che form nhưng làm tab 1 dài thêm; hoặc hộp `fullscreen` (không cần: 19 dòng vừa hộp `xl`) |
| UI-02-14-2 | Chia bốn khối theo mức, mỗi khối một bảng, giữ đúng thứ tự dòng của SRS (BR-M02-117) | Một bảng phẳng 19 dòng có thêm cột Mức: ít thao tác cuộn hơn nhưng khó thấy nhóm Bắt buộc |
| UI-02-14-3 | Lối tới hiện ở dòng Thiếu **và** dòng Chưa gán, `REMIND_COMPANY_INFO`, `REMIND_CASH_FLAG` (mở tab liên quan) [AI đề xuất] | Đúng chữ SRS: chỉ dòng Thiếu có lối tới (dòng nhắc bên trong module không có lối) |
| UI-02-14-4 | Bấm lối tới thì đóng M1 rồi chuyển tab (đúng SRS); sửa xong phải bấm nút mở lại M1 | Giữ M1 mở bên cạnh (hộp không chặn, không đúng SRS bước 2) để Kiểm tra lại ngay |
| UI-02-14-5 | Chỉ dựng khi người dùng bấm nút (SRS: tuỳ chọn, làm lúc nào cũng được); nút không hiện số "còn thiếu" sẵn | Hiện huy hiệu số điều kiện Thiếu trên nút: phải chạy các truy vấn đếm mỗi lần mở hộp khách sạn |
| UI-02-14-6 | Không có Xuất Excel hay In (điểm chung C3; SRS MOD-02: không có xuất file hay in) | Thêm `Xuất Excel` kết quả: thêm endpoint, kết quả vốn không lưu nên phải dựng lại khi xuất |

## Còn mở
- Giao diện: dev đã duyệt theo mặc định ngày 2026-11-21 (A-67); M1 và sáu điểm UI-02-14-1…6.
- Lệch nhỏ của SRS để dev biết (không có mã câu hỏi): (a) bảng Hành động ghi lối tới "chỉ hiện ở dòng Thiếu" nhưng bảng Trường dữ liệu và BR-M02-116 cho `REMIND_COMPANY_INFO` có `TargetTab` 1 dù kết quả luôn Chỉ nhắc — đang dùng R-02-14-21; (b) `STD_TIMES` không bao giờ Thiếu với CSDL dựng từ `sql-table/Hotel.sql` vì hai cột giờ là `NOT NULL` kèm CHECK dạng `HH:mm` — dòng vẫn kiểm theo SRS (rẻ) nhưng kết quả luôn Đạt; (c) mức Bắt buộc và kết quả của chức năng này là mã hiển thị không lưu (số 0 đến 3 và 0 đến 4 trong SRS), chưa có ở `enums.md` — nếu muốn kiểu mã nguồn chung thì thêm enum sau; (d) luồng SRS bước 2 đóng bảng khi bấm lối tới còn bước 3 lại "sửa cấu hình rồi bấm Kiểm tra lại" — nút Kiểm tra lại chỉ có ý nghĩa khi bảng còn mở, nên người dùng sau khi sửa phải mở lại bằng nút ở tab 1 (UI-02-14-4).
