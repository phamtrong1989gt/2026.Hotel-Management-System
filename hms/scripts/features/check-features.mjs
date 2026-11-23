// Kiểm khuôn tệp chức năng ({app_contracts}/_architecture/features/*.md) và prompt module v2 ({app_contracts}/_plan/prompts/NN-*.md).
// {app_contracts} = hồ sơ hợp đồng của phần mềm = `src/Apps/<Mã>/_contracts` (P2, D-CORE-77 Q1) — chọn bằng --app / --contracts (xem contracts-dir.mjs; kho nhiều phần mềm không chỉ rõ ⇒ BDS).
//   node scripts/features/check-features.mjs [--app BDS]  kiểm; exit 1 nếu có lỗi
//   node scripts/features/check-features.mjs --index      kiểm rồi ghi features/_index.md
//   node scripts/features/check-features.mjs --selftest   dựng bản sao + phá cố ý, chứng minh bộ kiểm bắt được từng kiểu lỗi
//   node scripts/features/check-features.mjs --ready [--app X]   CỔNG «TÀI LIỆU ĐỦ» của /gen-module (R1–R5; exit 1 = CHƯA SẴN SÀNG ⇒ gen-module DỪNG) — UNRELEASED 2026-11-21
//   tuỳ chọn: --app <Mã phần mềm>  --contracts <thư mục hồ sơ hợp đồng>  --arch <thư mục _architecture>  --prompts <thư mục prompts>
//   node scripts/features/check-features.mjs --suggest <số module> [--features F-NN-MM,…]   in khối bảng / chức năng cho prompt (`--features` thu về đúng các chức năng của MỘT module kế hoạch)
//   Prompt v2: `plan_no` (tuỳ chọn) = số module KẾ HOẠCH = tiền tố tên tệp; `module_no` = nhóm chức năng `F-NN` mà các chức năng của prompt thuộc về. Nhiều prompt được chung `module_no` (một module SRS chia nhiều module sinh mã).
// Khuôn: {app_contracts}/_architecture/features/README.md (chức năng) và {app_contracts}/_plan/prompts/README.md (prompt module v2).
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';
import { contractsDirFor } from './contracts-dir.mjs';

const root =path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const argv = process.argv.slice(2);
const opt = (name, def) => { const i = argv.indexOf(name); return i >= 0 ? argv[i + 1] : def; };

const FEATURE_STATUS = ['chot', 'de-xuat', 'cho-quyet', 'khung', 'hoan'];
const CODE_STATE = ['chua-sinh', 'da-sinh', 'tam-dong'];
const FEATURE_ROLE = ['chi-doc', 'ghi', 'doc-ghi'];
const MODULE_ROLE = ['chu-dinh-nghia', 'doc-ghi', 'chi-doc'];
const LOAI = ['danh-muc', 'xem', 'nghiep-vu', 'van-hanh'];
const LUONG = ['chot', 'cho-quyet'];
const FEATURE_SECTIONS = ['Mục tiêu', 'Tiền điều kiện', 'Luồng chính', 'Quy tắc nghiệp vụ', 'Ngoại lệ & mã lỗi', 'Phạm vi dữ liệu & quyền', 'Tác động bảng', 'Giao diện', 'Còn mở'];
const PROMPT_SECTIONS = ['Mục tiêu', 'Điều kiện trước', 'SQL', 'Hint', 'Chức năng', 'Màn hình', 'Quyền cần seed', 'Cần kiểm', 'Chạy tay sau khi sinh', 'Còn mở'];

const norm = (s) => s.replace(/\r\n/g, '\n');

/** Front matter dạng `khoá: giá trị` / `khoá: [a, b]` / khối `khoá:` + các dòng `  - giá trị`. */
function parseFrontMatter(text) {
  const m = /^---\n([\s\S]*?)\n---\n?([\s\S]*)$/.exec(norm(text));
  if (!m) return null;
  const fm = {};
  let cur = null;
  for (const raw of m[1].split('\n')) {
    const line = raw.replace(/\s+#.*$/, '');
    if (!line.trim()) continue;
    const li = /^\s+-\s+(.*)$/.exec(line);
    if (li && cur) { fm[cur].push(li[1].trim()); continue; }
    const kv = /^([A-Za-z_]+):\s*(.*)$/.exec(line);
    if (!kv) continue;
    cur = kv[1];
    const v = kv[2].trim();
    if (v === '') fm[cur] = [];
    else if (v.startsWith('[')) fm[cur] = v.slice(1, v.lastIndexOf(']')).split(',').map((x) => x.trim()).filter(Boolean);
    else fm[cur] = v;
  }
  return { fm, body: m[2] };
}

const headings = (body) => [...body.matchAll(/^## (.+)$/gm)].map((x) => x[1].trim());
const section = (body, title) => { const m = new RegExp(`^## ${title.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}\\s*\\n([\\s\\S]*?)(?=^## |$(?![\\s\\S]))`, 'm').exec(body); return m ? m[1] : null; };

function parseTables(list, errors, where, roles) {
  const out = [];
  for (const item of list ?? []) {
    const [p, r] = item.split('|').map((x) => x.trim());
    if (!p || !r) { errors.push(`${where}: dòng bảng sai khuôn "đường dẫn | vai trò": ${item}`); continue; }
    if (!roles.includes(r)) errors.push(`${where}: vai trò bảng "${r}" ngoài ${roles.join('|')} (${p})`);
    out.push({ path: p, role: r });
  }
  return out;
}

/** Cấu hình riêng dự án: `<_architecture>/sql-table/_config.json` (không có ⇒ mặc định). Khoá dùng ở đây: `routePrefix` (mặc định `api/main`) và
 *  `uiProposal` (luật D8 — `warn` mặc định | `error` | `off`): mức báo khi chức năng có giao diện mà chưa có nhãn đề xuất / duyệt, hoặc prompt chưa có danh mục màn hình (D9). */
function readConfig(archDir) {
  const p = path.join(archDir, 'sql-table', '_config.json');
  const def = { routePrefix: 'api/main', uiProposal: 'warn', featureChecks: { ...DEFAULT_FEATURE_CHECKS } };
  try {
    const user = JSON.parse(fs.readFileSync(p, 'utf8').replace(/^\uFEFF/, ''));
    return { ...def, ...user, featureChecks: { ...def.featureChecks, ...(user.featureChecks && typeof user.featureChecks === 'object' ? user.featureChecks : {}) } };
  } catch { return def; }
}

// ───── phép kiểm NHẤT QUÁN giữa tệp chức năng và các tệp khác (C1–C4; UNRELEASED 2026-11-21, _pending check-features-khong-bat-loi-nhat-quan)
// Chỉ CẢNH BÁO (không đổi mã thoát) để dự án đang chạy không đỏ. Bật mặc định; tắt từng phép ở `sql-table/_config.json` → `featureChecks`: {"C1":"off", …}.
//   C1 bảng dùng mà chưa khai : bảng có tệp `sql-table/` được nhắc ở cột "Bảng" của mục "Tác động bảng" mà không có ở `tables:` (dòng mang nhãn `[chờ …]` để C3 xử lý)
//   C2 bảng khai mà không nhắc: mỗi dòng `tables:` phải được nhắc ở mục "Tác động bảng"
//   C3 nhãn chờ đã cũ          : dòng có nhãn chờ đợt / "chưa có tệp ở sql-table" mà nhắc một bảng ĐÃ có tệp (nhãn khớp `waitIgnore`, mặc định `[chờ A-nn]` hạ tầng lõi, được bỏ qua)
//   C4 cột không có trong DDL  : tên cột (PascalCase, trong dấu `) ở cột "Cột" của một dòng SELECT/INSERT/UPDATE/DELETE phải có trong `sql-table/<Bảng>.sql` (heuristic: phần sau " — ", nội dung trong ngoặc và dòng có "(tính ra)" được bỏ qua)
const DEFAULT_FEATURE_CHECKS = { C1: 'warn', C2: 'warn', C3: 'warn', C4: 'warn', waitIgnore: ['\\[chờ A-\\d+'] };
const WAIT_RE = /\[chờ đợt[^\]]*\]|chờ đợt \d|chưa có tệp ở `?sql-table\/?`?|đợt sau chưa có tệp/i;
const SQL_VERB_RE = /^(SELECT|INSERT|UPDATE|DELETE|MERGE|UPSERT|TRUNCATE)\b/i;
const IDENT_RE = /^[A-Za-z_][A-Za-z0-9_]*$/;

/** Các bảng có tệp ở sql-table/ (tên tệp bỏ `.sql`; bỏ tệp bắt đầu bằng `_`). */
function listSqlTables(archDir) {
  const d = path.join(archDir, 'sql-table');
  return new Set(fs.existsSync(d) ? fs.readdirSync(d).filter((f) => f.endsWith('.sql') && !f.startsWith('_')).map((f) => f.slice(0, -4)) : []);
}
// Tập từ định danh trong DDL của một bảng (đã bỏ chú thích dòng và chú thích khối) — tra có cột hay không.
const ddlWordCache = new Map();
function ddlWords(archDir, table) {
  const key = path.join(archDir, table);
  if (ddlWordCache.has(key)) return ddlWordCache.get(key);
  let words = null;
  try {
    const t = norm(fs.readFileSync(path.join(archDir, 'sql-table', `${table}.sql`), 'utf8')).replace(/\/\*[\s\S]*?\*\//g, ' ').replace(/--.*$/gm, ' ');
    words = new Set(t.match(/[A-Za-z_][A-Za-z0-9_]*/g) ?? []);
  } catch { words = null; }
  ddlWordCache.set(key, words);
  return words;
}
/** Các dòng bảng của mục "Tác động bảng": { table (token đầu cột Bảng có tệp), tokens (mọi định danh ở cột Bảng), op, cols, raw }. */
function impactRows(impact) {
  const out = [];
  for (const line of impact.split('\n')) {
    if (!line.startsWith('|')) continue;
    const cells = line.split('|').slice(1, -1).map((c) => c.trim());
    if (cells.length < 2 || /^:?-{2,}/.test(cells[0]) || /^Bảng$/i.test(cells[0])) continue;
    const tokens = [...cells[0].matchAll(/`([^`]+)`/g)].map((m) => m[1].replace(/^dbo\./i, '')).filter((x) => IDENT_RE.test(x));
    out.push({ tokens, op: cells[1] ?? '', cols: cells.slice(2).join('|'), raw: line });
  }
  return out;
}

function consistencyChecks(where, fm, body, tables, ctx) {
  const { cfg, archDir, sqlTables, warns } = ctx;
  const fc = cfg.featureChecks;
  const exempt = (fc.exempt && fc.exempt[fm.id]) || [];     // miễn trừ có chủ đích theo chức năng, ghi lý do ở decisions của dự án
  const on = (k) => (fc[k] ?? 'warn') !== 'off' && !exempt.includes(k);
  const declared = new Set(tables.map((t) => path.basename(t.path, '.sql')));
  const impact = section(body, 'Tác động bảng') ?? '';
  const rows = impactRows(impact);
  const waitIgnore = (Array.isArray(fc.waitIgnore) ? fc.waitIgnore : DEFAULT_FEATURE_CHECKS.waitIgnore).map((s) => { try { return new RegExp(s); } catch { return null; } }).filter(Boolean);
  const hasWait = (s) => WAIT_RE.test(s) && !waitIgnore.some((re) => re.test(s));

  if (on('C1')) {
    const seen = new Set();
    const flag = (tk, where2) => { if (sqlTables.has(tk) && !declared.has(tk) && !seen.has(tk)) { seen.add(tk); warns.push(`${where}: [C1] bảng ${tk} có tệp sql-table/${tk}.sql và được dùng ${where2} nhưng không khai ở tables:`); } };
    for (const r of rows) {
      if (hasWait(r.raw)) continue;                       // dòng mang nhãn chờ: C3 xử lý
      if (!SQL_VERB_RE.test(r.op)) continue;              // "Không đụng" / "Do lõi" / "—": nhắc tới bảng nhưng không dùng
      for (const tk of r.tokens) flag(tk, `ở "Tác động bảng" (${r.op.split(/\s/)[0]})`);
    }
  }
  if (on('C2')) {
    for (const name of declared) if (!new RegExp(`(^|[^A-Za-z0-9_])${name}([^A-Za-z0-9_]|$)`).test(impact)) warns.push(`${where}: [C2] bảng ${name} khai ở tables: nhưng mục "Tác động bảng" không nhắc tới`);
  }
  if (on('C3')) {
    const lines = body.split('\n');
    lines.forEach((l, i) => {
      if (!hasWait(l)) return;
      const names = [...new Set([...l.matchAll(/`([^`]+)`/g)].map((m) => m[1].replace(/^dbo\./i, '')).filter((x) => IDENT_RE.test(x) && sqlTables.has(x)))];
      if (names.length) warns.push(`${where}: [C3] dòng thân ${i + 1} mang nhãn chờ nhưng bảng ${names.join(', ')} ĐÃ có tệp ở sql-table/ — bỏ nhãn chờ`);
    });
  }
  if (on('C4')) {
    const seen = new Set();
    for (const r of rows) {
      const tbs = r.tokens.filter((t) => sqlTables.has(t));
      if (!tbs.length || !SQL_VERB_RE.test(r.op)) continue;
      const wordSets = tbs.map((t) => ddlWords(archDir, t)).filter(Boolean);
      if (!wordSets.length) continue;
      // Chỉ xét phần LIỆT KÊ CỘT: trước " — ", bỏ nội dung trong ngoặc, tách theo ";" rồi ","; mỗi mục phải CHỈ là một tên trong dấu ` (câu văn có tên cột không tính).
      const head = r.cols.split(/\s[—–]\s/)[0].replace(/\([^)]*\)/g, ' ');
      for (const seg of head.split(';')) {
        if (/tính ra|không lưu/i.test(seg)) continue;     // cột tính ra khi đọc, không lưu
        for (const part of seg.split(',')) {
          const m = /^\s*`([A-Z][A-Za-z0-9]*)`\s*\.?\s*$/.exec(part);
          if (!m) continue;
          const col = m[1], key = tbs.join('+') + '.' + col;
          if (wordSets.some((w) => w.has(col)) || seen.has(key)) continue;
          seen.add(key);
          warns.push(`${where}: [C4] "Tác động bảng" nhắc cột ${col} của ${tbs.join(' / ')} nhưng sql-table/${tbs[0]}.sql không có cột này (cột tính ra khi đọc ⇒ ghi "tính ra" ở dòng đó)`);
        }
      }
    }
  }
}

