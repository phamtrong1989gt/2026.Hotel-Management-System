// stock-transfer.util.ts — HÀM THUẦN của module Chuyển kho (không Angular / DOM ⇒ chạy được trong node test). Luật theo F-12-07; máy chủ kiểm lại mọi điều ở đây.
// Ngày chỉ-NGÀY và mã RequestId DÙNG LẠI của module Khoá phòng (cùng luật, không chép bản mới).

import { formatDmy, newRequestId, toDateOnlyString, dateOnlyToDate } from '../room-block/room-block.util';
import {
  STOCK_TRANSFER_DECIMALS, STOCK_TRANSFER_NOTE_MAX, STOCK_TRANSFER_QUANTITY_MAX, STOCK_TRANSFER_RESULT, STOCK_TRANSFER_MOVEMENT,
  CreateStockTransferPayload, StockTransferDTO, StockTransferFormContextDTO, StockTransferMovementDTO, StockTransferStockDTO, StockTransferWarehouseDTO,
} from './stock-transfer.model';

export { formatDmy, newRequestId, toDateOnlyString, dateOnlyToDate };

/** Giá trị thô của form hộp «Chuyển kho». */
export interface TransferFormValues {
  productId: unknown;
  fromWarehouseId: unknown;
  toWarehouseId: unknown;
  quantity: unknown;
  note: unknown;
}

/** Số nguyên dương hoặc null (ô chọn trống / chữ lạ ⇒ null). */
export function idOrNull(v: unknown): number | null {
  const n = typeof v === 'number' ? v : typeof v === 'string' && v.trim() !== '' ? Number(v) : NaN;
  return Number.isInteger(n) && n > 0 ? n : null;
}

/** Số hữu hạn hoặc null. */
export function numberOrNull(v: unknown): number | null {
  if (typeof v === 'number') return Number.isFinite(v) ? v : null;
  if (typeof v !== 'string' || v.trim() === '') return null;
  const n = Number(v);
  return Number.isFinite(n) ? n : null;
}

/** Số lượng / tồn đổi sang phần nghìn (so sánh và cộng trừ không lệch dấu phẩy động). */
function milli(v: number): number {
  return Math.round(v * 10 ** STOCK_TRANSFER_DECIMALS);
}

/** Khoá câu lỗi của số lượng (i18n `stock-transfer.err.<khoá>`). */
export type QuantityError = 'quantityPositive' | 'quantityTooLarge' | 'quantityScale';

/**
 * Kiểm số lượng theo R-12-07-8, đúng MỘT lỗi theo thứ tự: trống / ≤ 0 → vượt 9,999,999.999 → quá 3 chữ số lẻ. KHÔNG làm tròn. Tham số: `v` giá trị ô. Trả về: khoá lỗi hoặc null.
 */
export function quantityError(v: unknown): QuantityError | null {
  const n = numberOrNull(v);
  if (n === null || n <= 0) return 'quantityPositive';
  if (n > STOCK_TRANSFER_QUANTITY_MAX) return 'quantityTooLarge';
  const scaled = n * 10 ** STOCK_TRANSFER_DECIMALS;
  return Math.abs(scaled - Math.round(scaled)) > Math.max(1e-6, Math.abs(scaled) * 1e-12) ? 'quantityScale' : null;
}

/**
 * Câu của ô tiền lõi khi TỪ CHỐI chuỗi gõ (`validate.money*`) đổi sang câu của R-12-07-8; khoá khác (sai cú pháp) ⇒ null = giữ câu của lõi.
 * Tham số: `coreKey` khoá câu của lõi. Trả về: khoá i18n của module hoặc null.
 */
export function quantityMessageOfRejection(coreKey: unknown): string | null {
  switch (coreKey) {
    case 'validate.moneyPrecision': return 'stock-transfer.err.quantityScale';
    case 'validate.moneyTooLarge': return 'stock-transfer.err.quantityTooLarge';
    case 'validate.moneySign': return 'stock-transfer.err.quantityPositive';
    default: return null;
  }
}

