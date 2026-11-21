# History — MeasureUnit

Dòng MỚI NHẤT ở TRÊN. Khuôn + ý nghĩa cột: `_bmad/custom/module-session-standard.md` §2.1. Quá 20 dòng → chuyển dòng cũ nhất sang [history-archive.md](history-archive.md).

**Loại** `GEN` · `VIBE` · `SPEC` · `FIX` · `HOTFIX` — **Spec** `synced` · `drift#N` · `n/a` — **Kiểm** `khoá=giá-trị;` (build test probes review fe-review check tsc ngc screens security log perf usage; giá trị ok · warn(n) · fail · na · số) — **fp** dấu vân tay (`node _bmad/tests/module-session-check.mjs --module MeasureUnit --print-fp`).

| Ngày | Loại | Thay đổi | Tệp | Spec | Kiểm | fp |
|---|---|---|---|---|---|---|
| 2026-11-21 | GEN | Sinh module MeasureUnit (entity Unit) bằng chuỗi agent pt-agent-* theo chuẩn 1.0.3 (envelope §16 + tab-lock): spec (PRD + 4 yaml, listStandard.pageSize LS8, ConfirmUnitRename commandOnly) → BE (Unit; Product + Service chi-doc B2; 7 endpoint; đổi tên cần xác nhận; đếm tham chiếu hai bảng; script sso-059) → FE (M1 + M2 + M3 beforeDelete + M4 + M5; defaultPageSize; lỗi theo trường; CTA L7; cột Mã 190px) → review BE + FE độc lập (0 chặn). Còn mở: dev chốt N CODE-LEN (#23), icon vs pill (#10), câu báo trùng (#21), 7 quyết định nghiệp vụ; chưa xem trình duyệt; bảng dbo.Unit/Service/Product + sso-059 dev chạy tay |  | synced | build=ok; test=109/0; probes=ok; review=warn(1); fe-review=warn(2); check=warn(3); tsc=ok; ngc=ok; screens=ok | 785abc04448e4898 |
