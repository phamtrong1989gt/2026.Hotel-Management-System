// channel-config-wiring.test.mjs — canh NỐI DÂY của trang «Cấu hình Hotel Link» bằng cách đọc mã nguồn (component Angular không dựng được trong node thuần).
// Giới hạn: kiểm CHUỖI mã nguồn, KHÔNG dựng component / gọi BE; hình dạng trên trình duyệt: CHƯA KIỂM. Đột biến trên bản sao: CHANNEL_CONFIG_WIRING_DIR.
import test from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';

const DIR = process.env.CHANNEL_CONFIG_WIRING_DIR || join(APP, 'features', 'main', 'channel-config');
const SAMPLE = join(APP, 'features', 'sample', 'channel-config');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));
const service = read('channel-config.service.ts');
const component = read('channel-config.component.ts');
const html = read('channel-config.component.html');
const routes = code(readFileSync(join(APP, 'features', 'main', 'main.routes.ts'), 'utf8'));
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'))['channel-config'];
const bodyOf = (signature) => new RegExp(`${signature}[\\s\\S]*?\\n  \\}`).exec(component)?.[0] ?? '';

test('service: tám action đúng api.yaml; ghi qua applyMutationPipe; không tham số khách sạn', () => {
  assert.match(service, /serverAPI \+ '\/api\/main\/ChannelConfig'/);
  assert.match(service, /applyDefaultPipe\(this\.http\.get<.+>\(this\.url \+ '\/Get'\)\)/);
  for (const action of ['SetActive', 'SaveConnection', 'SaveRoomMap', 'SaveDefaults', 'SaveSchedule', 'TestConnection']) assert.match(service, new RegExp(`this\\.command\\('${action}'`), action);
  assert.match(service, /applyMutationPipe\(this\.http\.post<.+>\(this\.url \+ '\/FetchRoomTypes'/);
  assert.doesNotMatch(service, /hotelId/i);
});

test('route + guard; quyền fail-closed Index / Edit; thiếu Edit ⇒ khoá ô, ẩn nút ghi', () => {
  assert.match(routes, /path: 'channel-config',[\s\S]{0,200}ChannelConfigComponent\),\s*canDeactivate: \[unsavedChangesGuard\]/);
  assert.match(component, /moduleName = 'ChannelConfig'/);
  assert.match(component, /for \(const a of \['Index', 'Edit'\]\) this\.roleKey\[a\] \?\?= `__no-role-\$\{a\}__`/);
  assert.match(component, /if \(!this\.canEdit\) form\.disable\(\{ emitEvent: false \}\);/);
  assert.match(bodyOf('private async ready\\('), /if \(!this\.canEdit \|\| this\.busy\) return false;\s*dropServerErrors\(Object\.values\(form\.controls\)\);\s*if \(form\.valid\)/);
  assert.equal([...html.matchAll(/@if \(!viewer\) \{/g)].length, 5, 'nút của bốn thẻ và nút «Lấy loại phòng»');
});

test('bốn lệnh Lưu gửi mốc đã nạp; người khác vừa đổi ⇒ câu máy chủ rồi nạp lại (A-142)', () => {
  for (const name of ['saveConnect', 'saveRooms', 'saveDefaults', 'saveJobs']) assert.match(bodyOf(`async ${name}\\(`), /expectedUpdatedDate: this\.stamp/, name);
  assert.match(component, /private get stamp\(\): string \| null \{ return this\.dto\?\.updatedDate \?\? null; \}/);
  assert.match(bodyOf('private async send\\('), /isStaleReply\(outcome\)\) \{\s*this\.gSnack\.warn\(\{ title: outcome\.message \?\? '' \}\);\s*after\?\.\(\);\s*form\.markAsPristine\(\);\s*this\.load\(\);/);
  assert.match(bodyOf('get busy\\(\\)'), /isSaveBlocked\(\{[^}]*reloading: this\.reloading, loadFailed: this\.loadFailed \}\)/);
});

test('nạp lại giữ ô đang gõ ở thẻ khác; khung xương chỉ ở lần đầu; lỗi máy chủ về đúng ô, trùng tô cả hai dòng', () => {
  assert.match(bodyOf('private fill\\('), /if \(discard \|\| control\.pristine\) control\.reset\(value, \{ emitEvent: false \}\);/);
  assert.match(bodyOf('  load\\(\\): void'), /if \(!this\.dto\) this\.gate\.start\(\);/);
  assert.match(bodyOf('private async send\\('), /placeServerFieldError\(form, outcome\.field, outcome\.message\)\) \{\s*for \(const other of sameCodeFields\(/);
  assert.match(html, /<g-skeleton [^>]*\[class\.is-invisible\]="!gate\.shown"/);
});

test('kiểm tra kết nối: được hay hỏng đều nạp lại để dải trạng thái đổi; khoá đã lưu không hiện lại', () => {
  assert.match(bodyOf('async testConnection\\('), /else this\.gSnack\.error\([^;]*;\s*this\.load\(\);/);
  assert.match(component, /authKey: '', \[|authKey: \['',/);
  assert.match(read('channel-config.util.ts'), /authKey: '', mode: dto\.mode/);
});

test('xác nhận: đổi chế độ, tắt công tắc, bỏ ghép khi đang Chạy thật', () => {
  assert.match(bodyOf('async saveConnect\\('), /next !== this\.dto\?\.mode[\s\S]*goLive[\s\S]*goTest[\s\S]*this\.ask\(/);
  assert.match(bodyOf('async saveRooms\\('), /this\.dto\?\.mode === CHANNEL_MODE\.Live \? unmappedNamesOf/);
  assert.match(bodyOf('async saveJobs\\('), /losesPushDays\(this\.dto\?\.mode === CHANNEL_MODE\.Live, this\.dto\?\.pushDays, days\)[\s\S]*this\.ask\([\s\S]*this\.send\('jobs'/);
  assert.match(bodyOf('private toggleActive\\('), /runSwitch\([\s\S]*turnOffTitle[\s\S]*discard: \(\) => \{ if \(this\.dto\) this\.fillCards\(this\.dto, true\); \}/);
});

test('một khối bảng ghép duy nhất, bản mẫu dùng lại đúng khối đó; bảng có trackBy', () => {
  assert.equal(existsSync(join(SAMPLE, 'parts')), false);
  assert.match(readFileSync(join(SAMPLE, 'channel-config.sample.component.ts'), 'utf8'), /from '\.\.\/\.\.\/main\/channel-config\/parts\/channel-room-map-table\.component'/);
  assert.match(read('parts', 'channel-room-map-table.component.html'), /\[trackBy\]="trackRow"/);
});

test('i18n: vi và en cùng bộ khoá; nhãn công tắc «Tự kéo đơn»; mọi khoá mẫu và component dùng đều có', () => {
  const leaves = (o, p = '') => Object.entries(o).flatMap(([k, v]) => (typeof v === 'object' ? leaves(v, `${p}${k}.`) : [`${p}${k}`])).sort();
  assert.deepEqual(leaves(i18n('vi')), leaves(i18n('en')));
  assert.equal(i18n('vi').pullEnabled, 'Tự kéo đơn');
  const keys = new Set(leaves(i18n('vi')));
  for (const [, key] of html.matchAll(/'channel-config\.([\w.-]+)'/g)) if (!key.endsWith('.')) assert.ok(keys.has(key), key);
  for (const [, key] of component.matchAll(/this\.t\('([\w.-]+)'/g)) assert.ok(keys.has(key), key);
});

test('nối dây sau review: công tắc theo isSwitchLocked; khách sạn đổi thì bỏ form; nạp lại hỏng có «Thử lại»; gọi Hotel Link theo linkCallStep; trần «Giữ lại» theo dòng', () => {
  assert.match(bodyOf('private syncSwitch\\('), /isSwitchLocked\(/);
  assert.match(bodyOf('private restoreSwitch\\('), /setValue\(this\.active, \{ emitEvent: false \}\)/);
  assert.match(bodyOf('protected override onContextChanged\\('), /sameHotel\(this\.loadedDepartment, this\.roleContext\.currentDepartment\)[\s\S]*this\.dto = null;[\s\S]*form\.markAsPristine\(\);[\s\S]*this\.load\(\);/);
  assert.match(bodyOf('private loaded\\('), /finishLoad\(ok\)/);
  assert.match(html, /@if \(loadFailed\) \{[\s\S]*\(click\)="load\(\)"/);
  assert.match(bodyOf('private canCall\\('), /linkCallStep\(/);
  assert.doesNotMatch(bodyOf('private canCall\\('), /ready\(|mode/);
  assert.match(bodyOf('private syncKeep\\('), /keepLimitOf\(/);
});

test('mọi lệnh gọi máy chủ đều bỏ kết quả của khách sạn cũ khi khách sạn đổi giữa chừng', () => {
  for (const name of ['async testConnection\\(', 'async fetchRooms\\(', 'private async send\\(', 'private async sendActive\\(']) {
    const body = bodyOf(name);
    assert.match(body, /const turn = this\.hotelTurn;[\s\S]*await firstValueFrom/, name);
    assert.match(body, /if \(this\.destroyed \|\| turn !== this\.hotelTurn\) return;/, name);
  }
});
