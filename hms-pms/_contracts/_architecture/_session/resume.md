# Resume — kiến trúc nghiệp vụ Property Management System

> **Điểm vào khi mất phiên.** Đọc: [rules.md](rules.md) → [decisions.md](decisions.md) → tệp này. Cuối mỗi phiên cập nhật mục "Đã làm" và "Việc kế tiếp".
> Hướng dẫn từng bước: [huong-dan.md](huong-dan.md).

## Thông tin dự án (dev điền / sửa)
- **Mục tiêu dự án:** ✅ *(AI trích từ SRS, dev xác nhận 2026-11-20 — A-05)* Phần mềm quản lý khách sạn (PMS; SRS gọi là PT.Hotel) cho MỘT công ty sở hữu và vận hành NHIỀU khách sạn quy mô nhỏ và vừa trên một hệ thống và một CSDL (phân biệt bằng `HotelId`), một loại tiền VND, vận hành trực tiếp qua lễ tân. Giai đoạn 1 gồm 15 module: danh mục, cấu hình khách sạn, khách hàng, bảng giá, sơ đồ phòng, đặt phòng – lưu trú, khai báo lưu trú, giao dịch – folio, hoá đơn điện tử, ca làm việc, đóng ngày, kho, khiếu nại – đền bù, thông báo tự động, báo cáo – dashboard; MOD-16 kết nối kênh bán (Hotel Link) thuộc giai đoạn 2 của sản phẩm. Đăng nhập và phân quyền dùng core (SSO), không thuộc phạm vi.
- **Tài liệu đã có:** bộ SRS PT.Hotel ở `hms-pms/doc/` (từ `_architecture/` là `../../doc/`) — **đọc tại chỗ, KHÔNG chép vào `_architecture/`** (A-03). Thứ tự đọc: `README.md` → `00_danh-sach-module.md` → `01_tong-quan-va-quy-uoc.md`; `02_chuan-md.md` chỉ tra khi cần; `03_luong-xuyen-module.md` (~680KB) **chỉ đọc theo mục cần, không nạp cả tệp**; `modules/MOD-xx_*/` đọc `00_index.md` trước rồi chỉ tệp chức năng cần; `04_…`, `05_…`, `06_ke-hoach-code/` đọc khi cần. Bảng đầy đủ ở [README](../README.md) "Thứ tự đọc". SRS là **bản nháp, chưa người dùng duyệt từng module**.
- **Vai trò dev đảm nhận trong phiên:** Chủ dự án (người quyết định) — AI tư vấn, không tự chốt
- **Module nghiệp vụ (moduleName):** Main — route `api/main/<controller>`
- **Phạm vi giai đoạn hiện tại:** 15 module giai đoạn 1 (MOD-01…MOD-15); MOD-16 hoãn (A-05). **GĐ 1 và phần luồng của GĐ 2 đã xong**; **chưa** dựng bảng, **chưa** viết tệp chức năng.

## Giai đoạn hiện tại
**GĐ 1 — xong (2026-11-20):** 10 câu, A-05…A-14. **GĐ 2 (phần luồng) — xong (2026-11-21):** tệp luồng [`../16_NEW_BusinessFlow.md`](../16_NEW_BusinessFlow.md) đã điền đủ **13 luồng, 80 key, §3 ∪ §4 = 127 chức năng** của 15 module giai đoạn 1; mọi quyết định ở [decisions.md](decisions.md) A-15…A-54. Các giai đoạn: 1 mở phiên · 2 thiết kế · 3 chốt dữ liệu · 4 danh mục chức năng · 5 chia module + prompt module · 6 sinh module.

**Lưu ý trạng thái công cụ kiểm:** `node scripts/features/check-flow-keys.mjs --app PMS` (chạy ở thư mục DỰ ÁN `hms`) hiện báo 158 dòng lỗi — 157 dòng "F-xx không có tệp trong features/" và 1 dòng "§5 ghi 127 chức năng nhưng `features/` có 0". Đó là **lỗi chờ được tới GĐ 4**, không phải hỏng. Đã đối chiếu: bản sao tạm có 127 tệp chức năng giả cho **0 lỗi**. Lỗi loại khác mới là lỗi thật. `node scripts/features/check-features.mjs --app PMS` báo đúng 1 lỗi "không có tệp chức năng nào" (đúng vì chưa viết).

