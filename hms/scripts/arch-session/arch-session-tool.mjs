#!/usr/bin/env node
// arch-session-tool.mjs v0.2 — "bộ não local" cho phiên KIẾN TRÚC (`<ARCH_DIR>/_session`): tra cứu rẻ thay vì đọc nguyên decisions.md.
//   brief  : tóm lược đầu phiên (≤ ~60 dòng): việc kế tiếp, 5 quyết định mới, câu hỏi còn mở, cảnh báo
//   index  : sinh `decisions.index.md` (MÁY SINH — không sửa tay): mỗi quyết định A một dòng + câu hỏi Q còn mở
//   get ID…: in NGUYÊN hàng của quyết định (A-45, Q-71…) — thay cho đọc cả tệp
//   find …  : tìm từ khoá (không phân biệt dấu) trong decisions.md, in mã + tiêu đề + đoạn trích
//   open    : liệt kê câu hỏi Q còn mở (⚠)
//   next    : in số A-n và Q-n KẾ TIẾP (đọc ngay trước khi ghi, tránh trùng giữa các phiên)
//   check   : kiểm tính toàn vẹn (trùng mã, hàng hỏng, ngày sai, chỉ mục cũ, tệp quá nặng); exit 1 khi có lỗi
// Chỉ ĐỌC decisions.md và resume.md; chỉ GHI `decisions.index.md` (lệnh index). Không git, không mạng.
// Dùng (ở thư mục DỰ ÁN, bản chép của bộ khung tại scripts/arch-session/):
//   node scripts/arch-session/arch-session-tool.mjs <lệnh> --app <Mã phần mềm>
//   tuỳ chọn thay --app: --contracts <thư mục hồ sơ hợp đồng> | --arch <thư mục _architecture> | --dir <thư mục _session>
//   (chọn thư mục như check-features: xem ../features/contracts-dir.mjs)
// Tự kiểm: node scripts/arch-session/arch-session-tool.mjs --selftest
// Bản chuẩn: _bmad/custom/templates/architecture/tools/arch-session/ (sửa ở đó rồi arch-init --update-tools); chuẩn: _bmad/custom/arch-session-standard.md

import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import crypto from 'node:crypto';
import { fileURLToPath } from 'node:url';
import { contractsDirFor } from '../features/contracts-dir.mjs';

const TOOL_VERSION = '0.2';
const PROJECT_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');   // scripts/arch-session → gốc dự án
const ROW_WARN = 4000;        // hàng dài hơn thế ⇒ WARN (nên chuyển chi tiết sang tệp riêng)
const ROW_INFO = 1500;        // ngưỡng đề xuất cho hàng MỚI
const RESUME_WARN_BYTES = 8192;

const A_RE = /^\| (A-\d+) \| (\S+) \| (.*) \| ([^|]*) \|\s*$/;
const Q_RE = /^\| (Q-\d+) \| (.*) \|\s*$/;
const ROW_START = /^\| (A|Q)-\d+ \|/;

const norm = (s) => s.replace(/\r\n/g, '\n');
const sha = (s) => crypto.createHash('sha256').update(norm(s)).digest('hex').slice(0, 12);
const fold = (s) => s.normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/đ/g, 'd').replace(/Đ/g, 'D').toLowerCase();
const cut = (s, n) => (s.length > n ? s.slice(0, n - 1).trimEnd() + '…' : s);
const num = (id) => parseInt(id.split('-')[1], 10);

