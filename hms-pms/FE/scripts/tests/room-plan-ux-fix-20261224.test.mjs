// =============================================================================
// room-plan-ux-fix-20261224.test.mjs — canh các sửa của «dev 2026-12-24 chốt review UX» ở module Sơ đồ phòng (chỉ FE, không đổi nghiệp vụ / BE):
//   S1b hộp kết quả lô buồng phòng: không in «· ERR-…» ở chữ chính (mã ở title), «Chưa xử lý» không kèm mã; S1e nút «Lịch sử» của hộp buồng phòng lấy chữ từ i18n;
//   S2  số lớn trong câu báo viết «1.000»; S3 tên trạng thái buồng phòng ở hộp Chi tiết dùng lại họ `room-plan.tile.*`;
//   S5  ô «Tìm phòng» giới hạn bằng maxLength của ô (không tự chặn + câu tự dựng);
//   D6a nhãn thanh đơn Theo đoàn: tên đặt phòng → tên người đặt → tên đối tác → mã đặt phòng;
//   D6b MỘT nút «Khoá phòng…» / «Mở khoá…» ở đầu hộp Chi tiết phòng, mở hộp danh sách khoá của RoomBlock, gác theo quyền RoomBlock (thiếu quyền ⇒ ẩn);
//   D10 hộp Tạo đơn: «Thuê theo giờ» là công tắc (mặc định tắt) thay cụm chọn Theo ngày / Theo giờ — đổi công tắc ⇒ đổi kiểu thuê 0 / 1.
// Hộp Chi tiết và hộp Tạo đơn chạy bằng LỚP THẬT (harness `_rp-detail-harness` / `_rp-create-harness`); phần còn lại đọc chuỗi mã. Trình duyệt: CHƯA kiểm.
// Đổi thư mục nguồn bằng ROOM_PLAN_DIR (tự kiểm đột biến trên BẢN SAO ngoài cây git).
// =============================================================================
import test from 'node:test';
import assert from 'node:assert/strict';
import { join } from 'node:path';
import { readFileSync } from './_component-source.mjs';
import { DIR, rp } from './_rp-harness.mjs';
import { openCreate } from './_rp-create-harness.mjs';
import { ROOM_BLOCK_KEYS, RoomBlockComponent, detail, openDetail, rxjs } from './_rp-detail-harness.mjs';

const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
const read = (...p) => code(readFileSync(join(DIR, ...p), 'utf8'));
const i18n = (lang) => JSON.parse(readFileSync(join(DIR, 'i18n', `${lang}.json`), 'utf8'))['room-plan'];

/** Cho vai trò hiện tại các quyền RoomBlock `names` (ví dụ ['Index', 'Create']) — mặc định của harness KHÔNG có quyền nào (fail-closed). */
const grant = (...names) => (w) => {
  Object.assign(w.roleContext.catalog, ROOM_BLOCK_KEYS);
  for (const n of names) w.roleContext.allowActions.add(ROOM_BLOCK_KEYS[`RoomBlock/${n}`]);
};
const blockOf = () => ({ blockId: 7, type: 0, reason: 'Hỏng điều hoà', startDate: '2026-03-08T00:00:00', plannedEndDate: '2026-03-09T00:00:00', effectiveFrom: '2026-03-08', isOverdue: false });

// ── D6b · nút «Khoá phòng…» / «Mở khoá…» ở đầu hộp Chi tiết phòng ────────────────────────────────

test('D6b · phòng chưa khoá + có quyền RoomBlock Index/Create ⇒ nút «Khoá phòng…» (icon lock), bấm ⇒ mở hộp danh sách khoá của đúng phòng', () => {
  const { w, view } = openDetail(detail(), grant('Index', 'Create'));
  const v = view();
  assert.equal(v.actions.length, 2, 'nút buồng phòng + nút khoá');
  const lock = v.actions[1];
  assert.deepEqual([lock.icon, lock.label, lock.out, lock.disabled], ['lock', 'room-plan.detail.lockRoom', true, false]);
  assert.equal(v.actions[0].label, 'room-plan.detail.changeHousekeeping', 'nút buồng phòng giữ nguyên, đứng trước');
  lock.click();
  assert.equal(w.dialogs.length, 1);
  assert.equal(w.dialogs[0].component, RoomBlockComponent, 'hộp CÓ SẴN của RoomBlock — không viết lại');
  assert.deepEqual(w.dialogs[0].data.room, { id: 201, code: '201', roomTypeName: 'Deluxe', floorName: 'Tầng 2', zoneName: 'Khu A' });
  assert.equal(w.dialogs[0].data.dto, null);
  assert.equal(w.dialogs[0].data.roleKey.Index, 'rb.index', 'quyền RoomBlock của vai trò, không mượn quyền module khác');
  assert.equal(w.dialogs[0].data.moduleName, 'RoomBlock');
});