## Đã làm
- 2026-11-20: dựng khung bằng `/arch-init` (21 tệp: `_session`, `sql-table`, `features`, `enums.md`, khuôn luồng, `_plan/prompts`, công cụ ở `scripts/features` và `scripts/sql-table` của thư mục dự án). Commit `6338bd6` trên nhánh `feat/arch-init-pms`.
- 2026-11-20: điền mục tiêu dự án (trích từ SRS), ghi đường dẫn và thứ tự đọc bộ SRS (A-02, A-03).
- 2026-11-20: **GĐ 1.** AI đọc `rules.md`, README SRS, `00_danh-sach-module`, `01`, `03` (một số mục), đầu `05` và `06/00_README`; nêu 12 điểm lệch và 10 câu có mặc định; dev trả lời "theo mặc định" ⇒ A-05…A-14, thêm ngoại lệ B3 vào [rules.md](rules.md). Dev chỉ ra lõi đã có cờ nội tệ ⇒ A-15 (khách trong nước = `Nationality.IsMainCurrency`, thay `IsDomestic`, không sửa lõi).
- 2026-11-20…21: **GĐ 2 — phần luồng.** Mỗi luồng: AI đọc nguồn SRS (SM, XF, mục 12, `00_index` và mục đích, tác nhân của module) → nháp lưu đồ, key, bảng trạng thái, §4, §5 → kiểm trên bản sao tạm (có chức năng giả) và một ca phá → dev trả lời 3 câu "theo mặc định" → ghi quyết định → ghép vào tệp chuẩn bằng [gd2-ghep-luong.mjs](gd2-ghep-luong.mjs) → sửa tay §1. 13 luồng, 47 câu (Q-09…Q-47) → A-16…A-54:

  | Luồng | Nhóm chức năng | Key | Quyết định |
  |---|---|---|---|
  | 1 | Đặt phòng và lưu trú (MOD-06, MOD-05 F04) | K01–K12 | A-16…A-21 |
  | 2 | Ghi tiền (MOD-08) | K13–K21 | A-22…A-24 |
  | 4 | Đóng ngày (MOD-11) | K22–K25 | A-25…A-27 |
  | 3 | Ca làm việc (MOD-10) | K26–K36 | A-28…A-30 |
  | 5 | Hoá đơn điện tử (MOD-09) | K37–K42 | A-31…A-33 |
  | 6 | Khai báo lưu trú (MOD-07) | K43–K50 | A-34…A-36 |
  | 7 | Khiếu nại và đền bù (MOD-13) | K51–K56 | A-37…A-39 |
  | 8 | Kho (MOD-12) | K57–K64 | A-40…A-42 |
  | 9 | Buồng phòng (MOD-05) | K65–K67 | A-43…A-45 |
  | 10 | Hồ sơ khách (MOD-03) | K68–K72 | A-46…A-48 |
  | 11 | Thông báo tự động (MOD-14) | K73–K76 | A-49…A-51 |
  | 12 | Khởi tạo khách sạn và cấu hình (MOD-01…04) | K77–K80 | A-52…A-54 |
  | 13 | Xem dữ liệu (MOD-15, 19 báo cáo) | không có key | A-54 |

  Tác nhân: Lễ tân 27 key · Thu ngân 11 · Kế toán 9 · Quản lý 12 · Quản lý kho 5 · Buồng phòng 1 · Quản trị viên 3 · Hệ thống 12. Trạng thái: 52 mã, 16 tiền tố (`RR GD PT NG CA KT HD KB KN SK KK BP KH TB KS KP`) ở `sql-table/_config.json → flow.states`.
- 2026-11-21: **dọn cuối tệp luồng:** xoá toàn bộ dấu `⟦…⟧` của khuôn (đầu tệp, tiêu đề giữ chỗ, hàng giữ chỗ bảng trạng thái, đoạn mở đầu §3, §4, §5, hàng giữ chỗ §6); sắp lại luồng 3 trước luồng 4; đánh lại số mục con 2.1…2.15 (không mất dòng nào: 1011 dòng trước và sau); cập nhật bảng "Thứ tự đọc" của [README](../README.md).
- 2026-11-21: **kiểm lõi (chỉ đọc, không sửa lõi).** Đọc `ILogService`, `LogService`, `Log`, `LogRepository`, `ITransactionExecutor`, `ICurrentUserService`, `IdpLogoutOutbox`, `BackchannelLogoutWorker`, `Department` → trả lời Q-07 (dev chọn outbox ở lõi → A-55), Q-08 (CO-1…CO-7), thêm hướng giảm thiểu cho Q-05, Q-48 dev chốt hướng (b) có chỉnh → A-56, Q-49 → A-57. Commit `4c2bad7` (tệp luồng) đã có trước bước này; các sửa của bước kiểm lõi (A-55, A-56, A-57, ghi chú K77, `resume.md`, README) nằm ở commit kế tiếp (`git log`).
- **Bài học khi vẽ lưu đồ và ghi bảng key (công cụ đã bắt lỗi thật nhiều lần):** (1) mọi mã `Kxx` trong khối mermaid bị tính là bước của luồng đó — ghi chú nhắc luồng khác viết bằng tên bước, không ghi mã; (2) key chỉ được coi là "tạo hồ sơ" khi không có trạng thái nguồn — key vừa tạo vừa chuyển phải tách làm hai (A-35); (3) ô "Từ → Sang" phải có đích là mã trạng thái hoặc `giữ`; (4) bộ thử chỉ lấy mã chức năng giả từ cột "Chức năng" của hàng key và cột đầu hàng §4; (5) sổ chỉ ghi thêm có MỘT trạng thái "đã ghi", kết quả của dòng là cột.

