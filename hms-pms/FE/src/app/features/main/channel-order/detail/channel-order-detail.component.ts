// detail/channel-order-detail.component.ts — hộp «Chi tiết đơn» (screens.yaml ChannelOrderDetail; dialog-2xl, chỉ đọc; quyền Detail). Đầu hộp: Mở đặt phòng · Bỏ qua · Đã xử lý tay · Áp dù hết phòng · Thử lại
// (theo trạng thái đơn và quyền). Làm việc xong thì nạp lại hộp (giữ nội dung cũ) và báo màn danh sách qua `onChanged`. Đổi khách sạn khi hộp đang mở ⇒ đóng.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { SurfacedHttpErrors } from '@core/http/error-notifier';
import type { ContextChange } from '@core/services/role-context.service';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { DialogHeaderAction } from '@ui/dialogs/dialog-header/dialog-header.component';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { injectPmsLinkHost } from '../../../shared/pms-link-host';
import { canOpenReservation, openReservation } from '../../../shared/pms-links';
import { LoadGate } from '../../../shared/stable-load.util';
import { mustStop } from '../../../shared/write-command.util';
import { ChannelOrderActions, OrderRunning } from '../channel-order.actions';
import type { ChannelOrderDetailDTO } from '../channel-order.model';
import { ChannelOrderService } from '../channel-order.service';
import { detailHooks, detailReply, orderHeaderActions, statusPill } from '../channel-order.util';
import { ChannelOrderDetailViewComponent } from '../parts/channel-order-detail-view.component';

@Component({
  selector: 'app-channel-order-detail',
  standalone: true,
  imports: [SharedModule, GSkeletonComponent, GErrorStateComponent, ChannelOrderDetailViewComponent],
  providers: [ChannelOrderService],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './channel-order-detail.component.html',
})
export class ChannelOrderDetailComponent extends BaseDialogModuleComponent<{ id: number }, never, ChannelOrderService> implements OnInit {
  override moduleName = 'ChannelOrder';
  override modulePrefix = 'channel-order';

  order: ChannelOrderDetailDTO | null = null;
  loadFailed = false;
  readonly gate = new LoadGate(() => this.cdr.markForCheck());

  private closed = false;
  private generation = 0;
  private readonly openedHotel = this.roleContext.currentDepartment;
  private readonly links = injectPmsLinkHost();
  private readonly actions: ChannelOrderActions;
  private readonly surfaced = inject(SurfacedHttpErrors);

  /** Gắn dịch vụ và hộp, dựng luồng việc trên đơn. */
  constructor(dialogRef: MatDialogRef<ChannelOrderDetailComponent>, @Inject(MAT_DIALOG_DATA) public override data: { dto: { id: number }; roleKey: any; onChanged?: () => void; listGone?: () => boolean; running?: OrderRunning }, injector: Injector) {
    super(injector, ChannelOrderService, dialogRef);
    const running = data.running ?? new OrderRunning();
    this.actions = new ChannelOrderActions({
      service: this.service, dialog: this.dialog, snack: this.gSnack, translate: this.translate, adapter: this.responseAdapter, surfaced: this.surfaced,
      department: () => this.roleContext.currentDepartment, running,
      ...detailHooks(data, () => this.closed, () => this.load()),
    });
    // Việc trên chính đơn này do danh sách chạy vừa xong ⇒ nạp lại hộp.
    const stop = running.onRelease((id, by) => { if (by !== this.actions && id === this.data.dto.id && !this.closed) void this.load(); });
    injector.get(DestroyRef).onDestroy(() => { this.closed = true; this.gate.dispose(); stop(); });
  }

  /** Nạp đơn khi mở hộp. */
  ngOnInit(): void { void this.load(); }

  /** Nạp đơn; nạp lại thì giữ nội dung cũ, lượt về sau lượt mới hơn bị bỏ. */
  async load(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    const generation = ++this.generation;
    this.loadFailed = false;
    if (!this.order) this.gate.start();
    try {
      const res = await firstValueFrom(this.service.detail(this.data.dto.id));
      if (mustStop(this.closed, turn, this.roleContext.currentDepartment) || generation !== this.generation) return;
      const reply = detailReply(this.order, res);
      this.order = reply.order;
      this.loadFailed = reply.failed;
      if (reply.warn !== null) this.gSnack.warn({ title: reply.warn || this.translate.instant('channel-order.detailError') });
    } catch (err) {
      if (mustStop(this.closed, turn, this.roleContext.currentDepartment) || generation !== this.generation) return;
      const reply = detailReply(this.order, null);
      this.loadFailed = reply.failed;
      if (reply.warn !== null && !this.surfaced.consume(err)) this.gSnack.warn({ title: this.translate.instant('channel-order.detailError') });
    } finally {
      if (generation === this.generation && !this.closed) { this.gate.stop(); this.cdr.markForCheck(); }
    }
  }

  /** Tiêu đề «Đơn {mã kênh}». */
  get title(): string { return this.translate.instant('channel-order.detailTitle', { code: this.order?.code ?? '…' }); }
  /** Nhãn trạng thái cạnh tiêu đề. */
  get pill() { return this.order ? statusPill(this.order.status) : null; }

  /** Nút đầu hộp theo trạng thái đơn và quyền (khối dùng chung với bản mẫu). */
  get headerActions(): DialogHeaderAction[] {
    const order = this.order;
    if (!order) return [];
    const perms = { detail: true, handle: this.hasRole(this.data.roleKey?.['Handle']), overbook: this.hasRole(this.data.roleKey?.['Overbook']) };
    const reservationId = order.reservationId;
    return orderHeaderActions(order, perms, (key) => this.translate.instant(key), {
      openReservation: reservationId && canOpenReservation(this.links) ? () => openReservation(this.links, reservationId, () => this.reload()) : undefined,
      ignore: () => this.actions.ignore(order),
      markHandled: () => this.actions.markHandled(order),
      overbook: () => this.actions.overbook(order),
      retry: () => void this.actions.retry(order),
    }, this.actions.busy(order.id));
  }

  /** Đơn đặt phòng mở từ hộp đã đổi ⇒ nạp lại hộp và danh sách. */
  reload(): void {
    if (this.closed) return;
    this.data.onChanged?.();
    void this.load();
  }

  /** Đổi khách sạn thì đóng hộp. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind === 'account' && !this.closed && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) { this.closed = true; this.close(null); }
  }

  readonly closeFn = (): void => this.close(null);
}