test('D6b · hộp khoá đóng ⇒ đọc lại chi tiết phòng + báo màn cha nạp lại lưới (khoá hiệu lực có thể đổi)', () => {
  const { w, view } = openDetail(detail(), grant('Index', 'Create'));
  view().actions[1].click();
  assert.deepEqual([w.requests.length, w.changed], [1, 0]);
  w.dialogs[0].closed.next();
  assert.deepEqual([w.requests.length, w.changed], [2, 1]);
});

test('D6b · phòng đang khoá + quyền Index/Close ⇒ nút đổi nhãn «Mở khoá…» (icon lock_open), vẫn mở CÙNG hộp danh sách khoá', () => {
  const { w, view } = openDetail(detail({ status: 3, displayStatus: 0, block: blockOf() }), grant('Index', 'Close'));
  const lock = view().actions[1];
  assert.deepEqual([lock.icon, lock.label], ['lock_open', 'room-plan.detail.unlockRoom']);
  lock.click();
  assert.equal(w.dialogs[0].component, RoomBlockComponent);
});

test('D6b · thiếu quyền ⇒ nút ẨN (fail-closed): không có quyền RoomBlock nào · chỉ Index (thiếu Create) · phòng khoá mà thiếu Close · chỉ Create (thiếu Index)', () => {
  const cases = [
    ['không quyền RoomBlock', detail(), () => undefined],
    ['chỉ Index, chưa khoá, thiếu Create', detail(), grant('Index')],
    ['phòng khoá, có Index + Create nhưng thiếu Close', detail({ block: blockOf() }), grant('Index', 'Create')],
    ['có Create nhưng thiếu Index', detail(), grant('Create')],
  ];
  for (const [why, dto, setup] of cases) {
    const v = openDetail(dto, setup).view();
    assert.deepEqual(v.actions.map((a) => a.label), ['room-plan.detail.changeHousekeeping'], why);
  }
});

test('D6b · nút khoá chưa bấm được khi chi tiết phòng chưa về (disabled) — không mở hộp thiếu phòng', () => {
  const { comp, w } = openDetail(detail(), (world) => { grant('Index', 'Create')(world); world.answer = () => ({ subscribe: () => ({ unsubscribe: () => undefined }) }); });
  assert.equal(comp.room ?? null, null);
  const action = comp.headerActions[1];
  assert.equal(action.disabled, true);
  comp.openRoomBlock();
  assert.equal(w.dialogs.length, 0);
});

