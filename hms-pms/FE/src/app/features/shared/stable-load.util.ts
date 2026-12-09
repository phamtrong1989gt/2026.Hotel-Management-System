// shared/stable-load.util.ts — CHỐNG NHÁY khi mở hộp / nạp dữ liệu (dev 2026-12-03: «các form mở lên NHÁY, không mượt, cảm giác như đang gọi API bị delay»).
//
// VÌ SAO (chẩn đoán ở Reservation): (1) hộp mở với khung xương (g-skeleton) NGAY rồi API về sau ~100–300 ms ⇒ khung xương chớp một nhịp rồi bị thay cả khối;
// (2) khung xương thấp hơn nội dung thật ⇒ hộp NỞ ra, và vì MatDialog căn giữa theo chiều dọc nên CẢ HỘP nhảy lên; (3) animation mở hộp của Material chạy
// cùng lúc nội dung đổi. Ba công cụ dưới đây là MẪU CHUNG cho mọi hộp PMS:
//   • `LoadGate`      — cờ «đang nạp» có TRỄ: khung xương chỉ hiện khi chờ > LOAD_SHOW_DELAY_MS; đã hiện thì giữ ≥ LOAD_MIN_SHOWN_MS (không chớp). Trong lúc chờ
//                        trễ, nơi dùng vẽ khung xương VÔ HÌNH (`.is-invisible` của lõi) ⇒ giữ đúng chỗ, không nhảy khi khung xương hiện ra.
//   • `openWhenReady` — NẠP TRƯỚC rồi mới mở hộp (hộp nhỏ / hộp có một lượt nạp đầu): API về trong OPEN_WAIT_MS ⇒ hộp mở ra đã đủ nội dung (không khung xương,
//                        không đổi chiều cao); chậm hơn ⇒ vẫn mở, hộp nhận kết quả đang bay (không gọi lại). Lỗi đi tiếp vào hộp (hộp hiện lỗi + Thử lại như cũ).
//   • `takeReady`     — hộp lấy kết quả nạp trước MỘT lần (lần sau — Thử lại / Tải lại — gọi API mới).
// Hàm thuần + rxjs, không Angular / DOM; test hành vi `scripts/tests/stable-load.util.test.mjs` (đồng hồ giả).

import { MonoTypeOperatorFunction, Observable, ReplaySubject, catchError, debounce, defaultIfEmpty, forkJoin, of, timer } from 'rxjs';

/** Chờ quá mốc này mới hiện khung xương / spinner (API nhanh hơn ⇒ không thấy gì nhấp nháy). */
export const LOAD_SHOW_DELAY_MS = 250;
/** Khung xương đã hiện thì giữ tối thiểu chừng này (dữ liệu về ngay sau khi hiện ⇒ không chớp). */
export const LOAD_MIN_SHOWN_MS = 300;
/** Nạp trước tối đa chừng này rồi mở hộp dù API chưa về (nút mở không treo lâu). */
export const OPEN_WAIT_MS = 400;

/** Đồng hồ (thay được trong test). `set` trả về khoá huỷ. */
export interface LoadClock {
  set(fn: () => void, ms: number): unknown;
  clear(handle: unknown): void;
  now(): number;
}

/** Đồng hồ thật (setTimeout — trong zone của Angular nên tự kích lượt kiểm thay đổi). */
export const REAL_CLOCK: LoadClock = {
  set: (fn, ms) => setTimeout(fn, ms),
  clear: (handle) => clearTimeout(handle as ReturnType<typeof setTimeout>),
  now: () => Date.now(),
};

export interface LoadGateOptions {
  delay?: number;
  minShown?: number;
  clock?: LoadClock;
}

/**
 * Cờ «đang nạp» có trễ + thời gian hiện tối thiểu.
 * - `pending` = CHƯA vẽ nội dung thật (đang nạp, hoặc đang giữ khung xương cho đủ thời gian tối thiểu) — nơi dùng thay `loading` bằng nó.
 * - `shown`   = khung xương đang HIỆN (đã chờ quá `delay`). `pending && !shown` ⇒ vẽ khung xương vô hình (giữ chỗ).
 * Gọi lặp `start()` khi đang nạp ⇒ không đặt lại hẹn giờ; `stop()` khi chưa nạp ⇒ không làm gì.
 */
