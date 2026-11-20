// Dung script cai dat HIEN HANH cua cac bang nghiep vu tu cac tep {app_contracts}/_architecture/sql-table/<Bang>.sql.
//   node scripts/sql-table/build-install-script.mjs            -> ghi {app_contracts}/_architecture/sql/<installScriptName>
//   node scripts/sql-table/build-install-script.mjs --check [--app BDS]    -> chi kiem tep da ghi co dung bang ban sinh moi khong (exit 1 neu lech)
// Thu tu bang = thu tu hang trong sql-table/_index.md (index la noi duy nhat quy dinh thu tu; thieu / thua so voi tep .sql -> loi).
// Cau hinh RIENG DU AN: {app_contracts}/_architecture/sql-table/_config.json (khoa: projectTitle, scopeNote, installScriptName, baselineScript,
//   guardTables, collation, noForeignKeys). Khong co tep cau hinh -> mac dinh trung tinh. Cong cu KHONG chua ten bang cua du an nao.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { contractsDirFor, displayPath } from '../features/contracts-dir.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
// Hồ sơ hợp đồng của phần mềm đang làm: --app <Mã> | --contracts <thư mục> | phần mềm duy nhất / BDS mặc định (P2, D-CORE-77 Q1: src/Apps/<Mã>/_contracts) — xem scripts/features/contracts-dir.mjs.
let contractsDir;
try { contractsDir = contractsDirFor(root, process.argv.slice(2)); } catch (e) { console.error(`Khong xac dinh duoc thu muc ho so hop dong: ${e.message}`); process.exit(2); }
const arch = path.join(contractsDir, '_architecture');
const dir = path.join(arch, 'sql-table');
const check = process.argv.includes('--check');

let cfg = {};
try { cfg = JSON.parse(fs.readFileSync(path.join(dir, '_config.json'), 'utf8').replace(/^\uFEFF/, '')); } catch { /* khong co cau hinh -> mac dinh */ }
const projectTitle = cfg.projectTitle || 'Du an';
const scopeNote = cfg.scopeNote || 'schema dbo';
const installName = cfg.installScriptName || 'schema.current.sql';
const baseline = cfg.baselineScript || null;
const collation = cfg.collation || null;
const noFk = cfg.noForeignKeys !== false;
const outFile = path.join(arch, 'sql', installName);

const norm = (s) => s.replace(/\r\n/g, '\n');
const index = norm(fs.readFileSync(path.join(dir, '_index.md'), 'utf8')).replace(/<!--[\s\S]*?-->/g, ''); // bỏ chú thích HTML (mẫu ví dụ không phải dữ liệu)
const order = [...index.matchAll(/^\|\s*`(\w+)`\s*\|\s*\[\1\.sql\]/gm)].map((m) => m[1]);
const files = fs.readdirSync(dir).filter((f) => f.endsWith('.sql')).map((f) => f.slice(0, -4)).sort();
const missingInIndex = files.filter((f) => !order.includes(f));
const missingFile = order.filter((t) => !files.includes(t));
if (missingInIndex.length || missingFile.length || new Set(order).size !== order.length) {
  console.error(`_index.md lech voi cac tep .sql — thieu trong index: [${missingInIndex}] · index tro toi tep khong co: [${missingFile}] · trung: ${order.length - new Set(order).size}`);
  process.exit(1);
}
if (order.length === 0) {
  console.log('sql-table/ chua co bang nao — chua can sinh script cai dat.');
  process.exit(0);
}

const guard = (Array.isArray(cfg.guardTables) && cfg.guardTables.length ? cfg.guardTables : order.slice(0, 2));
const guardCond = guard.map((t) => `OBJECT_ID(N'dbo.${t}', N'U') IS NOT NULL`).join(' OR ');
const collationParts = collation ? collation.split('_') : null;
const collationPrefix = collationParts ? collationParts[0] : null;
const collationShow = collationParts && collationParts.length >= 2 ? `${collationParts[0]}_${collationParts[1]}_*` : collation;

const head = [];
head.push('/* =====================================================================');
head.push(`   ${installName} — ${projectTitle}: SCHEMA HIEN HANH cua ${order.length} bang nghiep vu (${scopeNote})`);
head.push('   TEP SINH TU DONG tu _contracts/_architecture/sql-table/<Bang>.sql bang scripts/sql-table/build-install-script.mjs — KHONG sua tay; sua tep bang roi chay lai.');
if (baseline) head.push(`   Khac ${baseline}: do la ban GOC; tep nay da gom cac script sua trong scripts/sql-table/migrations.txt.`);
head.push(`   - ${noFk ? 'KHONG tao FOREIGN KEY (khoa ngoai ngam dinh). ' : ''}Chay MOT LAN tren DB MOI${collation ? `, collation khuyen nghi ${collation}` : ''}:`);
head.push(`       sqlcmd -S <server> -d <db> -E -C -I -b -f 65001 -i ${installName}`);
head.push('   - Toan bo DDL nam trong MOT transaction voi XACT_ABORT ON.');
head.push('   ===================================================================== */');

const parts = [];
parts.push(`${head.join('\n')}
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO
-- Guard: chi chay 1 lan. Da co bang thi dung han.
IF ${guardCond}
BEGIN
    RAISERROR(N'Schema ${projectTitle} da ton tai: dung. Thay doi ve sau viet script migration rieng.', 16, 1);
    SET NOEXEC ON;
END;${collationPrefix ? `
IF CONVERT(sysname, DATABASEPROPERTYEX(DB_NAME(), 'Collation')) NOT LIKE N'${collationPrefix}%'
    PRINT N'Canh bao: collation DB khong phai ${collationShow}.';` : ''}
GO
BEGIN TRANSACTION;
`);
for (const t of order) {
  const body = norm(fs.readFileSync(path.join(dir, t + '.sql'), 'utf8')).replace(/\n+$/, '');
  parts.push(body + '\n');
}
parts.push(`COMMIT TRANSACTION;
GO
SET NOEXEC OFF;
GO
`);
const text = parts.join('\n');

if (check) {
  const cur = fs.existsSync(outFile) ? norm(fs.readFileSync(outFile, 'utf8')) : '';
  if (cur !== text) { console.error(`${installName} LECH so voi sql-table/ — chay: node scripts/sql-table/build-install-script.mjs`); process.exit(1); }
  console.log(`OK: ${installName} dung bang ban sinh tu sql-table/`);
} else {
  fs.mkdirSync(path.dirname(outFile), { recursive: true });
  fs.writeFileSync(outFile, text);
  console.log(`ghi ${displayPath(root, outFile)} — ${order.length} bang, ${text.split('\n').length} dong`);
}