test('D6b · mã: hộp Chi tiết chỉ MỞ hộp RoomBlock qua room-plan.links (không gọi API khoá / mở khoá); nhãn có ở vi + en; không còn lời «KHÔNG nút Khoá»', () => {
  const links = read('room-plan.links.ts');
  const comp = read('detail', 'room-plan-room-detail.component.ts');
  assert.match(links, /export function openRoomBlockList\(host: RoomPlanLinkHost, room: RoomPlanRoomDetailDTO, onClosed: \(\) => void\): boolean \{/);
  assert.match(links, /host\.dialog\.open\(RoomBlockComponent, \{\s*data: \{ dto: null, roleKey, modulePrefix: 'room-block', moduleName: 'RoomBlock', room: ref \},/);
  assert.match(links, /return host\.hasRole\(keys\['Index'\]\) && host\.hasRole\(locked \? keys\['Close'\] : keys\['Create'\]\);/);
  assert.match(comp, /show: canOpenRoomBlock\(this\.links, lockKnown\)/);
  assert.ok(!/closeRoomBlock|createRoomBlock|RoomBlockService/.test(comp + links), 'không tự ghi khoá');
  for (const lang of ['vi', 'en']) assert.ok(i18n(lang).detail.lockRoom && i18n(lang).detail.unlockRoom, lang);
  assert.equal(i18n('vi').detail.lockRoom, 'Khoá phòng…');
  assert.equal(i18n('vi').detail.unlockRoom, 'Mở khoá…');
});

// ── R12-B · nút khoá giữ chỗ khi chi tiết phòng chưa về (dev 2026-12-24: «nút Khoá / Mở khoá nhảy khi room chưa có») ─────────────────────────────────

/** Mở hộp với lượt đọc CHƯA trả lời; `answer(dto)` trả lời sau. */
const openPending = (dto, ...perms) => {
  const feed = new rxjs.Subject();
  const opened = openDetail(dto, (w) => { grant(...perms)(w); w.answer = () => feed; });
  return { ...opened, answer: () => feed.next({ status: true, data: dto }) };
};
const lockButton = (v) => v.actions.find((a) => a.icon === 'lock' || a.icon === 'lock_open') ?? null;

test('R12-B · chi tiết chưa về: nút khoá HIỆN nhưng khoá, giữ đúng chỗ (sau nút buồng phòng); nạp xong KHÔNG nhảy chỗ / không đổi chỗ trong dãy nút', () => {
  const cases = [
    ['chỉ có Index + Close, phòng đang khoá', detail({ status: 3, displayStatus: 0, block: blockOf() }), ['Index', 'Close'], 'room-plan.detail.unlockRoom'],
    ['chỉ có Index + Create, phòng chưa khoá', detail(), ['Index', 'Create'], 'room-plan.detail.lockRoom'],
  ];
  for (const [why, dto, perms, finalLabel] of cases) {
    const o = openPending(dto, ...perms);
    const before = o.view();
    const placeholder = lockButton(before);
    assert.ok(placeholder, `${why}: nút phải HIỆN ngay cả khi chưa có dữ liệu`);
    assert.equal(placeholder.disabled, true, `${why}: khoá đến khi có dữ liệu`);
    assert.equal(before.actions.indexOf(placeholder), 1, `${why}: đứng sau nút buồng phòng`);
    o.answer();
    const after = o.view();
    const real = lockButton(after);
    assert.ok(real, why);
    assert.equal(real.disabled, false, why);
    assert.equal(real.label, finalLabel, why);
    assert.equal(after.actions.indexOf(real), 1, `${why}: cùng chỗ trước và sau khi nạp`);
    assert.equal(after.actions.length, before.actions.length, `${why}: số nút trong dãy không đổi`);
  }
});

test('R12-B · chưa về: không quyền Index (hoặc không có cả Khoá lẫn Mở khoá) ⇒ nút ẨN từ đầu (fail-closed, không hiện rồi biến mất); quyền chỉ đủ một chiều + phòng ở chiều kia ⇒ ẩn SAU khi biết', () => {
  for (const [why, perms] of [['không quyền RoomBlock nào', []], ['chỉ Index', ['Index']], ['Create + Close nhưng thiếu Index', ['Create', 'Close']]]) {
    const o = openPending(detail(), ...perms);
    assert.equal(lockButton(o.view()), null, `${why}: ẩn khi chưa về`);
    o.answer();
    assert.equal(lockButton(o.view()), null, `${why}: ẩn khi đã về`);
  }
  const o = openPending(detail({ block: blockOf() }), 'Index', 'Create');   // đã khoá mà chỉ có quyền Khoá ⇒ chỉ biết được sau khi nạp
  assert.ok(lockButton(o.view()), 'chưa về: giữ chỗ vì có thể là chiều Khoá');
  o.answer();
  assert.equal(lockButton(o.view()), null, 'về rồi và phòng đang khoá, thiếu Close ⇒ ẩn (fail-closed như D6b)');
});

test('R12-B · mã: canOpenRoomBlock nhận «chưa biết» (null) ⇒ Index + (Create hoặc Close); nút khoá khoá theo !room', () => {
  const links = read('room-plan.links.ts');
  const comp = read('detail', 'room-plan-room-detail.component.ts');
  assert.match(links, /export function canOpenRoomBlock\(host: RoomPlanLinkHost, locked: boolean \| null\): boolean \{/);
  assert.match(links, /if \(locked === null\) return host\.hasRole\(keys\['Index'\]\) && \(host\.hasRole\(keys\['Create'\]\) \|\| host\.hasRole\(keys\['Close'\]\)\);/);
  assert.match(comp, /const lockKnown: boolean \| null = this\.room \? locked : null;/);
  assert.match(comp, /show: canOpenRoomBlock\(this\.links, lockKnown\), disabled: !this\.room,/);
});

// ── D6a · nhãn thanh đơn ──────────────────────────────────────────────────────────────────────

test('D6a · nhãn thanh đơn Theo đoàn: tên đặt phòng → tên người đặt → tên đối tác → mã đặt phòng; Theo trạng thái = mã đặt phòng', () => {
  const { barLabel } = rp('room-plan.util');
  const bar = (over = {}) => ({ bookingReference: 'BK-9', bookingName: null, ordererFullName: null, partnerName: null, ...over });
  assert.equal(barLabel(bar({ bookingName: 'Đoàn VN', ordererFullName: 'A', partnerName: 'Công ty' }), 'group'), 'Đoàn VN');
  assert.equal(barLabel(bar({ bookingName: '  ', ordererFullName: 'Nguyễn A', partnerName: 'Công ty' }), 'group'), 'Nguyễn A');
  assert.equal(barLabel(bar({ ordererFullName: '', partnerName: 'Công ty' }), 'group'), 'Công ty');
  assert.equal(barLabel(bar(), 'group'), 'BK-9');
  assert.equal(barLabel(bar({ bookingName: 'Đoàn VN' }), 'status'), 'BK-9');
});

// ── S1b · hộp kết quả lô buồng phòng; S1e · «Lịch sử» ─────────────────────────────────────────

test('S1b · bảng kết quả lô: mã lỗi ở title, KHÔNG in «· ERR-…» cạnh lý do; «Chưa xử lý» không kèm mã; «Sao chép danh sách lỗi» vẫn mang mã', () => {
  const html = read('parts', 'hkr-body.component.html');
  assert.match(html, /<span class="g-text--sm" \[attr\.title\]="row\.errorCode \|\| null">\{\{ row\.reasonKey \| translate \}\}<\/span>/);
  assert.ok(!/\{\{\s*row\.errorCode\s*\}\}/.test(html), 'mã lỗi không lên chữ chính');
  for (const lang of ['vi', 'en']) {
    const hk = i18n(lang).hk;
    assert.ok(!/ERR-/.test(hk.result.pending), `${lang}: «chưa xử lý» không kèm mã`);
    assert.ok(!/ERR-/.test(hk.confirm.resumeMessage), `${lang}: câu «Tiếp tục» không kèm mã`);
  }
  assert.equal(i18n('vi').hk.result.pending, 'Chưa xử lý');
  assert.match(i18n('vi').hk.confirm.resumeMessage, /«Chưa xử lý»/);
});

test('S1e · nút «Lịch sử» ở đầu hộp buồng phòng lấy chữ từ i18n (không chuỗi cứng); vi + en cùng có', () => {
  const dialog = read('parts', 'room-plan-hk-dialog.component.ts');
  assert.match(dialog, /this\.translate\.instant\('room-plan\.hk\.dialog\.history'\)/);
  assert.match(dialog, /this\.translate\.instant\('room-plan\.hk\.dialog\.historyTip'\)/);
  assert.ok(!/Lịch sử|Nhật ký hành động/.test(dialog), 'không còn chữ cứng');
  for (const lang of ['vi', 'en']) assert.ok(i18n(lang).hk.dialog.history && i18n(lang).hk.dialog.historyTip, lang);
});

// ── S2 · số trong câu ─────────────────────────────────────────────────────────────────────────

test('S2 · số lớn trong câu báo của bộ chọn phòng viết «1.000» (số thứ tự chuỗi, không «1000»)', () => {
  const picker = rp('room-plan.picker');
  assert.equal(picker.sentenceNumber(1000), '1.000');
  assert.equal(picker.sentenceNumber(12345), '12.345');
  assert.equal(picker.sentenceNumber(7), '7');
  const src = read('room-plan.picker.ts');
  for (const key of ['hk.dropped', 'hk.selectedAll', 'hk.selectedAllSkipped', 'hk.selectAllTooMany']) {
    const calls = [...src.matchAll(new RegExp(`'room-plan\\.${key.replace('.', '\\.')}'[^)]*\\)`, 'g'))].map((m) => m[0]);
    assert.ok(calls.length > 0, key);
    for (const c of calls) assert.ok(/sentenceNumber\(/.test(c), `${key}: số thô trong câu: ${c}`);
  }
});

// ── S3 · tên trạng thái buồng phòng ở hộp Chi tiết ────────────────────────────────────────────

test('S3 · hộp Chi tiết đọc tên trạng thái buồng phòng từ họ `room-plan.tile.*` («Sạch», «Đã kiểm»), không còn họ riêng «Đã dọn / Đã kiểm tra»', () => {
  const body = read('detail', 'rd-body.component.ts');
  assert.match(body, /`room-plan\.tile\.\$\{ROOM_PLAN_HOUSEKEEPING_KEYS\[/);
  assert.ok(!/room-plan\.housekeeping\.\$\{/.test(body));
  const vi = i18n('vi');
  assert.equal(vi.tile.clean, 'Sạch');
  assert.equal(vi.tile.inspected, 'Đã kiểm');
  for (const lang of ['vi', 'en']) assert.deepEqual(Object.keys(i18n(lang).housekeeping), ['unknown'], `${lang}: chỉ còn câu «Không rõ»`);
  const { w, view } = openDetail(detail({ housekeepingStatus: 2 }));
  void w;
  assert.ok(view().text.includes('room-plan.tile.clean'));
});

// ── S5 · «Tìm phòng» ──────────────────────────────────────────────────────────────────────────

test('S5 · ô «Tìm phòng»: giới hạn bằng maxLength của ô; không còn nhánh tự chặn / câu tự dựng (keywordLong)', () => {
  const { ROOM_PLAN_KEYWORD_MAX } = rp('room-plan.model');
  assert.equal(ROOM_PLAN_KEYWORD_MAX, 50);
  const page = read('room-plan.component.ts');
  assert.match(page, /this\.filterOptions\['keyword'\]\.maxLength = ROOM_PLAN_KEYWORD_MAX;/);
  assert.ok(!/keywordLong|kw\.length > 50/.test(read('room-plan.search.ts')), 'nhánh tự chặn đã bỏ');
  for (const lang of ['vi', 'en']) assert.ok(!('keywordLong' in i18n(lang).err), `${lang}: câu keywordLong đã bỏ`);
});

// ── D10 · công tắc «Thuê theo giờ» ────────────────────────────────────────────────────────────

test('D10 · hộp Tạo đơn: «Thuê theo giờ» là công tắc ô thật `rentalHour` (không còn cụm chọn Theo ngày / Theo giờ); mặc định tắt', () => {
  const html = read('create', 'room-plan-create.component.html');
  assert.match(html, /<div class="ct-toggle-field"><ct-field data-field="rentalHour" type="toggle" \[options\]="controlOptions\.rentalHour" \/><\/div>/);
  assert.ok(!/type="choice"/.test(html), 'không còn nhóm nút liền khối');
  assert.ok(!/rentalOptions|rentalIcons/.test(read('create', 'room-plan-create.component.ts')));
  const { comp } = openCreate();
  assert.deepEqual([comp.form.get('rentalHour').value, comp.form.get('rentalType').value, comp.isHour], [false, 0, false]);
  assert.equal(comp.controlOptions.rentalHour.label, 'room-plan.create.rentalHour');
  assert.equal(i18n('vi').create.rentalHour, 'Thuê theo giờ');
  assert.ok(i18n('en').create.rentalHour);
});

test('D10 · bật công tắc ⇒ kiểu thuê Theo giờ (1); tắt ⇒ Theo ngày (0); đổi kiểu thuê ở chỗ khác ⇒ công tắc khớp lại', () => {
  const { comp } = openCreate();
  comp.form.get('rentalHour').setValue(true);
  assert.deepEqual([comp.form.get('rentalType').value, comp.isHour], [1, true]);
  comp.form.get('rentalHour').setValue(false);
  assert.deepEqual([comp.form.get('rentalType').value, comp.isHour], [0, false]);
  comp.form.get('rentalType').setValue(1);
  assert.equal(comp.form.get('rentalHour').value, true, 'công tắc theo kiểu thuê');
  comp.form.get('rentalType').setValue(0);
  assert.equal(comp.form.get('rentalHour').value, false);
});

test('D10 · mở hộp với khung Theo giờ từ Lịch (stay.rentalType = 1) ⇒ công tắc đã bật', () => {
  const { comp } = openCreate((w) => { w.data.stay = { checkIn: '2026-03-10T14:00', checkOut: '2026-03-10T16:00', rentalType: 1 }; });
  assert.deepEqual([comp.form.get('rentalHour').value, comp.isHour], [true, true]);
});
