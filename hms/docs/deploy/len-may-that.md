# Đưa PMS lên máy chủ thật

Dành cho người cài đặt và vận hành. Trang này đi từ máy trống tới khách sạn đầu tiên đăng nhập được, rồi tới cách nâng bản, sao lưu và lùi bản. Chạy thử ở máy dev thì xem [chay-thu-pms.md](chay-thu-pms.md).

**Mức kiểm chứng (27/12/2026):**
- Mục 2 (CSDL nghiệp vụ) đã cài thử từ đầu trên SQL Server LocalDB: 16 script đều chạy sạch, lược đồ sau cài trùng CSDL dev.
- Các script SSO ở mục 3 đã chạy thử trên một CSDL SSO trống: 82 trên 83 tệp chạy sạch, chỉ `sso-097` dừng đúng như mô tả ở mục đó.
- Lệnh sinh và nạp cặp khoá ở mục 4, và kịch bản sao lưu, phục hồi ở mục 6 đã chạy thử.
- Mục 5 đã đi trọn bằng API thật trên một CSDL vừa cài (bộ kiểm `hms-pms/scripts/e2e`): tạo khách sạn, đặt phòng, nhận phòng, thu tiền, đóng ca, Đóng ngày, trả phòng, hoá đơn nháp; kèm các ca hai người cùng thao tác (cùng mở ca, cùng bán phòng cuối, ghi tiền đúng lúc Đóng ngày).
- Các phần còn lại viết từ mã và tài liệu, chưa chạy thử trên máy chủ thật. Lần cài đầu tiên nên làm trên một máy thử trước.

## 0. Phải chốt trước khi cài

| Việc | Vì sao phải chốt trước |
|---|---|
| Tên miền của giao diện, API và SSO | Giao diện đang để địa chỉ giữ chỗ `https://api.pms.invalid`; chưa thay thì bản phát hành không gọi được máy chủ |
| API có đứng sau Gateway không | Gateway nằm ở lõi (`0.Core/src/Services/Gateway`) và chưa có tuyến cho PMS |
| Nhà cung cấp hoá đơn điện tử, mẫu tệp của cổng khai báo lưu trú | Bản hiện tại chỉ có bộ giả lập cho cả hai: **chưa phát hành được hoá đơn thật và chưa nộp được tệp khai báo thật** |
| Ai giữ vai trò nào | Script `sso-143` tạo sẵn sáu vai trò: Lễ tân, Thu ngân, Kế toán, Quản lý, Buồng phòng, Kho. Cấp «Quản trị viên» cho mọi người thì ai cũng huỷ được giao dịch và mở lại được ngày đã đóng. Từng vai trò làm được gì: `hms-pms/_contracts/_plan/vai-tro-mau.md` |

## 1. Máy chủ

1. SQL Server và .NET 10 (gói chạy ASP.NET Core).
2. **Múi giờ UTC+7.** Container thì đặt `TZ=Asia/Ho_Chi_Minh`. Sai múi giờ là lệch giờ nhận / trả phòng, ca và Đóng ngày; API in `[CẢNH BÁO CẤU HÌNH] Múi giờ máy chủ…` lúc khởi động khi lệch.
3. **API PMS chạy đúng MỘT tiến trình.** Bản xem trước Đóng ngày, tệp tạm khi nhập khách và các việc nền đều nằm trong tiến trình hoặc trên đĩa của máy đó. Chạy hai bản sau bộ cân tải sẽ báo «hết hạn», mất tệp vừa tải lên và chạy việc nền hai lần.
   - IIS: `Maximum Worker Processes = 1`, tắt chồng tiến trình khi khởi động lại (`Disable Overlapped Recycle = True`).
   - IIS mặc định tự tắt ứng dụng khi không ai dùng, và các việc nền (nhắc khách, gửi lại tin lỗi, đối soát kênh bán) ngừng theo. Đặt application pool `Start Mode = AlwaysRunning`, `Idle Time-out = 0`, và site `Preload Enabled = True`.
4. API chỉ nghe ở địa chỉ nội bộ; tường lửa chỉ cho Gateway hoặc máy chủ web gọi vào.

## 2. CSDL nghiệp vụ (cài mới)

Mọi script chạy bằng:

```
sqlcmd -S <máy> -d <CSDL> -E -b -I -f 65001 -i <tệp>
```

