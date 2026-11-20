// contracts-dir — tìm thư mục hồ sơ hợp đồng (`{app_contracts}`) của phần mềm đang kiểm, cho các công cụ kiểm ở scripts/features và scripts/sql-table.
// P2 (D-CORE-77 Q1, 2026-11-01): mỗi phần mềm một hồ sơ hợp đồng CẠNH MÃ — `src/Apps/<Mã>/_contracts` (trước đây là `_contracts` ở GỐC kho, của riêng phần mềm 1).
// Tệp này TỰ ĐỦ (chỉ nạp module có sẵn của Node) vì nó thuộc bộ công cụ khung chép sang dự án khác (_bmad/custom/templates/architecture/tools/features).
// NGOẠI LỆ DUY NHẤT, TUỲ CHỌN: nếu bên cạnh có `scripts/lib/workspace.mjs` (dự án đã TÁCH kho — workspace.json, lõi riêng, mỗi phần mềm một repo) thì nạp nó để dịch đường dẫn LOGIC
//   của kho gộp cũ (`src/Apps/<Mã>/…`) ra đường dẫn THẬT; không có tệp đó ⇒ mọi hàm nối thẳng đường dẫn như kho gộp cũ (dự án mới, kho thử, ca phá dựng trong thư mục tạm).
//
// Thứ tự chọn thư mục, dừng ở bước đầu có kết quả:
//   (1) `--contracts <thư mục>`  tuyệt đối hoặc tương đối gốc kho — chỉ rõ trực tiếp (kho thử, dự án ngoài bố cục src/Apps);
//   (2) `--app <Mã>`             `paths.contracts` trong `src/Apps/<Mã>/app.yaml`;
//   (3) kho có `src/Apps`        đúng MỘT phần mềm có app.yaml ⇒ nó; NHIỀU phần mềm ⇒ `BDS` (mặc định CHUYỂN TIẾP trước "Bước 0 — chọn phần mềm" của P3; thêm `--app` để chọn phần mềm khác)
//                                  — rơi về BDS vì thiếu `--app` thì IN MỘT DÒNG CẢNH BÁO ra stderr (nêu BDS là mặc định + danh sách phần mềm) để người đọc kết quả "lỗi: 0" biết đã kiểm phần mềm NÀO
//                                  (trước đây chọn lặng lẽ: chạy cho pmkt / bphcm mà quên `--app` thì đọc nhầm hồ sơ BDS, kết quả xanh nhưng sai phần mềm). Không đổi mã thoát;
//   (4) kho chưa có `src/Apps`   (dự án mới / kho thử) ⇒ `<gốc kho>/_contracts`.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

/** Mã phần mềm mặc định khi kho có nhiều phần mềm mà lệnh không chỉ rõ (chuyển tiếp; đồng bộ với DEFAULT_APP_CODE ở scripts/lib/apps.mjs). */
export const DEFAULT_APP = 'BDS';

/** Đường dẫn tệp nối bố cục tách (`scripts/lib/workspace.mjs`) — nằm cạnh thư mục `features` này. */
const WORKSPACE_LIB = path.join(path.dirname(fileURLToPath(import.meta.url)), '..', 'lib', 'workspace.mjs');

/**
 * Chỗ nối bố cục TÁCH (tuỳ chọn): module `scripts/lib/workspace.mjs` nếu có, ngược lại null (chạy kiểu kho gộp cũ). Nạp một lần khi tải tệp này;
 * module đó tự ném lỗi nêu rõ nếu có workspace.json mà không thấy lõi nền tảng — KHÔNG nuốt lỗi đó (không xanh giả).
 */
const ws = fs.existsSync(WORKSPACE_LIB) ? await import(pathToFileURL(WORKSPACE_LIB).href) : null;

/**
 * Hàm làm gì: đổi một đường dẫn LOGIC (`src/Apps/<Mã>/…`, `scripts/…`) tính từ gốc kho ra đường dẫn THẬT.
 * Tham số: `root` gốc kho (gốc dự án thì dịch sang repo phần mềm / lõi; gốc lạ hoặc kho gộp cũ thì nối thẳng như `path.join`); `parts` các đoạn đường dẫn logic.
 * Trả về: đường dẫn tuyệt đối thật (không bảo đảm tồn tại). Không đọc ghi đĩa ngoài việc kiểm tồn tại khi dịch.
 */
export function fromLogical(root, ...parts) {
  return ws ? ws.P(root, ...parts) : path.join(root, ...parts);
}

/**
 * Hàm làm gì: đường dẫn để IN ra màn hình cho một đường dẫn tuyệt đối thật — ngược của {@link fromLogical}. Gốc dự án (bố cục tách) ⇒ dạng logic `src/Apps/BDS/_contracts/…`
 *   (giữ dấu phân cách của hệ điều hành như `path.relative` cũ); gốc lạ / kho gộp cũ ⇒ `path.relative(root, abs)` như trước.
 * Tham số: `root` gốc kho; `abs` đường dẫn tuyệt đối.
 * Trả về: chuỗi đường dẫn (chỉ để hiển thị). Không đọc ghi đĩa.
 */
export function displayPath(root, abs) {
  const logical = ws && ws.isKnownRoot(root) ? ws.L(root, abs) : null;
  return logical !== null ? logical.split('/').join(path.sep) : path.relative(root, abs);
}

