# sql/ — Script chạy của CSDL nghiệp vụ Property Management System

> **DDL từng bảng (một tệp một bảng, đầu vào cho prompt module) nằm ở [`../sql-table/`](../sql-table/_index.md).** Thư mục này chỉ giữ script *chạy*: tạo CSDL một lần, job định kỳ, phương án phân vùng.
> **Chạy công cụ:** các lệnh `node scripts/…` và `scripts/sql-table/verify.ps1` dưới đây chạy ở thư mục **DỰ ÁN** (thư mục chứa `workspace.json`, thường là thư mục anh em của repo phần mềm), KHÔNG phải ở repo phần mềm (repo phần mềm không có `scripts/features`, `scripts/sql-table`). Truyền `--app <Mã>` (`verify.ps1`: `-App <Mã>`; `<Mã>` = `code` trong `app.yaml` của repo này) — không truyền thì dự án nhiều phần mềm tự rơi về phần mềm mặc định (BDS), dễ đọc nhầm hồ sơ phần mềm khác. Kho gộp cũ chưa tách: chạy ở gốc kho.

| Tệp | Nội dung | Khi nào chạy |
|---|---|---|
| `schema.current.sql` *(tên đặt ở `../sql-table/_config.json`, khoá `installScriptName`)* | **Schema HIỆN HÀNH** của mọi bảng ở `sql-table/`. **Tệp sinh tự động** bằng `node scripts/sql-table/build-install-script.mjs --app <Mã>` — đừng sửa tay. Chưa có cho tới khi `sql-table/` có bảng đầu tiên | **Một lần** trên CSDL mới |

## Quy tắc
- Đổi bảng ⇒ sửa tệp ở `../sql-table/`, chạy lại `node scripts/sql-table/build-install-script.mjs --app <Mã>`, rồi `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/sql-table/verify.ps1 -App <Mã>` (cần LocalDB) tới khi báo `KHỚP`.
- Đã có CSDL chạy thật ⇒ thay đổi viết thành script migration theo ngày (`scripts/sql/YYYY-MM-DD_….sql` của repo phần mềm = đường dẫn LOGIC `src/Apps/<Mã>/scripts/sql/…`) và ghi đường dẫn LOGIC đó vào `scripts/sql-table/migrations.txt` (thư mục dự án); **không** sửa tay script cài đặt hiện hành.
- AI không chạy SQL trên CSDL thật — chỉ sinh script; dev chạy.

## Cách chạy script cài đặt
Máy thật: script này chỉ là bước 1 trong 16 bước; trình tự đầy đủ ở `docs/deploy/len-may-that.md` (thư mục dự án).

```powershell
sqlcmd -S <server> -d <db> -E -C -I -b -f 65001 -i schema.current.sql
```
`-I` bật QUOTED_IDENTIFIER (bắt buộc) · `-b` dừng khi lỗi · `-f 65001` đọc UTF-8 · `-C` tin chứng chỉ máy chủ · `-E` đăng nhập Windows.
