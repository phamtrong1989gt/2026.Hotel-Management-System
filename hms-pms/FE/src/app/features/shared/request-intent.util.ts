// request-intent.util.ts — HÀM THUẦN dùng chung (không Angular / DOM; test node `scripts/tests/einvoice-provider-util.test.mjs`): `requestId` THEO Ý ĐỊNH của một lệnh ghi (R-09-04-33, R-09-05-19) sống qua đóng / mở lại hộp và tải lại trang.
// Cách làm đã review ở hộp «Chuyển kho» (#40), viết chung cho mọi module; #40 dùng bản này từ 2026-12-13 (khoá lưu riêng `stock-transfer:pending:{người dùng}:{khách sạn}`, dựng ở stock-transfer.util).
// [Bảo mật] «Dấu» nội dung (`fingerprint`) do NƠI GỌI dựng và KHÔNG được chứa giá trị bí mật: kho trình duyệt chỉ giữ mã + dấu.

/** Một lần chờ (có lần gửi CHƯA rõ kết quả): mã + MỌI dấu nội dung đã gửi dưới mã đó + số lần gửi chưa được máy chủ từ chối rõ. */
export interface PendingRequest {
  requestId: string;
  fingerprints: string[];
  open: number;
}

/** Mã của một lần gửi. `ownRepeat` = mã do CHÍNH nơi này sinh và đã gửi ít nhất một lần trước (mã lấy từ kho ⇒ false). `sameContent` = mọi lần gửi dưới mã này cùng một dấu nội dung. */
export interface RequestAttempt {
  requestId: string;
  ownRepeat: boolean;
  sameContent: boolean;
}

/** Kho giữ lần chờ qua tải lại trang (phiên trình duyệt có namespace của lõi) — có thể ném khi trình duyệt chặn lưu trữ. */
export interface PendingStorage {
  getItem(key: string): string | null;
  setItem(key: string, value: string): void;
  removeItem(key: string): void;
}

/** Độ dài tối đa của `requestId` (cột `varchar(64)`). */
export const REQUEST_ID_MAX = 64;

/** Số lần chờ tối đa giữ cho một khoá (cũ nhất bị bỏ). */
export const PENDING_LIMIT = 10;

/** Lần chờ của phiên trang (nguồn đúng khi đóng / mở lại hộp, kể cả khi kho trình duyệt ném). Mất khi tải lại trang — khi đó đọc từ kho. */
const pageMemory = new Map<string, PendingRequest[]>();

/** Mã ngẫu nhiên mặc định: `crypto.randomUUID`, thiếu thì ghép thời gian + số ngẫu nhiên. */
function defaultRandomId(): string {
  const c = (globalThis as { crypto?: { randomUUID?: () => string } }).crypto;
  if (c && typeof c.randomUUID === 'function') return c.randomUUID();
  return `rq-${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 12)}`;
}

/** Mã ý định mới (không rỗng, ≤ 64 ký tự) — `random` để test cố định; rỗng ⇒ bộ sinh mặc định. */
export function newIntentId(random: () => string = defaultRandomId): string {
  const raw = random().trim();
  return (raw === '' ? defaultRandomId() : raw).slice(0, REQUEST_ID_MAX);
}

/** Khoá lưu lần chờ theo NGƯỜI DÙNG + đơn vị của vai trò (= khách sạn, A-83) + việc; chưa biết người dùng hoặc đơn vị ⇒ null (chỉ giữ trong nơi gọi, không lưu chung). */
export function pendingKey(prefix: string, userId: unknown, departmentId: unknown, scope: string): string | null {
  const user = String(userId ?? '').trim();
  const department = Number(departmentId);
  return user === '' || user === '0' || !Number.isInteger(department) || department <= 0 ? null : `${prefix}:pending:${user}:${department}:${scope}`;
}

/** Đọc các lần chờ từ chuỗi đã lưu; vắng / hỏng ⇒ rỗng, mục thiếu mã hoặc không còn dấu nào bị bỏ. */
export function parsePendingRequests(text: string | null | undefined): PendingRequest[] {
  if (!text) return [];
  try {
    const list = JSON.parse(text) as unknown;
    if (!Array.isArray(list)) return [];
    return (list as Array<{ requestId?: unknown; fingerprints?: unknown; open?: unknown } | null>)
      .flatMap((x) => {
        const requestId = typeof x?.requestId === 'string' && x.requestId.length <= REQUEST_ID_MAX ? x.requestId : '';
        const fingerprints = Array.isArray(x?.fingerprints) ? x.fingerprints.filter((f): f is string => typeof f === 'string' && f !== '') : [];
        const open = typeof x?.open === 'number' && Number.isInteger(x.open) && x.open > 0 ? x.open : 1;   // không rõ ⇒ coi là còn chờ
        return requestId && fingerprints.length ? [{ requestId, fingerprints, open }] : [];
      })
      .slice(-PENDING_LIMIT);
  } catch {
    return [];
  }
}

