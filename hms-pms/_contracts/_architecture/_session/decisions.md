# Quyết định — kiến trúc nghiệp vụ Property Management System

> Ghi lại các quyết định của dev về cách chia module và tổ chức nguồn. Một quyết định một dòng, mã `A-NN` tăng dần, **không xoá dòng cũ** (đổi ý thì thêm dòng mới ghi "thay A-NN").
> Nhãn: ✅ dev chốt · ◐ AI đề xuất, chờ dev xác nhận · ⚠ còn mở.

| # | Ngày | Quyết định | Nhãn |
|---|---|---|---|
| A-01 | 2026-11-20 | Dựng khung kiến trúc `_contracts/_architecture` bằng `/arch-init`: `_session/` (luật, quyết định, resume, hướng dẫn), `sql-table/` (mỗi bảng một tệp), `features/` (mỗi chức năng một tệp), `enums.md`, công cụ ở `scripts/features` và `scripts/sql-table` của thư mục DỰ ÁN (chứa `workspace.json`; không nằm trong repo phần mềm). Luật A1–C5 ở [rules.md](rules.md) là mặc định của bộ khung. | ✅ |
| A-02 | 2026-11-20 | Mục tiêu dự án (ở [resume.md](resume.md)) được **AI trích từ SRS** `hms-pms/doc/01_tong-quan-va-quy-uoc.md` §1–3 và `00_danh-sach-module.md`, không phải dev viết: PMS cho một công ty vận hành nhiều khách sạn nhỏ và vừa, một CSDL, một loại tiền VND, 15 module giai đoạn 1; MOD-16 (Hotel Link) giai đoạn 2; đăng nhập và phân quyền dùng core. | ◐ |
| A-03 | 2026-11-20 | Bộ SRS ở `hms-pms/doc/` (riêng `03_luong-xuyen-module.md` đã ~680KB) được **đọc tại chỗ**, KHÔNG chép vào `_architecture/`. Lý do: tránh hai bản lệch nhau (SRS đang được sửa trong ngày, nhiều tệp còn chưa commit); các tệp lớn đọc theo mục. Thứ tự đọc và đường dẫn ghi ở [README](../README.md) "Thứ tự đọc" và [resume.md](resume.md). Đổi ý (chép vào `_architecture/`) thì thêm dòng mới "thay A-03". | ◐ |
| A-04 | 2026-11-20 | PMS có quy trình nhiều trạng thái (đặt phòng, folio, ca, đóng ngày, hoá đơn điện tử…) ⇒ **giữ luật E** (không ghi quyết định bỏ luật E). Khuôn luồng `16_NEW_BusinessFlow.md` và khối `"flow"` ở `sql-table/_config.json` điền ở GĐ 2, sau GĐ 1, từ hợp đồng luồng `03_luong-xuyen-module.md`, dev duyệt từng phần. Chưa điền ở thời điểm ghi dòng này. | ◐ |

## Còn mở (chờ dev)
| # | Câu hỏi |
|---|---|
| Q-01 | Mục tiêu dự án ở A-02 đúng chưa? Sửa trực tiếp ở [resume.md](resume.md) rồi đổi A-02 sang ✅ (hoặc thêm dòng "thay A-02"). |
| Q-02 | Đọc SRS tại chỗ (A-03) hay chép vào `_architecture/`? Mẫu câu GĐ 1 ở `huong-dan.md` nói "mọi tài liệu trong `_architecture`" — nếu giữ A-03 thì dùng thứ tự đọc ở resume.md thay cho câu đó. |
| Q-03 | `hms-pms/doc/06_ke-hoach-code/` (lộ trình theo đợt, 989 story, giả định .NET 10 và Angular 21 trở lên theo SRS D95) có vai trò gì so với `_plan/` của khung này: chỉ tham khảo, hay là đầu vào cho `/plan-modules`? |
| Q-04 | Bộ SRS ghi trạng thái "bản nháp, chưa người dùng duyệt từng module" và còn 283 điểm mở (OQ) chưa đóng. GĐ 1 có chặn theo các OQ đó không, hay chỉ ghi lại và đi tiếp với mặc định? |
