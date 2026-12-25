// =============================================================================
// #151 (dev CHỐT 2026-12-11) — lưới «Phòng & giá» của chi tiết đơn NHÓM THEO LOẠI PHÒNG: đơn từ 2 loại ⇒ mỗi loại một dòng nhóm (ô chọn cả nhóm, không tiền),
// cột «Loại phòng» gộp vào cột «Phòng»; đơn một loại ⇒ như cũ. Chạy hàm thuần + mã THẬT của thành viên component (`_grid-box.mjs`); không dựng DOM.
// =============================================================================

import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from './_component-source.mjs';
import { join } from 'node:path';
import { constLiteral, detailBox, gridFixture, gridMods } from './_grid-box.mjs';
import { DIR } from './_box-harness.mjs';

const cleanups = [];
let u;
before(async () => { u = await gridMods(cleanups); });
after(() => Promise.all(cleanups.map((c) => c())));

const view = (id, roomTypeId, typeName, room = { id, ok: true }) => ({ id, typeName, room, grid: { roomTypeId } });
const head = (typeId, members) => ({ id: -1000 - typeId, members: members.map((x) => x.id) });

test('groupByRoomType: dưới 2 loại ⇒ giữ nguyên; từ 2 loại ⇒ nhóm theo thứ tự danh mục, giữ thứ tự cũ trong nhóm, loại lạ đứng cuối', () => {
  const rows = [view(1, 7, 'Standard đôi'), view(2, 3, 'Deluxe'), view(3, 7, 'Standard đôi'), view(4, 99, 'Lạ'), view(5, 3, 'Deluxe')];
  assert.deepEqual(u.groupByRoomType(rows, [], head), rows);
  assert.deepEqual(u.groupByRoomType(rows, [3], head), rows);
  assert.deepEqual(u.groupByRoomType(rows, [3, 7], head).map((x) => x.id), [-1003, 2, 5, -1007, 1, 3, -1099, 4]);
  assert.deepEqual(u.groupByRoomType([], [3, 7], head), []);
});

const box = (over = {}) => detailBox(mods(), ['refreshGrid('], {
  grid: { ...gridFixture(), rows: [{ id: 1 }, { id: 2 }, { id: 3 }].map((x) => ({ ...gridFixture().rows[0], reservationRoomId: x.id })) },
  systemDate: null, rooms: [], knownRooms: new Map(), drafts: new Map(), shownCols: [], allNights: false, rowViews: [], gridRows: [], gridFooter: undefined, legend: [], headerCache: null, stayInfo: null,
  rowView: (row) => view(row.reservationRoomId, row.reservationRoomId === 2 ? 7 : 3, row.reservationRoomId === 2 ? 'Standard đôi' : 'Deluxe'), buildStayInfo: () => [],
  translate: { instant: (key, p) => `${key}|${p.type}|${p.n}` }, ...over,
}, { FILLER_ROW: constLiteral('FILLER_ROW') });
const mods = () => u;

test('refreshGrid: đơn nhiều loại ⇒ chèn dòng nhóm (chữ «loại · n phòng», không tiền, không bấm được) rồi hàng đệm; rowViews chỉ giữ phòng', () => {
  const x = box({ groupedByType: true, roomTypeItems: [{ id: 3, name: 'Deluxe' }, { id: 7, name: 'Standard đôi' }] });
  x.refreshGrid();
  assert.deepEqual(x.gridRows.map((r) => r.id), [-1003, 1, 3, -1007, 2, -1]);
  const group = x.gridRows[0];
  assert.equal(group.group.title, 'reservation.grid.groupTitle|Deluxe|2');
  assert.deepEqual(group.group.rooms.map((r) => r.id), [1, 3]);
  assert.equal(group.filler, true, 'ô còn lại vẽ rỗng, bấm dòng không chọn phòng');
  for (const k of ['serviceText', 'paidText', 'folioText']) assert.equal(group[k], '', `dòng nhóm không tiền (${k})`);
  assert.deepEqual(x.rowViews.map((r) => r.id), [1, 2, 3]);
});