/** Số trong CÂU thông báo: bất biến «1,234.5» như máy chủ và câu nguồn của F-12-07; trống ⇒ ''. */
export function sentenceNumber(v: unknown): string {
  const n = numberOrNull(v);
  return n === null ? '' : new Intl.NumberFormat('en-US', { maximumFractionDigits: STOCK_TRANSFER_DECIMALS }).format(n);
}

/** Thiếu hàng: số lượng HỢP LỆ lớn hơn tồn kho nguồn (kể cả tồn 0 hoặc âm) — R-12-07-10. Chưa biết tồn ⇒ false (nút khoá bằng đường khác). */
export function isInsufficient(quantity: unknown, fromStock: number | null | undefined): boolean {
  const q = numberOrNull(quantity);
  return q !== null && quantityError(q) === null && typeof fromStock === 'number' && milli(q) > milli(fromStock);
}

/** Tồn sau chuyển (R-12-07-23): tồn hiện tại + `sign` × số lượng; chưa biết tồn hoặc số lượng chưa hợp lệ ⇒ null. */
export function stockAfter(stock: number | null | undefined, quantity: unknown, sign: 1 | -1): number | null {
  const q = numberOrNull(quantity);
  if (typeof stock !== 'number' || q === null || quantityError(q) !== null) return null;
  return (milli(stock) + sign * milli(q)) / 10 ** STOCK_TRANSFER_DECIMALS;
}

/** Một mục của ô chọn kho. */
export interface WarehouseOption {
  id: number;
  name: string;
}

/** Tên kho kèm hậu tố «(đã ngừng)» khi đã Ngừng sử dụng (R-12-07-5, -27). */
export function warehouseLabel(name: string | null | undefined, active: boolean | null | undefined, stoppedSuffix: string): string {
  const base = (name ?? '').trim();
  return base === '' ? '' : active === false ? `${base} ${stoppedSuffix}` : base;
}

/**
 * Mục ô chọn kho: `activeOnly` = ô Kho đích (chỉ kho đang Sử dụng — R-12-07-6); ngược lại gồm cả kho đã ngừng kèm nhãn (ô Kho nguồn, ô lọc — R-12-07-5, -25).
 */
export function warehouseOptions(warehouses: readonly StockTransferWarehouseDTO[], activeOnly: boolean, stoppedSuffix: string): WarehouseOption[] {
  return warehouses.filter((w) => !activeOnly || w.isActive).map((w) => ({ id: w.id, name: warehouseLabel(w.name, w.isActive, stoppedSuffix) }));
}

/** Kho nguồn điền sẵn = Kho chính (R-12-07-5); không có ⇒ null. */
export function defaultSourceId(warehouses: readonly StockTransferWarehouseDTO[]): number | null {
  return warehouses.find((w) => w.isMain)?.id ?? null;
}

/** Đủ kho để chuyển (R-12-07-30): ít nhất hai kho và ít nhất một kho đang Sử dụng làm đích. */
export function enoughWarehouses(warehouses: readonly StockTransferWarehouseDTO[]): boolean {
  return warehouses.length >= 2 && warehouses.some((w) => w.isActive);
}

/** Đọc `data` của GetFormContext; lạ ⇒ null (hộp coi như nạp lỗi). Ngày hệ thống trả `yyyy-MM-dd` hoặc null khi khách sạn chưa có. */
export function formContextOf(payload: unknown): StockTransferFormContextDTO | null {
  if (payload === null || typeof payload !== 'object') return null;
  const p = payload as { systemDate?: unknown; warehouses?: unknown };
  if (!Array.isArray(p.warehouses)) return null;
  return { systemDate: toDateOnlyString(p.systemDate), warehouses: p.warehouses as StockTransferWarehouseDTO[] };
}

