// parts/rsv-op-band.component.ts — DẢI NGỮ CẢNH của các hộp vận hành phòng (v3.6 mục 2): thay bảng 4–5 dòng viền kẻ để ô bắt buộc vào khung đầu. Lớp lõi `.g-card--band` + `.g-band-items`
// (ví dụ doc-v3 `dialog-parts-summary-band`). Đặt vào slot `summary-band` của g-dialog-header. Hiển thị thuần: chỉ Input. Mặc định MỘT hàng; hộp hẹp nhiều ô thì `perRow` chia thành nhiều hàng.
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { SharedModule } from '@ui/shared.module';

export interface BandCell { label: string; value: string; sub?: string; tone?: 'warn' | 'error' | 'success'; flex?: number }

@Component({
  selector: 'app-rsv-op-band',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  host: { class: 'g-card g-card--band' },
  template: `
    @for (row of rows; track $index; let first = $first) {
      <div class="g-band-items" [class.g-mt-2]="!first" [style.grid-template-columns]="columns(row)">
        @for (c of row; track c.label) {
          <div class="g-band-item">
            <span class="g-band-item__label">{{ c.label }}</span>
            <span class="g-band-item__value" [class.g-text--warn]="c.tone === 'warn'" [class.g-text--error]="c.tone === 'error'" [class.g-text--success]="c.tone === 'success'" [attr.title]="c.value">{{ c.value }}</span>
            @if (c.sub) { <span class="g-band-item__sub" [attr.title]="c.sub">{{ c.sub }}</span> }
          </div>
        }
      </div>
    }
  `,
})
export class RsvOpBandComponent {
  readonly cells = input.required<BandCell[]>();
  /** Số ô một hàng (hộp hẹp có 4 ô ⇒ 2 hàng, cột thẳng nhau). 0 = mọi ô một hàng, rộng theo `flex`. */
  readonly perRow = input(0);
  get rows(): BandCell[][] {
    const all = this.cells();
    const size = this.perRow();
    if (!size) return [all];
    return Array.from({ length: Math.ceil(all.length / size) }, (_, i) => all.slice(i * size, (i + 1) * size));
  }
  columns(row: BandCell[]): string { return this.perRow() ? `repeat(${this.perRow()}, minmax(0, 1fr))` : row.map((c) => `minmax(0, ${c.flex ?? 1}fr)`).join(' '); }
}
