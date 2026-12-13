# Logic đầy đủ của «Ca làm việc» (MOD-10)

> Tình trạng: 12/12/2026, đã gồm quyết định #47 (Đóng ngày phải đóng hết ca). Viết bằng lời nghiệp vụ để chủ sản phẩm đọc và quyết; chi tiết kỹ thuật ở `flow.md`, `api.yaml`, `model.yaml`, `_session/decisions.md` và các tệp `_architecture/features/F-10-01…09`.

## 0. Tóm tắt trong một đoạn

Mỗi nhân viên thu tiền mở **một ca** trước khi nhận tiền mặt và **đóng ca** khi hết phiên: đếm tiền thật, hệ thống so với số phải có và ghi chênh lệch. Giao dịch tiền mặt của khách (MOD-08) chỉ ghi được khi người ghi đang có ca mở. **Đóng ngày** chỉ làm được khi **mọi ca đã đóng** (mô hình OPERA); ai quên đóng thì quản lý đóng cưỡng bức. Sổ ca **hiển thị theo ngày hệ thống + giờ trong ngày**; giờ máy thật chỉ để làm nhật ký và so sánh nội bộ.

## 1. Khái niệm

| Khái niệm | Nghĩa |
|---|---|
| Ca | Một phiên của đúng **một người** (chủ ca) với tiền mặt của mình tại **một khách sạn**. Mỗi người tối đa **một ca chưa đóng** mỗi khách sạn (CSDL chặn cứng bằng chỉ mục duy nhất). |
| Trạng thái | **Mở** (đang làm) · **Đã đóng** (bất biến, không sửa được nữa) · **Chờ duyệt đóng** (chủ ca đã đếm nhưng chênh lệch vượt ngưỡng, chờ người thứ hai). |
| Tiền phải có trong két | Tiền đầu ca + thu tiền mặt − hoàn tiền mặt − nộp két − chi tiền mặt. Khoản đã huỷ không tính; khoản chi bị từ chối không tính; khoản chi chờ xác nhận **vẫn tính** (tiền đã ra khỏi két). |
| Chênh lệch | Số đếm thực tế − tiền phải có. Khác 0 thì bắt buộc nhập lý do. |
| Thu / hoàn | Tự lấy từ giao dịch thanh toán của khách có gắn ca này, loại tiền mặt thật. Không nhập tay. |
| Nộp két / Chi tiền mặt | Hai loại khoản **nhập tay** trong ca (xem mục 5). Chỉ để đối soát tiền của ca, không phải chứng từ kế toán, không vào doanh thu / chi phí. |

## 2. Quyền

Mỗi thao tác có quyền riêng, cấp theo vai trò ở SSO: xem danh sách / chi tiết · mở ca · đóng ca · rút yêu cầu đóng · duyệt · từ chối · đóng cưỡng bức · sửa «Tham số ca». Giai đoạn 1 luồng phẳng nên vai trò quản trị có tất cả quyền. Mọi lệnh và truy vấn đều bị khoá theo **một khách sạn** (khách sạn của vai trò đang chọn).

## 3. Mở ca

1. Người dùng chọn tiền đầu ca (ô tự điền bằng **số bàn giao**), có thể chọn **ca định nghĩa** (Sáng / Chiều / Đêm… do danh mục ca của khách sạn), nhập lý do khi cần.
2. **Chặn khi:** đã có ca chưa đóng của chính mình («Bạn đang có ca chưa đóng từ …»); hoặc khách sạn bật **CF-44 két chung** mà còn ca chưa đóng của người khác («Còn ca chưa đóng của … Khách sạn dùng một két chung …»); hoặc ca định nghĩa không cùng khách sạn / đã ngừng dùng; hoặc Đóng ngày đang giữ khoá (thử lại sau ít phút).
3. **Số bàn giao** = số đếm của ca đã đóng gần nhất — của chính người mở (CF-44 tắt) hoặc của cả khách sạn (CF-44 bật). Nếu tiền đầu ca nhập **khác** số bàn giao thì bắt buộc ghi lý do (không cần người duyệt). Chưa có ca nào đóng trước đó thì không có số bàn giao, không cần lý do.
4. Mở ca **không so ngày hệ thống** và không bao giờ báo lỗi «sai ngày». Máy chủ chỉ chép ngày hệ thống lúc mở vào ca để hiển thị.
5. Hai lệnh mở cùng lúc: chỉ một lệnh thành công.