/** Đọc `data` của GetStock; lạ ⇒ null. */
export function stockOf(payload: unknown): StockTransferStockDTO | null {
  if (payload === null || typeof payload !== 'object') return null;
  const p = payload as { systemDate?: unknown; unitName?: unknown; fromStock?: unknown; toStock?: unknown };
  return {
    systemDate: toDateOnlyString(p.systemDate),
    unitName: typeof p.unitName === 'string' ? p.unitName : '',
    fromStock: numberOrNull(p.fromStock),
    toStock: numberOrNull(p.toStock),
  };
}

/** Lỗi của ô Kho đích: chưa chọn → «chọn kho đích»; trùng kho nguồn → «phải khác nhau» (R-12-07-6, -7); '' khi hợp lệ. Trả khoá i18n. */
export function targetErrorKey(fromId: unknown, toId: unknown): string {
  const to = idOrNull(toId);
  if (to === null) return 'stock-transfer.err.targetRequired';
  return to === idOrNull(fromId) ? 'stock-transfer.err.sameWarehouse' : '';
}

/** Ghi chú quá 500 ký tự (sau khi cắt khoảng trắng hai đầu, như máy chủ). */
export function noteTooLong(v: unknown): boolean {
  return typeof v === 'string' && v.trim().length > STOCK_TRANSFER_NOTE_MAX;
}

/** Điều kiện CHẶN nút Lưu ngoài lỗi từng ô: chưa có ngày hệ thống · chưa đủ kho · chưa biết tồn kho nguồn của đúng cặp đang chọn. */
export function transferBlocked(systemDate: string | null, enough: boolean, expectedStock: number | null): boolean {
  return !systemDate || !enough || expectedStock === null;
}

/** Thân lệnh chuyển kho: LUÔN đủ tám trường; trống = null tường minh, không âm thầm 0. */
export function buildTransferPayload(raw: TransferFormValues, expectedDate: string | null, expectedStock: number | null, requestId: string): CreateStockTransferPayload {
  const note = typeof raw.note === 'string' ? raw.note.trim() : '';
  return {
    productId: idOrNull(raw.productId),
    fromWarehouseId: idOrNull(raw.fromWarehouseId),
    toWarehouseId: idOrNull(raw.toWarehouseId),
    quantity: numberOrNull(raw.quantity),
    note: note === '' ? null : note,
    expectedDate,
    expectedStock,
    requestId,
  };
}

// ─── RequestId theo ý định, sống qua tải lại trang (R-12-07-19) ───

/** Một lần chờ (có lần gửi CHƯA rõ kết quả): mã + MỌI «dấu» nội dung đã gửi dưới mã đó + số lần gửi chưa được máy chủ từ chối rõ. */
export interface PendingTransfer {
  requestId: string;
  fingerprints: string[];
  open: number;
}

/** Mã của một lần gửi; `ownRepeat` = mã do CHÍNH hộp này sinh và đã gửi ít nhất một lần trước lần này (mã lấy từ kho thì false). */
export interface TransferAttempt {
  requestId: string;
  ownRepeat: boolean;
}

/** Kho giữ lần chờ qua tải lại trang (phiên trình duyệt có namespace của lõi) — có thể ném khi trình duyệt chặn lưu trữ. */
export interface PendingStorage {
  getItem(key: string): string | null;
  setItem(key: string, value: string): void;
  removeItem(key: string): void;
}

/** Tiền tố khoá lưu lần chờ; khoá đầy đủ theo NGƯỜI DÙNG + đơn vị của vai trò (= khách sạn, A-83). */
export const STOCK_TRANSFER_PENDING_PREFIX = 'stock-transfer:pending:';

/** Số lần chờ tối đa giữ cho một khoá (cũ nhất bị bỏ). */
export const STOCK_TRANSFER_PENDING_LIMIT = 10;

/** Lần chờ của phiên trang (nguồn đúng khi đóng / mở lại hộp, kể cả khi kho trình duyệt ném). Mất khi tải lại trang — khi đó đọc từ kho. */
const pageMemory = new Map<string, PendingTransfer[]>();

