// channel-sync.push-flow.ts — CHUỖI ĐẨY TAY: đọc bảng → áp → so → hỏi → đọc lại → so → gửi (F-16-05, R-16-05-5). Không Angular: màn thật đưa phụ thuộc vào,
// test `scripts/tests/channel-sync-push-flow.test.mjs` chạy thật với phụ thuộc giả và đếm lệnh gửi.
import { changedKeys } from './channel-sync.util';
import type { PushTarget } from './channel-sync.util';
import type { ChannelSyncRoomDTO } from './channel-sync.model';

export interface PushBoard { mode: number; notReady: string | null; pushUntil?: string | null; rooms: ChannelSyncRoomDTO[]; }

export interface PushFlow<TBoard extends PushBoard> {
  /** Bảng đang hiện. */
  shown: () => TBoard | null;
  /** Đọc bảng mới nhất; null = không đọc được. */
  read: () => Promise<TBoard | null>;
  apply: (board: TBoard) => void;
  /** Ô sẽ gửi theo bảng đang hiện. */
  targets: () => PushTarget[];
  invalid: () => boolean;
  /** Tô đỏ và đưa con trỏ tới ô sai. */
  showInvalid: () => Promise<void>;
  confirm: (targets: PushTarget[], board: TBoard) => Promise<boolean>;
  send: (targets: PushTarget[]) => Promise<void>;
  /** Đã rời màn / đổi khách sạn / đổi khoảng ngày: bỏ lượt, không nói gì. */
  stale: () => boolean;
  readFailed: () => void;
  /** Không gửi vì số hoặc chế độ vừa đổi; `key` = ô đổi đầu tiên ('' = không chỉ được ô nào). */
  changed: (what: 'numbers' | 'mode', key: string) => void;
}

/** Chỉ gửi khi số PMS của ô định đẩy và chế độ vẫn đúng như lúc người dùng bấm OK. */
export async function runPush<TBoard extends PushBoard>(flow: PushFlow<TBoard>): Promise<void> {
  const before = flow.targets();
  if (!before.length) return;
  const seen = flow.shown()?.rooms ?? [];
  const fresh = await flow.read();
  if (flow.stale()) return;
  if (!fresh) { flow.readFailed(); return; }
  flow.apply(fresh);
  if (fresh.notReady) return;
  const targets = flow.targets();
  const moved = changedKeys(seen, fresh.rooms, [...before, ...targets].map((t) => t.key));
  if (moved.length) { flow.changed('numbers', moved[0]); return; }
  // Quỹ phòng co lại dưới số đang gõ mà số PMS không đổi: ô sai, không im lặng.
  if (flow.invalid()) { await flow.showInvalid(); return; }
  // Mọi ô định đẩy vừa bị khoá (rút «Số ngày đẩy trước») hoặc hết khác kênh: nói ra, không im lặng.
  if (!targets.length) { flow.changed('numbers', ''); return; }
  if (!(await flow.confirm(targets, fresh)) || flow.stale()) return;
  // Hộp xác nhận có thể mở rất lâu: đọc lại, khác thì không gửi số cũ.
  const last = await flow.read();
  if (flow.stale()) return;
  if (!last) { flow.readFailed(); return; }
  flow.apply(last);
  const later = changedKeys(fresh.rooms, last.rooms, targets.map((t) => t.key));
  if (last.mode !== fresh.mode) { flow.changed('mode', later[0] ?? ''); return; }
  // Vừa bị tắt / mất cấu hình: màn đã tự hiện tình trạng đó.
  if (last.notReady) return;
  if (later.length || last.pushUntil !== fresh.pushUntil) { flow.changed('numbers', later[0] ?? ''); return; }
  if (flow.invalid()) { await flow.showInvalid(); return; }
  await flow.send(targets);
}