`-f 65001` là bắt buộc vì script có tiếng Việt. Nếu sqlcmd báo lỗi chứng chỉ vì máy chủ SQL dùng chứng chỉ tự ký thì thêm `-C`.

Hầu hết script có hai dòng khai báo phải sửa: `@ConfirmDb` = đúng tên CSDL, `@DryRun` = 1 để chạy thử, xong đặt 0 để chạy thật. `schema.current.sql` và `kiem-thieu-script.sql` không có hai dòng này.

Tạo CSDL với bảng mã so sánh `Vietnamese_100_CI_AS`:

```sql
CREATE DATABASE [<CSDL>] COLLATE Vietnamese_100_CI_AS;
```

Tạo tài khoản chỉ đọc cho «Tạo báo cáo» ở mức máy chủ. Mật khẩu do người cài chọn, không ghi vào script hay git:

```sql
CREATE LOGIN [hms_report_reader] WITH PASSWORD = N'<mật khẩu mạnh>', CHECK_POLICY = ON, CHECK_EXPIRATION = OFF;
```

Rồi chạy **đúng thứ tự** sau. «PMS» là thư mục `hms-pms`, «lõi» là `0.Core/src/Core/scripts/sql`.

| # | Script | Ở đâu |
|---|---|---|
| 1 | `_contracts/_architecture/sql/schema.current.sql` — 94 bảng nghiệp vụ | PMS |
| 2 | `scripts/sql/2026-11-20_adm-tables-for-app-db.sql` — bảng người dùng, quyền, nhật ký | PMS |
| 3 | `2026-11-28_phan-he-va-bo-loc.sql` | lõi |
| 4 | `2026-11-28_userroledepartment-roleid-index.sql` | lõi |
| 5 | `2026-11-29_roleactioncustom-userportal-roleid-index.sql` | lõi |
| 6 | `2026-12-19_region.sql` | lõi |
| 7 | `2026-12-20_report-center.sql` | lõi |
| 8 | `2026-12-21_report-authoring.sql` | lõi |
| 9 | `2026-12-21_report-parameter-library.sql` | lõi |
| 10 | `2026-12-22_report-layout.sql` | lõi |
| 11 | `2026-12-23_report-dataset-columns.sql` | lõi |
| 12 | `scripts/sql/2026-12-21_report-reader.sql` | PMS |
| 13 | `scripts/sql/2026-12-21_report-views.sql` | PMS |
| 14 | `scripts/sql/2026-12-20_report-center-seed.sql` | PMS |
| 15 | `scripts/sql/2026-12-28_report-center-seed-bo-sung.sql` | PMS |
| 16 | `scripts/sql/2026-12-22_report-parameter-library-pms.sql` | PMS |
| 17 | `scripts/sql/kiem-thieu-script.sql` với `@GhiSoCaiMoi = 1`, chạy MỘT lần | PMS |

Bước 3 đến 5 dễ bị bỏ sót: thiếu chúng thì không script nào báo lỗi, nhưng CSDL thiếu 7 bảng của lõi. Bước 17 ghi vào sổ các script đã gộp sẵn trong bước 1, để lần nâng bản sau biết còn thiếu gì. Đạt khi in «ĐỦ».

**Không** chạy cả thư mục `scripts/sql` theo thứ tự tên. Thư mục đó có script chỉ dành cho máy dev (nạp giá bịa cho mọi khách sạn) và script đã hết hiệu lực. Mỗi tệp dùng khi nào được ghi ở `hms-pms/scripts/sql/install-order.json`.

## 3. Máy chủ SSO

Máy chủ SSO phải cài xong trước theo tài liệu của lõi. Sao lưu CSDL SSO trước khi bắt đầu phần này.

