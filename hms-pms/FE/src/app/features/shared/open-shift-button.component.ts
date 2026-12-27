// open-shift-button.component.ts — nút «Mở ca làm việc» cạnh câu máy chủ từ chối vì CHƯA MỞ CA (A-238, K4-5): mở màn Ca làm việc ở tab mới, hộp đang nhập giữ nguyên. Không có quyền Shift/Index ⇒ không vẽ.
import { ChangeDetectionStrategy, Component, inject, input } from '@angular/core';
import { Router } from '@angular/router';
import { SharedModule } from '@ui/shared.module';
import { injectPmsLinkHost } from './pms-link-host';
import { canOpenShift, openShiftScreen } from './pms-links';

/** Mã máy chủ «Bạn chưa mở ca» (FolioRules / ShiftRules `CodeNoOpenShift`). */
export const NO_OPEN_SHIFT_CODE = 'CA_CHUA_MO';

@Component({
  selector: 'app-open-shift-button',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    @if (shown) {
      <g-button type="outlined" size="sm" icon="open_in_new" (click)="open()">{{ 'pmsLink.openShift' | translate }}</g-button>
    }
  `,
})
export class OpenShiftButtonComponent {
  /** Mã kết quả của lệnh vừa bị từ chối. */
  readonly code = input<string | null | undefined>(null);
  private readonly router = inject(Router);
  private readonly host = injectPmsLinkHost();

  /** Chỉ hiện nút khi máy chủ báo chưa mở ca và vai trò được mở màn Ca. */
  get shown(): boolean { return this.code() === NO_OPEN_SHIFT_CODE && canOpenShift(this.host); }

  /** Mở màn Ca làm việc ở thẻ mới, giữ nguyên hộp đang nhập. */
  open(): void { openShiftScreen(this.host, this.router); }
}