## Việc kế tiếp
1. **Dev rà soát tệp luồng** [`../16_NEW_BusinessFlow.md`](../16_NEW_BusinessFlow.md) (xem trước Markdown để thấy Mermaid): 13 lưu đồ, bảng key §3, §4, §5. Sửa luồng thì sửa ở tệp chuẩn trước rồi chạy `check-flow-keys` (luật E4), ghi quyết định `A-nn`. Đã commit `6338bd6` và `4c2bad7` (nhánh `feat/arch-init-pms`, một repo git ở gốc `Hotel Management System`, **chưa đẩy**). Lưu ý: bộ SRS `hms-pms/doc/` **chưa được git theo dõi**, trong khi tệp kiến trúc trỏ tới nó bằng đường dẫn tương đối — quyết định có đưa vào repo hay không (repo công khai trên GitHub).
2. **Kiểm lõi — đã làm và dev đã chốt (2026-11-21):** Q-07 **đã đóng → A-55** (lõi không có outbox dùng chung; AI đề xuất làm trong PMS, **dev chọn thêm outbox dùng chung vào lõi** — dev tự làm ở lõi; chưa viết `EventOutbox.sql` và tệp chức năng gửi/nhận sự kiện của PMS tới khi dev chốt hình dạng ở lõi) và Q-08 (CO-1…CO-7: nhật ký ghi cùng giao dịch được, chặn sửa/xoá; chưa có `HotelId` ở `adm.Log`) — chi tiết ở [decisions.md](decisions.md). **Q-48 đã đóng → A-56:** dev chọn mỗi khách sạn tương ứng một `Department` của lõi, PMS vẫn có bảng `Hotel`, vai trò gắn bằng mã. **Q-49 đã đóng → A-57** (dev "theo mặc định"): `Hotel.Code` = mã `Department` của lõi (nối bằng mã); quản trị tạo đơn vị ở lõi trước, K77 chọn và kiểm, PMS không ghi lõi; giai đoạn 1 không ép phân quyền theo khách sạn. Ghi chú K77 ở tệp luồng đã thêm điều kiện trước; `check-flow-keys` giữ nguyên 158 dòng lỗi chờ. Không chặn GĐ 3. Q-05 (ẩn danh hoá so với nhật ký bất biến) chờ pháp chế, có hướng giảm thiểu, **không chặn** thiết kế. **Đã kiểm ở GĐ 3:** `adm.Log`, `adm.Nationality`, `adm.Department` nằm cùng CSDL nghiệp vụ của PMS (CO-7 đạt). **Còn phải kiểm:** `CreatedUser` của dữ liệu nạp (CO-6, Q-51); xuất file và thời hạn giữ nhật ký (CO-2); API người dùng theo đơn vị (CO-4).
3. **GĐ 3 — chốt dữ liệu**, làm theo đợt SRS, **đợt 1 = MOD-01, MOD-02** (A-14): mỗi bảng một tệp `sql-table/<Bảng>.sql` + `_index.md`; `enums.md` (gồm **enum nhật ký quy trình**: các giá trị cột "Hành động nhật ký" của §3 như `CheckIn`, `PostService`… rồi đặt `flow.logEnum` ở `_config.json`); quốc tịch dùng `Nationality` của lõi (A-11, A-15): kiểm bảng nằm ở CSDL nào và dữ liệu khởi tạo có `VN` mang `IsMainCurrency` = true. `verify.ps1` chỉ chạy khi dev đồng ý (cần LocalDB).
4. **GĐ 4 — danh mục chức năng** (`/arch-features`): 127 tệp `F-NN-NN-<slug>.md`, mã `F-<số MOD>-<số Fnn>` giữ số SRS (A-13); đặt `flow.permissionSource` khi có mã controller. **Xong khi `check-flow-keys` và `check-features` báo 0 lỗi** (huong-dan GĐ 4). Khi đó đối chiếu tên quyền `Controller/Action` ở §3 (đề xuất) với mã thật.
5. **Dọn công cụ làm việc của GĐ 2 khi dev đồng ý:** [gd2-nhap-luong.md](gd2-nhap-luong.md) (nay chỉ còn bản ghi kết quả) và [gd2-ghep-luong.mjs](gd2-ghep-luong.mjs) — cả hai xoá được.

