// folio.room-due.util.ts — HÀM THUẦN của hộp «Tiền phòng» của MỘT đơn (F-08-06, decisions #104; không Angular, test bằng node — scripts/tests/folio-room-due.test.mjs):
//   gộp bản xem trước của BỐN loại (tiền đêm · tiền giờ · phí Check-in sớm · phí Check-out muộn) thành một danh sách khoản CÒN THIẾU, tích sẵn khoản ghi được, chia lô để ghi, đọc kết quả.
//   Số tiền từng khoản LUÔN do máy chủ tính (RoomChargePreview); ở đây chỉ gộp, sắp, cộng các khoản đang tích và chia lô.
import { FOLIO_BATCH_RESULT, FOLIO_ROOM_CHARGE_BINDINGS, FOLIO_ROW_CODES, FolioBatchResultDTO, FolioRoomChargeLinePayload, FolioRoomChargePreviewDTO, FolioRoomChargeRowDTO } from './folio.model';
import { canPickRoomCharge } from './folio.dot3.util';

/** Một khoản tiền phòng còn thiếu. `key` = loại + phòng-đơn (một phòng có thể có hai khoản: tiền đêm và phí Check-in sớm). */
export interface RoomDueRow {
  key: string;
  binding: string;
  row: FolioRoomChargeRowDTO;
  /** Dòng như lúc nạp, để trả lại khi người dùng bỏ giờ ra đã nhập. */
  loaded: FolioRoomChargeRowDTO;
  /** Giờ ra người dùng nhập cho khoản này («yyyy-MM-ddTHH:mm»); null = chưa nhập. */
  time: string | null;
  /** Đã nhập giờ ra nhưng máy chủ cho biết giờ đó không phát sinh khoản này. */
  noFee: boolean;
}

/** Danh sách khoản của một lần nạp. */
export interface RoomDueList {
  /** Ngày hệ thống các số tiền được tính theo; null ⇒ khách sạn chưa có ngày hệ thống. */
  date: string | null;
  rows: RoomDueRow[];
  /** Số khoản của ngày này đã ghi trước đó (không liệt kê). */
  already: number;
  /** Loại chưa gán dịch vụ nên không tính được. */
  unconfigured: string[];
  /** Số dòng tối đa của một lô. */
  perBatch: number;
}

/** Một lô gửi máy chủ: cùng loại; có giờ ra nhập tay thì lô chỉ một dòng (máy chủ nhận giờ ra cho đúng một phòng). */
export interface RoomDueBatch { binding: string; lines: FolioRoomChargeLinePayload[]; checkoutTime: string | null }

/** Khoản không ghi được của một lần gửi: loại + phòng để gọi tên, mã + câu của máy chủ. */
export interface RoomDueIssue { binding: string; reservationRoomId: number; code: string | null; message: string | null }

/** Kết quả gộp các lô của một lần bấm Ghi. */
export interface RoomDueOutcome { posted: number; total: number; duplicate: number; issues: RoomDueIssue[]; dayStopped: boolean }

/** Khoá của một khoản. */
export function roomDueKey(binding: string, reservationRoomId: number): string { return `${binding}|${reservationRoomId}`; }

/** Thứ tự loại trong một phòng: tiền đêm · tiền giờ · Check-in sớm · Check-out muộn. */
function bindingOrder(binding: string): number { return (FOLIO_ROOM_CHARGE_BINDINGS as readonly string[]).indexOf(binding); }

/** Xếp theo số phòng (9 trước 10; chưa gán phòng xuống cuối), cùng phòng thì theo loại. */
function compareDue(a: RoomDueRow, b: RoomDueRow): number {
  const [x, y] = [a.row.roomCode ?? null, b.row.roomCode ?? null];
  if ((x === null) !== (y === null)) return x === null ? 1 : -1;
  return (x ?? '').localeCompare(y ?? '', undefined, { numeric: true }) || a.row.reservationRoomId - b.row.reservationRoomId || bindingOrder(a.binding) - bindingOrder(b.binding);
}

/** Gộp các trang xem trước của bốn loại: bỏ khoản đã ghi (chỉ đếm), giữ khoản ghi được, khoản chờ giờ ra và khoản lỗi để người dùng thấy còn gì chưa ghi. */
export function roomDueList(previews: readonly FolioRoomChargePreviewDTO[]): RoomDueList {
  const rows: RoomDueRow[] = [];
  const unconfigured = new Set<string>();
  let already = 0;
  for (const p of previews) {
    if (p.notConfiguredMessage) unconfigured.add(p.bindingCode);
    for (const row of p.rows ?? []) {
      if (row.rowCode === FOLIO_ROW_CODES.Duplicate) already++;
      else rows.push({ key: roomDueKey(p.bindingCode, row.reservationRoomId), binding: p.bindingCode, row, loaded: row, time: null, noFee: false });
    }
  }
  return {
    date: previews.find((p) => p.systemDate)?.systemDate ?? null, rows: rows.sort(compareDue), already, unconfigured: [...unconfigured],
    perBatch: Math.max(1, Math.min(...previews.map((p) => p.maxRowsPerBatch || 100), 100)),
  };
}

/** Khoản đang được tích: ghi được và người dùng chưa bỏ tích (mặc định tích sẵn mọi khoản ghi được). */
export function isDuePicked(item: RoomDueRow, off: ReadonlySet<string>): boolean { return canPickRoomCharge(item.row) && !off.has(item.key); }