/**
 * Dấu nội dung NGƯỜI DÙNG chọn: sản phẩm, kho nguồn, kho đích, số lượng, ghi chú (đã chuẩn hoá). KHÔNG gồm `expectedDate` / `expectedStock`: hai giá trị đó đổi chính do lệnh đã ghi,
 * đưa vào dấu thì lần gửi lại sau khi mất phản hồi lấy mã mới và ghi hai lần.
 */
export function transferFingerprint(raw: TransferFormValues): string {
  const p = buildTransferPayload(raw, null, null, '');
  return JSON.stringify([p.productId, p.fromWarehouseId, p.toWarehouseId, p.quantity, p.note]);
}

/** Khoá lưu lần chờ theo người dùng + khách sạn; chưa biết một trong hai ⇒ null (chỉ giữ trong hộp, không lưu chung để khỏi lẫn giữa người dùng). */
export function pendingKey(userId: unknown, departmentId: unknown): string | null {
  const user = String(userId ?? '').trim();
  const department = idOrNull(departmentId);
  return user === '' || user === '0' || department === null ? null : `${STOCK_TRANSFER_PENDING_PREFIX}${user}:${department}`;
}

/** Đọc các lần chờ từ chuỗi đã lưu; vắng / hỏng ⇒ rỗng, mục thiếu mã hoặc không còn dấu nào bị bỏ. */
export function parsePendingTransfers(text: string | null | undefined): PendingTransfer[] {
  if (!text) return [];
  try {
    const list = JSON.parse(text) as unknown;
    if (!Array.isArray(list)) return [];
    return (list as Array<{ requestId?: unknown; fingerprints?: unknown; open?: unknown } | null>)
      .flatMap((x) => {
        const requestId = typeof x?.requestId === 'string' && x.requestId.length <= 64 ? x.requestId : '';
        const fingerprints = Array.isArray(x?.fingerprints) ? x.fingerprints.filter((f): f is string => typeof f === 'string' && f !== '') : [];
        const open = typeof x?.open === 'number' && Number.isInteger(x.open) && x.open > 0 ? x.open : 1;   // không rõ ⇒ coi là còn chờ
        return requestId && fingerprints.length ? [{ requestId, fingerprints, open }] : [];
      })
      .slice(-STOCK_TRANSFER_PENDING_LIMIT);
  } catch {
    return [];
  }
}

/**
 * Ý định chuyển kho của MỘT lần mở hộp (R-12-07-19: mã sinh MỘT lần khi mở hộp, GIỮ khi bấm lại / gửi lại / tải lại, chỉ sinh mới sau Thành công hoặc `ERR-STATE`).
 * Chọn mã cho mỗi lần gửi theo thứ tự: (1) mã hộp đang giữ mà CÒN ĐANG CHỜ — giữ NGUYÊN dù người dùng đổi nội dung (đã ghi thì máy chủ trả phiếu cũ `ERR-DUP`, chưa ghi thì ghi nội dung mới);
 * (2) lần chờ trong phiên có nội dung TRÙNG một dấu đã gửi (hộp mở lại / tải lại trang) — từ đó hộp giữ mã ấy; (3) mã của hộp.
 * Khép (`settle`) khi máy chủ trả kết quả đã lưu (`OK` · `ERR-DUP` · `ERR-STATE`). Bị từ chối RÕ (`reject`) mà mã chưa từng có lần gửi mất kết quả ⇒ bỏ khỏi danh sách chờ (hộp vẫn giữ mã của mình);
 * mất phản hồi / lỗi chung không gọi gì nên mã còn chờ. KHÔNG làm mới / bỏ lần chờ theo dữ liệu đọc lại trước khi gửi.
 * Lần chờ giữ ở trường + bộ nhớ phiên trang; kho trình duyệt chỉ để sống qua tải lại trang (ném thì bỏ qua).
 */
export class TransferIntent {
  /** Mã của hộp: sinh khi mở hộp và sau mỗi lần khép. */
  private ownId: string;
  /** Mã của hộp đã được gửi ít nhất một lần. */
  private ownSent = false;
  /** Mã của lần gửi gần nhất (null = chưa gửi gì); chỉ được dùng lại khi nó vẫn đang chờ. */
  private heldId: string | null = null;
  private entries: PendingTransfer[];