function clean(s) {
  return s.replace(/\[([^\]]+)\]\([^)]*\)/g, '$1').replace(/\*\*/g, '').replace(/`/g, '').replace(/\s+/g, ' ').trim();
}
function titleOf(text, max = 100) {
  let s = text.replace(/^[✔⚠✅◐]\s*/u, '');
  const m = s.match(/^\*\*(.+?)\*\*/);
  if (m) {
    const bold = clean(m[1]);
    if (bold.length >= 45) return cut(bold, max);
    // tiêu đề in đậm ngắn ("Mục tiêu và phạm vi") không nói nội dung: nối với đoạn đầu phía sau
    const rest = clean(s.slice(m[0].length)).replace(/^[\s.:;—-]+/, '');
    return cut(rest ? `${bold.replace(/[.:]$/, '')} — ${rest}` : bold, max);
  }
  return cut(clean(s), max);
}
function labelShow(raw) {
  const m = raw.match(/thay bởi (A-\d+)/);
  return m ? `↷${m[1]}` : labelOf(raw);
}
function labelOf(raw) {
  const t = raw.trim();
  if (t.startsWith('✅')) return '✅';
  if (t.startsWith('◐')) return '◐';
  if (t.startsWith('⚠')) return '⚠';
  return '—';
}
function refsOf(id, text) {
  const set = new Set((text.match(/\b[AQ]-\d{1,3}\b/g) || []).filter((x) => x !== id));
  return [...set].sort((a, b) => a[0].localeCompare(b[0]) || num(a) - num(b));
}

export function parseDecisions(src) {
  const lines = norm(src).split('\n');
  const rows = []; const bad = [];
  lines.forEach((line, i) => {
    if (!ROW_START.test(line)) return;
    let m = line.match(A_RE);
    if (m && m[1].startsWith('A-')) { rows.push({ kind: 'A', id: m[1], date: m[2], text: m[3], labelRaw: m[4], raw: line, line: i + 1 }); return; }
    m = line.match(Q_RE);
    if (m && m[1].startsWith('Q-')) {
      const t = m[2];
      const d = t.match(/\((\d{4}-\d{2}-\d{2})/) || t.match(/(\d{4}-\d{2}-\d{2})/);
      const status = t.startsWith('✔') ? 'closed' : t.startsWith('⚠') ? 'open' : 'other';
      rows.push({ kind: 'Q', id: m[1], date: d ? d[1] : '-', text: t, status, raw: line, line: i + 1 });
      return;
    }
    bad.push({ line: i + 1, head: line.slice(0, 40) });
  });
  return { rows, bad };
}

function sections(resume) {
  const out = {}; let cur = null;
  for (const l of norm(resume).split('\n')) {
    const h = l.match(/^## (.+)/);
    if (h) { cur = h[1].trim(); out[cur] = []; continue; }
    if (cur) out[cur].push(l);
  }
  return out;
}

function indexText(parsed, srcSha) {
  const A = parsed.rows.filter((r) => r.kind === 'A');
  const Qo = parsed.rows.filter((r) => r.kind === 'Q' && r.status !== 'closed');
  const Qc = parsed.rows.filter((r) => r.kind === 'Q' && r.status === 'closed').length;
  const L = [];
  L.push(`<!-- GENERATED by arch-session-tool ${TOOL_VERSION} index — KHÔNG sửa tay. src=decisions.md sha=${srcSha} A=${A.length} Q=${parsed.rows.length - A.length} -->`);
  L.push('# Chỉ mục quyết định');
  L.push('');
  L.push('> Mỗi quyết định một dòng. Nội dung đầy đủ: `node scripts/arch-session/arch-session-tool.mjs get A-45 --app <Mã>`; tìm từ khoá: `find <từ>`. Nhãn: ✅ dev chốt · ◐ AI đề xuất · ⚠ còn mở · — khác.');
  L.push('');
  L.push('## A — quyết định');
  L.push('| # | Ngày | Nhãn | Tiêu đề | Liên quan |');
  L.push('|---|---|---|---|---|');
  for (const r of A) {
    const rf = refsOf(r.id, r.text);
    L.push(`| ${r.id} | ${r.date} | ${labelShow(r.labelRaw)} | ${titleOf(r.text).replace(/\|/g, '/')} | ${rf.slice(0, 4).join(', ')}${rf.length > 4 ? ` +${rf.length - 4}` : ''} |`);
  }
  L.push('');
  L.push(`## Q — câu hỏi còn mở (${Qo.length}; ${Qc} đã đóng không liệt kê — dùng \`get Q-nn\`)`);
  L.push('| # | Ngày | Tiêu đề | Liên quan |');
  L.push('|---|---|---|---|');
  for (const r of Qo) {
    const rf = refsOf(r.id, r.text);
    L.push(`| ${r.id} | ${r.date} | ${titleOf(r.text).replace(/\|/g, '/')} | ${rf.slice(0, 4).join(', ')}${rf.length > 4 ? ` +${rf.length - 4}` : ''} |`);
  }
  return L.join('\n') + '\n';
}

