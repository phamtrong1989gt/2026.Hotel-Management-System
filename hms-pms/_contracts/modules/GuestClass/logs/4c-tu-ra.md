# 4c — tự rà theo `so-sai-sot.md` (GuestClass, 2026-11-21)

Điều phối rà từng dòng của `_bmad/custom/templates/gen-module/so-sai-sot.md` (23 dòng). Lệnh chạy ở thư mục LÕI trừ khi ghi khác.

| # | Kết quả | Lệnh / lý do |
|---|---|---|
| 1 | ✅ | Điểm kẹt khung chỉ ghi `_pending` sau khi điều phối ĐỌC mã lõi (`EntityBaseRepository.cs:108-111`, `base-main-module.component.ts:147/310/498`, `DuplicateValidator.cs:75`, `dialog-footer.component.ts:100-123`). Riêng R27 (`DbUpdateConcurrencyException`) CHƯA chạy thử EF — prompt ghi rõ "giả thuyết, kiểm ở /pending". |
| 2 | ✅ | Số liệu lấy từ lệnh: `dotnet test App.Tests.PMS -c Release` → 107 đạt / 0 đỏ (điều phối chạy lại độc lập); `grep -c "AuthorizePermission" GuestClassController.cs` → 7 = 7 endpoint; r45 → 7 hàm = 7 controller. |
| 3 | N/A | DDL lấy nguyên `sql-table/GuestClass.sql` + `Customer.sql` (không sửa, không tuyên bố "bản cuối"); bảng chưa tạo ở CSDL nào — ghi MISSING. |
| 4 | ✅ | Điều phối không viết probe mới; `fix-slugs.cjs` viết bằng công cụ Write, in số dòng đã thay (8) + số còn lại (0). |
| 5 | N/A | Không sao artifact của module khác (không export / upload). |
| 6 | N/A | Module đầu tiên — không có module sinh trước để đối chiếu; đề xuất giao diện lấy từ F-01-02 `[dev duyệt 2026-11-21]`. |
| 7 | ✅ | Mỗi dòng "Bằng chứng" của 4 prompt `_pending` là `tệp:dòng` đã đọc trong phiên hoặc gắn "chưa kiểm". |
| 8 | N/A | Không có test hành vi tự viết (D-32/S11); 7 gate kiến trúc dùng lớp nền lõi, 107 đạt ngay lần chạy điều phối. |
| 9 | ⚠️ | Có điểm KHÁC bản dev đã duyệt — xem mục "KHÁC VỚI BẢN DEV ĐÃ OK" ở báo cáo cuối (cột Trạng thái icon thay pill · 2 nhóm form · 2 nút lưu · câu lỗi trùng · nút "Lịch sử" ở dòng). |
| 10 | ⚠️ | `dotnet build -c Release`: 0 lỗi / 0 cảnh báo (cả `--no-incremental`). Debug trượt MSB3027/MSB3021 vì `App.Api.PMS.exe` (PID 53108) khoá DLL — KHÔNG tắt tiến trình. R79 (`EfModelVsDatabaseSchema`) KHÔNG chạy (không có DB / baseline) ⇒ KHÔNG ghi PASS. `ActivityLogRulesTests` (R68) còn cứng BDS: chạy với `PTCORE_PROJECT_ROOT=hms` → 4 đỏ "không thấy `src/Apps/BDS/BE`" = RD-90 (đã có sẵn, mở); R68 đã được reviewer soi tay (Create/Edit/Delete bọc `ExecuteInTransactionAsync`, mọi hàm ghi có `AddLogAsync`). |
| 11 | N/A | Module không có danh sách con. |
| 12 | ✅ | Không dán DDL trong prompt (chỉ trỏ `sql-table/…`). |
| 13 | ✅ | `entity-reuse-check --prompt` → 2 bảng ĐỦ · 0 trùng (trước: 2 CHƯA CÓ); `git status --short BE` → tệp cũ bị sửa chỉ là điểm nối chung `PmsModule.cs`, `IPmsDbContext.cs`, `README.md` ×2, `AppSchemaRulesTests.cs` (thêm `NotEmpty`). `SqlTableSourceTests` không có ở lõi (GAPS G5, RD-90). |
| 14 | ⚠️ | `node scripts/features/check-features.mjs --app PMS` (ở `hms`) → lỗi 0, cảnh báo 4 (không liên quan F-01-02; không có D8). Có điểm khác bản đã duyệt — dòng 9. |
| 15 | N/A | Không có bản đồ. |
| 16 | ✅ | `node _bmad/tests/probes/fe-layout-lint.mjs …/guest-class` → PASS (8 tệp); reviewer FE: `fe-status-chips-lint` 0 lỗi, `check:ui-rules` xanh. Chưa xem trình duyệt (coder tự build rồi xem M1–M4). |
| 17 | ✅ | `grep -rnE "UploadFile|File\.WriteAll|FileStream|ct-upload"` trên mã nguồn module (BE + FE, không tính `bin/`) → 0. |
| 18 | ✅ | Như 17 — không có tải tệp. |
| 19 | ✅ | `grep -rnE "GetCustomAttributes?(<DisplayAttribute>|\(typeof\(DisplayAttribute\))|DateTime\.(Utc)?Now" …/App.Modules.PMS --include=*.cs` → 0; `grep -rnE "\bswitch\b" Application Domain` → 0. |
| 20 | ✅ | `grep -rn BuildPredicate Application` → 2 chỗ (`SearchPaged`, `Count`) trong `GuestClassService.cs`; `grep "Expression<Func<GuestClass, bool>>"` → 0 (không viết predicate tay). |
| 21 | ✅ | `grep -rnE "byte\[\]\? *[A-Za-z]+Enc\b" Domain` → 0; module không có cột mã hoá. |
| 22 | N/A | Không tải tệp. |
| 23 | ✅ | `grep -rnE "AllowAnonymous|RequireTls\s*=\s*false|DisableApiEncryption|AllowAutoRedirect\s*=\s*true"` trên mã nguồn module → 0 (chỉ khớp DLL trong `bin/`). Script SSO `sso-058`: `@DryRun = 1`, `@ConfirmDb` rỗng (bắt buộc sửa), KHÔNG ghi `adm.RoleDetail`. |

**Lỗi do chính điều phối trong lượt này (ghi để rút kinh nghiệm):** (a) prep-prompt ghi `bulk` ∉ tập `exclude` (D1); (b) envelope BE dặn "không viết test" làm agent bỏ cả gate kiến trúc bắt buộc của module đầu tiên — sửa bằng lượt giao thêm; (c) dòng "Chạy:" của `sso-058` bị agent chép hỏng (`scriptssql${file}`) — điều phối sửa tay; (d) dấu thời gian state file ghi trước giờ thật — đã sửa.