1. Ở màn «Phần mềm» của SSO, tạo phần mềm mã `hms` và điền «Tên miền được phép». Số Id mà SSO cấp là giá trị của `Deployment__AppId` ở mục 4.
2. Sinh một cặp khoá RSA để PMS ký yêu cầu đăng nhập. Khoá công khai khai trong `.env` **của SSO**, khối `SsoProvider__BootstrapClients__<n>__…` (mã client, `AppCode=hms`, địa chỉ quay về, khoá công khai; tệp mẫu của SSO có ví dụ). Khoá riêng điền ở `.env` của PMS. Khởi động lại SSO.
3. Chạy các script SSO của PMS trên CSDL **của SSO**: mọi tệp có số `sso-NNN` trong `install-order.json`, cả loại `sso-register` lẫn `sso-grant`, **theo số tăng dần, chung một dãy**. Không dồn các tệp cấp quyền xuống cuối: sso-097 cần đơn vị do sso-065 tạo, và sso-065 chạy sau cùng thì cấp luôn quyền quản trị hệ thống cho quản trị khách sạn. Script đã có trong sổ `adm.SchemaVersion` của SSO thì không chạy lại.
4. Ở màn Vai trò, cấp nốt quyền cho «Quản trị viên». Trên SSO mới, chạy hết các script thì vai trò này mới có 59 trên 302 quyền; không cấp nốt thì phần lớn màn hình không mở được.
5. Ở màn Người dùng, gán từng người vào một trong sáu vai trò mẫu ở đúng khách sạn của họ. Vai trò đã có sẵn ở mọi khách sạn có «Quản trị viên» lúc chạy `sso-143`; khách sạn thêm sau thì gắn vai trò ở màn Đơn vị trước.

Hai script phải đọc trước khi chạy:

| Script | Điều phải biết |
|---|---|
| `sso-065` | Sửa `@AdminUserName` thành tài khoản quản trị đã có ở SSO; không có thì script dừng. Script tạo ba đơn vị: `HO` «Văn phòng công ty», `KS01` «Khách sạn mẫu 1», `KS02` «Khách sạn mẫu 2». Đổi tên `KS01` thành khách sạn thật, ngừng dùng `KS02` nếu không cần |
| `sso-097` | Sao chép vùng trình đơn «Hệ thống» từ một phần mềm khác đã có ở SSO (`@SourceAppCode`, mặc định `a06-nvkt`). SSO mới chưa có phần mềm nào như vậy thì script dừng với mã 52270 hoặc 52271. Khi đó bỏ qua nó và chạy tiếp: PMS chỉ thiếu trình đơn của các màn cấu hình hệ thống, giám sát và nhật ký |

## 4. Cấu hình API (`.env` cạnh API)

Chép `BE/App.Api.PMS/.env.example` thành `.env` rồi điền. Tệp mẫu viết cho **máy dev**. Các khoá dưới đây phải đổi ở máy thật; khoá có dấu * không có trong tệp mẫu, phải tự thêm dòng.