/**
 * Hàm làm gì: đọc `paths.contracts` trong `src/Apps/<code>/app.yaml` và đổi thành đường dẫn tuyệt đối.
 * Tham số: `root` gốc kho; `code` mã phần mềm (tên thư mục dưới src/Apps).
 * Trả về: đường dẫn tuyệt đối. Ném Error nếu không có app.yaml hoặc app.yaml không khai `contracts:`. Chỉ đọc đĩa.
 */
export function contractsOfApp(root, code) {
  const yaml = fromLogical(root, 'src', 'Apps', code, 'app.yaml');
  if (!fs.existsSync(yaml)) throw new Error(`không có src/Apps/${code}/app.yaml (--app ${code})`);
  const m = /^\s+contracts:\s*([^\s#]+)/m.exec(fs.readFileSync(yaml, 'utf8'));
  if (!m) throw new Error(`src/Apps/${code}/app.yaml không khai paths.contracts`);
  return path.resolve(fromLogical(root, m[1]));
}

/**
 * Hàm làm gì: liệt kê mã các phần mềm CÓ `app.yaml` của kho — kho gộp cũ quét thư mục `src/Apps/*`; dự án tách kho lấy danh sách từ workspace.json (mỗi phần mềm một repo).
 * Tham số: `root` gốc kho.
 * Trả về: `null` khi kho chưa có `src/Apps` (dự án mới / kho thử); ngược lại mảng mã (có thể rỗng). Chỉ đọc đĩa.
 */
function appCodesOf(root) {
  const hasYaml = (code) => fs.existsSync(fromLogical(root, 'src', 'Apps', code, 'app.yaml'));
  if (ws && ws.isKnownRoot(root)) return ws.apps().map((a) => a.code).filter(hasYaml).sort();
  const appsDir = path.join(root, 'src', 'Apps');
  if (!fs.existsSync(appsDir)) return null;
  return fs.readdirSync(appsDir, { withFileTypes: true }).filter((d) => d.isDirectory() && hasYaml(d.name)).map((d) => d.name);
}

/**
 * Hàm làm gì: dựng DÒNG CẢNH BÁO khi công cụ tự chọn phần mềm mặc định (BDS) vì dự án có nhiều phần mềm mà lệnh không có `--app` — để người đọc kết quả (vd `lỗi: 0` của check-features)
 *   biết đã kiểm phần mềm NÀO và cách chọn phần mềm khác.
 * Tham số: `codes` mã các phần mềm có app.yaml của dự án (mảng, ≥ 2 phần tử khi hàm này được gọi).
 * Trả về: chuỗi MỘT dòng: «cảnh báo: app=BDS (mặc định — dự án có N phần mềm: A, B, C; truyền --app <Mã>)». Không có tác dụng phụ.
 */
export function defaultAppNotice(codes) {
  return `cảnh báo: app=${DEFAULT_APP} (mặc định — dự án có ${codes.length} phần mềm: ${codes.join(', ')}; truyền --app <Mã>)`;
}

/**
 * Hàm làm gì: chọn thư mục hồ sơ hợp đồng theo thứ tự (1)–(4) ở đầu tệp.
 * Tham số: `root` gốc kho (tuyệt đối); `args` mảng đối số dòng lệnh (đọc `--contracts <thư mục>` và `--app <Mã>`);
 *   `opts.warn` hàm nhận một dòng cảnh báo (mặc định `console.error` — stderr) — được gọi ĐÚNG MỘT LẦN khi rơi về BDS mặc định vì kho có từ hai phần mềm mà thiếu `--app` (xem {@link defaultAppNotice}); ca thử truyền hàm riêng để bắt dòng.
 * Trả về: đường dẫn tuyệt đối (có thể chưa tồn tại — nơi gọi tự báo thiếu). Ném Error khi `--app` sai, app.yaml thiếu `contracts:`, hoặc `src/Apps` có 0 / nhiều phần mềm mà không có `BDS` và không chỉ rõ.
 * Tác dụng phụ: chỉ đọc đĩa; riêng nhánh mặc định BDS (kho ≥ 2 phần mềm, không `--app` / `--contracts`) ghi MỘT dòng cảnh báo qua `opts.warn`. KHÔNG đổi giá trị trả về / mã thoát so với trước.
 */
export function contractsDirFor(root, args, { warn = (line) => console.error(line) } = {}) {
  const arg = (name) => { const i = args.indexOf(name); return i >= 0 ? args[i + 1] : undefined; };
  const explicit = arg('--contracts');
  if (explicit) return path.isAbsolute(explicit) ? path.resolve(explicit) : path.resolve(fromLogical(root, explicit));
  const app = arg('--app');
  if (app) return contractsOfApp(root, app);
  const codes = appCodesOf(root);
  if (codes === null) return path.join(root, '_contracts');
  if (codes.length === 1) return contractsOfApp(root, codes[0]);
  if (codes.includes(DEFAULT_APP)) { warn(defaultAppNotice(codes)); return contractsOfApp(root, DEFAULT_APP); }
  throw new Error(`src/Apps có ${codes.length} phần mềm có app.yaml${codes.length ? ` (${codes.join(', ')})` : ''} — thêm --app <Mã> hoặc --contracts <thư mục>`);
}
