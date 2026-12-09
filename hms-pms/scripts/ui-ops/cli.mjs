// scripts/ui-ops/cli.mjs — đọc và KIỂM đối số dòng lệnh của ui-ops (hàm thuần, có test). Sai ⇒ ném `CliError` (nơi gọi in và thoát mã 2). Không đọc / ghi tệp, không chạm mạng.
import path from 'node:path';
import { isLoopbackHost } from './guard-policy.mjs';

/** Lỗi đối số: nơi gọi in `message` rồi thoát mã 2. */
export class CliError extends Error {}

export const SCENARIOS = ['product', 'room'];
const VALUE_FLAGS = new Set(['--base', '--prefix', '--out', '--width', '--height', '--cred-file', '--scenario']);
const BOOL_FLAGS = new Set(['--list', '--help']);

/** Git Bash (MSYS) đổi «/manage/…» thành «<gốc Git>/manage/…» (gốc là thư mục Git bất kỳ, kể cả cài riêng cho người dùng) — trả lại đường dẫn web nếu thấy dạng ổ đĩa. */
function unmsys(p, env) {
  const norm = p.replace(/\\/g, '/');
  if (!/^[A-Za-z]:\//.test(norm)) return norm;
  // Gốc Git do Git Bash đặt ở biến EXEPATH; không có thì nhận dạng thư mục tên «Git». Không gỡ được ⇒ giữ nguyên để bước kiểm «đường dẫn web» bên dưới từ chối kèm gợi ý.
  const roots = [env.EXEPATH, env.MSYS2_ROOT].filter(Boolean).map((r) => r.replace(/\\/g, '/').replace(/\/+$/, ''));
  for (const r of roots) if (norm.toLowerCase().startsWith(r.toLowerCase() + '/')) return norm.slice(r.length);
  const m = /^[A-Za-z]:\/.*?\/Git(?=\/)/i.exec(norm);
  return m ? norm.slice(m[0].length) : norm;
}

/**
 * Đọc đối số. Tham số: `argv` mảng đối số (đã bỏ node và tên tệp); `ctx = { app, now, env }` — `app` thư mục hms-pms (gốc của `.local/`), `now` ngày giờ (đặt tên thư mục ra), `env` biến môi trường.
 * Luật: cờ lạ, dạng `--cờ=giá-trị`, thiếu giá trị, `--base` không phải localhost / có tài khoản trong địa chỉ / không phải http(s), `--prefix` không phải đường dẫn web sạch,
 * `--out` và `--cred-file` nằm ngoài `<app>/.local/`, kịch bản lạ ⇒ ném CliError.
 * Trả về: `{ list, help, base, prefix, out, width, height, wanted, credFile }`.
 */
export function parseCli(argv, { app, now = new Date(), env = {} }) {
  const given = new Map();
  let list = false;
  let help = false;
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i];
    if (a.includes('=') && a.startsWith('--')) throw new CliError(`Dạng «${a.split('=')[0]}=giá-trị» không được nhận — viết «${a.split('=')[0]} giá-trị» (cách nhau bằng dấu cách).`);
    if (BOOL_FLAGS.has(a)) { if (a === '--list') list = true; else help = true; continue; }
    if (!VALUE_FLAGS.has(a)) throw new CliError(`Cờ lạ: ${a}`);
    const v = argv[i + 1];
    if (v === undefined || (v.startsWith('--') && VALUE_FLAGS.has(v))) throw new CliError(`Cờ ${a} thiếu giá trị.`);
    if (given.has(a)) throw new CliError(`Cờ ${a} khai hai lần.`);
    given.set(a, v);
    i++;
  }
  const get = (f, d) => (given.has(f) ? given.get(f) : d);

  const base = String(get('--base', 'https://localhost:4900')).replace(/\/+$/, '');
  let url;
  try { url = new URL(base); } catch { throw new CliError(`--base không phải địa chỉ: ${base}`); }
  if (url.protocol !== 'https:' && url.protocol !== 'http:') throw new CliError(`--base chỉ nhận http / https: ${base}`);
  if (url.username || url.password) throw new CliError('--base không được mang tài khoản trong địa chỉ.');
  if (!isLoopbackHost(url.hostname)) throw new CliError(`Chỉ nhận địa chỉ localhost (máy chủ dùng chung / UAT bị từ chối): ${base}`);

  const prefix = unmsys(String(get('--prefix', '/manage/QUAN_TRI-2038')), env).replace(/\/+$/, '');
  if (prefix !== '' && !/^\/[A-Za-z0-9_\-.~/]*$/.test(prefix)) throw new CliError(`--prefix phải là đường dẫn web bắt đầu bằng «/» (vd /manage/QUAN_TRI-2038); nhận: ${prefix}. Trong Git Bash có thể viết «//manage/…».`);
  if (prefix.includes('//') || prefix.split('/').some((s) => s === '..' || s === '.')) throw new CliError(`--prefix không được có «//», «.» hoặc «..»: ${prefix}`);

  const localDir = path.resolve(app, '.local');
  const inLocal = (p) => { const r = path.relative(localDir, p); return r !== '' && !r.startsWith('..') && !path.isAbsolute(r); };
  const two = (n) => String(n).padStart(2, '0');
  const stamp = `${now.getFullYear()}${two(now.getMonth() + 1)}${two(now.getDate())}-${two(now.getHours())}${two(now.getMinutes())}`;
  const out = path.resolve(app, given.has('--out') ? given.get('--out') : path.join('.local', 'ui-ops', stamp));
  if (!inLocal(out)) throw new CliError(`--out phải nằm trong ${localDir} (thư mục không đưa vào git): ${out}`);
  const credFile = path.resolve(app, get('--cred-file', path.join('.local', 'ui-snap.cred')));
  if (!inLocal(credFile)) throw new CliError(`--cred-file phải nằm trong ${localDir}: ${credFile}`);

  const num = (f, d) => { const n = Number(get(f, d)); if (!Number.isInteger(n) || n < 320 || n > 4000) throw new CliError(`${f} phải là số nguyên từ 320 tới 4000.`); return n; };
  const width = num('--width', 1366);
  const height = num('--height', 1000);

  const wanted = String(get('--scenario', SCENARIOS.join(','))).split(',').map((s) => s.trim()).filter(Boolean);
  if (wanted.length === 0) throw new CliError('--scenario rỗng.');
  for (const n of wanted) if (!SCENARIOS.includes(n)) throw new CliError(`Kịch bản lạ: ${n} (có: ${SCENARIOS.join(', ')})`);
  return { list, help, base, prefix, out, width, height, wanted: [...new Set(wanted)], credFile };
}