## GĐ 3 — đang làm (2026-11-21)
Dev chốt Q-50…Q-52 → **A-58** (quốc tịch và đơn vị do SSO đồng bộ, không có `Nationality.sql`; F-01-01 chỉ xem), **A-59** (`CreatedUser int NOT NULL`, nạp = 0), **A-60** (thứ tự, quy ước bảng, collation `Vietnamese_100_CI_AS` ◐).
- **MOD-01 xong, đã commit `94c6d77`** (dev duyệt): 7 tệp — `SeedLedger`, `GuestClass`, `Unit`, `BookingStatus`, `AdvancedNote`, `ComplaintCategory`, `Payment`; seed 16 dòng.
- **MOD-02 xong, dev duyệt (A-62), đã commit:** 15 tệp — `Hotel`, `Zone`, `Floor`, `RoomType`, `Room`, `RoomBlock`, `RoomConnection`, `RoomAdvancedNote`, `ServiceType`, `Service`, `Product`, `ProductsService`, `TaxAndServiceCharge`, `HotelServiceBinding`, `Warehouse`; `_index.md` 22 dòng; `enums.md` thêm 8 enum (`EZoneType`, `EServiceNature`, `EPaymentKind`, `EBillType`, `ERoomBlockType`, `EHousekeepingStatus`, `ETaxServiceChargeType`, `EBindingCode`); `sql/schema.current.sql` sinh lại (22 bảng, 587 dòng, `--check` OK). **Chưa chạy SQL nơi nào.**
- **Đợt nền tảng xong, dev duyệt (A-63), đã commit:** `CommandRequest`, `BatchOperation`, `BatchOperationItem`, `ContractVersion` (cột AI suy ra, A-63) + enum `EBatchStatus`, `EBatchItemResult`, `EProcessLogAction` (67 giá trị) và `flow.logEnum = EProcessLogAction`; script cài đặt 26 bảng, 652 dòng, `--check` OK. `EventOutbox`, `EventInbox` chưa viết (chờ lõi, A-55).
- **GĐ 3 đợt 1 — `verify.ps1 -App PMS` thoát mã 0 (2026-11-21, dev cho phép chạy):** 26 tệp B ↔ script cài đặt C **KHỚP** (259 cột, 64 CHECK, 73 chỉ mục, 0 khoá ngoại); ca phá bắt được. Chạy trên LocalDB, đã xoá CSDL tạm. Kiểm thêm tay trên CSDL tạm (collation `Vietnamese_100_CI_AS`): seed đủ (3 + 6 + 4 + 3 dòng, `SeedLedger` 16, `ContractVersion` 1, `CreatedUser` = 0, Id tăng theo thứ tự nạp); trùng `Code` hay `Name` khác hoa thường bị chặn; `Code` có khoảng trắng đầu bị CHECK chặn; `RoomConnection` cặp ngược bị chặn. Chưa có `seedChecks` ở `_config.json` nên `DATA` = 0 (verify không so seed). **Phát hiện A-64:** tệp bảng phải độc lập nhau (xem decisions.md).
- **Đã chốt:** **A-61** — đợt "nền tảng" ngay sau MOD-02 (`CommandRequest`, `BatchOperation`, `BatchOperationItem`, `ContractVersion`); `EventOutbox` và `EventInbox` chờ lõi (A-55). **A-62** — tám điểm MOD-02.
- **Kế tiếp (dev chọn 2026-11-21): GĐ 4 đợt 1** — 23 tệp chức năng của MOD-01 (7) và MOD-02 (16) bằng `/arch-features`, `F-01-01` chỉ xem (A-58); xong khi `check-features` không lỗi ở các tệp đó. Sau đó các đợt SRS kế (MOD-03…MOD-15): sql-table rồi chức năng theo từng đợt (A-14); `EventOutbox`, `EventInbox` chờ lõi (A-55).

## Không đụng
- `_bmad/**` (chỉ ghi `_bmad/_pending/` khi cần `_bmad` đổi), lõi khung (`PTCore.*`, `platform/**`), CSDL thật.