  /** Mở hộp: sinh mã và khôi phục các lần chờ của khoá. `memory` / `random` chỉ để test dựng «trang mới» và cố định mã. */
  constructor(
    private readonly storage: PendingStorage,
    private readonly key: string | null,
    private readonly memory: Map<string, PendingTransfer[]> = pageMemory,
    private readonly random?: () => string,
  ) {
    this.ownId = newRequestId(random);
    this.entries = this.restore();
  }

  /** Mã cho lần gửi sắp tới (thứ tự chọn ở chú thích lớp); ghi lần chờ TRƯỚC khi gọi API (mất phản hồi vẫn còn mã). */
  next(fingerprint: string): TransferAttempt {
    const held = this.entries.some((e) => e.requestId === this.heldId) ? this.heldId : null;
    const requestId = held ?? this.entries.find((e) => e.fingerprints.includes(fingerprint))?.requestId ?? this.ownId;
    const own = requestId === this.ownId;
    const ownRepeat = own && this.ownSent;
    if (own) this.ownSent = true;
    this.heldId = requestId;
    this.remember(requestId, fingerprint);
    return { requestId, ownRepeat };
  }

  /** Khép lần chờ đã RÕ kết quả: bỏ khỏi danh sách; lần gửi sau là ý định MỚI. */
  settle(requestId: string): void {
    this.ownId = newRequestId(this.random);
    this.ownSent = false;
    this.keep(this.entries.filter((e) => e.requestId !== requestId));
  }

  /** Máy chủ từ chối RÕ lần gửi này (chắc chắn không ghi): trừ lần gửi đó; không còn lần nào chưa rõ ⇒ bỏ lần chờ. Hộp vẫn giữ mã của mình cho lần gửi sau. */
  reject(requestId: string): void {
    this.keep(this.entries.flatMap((e) => (e.requestId !== requestId ? [e] : e.open > 1 ? [{ ...e, open: e.open - 1 }] : [])));
  }

  /** Ghi một lần gửi: thêm dấu vào lần chờ của mã (giữ vị trí cũ); mã chưa có thì thêm cuối, quá trần bỏ lần chờ cũ nhất. */
  private remember(requestId: string, fingerprint: string): void {
    const known = this.entries.find((e) => e.requestId === requestId);
    if (!known) {
      this.keep([...this.entries, { requestId, fingerprints: [fingerprint], open: 1 }].slice(-STOCK_TRANSFER_PENDING_LIMIT));
      return;
    }
    const fingerprints = known.fingerprints.includes(fingerprint) ? known.fingerprints : [...known.fingerprints, fingerprint];
    this.keep(this.entries.map((e) => (e === known ? { requestId, fingerprints, open: e.open + 1 } : e)));
  }

  /** Khôi phục các lần chờ của khoá: bộ nhớ phiên trang trước, sau đó kho trình duyệt (kho ném / hỏng ⇒ rỗng). */
  private restore(): PendingTransfer[] {
    if (this.key === null) return [];
    const remembered = this.memory.get(this.key);
    if (remembered) return remembered;
    try {
      return parsePendingTransfers(this.storage.getItem(this.key));
    } catch {
      return [];
    }
  }

  /** Giữ ở trường + bộ nhớ phiên trang rồi chép ra kho (lỗi kho không ảnh hưởng trang đang mở). */
  private keep(entries: PendingTransfer[]): void {
    this.entries = entries;
    if (this.key === null) return;
    this.memory.set(this.key, entries);
    try {
      if (entries.length) this.storage.setItem(this.key, JSON.stringify(entries));
      else this.storage.removeItem(this.key);
    } catch {
      // trình duyệt chặn lưu trữ: chỉ mất khả năng giữ mã qua tải lại trang
    }
  }
}