function load(dir) {
  const dp = path.join(dir, 'decisions.md');
  if (!fs.existsSync(dp)) return { err: `không thấy ${dp}` };
  const src = fs.readFileSync(dp, 'utf8');
  const rp = path.join(dir, 'resume.md');
  const resume = fs.existsSync(rp) ? fs.readFileSync(rp, 'utf8') : null;
  return { dp, rp, src, resume, parsed: parseDecisions(src), size: Buffer.byteLength(src) };
}

function indexState(dir, srcSha) {
  const ip = path.join(dir, 'decisions.index.md');
  if (!fs.existsSync(ip)) return { state: 'missing', ip };
  const head = fs.readFileSync(ip, 'utf8').split(/\r?\n/)[0];
  const m = head.match(/sha=([0-9a-f]+)/);
  return { state: m && m[1] === srcSha ? 'fresh' : 'stale', ip, size: fs.statSync(ip).size };
}

export function run(argv, out = (s) => process.stdout.write(s + '\n')) {
  const args = argv.slice();
  const cmd = args.shift();
  const opt = {}; const rest = [];
  while (args.length) {
    const a = args.shift();
    if (a === '--dir') opt.dir = args.shift();
    else if (a === '--arch') opt.dir = path.join(args.shift(), '_session');
    else if (a === '--app') opt.app = args.shift();
    else if (a === '--contracts') opt.contracts = args.shift();
    else if (a === '--strict') opt.strict = true;
    else if (a === '--today') opt.today = args.shift();
    else if (a === '--root') opt.root = args.shift();
    else rest.push(a);
  }
  if (!cmd || !['brief', 'index', 'get', 'find', 'open', 'next', 'check'].includes(cmd)) {
    out('Dùng: arch-session-tool <brief|index|get ID…|find từ…|open|next|check> --dir <…/_session> (hoặc --arch <…/_architecture>)  |  --selftest');
    return 2;
  }
  if (!opt.dir) {
    opt.auto = true;
    try {
      const pass = [];
      if (opt.app) pass.push('--app', opt.app);
      if (opt.contracts) pass.push('--contracts', opt.contracts);
      opt.dir = path.join(contractsDirFor(opt.root || PROJECT_ROOT, pass), '_architecture', '_session');
    } catch (e) { out(`Không xác định được thư mục kiến trúc: ${e.message}\nChỉ rõ bằng --app <Mã>, --contracts <thư mục>, --arch <thư mục _architecture> hoặc --dir <thư mục _session>`); return 2; }
  }
  const d = load(opt.dir);
  if (d.err) { out(d.err + (opt.auto ? `\nThư mục do công cụ tự dò; chỉ rõ bằng --app <Mã>, --contracts, --arch hoặc --dir` : '')); return 2; }
  const { parsed } = d;
  const srcSha = sha(d.src);
  const A = parsed.rows.filter((r) => r.kind === 'A');
  const Q = parsed.rows.filter((r) => r.kind === 'Q');
  const Qopen = Q.filter((r) => r.status !== 'closed');
  const today = opt.today || new Date().toISOString().slice(0, 10);

  if (cmd === 'index') {
    const txt = indexText(parsed, srcSha);
    const ip = path.join(opt.dir, 'decisions.index.md');
    fs.writeFileSync(ip, txt);
    out(`đã ghi ${ip}: ${A.length} quyết định A + ${Qopen.length} câu hỏi mở (${Buffer.byteLength(txt)} byte, so với decisions.md ${d.size} byte = ${(d.size / Buffer.byteLength(txt)).toFixed(1)}×)`);
    return 0;
  }

  if (cmd === 'get') {
    if (!rest.length) { out('Thiếu mã: get A-45 [Q-71 …]'); return 2; }
    let code = 0;
    for (const raw of rest) {
      const id = raw.toUpperCase().replace(/^([AQ])(\d)/, '$1-$2');
      const r = parsed.rows.find((x) => x.id === id);
      if (!r) { out(`KHÔNG CÓ ${id} (A: 1…${A.length ? num(A[A.length - 1].id) : 0}, Q: 1…${Q.length ? num(Q[Q.length - 1].id) : 0})`); code = 1; continue; }
      out(r.raw);
    }
    return code;
  }

  if (cmd === 'find') {
    if (!rest.length) { out('Thiếu từ khoá: find <từ> [<từ>…] (mọi từ phải có mặt)'); return 2; }
    const terms = rest.map(fold);
    let n = 0;
    for (const r of parsed.rows) {
      const f = fold(r.text);
      if (!terms.every((t) => f.includes(t))) continue;
      n++;
      const at = f.indexOf(terms[0]);
      const snip = clean(r.text.slice(Math.max(0, at - 40), at + 80));
      const tag = r.kind === 'A' ? labelShow(r.labelRaw) : r.status === 'closed' ? '✔' : '⚠';
      out(`${r.id} ${tag} ${titleOf(r.text, 70)}  …${snip}…`);
      if (n >= 25) { out('(dừng ở 25 kết quả — thu hẹp từ khoá)'); break; }
    }
    if (!n) out('không có kết quả');
    return n ? 0 : 1;
  }

  if (cmd === 'open') {
    for (const r of Qopen) out(`${r.id} ${r.date} ${titleOf(r.text, 110)}`);
    out(`(${Qopen.length} câu hỏi mở / ${Q.length})`);
    return 0;
  }

  if (cmd === 'next') {
    const nA = A.length ? Math.max(...A.map((r) => num(r.id))) + 1 : 1;
    const nQ = Q.length ? Math.max(...Q.map((r) => num(r.id))) + 1 : 1;
    out(`A-${nA}  Q-${nQ}  (ngày ${today}; đọc lại ngay trước khi ghi nếu có phiên khác đang chạy)`);
    return 0;
  }

  if (cmd === 'check') {
    const errs = []; const warns = [];
    const seen = new Map();
    for (const r of parsed.rows) {
      if (seen.has(r.id)) errs.push(`trùng mã ${r.id} (dòng ${seen.get(r.id)} và ${r.line})`); else seen.set(r.id, r.line);
      if (r.kind === 'A' && !/^\d{4}-\d{2}-\d{2}$/.test(r.date)) errs.push(`${r.id}: ngày không đúng dạng YYYY-MM-DD ("${r.date}")`);
      if (r.kind === 'A' && labelOf(r.labelRaw) === '—' && !/thay/.test(r.labelRaw)) warns.push(`${r.id}: nhãn lạ "${r.labelRaw.trim()}" (dùng ✅ ◐ ⚠ hoặc "— thay bởi A-nn")`);
      if (r.raw.length > ROW_WARN) warns.push(`${r.id}: hàng ${r.raw.length} ký tự (> ${ROW_WARN}) — chuyển chi tiết sang tệp riêng, hàng chỉ giữ tóm lược + liên kết`);
    }
    for (const b of parsed.bad) errs.push(`dòng ${b.line} bắt đầu như một quyết định nhưng sai khuôn: "${b.head}…"`);
    for (const k of ['A', 'Q']) {
      const ids = parsed.rows.filter((r) => r.kind === k).map((r) => num(r.id));
      for (let i = 1; i < ids.length; i++) if (ids[i] <= ids[i - 1]) { warns.push(`${k}: ${k}-${ids[i]} đứng sau ${k}-${ids[i - 1]} (không tăng dần)`); break; }
      const set = new Set(ids); const miss = [];
      for (let i = 1; i <= Math.max(0, ...ids); i++) if (!set.has(i)) miss.push(`${k}-${i}`);
      if (miss.length) warns.push(`${k}: thiếu số ${miss.slice(0, 6).join(', ')}${miss.length > 6 ? '…' : ''}`);
    }
    const allIds = new Set(parsed.rows.map((r) => r.id));
    for (const r of parsed.rows) for (const x of refsOf(r.id, r.text)) if (!allIds.has(x) && num(x) > 0 && num(x) <= 999 && (x.startsWith('A-') || x.startsWith('Q-'))) { warns.push(`${r.id} nhắc ${x} nhưng không có hàng ${x}`); break; }
    // conventions.md: mỗi dòng gạch đầu dòng phải dẫn mã quyết định CÓ THẬT (chống bịa / chống lệch sau khi đổi mã)
    const cp = path.join(opt.dir, 'conventions.md');
    let convInfo = '';
    if (fs.existsSync(cp)) {
      const cl = norm(fs.readFileSync(cp, 'utf8')).split('\n');
      let bullets = 0;
      cl.forEach((l, i) => {
        if (!/^- /.test(l)) return;
        bullets++;
        const ids = l.match(/\b[AQ]-\d{1,3}\b/g) || [];
        if (!ids.length) warns.push(`conventions.md dòng ${i + 1}: không dẫn mã quyết định (A-nn / Q-nn)`);
        for (const id of new Set(ids)) if (!allIds.has(id)) errs.push(`conventions.md dòng ${i + 1}: dẫn ${id} nhưng decisions.md không có hàng ${id}`);
      });
      convInfo = ` · conventions.md ${bullets} dòng quy ước (${Buffer.byteLength(fs.readFileSync(cp, 'utf8'))} byte)`;
    } else warns.push('chưa có conventions.md (quy ước đã chốt gom một chỗ — agent mới phải tự tìm trong decisions.md)');
    const ix = indexState(opt.dir, srcSha);
    if (ix.state !== 'fresh') (opt.strict ? errs : warns).push(`chỉ mục ${ix.state === 'missing' ? 'CHƯA CÓ' : 'CŨ'} — chạy: arch-session-tool index --dir …`);
    if (d.resume && Buffer.byteLength(d.resume) > RESUME_WARN_BYTES) warns.push(`resume.md ${Buffer.byteLength(d.resume)} byte (> ${RESUME_WARN_BYTES}) — phần "Đã làm" cũ nên chuyển sang log phiên; resume chỉ giữ trạng thái + việc kế tiếp`);
    if (!d.resume) warns.push('không có resume.md');
    const longInfo = parsed.rows.filter((r) => r.raw.length > ROW_INFO).length;
    out(`kiểm decisions: A=${A.length} Q=${Q.length} (mở ${Qopen.length}) · ${d.size} byte · chỉ mục ${ix.state}${convInfo}${longInfo ?` · ${longInfo} hàng > ${ROW_INFO} ký tự (đề xuất hàng mới ≤ ${ROW_INFO})` : ''}`);
    for (const e of errs) out(`  ✗ ${e}`);
    for (const w of warns) out(`  ! ${w}`);
    out(`lỗi: ${errs.length} · cảnh báo: ${warns.length}`);
    return errs.length ? 1 : 0;
  }

  if (cmd === 'brief') {
    const L = [];
    const head = d.resume ? (norm(d.resume).split('\n').find((l) => l.startsWith('# ')) || '# (resume)') : '# (không có resume.md)';
    L.push(`BRIEF ${head.slice(2)} — ${today}`);
    const lab = { '✅': 0, '◐': 0, '⚠': 0, '—': 0 };
    A.forEach((r) => { lab[labelOf(r.labelRaw)]++; });
    L.push(`Quyết định: ${A.length} A (✅ ${lab['✅']} · ◐ ${lab['◐']} · ⚠ ${lab['⚠']} · khác ${lab['—']}) · ${Q.length} Q (mở ${Qopen.length}) · decisions.md ${(d.size / 1024).toFixed(0)} KB — ĐỪNG đọc nguyên tệp; dùng get / find / index.`);
    const ix = indexState(opt.dir, srcSha);
    L.push(`Chỉ mục: ${ix.state === 'fresh' ? `mới (${ix.size} byte)` : ix.state === 'missing' ? 'CHƯA CÓ — chạy index' : 'CŨ — chạy index'}`);
    if (d.resume) {
      const sec = sections(d.resume);
      const nk = Object.keys(sec).find((k) => /^Việc kế tiếp/i.test(k));
      L.push('');
      L.push('— Việc kế tiếp (resume.md) —');
      if (nk) {
        const items = sec[nk].filter((l) => l.trim());
        items.slice(0, 8).forEach((l) => L.push('  ' + cut(clean(l), 220)));
        if (items.length > 8) L.push(`  …(+${items.length - 8} dòng ở resume.md)`);
      } else L.push('  (resume.md không có mục "Việc kế tiếp")');
      if (Buffer.byteLength(d.resume) > RESUME_WARN_BYTES) L.push(`  ! resume.md ${(Buffer.byteLength(d.resume) / 1024).toFixed(0)} KB — nặng hơn mức nên có (${RESUME_WARN_BYTES / 1024} KB)`);
    }
    L.push('');
    L.push('— 5 quyết định mới nhất —');
    A.slice(-5).reverse().forEach((r) => L.push(`  ${r.id} ${r.date} ${labelShow(r.labelRaw)} ${titleOf(r.text, 110)}`));
    L.push('');
    L.push(`— Câu hỏi còn mở (${Qopen.length}) —`);
    Qopen.slice(-12).forEach((r) => L.push(`  ${r.id} ${titleOf(r.text, 105)}`));
    if (Qopen.length > 12) L.push(`  …(+${Qopen.length - 12} cũ hơn: lệnh open)`);
    L.push('');
    L.push('Tra cứu: get A-45 · find <từ> · open · next (số kế tiếp) · check');
    L.forEach((l) => out(l));
    return 0;
  }
  return 2;
}