| Khoá | Giá trị ở máy thật | Nếu quên |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` | **Máy thật chạy ở chế độ dev: các chốt an toàn chỉ cảnh báo chứ không dừng** |
| `ConnectionStrings__OperationalConnection` | CSDL nghiệp vụ đã cài ở mục 2 | API không khởi động |
| `ApiSettings__TokenKey` · `BaseSettings__EncryptionKey` | chuỗi ngẫu nhiên, từ 32 ký tự, hai giá trị khác nhau | API không khởi động |
| `Crypto__Admin__PrivateKey` | khoá riêng của cặp khoá ở dưới | API không khởi động, hoặc giao diện bị trả lỗi 400 ở mọi yêu cầu |
| `Crypto__PartnerKeyEncryptionKey` | 32 byte ngẫu nhiên, dạng Base64 | Không lưu được cấu hình nhà cung cấp hoá đơn |
| `Crypto__RepoDefaultKeyPolicy` * | `Strict` | API vẫn chạy khi còn dùng khoá RSA mặc định của kho mã |
| `ApiSettings__UseCors` · `ApiSettings__PublicWebUrl` | tên miền của giao diện | API không khởi động nếu còn `localhost` |
| `ASPNETCORE_URLS` | địa chỉ nội bộ mà API nghe; chạy sau IIS thì bỏ dòng này | Người dùng không vào được |
| `Deployment__AppId` và nhóm `Deployment__SsoClient__…` | theo mục 3; các địa chỉ phải trùng từng ký tự với SSO | Không đăng nhập được |
| `AuthorizeSettings__OtpSettings__DeliveryMode` · `AuthorizeSettings__OtpSettings__TwoFactorIssuer` | `Live` · tên khách sạn hoặc công ty | API không khởi động nếu còn `Fake` |
| `FileServer__BaseUrl` · `FileServer__InternalToken` | địa chỉ và mật khẩu của File API | Không lưu được logo, ảnh, tệp đính kèm |
| `Pms__HotelLink__UserName` · `Pms__HotelLink__Password` · `Pms__HotelLink__PublicBaseUrl` | chỉ khi bán qua Hotel Link, xem mục 5b | Không khách sạn nào bật được công tắc Hotel Link |
| `Reporting__BaseUrl` · `Reporting__Token` | địa chỉ và khoá của Report Service | Không in được báo cáo PDF |
| `ConnectionStrings__ReportReader` | tài khoản `hms_report_reader` | «Tạo báo cáo» bị tắt |
| `Security__HttpsMode` * | `Require` | Cookie và chuyển hướng không ép HTTPS |
| `Security__ForwardedHeaders__Enabled` * · `Security__ForwardedHeaders__KnownProxies__0` * | `true` · địa chỉ IP của Gateway | Mọi người dùng bị coi là chung một địa chỉ, dùng chung hạn mức truy cập; nhật ký an ninh ghi sai IP |
| `Logging__LogLevel__Default` * | `Information` | Nhật ký phình nhanh, ghi chi tiết mức gỡ lỗi |
| `LogStorage__Root` · `DataProtection__KeysPath` * | thư mục ngoài thư mục cài đặt | Thay thư mục khi nâng bản là mất nhật ký và mọi người bị đăng xuất |
| Các khoá `Pms__…`, `Declaration__…`, `Reservation__…` ở cuối tệp mẫu | xem giải thích tại chỗ | Thông báo cho khách chỉ gửi giả lập mà vẫn ghi «đã gửi»; các việc nền không chạy |

**Cặp khoá giữa giao diện và API.** Khoá có sẵn trong kho mã thì ai có mã nguồn cũng đọc được, nên mỗi nơi cài phải tự sinh cặp riêng:

```
openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:3072 -out hms-api.pem
openssl pkcs8 -topk8 -nocrypt -in hms-api.pem -outform DER | openssl base64 -A
openssl pkey -in hms-api.pem -pubout -outform DER | openssl base64 -A
```

Dòng thứ hai in khoá riêng, điền vào `Crypto__Admin__PrivateKey`. Dòng thứ ba in khoá công khai (564 ký tự), dùng khi dựng giao diện. Cất `hms-api.pem` cùng chỗ với `.env`, không đưa vào git.

**Dựng giao diện**, trong thư mục `hms-pms/FE`:

1. Điền địa chỉ thật ở `src/environments/environment.prod.ts`, thêm địa chỉ SSO vào `cspExtraConnectSrc`.
2. Đặt biến môi trường `CRYPTO_BOOTSTRAP_PUBLIC_KEY_SPKI_B64` bằng khoá công khai, chạy `npm run crypto:set-key`.
3. Dựng bằng `npm run build:obf`, rồi kiểm bằng `npm run verify:dist`.

## 5. Khách sạn đầu tiên

1. Ở SSO, dùng đơn vị `KS01` đã đổi tên (mục 3) hoặc tạo đơn vị mới, gán người dùng, đợi đồng bộ (mặc định 5 phút).
2. Đăng nhập PMS, thêm khách sạn trỏ tới đơn vị đó. Phần mềm tự nạp danh mục chuẩn và ngày hệ thống; không cần script nào.
3. Khai loại phòng, phòng, giá, thuế phí. Nếu dùng hoá đơn điện tử: vào «Hoá đơn điện tử → Ánh xạ mức thuế», bấm «Thêm ba mức phổ biến»; thiếu bước này thì mọi hoá đơn nháp đều bị chặn.
4. Chạy thử một vòng trước khi giao: đặt phòng, nhận phòng, ghi dịch vụ, mở ca, thu tiền, trả phòng, đóng ca, Đóng ngày. Xong thì huỷ đơn thử.

## 5b. Nối kênh bán Hotel Link (nếu dùng)

**Trước khi bật, dừng phần mềm cũ.** Hai phần mềm cùng chạy cho một khách sạn thì cùng báo nhận đơn và cùng ghi số phòng trống, đơn sẽ mất hoặc bán trùng phòng. Chuyển từng khách sạn một.

1. Nâng bản từ bản chưa có kênh bán: chạy `2026-12-30_channel-tables.sql` trên CSDL nghiệp vụ, rồi `2026-12-30_sso-149_channel.sql` và `2026-12-30_sso-150_channel-cap-quyen.sql` trên CSDL SSO. Cài mới thì sáu bảng đã nằm trong `schema.current.sql`. Script `sso-150` chỉ cấp quyền cho «Quản trị viên»; muốn lễ tân hay quản lý xem đơn kênh thì cấp thêm ở màn Vai trò.
2. Ở `.env` của API, khai `Pms__HotelLink__UserName` và `Pms__HotelLink__Password` do Hotel Link cấp (một cặp cho cả hệ thống), và `Pms__HotelLink__PublicBaseUrl` là địa chỉ `https` mà bên ngoài gọi vào được. Khởi động lại API.
3. Máy chủ phải gọi ra được `https://api.hotellinksolutions.com`. Việc kéo đơn mỗi phút là việc nền, nên IIS phải đặt `AlwaysRunning` như mục 1.
4. Gateway hoặc IIS ở phía trước **không ghi đường dẫn webhook vào nhật ký truy cập**: đường dẫn đó chứa mã bí mật của khách sạn. Nhật ký của API đã tự che.
5. Trong PMS, với những đơn đang có trên Hotel Link mà lễ tân đã nhập tay: mở đặt phòng, điền mã đơn Hotel Link vào ô «Mã OTA». Bỏ qua bước này thì lần kéo đầu tiên tạo thêm một đặt phòng cho cùng khách.
6. Vào «Khách sạn và phòng → Cấu hình Hotel Link»: nhập mã khách sạn và khoá, bấm kiểm tra kết nối, ghép loại phòng, chọn đối tác và nguồn đặt mặc định, bật công tắc ở chế độ **Chạy thử**. Chạy thử chỉ đọc: không tạo đặt phòng, không báo nhận, không đẩy số phòng.
7. Xem màn «Đơn từ Hotel Link» một ngày. Loại phòng, giá và ngày đều đúng thì chuyển sang **Chạy thật**, rồi mở «Đồng bộ phòng trống», bấm «Đọc từ Hotel Link» và so hai số trước khi đẩy lần đầu.

