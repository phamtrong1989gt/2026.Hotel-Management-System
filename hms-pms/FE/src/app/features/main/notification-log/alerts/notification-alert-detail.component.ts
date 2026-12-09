// alerts/notification-alert-detail.component.ts — M8 «Nội dung cảnh báo» (screens.yaml NotificationAlertDetail; detail-dialog dialog-md, chỉ đọc — F-14-06 R-14-06-15, 17). Quyền Alerts.
// Nạp lại theo Id (GetAlert — dòng không phải cảnh báo / khách sạn khác ⇒ «Dữ liệu không tồn tại»). Thân: Thời điểm · Loại · Cảnh báo cao · Tiêu đề · Nội dung (văn bản thuần, giữ xuống dòng).
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { cellDateTime } from '@ui/base/base-main-module.component';
import { NotificationAlertDTO } from '../notification-log.model';
import { NotificationLogService } from '../notification-log.service';
import { mustStop } from '../notification-log.util';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

@Component({
  selector: 'app-notification-alert-detail',
  templateUrl: './notification-alert-detail.component.html',
  imports: [SharedModule, GSkeletonComponent, GErrorStateComponent],
  providers: [NotificationLogService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NotificationAlertDetailComponent extends BaseDialogModuleComponent<{ id: number }, never, NotificationLogService> implements OnInit {
  override moduleName = 'NotificationLog';
  override modulePrefix = 'notification-log';

  loadState: 'loading' | 'ready' | 'failed' = 'loading';
  alert: NotificationAlertDTO | null = null;
  info: CtInfoOption[] = [];

  private closed = false;

  /** Gắn dịch vụ (và hộp) vào lớp nền. */
  constructor(dialogRef: MatDialogRef<NotificationAlertDetailComponent>, @Inject(MAT_DIALOG_DATA) public override data: { dto: { id: number }; roleKey: any }, injector: Injector) {
    super(injector, NotificationLogService, dialogRef);
    injector.get(DestroyRef).onDestroy(() => { this.closed = true; });
  }

  /** Khởi tạo: nạp cảnh báo. */
  ngOnInit(): void { void this.load(); }

  /** Nạp GetAlert. */
  async load(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    this.loadState = 'loading';
    try {
      const res = await firstValueFrom(this.service.alert(this.data.dto.id));
      if (mustStop(this.closed, turn, this.roleContext.currentDepartment)) return;
      if (!res?.status || !res.data) { this.loadState = 'failed'; return; }
      const a = res.data;
      const t = (k: string) => this.translate.instant(k);
      this.alert = a;
      this.info = [
        { label: 'notification-log.createdDate', value: a.createdDate, cell: cellDateTime() },
        { label: 'notification-log.alerts.trigger', value: t(`notification-log.triggers.${a.triggerCode}`) },
        { label: 'notification-log.alerts.isHighAlert', value: t(a.isHighAlert ? 'notification-log.yes' : 'notification-log.no') },
      ];
      this.loadState = 'ready';
    } catch {
      this.loadState = 'failed';
    } finally {
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn khi hộp đang mở ⇒ dừng và đóng (lessons #14, #25). Mở khoá màn / đồng bộ lại quyền ở CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (change.kind === 'account' && !this.closed && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) { this.closed = true; this.close(null); }
  }
}