/**
 * Ý định của MỘT nơi gửi lệnh (một lần mở hộp, một form trên trang, một nút). Chọn mã cho mỗi lần gửi theo thứ tự: (1) mã đang giữ mà CÒN ĐANG CHỜ — giữ NGUYÊN dù đổi nội dung (đã ghi thì máy chủ trả kết quả cũ `ERR-DUP`);
 * (2) lần chờ trong phiên có dấu TRÙNG (mở lại / tải lại trang); (3) mã của nơi này. Khép (`settle`) khi máy chủ trả kết quả đã lưu (`OK` · `ERR-DUP` · `ERR-STATE`). Bị từ chối RÕ (`reject`) ⇒ trừ lần gửi đó;
 * mất phản hồi / lỗi chung không gọi gì nên mã còn chờ. KHÔNG làm mới / bỏ lần chờ theo dữ liệu đọc lại trước khi gửi.
 * Lần chờ giữ ở trường + bộ nhớ phiên trang; kho trình duyệt chỉ để sống qua tải lại trang (ném thì bỏ qua).
 */
export class RequestIntent {
  /** Mã của nơi gọi: sinh khi tạo và sau mỗi lần khép. */
  private ownId: string;
  /** Mã của nơi gọi đã được gửi ít nhất một lần. */
  private ownSent = false;
  /** Mã của lần gửi gần nhất; chỉ dùng lại khi nó vẫn đang chờ. */
  private heldId: string | null = null;
  /** Nội dung mà nơi gọi vừa được báo là đan với một lần chờ khác ({@link needsCheck}). */
  private checked: string | null = null;
  private entries: PendingRequest[];

  /** `memory` / `random` chỉ để test dựng «trang mới» và cố định mã. */
  constructor(
    private readonly storage: PendingStorage,
    private readonly key: string | null,
    private readonly memory: Map<string, PendingRequest[]> = pageMemory,
    private readonly random?: () => string,
  ) {
    this.ownId = newIntentId(random);
    this.entries = this.restore();
  }

  /**
   * `true` ĐÚNG MỘT LẦN cho mỗi nội dung rơi vào thế hai lần chờ đan nhau: mã đang giữ (nội dung khác) và nội dung sắp gửi đều chưa rõ kết quả (StockTransfer decisions #22).
   * Nơi gọi chưa gửi, nhắc người dùng kiểm lại; lần gửi sau dùng mã của CHÍNH nội dung đó nên không ghi lần hai. Nơi không gọi hàm này giữ nguyên cách chọn mã.
   */
  needsCheck(fingerprint: string): boolean {
    const held = this.entries.find((e) => e.requestId === this.heldId);
    if (!held || held.fingerprints.includes(fingerprint) || this.checked === fingerprint) return false;
    if (!this.entries.some((e) => e.fingerprints.includes(fingerprint))) return false;
    this.checked = fingerprint;
    return true;
  }

  /** Mã cho lần gửi sắp tới; ghi lần chờ TRƯỚC khi gọi API (mất phản hồi vẫn còn mã). */
  next(fingerprint: string): RequestAttempt {
    const held = this.entries.find((e) => e.requestId === this.heldId)?.requestId;
    const matched = this.entries.find((e) => e.fingerprints.includes(fingerprint))?.requestId;
    const requestId = (this.checked === fingerprint ? matched : undefined) ?? held ?? matched ?? this.ownId;
    const own = requestId === this.ownId;
    const ownRepeat = own && this.ownSent;
    if (own) this.ownSent = true;
    this.heldId = requestId;
    this.remember(requestId, fingerprint);
    const sameContent = this.entries.find((e) => e.requestId === requestId)?.fingerprints.length === 1;
    return { requestId, ownRepeat, sameContent };
  }

  /** Khép lần chờ đã RÕ kết quả: bỏ khỏi danh sách; lần gửi sau là ý định MỚI. */
  settle(requestId: string): void {
    this.ownId = newIntentId(this.random);
    this.ownSent = false;
    this.keep(this.entries.filter((e) => e.requestId !== requestId));
  }

