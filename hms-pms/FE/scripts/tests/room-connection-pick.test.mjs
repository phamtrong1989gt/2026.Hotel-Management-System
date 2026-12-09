// =============================================================================
// room-connection-pick.test.mjs — canh hộp «Thêm phòng thông nhau» (module RoomConnection; review danh mục đợt 2 — Lô 5, decisions #12):
//   NỐI DÂY (đọc mã nguồn bằng chuỗi — component cần Angular): ô chọn phòng nạp qua bộ nạp SỐ LƯỢT bằng SearchRooms của phòng đang mở, phong bì lỗi ⇒ null,
//   gán Observable MỚI mỗi lượt; hộp ghi đè `onContextChanged` theo `pickContextEffect` + `sameHotel` (decisions #14, lessons #25): đổi khách sạn ⇒ KHOÁ hộp + báo room.blocks.hotelChanged,
//   làm mới tài khoản CÙNG khách sạn ⇒ GIỮ phòng đang chọn; chú thích câu trùng khớp máy chủ. HÀNH VI của `pickContextEffect` (kèm ca ĐỘT BIẾN nạp bản sao đã phá) + nối dây chung của HAI hộp chọn
//   (kèm ca ĐỘT BIẾN trên chuỗi mã) canh ở room-note-options.test.mjs; bộ nạp `createTurnLoader` cũng ở đó.
//   Giới hạn nói thẳng: KHÔNG dựng component / gọi BE; hành vi trên trình duyệt CHƯA KIỂM.
//   Đột biến thử trên BẢN SAO (không sửa mã thật): đặt `ROOM_CONNECTION_FE_DIR` trỏ tới bản sao thư mục module `room` đã bị phá.
//   Chạy: `node --test scripts/tests/room-connection-pick.test.mjs`.
// =============================================================================

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { APP } from './_ts-loader.mjs';
import { pickWiringProblems } from './_room-pick-wiring.mjs';

const DIR = process.env.ROOM_CONNECTION_FE_DIR || join(APP, 'features', 'main', 'room');
const raw = (...p) => readFileSync(join(DIR, ...p), 'utf8');
const code = (text) => text.replace(/<!--[\s\S]*?-->/g, '').replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '').replace(/\s\/\/.*$/gm, '');
/** Thân hàm từ `signature` tới dòng đóng `}` thụt lề hai dấu cách đầu tiên. */
const bodyOf = (text, signature) => new RegExp(`${signature}[\\s\\S]*?\\n  \\}`).exec(text)?.[0] ?? '';

const pick = code(raw('blocks', 'room-connection-pick.component.ts'));

test('NỐI DÂY ô chọn phòng: bộ nạp SỐ LƯỢT bằng SearchRooms của phòng đang mở, phong bì lỗi ⇒ null, gán Observable mới; ngOnInit gọi load', () => {
  assert.match(pick, /createTurnLoader<RoomConnectionRoomOptionDTO>\(\s*\(done\) => this\.service\.searchRooms\(this\.data\.roomId, ''\)\.pipe\(takeUntilDestroyed\(this\.destroyRef\)\)\.subscribe\(/);
  assert.match(pick, /next: \(res\) => done\(this\.responseAdapter\.mutation\(res\)\.ok \?[^\n]*: null\),\s*error: \(\) => done\(null\),/);
  assert.match(pick, /\(options\) => \{ this\.roomOptions\$ = of\(options\); this\.cdr\.markForCheck\(\); \}/);
  assert.match(bodyOf(pick, '\\n  ngOnInit\\(\\) \\{'), /this\.roomLoader\.load\(\);/);
  assert.doesNotMatch(bodyOf(pick, '\\n  ngOnInit\\(\\) \\{'), /roomOptions\$\s*=/, 'không còn gán thẳng một Observable không theo lượt (phản hồi muộn của khách sạn cũ sẽ đè)');
  assert.match(code(raw('blocks', 'room-connection-pick.component.html')), /\[filteredOptions\]="roomOptions\$"/);
});

test('NỐI DÂY đổi khách sạn: onContextChanged theo pickContextEffect + sameHotel, khoá hộp (ô chọn khoá, footer readonly, câu room.blocks.hotelChanged), Lưu bị chặn; cùng khách sạn giữ phòng đang chọn', () => {
  assert.deepEqual(pickWiringProblems(pick, code(raw('blocks', 'room-connection-pick.component.html')), { loader: 'roomLoader', ctrl: 'connectedRoomId' }), []);
  assert.match(pick, /import type \{ ContextChange \} from '@core\/services\/role-context\.service';/);
});

test('chú thích đầu tệp nêu đúng câu trùng của máy chủ «Hai phòng này đã thông nhau» (không còn «Cặp phòng đã tồn tại»)', () => {
  const header = raw('blocks', 'room-connection-pick.component.ts').split('\n').slice(0, 6).join('\n');
  assert.match(header, /«Hai phòng này đã thông nhau»/);
  assert.doesNotMatch(header, /Cặp phòng đã tồn tại/);
});