Phần mềm chỉ đẩy số phòng trống. Giá và đóng bán vẫn sửa trên trang của Hotel Link.

## 6. Sao lưu và khôi phục

Sổ tiền chỉ ghi thêm và không có bản giấy thay thế: mất CSDL là mất chứng từ. Mức áp dụng, đã chốt ngày 27/12/2026 (A-237):

| Việc | Mức áp dụng |
|---|---|
| Chế độ khôi phục của CSDL nghiệp vụ | `FULL` |
| Sao lưu đầy đủ | mỗi ngày một lần, ngoài giờ Đóng ngày |
| Sao lưu nhật ký giao dịch | mỗi 15 phút (mất tối đa 15 phút dữ liệu) |
| Nơi cất | một bản ở máy khác, giữ ít nhất 30 ngày |
| Cùng lịch với CSDL nghiệp vụ | CSDL của SSO, kho tệp, tệp `.env` và thư mục `DataProtection__KeysPath` |
| Thử khôi phục | ra một CSDL tạm trước ngày chạy thật, rồi mỗi quý một lần; ghi lại thời gian mất bao lâu |

**Kịch bản có sẵn:** `hms/scripts/backup/pms-backup.ps1` làm phần CSDL trong bảng trên. Đặt ba việc trong Task Scheduler, chạy bằng một tài khoản Windows có quyền sao lưu trên SQL Server:

```
powershell -NoProfile -ExecutionPolicy Bypass -File pms-backup.ps1 -Mode Full -Database "<CSDL nghiệp vụ>,<CSDL SSO>" -Path D:\SaoLuu -CopyTo \\<máy khác>\SaoLuuPMS
powershell -NoProfile -ExecutionPolicy Bypass -File pms-backup.ps1 -Mode Log -Database "<CSDL nghiệp vụ>,<CSDL SSO>" -Path D:\SaoLuu -CopyTo \\<máy khác>\SaoLuuPMS
powershell -NoProfile -ExecutionPolicy Bypass -File pms-backup.ps1 -Mode RestoreTest -Database "<CSDL nghiệp vụ>" -Path D:\SaoLuu
```