/** Câu cho lần gửi nhận lại kết quả CŨ: `same` = phiếu đã ghi đúng nội dung đang gửi · `changed` = phiếu đã ghi KHÁC nội dung đang gửi (nội dung này chưa ghi) · `unknown` = phản hồi không kèm phiếu. */
export type DuplicateKind = 'same' | 'changed' | 'unknown';

/** So phiếu máy chủ trả (nội dung THẬT đã ghi) với thân lệnh vừa gửi. */
export function duplicateKind(slip: StockTransferDTO | null | undefined, sent: CreateStockTransferPayload): DuplicateKind {
  if (!slip) return 'unknown';
  const same = slip.productId === sent.productId && slip.fromWarehouseId === sent.fromWarehouseId && slip.toWarehouseId === sent.toWarehouseId
    && sent.quantity !== null && milli(slip.quantity) === milli(sent.quantity) && (slip.note ?? '').trim() === (sent.note ?? '');
  return same ? 'same' : 'changed';
}

/**
 * Cách báo một kết quả CŨ: `same` = chắc là chính lần đang làm (hộp này đã gửi mã đó trước VÀ phiếu mang ngày hệ thống hiện tại VÀ trùng nội dung) ⇒ báo rồi đóng;
 * `check` = trùng nội dung nhưng mã lấy từ kho hoặc phiếu của ngày khác ⇒ có thể người dùng đang làm một lần chuyển MỚI: giữ hộp, cảnh báo; `changed` / `unknown` ⇒ giữ hộp.
 */
export type DuplicateView = DuplicateKind | 'check';

/** Chọn cách báo một ERR-DUP từ phiếu trả về, thân lệnh vừa gửi và cờ «hộp này đã gửi mã đó trước đó». */
export function duplicateView(slip: StockTransferDTO | null | undefined, sent: CreateStockTransferPayload, ownRepeat: boolean): DuplicateView {
  const kind = duplicateKind(slip, sent);
  if (kind !== 'same') return kind;
  const day = toDateOnlyString(slip?.date);
  return ownRepeat && day !== null && day === sent.expectedDate ? 'same' : 'check';
}

/** «dd/MM/yyyy HH:mm» từ chuỗi thời điểm của máy chủ (giờ Việt Nam, không đổi múi giờ); không có giờ ⇒ chỉ ngày; không phải ngày ⇒ ''. */
export function formatDmyHm(v: unknown): string {
  const day = formatDmy(v);
  const time = typeof v === 'string' ? /^\d{4}-\d{2}-\d{2}[T ](\d{2}:\d{2})/.exec(v.trim())?.[1] : undefined;
  return day && time ? `${day} ${time}` : day;
}

/** Kết cục một lần gửi lệnh, đọc từ phong bì. */
export interface TransferOutcome {
  ok: boolean;
  code: string;
  message: string;
  field: string;
  /** Kết quả CŨ của cùng RequestId (ERR-DUP): lần này KHÔNG ghi thêm. */
  duplicate: boolean;
  /** Máy chủ đã LƯU kết quả theo RequestId (Thành công kể cả kết quả cũ, hoặc ERR-STATE) ⇒ khép lần chờ, lần sau mã MỚI (R-12-07-19). */
  settled: boolean;
  /** Bị từ chối RÕ, chắc chắn không ghi: lỗi theo ô, ERR-BUSY, ERR-DAY, ERR-INPUT, NO_SYSTEM_DATE. Lỗi chung không mã không ô / lỗi HTTP KHÔNG tính. */
  rejected: boolean;
  /** Tồn kho nguồn mới kèm ERR-STATE; null = phải đọc lại. */
  currentSourceStock: number | null;
}

/** Mã từ chối không ghi và không lưu theo RequestId. */
const CLEAR_REJECTIONS: readonly string[] = [STOCK_TRANSFER_RESULT.ErrBusy, STOCK_TRANSFER_RESULT.ErrDay, STOCK_TRANSFER_RESULT.ErrInput, STOCK_TRANSFER_RESULT.NoSystemDate];

