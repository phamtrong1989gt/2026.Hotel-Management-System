// features/shared/write-command.util.ts — HÀM THUẦN của khung «gửi một lệnh ghi» (không Angular / DOM; test node `scripts/tests/write-command.test.mjs`): dừng sau `await`, băm và dấu nội dung của lệnh.
// Module chỉ khai phần RIÊNG của mình (khoá nào bỏ khỏi dấu, chuỗi nào đem băm) rồi gọi vào đây (A-238, K3-5).
// [Bảo mật] Dấu nội dung được GHI vào sessionStorage cùng lần chờ ⇒ MỌI module chỉ lưu BĂM, không lưu nguyên văn thân lệnh (A-109).

/**
 * Lượt bất đồng bộ có phải DỪNG không (lessons #25): màn / hộp đã huỷ, khách sạn / vai trò đã đổi, hộp «bỏ thay đổi» của lõi đang mở.
 *
 * @param destroyed màn / hộp đã đóng
 * @param turnBefore khách sạn (bộ phận) lúc gửi
 * @param turnNow khách sạn (bộ phận) bây giờ
 * @param unsavedDialogOpen hộp «bỏ thay đổi» đang mở (nơi không có hộp nhập thì bỏ trống)
 * @returns true = bỏ kết quả, không gửi tiếp
 */
export function mustStop(destroyed: boolean, turnBefore: unknown, turnNow: unknown, unsavedDialogOpen?: boolean): boolean;
/**
 * Dạng của màn báo cáo: thay cờ hộp «bỏ thay đổi» bằng SỐ LƯỢT NẠP — đã có lượt Xem / đổi ngữ cảnh mới hơn thì bỏ kết quả.
 *
 * @param genBefore số lượt lúc gửi
 * @param genNow số lượt bây giờ
 */
export function mustStop(destroyed: boolean, turnBefore: unknown, turnNow: unknown, genBefore: number, genNow: number): boolean;
/** Phần chạy chung của hai dạng trên: màn đã đóng, đổi ngữ cảnh, đang hỏi bỏ thay đổi hoặc đã có lượt nạp mới thì dừng. */
export function mustStop(destroyed: boolean, turnBefore: unknown, turnNow: unknown, extra?: boolean | number, genNow?: number): boolean {
  if (destroyed || turnBefore !== turnNow) return true;
  return genNow === undefined ? extra === true : extra !== genNow;
}

/** Như `mustStop` cho nơi giữ mã bộ phận dạng số: «chưa có» (`null` / `undefined`) và 0 là MỘT giá trị. */
export function mustStopByDepartment(destroyed: boolean, departmentBefore: number | null | undefined, departmentNow: number | null | undefined): boolean {
  return mustStop(destroyed, departmentBefore ?? 0, departmentNow ?? 0);
}

/**
 * Băm 53 bit (cyrb53) — đủ phân biệt nội dung lệnh trong một lần chờ; KHÔNG dùng cho bảo mật.
 *
 * @param text chuỗi cần băm
 * @param radix 16 (mặc định) ⇒ đúng 14 ký tự hex; 36 ⇒ dạng ngắn (Sơ đồ phòng dùng — giữ để dấu đang chờ không đổi)
 */
export function hash53(text: string, radix: 16 | 36 = 16): string {
  let h1 = 0xdeadbeef;
  let h2 = 0x41c6ce57;
  for (let i = 0; i < text.length; i++) {
    const ch = text.charCodeAt(i);
    h1 = Math.imul(h1 ^ ch, 2654435761);
    h2 = Math.imul(h2 ^ ch, 1597334677);
  }
  h1 = Math.imul(h1 ^ (h1 >>> 16), 2246822507) ^ Math.imul(h2 ^ (h2 >>> 13), 3266489909);
  h2 = Math.imul(h2 ^ (h2 >>> 16), 2246822507) ^ Math.imul(h1 ^ (h1 >>> 13), 3266489909);
  const value = (4294967296 * (2097151 & h2) + (h1 >>> 0)).toString(radix);
  return radix === 16 ? value.padStart(14, '0') : value;
}

/** Dấu `fp:` + băm của một chuỗi đã chuẩn hoá — dạng DUY NHẤT được cất cùng lần chờ. */
export function fingerprintText(text: string, radix: 16 | 36 = 16): string {
  return 'fp:' + hash53(text, radix);
}

/** Chuỗi JSON ổn định của một giá trị lồng nhau: khoá sắp xếp ở MỌI tầng; khoá trong `drop` bị bỏ ở mọi tầng. */
export function stableJson(value: unknown, drop: readonly string[] = []): string {
  const clean = (v: unknown): unknown => {
    if (Array.isArray(v)) return v.map(clean);
    if (v === null || typeof v !== 'object') return v;
    return Object.fromEntries(Object.keys(v).filter((k) => !drop.includes(k)).sort().map((k) => [k, clean((v as Record<string, unknown>)[k])]));
  };
  return JSON.stringify(clean(value));
}

/**
 * Dấu nội dung của một thân lệnh: bỏ `requestId` và các khoá `drop` (cùng ý định), khoá TẦNG NGOÀI sắp ổn định, `undefined` = `null`; chỉ trả BĂM.
 *
 * @param payload thân lệnh
 * @param drop khoá bỏ thêm ngoài `requestId`
 * @param radix xem `hash53`
 */
export function fingerprintOf(payload: object, drop: readonly string[] = [], radix: 16 | 36 = 16): string {
  const source = payload as Record<string, unknown>;
  const entries = Object.keys(source).filter((k) => k !== 'requestId' && !drop.includes(k)).sort().map((k) => [k, source[k] ?? null]);
  return fingerprintText(JSON.stringify(entries), radix);
}

/** Bảng mã của MỘT module cho phần «lệnh bị từ chối»: mã → loại kết cục; thứ tự ưu tiên là `byCode` → ô lỗi → còn mã / không mã. */
export interface OutcomeRules<Kind extends string> {
  /** Mã từ chối → loại kết cục. */
  byCode: Readonly<Record<string, Kind>>;
  /** Loại khi máy chủ chỉ ô lỗi và mã không nằm trong bảng; bỏ trống ⇒ module không xét ô lỗi. */
  field?: Kind;
  /** Mã ngoài bảng. */
  coded: Kind;
  /** Không có mã. */
  uncoded: Kind;
}

/**
 * Phân loại phản hồi của một lệnh ghi.
 *
 * @param rules bảng mã của module
 * @param ok máy chủ nhận lệnh
 * @param duplicate lệnh nhận là kết quả CŨ (gửi trùng) — chỉ xét khi `ok`
 * @param code mã từ chối
 * @param field tên ô lỗi ('' = không có)
 * @returns `ok` · `dup` · hoặc loại kết cục theo bảng
 */
export function classifyOutcome<Kind extends string>(rules: OutcomeRules<Kind>, ok: boolean, duplicate: boolean, code: string, field = ''): 'ok' | 'dup' | Kind {
  if (ok) return duplicate ? 'dup' : 'ok';
  if (Object.prototype.hasOwnProperty.call(rules.byCode, code)) return rules.byCode[code];
  if (field && rules.field) return rules.field;
  return code ? rules.coded : rules.uncoded;
}