/** Số khoản và tổng tiền đang tích. */
export function dueSummary(rows: readonly RoomDueRow[], off: ReadonlySet<string>): { count: number; total: number } {
  const picked = rows.filter((r) => isDuePicked(r, off));
  return { count: picked.length, total: picked.reduce((sum, r) => sum + (r.row.total as number), 0) };
}

/** Tích / bỏ tích một khoản; trả TẬP MỚI. */
export function toggleDue(off: ReadonlySet<string>, key: string): Set<string> {
  const next = new Set(off);
  if (!next.delete(key)) next.add(key);
  return next;
}

/** Công tắc ở đầu bảng: đang tích hết ⇒ bỏ tích mọi khoản ghi được; còn lại ⇒ tích hết. */
export function toggleAllDue(rows: readonly RoomDueRow[], off: ReadonlySet<string>): Set<string> {
  const pickable = rows.filter((r) => canPickRoomCharge(r.row));
  return pickable.every((r) => !off.has(r.key)) ? new Set(pickable.map((r) => r.key)) : new Set();
}

/** Loại tính theo giờ ra. */
const TIMED_BINDINGS: readonly string[] = ['ROOM_HOUR', 'EAL_OUT'];

/** Khoản nhập được giờ ra (tiền giờ · phí Check-out muộn chưa ghi được lúc nạp), kể cả sau khi đã nhập: chờ giờ ra, hoặc tính tới giờ hiện tại thì thiếu bậc giá trong khi giờ ra thật có thể có giá. */
export function needsDueTime(item: RoomDueRow): boolean { return TIMED_BINDINGS.includes(item.binding) && !canPickRoomCharge(item.loaded); }

/** Thay dòng của một khoản bằng bản máy chủ tính theo giờ ra vừa nhập; máy chủ không trả dòng ⇒ giờ đó không phát sinh khoản này. */
export function withDueTime(rows: readonly RoomDueRow[], key: string, preview: Pick<FolioRoomChargePreviewDTO, 'rows'>, time: string): RoomDueRow[] {
  return rows.map((r) => {
    if (r.key !== key) return r;
    const row = preview.rows.find((x) => x.reservationRoomId === r.row.reservationRoomId);
    return row ? { ...r, row, time, noFee: false } : { ...r, row: { ...r.loaded, chargedToTime: time, minutes: null, total: null, selectable: false }, time, noFee: true };
  });
}

/** Bỏ giờ ra đã nhập: khoản trở lại như lúc nạp (chỉ xem). */
export function withoutDueTime(rows: readonly RoomDueRow[], key: string): RoomDueRow[] {
  return rows.map((r) => (r.key === key ? { ...r, row: r.loaded, time: null, noFee: false } : r));
}

/** Chia các khoản đang tích thành lô theo thứ tự loại; mỗi khoản có giờ ra nhập tay là một lô riêng, các khoản còn lại của loại gộp chung, không quá `perBatch` dòng. */
export function dueBatches(rows: readonly RoomDueRow[], off: ReadonlySet<string>, perBatch: number): RoomDueBatch[] {
  const size = Math.max(1, Math.floor(perBatch) || 1);
  const line = (r: RoomDueRow): FolioRoomChargeLinePayload => ({ reservationRoomId: r.row.reservationRoomId, expectedTotal: r.row.total as number, expectedPriceBasis: r.row.priceBasis ?? null });
  return FOLIO_ROOM_CHARGE_BINDINGS.flatMap((binding) => {
    const picked = rows.filter((r) => r.binding === binding && isDuePicked(r, off)).sort((a, b) => a.row.reservationRoomId - b.row.reservationRoomId);
    const plain = picked.filter((r) => r.time === null);
    const batches: RoomDueBatch[] = [];
    for (let i = 0; i < plain.length; i += size) batches.push({ binding, lines: plain.slice(i, i + size).map(line), checkoutTime: null });
    return [...batches, ...picked.filter((r) => r.time !== null).map((r) => ({ binding, lines: [line(r)], checkoutTime: r.time }))];
  });
}

/** Đọc kết quả các lô ĐÃ có bảng kết quả: đã ghi, trùng (người khác vừa ghi), còn lại là khoản chưa ghi kèm lý do của máy chủ. */
export function dueOutcome(sent: readonly { batch: RoomDueBatch; result: FolioBatchResultDTO }[]): RoomDueOutcome {
  const out: RoomDueOutcome = { posted: 0, total: 0, duplicate: 0, issues: [], dayStopped: false };
  for (const { batch, result } of sent) {
    if (result.resultCode === FOLIO_ROW_CODES.ErrDay) out.dayStopped = true;
    for (const line of batch.lines) {
      const row = (result.rows ?? []).find((r) => r.reservationRoomId === line.reservationRoomId);
      if (row?.result === FOLIO_BATCH_RESULT.Processed) {
        out.posted++;
        out.total += row.total ?? line.expectedTotal;
      } else if (row?.resultCode === FOLIO_ROW_CODES.Duplicate) out.duplicate++;
      else out.issues.push({ binding: batch.binding, reservationRoomId: line.reservationRoomId, code: row?.resultCode ?? null, message: row?.message ?? null });
    }
  }
  return out;
}
