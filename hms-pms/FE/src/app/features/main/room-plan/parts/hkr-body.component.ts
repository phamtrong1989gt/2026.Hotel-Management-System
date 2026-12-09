// parts/hkr-body.component.ts — THÂN hộp kết quả đổi buồng phòng hàng loạt (ui-design mục 13; chuyển từ bản mẫu 2026-12-09): câu kết luận (còn phòng nào chưa đổi, bấm gì) → số đếm → bảng từng phòng («chưa đổi» lên đầu, cột «Đang là» cùng màu + icon với ô phòng).
// Chỉ Input: dòng kết quả, trạng thái đích, đang gửi hay không. Không gọi API; trang đang xem là trạng thái riêng của khối. Thân CAO CỐ ĐỊNH theo cỡ lô nên không đổi cỡ giữa các bước của cùng một lô.
import { BreakpointObserver } from '@angular/cdk/layout';
import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { map } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { displayTone } from '../room-plan.util';
import { HKR_PAGE, hkrCounts, hkrGroup, hkrSort, hkrVerdict, type HkrBusy, type HkrGroup } from './hkr-view.util';
import { HK_DISPLAY_BASE, HK_NAME_KEYS, type HkRowResult } from './room-plan-hk.util';
import { displayPalette } from './room-plan-tones';

/** Một dòng đã sẵn để vẽ. */
interface HkrRowView {
  id: number;
  code: string;
  group: HkrGroup;
  /** null = không biết trạng thái (phòng không còn). */
  now: { tone: string; icon: string; key: string } | null;
  icon: string;
  textClass: string;
  labelKey: string;
  reasonKey: string;
  /** Khoá tên trạng thái trước đó (chỉ dòng đã xử lý). */
  beforeKey: string;
  errorCode: string;
  sending: boolean;
}

const LOOK: Readonly<Record<HkrGroup, { icon: string; textClass: string; labelKey: string }>> = {
  error: { icon: 'error', textClass: 'g-text--error', labelKey: 'error' },
  pending: { icon: 'schedule', textClass: 'g-text--warn', labelKey: 'pending' },
  changed: { icon: 'history', textClass: 'g-text--warn', labelKey: 'changed' },
  inactive: { icon: 'remove_circle_outline', textClass: 'g-text--muted', labelKey: 'skipped' },
  same: { icon: 'remove_circle_outline', textClass: 'g-text--muted', labelKey: 'skipped' },
  done: { icon: 'check_circle', textClass: 'g-text--success', labelKey: 'done' },
};

/** Từ bề ngang này trở xuống: gộp cột «Đang là» vào cột «Kết quả». */
const NARROW_QUERY = '(max-width: 479.98px)';

/** Lô tới số phòng này dùng thân thấp (đỡ trống). */
const SHORT_BATCH = 4;

@Component({
  selector: 'app-hkr-body',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './hkr-body.component.html',
  styleUrl: './hkr-body.component.scss',
})
export class HkrBodyComponent {
  /** Kết quả từng phòng, thứ tự máy chủ (Lô, STT). */
  readonly rows = input.required<readonly HkRowResult[]>();
  /** Trạng thái buồng phòng đích 0..4. */
  readonly target = input.required<number>();
  readonly busy = input<HkrBusy>('');

  private readonly narrow = toSignal(inject(BreakpointObserver).observe(NARROW_QUERY).pipe(map((s) => s.matches)), { initialValue: false });

  readonly counts = computed(() => hkrCounts(this.rows()));
  readonly targetKey = computed(() => nameKey(this.target()));
  readonly short = computed(() => this.rows().length <= SHORT_BATCH);

  readonly columns = computed<SimpleTableColumn<HkrRowView>[]>(() => {
    const code: SimpleTableColumn<HkrRowView> = { key: 'code', label: 'room-plan.hk.result.colRoom', width: '5rem' };
    const now: SimpleTableColumn<HkrRowView> = { key: 'now', label: 'room-plan.hk.result.colNow', width: '10rem' };
    const result: SimpleTableColumn<HkrRowView> = { key: 'result', label: 'room-plan.hk.result.colResult' };
    return this.narrow() ? [code, result] : [code, now, result];
  });
  readonly stacked = this.narrow;

  private readonly views = computed(() => hkrSort(this.rows()).map((r) => toView(r, this.busy())));
  readonly pages = computed(() => Math.max(1, Math.ceil(this.rows().length / HKR_PAGE)));
  /** Kết quả đổi (thử lại / tiếp tục xong) ⇒ về trang đầu, nơi có các phòng chưa đổi. */
  readonly page = linkedSignal(() => { this.rows(); return 0; });
  readonly pageRows = computed(() => this.views().slice(this.page() * HKR_PAGE, (this.page() + 1) * HKR_PAGE));

  /**
   * Hàm làm gì: câu kết luận theo tên trạng thái đích đã dịch.
   * @param status tên đã dịch. @returns tông, icon, tiêu đề, hướng dẫn. Tác dụng phụ: không.
   */
  verdict(status: string) {
    return hkrVerdict(this.counts(), this.busy(), status);
  }

  /** Lật trang. @param delta -1 hoặc 1. Tác dụng phụ: đổi trang đang xem. */
  turn(delta: number): void {
    this.page.set(Math.min(this.pages() - 1, Math.max(0, this.page() + delta)));
  }

  /** Khoá theo phòng — dòng đổi kết quả thì thay đúng dòng. */
  readonly track = (_i: number, row: HkrRowView): number => row.id;
}

/** Khoá tên trạng thái buồng phòng. @param hk 0..4. @returns khoá i18n. Tác dụng phụ: không. */
function nameKey(hk: number): string {
  return `room-plan.tile.${HK_NAME_KEYS[hk] ?? 'dirty'}`;
}

/**
 * Hàm làm gì: đổi một kết quả thành dòng vẽ.
 * @param r kết quả một phòng; @param busy đang gửi lại / chạy tiếp. @returns dòng. Tác dụng phụ: không.
 */
function toView(r: HkRowResult, busy: HkrBusy): HkrRowView {
  const group = hkrGroup(r);
  const missing = r.errorCode === 'NOT_FOUND' || r.skipReason === 'notFound';
  const reason: Record<HkrGroup, string> = {
    error: `err.${r.errorCode}`, pending: 'err.ERR-DAY', changed: '', inactive: missing ? 'err.NOT_FOUND' : 'skip.inactive', same: 'skip.noChange', done: '',
  };
  return {
    id: r.roomId,
    code: r.code,
    group,
    now: missing ? null : { tone: displayPalette(HK_DISPLAY_BASE + r.to), icon: displayTone(HK_DISPLAY_BASE + r.to).icon, key: nameKey(r.to) },
    ...LOOK[group],
    labelKey: `room-plan.hk.result.${LOOK[group].labelKey}`,
    reasonKey: reason[group] ? `room-plan.hk.result.${reason[group]}` : '',
    beforeKey: group === 'done' ? nameKey(r.from) : '',
    errorCode: group === 'error' ? r.errorCode : '',
    sending: (busy === 'retry' && group === 'error') || (busy === 'resume' && group === 'pending'),
  };
}
