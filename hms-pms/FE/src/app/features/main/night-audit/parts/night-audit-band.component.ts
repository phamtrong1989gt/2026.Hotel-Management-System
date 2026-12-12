// parts/night-audit-band.component.ts — dải ô «nhãn / giá trị» dưới tiêu đề hộp (lõi `g-card--band` đặt ở khe `[summary-band]` của đầu hộp — cùng kiểu hộp vận hành phòng; dev 2026-12-13). Chỉ lớp lõi, CHỈ VẼ.
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { SharedModule } from '@ui/shared.module';

/** Một ô của dải: nhãn (khoá dịch) và giá trị đã định dạng. */
export interface NightAuditFact { label: string; value: string; }

@Component({
  selector: 'app-night-audit-band',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  // Host là phần tử inline ⇒ `g-stack` cho thành khối.
  host: { class: 'g-stack' },
  template: `
    <div class="g-card g-card--band" role="group">
      <div class="g-band-items">
        @for (cell of cells(); track cell.label) {
          <div class="g-band-item">
            <span class="g-band-item__label">{{ cell.label | translate }}</span>
            <span class="g-band-item__value">{{ cell.value }}</span>
          </div>
        }
      </div>
    </div>
  `,
})
export class NightAuditBandComponent {
  readonly cells = input<NightAuditFact[]>([]);
}
