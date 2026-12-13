// parts/declaration-notice.component.ts — một dòng báo «N phòng đang ở chưa có hồ sơ» + nút Làm mới (chỉ vẽ khi N > 0 — trang quyết). Thay danh sách «Phòng đang ở chưa có hồ sơ» của màn Nhắc quá hạn.
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { SharedModule } from '@ui/shared.module';

@Component({
  selector: 'app-dcs-notice',
  standalone: true,
  imports: [SharedModule],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="g-note g-note--warn g-mb-2" role="status">
      <mat-icon>meeting_room</mat-icon>
      <span class="g-note__body">{{ 'declaration.merged.missingRooms' | translate: { n: count() } }}</span>
      <g-button type="text" size="sm" icon="sync" [disabled]="disabled()" (click)="refresh.emit()">{{ 'declaration.merged.refreshShort' | translate }}</g-button>
    </div>
  `,
})
export class DeclarationNoticeComponent {
  readonly count = input.required<number>();
  readonly disabled = input(false);
  readonly refresh = output<void>();
}