- Lịch: `Full` mỗi đêm, `Log` mỗi 15 phút, `RestoreTest` mỗi quý. Cả hai CSDL phải ở chế độ khôi phục `FULL` trước lần `Full` đầu tiên, nếu không `Log` báo lỗi.
- Tài khoản chạy dịch vụ SQL Server phải ghi được vào `-Path`.
- Bản quá 30 ngày được tự dọn ở cả hai nơi; bản đầy đủ gần nhất trước mốc 30 ngày vẫn được giữ, vì các bản nhật ký sau nó cần nó.
- `RestoreTest` phục hồi ra một CSDL tạm, kiểm lỗi, in thời gian mất bao lâu rồi xoá CSDL tạm đó. Máy cần đủ chỗ trống bằng một bản CSDL nữa.
- Có lỗi thì lệnh trả mã 1. Bật cảnh báo khi việc trong Task Scheduler thất bại; sao lưu hỏng mà không ai biết thì cũng như không sao lưu.
- Kho tệp, `.env` và thư mục khoá đăng nhập **không** nằm trong kịch bản này, phải chép riêng.

**Tệp `.env` phải cất cùng bản sao lưu nhưng ở nơi riêng, có khoá.** Khôi phục CSDL sang máy mới mà thiếu đúng `Crypto__PartnerKeyEncryptionKey` thì mọi bí mật đã lưu (cấu hình nhà cung cấp hoá đơn, nguồn tra cứu mã số thuế, dịch vụ gửi tin) không đọc được, phải nhập lại.

**Đổi khoá mã hoá này:**

1. Đặt khoá đang dùng vào `Crypto__PartnerPreviousKeyEncryptionKey`, đặt khoá mới vào `Crypto__PartnerKeyEncryptionKey`, khởi động lại API. Dữ liệu cũ vẫn đọc được nhờ khoá cũ.
2. Mỗi bí mật chỉ chuyển sang khoá mới khi được nhập lại và lưu. Phải lưu lại đủ: cấu hình nhà cung cấp hoá đơn, nguồn tra cứu mã số thuế, «Quản lý dịch vụ gửi tin», khoá của đối tác API, mã xác thực hai lớp của người dùng (nếu PMS tự giữ).
3. **Chỉ bỏ khoá cũ khi chắc đã lưu lại hết.** Để lại thì phần mềm vẫn chạy bình thường; bỏ sớm thì các bí mật chưa lưu lại không đọc được nữa.

## 7. Nâng bản

1. Sao lưu CSDL nghiệp vụ và CSDL SSO; chép lại thư mục API và giao diện đang chạy.
2. Chạy `scripts/sql/kiem-thieu-script.sql` của bản MỚI trên CSDL nghiệp vụ (chỉ đọc). Mỗi dòng «THIẾU» là một script phải chạy trước khi bật API mới: ở chế độ `Production`, API từ chối khởi động khi còn thiếu và in tên các script đó. Nếu lược đồ đã đủ mà chỉ sổ thiếu dòng thì tạm đặt `Pms__SchemaCheck__Mode=Warn`. Script này chỉ canh các tệp của PMS; script của lõi xem `0.Core/upgrade/<dòng bản>/README.md`.
3. So `.env` với `.env.example` mới, chuẩn bị các khoá còn thiếu.
4. **Dừng API.** Có script đổi hoặc bỏ cột; API cũ còn chạy thì lỗi giữa chừng.
5. Chạy các script còn thiếu trên CSDL nghiệp vụ, rồi các script `sso-…` mới trên CSDL SSO. Script SSO nào ở đầu tệp ghi phải chạy sau khi triển khai bản mới (loại dọn quyền cũ: sso-131, 138, 139) thì để sau bước 6.
6. Thay thư mục API và giao diện, cập nhật `.env`, bật lại, đăng nhập và mở các màn chính.

## 8. Lùi bản

- Trả lại thư mục API và giao diện cũ. Phần lớn script chỉ thêm cột hoặc nới ràng buộc nên bản cũ vẫn chạy được trên CSDL mới.
- Ngoại lệ: ba script ngày 27/11, 28/11 và 29/11 (`mod01-danh-muc-theo-khach-san`, `einvoice-ma-hoa-khoa-nha-cung-cap`, `thong-bao-mau-quy-tac-theo-khach-san`) đổi hoặc bỏ cột. Đã chạy một trong ba thì lùi bản phải kèm khôi phục CSDL.
- Đã chạy script dọn quyền ở SSO (sso-131, 138, 139) thì bản cũ mất vài chức năng: khôi phục cả CSDL SSO, hoặc đăng ký và cấp lại các quyền đó.
- Khôi phục CSDL là mất dữ liệu ghi sau lúc sao lưu. Chỉ làm khi người phụ trách khách sạn đồng ý, và phải nhập lại chứng từ phát sinh.
