# Backlog — PartnerGroup

Việc vibe sắp làm và **đề xuất cho lõi** (không tự vá lõi — ghi ở đây + RULE-DEBT nếu là luật). Mỗi mục: mô tả · loại (VIBE/FIX/SPEC/LÕI) · lớp (BE/FE/spec).

`[→]` = việc theo dõi ở nơi khác: sổ của module chủ, hoặc nhóm đề nghị lõi ở [de-nghi-loi.md](../../../_plan/de-nghi-loi.md).

- [→] **NỢ BẢO MẬT lõi (A-84 vòng ba mục 6a)** — LÕI / BE: `GetAllFromHotelAsync` đọc BẤT KỲ khách sạn nguồn mà không kiểm vai trò ở khách sạn đó — hợp lệ giai đoạn 1 (D12… ⟶ chờ lõi: nhóm 11 ở `_contracts/_plan/de-nghi-loi.md`.
- [x] ~~GAP khung G1 — ô lọc Khách sạn ngoài cột~~ — HẾT HIỆU LỰC 2026-12-11: bỏ ô lọc (decisions #23).
- [→] **GAP khung G4 — khoá node `field` không có hint / note** — LÕI / FE: chú thích dưới ô tick «Nhóm OTA» và dải `g-note` chế độ chỉ đọc dựng tay (screens.yaml không có… ⟶ chờ lõi: nhóm 12 ở `_contracts/_plan/de-nghi-loi.md`.
- [→] **Phân trang đọc chéo ở CSDL** — VIBE / BE: `GetAllFromHotelAsync` không phân trang nên sắp + cắt trang trong bộ nhớ; chấp nhận vì vài nhóm mỗi khách sạn. Nếu một khách… ⟶ theo dõi ở sổ Partner, mục «máy chủ vẫn nhận hotelId» (nếu dev gỡ đọc chéo thì mục này hết).
- [ ] **Kiểm trên SQL Server thật + pipeline MVC thật + trình duyệt** — FIX: mới chạy SQLite in-memory (test dùng `INSTR` phân biệt hoa thường; production nhờ collation `Vietnamese_100_CI_AS`).
- [x] **Danh sách tham chiếu DC-12 (QP-5)** — SPEC: hàm đếm biết cứng năm tham chiếu; khi có bảng khác mang `PartnerGroupId` thì thêm MỘT khối ở `PartnerGroupService.CountReferencesAsync` + `PartnerGroupReferenceCounts`. ⟶ ĐÓNG 2026-12-27 (A-238 mục 3): vẫn khai tại chỗ nhưng nay có test canh `Architecture/CatalogReferenceColumnsTests.cs` — cột mới trỏ về danh mục mà quên khai thì test đỏ.
- [ ] **Module #19 Partner** — dùng NGUYÊN `Partner` / `IPartnerRepository` đã tạo ở chuỗi này (đừng tạo lại); ô chọn nhóm cho đối tác nạp qua API CÓ PHẠM VI, chỉ nhóm `Status = true` (R-03-01-11).
- [x] ~~FE: dùng «ô lọc phạm vi» + chế độ chỉ đọc chuẩn khi lõi có~~ — HẾT HIỆU LỰC 2026-12-11 (decisions #23).
- [→] **Thứ tự chuỗi có dấu khác nhau giữa hai chế độ đọc** — FIX / BE (chưa kiểm trên SQL Server thật): nhánh đọc chéo (`PartnerGroupService.SearchPagedAsync`) sắp CHUỖI… ⟶ theo dõi ở sổ Partner, mục «máy chủ vẫn nhận hotelId» (nếu dev gỡ đọc chéo thì mục này hết).
- [→] **Hàm lõi đọc chéo có Take(trần + 1)** — BE / lõi-ứng dụng (review A-140, minor): `PartnerGroupService.LoadCrossHotelAsync` chỉ xét trần `MaxCrossHotelRows` SAU khi… ⟶ theo dõi ở sổ Partner, mục «máy chủ vẫn nhận hotelId» (nếu dev gỡ đọc chéo thì mục này hết).
- [x] (2026-12-11) Màn không còn xem khách sạn khác nhưng máy chủ vẫn nhận `hotelId` (SearchPaged / Count / SearchHotels đọc chéo) — dev quyết giữ hay gỡ; gỡ thì đóng luôn các… ⟶ theo dõi ở sổ Partner, mục «máy chủ vẫn nhận hotelId» (một quyết định cho cả hai màn). ⟶ ĐÓNG 2026-12-28 (A-243, decisions #26: giữ, chỉ cho khách sạn người dùng có vai trò).