export function check(archDir, promptsDir) {
  const cfg = readConfig(archDir);
  ddlWordCache.clear();
  const sqlTables = listSqlTables(archDir);
  const errors = [];
  const warns = [];
  const featDir = path.join(archDir, 'features');
  const enumsText = fs.existsSync(path.join(archDir, 'enums.md')) ? norm(fs.readFileSync(path.join(archDir, 'enums.md'), 'utf8')).replace(/<!--[\s\S]*?-->/g, '') : ''; // bỏ chú thích HTML (dòng ví dụ của mẫu không phải enum thật)
  const enumNames = new Set([...enumsText.matchAll(/^\|\s*`(E\w+)`\s*\|/gm)].map((m) => m[1]));
  // (Không đặt ngưỡng số enum: tên enum lạ đã bị báo riêng ở TỪNG chức năng — enums.md hỏng định dạng thì mọi chức năng có enum đều đỏ.)

  const files = fs.existsSync(featDir) ? fs.readdirSync(featDir).filter((f) => /^F-\d\d-\d\d-.+\.md$/.test(f)).sort() : [];
  if (files.length === 0) errors.push(`features/: không có tệp chức năng nào (${featDir})`);
  const features = [];
  const ids = new Set();
  const ruleCodes = new Map();
  const moduleNames = new Map();
  const uiLevel = ['warn', 'error', 'off'].includes(cfg.uiProposal) ? cfg.uiProposal : 'warn';
  const uiMissing = [];                              // D8: chức năng có giao diện mà dòng đầu mục "Giao diện" chưa có nhãn đề xuất / duyệt
  const definers = new Map();                        // bảng → prompt đang giữ vai trò chu-dinh-nghia (B2: một bảng chỉ MỘT module giữ entity)

  for (const f of files) {
    const where = `features/${f}`;
    const parsed = parseFrontMatter(fs.readFileSync(path.join(featDir, f), 'utf8'));
    if (!parsed) { errors.push(`${where}: thiếu front matter`); continue; }
    const { fm, body } = parsed;
    for (const k of ['id', 'name', 'module', 'module_no', 'actor', 'trang_thai', 'ma', 'sources', 'tables', 'enums', 'open']) if (fm[k] === undefined) errors.push(`${where}: thiếu khoá "${k}"`);
    const idFromName = f.slice(0, 7);
    if (fm.id !== idFromName) errors.push(`${where}: id "${fm.id}" ≠ tiền tố tên tệp "${idFromName}"`);
    if (ids.has(fm.id)) errors.push(`${where}: trùng id ${fm.id}`); ids.add(fm.id);
    const no = idFromName.slice(2, 4);
    if (String(fm.module_no).padStart(2, '0') !== no) errors.push(`${where}: module_no ${fm.module_no} ≠ số module trong tên tệp (${no})`);
    if (!FEATURE_STATUS.includes(fm.trang_thai)) errors.push(`${where}: trang_thai "${fm.trang_thai}" ngoài ${FEATURE_STATUS.join('|')}`);
    if (!CODE_STATE.includes(fm.ma)) errors.push(`${where}: ma "${fm.ma}" ngoài ${CODE_STATE.join('|')}`);
    if (moduleNames.has(fm.module_no) && moduleNames.get(fm.module_no) !== fm.module) errors.push(`${where}: module "${fm.module}" khác tên module đã dùng cho số ${fm.module_no} ("${moduleNames.get(fm.module_no)}")`);
    moduleNames.set(fm.module_no, fm.module);

    const tables = parseTables(fm.tables, errors, where, FEATURE_ROLE);
    const seen = new Set();
    for (const t of tables) {
      if (seen.has(t.path)) errors.push(`${where}: bảng khai hai lần: ${t.path}`); seen.add(t.path);
      if (!fs.existsSync(path.join(archDir, t.path))) errors.push(`${where}: bảng không tồn tại: ${t.path}`);
    }
    if (tables.length === 0 && fm.trang_thai !== 'hoan') warns.push(`${where}: không khai bảng nào`);
    for (const e of fm.enums ?? []) if (!enumNames.has(e)) errors.push(`${where}: enum "${e}" không có trong enums.md`);
    consistencyChecks(where, fm, body, tables, { cfg, archDir, sqlTables, warns });

    const hs = headings(body);
    if (JSON.stringify(hs) !== JSON.stringify(FEATURE_SECTIONS)) errors.push(`${where}: các mục thân tệp phải ĐÚNG thứ tự [${FEATURE_SECTIONS.join(' · ')}]; đang có [${hs.join(' · ')}]`);

    const rules = section(body, 'Quy tắc nghiệp vụ') ?? '';
    const codes = [...rules.matchAll(/^\|\s*(R-[\d]{2}-[\d]{2}-\d+)\s*\|/gm)].map((m) => m[1]);
    if (codes.length === 0) errors.push(`${where}: mục "Quy tắc nghiệp vụ" không có dòng nào mang mã R-NN-NN-k`);
    for (const c of codes) {
      if (!c.startsWith(`R-${idFromName.slice(2, 4)}-${idFromName.slice(5, 7)}-`)) errors.push(`${where}: mã quy tắc ${c} không thuộc chức năng ${fm.id}`);
      if (ruleCodes.has(c)) errors.push(`${where}: mã quy tắc ${c} trùng với ${ruleCodes.get(c)}`); ruleCodes.set(c, f);
    }
    const open = section(body, 'Còn mở') ?? '';
    for (const o of fm.open ?? []) if (!open.includes(o)) errors.push(`${where}: open ghi "${o}" nhưng mục "Còn mở" không nhắc tới`);
    if ((fm.open ?? []).length === 0 && /\b(O-\d|Q-\w+)\b/.test(open) && !/^\s*Không\b/.test(open.trim())) warns.push(`${where}: mục "Còn mở" nhắc mã câu hỏi nhưng front matter open rỗng`);
    // Luật D (rules.md D1–D3, D8): chức năng có màn / khối / nút ⇒ dòng ĐẦU của mục "Giao diện" mang nhãn đề xuất hoặc đã duyệt.
    if (uiLevel !== 'off') {
      const ui = (section(body, 'Giao diện') ?? '').trim();
      const head = ui.split('\n')[0];                 // chỉ xét dòng đầu: câu hướng dẫn có chữ "[dev duyệt" ở dưới không tính
      const uiNone = /^Không áp dụng/i.test(ui) || fm.trang_thai === 'hoan';
      const pending = /\[AI đề xuất/.test(head), approved = /\[dev duyệt/.test(head);
      if (approved && !/\[dev duyệt \d{4}-\d\d-\d\d\]/.test(head)) errors.push(`${where}: nhãn [dev duyệt …] phải kèm ngày: [dev duyệt YYYY-MM-DD]`);
      if (!uiNone && !pending && !approved) uiMissing.push(fm.id);
      if (!uiNone && pending && /chờ dev duyệt/.test(head) && (fm.open ?? []).length === 0) warns.push(`${where}: Giao diện đang "chờ dev duyệt" nhưng front matter open rỗng (luật D3: mỗi điểm chưa chốt là một câu hỏi O-x)`);
    }
    features.push({ file: f, id: fm.id, name: fm.name, module: fm.module, module_no: fm.module_no, status: fm.trang_thai, ma: fm.ma, tables, open: fm.open ?? [] });
  }

  // ───── prompt module v2
  const prompts = fs.existsSync(promptsDir) ? fs.readdirSync(promptsDir).filter((f) => /^\d\d-.+\.md$/.test(f)).sort() : [];
  const promptNos = new Set();
  const v2 = [];
  const planSeen = new Map();                        // plan_no (hai chữ số) → tệp đã dùng
  const featOwner = new Map();                       // chức năng → tệp prompt đã liệt kê (mỗi chức năng chỉ ở MỘT prompt)
  for (const f of prompts) {
    const parsed = parseFrontMatter(fs.readFileSync(path.join(promptsDir, f), 'utf8'));
    if (!parsed) continue;                          // prompt khuôn cũ (chưa v2) — bỏ qua
    const where = `prompts/${f}`;
    const { fm, body } = parsed;
    if (fm.module === undefined) continue;
    for (const k of ['module', 'module_no', 'controller', 'route', 'loai', 'luong', 'trang_thai', 'phu_thuoc', 'features', 'tables']) if (fm[k] === undefined) errors.push(`${where}: thiếu khoá "${k}"`);
    const no = f.slice(0, 2);
    promptNos.add(no);
    const usesPlan = fm.plan_no !== undefined;       // có plan_no ⇒ tiền tố tệp = plan_no, module_no chỉ là nhóm chức năng
    if (usesPlan) {
      if (String(fm.plan_no).padStart(2, '0') !== no) errors.push(`${where}: plan_no ${fm.plan_no} ≠ số trong tên tệp (${no}) — khi có plan_no, tiền tố tệp = plan_no`);
      if (planSeen.has(no)) errors.push(`${where}: trùng plan_no ${no} với prompts/${planSeen.get(no)}`); else planSeen.set(no, f);
    } else if (String(fm.module_no).padStart(2, '0') !== no) errors.push(`${where}: module_no ${fm.module_no} ≠ số trong tên tệp (${no})`);
    if (!f.includes(fm.module)) errors.push(`${where}: tên tệp không chứa tên module "${fm.module}"`);
    if (fm.controller !== fm.module) errors.push(`${where}: controller "${fm.controller}" ≠ module "${fm.module}" (khung buộc MỘT tên: thư mục spec = module = controller)`);
    if (fm.route && fm.route !== `${cfg.routePrefix}/${fm.controller}`) errors.push(`${where}: route "${fm.route}" ≠ ${cfg.routePrefix}/${fm.controller}`);
    if (!LOAI.includes(fm.loai)) errors.push(`${where}: loai "${fm.loai}" ngoài ${LOAI.join('|')}`);
    if (!LUONG.includes(fm.luong)) errors.push(`${where}: luong "${fm.luong}" ngoài ${LUONG.join('|')}`);
    if (!CODE_STATE.includes(fm.trang_thai)) errors.push(`${where}: trang_thai "${fm.trang_thai}" ngoài ${CODE_STATE.join('|')}`);
    const hs = headings(body);
    if (JSON.stringify(hs) !== JSON.stringify(PROMPT_SECTIONS)) errors.push(`${where}: các mục thân tệp phải ĐÚNG thứ tự [${PROMPT_SECTIONS.join(' · ')}]; đang có [${hs.join(' · ')}]`);

    const mine = features.filter((x) => String(x.module_no) === String(fm.module_no));
    const listed = new Set(fm.features ?? []);
    const outside = new Set(fm.features_ngoai ?? []);
    for (const id of listed) if (!mine.some((x) => x.id === id)) errors.push(`${where}: chức năng ${id} không có trong features/ của module ${fm.module_no}`);
    for (const id of listed) { if (featOwner.has(id)) errors.push(`${where}: chức năng ${id} đã liệt kê ở prompts/${featOwner.get(id)} — mỗi chức năng chỉ nằm ở MỘT prompt`); else featOwner.set(id, f); }
    for (const x of mine) {
      if (!usesPlan && !listed.has(x.id) && !outside.has(x.id)) errors.push(`${where}: chức năng ${x.id} của module ${fm.module_no} không nằm ở features cũng không ở features_ngoai`);
      if (listed.has(x.id) && (x.status === 'hoan' || x.status === 'cho-quyet')) errors.push(`${where}: chức năng ${x.id} có trang_thai ${x.status} — không được đưa vào features để sinh (đặt ở features_ngoai)`);
      if (outside.has(x.id) && x.status !== 'hoan' && x.status !== 'cho-quyet') errors.push(`${where}: chức năng ${x.id} có trang_thai ${x.status} nhưng bị đặt ở features_ngoai`);
    }
    for (const id of outside) if (listed.has(id)) errors.push(`${where}: ${id} nằm ở cả features và features_ngoai`);

    const pt = parseTables(fm.tables, errors, where, MODULE_ROLE);
    const used = new Map();                          // đường dẫn → có ghi không
    for (const x of mine.filter((y) => listed.has(y.id))) for (const t of x.tables) used.set(t.path, (used.get(t.path) ?? false) || t.role !== 'chi-doc');
    const ppaths = new Set(pt.map((t) => t.path));
    for (const [p] of used) if (!ppaths.has(p)) errors.push(`${where}: thiếu bảng ${p} (chức năng của module có dùng)`);
    for (const t of pt) {
      if (!used.has(t.path) && t.role !== 'chu-dinh-nghia') errors.push(`${where}: bảng ${t.path} không chức năng nào dùng và không phải bảng chủ định nghĩa (bảng của module = hợp bảng các chức năng, ngoại lệ duy nhất: bảng module giữ entity cho module khác dùng)`);
      if (!fs.existsSync(path.join(archDir, t.path))) errors.push(`${where}: bảng không tồn tại: ${t.path}`);
      if (used.get(t.path) && t.role === 'chi-doc') errors.push(`${where}: ${t.path} có chức năng GHI nhưng vai trò module là chi-doc`);
    }
    for (const t of pt) if (t.role === 'chu-dinh-nghia') {
      if (definers.has(t.path) && definers.get(t.path) !== f) errors.push(`${where}: bảng ${t.path} cũng được ${definers.get(t.path)} chủ định nghĩa — một bảng chỉ MỘT module giữ entity (rules.md B2)`);
      else definers.set(t.path, f);
    }
    if (uiLevel !== 'off' && fm.trang_thai !== 'tam-dong' && !/^\|\s*M\d+\s*\|/m.test(section(body, 'Màn hình') ?? '')) {
      (uiLevel === 'error' ? errors : warns).push(`${where}: mục "Màn hình" chưa là danh mục màn hình (luật D9: bảng có dòng M1, M2… gồm # · màn · loại · khung FE · chức năng · đề xuất UI/UX)`);
    }
    // D11 (UNRELEASED 2026-10-21 — dev: "thiết kế không nhắc form view thì tự đề xuất, không muốn thì bỏ"): module KHÔNG phải danh mục mà danh mục màn hình không có màn XEM thông tin
    //   (chi tiết / không gian hồ sơ / detail- · multi-tab- · master-detail-dialog) và chưa ghi quyết định "Màn xem: có|không có …" ⇒ cảnh báo để /sql-interview đề xuất theo
    //   `_bmad/custom/fe/ux/kinds/detail-dialog.md` mục "Khi nào CÓ màn xem thông tin". `loai: danh-muc` (form Sửa là đủ) và prompt tạm đóng không bị tính. Cảnh báo, không chặn.
    const scrSec = section(body, 'Màn hình') ?? '';
    if (uiLevel !== 'off' && fm.trang_thai !== 'tam-dong' && fm.loai !== 'danh-muc' && /^\|\s*M\d+\s*\|/m.test(scrSec)) {
      const rows = scrSec.split('\n').filter((l) => /^\|\s*M\d+\s*\|/.test(l)).map((l) => l.split('|').slice(2, 5).join(' '));
      const hasViewScreen = rows.some((r) => /chi tiết|không gian|xem thông tin|detail-dialog|multi-tab-dialog|master-detail-dialog/i.test(r));
      const hasDecision = /Màn xem\s*:/i.test(scrSec);
      if (!hasViewScreen && !hasDecision) {
        (uiLevel === 'error' ? errors : warns).push(`${where}: loai "${fm.loai}" mà bảng M1, M2… ở mục "Màn hình" không có dòng màn XEM thông tin (chi tiết) và chưa ghi quyết định "Màn xem: có | không có — lý do" (luật D11 — /sql-interview đề xuất theo ux/kinds/detail-dialog.md "Khi nào CÓ màn xem thông tin"; dev không muốn ⇒ ghi "Màn xem: không có — dev bỏ YYYY-MM-DD")`);
      }
    }
    const sqlSec = section(body, 'SQL') ?? '';
    const sqlPaths = [...sqlSec.matchAll(/^- (\S+)/gm)].map((m) => m[1]);
    if (JSON.stringify([...sqlPaths].sort()) !== JSON.stringify([...ppaths].sort())) errors.push(`${where}: mục "SQL" phải liệt kê đúng các đường dẫn bảng ở front matter`);
    const fnSec = section(body, 'Chức năng') ?? '';
    const fnIds = [...fnSec.matchAll(/^\|\s*(F-\d\d-\d\d)\s*\|/gm)].map((m) => m[1]);
    if (JSON.stringify([...fnIds].sort()) !== JSON.stringify([...new Set([...listed, ...outside])].sort())) errors.push(`${where}: mục "Chức năng" phải liệt kê đúng features + features_ngoai`);
    v2.push({ file: f, no, fm, usesPlan });
  }
  for (const p of v2) for (const dep of p.fm.phu_thuoc ?? []) {
    const d = String(dep).padStart(2, '0');
    if (!prompts.some((x) => x.startsWith(d + '-'))) {
      if (p.usesPlan) warns.push(`prompts/${p.file}: phu_thuoc ${dep} — module kế hoạch #${dep} chưa có tệp prompt (chưa chốt luồng / chưa sinh): module này chưa chạy được tới khi nó xong`);
      else errors.push(`prompts/${p.file}: phu_thuoc ${dep} không có tệp prompt tương ứng`);
    }
  }
  if (uiMissing.length) {
    const msg = `${uiMissing.length} chức năng có màn hình / khối / nút mà dòng đầu mục "Giao diện" chưa có nhãn [AI đề xuất …] hoặc [dev duyệt YYYY-MM-DD] (luật D1–D3, D8): ${uiMissing.join(', ')}`;
    (uiLevel === 'error' ? errors : warns).push(msg);
  }
  return { errors, warns, features, v2 };
}

function writeIndex(archDir, features) {
  const byMod = new Map();
  for (const f of features) { if (!byMod.has(f.module_no)) byMod.set(f.module_no, []); byMod.get(f.module_no).push(f); }
  const L = ['# Danh mục chức năng — chỉ mục', '', '> **Sinh tự động** bởi `node scripts/features/check-features.mjs --index` — đừng sửa tay. Khuôn: [README.md](README.md).', ''];
  for (const [no, list] of [...byMod.entries()].sort((a, b) => a[0] - b[0])) {
    L.push(`## #${no} \`${list[0].module}\` — ${list.length} chức năng`, '', '| Mã | Chức năng | Trạng thái | Mã nguồn | Bảng | Còn mở |', '|---|---|---|---|---|---|');
    for (const f of list) L.push(`| [${f.id}](${f.file}) | ${f.name} | ${f.status} | ${f.ma} | ${f.tables.length} | ${f.open.length ? f.open.join(', ') : '—'} |`);
    L.push('');
  }
  fs.writeFileSync(path.join(archDir, 'features', '_index.md'), L.join('\n'));
}

// ───── tự kiểm: phá cố ý trên bản sao
function selftest(archDir, promptsDir) {
  const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'features-selftest-'));
  const cp = (src, dst) => { fs.mkdirSync(dst, { recursive: true }); for (const e of fs.readdirSync(src, { withFileTypes: true })) { const s = path.join(src, e.name), d = path.join(dst, e.name); if (e.isDirectory()) cp(s, d); else fs.copyFileSync(s, d); } };
  const a = path.join(tmp, 'arch'), p = path.join(tmp, 'prompts');
  cp(archDir, a); cp(promptsDir, p);
  const base = check(a, p);
  if (base.errors.length) { console.log('✗ bản gốc đã có lỗi — selftest cần bản gốc sạch:\n  ' + base.errors.slice(0, 5).join('\n  ')); return false; }
  // Mẫu phá TỔNG QUÁT — chọn tệp / dòng đầu tiên phù hợp trong chính dự án đang kiểm (không nhắc tên tệp riêng của dự án nào).
  const featDir = path.join(a, 'features');
  const ff = fs.existsSync(featDir) ? fs.readdirSync(featDir).filter((f) => /^F-\d\d-\d\d-.+\.md$/.test(f)).sort() : [];
  if (ff.length === 0) { console.log('✗ chưa có tệp chức năng nào để tự kiểm — thêm ít nhất một chức năng rồi chạy lại'); return false; }
  const readF = (f) => norm(fs.readFileSync(path.join(featDir, f), 'utf8'));
  const withTables = ff.find((f) => /^tables:\n\s+- /m.test(readF(f))) ?? ff[0];
  const withEnum = ff.find((f) => /^enums: \[[^\]]+\]/m.test(readF(f)));
  const f1 = path.join(featDir, withTables);
  const promptFiles = fs.existsSync(p) ? fs.readdirSync(p).filter((f) => /^\d\d-.+\.md$/.test(f) && /^---\n[\s\S]*?^module:/m.test(norm(fs.readFileSync(path.join(p, f), 'utf8')))).sort() : [];
  const p1 = promptFiles.length ? path.join(p, promptFiles[0]) : null;
  const edits = [
    ['bỏ một mục thân tệp', f1, (t) => t.replace('## Giao diện', '## Giao dien'), ['ĐÚNG thứ tự']],
    ['vai trò bảng sai', f1, (t) => t.replace(/^(  - sql-table\/\S+ \| )(chi-doc|ghi|doc-ghi)$/m, '$1sua'), ['vai trò bảng']],
    ['bảng không tồn tại', f1, (t) => t.replace(/^(  - )sql-table\/\S+( \| .*)$/m, '$1sql-table/KhongCo.sql$2'), ['bảng không tồn tại']],
    ['enum lạ', withEnum ? path.join(featDir, withEnum) : null, (t) => t.replace(/^enums: \[/m, 'enums: [EKhongCo, '), ['không có trong enums.md']],
    ['trang_thai sai', f1, (t) => t.replace(/^trang_thai: \S+$/m, 'trang_thai: xong'), ['trang_thai']],
    ['mã quy tắc sai chức năng', f1, (t) => { const m = /\| (R-\d\d-\d\d-\d+) \|/.exec(t); return m ? t.replace(m[1], 'R-99-99-1') : t; }, ['không thuộc chức năng']],
    ['open không được nhắc', f1, (t) => t.replace(/^open: \[(.*)\]$/m, (s, g) => 'open: [' + (g.trim() ? g + ', ' : '') + 'O-99]'), ['Còn mở']],
    ['prompt thiếu bảng', p1, (t) => t.replace(/^  - sql-table\/\S+ \| .*\n/m, ''), ['thiếu bảng', 'mục "SQL"']],
    ['prompt controller ≠ module', p1, (t) => t.replace(/^controller: (\S+)$/m, 'controller: $1X'), ['controller']],
  ];
  let ok = true;
  for (const [label, file, fn, expects] of edits) {
    if (!file || !fs.existsSync(file)) { console.log(`  ? bỏ qua "${label}" — dự án chưa có tệp phù hợp (chưa có enum / prompt v2)`); continue; }
    const orig = fs.readFileSync(file, 'utf8');
    const mut = fn(norm(orig));
    if (mut === norm(orig)) { console.log(`  ✗ "${label}": phép phá không đổi gì (mẫu thay thế không khớp) — selftest vô hiệu`); ok = false; continue; }
    fs.writeFileSync(file, mut);
    const r = check(a, p);
    const hit = r.errors.some((e) => expects.some((x) => e.includes(x)));
    console.log(`  ${hit ? '✓' : '✗'} phá "${label}" → ${hit ? 'bắt được' : 'KHÔNG bắt được'} (${r.errors.length} lỗi)`);
    if (!hit) ok = false;
    fs.writeFileSync(file, orig);
  }

  // ───── luật D (giao diện) — kiểm HAI chiều: có nhãn ⇒ hết cảnh báo; bỏ nhãn ⇒ có cảnh báo
  const id1 = path.basename(f1).slice(0, 7);
  const f1orig = fs.readFileSync(f1, 'utf8');
  const setUi = (text, emptyOpen) => {
    let t = norm(f1orig).replace(/(^## Giao diện\n)[\s\S]*?(?=^## Còn mở)/m, `$1${text}\n\n`);
    if (emptyOpen) t = t.replace(/^open: \[.*\]$/m, 'open: []');
    fs.writeFileSync(f1, t);
  };
  const flagged = (r) => r.warns.some((w) => w.includes('luật D1–D3, D8') && w.includes(id1));
  const uiCases = [
    ['Giao diện không nhãn ⇒ cảnh báo D8', 'Một danh sách, một nút.', false, (r) => flagged(r)],
    ['Giao diện có nhãn [AI đề xuất …] ⇒ hết cảnh báo D8', '> **`[AI đề xuất — chờ dev duyệt, O-9]`** nội dung.', false, (r) => !flagged(r)],
    ['Giao diện có nhãn [dev duyệt <ngày>] ⇒ hết cảnh báo, không lỗi', '> **`[dev duyệt 2026-01-02]`** nội dung.', false, (r) => !flagged(r) && !r.errors.some((e) => e.includes('phải kèm ngày'))],
    ['nhãn [dev duyệt] thiếu ngày ⇒ lỗi', '> **`[dev duyệt]`** nội dung.', false, (r) => r.errors.some((e) => e.includes('phải kèm ngày'))],
    ['"Không áp dụng" (chức năng thuần BE) ⇒ không cảnh báo', 'Không áp dụng.', false, (r) => !flagged(r)],
    ['nhãn "chờ dev duyệt" mà open rỗng ⇒ cảnh báo D3', '> **`[AI đề xuất — chờ dev duyệt]`** nội dung.', true, (r) => r.warns.some((w) => w.includes('open rỗng'))],
  ];
  for (const [label, text, emptyOpen, pred] of uiCases) {
    setUi(text, emptyOpen);
    const hit = pred(check(a, p));
    console.log(`  ${hit ? '✓' : '✗'} ${label}`);
    if (!hit) ok = false;
    fs.writeFileSync(f1, f1orig);
  }
  // D9: prompt phải có danh mục màn hình (bảng M1, M2…)
  const v2Paths = promptFiles.map((x) => path.join(p, x));
  const hasMap = () => check(a, p).warns.some((w) => w.includes('danh mục màn hình'));
  const pScr = v2Paths.find((x) => !/^trang_thai: tam-dong$/m.test(norm(fs.readFileSync(x, 'utf8'))) && /^\|\s*M\d+\s*\|/m.test(norm(fs.readFileSync(x, 'utf8'))));
  if (!pScr) console.log('  ? bỏ qua ca "danh mục màn hình" — chưa có prompt nào mang bảng M1…');
  else {
    const orig = fs.readFileSync(pScr, 'utf8');
    const before = hasMap();
    fs.writeFileSync(pScr, norm(orig).replace(/^\|\s*M\d+\s*\|.*\n/gm, ''));
    const after = hasMap();
    console.log(`  ${!before && after ? '✓' : '✗'} phá "prompt mất các dòng M1…" ⇒ ${after ? 'cảnh báo D9' : 'KHÔNG bắt được'} (trước khi phá: ${before ? 'đã có cảnh báo?!' : 'sạch'})`);
    if (before || !after) ok = false;
    fs.writeFileSync(pScr, orig);
  }
  // D11: module KHÔNG phải danh mục mà danh mục màn hình không có màn XEM thông tin ⇒ cảnh báo; ghi quyết định "Màn xem: …" hoặc loai danh-muc ⇒ hết cảnh báo
  const VIEW_RE = /chi tiết|không gian|xem thông tin|detail-dialog|multi-tab-dialog|master-detail-dialog/i;
  const viewRow = (l) => /^\|\s*M\d+\s*\|/.test(l) && VIEW_RE.test(l.split('|').slice(2, 5).join(' '));
  const d11 = (x) => check(a, p).warns.some((w) => w.includes('luật D11') && w.includes(path.basename(x)));
  const pView = v2Paths.find((x) => {
    const t = norm(fs.readFileSync(x, 'utf8'));
    const m = /^loai: (\S+)$/m.exec(t);
    const mapRows = t.split('\n').filter((l) => /^\|\s*M\d+\s*\|/.test(l));
    return m && m[1] !== 'danh-muc' && !/^trang_thai: tam-dong$/m.test(t) && mapRows.some(viewRow) && mapRows.some((l) => !viewRow(l));
  });
  if (!pView) console.log('  ? bỏ qua ca "D11 màn xem" — cần prompt loai ≠ danh-muc có cả dòng màn xem lẫn dòng màn khác');
  else {
    const orig = fs.readFileSync(pView, 'utf8');
    const stripView = (t) => t.split('\n').filter((l) => !viewRow(l)).join('\n');
    const base = d11(pView);
    fs.writeFileSync(pView, stripView(norm(orig)));
    const afterStrip = d11(pView);
    fs.writeFileSync(pView, stripView(norm(orig)).replace(/^(## Màn hình\n)/m, '$1\nMàn xem: không có — dev bỏ 2026-01-02\n'));
    const afterDecision = d11(pView);
    fs.writeFileSync(pView, stripView(norm(orig)).replace(/^loai: \S+$/m, 'loai: danh-muc'));
    const afterCatalog = d11(pView);
    const okD11 = !base && afterStrip && !afterDecision && !afterCatalog;
    console.log(`  ${okD11 ? '✓' : '✗'} D11 màn xem: sạch (${base ? 'CÓ cảnh báo?!' : 'ok'}) → bỏ dòng màn xem ⇒ ${afterStrip ? 'cảnh báo' : 'KHÔNG bắt được'} → ghi "Màn xem: không có" ⇒ ${afterDecision ? 'VẪN cảnh báo?!' : 'hết'} → loai danh-muc ⇒ ${afterCatalog ? 'VẪN cảnh báo?!' : 'hết'}`);
    if (!okD11) ok = false;
    fs.writeFileSync(pView, orig);
  }
  // B2: một bảng chỉ MỘT module chủ định nghĩa
  const q1 =v2Paths.find((x) => /^  - \S+ \| chu-dinh-nghia$/m.test(norm(fs.readFileSync(x, 'utf8'))));
  const q2 = v2Paths.find((x) => x !== q1);
  if (!q1 || !q2) console.log('  ? bỏ qua ca "hai module cùng chủ định nghĩa" — cần ≥ 2 prompt v2, một trong hai có bảng chu-dinh-nghia');
  else {
    const line = /^  - \S+ \| chu-dinh-nghia$/m.exec(norm(fs.readFileSync(q1, 'utf8')))[0];
    const orig = fs.readFileSync(q2, 'utf8');
    fs.writeFileSync(q2, norm(orig).replace(/^tables:\n/m, `tables:\n${line}\n`));
    const hit = check(a, p).errors.some((e) => e.includes('chủ định nghĩa — một bảng chỉ MỘT module'));
    console.log(`  ${hit ? '✓' : '✗'} phá "hai module cùng chu-dinh-nghia một bảng" → ${hit ? 'bắt được' : 'KHÔNG bắt được'}`);
    if (!hit) ok = false;
    fs.writeFileSync(q2, orig);
  }
  // ───── C1–C4 (nhất quán, CHỈ CẢNH BÁO): phá ⇒ cảnh báo đúng nhãn; ca thuận ⇒ không tăng; tắt / miễn trừ bằng featureChecks ⇒ không báo
  const cfgPath = path.join(a, 'sql-table', '_config.json');
  const sqlNames = listSqlTables(a);
  const parseF = (f) => { const t = readF(f); const pf = parseFrontMatter(t); return { fm: pf.fm, body: pf.body }; };
  const declaredOf = (fm) => (fm.tables ?? []).map((x) => path.basename(x.split('|')[0].trim(), '.sql'));
  const warnCase = (label, file, mutate, tag, needle, o = {}) => {
    if (!file) { console.log(`  ? bỏ qua "${label}" — dự án chưa có tệp chức năng phù hợp`); return; }
    const expectHit = o.expectHit !== false;
    const orig = fs.readFileSync(file, 'utf8');
    const baseCfg = fs.existsSync(cfgPath) ? fs.readFileSync(cfgPath, 'utf8') : null;
    const count = () => check(a, p).warns.filter((w) => w.includes(`[${tag}]`));
    const before = count().length;
    const mut = mutate(norm(orig));
    if (mut === norm(orig)) { console.log(`  ✗ "${label}": phép phá không đổi gì (mẫu không khớp) — selftest vô hiệu`); ok = false; return; }
    fs.writeFileSync(file, mut);
    if (o.cfg) {
      let j = {};
      try { j = JSON.parse((baseCfg ?? '{}').replace(/^﻿/, '')); } catch { j = {}; }
      const fcBase = j.featureChecks ?? {};
      j.featureChecks = { ...fcBase, ...o.cfg, exempt: { ...(fcBase.exempt ?? {}), ...(o.cfg.exempt ?? {}) } };   // gộp, không ghi đè miễn trừ sẵn có của dự án
      fs.mkdirSync(path.dirname(cfgPath), { recursive: true });
      fs.writeFileSync(cfgPath, JSON.stringify(j, null, 2));
    }
    const r = check(a, p);
    const after = r.warns.filter((w) => w.includes(`[${tag}]`));
    const hit = after.length > before && (!needle || after.some((w) => w.includes(needle)));
    const good = expectHit ? hit : after.length <= before;
    const verdict = expectHit ? (hit ? 'bắt được' : 'KHÔNG bắt được') : (good ? 'không báo (đúng)' : 'VẪN báo?!');
    console.log(`  ${good ? '✓' : '✗'} ${label} → ${verdict} (cảnh báo ${tag}: ${before} → ${after.length}; lỗi ${r.errors.length})`);
    if (!good || (r.errors.length && !o.allowErrors)) ok = false;   // allowErrors: phép phá kéo theo lỗi chéo HỢP LỆ (vd C2 thêm bảng vào tables: ⇒ prompt v2 thiếu bảng)
    fs.writeFileSync(file, orig);
    if (o.cfg) { if (baseCfg === null) fs.rmSync(cfgPath, { force: true }); else fs.writeFileSync(cfgPath, baseCfg); }
  };
  // chọn tệp / dòng phù hợp trong CHÍNH dự án đang kiểm (không nhắc tên riêng)
  let c1 = null, c4 = null;
  for (const f of ff) {
    const { fm, body } = parseF(f);
    const dec = declaredOf(fm);
    for (const r of impactRows(section(body, 'Tác động bảng') ?? '')) {
      if (!SQL_VERB_RE.test(r.op) || WAIT_RE.test(r.raw)) continue;
      const tk = r.tokens.find((t) => sqlNames.has(t) && dec.includes(t));
      if (tk && !c1) c1 = { f, id: fm.id, tk };
      const words = tk ? ddlWords(a, tk) : null;
      if (words && !c4) {
        const head = r.cols.split(/\s[—–]\s/)[0].replace(/\([^)]*\)/g, ' ');
        for (const seg of head.split(';')) for (const part of seg.split(',')) {
          const m = /^\s*`([A-Z][A-Za-z0-9]*)`\s*\.?\s*$/.exec(part);
          if (m && words.has(m[1]) && !c4) c4 = { f, col: m[1], row: r.raw };
        }
      }
    }
    if (c1 && c4) break;
  }
  warnCase('C1 bảng dùng mà bỏ khỏi tables:', c1 && path.join(featDir, c1.f), (t) => t.replace(new RegExp(`^  - sql-table/${c1.tk}\\.sql \\|.*\\n`, 'm'), ''), 'C1', c1 && c1.tk);
  warnCase('C1 miễn trừ featureChecks.exempt ⇒ không báo', c1 && path.join(featDir, c1.f), (t) => t.replace(new RegExp(`^  - sql-table/${c1.tk}\\.sql \\|.*\\n`, 'm'), ''), 'C1', null, { expectHit: false, cfg: c1 ? { exempt: { [c1.id]: ['C1'] } } : null });
  // C2: khai thêm một bảng có tệp mà "Tác động bảng" không nhắc
  let c2 = null;
  for (const f of ff) {
    if (!/^tables:\n/m.test(readF(f))) continue;          // cần dạng khối "tables:" + các dòng "  - …" (không phải "tables: []")
    const { fm, body } = parseF(f);
    const imp = section(body, 'Tác động bảng') ?? '';
    const z = [...sqlNames].find((n) => !declaredOf(fm).includes(n) && !new RegExp(`(^|[^A-Za-z0-9_])${n}([^A-Za-z0-9_]|$)`).test(imp));
    if (z) { c2 = { f, z }; break; }
  }
  warnCase('C2 khai bảng mà "Tác động bảng" không nhắc', c2 && path.join(featDir, c2.f), (t) => t.replace(/^tables:\n/m, `tables:\n  - sql-table/${c2.z}.sql | chi-doc\n`), 'C2', c2 && c2.z, { allowErrors: true });
  // C3: nhãn chờ đợt cạnh một bảng ĐÃ có tệp; nhãn [chờ A-nn] của hạ tầng lõi thì bỏ qua; tắt được bằng featureChecks.C3
  const t3 = declaredOf(parseF(withTables).fm).find((n) => sqlNames.has(n));
  const addLine = (line) => (t) => t.replace(/\n## Giao diện/, `\n${line}\n\n## Giao diện`);
  warnCase('C3 nhãn "[chờ đợt]" mà bảng đã có tệp', t3 ? f1 : null, addLine(`Bảng \`${t3}\` [chờ đợt 9] chưa có tệp ở \`sql-table/\`.`), 'C3', t3);
  warnCase('C3 nhãn [chờ A-55] hạ tầng lõi ⇒ không báo', t3 ? f1 : null, addLine(`Bảng \`${t3}\` [chờ A-55] chờ outbox của lõi.`), 'C3', null, { expectHit: false });
  warnCase('C3 tắt bằng featureChecks.C3 = off ⇒ không báo', t3 ? f1 : null, addLine(`Bảng \`${t3}\` [chờ đợt 9] chưa có tệp ở \`sql-table/\`.`), 'C3', null, { expectHit: false, cfg: { C3: 'off' } });
  // C4: đổi tên một cột trong dòng "Tác động bảng" thành tên không có trong DDL; ghi "tính ra" ở cùng đoạn ⇒ không báo
  const bad = (suffix) => (t) => t.replace(c4.row, c4.row.replace(`\`${c4.col}\``, `\`ZzKhongCoCot\`${suffix}`));
  warnCase('C4 cột không có trong DDL', c4 && path.join(featDir, c4.f), bad(''), 'C4', 'ZzKhongCoCot');
  warnCase('C4 đoạn ghi "tính ra" ⇒ không báo', c4 && path.join(featDir, c4.f), bad(', tính ra khi đọc'), 'C4', null, { expectHit: false });
  // ───── plan_no: nhiều prompt trên MỘT module_no (UNRELEASED 2026-11-21, _pending khuon-prompt-v2-nhieu-module-tren-mot-module-srs): thuận + phá + dự án cũ không đổi
  {
    const pp = path.join(tmp, 'prompts-plan');
    fs.mkdirSync(pp, { recursive: true });
    const clear = () => { for (const x of fs.readdirSync(pp)) fs.rmSync(path.join(pp, x), { force: true }); };
    const okSt = (x) => x.status !== 'hoan' && x.status !== 'cho-quyet';
    const byMod = new Map();
    for (const x of check(a, pp).features) { if (!byMod.has(x.module_no)) byMod.set(x.module_no, []); byMod.get(x.module_no).push(x); }
    const grp = [...byMod.entries()].find(([, l]) => l.filter(okSt).slice(0, 2).length === 2 && l.filter(okSt).slice(0, 2).every((x) => x.tables.length > 0));
    if (!grp) console.log('  ? bỏ qua ca plan_no — cần một module có ≥ 2 chức năng sinh được, có bảng');
    else {
      const [modNo, list] = grp;
      const gen = list.filter(okSt);
      const [f1, f2] = gen;
      const route = readConfig(a).routePrefix;
      const two = (n) => String(n).padStart(2, '0');
      const mk = (planNo, name, feats, o = {}) => {
        const used = new Map();
        for (const x of feats) for (const t of x.tables) used.set(t.path, (used.get(t.path) ?? false) || t.role !== 'chi-doc');
        const fmLines = ['---', `module: ${name}`, `module_no: ${modNo}`, ...(planNo ? [`plan_no: ${planNo}`] : []), `controller: ${name}`, `route: ${route}/${name}`, 'loai: danh-muc', 'luong: chot', 'trang_thai: chua-sinh',
          `phu_thuoc: ${o.phu ?? '[]'}`, `features: [${feats.map((x) => x.id).join(', ')}]`, 'tables:', ...[...used].map(([pth, w]) => `  - ${pth} | ${w ? 'doc-ghi' : 'chi-doc'}`), '---', ''];
        const body = ['# prompt thử', '', '## Mục tiêu', 'x', '', '## Điều kiện trước', 'x', '', '## SQL', ...[...used.keys()].map((k) => `- ${k}`), '', '## Hint', 'x', '', '## Chức năng', '| Mã | Chức năng | Trạng thái |', '|---|---|---|',
          ...feats.map((x) => `| ${x.id} | ${x.name} | ${x.status} |`), '', '## Màn hình', '| M1 | x | x | x | x | x |', '', '## Quyền cần seed', 'x', '', '## Cần kiểm', 'x', '', '## Chạy tay sau khi sinh', 'x', '', '## Còn mở', 'x', ''];
        fs.writeFileSync(path.join(pp, o.file ?? `${two(planNo ?? modNo)}-${name}.md`), [...fmLines, ...body].join('\n'));
      };
      const verdict = (label, pred, extra) => { const hit = pred(check(a, pp)); console.log(`  ${hit ? '✓' : '✗'} ${label}${hit ? '' : ' — ' + extra()}`); if (!hit) ok = false; };
      const showErr = () => check(a, pp).errors.slice(0, 3).join(' | ');
      clear(); mk(1, 'ModuleA', [f1]); mk(2, 'ModuleB', [f2]);
      verdict('plan_no thuận: hai prompt cùng module_no, chức năng rời nhau ⇒ 0 lỗi', (r) => r.errors.length === 0, showErr);
      clear(); mk(1, 'ModuleA', [f1]); mk(2, 'ModuleB', [f1]);
      verdict('plan_no phá: một chức năng ở HAI prompt ⇒ lỗi "chỉ nằm ở MỘT prompt"', (r) => r.errors.some((e) => e.includes('MỘT prompt')), showErr);
      clear(); mk(1, 'ModuleA', [f1], { file: '02-ModuleA.md' });
      verdict('plan_no phá: plan_no ≠ tiền tố tệp ⇒ lỗi', (r) => r.errors.some((e) => e.includes('plan_no 1 ≠ số trong tên tệp')), showErr);
      clear(); mk(1, 'ModuleA', [f1]); mk(1, 'ModuleB', [f2], { file: '01-ModuleB.md' });
      verdict('plan_no phá: hai tệp cùng plan_no ⇒ lỗi "trùng plan_no"', (r) => r.errors.some((e) => e.includes('trùng plan_no')), showErr);
      clear(); mk(1, 'ModuleA', [f1], { phu: '[99]' });
      verdict('plan_no: phu_thuoc trỏ module chưa có prompt ⇒ CẢNH BÁO (không lỗi)', (r) => r.errors.length === 0 && r.warns.some((w) => w.includes('chưa có tệp prompt')), showErr);
      // dự án CŨ (không plan_no): luật phủ và phu_thuoc giữ nguyên
      clear(); mk(null, 'ModuleL', [f1]);
      verdict('dự án cũ (không plan_no): thiếu chức năng của module ⇒ VẪN lỗi "không nằm ở features"', (r) => r.errors.some((e) => e.includes('không nằm ở features')), showErr);
      clear(); mk(null, 'ModuleL', gen, { phu: '[99]' });
      verdict('dự án cũ: phu_thuoc trỏ module không có tệp ⇒ VẪN lỗi', (r) => r.errors.some((e) => e.includes('không có tệp prompt tương ứng')), showErr);
      if (list.length === gen.length) { clear(); mk(null, 'ModuleL', gen); verdict('dự án cũ: một prompt phủ đủ module ⇒ 0 lỗi (không hồi quy)', (r) => r.errors.length === 0, showErr); }
      else console.log('  ? bỏ qua ca "dự án cũ phủ đủ" — module đã chọn có chức năng hoan / cho-quyet');
      clear();
    }
  }
  // ───── cổng «tài liệu đủ» (--ready): baseline SẠCH + ca phá (UNRELEASED 2026-11-21)
  {
    const planDir = path.dirname(p);
    const stub = (file, text) => { if (!fs.existsSync(file)) { fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, text); } };
    stub(path.join(planDir, 'MODULES.md'), '# stub\n');
    stub(path.join(p, 'README.md'), '# stub\n');
    const featDirT = path.join(a, 'features');
    const allF = fs.readdirSync(featDirT).filter((x) => /^F-\d\d-\d\d/.test(x)).map((x) => path.join(featDirT, x));
    for (const x of allF) fs.writeFileSync(x, fs.readFileSync(x, 'utf8').replace(/^trang_thai: de-xuat\s*$/m, 'trang_thai: chot'));
    const allP = fs.existsSync(p) ? fs.readdirSync(p).filter((x) => /^\d\d-.*\.md$/.test(x)).map((x) => path.join(p, x)) : [];
    for (const x of allP) fs.writeFileSync(x, fs.readFileSync(x, 'utf8').replace(/^luong: cho-quyet\s*$/m, 'luong: chot'));
    const rd = () => readiness(a, p, { session: false });
    const base = rd();
    const baseOk = base.ok || allP.length === 0;     // dự án chưa có prompt v2 ⇒ R3 đỏ là đúng, không tính hỏng selftest
    console.log(`  ${baseOk ? '✓' : '✗'} --ready baseline: tài liệu đủ ⇒ SẴN SÀNG${baseOk ? '' : ' — ' + base.errors.slice(0, 3).join(' | ')}`);
    if (!baseOk) ok = false;
    const flip = (label, file, from, to, expect) => {
      if (!file) { console.log(`  ? bỏ qua "${label}" — không có tệp phù hợp`); return; }
      const orig = fs.readFileSync(file, 'utf8');
      const mut = orig.replace(from, to);
      if (mut === orig) { console.log(`  ✗ "${label}": phép phá không đổi gì — selftest vô hiệu`); ok = false; return; }
      fs.writeFileSync(file, mut);
      const rr = rd();
      const hit = !rr.ok && rr.errors.some((e) => e.startsWith(expect));
      console.log(`  ${hit ? '✓' : '✗'} phá --ready "${label}" → ${hit ? 'CHƯA SẴN SÀNG (' + expect + ')' : 'KHÔNG bắt được'}`);
      if (!hit) ok = false;
      fs.writeFileSync(file, orig);
    };
    const chotF = allF.find((x) => /^trang_thai: chot\s*$/m.test(fs.readFileSync(x, 'utf8')));
    flip('một chức năng thành de-xuat', chotF, /^trang_thai: chot\s*$/m, 'trang_thai: de-xuat', 'R2');
    flip('một prompt thành luong: cho-quyet', allP[0], /^luong: chot\s*$/m, 'luong: cho-quyet', 'R3');
    const readmeP = path.join(p, 'README.md');
    const readmeText = fs.readFileSync(readmeP, 'utf8');
    fs.rmSync(readmeP);
    { const rr = rd(); const hit = !rr.ok && rr.errors.some((e) => e.startsWith('R4')); console.log(`  ${hit ? '✓' : '✗'} phá --ready "thiếu prompts/README.md" → ${hit ? 'CHƯA SẴN SÀNG (R4)' : 'KHÔNG bắt được'}`); if (!hit) ok = false; }
    fs.writeFileSync(readmeP, readmeText);
  }
  fs.rmSync(tmp, { recursive: true, force: true });
  return ok;
}

/**
 * CỔNG «TÀI LIỆU ĐỦ» cho /gen-module (UNRELEASED 2026-11-21; dev: «gen xong doc cho phần mềm mới được chạy gen-module»).
 * `/gen-module` Bước 0 chạy `check-features.mjs --ready`: chưa SẴN SÀNG ⇒ DỪNG, không sinh mã cho BẤT KỲ module nào của phần mềm.
 *   R1  kiểm khuôn (check) 0 lỗi
 *   R2  không còn chức năng `de-xuat` (AI đề xuất, dev CHƯA chốt — luật arch-features: chỉ `chot` khi dev nói «chốt»)
 *   R3  có prompt module v2, không prompt nào `luong: cho-quyet`, mọi chức năng (trừ `hoan`) thuộc MỘT prompt (features hoặc features_ngoai)
 *   R4  đủ tệp kế hoạch / kiến trúc: _plan/MODULES.md · _plan/prompts/README.md · _architecture/sql-table/_config.json · enums.md
 *   R5  phiên kiến trúc nhất quán (`scripts/arch-session/arch-session-tool.mjs check` — 0 lỗi; thiếu công cụ ⇒ cảnh báo)
 *   Cảnh báo (không chặn): chức năng `cho-quyet` (chờ quyết) · câu hỏi còn mở được nhắc ở `open` (vd Q-05 chờ pháp chế)
 */
export function readiness(archDir, promptsDir, opts = {}) {
  const r = check(archDir, promptsDir);
  const errors = [], warns = [], good = [];
  const ids = (list) => { const s = list.slice(0, 8).join(', '); return list.length > 8 ? `${s} … (+${list.length - 8})` : s; };
  const planDir = path.resolve(promptsDir, '..');

  // R1
  if (r.errors.length) errors.push(`R1 kiểm khuôn: ${r.errors.length} lỗi (chạy check-features không kèm --ready để xem chi tiết)`);
  else good.push('R1 kiểm khuôn: 0 lỗi');

  // R2
  const by = {};
  for (const f of r.features) by[f.status] = (by[f.status] ?? 0) + 1;
  const draft = r.features.filter((f) => f.status === 'de-xuat').map((f) => f.id);
  if (draft.length) errors.push(`R2 ${draft.length} chức năng còn «de-xuat» (AI đề xuất, dev chưa chốt): ${ids(draft)} → chạy /arch-features, dev nói «chốt»`);
  else good.push(`R2 chức năng: ${by.chot ?? 0}/${r.features.length} đã chốt, 0 đề xuất`);
  const waiting = r.features.filter((f) => f.status === 'cho-quyet').map((f) => f.id);
  if (waiting.length) warns.push(`${waiting.length} chức năng «cho-quyet» (nằm ngoài phạm vi sinh mã): ${ids(waiting)}`);

  // R3
  if (r.v2.length === 0) {
    errors.push('R3 chưa có prompt module v2 nào (_plan/prompts/NN-*.md) → chạy /plan-modules');
  } else {
    const waitingPrompts = r.v2.filter((x) => x.fm.luong === 'cho-quyet').map((x) => x.file);
    if (waitingPrompts.length) errors.push(`R3 ${waitingPrompts.length} prompt còn «luong: cho-quyet»: ${ids(waitingPrompts)} → làm rõ luồng với dev`);
    const covered = new Set();
    for (const x of r.v2) for (const id of [...(x.fm.features ?? []), ...(x.fm.features_ngoai ?? [])]) covered.add(id);
    const orphan = r.features.filter((f) => f.status !== 'hoan' && !covered.has(f.id));
    const uncovered = orphan.filter((f) => f.tables.length > 0).map((f) => f.id);
    const noTable = orphan.filter((f) => f.tables.length === 0).map((f) => f.id);
    if (noTable.length) warns.push(`${noTable.length} chức năng không khai bảng và không thuộc prompt nào (gen-module sinh theo bảng ⇒ không sinh): ${ids(noTable)} — ghi rõ «dùng lại lõi / ngoài phạm vi sinh mã» ở _plan/MODULES.md`);
    if (uncovered.length) errors.push(`R3 ${uncovered.length} chức năng chưa thuộc prompt nào: ${ids(uncovered)} → chạy /plan-modules`);
    if (!waitingPrompts.length && !uncovered.length) good.push(`R3 prompt: ${r.v2.length} · luong chốt · mọi chức năng có bảng (trừ hoan) đã thuộc một prompt`);
  }

  // R4
  const must = [
    [path.join(planDir, 'MODULES.md'), '_plan/MODULES.md'],
    [path.join(promptsDir, 'README.md'), '_plan/prompts/README.md'],
    [path.join(archDir, 'sql-table', '_config.json'), '_architecture/sql-table/_config.json'],
    [path.join(archDir, 'enums.md'), '_architecture/enums.md'],
  ];
  const missing = must.filter(([p]) => !fs.existsSync(p)).map(([, label]) => label);
  if (missing.length) errors.push(`R4 thiếu tệp: ${missing.join(', ')} → chạy /arch-init hoặc /plan-modules`);
  else good.push('R4 đủ tệp kế hoạch / kiến trúc (MODULES.md · prompts/README.md · sql-table/_config.json · enums.md)');

  // R5
  if (opts.session !== false) {
    const tool = path.join(root, 'scripts', 'arch-session', 'arch-session-tool.mjs');
    if (!fs.existsSync(tool)) warns.push('R5 không thấy scripts/arch-session/arch-session-tool.mjs — bỏ qua kiểm phiên kiến trúc');
    else {
      const appIdx = argv.indexOf('--app');
      const args = [tool, 'check', ...(appIdx >= 0 && argv[appIdx + 1] ? ['--app', argv[appIdx + 1]] : [])];
      const s = spawnSync(process.execPath, args, { encoding: 'utf8', timeout: 60000 });
      if (s.status !== 0) errors.push(`R5 phiên kiến trúc: arch-session-tool check thoát ${s.status} → ${(s.stdout + s.stderr).trim().split('\n').slice(-2).join(' | ')}`);
      else good.push('R5 phiên kiến trúc: arch-session-tool check 0 lỗi');
    }
  }

  // cảnh báo: câu hỏi còn mở nhắc ở `open`
  const openQ = new Map();
  for (const f of r.features) for (const q of f.open ?? []) openQ.set(q, (openQ.get(q) ?? 0) + 1);
  if (openQ.size) warns.push(`câu hỏi còn mở (dev chấp nhận đi tiếp bằng mặc định): ${[...openQ].map(([q, n]) => `${q} (${n} chức năng)`).join(', ')}`);

  return { ok: errors.length === 0, errors, warns, good, counts: by, prompts: r.v2.length };
}

function printReady(rr, label) {
  console.log(`CỔNG TÀI LIỆU cho /gen-module — ${label}`);
  for (const g of rr.good) console.log('  ✔ ' + g);
  for (const w of rr.warns) console.log('  ! ' + w);
  for (const e of rr.errors) console.log('  ✗ ' + e);
  console.log(rr.ok
    ? `KẾT LUẬN: SẴN SÀNG cho /gen-module (cảnh báo: ${rr.warns.length})`
    : `KẾT LUẬN: CHƯA SẴN SÀNG — ${rr.errors.length} lỗi. /gen-module KHÔNG được chạy cho bất kỳ module nào cho tới khi tài liệu đủ.`);
}

/** In sẵn khối bảng / SQL / Chức năng cho prompt của module `no` (hợp bảng các chức năng đang sinh; vai trò ghi ⇒ doc-ghi). */
function suggest(archDir, no) {
  const r = check(archDir, '/khong-co');
  let mine = r.features.filter((f) => String(f.module_no) === String(Number(no)) || String(f.module_no) === String(no));
  const only = opt('--features', '');             // thu về đúng các chức năng của MỘT module kế hoạch (nhiều prompt trên một module_no)
  if (only) { const pick = only.split(',').map((x) => x.trim()).filter(Boolean); mine = mine.filter((f) => pick.includes(f.id)); }
  const gen = mine.filter((f) => f.status !== 'hoan' && f.status !== 'cho-quyet');
  const outside = mine.filter((f) => !gen.includes(f));
  const used = new Map();
  for (const f of gen) for (const t of f.tables) used.set(t.path, (used.get(t.path) ?? false) || t.role !== 'chi-doc');
  console.log(`features: [${gen.map((f) => f.id).join(', ')}]`);
  console.log(`features_ngoai: [${outside.map((f) => f.id).join(', ')}]`);
  console.log('tables:');
  for (const [p, w] of [...used.entries()].sort()) console.log(`  - ${p} | ${w ? 'doc-ghi' : 'chi-doc'}`);
  console.log('\n## SQL');
  for (const [p] of [...used.entries()].sort()) console.log(`- ${p}`);
  console.log('\n## Chức năng\n| Mã | Chức năng | Trạng thái |\n|---|---|---|');
  for (const f of mine) console.log(`| ${f.id} | ${f.name} | ${f.status} |`);
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  let contractsDir;
  try { contractsDir = contractsDirFor(root, argv); } catch (e) { console.error(`Không xác định được thư mục hồ sơ hợp đồng: ${e.message}`); process.exit(2); }
  const archDir = path.resolve(opt('--arch', path.join(contractsDir, '_architecture')));
  const promptsDir = path.resolve(opt('--prompts', path.join(contractsDir, '_plan', 'prompts')));
  if (argv.includes('--suggest')) { suggest(archDir, opt('--suggest', '0')); process.exit(0); }
  if (argv.includes('--selftest')) { const ok = selftest(archDir, promptsDir); console.log(ok ? 'SELFTEST: bộ kiểm bắt được mọi kiểu phá' : 'SELFTEST: HỎNG'); process.exit(ok ? 0 : 1); }
  if (argv.includes('--ready')) { const rr = readiness(archDir, promptsDir, { session: true }); printReady(rr, path.basename(path.dirname(archDir)) === '_contracts' ? path.basename(path.dirname(path.dirname(archDir))) : contractsDir); process.exit(rr.ok ? 0 : 1); }
  const r = check(archDir, promptsDir);
  console.log(`chức năng: ${r.features.length} · prompt v2: ${r.v2.length} · lỗi: ${r.errors.length} · cảnh báo: ${r.warns.length}`);
  for (const w of r.warns) console.log('  ! ' + w);
  for (const e of r.errors) console.log('  ✗ ' + e);
  if (argv.includes('--index') && r.errors.length === 0) { writeIndex(archDir, r.features); console.log('ghi features/_index.md'); }
  process.exit(r.errors.length ? 1 : 0);
}
