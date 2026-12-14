// parts/tpel-tier-range.util.ts — HÀM THUẦN: diễn giải mốc phụ phí «áp khi khách đến sớm / về muộn bao lâu» (R-04-03-34, -35). Không phụ thuộc Angular.
// Số giờ tính của phụ phí luôn từ 1 trở lên (R-04-03-33). Quá mốc cuối thì giữ giá mốc cuối (R-04-03-35).

/** Khoá câu dưới `ticket-price-early-late.board.range.*` + tham số. */
export interface TpelRangeText {
  key: 'upTo' | 'between' | 'over' | 'all' | 'unused';
  params?: { from?: number; to?: number };
}

/** Các số giờ hợp lệ (số nguyên 0…24), bỏ trùng, tăng dần. */
export function validHours(values: ReadonlyArray<unknown>): number[] {
  const hours = values.filter((v): v is number => typeof v === 'number' && Number.isInteger(v) && v >= 0 && v <= 24);
  return [...new Set(hours)].sort((a, b) => a - b);
}

/** Khoảng số giờ tính mà mốc `hour` được dùng; giờ chưa hợp lệ ⇒ null. `hours` = kết quả `validHours`. */
export function tierRange(hour: unknown, hours: readonly number[], mode: number): TpelRangeText | null {
  const index = typeof hour === 'number' ? hours.indexOf(hour) : -1;
  if (index < 0) return null;
  const at = hours[index];
  const next = index < hours.length - 1 ? hours[index + 1] : null;
  // Mốc thấp hơn: mốc h dùng từ h đến trước mốc kế; mốc cuối dùng mãi. Mốc cao hơn: từ sau mốc trước đến h; mốc cuối dùng mãi.
  const lo = mode === 1 ? Math.max(at, 1) : index === 0 ? 1 : hours[index - 1] + 1;
  const hi = next === null ? null : mode === 1 ? next - 1 : at;
  if (hi !== null && hi < lo) return { key: 'unused' };
  if (hi === null) return lo <= 1 ? { key: 'all' } : { key: 'over', params: { from: lo - 1 } };
  return lo <= 1 ? { key: 'upTo', params: { to: hi } } : { key: 'between', params: { from: lo - 1, to: hi } };
}

/** Số giờ lớn nhất CHƯA có giá ở đầu phần (chỉ với cách «mốc thấp hơn» và mốc đầu > 1 — R-04-03-31); không thiếu ⇒ null. */
export function gapUpTo(hours: readonly number[], mode: number): number | null {
  return mode === 1 && hours.length > 0 && hours[0] > 1 ? hours[0] - 1 : null;
}