export class LoadGate {
  private busy = false;
  private visible = false;
  private shownAt = 0;
  private showTimer: unknown = null;
  private hideTimer: unknown = null;
  private readonly delay: number;
  private readonly minShown: number;
  private readonly clock: LoadClock;

  /**
   * @param onChange gọi khi `pending` / `shown` đổi do HẸN GIỜ (nơi dùng `markForCheck`) — đổi do `start` / `stop` thì nơi gọi tự vẽ.
   * @param options trễ, thời gian hiện tối thiểu, đồng hồ (test)
   */
  constructor(private readonly onChange: () => void = () => undefined, options: LoadGateOptions = {}) {
    this.delay = options.delay ?? LOAD_SHOW_DELAY_MS;
    this.minShown = options.minShown ?? LOAD_MIN_SHOWN_MS;
    this.clock = options.clock ?? REAL_CLOCK;
  }

  /** Chưa vẽ nội dung thật (đang nạp hoặc đang giữ khung xương). */
  get pending(): boolean { return this.busy || this.visible; }

  /** Khung xương đang hiện. */
  get shown(): boolean { return this.visible; }

  /** Đang có lượt nạp thật sự (không tính thời gian giữ khung xương). */
  get loading(): boolean { return this.busy; }

  /** `true` ⇒ `start()`, `false` ⇒ `stop()` (để nơi dùng giữ được lệnh gán `loading = …` cũ qua setter). */
  set(value: boolean): void { if (value) this.start(); else this.stop(); }

  /** Bắt đầu nạp: hẹn hiện khung xương sau `delay` (đang giữ khung xương ⇒ giữ tiếp, không chớp tắt / bật). */
  start(): void {
    if (this.busy) return;
    this.busy = true;
    this.clearHide();
    if (this.visible) return;
    this.showTimer = this.clock.set(() => {
      this.showTimer = null;
      if (!this.busy) return;
      this.visible = true;
      this.shownAt = this.clock.now();
      this.onChange();
    }, this.delay);
  }

  /** Nạp xong (được hay lỗi): chưa hiện khung xương ⇒ vẽ nội dung NGAY; đã hiện ⇒ giữ cho đủ `minShown` rồi mới vẽ. */
  stop(): void {
    if (!this.busy) return;
    this.busy = false;
    this.clearShow();
    if (!this.visible) return;
    const left = this.minShown - (this.clock.now() - this.shownAt);
    if (left <= 0) { this.visible = false; return; }
    this.hideTimer = this.clock.set(() => {
      this.hideTimer = null;
      if (this.busy) return;
      this.visible = false;
      this.onChange();
    }, left);
  }

  /** Huỷ mọi hẹn giờ (hộp đóng). */
  dispose(): void {
    this.clearShow();
    this.clearHide();
  }

  /** Huỷ hẹn giờ HIỆN khung xương (đang chờ ngưỡng trễ). Tham số: không. Trả về: không. */
  private clearShow(): void {
    if (this.showTimer !== null) { this.clock.clear(this.showTimer); this.showTimer = null; }
  }

  /** Huỷ hẹn giờ ẨN khung xương (đang giữ đủ thời gian hiện tối thiểu). Tham số: không. Trả về: không. */
  private clearHide(): void {
    if (this.hideTimer !== null) { this.clock.clear(this.hideTimer); this.hideTimer = null; }
  }
}

export interface OpenWhenReadyOptions {
  /** Chờ tối đa (ms) trước khi mở hộp dù API chưa về. */
  wait?: number;
  /** Báo nút mở đang chờ (true khi bắt đầu, false đúng một lần khi mở / huỷ). */
  onBusy?: (busy: boolean) => void;
  clock?: LoadClock;
}

