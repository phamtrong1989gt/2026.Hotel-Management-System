// shared/smooth-dialog.util.ts — HỘP THOẠI nạp xong mới hiện (dev 2026-12-10: «có cách loading nào mượt hơn không» → «làm đi, tất cả»).
//
// VÌ SAO: hộp mở ra với khung xương / ô trống rồi dữ liệu về mới thay ⇒ nội dung nhảy một nhịp. `openWhenReady` (stable-load.util) giải bằng cách nạp trước
// nhưng phải sửa từng nơi mở hộp. Ở đây làm MỘT chỗ cho MỌI hộp: hộp vẫn dựng và gọi API như cũ, chỉ ẨN (nền mờ hiện ngay) tới khi các lượt gọi API nó vừa
// phát ra xong — tối đa DIALOG_HOLD_MAX_MS; chậm hơn thì hiện luôn, khung xương của hộp lo phần còn lại. Hộp không gọi API ⇒ hiện ngay.
// Nối vào Angular: smooth-dialog.providers.ts. Hàm thuần + rxjs; test `scripts/tests/smooth-dialog.util.test.mjs` (đồng hồ giả).

import { Observable, Subject, Subscription } from 'rxjs';
import { LoadClock, OPEN_WAIT_MS, REAL_CLOCK } from './stable-load.util';

/** Giữ hộp ẩn tối đa chừng này (cùng mốc chờ của `openWhenReady`). */
export const DIALOG_HOLD_MAX_MS = OPEN_WAIT_MS;
/**
 * Lượt gọi phát ra trong khoảng này TRƯỚC lúc nhận hộp vẫn tính là của hộp (hộp có thể gọi API ngay trong `open()`).
 * Cũ hơn (nạp nền, `openWhenReady` đã quá giờ chờ) thì không đợi thêm.
 */
export const DIALOG_HOLD_SLACK_MS = 50;
/** Lớp gắn vào khung hộp khi đang ẩn (kiểu ở `styles.scss`). */
export const DIALOG_HOLD_CLASS = 'pms-dialog-settling';

/** Sổ các lượt gọi API đang bay — interceptor ghi, `holdDialog` đọc. */
export class PendingRequests {
  private readonly running = new Map<number, number>();
  private lastId = 0;

  /** Phát mỗi khi một lượt gọi kết thúc (được, lỗi hay huỷ). */
  readonly settled = new Subject<void>();

  /** @param clock đồng hồ (thay được trong test) */
  constructor(private readonly clock: LoadClock = REAL_CLOCK) {}

  /**
   * Ghi một lượt gọi bắt đầu.
   * @returns hàm báo lượt đó đã xong (gọi lặp không sao)
   */
  begin(): () => void {
    const id = ++this.lastId;
    this.running.set(id, this.clock.now());
    return () => { if (this.running.delete(id)) this.settled.next(); };
  }

  /**
   * Còn lượt nào đang bay mà bắt đầu từ mốc `since` trở đi không.
   * @param since mốc thời gian (ms, theo đồng hồ của sổ)
   */
  runningSince(since: number): boolean {
    return [...this.running.values()].some((startedAt) => startedAt >= since);
  }
}

/** Phần của `MatDialogRef` mà `holdDialog` dùng. */
export interface HoldableDialog {
  addPanelClass(classes: string): unknown;
  removePanelClass(classes: string): unknown;
  afterClosed(): Observable<unknown>;
}

/**
 * Ẩn hộp vừa mở cho tới khi các lượt gọi API của nó xong, tối đa `DIALOG_HOLD_MAX_MS`.
 * Mỗi lần xét lùi một nhịp (hẹn giờ 0 ms) để hộp kịp chạy `ngOnInit`, vẽ dữ liệu vừa về hoặc gọi tiếp lượt nối sau.
 *
 * @param dialog hộp vừa mở
 * @param requests sổ các lượt gọi đang bay
 * @param clock đồng hồ (thay được trong test)
 */
export function holdDialog(dialog: HoldableDialog, requests: PendingRequests, clock: LoadClock = REAL_CLOCK): void {
  const since = clock.now() - DIALOG_HOLD_SLACK_MS;
  const subs = new Subscription();
  let check: unknown = null;
  let limit: unknown = null;
  let done = false;
  const reveal = (): void => {
    if (done) return;
    done = true;
    clock.clear(check);
    clock.clear(limit);
    subs.unsubscribe();
    dialog.removePanelClass(DIALOG_HOLD_CLASS);
  };
  const scheduleCheck = (): void => {
    clock.clear(check);
    check = clock.set(() => { if (!requests.runningSince(since)) reveal(); }, 0);
  };
  dialog.addPanelClass(DIALOG_HOLD_CLASS);
  limit = clock.set(reveal, DIALOG_HOLD_MAX_MS);
  subs.add(requests.settled.subscribe(scheduleCheck));
  subs.add(dialog.afterClosed().subscribe(reveal));
  scheduleCheck();
}