// ───────────────────────── selftest ─────────────────────────
function selftest() {
  let fail = 0;
  const ok = (name, cond, extra = '') => { console.log(`${cond ? 'OK ' : 'LỖI'} ${name}${cond ? '' : ' ' + extra}`); if (!cond) fail++; };
  const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'arch-session-'));
  const cap = (args) => { const buf = []; const code = run(args, (s) => buf.push(s)); return { code, text: buf.join('\n') }; };
  const A = (n, date, text, lab) => `| A-${String(n).padStart(2, '0')} | ${date} | ${text} | ${lab} |`;
  const base = [
    '# Quyết định — thử', '', '| # | Ngày | Quyết định | Nhãn |', '|---|---|---|---|',
    A(1, '2026-11-20', '**Dựng khung kiến trúc bằng công cụ khởi tạo.** Chi tiết [rules](rules.md).', '✅'),
    A(2, '2026-11-20', '**Phạm vi:** 15 module, thay A-01 một phần. Đọc SRS tại chỗ.', '◐'),
    A(3, '2026-11-21', '**Đổi tên bảng Phòng** vì xung đột; xem Q-02.', '✅'),
    '', '## Còn mở (chờ dev)', '| # | Câu hỏi |', '|---|---|',
    '| Q-01 | ✔ **Đã đóng** (2026-11-20) → A-02: phạm vi đã rõ. |',
    '| Q-02 | ⚠ **Có nên đổi tên bảng Phòng không — dev quyết** (2026-11-21; mặc định giữ) → A-03 |',
  ];
  fs.writeFileSync(path.join(tmp, 'decisions.md'), base.join('\n') + '\n');
  fs.writeFileSync(path.join(tmp, 'resume.md'), ['# Resume — dự án thử', '', '## Việc kế tiếp', '1. Dev duyệt Q-02.', '2. Làm GĐ 5.', '', '## Không đụng', '- lõi'].join('\n') + '\n');

  let r = cap(['check', '--dir', tmp]);
  ok('check: chưa có chỉ mục ⇒ cảnh báo, không lỗi', r.code === 0 && /CHƯA CÓ/.test(r.text), r.text);
  r = cap(['check', '--dir', tmp, '--strict']);
  ok('check --strict: chưa có chỉ mục ⇒ lỗi', r.code === 1, r.text);
  r = cap(['index', '--dir', tmp]);
  ok('index ghi được', r.code === 0 && fs.existsSync(path.join(tmp, 'decisions.index.md')), r.text);
  const ixt = fs.readFileSync(path.join(tmp, 'decisions.index.md'), 'utf8');
  ok('chỉ mục có 3 A + 1 Q mở, Q đã đóng không liệt kê', /\| A-03 \|/.test(ixt) && /\| Q-02 \|/.test(ixt) && !/\| Q-01 \|/.test(ixt), ixt);
  ok('chỉ mục: tiêu đề lấy từ phần in đậm, liên quan có mã', /Đổi tên bảng Phòng/.test(ixt) && /\| A-03 \|[^\n]*Q-02/.test(ixt), ixt);
  r = cap(['check', '--dir', tmp, '--strict']);
  ok('check --strict: chỉ mục mới ⇒ sạch', r.code === 0, r.text);
  r = cap(['get', 'A-02', 'q02', '--dir', tmp]);
  ok('get in nguyên hàng, nhận cả dạng gõ tắt q02', r.code === 0 && /Phạm vi:\*\* 15 module/.test(r.text) && /Q-02/.test(r.text), r.text);
  r = cap(['get', 'A-99', '--dir', tmp]);
  ok('get mã không có ⇒ exit 1 và nêu khoảng hợp lệ', r.code === 1 && /KHÔNG CÓ A-99/.test(r.text), r.text);
  r = cap(['find', 'phong', 'ten', '--dir', tmp]);
  ok('find không phân biệt dấu, mọi từ phải có', r.code === 0 && /A-03/.test(r.text) && !/A-02/.test(r.text), r.text);
  r = cap(['open', '--dir', tmp]);
  ok('open chỉ liệt kê câu hỏi mở', /Q-02/.test(r.text) && !/Q-01/.test(r.text) && /\(1 câu hỏi mở \/ 2\)/.test(r.text), r.text);
  r = cap(['next', '--dir', tmp, '--today', '2026-12-01']);
  ok('next = A-4 Q-3', /A-4\s+Q-3/.test(r.text), r.text);
  r = cap(['brief', '--dir', tmp, '--today', '2026-12-01']);
  ok('brief có việc kế tiếp, quyết định mới nhất, câu hỏi mở', /Dev duyệt Q-02/.test(r.text) && /A-03 2026-11-21/.test(r.text) && /Q-02/.test(r.text) && r.text.split('\n').length <= 30, r.text);

  // ca phá
  const orig = fs.readFileSync(path.join(tmp, 'decisions.md'), 'utf8');
  fs.writeFileSync(path.join(tmp, 'decisions.md'), orig + A(3, '2026-11-21', '**Hàng trùng mã**', '✅') + '\n');
  r = cap(['check', '--dir', tmp]);
  ok('CA PHÁ: trùng mã A-03 ⇒ lỗi', r.code === 1 && /trùng mã A-03/.test(r.text), r.text);
  ok('CA PHÁ: sửa decisions mà chưa index ⇒ báo chỉ mục CŨ', /chỉ mục CŨ/.test(r.text), r.text);
  fs.writeFileSync(path.join(tmp, 'decisions.md'), orig + '| A-04 | 2026-11-21 | thiếu cột nhãn |\n');
  r = cap(['check', '--dir', tmp]);
  ok('CA PHÁ: hàng sai khuôn ⇒ lỗi', r.code === 1 && /sai khuôn/.test(r.text), r.text);
  fs.writeFileSync(path.join(tmp, 'decisions.md'), orig + A(4, '21/11/2026', '**Ngày sai dạng**', '✅') + '\n');
  r = cap(['check', '--dir', tmp]);
  ok('CA PHÁ: ngày sai dạng ⇒ lỗi', r.code === 1 && /YYYY-MM-DD/.test(r.text), r.text);
  fs.writeFileSync(path.join(tmp, 'decisions.md'), orig + A(6, '2026-11-21', '**Nhảy số**; nhắc A-77', '✅') + '\n');
  r = cap(['check', '--dir', tmp]);
  ok('CA PHÁ: nhảy số A-06 + nhắc A-77 không có ⇒ cảnh báo, không lỗi', r.code === 0 && /thiếu số A-4, A-5/.test(r.text) && /nhắc A-77/.test(r.text), r.text);
  fs.writeFileSync(path.join(tmp, 'decisions.md'), orig + A(4, '2026-11-21', '**Hàng quá dài** ' + 'x'.repeat(4200), '◐') + '\n');
  r = cap(['check', '--dir', tmp]);
  ok('CA PHÁ: hàng > 4000 ký tự ⇒ cảnh báo', r.code === 0 && /A-04: hàng \d+ ký tự/.test(r.text), r.text);
  fs.writeFileSync(path.join(tmp, 'resume.md'), '# R\n\n## Việc kế tiếp\n' + ('dòng dài '.repeat(100) + '\n').repeat(12));
  r = cap(['check', '--dir', tmp]);
  ok('CA PHÁ: resume.md quá nặng ⇒ cảnh báo', /resume\.md \d+ byte/.test(r.text), r.text);
  fs.writeFileSync(path.join(tmp, 'decisions.md'), orig);
  fs.writeFileSync(path.join(tmp, 'conventions.md'), '# Quy ước\n\n- Giữ mã trạng thái phẳng (A-02).\n- Dòng không dẫn mã nào.\n- Dẫn mã không có (A-88).\n');
  r = cap(['check', '--dir', tmp]);
  ok('CA PHÁ: conventions dẫn A-88 không có ⇒ lỗi', r.code === 1 && /dẫn A-88 nhưng decisions\.md không có/.test(r.text), r.text);
  ok('CA PHÁ: conventions có dòng không dẫn mã ⇒ cảnh báo', /dòng 4: không dẫn mã/.test(r.text), r.text);
  ok('conventions: dòng dẫn A-02 hợp lệ không bị báo', !/dòng 3:/.test(r.text), r.text);
  // dò thư mục: --contracts trỏ thẳng; --arch; thiếu cả ba (kho thử không có src/Apps) ⇒ dùng <gốc>/_contracts
  const fake = fs.mkdtempSync(path.join(os.tmpdir(), 'arch-session-root-'));
  const sess = path.join(fake, '_contracts', '_architecture', '_session');
  fs.mkdirSync(sess, { recursive: true });
  fs.copyFileSync(path.join(tmp, 'decisions.md'), path.join(sess, 'decisions.md'));
  r = cap(['open', '--contracts', path.join(fake, '_contracts')]);
  ok('dò thư mục: --contracts <hồ sơ hợp đồng> ⇒ đọc <hồ sơ>/_architecture/_session', r.code === 0 && /Q-02/.test(r.text), r.text);
  r = cap(['open', '--arch', path.join(fake, '_contracts', '_architecture')]);
  ok('dò thư mục: --arch <_architecture> ⇒ đọc <_architecture>/_session', r.code === 0 && /Q-02/.test(r.text), r.text);
  r = cap(['open', '--root', fake]);
  ok('dò thư mục: không chỉ rõ, kho thử ⇒ <gốc>/_contracts/_architecture/_session', r.code === 0 && /Q-02/.test(r.text), r.text);
  r = cap(['open', '--root', path.join(fake, 'khong-co')]);
  ok('ca phá: gốc không có hồ sơ kiến trúc ⇒ exit 2 và nêu cách chỉ rõ', r.code === 2 && /Không xác định|không thấy/.test(r.text) && /--app|--dir/.test(r.text), r.text);
  fs.rmSync(fake, { recursive: true, force: true });
  r = cap(['brief', '--dir', path.join(tmp, 'khong-co')]);
  ok('thiếu thư mục ⇒ exit 2', r.code === 2, r.text);

  // tiêu đề in đậm ngắn được nối với đoạn đầu; hàng bị thay hiện ↷A-nn
  const tmp2 = fs.mkdtempSync(path.join(os.tmpdir(), 'arch-session-'));
  fs.writeFileSync(path.join(tmp2, 'decisions.md'), [
    A(1, '2026-11-20', '**Nguồn chuẩn khi lệch** (câu 3). SRS đọc tại chỗ, không chép.', '— thay bởi A-02'),
    A(2, '2026-11-21', '**Nguồn chuẩn khi lệch (đổi)** SRS chép vào repo.', '✅'), ''].join('\n'));
  cap(['index', '--dir', tmp2]);
  const ix2 = fs.readFileSync(path.join(tmp2, 'decisions.index.md'), 'utf8');
  ok('tiêu đề ngắn nối đoạn đầu ("Nguồn chuẩn khi lệch — (câu 3)…")', /Nguồn chuẩn khi lệch — \(câu 3\)\. SRS đọc tại chỗ/.test(ix2), ix2);
  ok('hàng bị thay hiện ↷A-02 ở cột nhãn', /\| A-01 \| 2026-11-20 \| ↷A-02 \|/.test(ix2), ix2);
  fs.rmSync(tmp2, { recursive: true, force: true });

  fs.rmSync(tmp, { recursive: true, force: true });
  console.log(fail ? `SELFTEST: ${fail} ca LỖI` : 'SELFTEST: bộ kiểm bắt được mọi kiểu phá');
  return fail ? 1 : 0;
}

if (process.argv[1] && fileURLToPath(import.meta.url) === path.resolve(process.argv[1])) {
  if (process.argv.includes('--selftest')) process.exit(selftest());
  process.exit(run(process.argv.slice(2)));
}
