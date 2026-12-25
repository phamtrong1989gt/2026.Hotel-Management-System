// context-band/reservation-context-band.component.ts — khối dùng chung của DẢI NGỮ CẢNH chỉ đọc ở đầu hộp (`g-card g-card--band` — form-dialog.md E4). Chỉ lớp lõi, không SCSS riêng.
// MỘT dạng: hàng Ô `.g-band-items` «nhãn / giá trị / dòng phụ» (`cells`); hộp hẹp nhiều ô thì `perRow` chia hàng, cột thẳng nhau. Dạng chữ cũ (`items`, nhóm B 2026-12-03) bỏ ở đợt 3 UI (decisions #124)
// khi mọi hộp vệ tinh đã chuyển sang ô.
import { ChangeDetectionStrategy, Component, Input } from '@angular/core';
import { SharedModule } from '@ui/shared.module';
import { formatDateTime } from '@core/utils/date.util';
import type { BandCell, BandFormat } from '../reservation.band.util';
import { DIALOG_DAY, DIALOG_STAMP } from '../reservation.dialog.util';

/** Bộ định dạng LÕI của ô «Lưu trú» — các hộp vận hành phòng dùng CÙNG một kiểu ngày giờ (chốt 7). */
export const BAND_FORMAT: BandFormat = {
  day: (value) => formatDateTime(value, DIALOG_DAY) || '—',
  stamp: (value) => formatDateTime(value, DIALOG_STAMP) || '—',
  time: (value) => formatDateTime(value, 'HH:mm') || '—',
};

@Component({
  selector: 'app-reservation-context-band',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  // G-13 (#110): host là phần tử INLINE ⇒ lề dưới 24 của `.body-modal > *` (U24) không có tác dụng — dải dính tiêu đề nhóm đầu (~8 px). Lớp lõi `g-stack` (khối flex dọc) cho host thành khối.
  host: { class: 'g-stack' },
  template: `
    <div class="g-card g-card--band" role="group" [attr.aria-label]="'reservation.ctx.aria' | translate" data-band="context">
      @for (row of rows; track $index; let first = $first) {
        <div class="g-band-items" [class.g-mt-2]="!first" [ngClass]="rowClass(row)">
          @for (cell of row; track cell.label) {
            <div class="g-band-item" [ngClass]="weightClass(cell)">
              <span class="g-band-item__label">{{ cell.label }}</span>
              <span class="g-band-item__value" [class.g-text--warn]="cell.tone === 'warn'" [class.g-text--error]="cell.tone === 'error'" [class.g-text--success]="cell.tone === 'success'" [attr.title]="cell.value">{{ cell.value }}</span>
              @if (cell.sub) { <span class="g-band-item__sub" [attr.title]="cell.sub">{{ cell.sub }}</span> }
            </div>
          }
        </div>
      }
    </div>
  `,
})
export class ReservationContextBandComponent {
  /** Các Ô của dải (đã dịch sẵn). */
  @Input() cells: BandCell[] | null = null;
  /** Số ô một hàng (hộp hẹp có 4 ô ⇒ hai hàng thẳng cột); 0 = mọi ô một hàng, rộng theo `flex`. */
  @Input() perRow = 0;

  /** Các hàng ô theo `perRow`. */
  get rows(): BandCell[][] {
    const all = this.cells ?? [];
    if (!this.perRow) return [all];
    return Array.from({ length: Math.ceil(all.length / this.perRow) }, (_, i) => all.slice(i * this.perRow, (i + 1) * this.perRow));
  }

  /**
   * Lớp tỉ lệ cột của một hàng (dev 2026-12-24, S11: hết style nội tuyến — lớp ở `FE/src/styles.scss`): có `perRow` ⇒ `pms-band-cols-N` (N cột bằng nhau, hàng thiếu ô vẫn thẳng cột);
   * có ô mang `flex` khác 1 ⇒ `pms-band-flex` (các ô rộng theo {@link weightClass}); còn lại ⇒ không lớp (lõi tự chia đều).
   */
  rowClass(row: BandCell[]): string {
    if (this.perRow) return `pms-band-cols-${this.perRow}`;
    return row.some((cell) => (cell.flex ?? 1) !== 1) ? 'pms-band-flex' : '';
  }

  /** Lớp bề rộng của một ô trong hàng `pms-band-flex`: `flex` 0.75 ⇒ `pms-band-w-75`; ô thường (flex 1 / không khai) ⇒ không lớp. */
  weightClass(cell: BandCell): string {
    const flex = cell.flex ?? 1;
    return !this.perRow && flex !== 1 ? `pms-band-w-${Math.round(flex * 100)}` : '';
  }
}