/**
 * Nạp trước rồi mở hộp: gọi `source` NGAY (một lần), mở hộp khi `source` xong (được / lỗi) hoặc hết `wait` — cái nào tới trước.
 * Hộp nhận `ready` = kết quả của CHÍNH lượt gọi đó (phát lại cho người nghe đến muộn, kể cả lỗi) ⇒ không gọi API lần hai.
 *
 * @param source lượt nạp đầu của hộp (cùng nguồn hộp tự gọi khi không có `ready` — xem `takeReady`)
 * @param open mở hộp với `ready`
 * @returns hàm huỷ: hộp CHƯA mở ⇒ bỏ lượt nạp, không mở (nơi gọi bị huỷ); đã mở ⇒ không làm gì
 */
export function openWhenReady<T>(source: Observable<T>, open: (ready: Observable<T>) => void, options: OpenWhenReadyOptions = {}): () => void {
  const clock = options.clock ?? REAL_CLOCK;
  const replay = new ReplaySubject<T>(1);
  let opened = false;
  let cancelled = false;
  let timer: unknown = null;
  const fire = (): void => {
    if (opened || cancelled) return;
    opened = true;
    if (timer !== null) { clock.clear(timer); timer = null; }
    options.onBusy?.(false);
    open(replay.asObservable());
  };
  options.onBusy?.(true);
  const sub = source.subscribe({
    next: (value) => replay.next(value),
    error: (err) => { replay.error(err); fire(); },
    complete: () => { replay.complete(); fire(); },
  });
  if (!opened) timer = clock.set(fire, options.wait ?? OPEN_WAIT_MS);
  return () => {
    if (opened || cancelled) return;
    cancelled = true;
    if (timer !== null) { clock.clear(timer); timer = null; }
    sub.unsubscribe();
    options.onBusy?.(false);
  };
}

/** Kết quả của `loadAll`: mỗi khoá một giá trị; khoá «mềm» lỗi ⇒ `null`. */
export type LoadAllResult<S extends Record<string, Observable<unknown>>> = { [K in keyof S]: S[K] extends Observable<infer V> ? V | null : never };

/**
 * Gọi MỌI nguồn độc lập CÙNG LÚC (forkJoin — không waterfall) và trả MỘT lần khi tất cả xong ⇒ màn vẽ một lượt, không nhảy từng khối.
 * Khoá trong `soft` lỗi ⇒ `null` (khối đó hiện lỗi riêng); khoá khác lỗi ⇒ cả lượt lỗi (vd bản ghi chính).
 * Nguồn hoàn tất mà không phát ⇒ coi như `null` (forkJoin không bị «nuốt» cả lượt).
 */
export function loadAll<S extends Record<string, Observable<unknown>>>(sources: S, soft: readonly (keyof S)[] = []): Observable<LoadAllResult<S>> {
  const wrapped: Record<string, Observable<unknown>> = {};
  for (const key of Object.keys(sources)) {
    const once = sources[key].pipe(defaultIfEmpty(null));
    wrapped[key] = soft.includes(key) ? once.pipe(catchError(() => of(null))) : once;
  }
  return forkJoin(wrapped) as unknown as Observable<LoadAllResult<S>>;
}

/**
 * Gộp yêu cầu nạp lại: giá trị `true` (lần nạp ĐẦU khi mở hộp, bấm «Làm mới») đi NGAY; `false` (người dùng đang gõ / đổi ô) chờ `ms` không đổi nữa mới đi.
 * Tránh trễ thừa ở lần đầu (trước đây lần đầu cũng chờ debounce ⇒ bảng trống / «không có dữ liệu» chớp ra trước khung xương).
 */
export function debounceUnlessNow(ms: number): MonoTypeOperatorFunction<boolean> {
  return debounce((now: boolean) => (now ? of(0) : timer(ms)));
}

/** Dữ liệu hộp có thể mang kết quả nạp trước (`openWhenReady`). */
export interface ReadyHolder<T> {
  ready?: Observable<T> | null;
}

/**
 * Lấy nguồn nạp của hộp: lần ĐẦU dùng `holder.ready` (nếu có) rồi bỏ nó; các lần sau (Thử lại / Tải lại / không nạp trước) gọi `fresh()`.
 * Tác dụng phụ: xoá `holder.ready`.
 */
export function takeReady<T>(holder: ReadyHolder<T> | null | undefined, fresh: () => Observable<T>): Observable<T> {
  const ready = holder?.ready ?? null;
  if (holder) holder.ready = null;
  return ready ?? fresh();
}
