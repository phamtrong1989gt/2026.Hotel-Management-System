// Kiểm lưu đồ quy trình ↔ danh sách key (tệp luồng, mặc định `{app_contracts}/_architecture/16_NEW_BusinessFlow.md`; {app_contracts} = `src/Apps/<Mã>/_contracts`, chọn bằng --app / --contracts — xem contracts-dir.mjs) — luật E của `_architecture/_session/rules.md`.
//   node scripts/features/check-flow-keys.mjs [--app BDS]  kiểm; in số key; exit 1 nếu có lỗi
//   node scripts/features/check-flow-keys.mjs --selftest   phá cố ý từng kiểu lỗi (suy ra từ CHÍNH tài liệu) + một bộ thử tự dựng, chứng minh bộ kiểm bắt được
//   tuỳ chọn: --arch <thư mục _architecture>  --modules <thư mục mã chứa [AuthorizePermission] (ghi đè flow.permissionSource)>
// Bản CHUẨN nằm ở `_bmad/custom/templates/architecture/tools/features/`; bản trong `scripts/features/` là bản chép (`arch-init --update-tools` / `--check-tools`).
// KHÔNG chứa tên riêng của dự án nào: mọi tên riêng nằm ở `<_architecture>/sql-table/_config.json → "flow"` (mọi khoá tuỳ chọn):
//   file                tên tệp luồng trong _architecture (mặc định 16_NEW_BusinessFlow.md)
//   actors              [{ "code": "UNIT_STAFF", "label": "Đơn vị" }, …] — code = ô "Tác nhân" ở bảng key; label = nhãn ở bảng đếm §5. Rỗng = không kiểm tên tác nhân và dòng đếm theo tác nhân
//   states              ["0","1",…] — mã trạng thái hồ sơ ở bảng trạng thái. Rỗng = không kiểm bảng trạng thái
//   noRecordRow         nhãn hàng "chưa có hồ sơ" ở bảng trạng thái (null = không có hàng đó)
//   logEnum             tên enum của cột "hành động nhật ký" trong enums.md (null = không kiểm cột đó)
//   permissionSource    thư mục mã có [AuthorizePermission] (từ gốc kho; null / không tồn tại = bỏ qua kiểm quyền trong mã)
//   permissionAttribute tên thuộc tính quyền (mặc định AuthorizePermission)
//   flowWord            từ đứng trước số luồng ở tiêu đề `### 2.n <flowWord> n — …` (mặc định "Luồng")
//   stateTableHeading   chữ nhận ra tiêu đề mục con bảng trạng thái (mặc định "Bảng trạng thái")
//   sections            { diagrams: 2, keys: 3, support: 4, counts: 5 } — số mục `## n.` của tệp luồng
// Quy ước của khuôn tệp luồng (xem `16_NEW_BusinessFlow.md.tpl`): mục lưu đồ chứa các mục con `### n.m Luồng k — Tên` mỗi mục có ≥ 1 khối mermaid; bảng key 9 cột
//   `Key | Luồng | Tác nhân | Thao tác | Từ → Sang | Hành động nhật ký | Chức năng | Quyền | Tình trạng` (mã key K01…); bảng "chức năng không đổi trạng thái" cột đầu F-NN-NN;
//   bảng đếm có các dòng "Tổng key quy trình" · "<nhãn tác nhân> (Kxx…)" · "Key theo luồng" · "Tình trạng `chot` / `hoan` / `he-thong`" · "Quyền riêng trong mã" · "Chức năng ở §3 / ở §4 / tổng `features/`".
// Tệp luồng còn dấu ⟦ (khuôn chưa điền) ⇒ đúng MỘT lỗi "chưa điền" (khung rỗng).
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { contractsDirFor, displayPath, fromLogical } from './contracts-dir.mjs';

const FENCE = String.fromCharCode(96).repeat(3);
const STATES = ['chot', 'hoan', 'he-thong'];   // tình trạng của key — từ vựng cố định của luật E2
const DEFAULTS = {
  file: '16_NEW_BusinessFlow.md', actors: [], states: [], noRecordRow: null, logEnum: null, permissionSource: null,
  permissionAttribute: 'AuthorizePermission', flowWord: 'Luồng', stateTableHeading: 'Bảng trạng thái',
  sections: { diagrams: 2, keys: 3, support: 4, counts: 5 },
};
const norm = (s) => s.replace(/\r\n/g, '\n');
const cells = (line) => line.split('|').slice(1, -1).map((c) => c.trim());
const esc = (s) => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
const keysIn = (s) => new Set(s.match(/\bK\d{2,3}\b/g) ?? []);

/** Gộp khối `flow` của `_config.json` với mặc định (khoá thiếu lấy mặc định; `sections` gộp từng khoá). */
export function mergeConfig(flow) {
  const f = flow && typeof flow === 'object' ? flow : {};
  return { ...DEFAULTS, ...f, sections: { ...DEFAULTS.sections, ...(f.sections ?? {}) } };
}

