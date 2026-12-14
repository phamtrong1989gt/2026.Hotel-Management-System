// parts/tpfh-tier-range.util.ts — HÀM THUẦN: diễn giải mốc giờ thành câu «áp khi khách ở …» theo cách tính (R-04-02-35, -37). Không phụ thuộc Angular.
// Cách 0 (mốc cao hơn, mặc định): mốc h dùng cho số giờ tính từ (mốc trước + 1) đến h. Cách 1 (mốc thấp hơn): mốc h dùng từ h đến (mốc sau − 1);
// mốc cuối dùng đến h + N − 1 khi có «vượt mốc cuối từ N giờ thì tính giá ngày», không đặt N thì dùng mãi.

/** Khoá câu dưới `ticket-price-for-hour.board.range.*` + tham số. */
export interface TpfhRangeText {
  key: 'grace' | 'upTo' | 'over' | 'between' | 'all';
  params?: { from?: number; to?: number };
}

/** Các số giờ hợp lệ (số nguyên 0…24), bỏ trùng, tăng dần. */
export function validHours(values: ReadonlyArray<unknown>): number[] {
  const hours = values.filter((v): v is number => typeof v === 'number' && Number.isInteger(v) && v >= 0 && v <= 24);
  return [...new Set(hours)].sort((a, b) => a - b);
}

/** Khoảng số giờ tính mà mốc `hour` được dùng; giờ chưa hợp lệ ⇒ null. `hours` = kết quả `validHours`. */
export function tierRange(hour: unknown, hours: readonly number[], mode: number, toDayAfter: number | null): TpfhRangeText | null {
  const index = typeof hour === 'number' ? hours.indexOf(hour) : -1;
  if (index < 0) return null;
  const at = hours[index];
  let lo: number;
  let hi: number | null;
  if (mode === 1) {
    lo = index === 0 && at <= 1 ? 0 : at;
    hi = index < hours.length - 1 ? hours[index + 1] - 1 : toDayAfter === null ? null : at + toDayAfter - 1;
  } else {
    lo = index === 0 ? 0 : hours[index - 1] + 1;
    hi = at;
  }
  if (hi === 0) return { key: 'grace' };
  if (hi === null) return lo <= 1 ? { key: 'all' } : { key: 'over', params: { from: lo - 1 } };
  return lo <= 1 ? { key: 'upTo', params: { to: hi } } : { key: 'between', params: { from: lo - 1, to: hi } };
}

/** Giờ lớn nhất CHƯA có giá ở đầu bảng (chỉ xảy ra với cách «mốc thấp hơn» và mốc đầu > 1); không thiếu ⇒ null. */
export function gapUpTo(hours: readonly number[], mode: number): number | null {
  return mode === 1 && hours.length > 0 && hours[0] > 1 ? hours[0] - 1 : null;
}

/** Câu «khách ở quá mốc cuối thì sao» — khoá dưới `ticket-price-for-hour.board.beyond.*`; không cần nói ⇒ null. */
export function beyondText(hours: readonly number[], mode: number, toDayAfter: number | null): { key: 'keep' | 'keepThenDay' | 'day'; params: { max: number; to: number } } | null {
  if (!hours.length) return null;
  const max = hours[hours.length - 1];
  if (mode === 1) {
    if (toDayAfter === null) return null;
    const end = max + toDayAfter - 1;
    return { key: 'day', params: { max: end, to: end } };
  }
  if (toDayAfter === null) return { key: 'keep', params: { max, to: max } };
  if (toDayAfter <= 1) return { key: 'day', params: { max, to: max } };
  return { key: 'keepThenDay', params: { max, to: max + toDayAfter - 1 } };
}