**Sửa tiền đầu ca:** chỉ khi ca còn Mở; cập nhật số mới và ghi **một dòng lịch sử** (số cũ → số mới, lý do, giờ, ngày hệ thống). Lịch sử hiện ở báo cáo bàn giao.

## 4. Trong ca — giao dịch tiền mặt của khách (MOD-08)

- Ghi hoặc huỷ giao dịch **tiền mặt** cần ca đang Mở của người ghi. Chưa mở ca → «Bạn chưa mở ca». Ca đang Chờ duyệt đóng → bị chặn («Ca đang chờ duyệt đóng, chưa ghi được giao dịch tiền mặt»). Giao dịch không phải tiền mặt (chuyển khoản, doanh thu dịch vụ) không cần ca.
- Giao dịch được **gắn mã ca** của người ghi; dòng đảo dấu do huỷ gắn ca đang mở của người huỷ.
- Đến Đóng ngày, MOD-10 kiểm lại: tiền mặt không gắn ca → **Chặn**; gắn ca sai / của người khác → **Cảnh báo** (mục 9).

## 5. Trong ca — Nộp két và Chi tiền mặt

| Việc | Luật |
|---|---|
| Ai ghi | Chỉ chủ ca, vào ca đang Mở của mình. |
| Nộp két | Số tiền nguyên đồng ≥ 1; lý do bắt buộc; người nhận tùy chọn. Ghi thẳng, không hạn mức. |
| Chi tiền mặt | Số tiền + lý do. Nếu có **hạn mức CF-19** và số tiền **lớn hơn** hạn mức → trạng thái **Chờ xác nhận**; còn lại ghi thẳng. Không đặt CF-19 thì mọi khoản chi ghi thẳng. |
| Xác nhận / Từ chối | Chỉ **người thứ hai** (khác người chi), ghi chú bắt buộc. Từ chối thì khoản **không tính** vào tiền phải có (tiền đã ra mà quản lý không công nhận → hiện thành chênh lệch thiếu khi đóng ca). |
| Huỷ khoản | Chỉ chủ ca, ca đang Mở, lý do bắt buộc. Khoản **không bị xoá**, vẫn hiện kèm nhãn «Đã huỷ». Khoản bị từ chối không huỷ được. |
| Chặn đóng ca | Còn khoản chi **Chờ xác nhận** chưa huỷ → chưa đóng được ca. |

## 6. Đóng ca (một bước)

1. Chủ ca bấm **Đóng ca** → hộp nhập **số đếm thực tế**; hộp tự đọc phiếu: bảng phép tính (đầu ca · thu (n) · hoàn (n) · nộp két (n) · chi (n) → tiền phải có), dưới là ô đếm + chênh lệch tức thì. Bảng phép tính này cũng là khối **Tiền trong ca** của «Ca của tôi»; bấm một khoản mở hộp **Chi tiết tiền mặt trong ca** (bốn thẻ Thu / Hoàn / Nộp két / Chi, lọc theo cột, sắp, phân trang, tick đối chiếu trên màn) — cộng các dòng đúng bằng số tổng.
2. Bấm **Đóng ca** trong hộp là lời xác nhận (không có hộp xác nhận thứ hai).
3. Máy chủ **tính lại** tiền phải có. Nếu khác số người đó đang thấy (vừa có giao dịch mới) → báo, nạp lại số mới, chưa đóng.
4. Chênh lệch khác 0 → bắt buộc lý do.
5. So với **ngưỡng CF-05**:
   - Chưa đặt ngưỡng, hoặc |chênh lệch| ≤ ngưỡng → **đóng ngay** (ghi ngưỡng đã áp dụng lúc đó để đổi ngưỡng sau không làm ca cũ «sai»).
   - |chênh lệch| > ngưỡng → ca chuyển **Chờ duyệt đóng**, tạo yêu cầu; người thứ hai (khác chủ ca) **Duyệt** (ca → Đã đóng) hoặc **Từ chối** (ca → Mở lại). Chủ ca có thể **Rút yêu cầu**. Khi duyệt, máy chủ tính lại tiền phải có; nếu đã đổi thì không duyệt, yêu cầu giữ nguyên.
6. Đóng xong phát sự kiện **EV-14** (ca được đóng); hiện chưa có bên nhận.
7. Ca đã đóng **bất biến**.

