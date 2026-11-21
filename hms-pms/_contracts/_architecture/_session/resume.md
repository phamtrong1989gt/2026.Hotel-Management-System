# Resume — kiến trúc nghiệp vụ Property Management System

> **Điểm vào khi mất phiên.** Đọc: [rules.md](rules.md) → [decisions.md](decisions.md) → tệp này. Cuối mỗi phiên cập nhật mục "Đã làm" và "Việc kế tiếp".
> Hướng dẫn từng bước: [huong-dan.md](huong-dan.md).

## Thông tin dự án (dev điền / sửa)
- **Mục tiêu dự án:** ✅ *(AI trích từ SRS, dev xác nhận 2026-11-20 — A-05)* Phần mềm quản lý khách sạn (PMS; SRS gọi là PT.Hotel) cho MỘT công ty sở hữu và vận hành NHIỀU khách sạn quy mô nhỏ và vừa trên một hệ thống và một CSDL (phân biệt bằng `HotelId`), một loại tiền VND, vận hành trực tiếp qua lễ tân. Giai đoạn 1 gồm 15 module: danh mục, cấu hình khách sạn, khách hàng, bảng giá, sơ đồ phòng, đặt phòng – lưu trú, khai báo lưu trú, giao dịch – folio, hoá đơn điện tử, ca làm việc, đóng ngày, kho, khiếu nại – đền bù, thông báo tự động, báo cáo – dashboard; MOD-16 kết nối kênh bán (Hotel Link) thuộc giai đoạn 2 của sản phẩm. Đăng nhập và phân quyền dùng core (SSO), không thuộc phạm vi.
- **Tài liệu đã có:** bộ SRS PT.Hotel ở `hms-pms/doc/` (từ `_architecture/` là `../../doc/`) — **đọc tại chỗ, KHÔNG chép vào `_architecture/`** (A-03). Thứ tự đọc: `README.md` → `00_danh-sach-module.md` → `01_tong-quan-va-quy-uoc.md`; `02_chuan-md.md` chỉ tra khi cần; `03_luong-xuyen-module.md` (~680KB) **chỉ đọc theo mục cần, không nạp cả tệp**; `modules/MOD-xx_*/` đọc `00_index.md` trước rồi chỉ tệp chức năng cần; `04_…`, `05_…`, `06_ke-hoach-code/` đọc khi cần. Bảng đầy đủ ở [README](../README.md) "Thứ tự đọc". SRS là **bản nháp, chưa người dùng duyệt từng module**.
- **Vai trò dev đảm nhận trong phiên:** Chủ dự án (người quyết định) — AI tư vấn, không tự chốt
- **Module nghiệp vụ (moduleName):** Main — route `api/main/<controller>`
- **Phạm vi giai đoạn hiện tại:** 15 module giai đoạn 1 (MOD-01…MOD-15); MOD-16 hoãn (A-05). **GĐ 1, GĐ 2 (luồng), GĐ 3 đợt 1 và GĐ 4 đợt 1 đã xong** (MOD-01, MOD-02; xem mục cuối); đợt 2 (MOD-03…MOD-15) chưa làm.

## Giai đoạn hiện tại
**GĐ 1 — xong (2026-11-20):** 10 câu, A-05…A-14. **GĐ 2 (phần luồng) — xong (2026-11-21):** tệp luồng [`../16_NEW_BusinessFlow.md`](../16_NEW_BusinessFlow.md) đã điền đủ **13 luồng, 80 key, §3 ∪ §4 = 127 chức năng** của 15 module giai đoạn 1; mọi quyết định ở [decisions.md](decisions.md) A-15…A-54. Các giai đoạn: 1 mở phiên · 2 thiết kế · 3 chốt dữ liệu · 4 danh mục chức năng · 5 chia module + prompt module · 6 sinh module.

**Lưu ý trạng thái công cụ kiểm:** `node scripts/features/check-flow-keys.mjs --app PMS` (chạy ở thư mục DỰ ÁN `hms`) hiện báo 158 dòng lỗi — 157 dòng "F-xx không có tệp trong features/" và 1 dòng "§5 ghi 127 chức năng nhưng `features/` có 0". Đó là **lỗi chờ được tới GĐ 4**, không phải hỏng. Đã đối chiếu: bản sao tạm có 127 tệp chức năng giả cho **0 lỗi**. Lỗi loại khác mới là lỗi thật. *(Số liệu cũ, 2026-11-20. Sau đợt 1 của GĐ 4 còn 133 dòng lỗi chờ — chức năng của MOD-03…MOD-15 chưa viết — và `check-features` báo 0 lỗi cho 23 tệp đã viết.)*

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
3. **GĐ 3 — chốt dữ liệu** *(đợt 1 XONG 2026-11-21, commit `495dc40`; còn đợt 2 và `EventOutbox`/`EventInbox`)*, làm theo đợt SRS, **đợt 1 = MOD-01, MOD-02** (A-14): mỗi bảng một tệp `sql-table/<Bảng>.sql` + `_index.md`; `enums.md` (gồm **enum nhật ký quy trình**: các giá trị cột "Hành động nhật ký" của §3 như `CheckIn`, `PostService`… rồi đặt `flow.logEnum` ở `_config.json`); quốc tịch dùng `Nationality` của lõi (A-11, A-15): kiểm bảng nằm ở CSDL nào và dữ liệu khởi tạo có `VN` mang `IsMainCurrency` = true. `verify.ps1` chỉ chạy khi dev đồng ý (cần LocalDB).
4. **GĐ 4 — danh mục chức năng** *(đợt 1 XONG 2026-11-21, commit `a14d17d`: 23 / 127 tệp)* (`/arch-features`): 127 tệp `F-NN-NN-<slug>.md`, mã `F-<số MOD>-<số Fnn>` giữ số SRS (A-13); đặt `flow.permissionSource` khi có mã controller. **Xong khi `check-flow-keys` và `check-features` báo 0 lỗi** (huong-dan GĐ 4). Khi đó đối chiếu tên quyền `Controller/Action` ở §3 (đề xuất) với mã thật.
5. **Dọn công cụ làm việc của GĐ 2 khi dev đồng ý:** [gd2-nhap-luong.md](gd2-nhap-luong.md) (nay chỉ còn bản ghi kết quả) và [gd2-ghep-luong.mjs](gd2-ghep-luong.mjs) — cả hai xoá được.