/** Cắt thân tệp thành các mục `## n. …`; khoá = số mục (chuỗi). */
function sectionsOf(text) {
  const out = {};
  let cur = null;
  for (const line of norm(text).split('\n')) {
    const m = /^##\s+(\d+)\.\s/.exec(line);
    if (m) { cur = m[1]; out[cur] = []; continue; }
    if (/^#\s/.test(line)) { cur = null; continue; }
    if (cur) out[cur].push(line);
  }
  return out;
}

/**
 * Từ các dòng của mục lưu đồ: gom khối mermaid theo mục con `### …`.
 * @returns {{heading:string, flow:number|null, keys:Set<string>, blocks:number}[]} mỗi mục con có ≥ 1 khối (keys = hợp các khối)
 */
function diagramsOf(lines, flowWord) {
  const re = new RegExp(`${esc(flowWord)}\\s+(\\d+)`);
  const groups = [];
  let cur = null;
  let inBlock = false;
  let buf = [];
  for (const line of lines) {
    const h = /^###\s+(.+)$/.exec(line);
    if (!inBlock && h) {
      const flow = re.exec(h[1]);
      cur = { heading: h[1], flow: flow ? Number(flow[1]) : null, keys: new Set(), blocks: 0 };
      groups.push(cur);
      continue;
    }
    if (!inBlock && line.startsWith(FENCE + 'mermaid')) { inBlock = true; buf = []; continue; }
    if (inBlock && line.startsWith(FENCE)) {
      inBlock = false;
      if (cur) { cur.blocks++; for (const k of keysIn(buf.join('\n'))) cur.keys.add(k); }
      continue;
    }
    if (inBlock) buf.push(line);
  }
  return groups.filter((g) => g.blocks > 0);
}

/** Tên các giá trị của enum `enumName` trong enums.md (bảng dưới tiêu đề ### `EnumName`). */
function enumNamesOf(enumsText, enumName) {
  const names = new Set();
  const head = new RegExp('^###\\s+`' + esc(enumName) + '`');
  let on = false;
  for (const line of norm(enumsText).split('\n')) {
    if (/^###\s/.test(line)) on = head.test(line);
    else if (on) { const m = /^\|\s*\d+\s*\|\s*(\w+)\s*\|/.exec(line); if (m) names.add(m[1]); }
  }
  return names;
}

/** Mọi tệp `.cs` dưới `dir` có tên bắt đầu bằng `prefix` (đệ quy, bỏ bin / obj / node_modules). */
function filesStartingWith(dir, prefix) {
  const found = [];
  if (!fs.existsSync(dir)) return found;
  for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
    const p = path.join(dir, e.name);
    if (e.isDirectory()) { if (!['bin', 'obj', 'node_modules'].includes(e.name)) found.push(...filesStartingWith(p, prefix)); }
    else if (e.name.startsWith(prefix) && e.name.endsWith('.cs')) found.push(p);
  }
  return found;
}

/**
 * Kiểm một bản tệp luồng.
 * @param {string} flowText nội dung tệp luồng
 * @param {{featureIds:Set<string>, enumNames:Set<string>|null, hasPermission:((p:string)=>boolean)|null}} ctx nguồn đối chiếu (null = bỏ qua kiểm đó)
 * @param {object} cfg cấu hình đã gộp mặc định (mergeConfig)
 * @returns {{errors:string[], keys:object[], supportIds:string[], counts:object, flows:Map}}
 */
export function check(flowText, ctx, cfg) {
  const errors = [];
  if (flowText.includes('⟦')) {
    const n = (flowText.match(/⟦/g) ?? []).length;
    return { errors: [`Tệp luồng còn là KHUÔN CHƯA ĐIỀN (${n} dấu ⟦…⟧) — điền §1–§${cfg.sections.counts} theo tài liệu quy trình đã chốt rồi chạy lại (luật E1).`], keys: [], supportIds: [], counts: null, flows: new Map() };
  }
  const S = cfg.sections;
  const sec = sectionsOf(flowText);
  const s2 = sec[S.diagrams] ?? [];
  const s3 = sec[S.keys] ?? [];
  const s4 = sec[S.support] ?? [];
  const s5lines = sec[S.counts] ?? [];
  for (const [n, what] of [[S.diagrams, 'lưu đồ'], [S.keys, 'bảng key'], [S.support, 'chức năng không đổi trạng thái'], [S.counts, 'đếm key']])
    if (!sec[n]) errors.push(`Thiếu mục "## ${n}." (${what}).`);
  const codes = cfg.actors.map((a) => a.code);

  // ── bảng key ──
  const keys = s3.filter((l) => l.startsWith('|')).map(cells).filter((c) => /^K\d{2,3}$/.test(c[0]))
    .map((c) => ({ key: c[0], flows: (c[1].match(/\d+/g) ?? []).map(Number), actor: c[2], action: c[3], fromTo: c[4], logAction: c[5], funcs: c[6], perm: c[7], state: c[8] }));
  if (keys.length === 0) errors.push(`§${S.keys} không có hàng key nào (cột đầu dạng K01).`);
  const seen = new Set();
  keys.forEach((k, i) => {
    const want = `K${String(i + 1).padStart(2, '0')}`;
    if (seen.has(k.key)) errors.push(`${k.key}: trùng mã key.`);
    seen.add(k.key);
    if (k.key !== want) errors.push(`${k.key}: mã key phải liên tục từ K01 — hàng thứ ${i + 1} đáng lẽ là ${want}.`);
    if (codes.length && !codes.includes(k.actor)) errors.push(`${k.key}: tác nhân "${k.actor}" không thuộc ${codes.join(' | ')}.`);
    if (!STATES.includes(k.state)) errors.push(`${k.key}: tình trạng "${k.state}" không thuộc ${STATES.join(' | ')}.`);
    if (k.flows.length === 0) errors.push(`${k.key}: thiếu cột Luồng (key phải nằm ở ít nhất một lưu đồ).`);
    const ids = k.funcs.match(/F-\d{2}-\d{2}/g) ?? [];
    if (ids.length === 0) errors.push(`${k.key}: thiếu chức năng F-NN-NN (mỗi key quy trình ít nhất một chức năng — luật E3).`);
    for (const id of ids) if (!ctx.featureIds.has(id)) errors.push(`${k.key}: chức năng ${id} không có tệp trong features/.`);
    if (ctx.enumNames && k.logAction !== '—') {
      for (const n of k.logAction.split('·').map((s) => s.trim()).filter(Boolean))
        if (!ctx.enumNames.has(n)) errors.push(`${k.key}: "${n}" không có trong ${cfg.logEnum} (enums.md).`);
    }
    const hasPerm = k.perm !== '—';
    if (k.state === 'chot' && !hasPerm) errors.push(`${k.key}: tình trạng chot nhưng không khai quyền Controller/Action.`);
    if (k.state !== 'chot' && hasPerm) errors.push(`${k.key}: tình trạng ${k.state} thì quyền phải là "—" (chưa dựng / hệ thống tự làm).`);
    if (hasPerm && ctx.hasPermission && !ctx.hasPermission(k.perm)) errors.push(`${k.key}: quyền ${k.perm} không có [${cfg.permissionAttribute}("${k.perm.split('/')[1]}")] trong ${k.perm.split('/')[0]}Controller*.cs.`);
  });

  // ── chức năng không đổi trạng thái ──
  const supportIds = [];
  for (const l of s4.filter((x) => x.startsWith('|'))) {
    const c = cells(l);
    if (/^F-\d{2}-\d{2}$/.test(c[0])) supportIds.push(c[0]);
  }
  const keyIds = new Set(keys.flatMap((k) => k.funcs.match(/F-\d{2}-\d{2}/g) ?? []));
  for (const id of supportIds) {
    if (!ctx.featureIds.has(id)) errors.push(`§${S.support}: ${id} không có tệp trong features/.`);
    if (keyIds.has(id)) errors.push(`§${S.support}: ${id} đã là chức năng của một key ở §${S.keys} — một chức năng chỉ ở MỘT bảng.`);
  }
  if (new Set(supportIds).size !== supportIds.length) errors.push(`§${S.support}: có chức năng liệt kê hai lần.`);
  const union = new Set([...keyIds, ...supportIds]);
  const missing = [...ctx.featureIds].filter((id) => !union.has(id)).sort();
  const extra = [...union].filter((id) => !ctx.featureIds.has(id)).sort();
  if (missing.length) errors.push(`features/ có ${missing.length} chức năng KHÔNG nằm ở §${S.keys} lẫn §${S.support}: ${missing.join(', ')} (luật E3: mọi chức năng thuộc một key hoặc là chức năng xem / phụ trợ).`);
  if (extra.length && !errors.some((e) => e.includes('không có tệp trong features/'))) errors.push(`§${S.keys}/§${S.support} nhắc chức năng không có tệp: ${extra.join(', ')}.`);

  // ── lưu đồ theo luồng ↔ cột Luồng của bảng key ──
  const diagrams = diagramsOf(s2, cfg.flowWord);
  if (diagrams.length === 0) errors.push(`§${S.diagrams} không có khối ${FENCE}mermaid nào (lưu đồ quy trình).`);
  const flowKeys = new Map();   // số luồng → hợp key của các khối
  const flowNames = new Map();  // số luồng → tên (cắt ở " (" hoặc " — ")
  for (const d of diagrams.filter((x) => x.flow !== null)) {
    const set = flowKeys.get(d.flow) ?? new Set();
    d.keys.forEach((k) => set.add(k));
    flowKeys.set(d.flow, set);
    if (!flowNames.has(d.flow)) flowNames.set(d.flow, d.heading.replace(new RegExp(`^.*?${esc(cfg.flowWord)}\\s+${d.flow}\\s*[—–-]?\\s*`), '').replace(/\s*[(—].*$/, '').trim());
  }
  const flowsInTable = new Set(keys.flatMap((k) => k.flows));
  for (const n of flowsInTable) if (!flowKeys.has(n)) errors.push(`Cột Luồng nhắc luồng ${n} nhưng §${S.diagrams} không có mục "### ${S.diagrams}.x ${cfg.flowWord} ${n} — …" chứa lưu đồ mermaid.`);
  for (const k of keys)
    for (const n of k.flows)
      if (flowKeys.has(n) && !flowKeys.get(n).has(k.key)) errors.push(`${k.key}: bảng ghi thuộc luồng ${n} nhưng lưu đồ ${cfg.flowWord} ${n} KHÔNG có ${k.key}.`);
  for (const [n, set] of flowKeys)
    for (const key of set) {
      const row = keys.find((k) => k.key === key);
      if (!row) errors.push(`${key}: có ở lưu đồ ${cfg.flowWord} ${n} nhưng KHÔNG có hàng ở bảng §${S.keys}.`);
      else if (!row.flows.includes(n)) errors.push(`${key}: có ở lưu đồ ${cfg.flowWord} ${n} nhưng cột Luồng của bảng §${S.keys} không ghi ${n}.`);
    }

  // ── bảng trạng thái: key đi ra của mỗi trạng thái = key có trạng thái đó ở cột NGUỒN của "Từ → Sang" ──
  if (cfg.states.length) {
    const alt = [...cfg.states].sort((a, b) => b.length - a.length).map(esc).join('|');
    const fromRe = new RegExp(`((?:${alt})(?:\\s*,\\s*(?:${alt}))*)\\s*→\\s*(?:${alt}|giữ)`, 'g');
    const expectedOut = new Map();   // mã trạng thái | 'none' → Set<key>
    for (const k of keys) {
      const sources = new Set();
      for (const m of k.fromTo.matchAll(fromRe)) m[1].split(',').forEach((s) => sources.add(s.trim()));
      if (sources.size === 0) sources.add('none');
      for (const s of sources) { if (!expectedOut.has(s)) expectedOut.set(s, new Set()); expectedOut.get(s).add(k.key); }
    }
    const stateTable = new Map();
    const headRe = new RegExp(esc(cfg.stateTableHeading));
    const idOf = (first) => {
      if (cfg.noRecordRow && first.startsWith(cfg.noRecordRow)) return 'none';
      return cfg.states.find((s) => first === s || first.startsWith(s + ' ')) ?? null;
    };
    let inStateTable = false;
    for (const line of s2) {
      if (/^###\s/.test(line)) { inStateTable = headRe.test(line); continue; }
      if (!inStateTable || !line.startsWith('|')) continue;
      const c = cells(line);
      const id = idOf(c[0] ?? '');
      if (id !== null) stateTable.set(id, keysIn(c[2] ?? ''));
    }
    if (stateTable.size === 0) errors.push(`§${S.diagrams} thiếu mục "### ${S.diagrams}.x ${cfg.stateTableHeading} …" (bảng trạng thái ↔ key đi ra).`);
    else {
      const wanted = [...(cfg.noRecordRow ? ['none'] : []), ...cfg.states];
      for (const id of wanted)
        if (!stateTable.has(id)) errors.push(`${cfg.stateTableHeading} thiếu hàng ${id === 'none' ? `"${cfg.noRecordRow}"` : `trạng thái ${id}`}.`);
      for (const id of stateTable.keys()) {
        const want = expectedOut.get(id) ?? new Set();
        const got = stateTable.get(id);
        const lack = [...want].filter((x) => !got.has(x));
        const over = [...got].filter((x) => !want.has(x));
        const label = id === 'none' ? `"${cfg.noRecordRow}"` : `trạng thái ${id}`;
        if (lack.length) errors.push(`${cfg.stateTableHeading}, ${label}: thiếu key ${lack.join(', ')} (theo cột "Từ → Sang" của §${S.keys}).`);
        if (over.length) errors.push(`${cfg.stateTableHeading}, ${label}: có key ${over.join(', ')} mà §${S.keys} không cho đi ra từ trạng thái này.`);
      }
    }
  }

  // ── số đếm ──
  const by = (code) => keys.filter((k) => k.actor === code).length;
  const st = (s) => keys.filter((k) => k.state === s).length;
  const flowNums = [...flowsInTable].sort((a, b) => a - b);
  const perFlow = flowNums.map((n) => keys.filter((k) => k.flows.includes(n)).length);
  const perms = new Set(keys.filter((k) => k.perm !== '—').map((k) => k.perm));
  const byActor = (cfg.actors.length ? cfg.actors : [...new Set(keys.map((k) => k.actor))].map((c) => ({ code: c, label: c }))).map((a) => ({ ...a, n: by(a.code) }));
  const counts = {
    total: keys.length, byActor, chot: st('chot'), hoan: st('hoan'), heThong: st('he-thong'), perms: perms.size,
    inKeys: keyIds.size, inSupport: supportIds.length, features: ctx.featureIds.size, flowNums, perFlow,
  };
  /** Tìm dòng bảng đếm theo nhãn, so các số đầu tiên của ô giá trị với `vals`. */
  const expect = (re, label, ...vals) => {
    const line = s5lines.find((l) => l.startsWith('|') && re.test(l));
    if (!line) { errors.push(`§${S.counts} thiếu dòng "${label}".`); return; }
    const got = ((cells(line)[1] ?? '').match(/\d+/g) ?? []).map(Number);
    if (got.length < vals.length) { errors.push(`§${S.counts} "${label}": ghi ${got.length} số nhưng cần ${vals.length} (${vals.join(' / ')}).`); return; }
    vals.forEach((v, i) => { if (got[i] !== v) errors.push(`§${S.counts} "${label}": ghi ${got[i]} nhưng bảng §${S.keys}/§${S.support} cho ${v}.`); });
  };
  if (sec[S.counts]) {
    expect(/Tổng key quy trình/, 'Tổng key quy trình', counts.total);
    if (cfg.actors.length) for (const a of byActor) expect(new RegExp(`${esc(a.label)} \\(K\\d`), a.label, a.n);
    if (flowNums.length) expect(/Key theo luồng/, 'Key theo luồng', ...perFlow);
    expect(/Tình trạng `chot` \/ `hoan` \/ `he-thong`/, 'Tình trạng chot / hoan / he-thong', counts.chot, counts.hoan, counts.heThong);
    expect(/Quyền riêng trong mã/, 'Quyền riêng trong mã', counts.perms);
    expect(/Chức năng ở §\d \/ ở §\d \/ tổng `features\/`/, 'Chức năng ở bảng key / ở bảng phụ / tổng', counts.inKeys, counts.inSupport, counts.features);
  }
  return { errors, keys, supportIds, counts, flows: flowNames };
}

/** Dựng nguồn đối chiếu từ đĩa (features/, enums.md, thư mục mã). */
function loadContext(arch, cfg, root, modulesOverride) {
  const featDir = path.join(arch, 'features');
  const featureIds = new Set((fs.existsSync(featDir) ? fs.readdirSync(featDir) : []).map((f) => /^(F-\d{2}-\d{2})-.+\.md$/.exec(f)?.[1]).filter(Boolean));
  const enumsPath = path.join(arch, 'enums.md');
  const enumNames = cfg.logEnum && fs.existsSync(enumsPath) ? enumNamesOf(fs.readFileSync(enumsPath, 'utf8'), cfg.logEnum) : null;
  const srcRel = modulesOverride ?? cfg.permissionSource;
  // `permissionSource` là đường dẫn LOGIC tính từ gốc kho (`src/Apps/BDS/BE/Modules`) ⇒ dịch ra đường dẫn thật (bố cục tách: repo của phần mềm); đường dẫn tuyệt đối (--modules) giữ nguyên.
  const srcDir = srcRel ? (path.isAbsolute(srcRel) ? path.resolve(srcRel) : path.resolve(fromLogical(root, srcRel))) : null;
  const permissionChecked = Boolean(srcDir && fs.existsSync(srcDir));
  const needleOf = (action) => `${cfg.permissionAttribute}("${action}")`;
  const hasPermission = permissionChecked
    ? (perm) => {
      const [controller, action] = perm.split('/');
      if (!controller || !action) return false;
      return filesStartingWith(srcDir, `${controller}Controller`).some((f) => fs.readFileSync(f, 'utf8').includes(needleOf(action)));
    }
    : null;
  return { featureIds, enumNames, hasPermission, permissionChecked };
}

// ───── selftest ───────────────────────────────────────────────────────────────────────────────────

/** Bộ thử tự dựng: 6 key · 3 tác nhân · 4 trạng thái · 2 luồng có key + 1 luồng xem — đủ để mọi kiểu phá đều áp dụng được. */
export function fixture() {
  const cfg = mergeConfig({
    actors: [{ code: 'STAFF_A', label: 'Bộ phận A' }, { code: 'STAFF_B', label: 'Bộ phận B' }, { code: 'Hệ thống', label: 'Hệ thống' }],
    states: ['0', '1', '2', '3'], noRecordRow: 'Chưa có hồ sơ', logEnum: 'EAct',
  });
  const mm = (body) => [FENCE + 'mermaid', 'flowchart TB', ...body, FENCE].join('\n');
  const text = [
    '# Lưu đồ thử', '',
    '## 1. Tác nhân', '', '| Tác nhân | Việc |', '|---|---|', '| A | lập |', '',
    '## 2. Lưu đồ', '',
    '### 2.1 Luồng 1 — Lập và duyệt (thử)', '', mm(['  A1["K01 Tạo"] --> A2["K02 Gửi"] --> B1["K03 Duyệt"]', '  B1 --> B2["K04 Trả về"]']), '',
    '### 2.2 Luồng 2 — Rút và đóng', '', mm(['  B1["K03 Duyệt"] --> X["K05 Rút lại"]', '  X --> S["K06 Tự đóng"]']), '',
    '### 2.3 Luồng 3 — Xem dữ liệu (không có key)', '', mm(['  V["Xem"]']), '',
    '### 2.4 Bảng trạng thái — người giữ hồ sơ và key đi ra', '',
    '| Trạng thái | Người giữ | Key đi ra |', '|---|---|---|',
    '| Chưa có hồ sơ | — | K01 |', '| 0 Nháp | Bộ phận A | K02 |', '| 1 Chờ duyệt | Bộ phận B | K03 K04 K05 |', '| 2 Đã duyệt | Hệ thống | K06 |', '| 3 Đóng | — | — |', '',
    '## 3. Bảng key (6 key)', '',
    '| Key | Luồng | Tác nhân | Thao tác | Từ → Sang | Hành động nhật ký | Chức năng | Quyền | Tình trạng |', '|---|---|---|---|---|---|---|---|---|',
    '| K01 | 1 | STAFF_A | Tạo | — → 0 | Create | F-01-01 | Rec/Edit | chot |',
    '| K02 | 1 | STAFF_A | Gửi | 0 → 1 | Submit | F-01-02 | Rec/Submit | chot |',
    '| K03 | 1 · 2 | STAFF_B | Duyệt | 1 → 2 | Approve | F-02-01 | Rec/Approve | chot |',
    '| K04 | 1 | STAFF_B | Trả về | 1 → 0 | Return | F-02-02 | Rec/Reject | chot |',
    '| K05 | 2 | STAFF_A | Rút lại (hoãn) | 1 → 3 | — | F-01-03 | — | hoan |',
    '| K06 | 2 | Hệ thống | Tự đóng | 2 → 3 | Close | F-02-03 | — | he-thong |', '',
    '## 4. Chức năng không đổi trạng thái', '',
    '| Chức năng | Tác nhân | Là gì | Vì sao không phải key |', '|---|---|---|---|',
    '| F-01-04 | STAFF_A | Danh sách | Đọc |', '| F-02-04 | STAFF_B | Chi tiết | Đọc |', '',
    '## 5. Đếm key', '', '| Chỉ số | Số |', '|---|---|',
    '| **Tổng key quy trình** | **6** |', '| — Bộ phận A (K01, K02, K05) | 3 |', '| — Bộ phận B (K03, K04) | 2 |', '| — Hệ thống (K06) | 1 |',
    '| Key theo luồng: 1 Lập và duyệt / 2 Rút và đóng | 4 / 3 |', '| Tình trạng `chot` / `hoan` / `he-thong` | 4 / 1 / 1 |', '| Quyền riêng trong mã | 4 |',
    '| Chức năng ở §3 / ở §4 / tổng `features/` | 6 / 2 / 8 |', '',
  ].join('\n');
  const perms = new Set(['Rec/Edit', 'Rec/Submit', 'Rec/Approve', 'Rec/Reject']);
  const ctx = {
    featureIds: new Set(['F-01-01', 'F-01-02', 'F-01-03', 'F-01-04', 'F-02-01', 'F-02-02', 'F-02-03', 'F-02-04']),
    enumNames: new Set(['Create', 'Submit', 'Approve', 'Return', 'Close']),
    hasPermission: (p) => perms.has(p), permissionChecked: true,
  };
  return { text, ctx, cfg };
}

/** Sửa một hàng key: `mutate(cells)` đổi mảng ô; trả tài liệu mới (null nếu không có hàng đó). Cột: 0 key · 1 luồng · 2 tác nhân · 3 thao tác · 4 từ→sang · 5 nhật ký · 6 chức năng · 7 quyền · 8 tình trạng. */
function editRow(text, key, mutate) {
  const L = text.split('\n');
  const i = L.findIndex((l) => l.startsWith(`| ${key} |`));
  if (i < 0) return null;
  const c = cells(L[i]);
  mutate(c);
  L[i] = `| ${c.join(' | ')} |`;
  return L.join('\n');
}

/** Biến đổi từng dòng nằm trong khối mermaid của mục con thuộc luồng `flowN` (cfg.flowWord). */
function mapMermaid(text, flowN, flowWord, fn) {
  const re = new RegExp(`${esc(flowWord)}\\s+${flowN}\\b`);
  let inFlow = false, inBlock = false;
  return text.split('\n').map((line) => {
    const h = /^###\s+(.+)$/.exec(line);
    if (!inBlock && h) { inFlow = re.test(h[1]); return line; }
    if (!inBlock && line.startsWith(FENCE + 'mermaid')) { inBlock = true; return line; }
    if (inBlock && line.startsWith(FENCE)) { inBlock = false; return line; }
    return inBlock && inFlow ? fn(line) : line;
  }).join('\n');
}

/**
 * Các ca phá suy ra từ CHÍNH tài liệu `text` (không dựa chữ riêng của dự án nào). Ca không áp dụng được cho tài liệu này trả `null` (bị bỏ qua, không tính là lỗi).
 * @returns {[string, string|null][]} [nhãn, tài liệu đã phá | null]
 */
function mutationsOf(text, ctx, cfg) {
  const base = check(text, ctx, cfg);
  const ks = base.keys;
  const S = cfg.sections;
  const chotKey = ks.find((k) => k.state === 'chot');
  const nonChot = ks.find((k) => k.state !== 'chot');
  const logKey = ks.find((k) => k.logAction !== '—');
  const diagrams = diagramsOf(sectionsOf(text)[S.diagrams] ?? [], cfg.flowWord);
  const inDiagram = (k, n) => diagrams.some((d) => d.flow === n && d.keys.has(k.key));
  const flowOfKey = ks.map((k) => [k, k.flows.find((n) => inDiagram(k, n))]).find(([, n]) => n !== undefined);
  const otherFlow = (() => {
    for (const k of ks) { const m = diagrams.map((d) => d.flow).find((n) => n !== null && !k.flows.includes(n)); if (m !== undefined) return [k, m]; }
    return null;
  })();
  const stateRowLine = (() => {
    if (!cfg.states.length) return null;
    const L = text.split('\n');
    const head = new RegExp(esc(cfg.stateTableHeading));
    let on = false;
    for (let i = 0; i < L.length; i++) {
      if (/^###\s/.test(L[i])) { on = head.test(L[i]); continue; }
      if (on && L[i].startsWith('|') && /\bK\d{2,3}\b/.test(cells(L[i])[2] ?? '')) return i;
    }
    return null;
  })();
  const replaceLine = (i, fn) => { const L = text.split('\n'); L[i] = fn(L[i]); return L.join('\n'); };
  const midKey = ks.length >= 3 ? ks[Math.floor(ks.length / 2)] : null;
  const supportLine = (() => { const L = text.split('\n'); return base.supportIds.length ? L.findIndex((l) => l.startsWith(`| ${base.supportIds[0]} |`)) : -1; })();
  const countsLine = (re) => text.split('\n').findIndex((l) => l.startsWith('|') && re.test(l));
  const firstNum = (line) => { const m = /\d+/.exec(cells(line)[1] ?? ''); return m ? Number(m[0]) : null; };
  /** Tăng 1 số đầu tiên của Ô GIÁ TRỊ (cột 2) của một dòng bảng đếm — không đụng nhãn ở cột 1 (nhãn có thể chứa số). */
  const bumpValue = (line) => { const c = cells(line); c[1] = c[1].replace(/\d+/, (m) => String(Number(m) + 1)); return `| ${c.join(' | ')} |`; };
  return [
    ['xoá một hàng key giữa chừng (mã key đứt quãng)', midKey ? text.split('\n').filter((l) => !l.startsWith(`| ${midKey.key} |`)).join('\n') : null],
    ['đổi quyền của một key chot sang tên không có trong mã', chotKey && ctx.hasPermission ? editRow(text, chotKey.key, (c) => { c[7] = 'Zz/KhongCoQuyenNay'; }) : null],
    ['trỏ chức năng của key đầu tới F-99-99 (không có tệp)', ks[0] ? editRow(text, ks[0].key, (c) => { c[6] = 'F-99-99'; }) : null],
    ['bỏ một chức năng khỏi bảng "không đổi trạng thái" (chức năng mồ côi)', supportLine >= 0 ? text.split('\n').filter((_, i) => i !== supportLine).join('\n') : null],
    ['bảng đếm ghi tổng key lệch 1', (() => { const i = countsLine(/Tổng key quy trình/); return i >= 0 && firstNum(text.split('\n')[i]) !== null ? replaceLine(i, bumpValue) : null; })()],
    ['một key biến khỏi lưu đồ của luồng nó thuộc về', flowOfKey ? mapMermaid(text, flowOfKey[1], cfg.flowWord, (l) => l.replace(new RegExp(`\\b${flowOfKey[0].key}\\b`, 'g'), 'Kxx')) : null],
    ['key ghi thuộc một luồng mà lưu đồ luồng đó không có', otherFlow ? editRow(text, otherFlow[0].key, (c) => { c[1] = `${c[1]} · ${otherFlow[1]}`; }) : null],
    ['lưu đồ có key lạ K99 (không có hàng ở bảng key)', (() => {
      const L = text.split('\n'); const i = L.findIndex((l) => l.startsWith(FENCE + 'mermaid')); if (i < 0) return null;
      L.splice(i + 1, 0, '  ZZ["K99 lạ"]'); return L.join('\n');
    })()],
    ['bảng trạng thái thiếu một key đi ra', stateRowLine !== null ? replaceLine(stateRowLine, (l) => l.replace(/\bK\d{2,3}\b/, '')) : null],
    ['bảng trạng thái ghi thừa một key không được đi ra', stateRowLine !== null ? replaceLine(stateRowLine, (l) => l.replace(/\|\s*$/, ' K99 |')) : null],
    ['tên enum nhật ký sai chính tả', ctx.enumNames && logKey ? editRow(text, logKey.key, (c) => { c[5] = `${c[5].split('·')[0].trim()}Zz`; }) : null],
    ['tình trạng key sai giá trị', ks[0] ? editRow(text, ks[0].key, (c) => { c[8] = 'treo'; }) : null],
    ['key hoãn / hệ thống nhưng khai quyền', nonChot ? editRow(text, nonChot.key, (c) => { c[7] = 'Rec/Edit'; }) : null],
    ['tác nhân lạ', cfg.actors.length && ks[0] ? editRow(text, ks[0].key, (c) => { c[2] = 'TAC_NHAN_LA'; }) : null],
    ['bảng đếm "Key theo luồng" ghi sai', (() => { const i = countsLine(/Key theo luồng/); return i >= 0 && firstNum(text.split('\n')[i]) !== null ? replaceLine(i, bumpValue) : null; })()],
    ['mất cả mục bảng key', text.includes(`## ${S.keys}. `) ? text.replace(`## ${S.keys}. `, `## ${S.keys + 90}. `) : null],
    ['khuôn chưa điền (còn dấu ⟦)', `${text}\n⟦chưa điền⟧\n`],
  ];
}

/** Chạy các ca phá trên một tài liệu; in kết quả; trả { applied, missed } (missed = ca áp dụng được mà KHÔNG bắt được). */
function runMutations(label, text, ctx, cfg) {
  const clean = check(text, ctx, cfg);
  if (clean.errors.length) { console.log(`  ✗ ${label}: bản gốc còn ${clean.errors.length} lỗi: ${clean.errors[0]}`); return { applied: 0, missed: 1, clean: false }; }
  console.log(`  ✓ ${label}: bản gốc sạch (${clean.keys.length} key)`);
  let applied = 0, missed = 0;
  for (const [name, mutated] of mutationsOf(text, ctx, cfg)) {
    if (mutated === null) { console.log(`    - bỏ qua (không áp dụng được): ${name}`); continue; }
    if (mutated === text) { console.log(`    ✗ phép phá KHÔNG đổi được nội dung: ${name}`); missed++; continue; }
    applied++;
    const r = check(mutated, ctx, cfg);
    if (r.errors.length) console.log(`    ✓ bắt được: ${name}  (${r.errors.length} lỗi, vd: ${r.errors[0].slice(0, 90)})`);
    else { console.log(`    ✗ KHÔNG bắt được: ${name}`); missed++; }
  }
  return { applied, missed, clean: true };
}

/** Selftest: bộ thử tự dựng (luôn chạy) + tài liệu thật của dự án (nếu đã điền, không còn dấu ⟦). */
function selftest(flowText, ctx, cfg) {
  console.log('check-flow-keys --selftest');
  const fx = fixture();
  const a = runMutations('bộ thử tự dựng', fx.text, fx.ctx, fx.cfg);
  let ok = a.clean && a.missed === 0 && a.applied >= 14;
  if (a.applied < 14) console.log(`  ✗ bộ thử tự dựng chỉ áp dụng được ${a.applied} ca phá (cần ≥ 14)`);
  if (flowText && !flowText.includes('⟦')) {
    const b = runMutations('tài liệu thật', flowText, ctx, cfg);
    ok = ok && b.clean && b.missed === 0 && b.applied >= 8;
    if (b.applied < 8) console.log(`  ✗ tài liệu thật chỉ áp dụng được ${b.applied} ca phá (cần ≥ 8)`);
  } else console.log('  - tài liệu thật chưa điền (khuôn) hoặc chưa có: chỉ chạy bộ thử tự dựng');
  return ok;
}

// ───── main ───────────────────────────────────────────────────────────────────────────────────────

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
  const argv = process.argv.slice(2);
  const opt = (name, def) => { const i = argv.indexOf(name); return i >= 0 ? argv[i + 1] : def; };
  let contractsDir;
  try { contractsDir = contractsDirFor(root, argv); } catch (e) { console.error(`Không xác định được thư mục hồ sơ hợp đồng: ${e.message}`); process.exit(2); }
  const arch = path.resolve(opt('--arch', path.join(contractsDir, '_architecture')));
  let flowCfg = null;
  try { flowCfg = JSON.parse(fs.readFileSync(path.join(arch, 'sql-table', '_config.json'), 'utf8')).flow ?? null; } catch { /* không có / hỏng ⇒ mặc định */ }
  const cfg = mergeConfig(flowCfg);
  const flowPath = path.join(arch, cfg.file);
  const ctx = loadContext(arch, cfg, root, opt('--modules', null));
  const flowText = fs.existsSync(flowPath) ? fs.readFileSync(flowPath, 'utf8') : null;

  if (argv.includes('--selftest')) process.exit(selftest(flowText, ctx, cfg) ? 0 : 1);

  if (flowText === null) { console.error(`Thiếu ${displayPath(root, flowPath)} — luật E1: tài liệu đặc tả phải có lưu đồ quy trình đủ tác nhân (khuôn: chạy \`node _bmad/tests/arch-init.mjs\`).`); process.exit(1); }
  const r = check(flowText, ctx, cfg);
  if (r.counts) {
    const c = r.counts;
    console.log(`key quy trình: ${c.total} (${c.byActor.map((a) => `${a.label} ${a.n}`).join(' · ')}) · chot ${c.chot} / hoan ${c.hoan} / he-thong ${c.heThong} · quyền riêng trong mã ${c.perms}${ctx.permissionChecked ? '' : ' (chưa kiểm quyền trong mã: không có thư mục mã)'}`);
    if (c.flowNums.length) console.log(`key theo luồng: ${c.flowNums.map((n, i) => `${n} ${r.flows.get(n) ?? ''} ${c.perFlow[i]}`.replace(/\s+/g, ' ')).join(' · ')} (một key có thể ở hai luồng)`);
    console.log(`chức năng: ${c.inKeys} thuộc key + ${c.inSupport} xem/phụ trợ = ${c.inKeys + c.inSupport} (features/ có ${c.features})`);
  }
  if (r.errors.length) { console.log(`lỗi: ${r.errors.length}`); r.errors.forEach((e) => console.log('  ✗ ' + e)); process.exit(1); }
  console.log('lỗi: 0');
}