  /** Máy chủ từ chối RÕ lần gửi này (chắc chắn không ghi): trừ lần gửi đó; không còn lần nào chưa rõ ⇒ bỏ lần chờ. Nơi gọi vẫn giữ mã của mình cho lần gửi sau. */
  reject(requestId: string): void {
    this.keep(this.entries.flatMap((e) => (e.requestId !== requestId ? [e] : e.open > 1 ? [{ ...e, open: e.open - 1 }] : [])));
  }

  /** Ghi một lần gửi vào lần chờ của mã (thêm dấu nội dung mới, tăng số lần chưa rõ kết quả). */
  private remember(requestId: string, fingerprint: string): void {
    const known = this.entries.find((e) => e.requestId === requestId);
    if (!known) {
      this.keep([...this.entries, { requestId, fingerprints: [fingerprint], open: 1 }].slice(-PENDING_LIMIT));
      return;
    }
    const fingerprints = known.fingerprints.includes(fingerprint) ? known.fingerprints : [...known.fingerprints, fingerprint];
    this.keep(this.entries.map((e) => (e === known ? { requestId, fingerprints, open: e.open + 1 } : e)));
  }

  /** Lấy lần chờ của khoá: bộ nhớ phiên trang trước, kho trình duyệt sau; kho ném ⇒ rỗng. */
  private restore(): PendingRequest[] {
    if (this.key === null) return [];
    const remembered = this.memory.get(this.key);
    if (remembered) return remembered;
    try {
      return parsePendingRequests(this.storage.getItem(this.key));
    } catch {
      return [];
    }
  }

  /** Lưu danh sách lần chờ vào trường, bộ nhớ phiên trang và kho trình duyệt (kho ném thì bỏ qua). */
  private keep(entries: PendingRequest[]): void {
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

/** Kết cục một lần gửi lệnh ghi của module hoá đơn điện tử, đọc từ phong bì. */
export interface CommandOutcome {
  ok: boolean;
  code: string;
  message: string;
  field: string;
  /** Kết quả CŨ của cùng `RequestId` (ERR-DUP): lần này KHÔNG ghi thêm. */
  duplicate: boolean;
  /** Máy chủ đã LƯU kết quả theo `RequestId` (Thành công kể cả kết quả cũ, hoặc ERR-STATE) ⇒ khép lần chờ. */
  settled: boolean;
  /** Bị từ chối RÕ, chắc chắn không ghi (mọi mã khác ERR-STATE hoặc lỗi gắn ô). Lỗi chung không mã không ô / lỗi HTTP KHÔNG tính ⇒ lần chờ được giữ. */
  rejected: boolean;
}

/** Đọc phong bì `{ status, message, field, data: { resultCode, isDuplicate } }` thành kết cục. */
export function readCommandOutcome(res: unknown): CommandOutcome {
  const env = (res !== null && typeof res === 'object' ? res : {}) as { status?: unknown; message?: unknown; field?: unknown; data?: unknown };
  const data = (env.data !== null && typeof env.data === 'object' ? env.data : {}) as { resultCode?: unknown; isDuplicate?: unknown };
  const ok = env.status === true;
  const code = typeof data.resultCode === 'string' ? data.resultCode : '';
  const field = typeof env.field === 'string' ? env.field : '';
  const stale = code === 'ERR-STATE';
  return {
    ok,
    code,
    message: typeof env.message === 'string' ? env.message : '',
    field,
    duplicate: ok && (data.isDuplicate === true || code === 'ERR-DUP'),
    settled: ok || stale,
    rejected: env.status === false && !stale && (field !== '' || (code !== '' && code !== 'OK')),
  };
}

/**
 * Một kết quả CŨ (ERR-DUP) có được báo như «đúng lần đang làm» không: CHỈ khi chính nơi này đã gửi mã đó trước, mọi lần gửi dưới mã cùng nội dung, lệnh KHÔNG mang giá trị bí mật mới,
 * và bản ghi máy chủ trả khớp nội dung vừa gửi. Còn lại (mã lấy từ kho, nội dung khác, có khoá không so được) ⇒ giữ hộp và cảnh báo người dùng kiểm lại.
 */
export function isSameDuplicate(attempt: RequestAttempt, carriesSecret: boolean, itemMatches: boolean): boolean {
  return attempt.ownRepeat && attempt.sameContent && !carriesSecret && itemMatches;
}