/** Đọc phong bì lệnh chuyển kho thành kết cục: thành công, mã, câu, ô lỗi, có phải kết quả cũ, đã khép / bị từ chối rõ chưa, tồn mới của ERR-STATE. */
export function readTransferOutcome(res: unknown): TransferOutcome {
  const env = (res !== null && typeof res === 'object' ? res : {}) as { status?: unknown; message?: unknown; field?: unknown; data?: unknown };
  const data = (env.data !== null && typeof env.data === 'object' ? env.data : {}) as { resultCode?: unknown; currentSourceStock?: unknown; isDuplicate?: unknown };
  const ok = env.status === true;
  const code = typeof data.resultCode === 'string' ? data.resultCode : '';
  const field = typeof env.field === 'string' ? env.field : '';
  return {
    ok,
    code,
    message: typeof env.message === 'string' ? env.message : '',
    field,
    duplicate: ok && (data.isDuplicate === true || code === STOCK_TRANSFER_RESULT.Duplicate),
    settled: ok || code === STOCK_TRANSFER_RESULT.ErrState,
    rejected: env.status === false && code !== STOCK_TRANSFER_RESULT.ErrState && (field !== '' || CLEAR_REJECTIONS.includes(code)),
    currentSourceStock: numberOrNull(data.currentSourceStock),
  };
}

/** Ghi chú đầu thân hộp sau một lệnh bị từ chối KHÔNG gắn ô: ERR-STATE tông cảnh báo; còn lại tông lỗi; ERR-DAY kèm nút «Dùng ngày mới». */
export function noteOfOutcome(outcome: Pick<TransferOutcome, 'code' | 'message'>): { tone: 'warn' | 'error'; text: string; useNewDate: boolean } {
  return {
    tone: outcome.code === STOCK_TRANSFER_RESULT.ErrState ? 'warn' : 'error',
    text: outcome.message,
    useNewDate: outcome.code === STOCK_TRANSFER_RESULT.ErrDay,
  };
}

/** Khoảng ngày của hàng lọc sai: có đủ hai đầu và Từ > Đến (R-12-07-25). Giá trị là chuỗi `yyyy-MM-dd` hoặc Date. */
export function dateRangeInvalid(params: Record<string, unknown>): boolean {
  const from = toDateOnlyString(params['dateFrom']);
  const to = toDateOnlyString(params['dateTo']);
  return from !== null && to !== null && from > to;
}

/** Một dòng của bảng «Hai dòng sổ kho của phiếu». */
export interface MovementRow {
  id: number;
  typeKey: string;
  warehouse: string;
  quantity: number;
  change: string;
}

/** Dòng bảng sổ kho: Loại (Export / Import) · Kho (kèm «(đã ngừng)») · Số lượng · Thay đổi tồn có dấu «−10» / «+10». */
export function movementRows(movements: readonly StockTransferMovementDTO[] | null | undefined, stoppedSuffix: string, format: (n: number) => string): MovementRow[] {
  return (movements ?? []).map((m) => ({
    id: m.id,
    typeKey: m.type === STOCK_TRANSFER_MOVEMENT.Export ? 'stock-transfer.movementExport' : 'stock-transfer.movementImport',
    warehouse: warehouseLabel(m.warehouseName, m.warehouseActive, stoppedSuffix),
    quantity: m.quantity,
    change: `${m.stockChange < 0 ? '−' : '+'}${format(Math.abs(m.stockChange))}`,
  }));
}

/** Quyền của controller FAIL-CLOSED (RD-75): hành động khai mà DB chưa có RoleAction nhận khoá giả ⇒ nút ẩn. Chỉ áp khi phần mềm đã đăng ký controller. */
export function failClosedRoleKeys<T extends Record<string, string | number>>(roleKey: T, declared: boolean, actions: readonly string[]): T {
  const keys = roleKey as Record<string, string | number>;
  if (declared) for (const a of actions) keys[a] ??= `__no-role-${a}__`;
  return roleKey;
}