test('refreshGrid: đơn một loại ⇒ không dòng nhóm', () => {
  const x = box({ groupedByType: false, roomTypeItems: [{ id: 3, name: 'Deluxe' }] });
  x.refreshGrid();
  assert.deepEqual(x.gridRows.map((r) => r.id), [1, 2, 3, -1]);
});

test('buildGridColumns: nhóm ⇒ bỏ cột «Loại phòng», cột «Phòng» rộng bằng hai cột cũ cộng phần dư; một loại ⇒ giữ nguyên', () => {
  const cols = (groupedByType) => {
    const x = detailBox(u, ['private buildGridColumns('], { grid: gridFixture(), systemDate: null, allNights: true, editing: false, gridStickyEnd: 3, nightWidth: 110, typeFind: {}, groupedByType, refreshGrid() {} });
    x.buildGridColumns();
    return x.gridColumns;
  };
  const grouped = cols(true);
  assert.deepEqual(grouped.slice(0, 5).map((c) => c.key), ['sel', 'room', 'status', 'guests', 'times']);
  assert.equal(grouped[1].width, `calc(${u.GRID_LEFT_COLS[1].width}px + var(--rv-type-w, ${u.GRID_LEFT_COLS[3].width}px))`, 'cột gộp = «Phòng» + phần màn đo cho «Loại phòng»');
  const plain = cols(false);
  assert.deepEqual(plain.slice(0, 5).map((c) => c.key), ['sel', 'room', 'status', 'type', 'guests']);
  assert.equal(plain[1].width, `${u.GRID_LEFT_COLS[1].width}px`);
});

test('Ô chọn ở dòng nhóm: chọn / bỏ đúng các phòng CHỌN ĐƯỢC của nhóm, giữ phòng đã chọn ở nhóm khác', () => {
  const x = detailBox(u, ['toggleGroup(', 'groupIds(', 'groupSelection('], {
    batchSelected: new Set([9]), maxRooms: 100, batchLimitHit: false, groupClick: null, batchSelectable: (r) => !!r?.ok,
    cdr: { detectChanges() {}, markForCheck() {} }, syncBatchModel() {},
  });
  const row = { id: -1003, group: { rooms: [{ id: 1, ok: true }, { id: 3, ok: true }, { id: 4, ok: false }, null] } };
  assert.deepEqual(x.groupIds(row), [1, 3]);
  x.toggleGroup(row, true);
  assert.deepEqual([...x.batchSelected].sort((a, b) => a - b), [1, 3, 9]);
  assert.equal(x.groupSelection(x.groupIds(row)).all, true);
  x.toggleGroup(row, false);
  assert.deepEqual([...x.batchSelected], [9]);
});

test('Mẫu: dòng nhóm vẽ ô chọn và tên nhóm TRƯỚC nhánh hàng đệm; phòng trong nhóm thụt vào', () => {
  const html = readFileSync(join(DIR, 'detail', 'reservation-detail.component.html'), 'utf8');
  const cell = (key) => html.slice(html.indexOf(`gSimpleCell="${key}"`), html.indexOf('</ng-template>', html.indexOf(`gSimpleCell="${key}"`)));
  assert.ok(cell('sel').indexOf('@if (row.group)') >= 0 && cell('sel').indexOf('@if (row.group)') < cell('sel').indexOf('rv-filler'));
  assert.match(cell('sel'), /\(ngModelChange\)="toggleGroup\(row, \$event\)"/);
  assert.match(cell('room'), /@if \(row\.group\) \{\s*<span class="g-text--strong">\{\{ row\.group\.title \}\}<\/span>\s*\} @else if \(!row\.filler\)/);
  assert.match(cell('room'), /\[class\.rv-indent\]="groupedByType"/);
});