> Hiện chưa đặt ngưỡng CF-05 nên **không ca nào cần duyệt**; tính năng duyệt nằm sẵn, bật bằng cách đặt ngưỡng.

## 7. Đóng cưỡng bức (quản lý)

- Dành cho **ca của người khác còn Mở** (quên đóng). Không đóng được ca của chính mình, không đóng được ca **Chờ duyệt**.
- Quản lý **đếm tiền thật**, nhập số đếm + lý do. Đóng ngay, **không cần ngưỡng, không cần người duyệt**; ca ghi loại «đóng cưỡng bức», người đóng, lý do.
- Còn khoản chi Chờ xác nhận → chưa đóng được (giống đóng thường).
- Đây là lối gỡ khi Đóng ngày bị chặn vì còn ca của người khác (mục 9).

## 8. «Tham số ca» (5 giá trị, theo khách sạn)

| Mã | Ý nghĩa | Mặc định khi chưa cấu hình |
|---|---|---|
| CF-05 | Ngưỡng chênh lệch cần người thứ hai duyệt | Không dùng ngưỡng |
| CF-19 | Hạn mức khoản chi cần người thứ hai xác nhận | Không dùng hạn mức |
| CF-20 | Số lần đếm lại tối đa — **ô đã ẩn** (đóng ca một bước, không còn «Xem chênh lệch»); giá trị cũ giữ nguyên, hiện không còn tác dụng | Không giới hạn |
| CF-44 | Dùng **một két chung** (số bàn giao theo cả khách sạn; chỉ một ca mở tại một thời điểm) | **Bật** (từ #49; trước đó Tắt) |
| CF-45 | Số giờ tối đa của một ca đang mở — **chỉ để nhắc** «Ca đã mở quá n giờ, hãy đóng ca» (không chặn gì) | 24 |

**Đã bỏ ở #47:** CF-24 «cho ca của người khác kéo qua đóng ngày». Lưu tham số: kiểm giá trị, chống ghi đè (người khác vừa đổi → báo tải lại), lưu y nguyên thì không ghi nhật ký, mỗi trường đổi một dòng nhật ký.

## 9. Đóng ngày — quy tắc mới (mô hình OPERA)

**Nguyên tắc:** hệ thống chưa sang ngày hệ thống tiếp theo khi **còn bất kỳ ca nào chưa đóng**. Không còn ca «kéo qua ngày mới», không còn mức Cảnh báo cho việc này, không còn điều kiện «quá 24 giờ».

Khi bấm Đóng ngày (hoặc xem trước), MOD-11 gọi năm kiểm của MOD-10, mỗi kiểm **luôn trả đúng một dòng kết quả**:

| Kiểm | Mã vướng | Mức | Khi nào |
|---|---|---|---|
| NA-08 | `CA_CON_MO` | **Chặn** | Còn ca đang Mở của **người khác**: «Còn ca đang mở của [tên] từ [ngày hệ thống + giờ]. Hãy đóng ca đó trước khi đóng ngày.» Ca Chờ duyệt đóng: «Ca của [tên] đang chờ duyệt đóng. Hãy duyệt hoặc từ chối yêu cầu trước khi đóng ngày.» |
| NA-14 | `CA_CUA_MINH_CON_MO` | **Chặn** | Còn ca đang Mở của **chính người bấm Đóng ngày**: «Bạn còn ca đang mở. Hãy đóng ca trước khi đóng ngày.» (Ca Chờ duyệt: nhờ quản lý duyệt hoặc rút yêu cầu.) (Mã cũ `CA_NGUOI_DONG_QUA_24H` đã đổi tên ở #48 vì không còn điều kiện 24 giờ.) |
| NA-11 | `TIEN_MAT_KHONG_CA` | Chặn | Có giao dịch tiền mặt của ngày vừa đóng **không gắn ca** (cần hỗ trợ kỹ thuật, không sửa trong ứng dụng). |
| NA-12 | `GIAO_DICH_GAN_CA_SAI` / `GIAO_DICH_KHAC_CHU_CA` | Cảnh báo (gắn ca sai: cần lý do) | Giao dịch gắn ca đã đóng trước giờ ghi hoặc ca khác khách sạn / giao dịch do người này ghi nhưng gắn ca người khác. |
| NA-13 | `CA_DONG_LECH_SO_LIEU` · `CA_THIEU_GIAI_TRINH` · `CA_GHI_SAU_DEM_DAU` | Cảnh báo (lệch số liệu: cần lý do) | Ca đóng trong ngày: số lưu khác số tính lại; chênh lệch thiếu lý do hoặc vượt ngưỡng mà thiếu người duyệt; có khoản ghi / huỷ sau lần đếm đầu. |

- **Chặn** = không đóng ngày được cho tới khi gỡ; **Cảnh báo** = đọc, xác nhận (có khi cần lý do) rồi tiếp tục.
- Mỗi vướng có **lối sửa** dẫn thẳng tới ca (đóng ca / duyệt / đóng cưỡng bức).
- Vận hành ban đêm: **người đóng ngày tự đóng ca của mình trước**; ca người khác bỏ quên → quản lý **đóng cưỡng bức** → rồi Đóng ngày.
- Đóng ngày xong, MOD-10 nhận sự kiện **EV-10** và ghi một **mốc đóng ngày** (`ShiftDayCut`, chỉ ghi thêm, không sửa ca). Báo cáo bàn giao dùng mốc này để chia giao dịch theo ngày.
- MOD-11 **không đổi mã**: nó vẫn chỉ nhận mức của vướng.

## 10. Mở lại ngày và Sửa ngày hệ thống

| Thao tác | Kiểm | Mức |
|---|---|---|
| Mở lại ngày | Chưa nhận sự kiện đóng ngày nào | Cảnh báo (`CA_CHUA_NHAN_SU_KIEN`, lệch lúc nâng cấp) |
| | Mốc mới nhất đã là «mở lại» | Chặn (không có ngày đã đóng để mở lại) |
| | Có ca **mở sau** thời điểm đóng ngày | Chặn (`CA_SAU_DONG_NGAY`) |
| Sửa ngày hệ thống | Có ca mở hoặc đóng từ ngày bắt đầu sửa | Chặn (`CA_TU_NGAY_SUA`) |

Ca mở **trước** thời điểm đóng ngày không tính (với quy tắc mới, lúc đóng ngày không còn ca nào đang mở nên gần như không phát sinh).

## 11. Ngày hệ thống và giờ thật

| | Hiển thị cho người dùng | Dùng để so / chặn / nhật ký |
|---|---|---|
| Quy tắc | **Ngày hệ thống + giờ trong ngày** (ví dụ 01/12/2026 15:38) | **Giờ máy thật** |
| Chép ngày hệ thống từ VW-01 | Lúc **mở ca**, **đóng ca**, **gửi / quyết định / rút yêu cầu đóng**, **sửa tiền đầu ca**, **lần đếm đầu**, **ghi khoản nộp két / chi**, **xác nhận / từ chối / huỷ khoản** (cột `date` riêng, để trống nếu khách sạn chưa có ngày hệ thống) | — |
| Ca / dòng cũ chưa có ngày hệ thống | Hiện giờ thật | — |
| Giờ thật giữ lại | Rê chuột (chú thích) | `OpenedAt`, `ClosedAt`, `CreatedDate`, nhật ký thao tác; mốc «ghi sau lần đếm đầu» |
| Danh sách «Tất cả ca» | Khoảng ngày mặc định 6 ngày kết thúc ở ngày hệ thống; tự đặt lại khi ngày hệ thống tải xong / đổi | Sắp theo giờ mở thật |

Mở ca **không bao giờ** bị chặn vì ngày hệ thống.

## 12. Màn hình

- **Ca của tôi:** nút Mở ca / khối «Tiền trong ca» (luôn hiện, có chi tiết) / nút lớn «Đóng ca» kèm ba bước hướng dẫn / bảng khoản nộp két – chi / khối chờ duyệt. Chưa mở ca thì hiện hộp mời mở ca.
- **Tất cả ca:** danh sách một dòng một ca (mở / đóng theo ngày hệ thống + giờ, chủ ca, trạng thái, nhãn «Ca đã mở quá n giờ»); lọc theo cột và bộ lọc nâng cao; chip «Chưa đóng»; cuộn trong khung, cột cố định. Từ đây mở **báo cáo bàn giao ca**.
- **Chờ duyệt:** danh sách yêu cầu đóng ca chờ người thứ hai, xem chi tiết, Duyệt / Từ chối.
- **Khoản nộp két / chi:** danh sách + «Chi chờ xác nhận» (người thứ hai xác nhận / từ chối).
- **Tham số ca:** hộp 5 giá trị (mục 8). **Danh mục ca:** thêm / sửa / ngừng dùng ca định nghĩa (không xoá; chỉ để gợi ý khi mở ca, không ràng buộc giờ).

**Báo cáo bàn giao ca** (xem và in bằng trình duyệt, không xuất Excel): sáu khối — tiêu đề · tiền mặt (đầu ca, thu, chi, nộp két, chi tiền mặt, kỳ vọng, đếm, chênh lệch, người duyệt / đóng cưỡng bức) · tổng hợp theo phương thức thanh toán · theo ngày kinh doanh kèm mốc đóng ngày · bốn phần nộp két / chi / sửa tiền đầu ca / giao dịch đảo dấu · chữ ký (người giao ca in sẵn tên, người nhận ca để trống ký tay). Ca chưa đóng in là «bản tạm».

## 13. Chống sai sót kỹ thuật

- Mọi lệnh ghi mang **mã yêu cầu** (`RequestId`): gửi lại cùng mã không ghi lần hai; kết quả cũ được trả lại.
- Mọi lệnh ghi lấy **khoá chia sẻ ngày hệ thống** rồi khoá **dòng ca**; Đóng ngày đang chạy thì lệnh chờ, quá hạn báo «Hệ thống đang đóng ngày, thử lại sau ít phút».
- Mọi lệnh ghi có **nhật ký** (trước / sau) cùng giao dịch với dữ liệu; lõi từ chối ghi nhật ký thì lùi cả lệnh.
- Trạng thái đổi giữa chừng (ví dụ ca vừa bị người khác đóng) → báo «đã đổi, tải lại», không ghi gì.

## 14. Kịch bản thực tế

| Tình huống | Kết quả |
|---|---|
| Hai lễ tân A (ca sáng) và B (ca chiều) cùng khách sạn, đã TẮT két chung (CF-44 mặc định BẬT, nên mặc định chỉ một người giữ két) | Mỗi người có một ca riêng cùng lúc; mỗi người đếm tiền của mình. |
| A quên đóng ca, hết ngày, B bấm Đóng ngày | B bị **chặn** (NA-08, cả NA-14 nếu B còn ca của mình). B đóng ca của mình, quản lý **đóng cưỡng bức** ca của A, rồi Đóng ngày. |
| Kiểm toán đêm làm sau nửa đêm, ngày hệ thống vẫn là hôm qua | Ca và khoản vẫn hiện ngày hệ thống (hôm qua) + giờ thật; sau khi Đóng ngày, ca mới mở hiện ngày hệ thống mới. |
| Chênh lệch −50.000, chưa đặt ngưỡng | Nhập lý do rồi **đóng ngay**; báo cáo ghi chênh lệch và lý do; Đóng ngày chỉ nhắc nếu thiếu giải trình. |
| Chênh lệch −500.000, ngưỡng 100.000 | Ca → Chờ duyệt; B duyệt thì đóng; B từ chối thì ca mở lại cho A đếm lại. |
| Chi 2.000.000, hạn mức 1.000.000 | Khoản ở trạng thái Chờ xác nhận; quản lý khác xác nhận / từ chối; trong lúc chờ **không đóng ca được**. |
| Giao dịch thu tiền mặt nhưng lễ tân chưa mở ca | Bị chặn «Bạn chưa mở ca»; mở ca rồi ghi lại. |

## 15. Điểm còn chưa làm hoặc chờ quyết định

- «Bộ lọc nâng cao» theo thời điểm mở / đóng vẫn theo **giờ thật**; sắp xếp danh sách theo giờ mở thật.
- Một số câu chữ do máy chủ sinh có giờ (ví dụ «Bạn đang có ca chưa đóng từ …», chặn két chung) vẫn dùng giờ thật; khoảng lệch thực tế chỉ vài giờ nên chưa đổi.
- Cột `AllowOtherShiftCarryOver` (CF-24) và CF-20 còn trong bảng nhưng không còn tác dụng; có thể dọn ở một đợt SQL sau.
- Chưa có **tự đóng ca** khi Đóng ngày (như tuỳ chọn auto-close của OPERA).
- Báo cáo bàn giao hiện **ẩn tiền mặt** với chủ ca của ca chưa đóng (đếm mù theo A-108) — đã ghi backlog.
- Câu hỏi cũ chờ quyết: cỡ trang 50 hay 20; thêm ô lọc nâng cao; sắp ca chưa đóng lên đầu; xác nhận lần hai sau hộp «Đóng ca».