## Tiến độ (2026-11-21): GĐ 3 xong cả 15 module; GĐ 4 ĐỦ 127 / 127 chức năng, cổng đóng đạt
- **Thứ tự đợt (A-14, SRS):** đợt 1 = MOD-01, MOD-02 (dev duyệt, A-65…A-67) · đợt 2 = MOD-03, MOD-04, MOD-11 · đợt 3 = MOD-06, MOD-08, MOD-05, MOD-07 · đợt 4 = MOD-10, MOD-12, MOD-13 · đợt 5 = MOD-09, MOD-14, MOD-15 — **đợt 2 đến 5 đã viết, CHỜ DEV DUYỆT** (Q-60…Q-71). MOD-16 hoãn (A-05).
- **GĐ 3 (bảng) — XONG:** 86 bảng (`sql-table/`), 50 enum, `verify.ps1 -App PMS` KHỚP (cột 1102, CHECK 359, chỉ mục 310, khoá ngoại 0). Commit: đợt 1 `495dc40`, 2 `133eb79`, 3 `a032918`, 4 `71990c6`, 5 `8593b7a`. MOD-05 và MOD-15 không có bảng riêng. Còn thiếu: `EventOutbox`, `EventInbox` chờ outbox của lõi (A-55); cột thiếu của `BatchOperation`, `BatchOperationItem`, `CommandRequest` (Q-65 điểm 2, Q-66, Q-68 điểm 3).
- **GĐ 4 (chức năng) — XONG:** **127 tệp**, 4172 quy tắc, 1158 điểm giao diện cần dev quyết, **20 chốt + 107 đề xuất** (A-65, A-66, A-69, A-71, A-73, A-75). `check-features` 0 lỗi, `check-flow-keys` 0 lỗi (80 key, 53 chức năng thuộc key + 74 xem / phụ trợ).
- **Quyết đã chốt:** nhật ký đổi giá trị từng trường = `adm.Log`, một dòng mỗi trường (A-67). **Đề xuất mặc định đang áp, CHỜ DEV duyệt (chưa phải quyết định):** cột cá nhân chỉ ghi "Tên trường: đã đổi" (Q-62 điểm 1, mở rộng ở Q-71 điểm 3 và Q-72 điểm 1); bí mật nhà cung cấp không vào nhật ký (Q-71 điểm 2); lọc lý do tự do (Q-72 điểm 2).
- **Còn mở, chờ dev:** Q-60…Q-71 (bảng, giao diện, điểm lệch của đợt 2 đến 5); **Q-65 điểm 1, Q-68 điểm 1, Q-71 điểm 1: dev quyết có SỬA tệp luồng không** (K43, K44, K45, K61, K63, K36, K56, K73, …); Q-05 (ẩn danh hoá, pháp chế); các OQ của SRS ở `open:` của 107 tệp `de-xuat`; danh sách đưa vào `/security-review` (Q-69, Q-71 điểm 2). Thư mục SRS `hms-pms/doc/` vẫn chưa được git theo dõi (repo công khai) — quyết trước khi push.
- **Đã làm sau GĐ 4 (2026-11-21):** soát chéo độc lập 127 tệp bằng `pt-agent-arch-reviewer` (A-76, A-77): 2 blocker + 43 major + 70 minor, đã sửa ~85 tệp, bộ kiểm vẫn 0 lỗi; mặc định ◐ chờ dev ở **Q-72, Q-73**.
- **Kế tiếp:** (1) dev duyệt đợt 2 đến 5 và Q-60…Q-73, quyết có sửa tệp luồng không (Q-65 đ1, Q-68 đ1, Q-71 đ1); (2) quyết K67 / `PrevHousekeepingStatus` (đổi DDL) và nơi giữ danh sách tham chiếu DC-12 (Q-73); (3) GĐ 5: `/plan-modules` chia module và viết prompt module khuôn v2; (4) đặt `flow.permissionSource` khi có mã controller; (5) hai việc nâng cấp lõi đã ghi nhớ — chuẩn agent `pt-agent-*` (16 agent bản 1.0.1, chưa commit ở lõi) và kiến trúc `_session` mới.

## Không đụng
- `_bmad/**` (chỉ ghi `_bmad/_pending/` khi cần `_bmad` đổi), lõi khung (`PTCore.*`, `platform/**`), CSDL thật.
