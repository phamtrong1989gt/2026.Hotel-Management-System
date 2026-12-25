---
module: Complaint
project: PMS          # App.Modules.PMS
feModule: main        # features/main/complaint
# scope = glob (từ gốc 1.DzonAI) của DẤU VÂN TAY fp — chuẩn §4. Luôn loại: _session/**, logs/**, bin/**, obj/**, node_modules/**. Dòng bắt đầu `!` = glob LOẠI TRỪ (vd tệp tên ghép của module khác lọt vào `*{M}*`)
scope:
  - _contracts/modules/Complaint/**
  - src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*Complaint*
  - src/Apps/PMS/BE/Tests/App.Tests.PMS/Modules/Complaint/**
  - src/Apps/PMS/FE/src/app/features/main/complaint/**
  - src/Apps/PMS/FE/scripts/tests/complaint-*.test.mjs
  - src/Apps/PMS/scripts/sql/*complaint*
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/*ComplaintCategory*"
  - "!src/Apps/PMS/scripts/sql/*complaint-category*"
  - "!src/Apps/PMS/BE/Modules/App.Modules.PMS/**/ComplaintCustomer*"   # GATE-11 / K56 do #20 đợt 2 (A-121) sở hữu
---

# Context — Complaint

## Ý nghĩa module

Khiếu nại và đền bù (MOD-13 · F-13-01…04): lễ tân ghi khiếu nại của khách gắn MỘT đơn đặt phòng (loại, mức độ, phòng liên quan, mô tả), phân công, bắt đầu xử lý, đóng với cách xử lý, mở lại; ghi đền bù bằng tiền QUA Folio (CMD-02 Normal, dịch vụ COMPENSATION, số lượng −1), gắn / gỡ gắn đền bù đã ghi và hoàn tiền sau Check-out (chỉ liên kết). THEO KHÁCH SẠN. Không xoá, không Excel, không hàng loạt. Nguồn: PRD.md §0, §12.

## Đã sinh và đã vibe

| Lớp | Sinh bởi bộ sinh | Thêm bằng vibe |
|---|---|---|
| Spec | PRD · module · model · api (22 action) · screens (14 màn) · flow (2026-12-01, lượt 1) | 2026-12-11: `ui-design.md`; api 23 action |
| BE | dịch vụ 4 partial + ComplaintRules + ComplaintAbortException + IComplaintService · controller (22 endpoint) · 11 lệnh · 13 DTO · 3 enum · khoá hàng (IComplaintRowLock + Locks + exception); model / EF / repository DÙNG LẠI của #5, chuyển IHotelScoped; 8 tệp Folio (điểm nối hẹp) | — · 2026-12-11: `ComplaintAdvancedFilter`, `ComplaintUnassignedRewriter`, `ComplaintService.Options`, DTO chọn đơn |
| FE | (lượt 2) | 2026-12-11: `parts/complaint-list-cell`, `parts/complaint-form-body`; hộp ghi dùng `g-dialog-footer` |
| Test | BE Modules/Complaint: 9 tệp (rig, khoá giả, 7 lớp test: ghi / đền bù / gắn / đọc / quyền / nối dây) | — |

## Điểm nối dùng chung đã sửa

- `BE/Modules/App.Modules.PMS/PmsModule.cs` — khối «MOD-13 Khiếu nại»: `AddRoutedRepository<IComplaintRepository, ComplaintRepository>` (đã có) + `IComplaintRowLock` + `AddRoleService<IComplaintService, ComplaintService>`; khối Folio đợt 2: `IFolioCompensationPoster` (FolioService) + `IFolioTransactionView` (FolioTransactionView).
- Folio (điểm nối HẸP, tệp MỚI — DEV CHỐT 2 / 3): `Application/IFolioCompensationPoster.cs`, `FolioCompensationRequest.cs`, `FolioCompensationOutcome.cs`, `FolioService.CompensationPoster.cs`, `IFolioTransactionView.cs`, `FolioTransactionView.cs`, `FolioTransactionRef.cs`, `EFolioLinkKind.cs`.
- `BE/Tests/App.Tests.PMS/HotelScope/HotelScopeArchitectureTests.cs` — gỡ mục nợ `Complaint` (A-84) + dòng 234 cho phép danh sách nợ RỖNG (`OnlyContain` đỏ khi rỗng).
- `BE/Modules/App.Modules.PMS/README.md` — dòng `Domain/Complaint.cs` viết lại (nay có phạm vi) + 1 dòng dịch vụ / controller Complaint.
- `BE/Tests/App.Tests.PMS/Modules/{Room/RoomServiceRig.cs, RoomBlock/RoomBlockReadTests.cs, ComplaintCategory/ComplaintCategoryServiceRig.cs}` — `new ComplaintRepository(db, cache, hotel)` (đổi chữ ký hàm dựng do HotelScopedRepository).
- `scripts/sql/README.md` — +1 dòng sso-104.

## Việc còn mở

- K56 / GATE-11: chuỗi #20 đợt 2 (A-121) đang làm SONG SONG — tệp ComplaintCustomerGateCheck / ComplaintCustomerAnonymizedHandler / ComplaintCustomerReservations của chuỗi đó (không thuộc #41); EV-15 hoãn (backlog.md); FE lượt 2; script SSO sso-104 CHƯA chạy (điều phối chạy); khoá hàng Complaint chưa thử trên SQL Server thật.
