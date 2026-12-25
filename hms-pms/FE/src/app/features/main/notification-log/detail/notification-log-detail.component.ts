// detail/notification-log-detail.component.ts — M2 «Chi tiết dòng nhật ký» (screens.yaml NotificationLogDetail; detail-dialog dialog-xl, chỉ đọc — R-14-04-53; UI-14-04-5, 8, 9). Quyền Detail.
// Đầu hộp: «Gửi lại» (M3 — confirm lõi, API chạy TRONG hộp, UI-14-04-7) · «Gửi lại tới địa chỉ khác» (M4) — hiện theo CanResend / CanResendOther của máy chủ (R-14-04-35, 36) + quyền Resend · «Lịch sử» (nút lõi).
// Thân: ct-info hai cột có nhóm (Thông báo · Kết quả · Người nhận · Đối tượng · Liên kết dòng · Nội dung cảnh báo); dòng nguồn / nối tiếp mở lại M2 chồng lên. Không DedupKey / RenderContext.
// RequestId của Gửi lại theo ý định (lessons #22): giữ khi bấm lại cùng nội dung; khép khi máy chủ đã lưu. Đổi khách sạn khi hộp đang mở ⇒ đóng (A-145 / A-146 — chỉ khi khách sạn THẬT SỰ đổi).
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import type { ContextChange } from '@core/services/role-context.service';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import type { HeaderAction } from '@ui/table/g-header/g-header.component';
import { cellDateTime, cellPill } from '@ui/base/base-main-module.component';
import { RequestIntent } from '../../../shared/request-intent.util';
import { NOTIFICATION_CHANNEL, NotificationLogDetailDTO, NotificationResendResultDTO } from '../notification-log.model';
import { NotificationLogService } from '../notification-log.service';
import { CHANNEL_PILL, LOG_STATUS_PILL, linkedLogLabel, mustStop } from '../notification-log.util';
import { newNotificationIntent, resendCall } from '../notification-log.command';
import { NotificationResendOtherComponent } from '../resend-other/notification-resend-other.component';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

@Component({
  selector: 'app-notification-log-detail',
  templateUrl: './notification-log-detail.component.html',
  imports: [SharedModule, GSkeletonComponent, GErrorStateComponent],
  providers: [NotificationLogService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NotificationLogDetailComponent extends BaseDialogModuleComponent<{ id: number }, never, NotificationLogService> implements OnInit {
  override moduleName = 'NotificationLog';
  override modulePrefix = 'notification-log';

  loadState: 'loading' | 'ready' | 'failed' = 'loading';
  detail: NotificationLogDetailDTO | null = null;
  info: CtInfoOption[] = [];
  /** Nhóm «Chi tiết kỹ thuật» (mã nội bộ — đóng sẵn; S1a: mã không đứng ở phần chính của hộp). */
  techInfo: CtInfoOption[] = [];
  /** Nhãn «Thời điểm · Kênh» của dòng nguồn / dòng nối tiếp (null = chưa đọc được ⇒ nút hiện «Xem thông báo liên quan»). */
  previousLabel: string | null = null;
  followUpLabel: string | null = null;
  /** Đã gửi lại thành công trong lần mở hộp này (đóng trả true ⇒ màn danh sách nạp lại). */
  changed = false;

  private closed = false;
  private resendIntent: RequestIntent | null = null;

  /** Gắn dịch vụ (và hộp) vào lớp nền. */
  constructor(dialogRef: MatDialogRef<NotificationLogDetailComponent>, @Inject(MAT_DIALOG_DATA) public override data: { dto: { id: number }; roleKey: any; moduleName?: string; onChanged?: () => void }, injector: Injector) {
    super(injector, NotificationLogService, dialogRef);
    injector.get(DestroyRef).onDestroy(() => { this.closed = true; });
  }

  /** Khởi tạo: nạp chi tiết. */
  ngOnInit(): void { void this.load(); }

  /** Nạp chi tiết dòng (GetById — quyền Detail; máy chủ nạp lại theo Id, không dùng dòng lưới). */
  async load(): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    this.loadState = 'loading';
    try {
      const res = await firstValueFrom(this.service.detail(this.data.dto.id));
      if (mustStop(this.closed, turn, this.roleContext.currentDepartment)) return;
      if (!res?.status || !res.data) { this.loadState = 'failed'; return; }
      this.detail = res.data;
      this.info = this.buildInfo(res.data);
      this.techInfo = this.buildTech(res.data);
      this.previousLabel = null;
      this.followUpLabel = null;
      this.loadState = 'ready';
      void this.loadLinkLabels(res.data);
    } catch {
      this.loadState = 'failed';
    } finally {
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /** Đọc dòng nguồn / nối tiếp (cùng API chi tiết, quyền Detail) để nút ghi «Thời điểm · Kênh» thay cho mã dòng (S1a); lỗi ⇒ nút giữ chữ «Xem thông báo liên quan». */
  private async loadLinkLabels(d: NotificationLogDetailDTO): Promise<void> {
    const turn = this.roleContext.currentDepartment;
    const labelOf = async (id: number | null): Promise<string | null> => {
      if (!id) return null;
      try {
        const res = await firstValueFrom(this.service.detail(id));
        if (!res?.status || !res.data) return null;
        return linkedLogLabel(res.data.createdDate, res.data.channel == null ? '' : this.channelText(res.data.channel)) || null;
      } catch {
        return null;
      }
    };
    const [previous, followUp] = await Promise.all([labelOf(d.previousLogId), labelOf(d.followUpLogId)]);
    if (mustStop(this.closed, turn, this.roleContext.currentDepartment) || this.detail !== d) return;
    this.previousLabel = previous;
    this.followUpLabel = followUp;
    this.cdr.markForCheck();
  }

  /** Tiêu đề hộp «Thông báo [Loại]» (đang nạp: «…» — không hiện mã dòng). */
  get titleText(): string {
    return this.translate.instant('notification-log.detailDialog.title', { name: this.detail ? this.triggerText(this.detail.triggerCode) : '…' });
  }

  /** Câu vì sao không gửi lại được (UI M2): đã có dòng nối tiếp / địa chỉ đã bị xoá. */
  get resendHintKey(): string {
    if (!this.detail || this.detail.canResend || this.detail.canResendOther) return '';
    if (this.detail.followUpLogId) return 'notification-log.detailDialog.hasFollowUp';
    if (this.detail.isAddressMasked) return 'notification-log.detailDialog.masked';
    return '';
  }

  /** Nút đầu hộp: Gửi lại · Gửi lại tới địa chỉ khác (quyền Resend, theo điều kiện máy chủ) · Lịch sử (lõi). */
  get headerActions(): HeaderAction[] {
    const d = this.detail;
    const t = (k: string) => this.translate.instant(k);
    const role = this.data.roleKey?.['Resend'];
    return [
      { icon: 'send', label: t('notification-log.resend'), tooltip: t('notification-log.resend'), out: true, primary: true, role, show: !!d?.canResend, click: () => this.openResend() },
      { icon: 'forward_to_inbox', label: t('notification-log.resendOther'), tooltip: t('notification-log.resendOther'), out: true, role, show: !!d?.canResendOther, click: () => this.openResendOther() },
      ...this.dialogHeaderActions,
    ];
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Đổi khách sạn khi hộp đang mở ⇒ dừng và đóng (lessons #14, #25). Mở khoá màn / đồng bộ lại quyền ở CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (change.kind === 'account' && !this.closed && !sameHotel(this.openedHotel, this.roleContext.currentDepartment)) { this.closed = true; this.close(null); }
  }

  /** Đóng hộp bằng nút (trả true khi đã gửi lại ⇒ lưới nạp lại). Esc / bấm ra ngoài trả `undefined` — lưới biết qua `markChanged` (R8). */
  done(): void { this.close(this.changed); }

  /** Đã gửi lại thành công: ghi cờ của hộp VÀ báo nơi mở hộp ngay (`data.onChanged`) — không đợi giá trị đóng, vì Esc / bấm ra ngoài không mang cờ (review 2026-12-24 R8); hộp con mở chồng báo tiếp lên hộp cha. */
  private markChanged(): void {
    this.changed = true;
    this.data.onChanged?.();
  }

  /** Mở lại M2 cho dòng nguồn / dòng nối tiếp (chồng lên hộp này). */
  openLinked(id: number | null | undefined): void {
    if (!id) return;
    this.openEditDialog(NotificationLogDetailComponent, { id }, 'dialog-xl', () => undefined, { onChanged: () => this.markChanged() });
  }

  /** M3 — xác nhận gửi lại (confirm lõi, ô ghi chú TẮT, API chạy trong hộp — R-14-04-38…41). */
  openResend(): void {
    const d = this.detail;
    if (!d || !d.canResend) return;
    const t = (k: string, p?: object) => this.translate.instant(k, p);
    this.resendIntent ??= newNotificationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `resend:${d.id}`);
    const intent = this.resendIntent;
    const turn = this.roleContext.currentDepartment;
    this.confirmWithNote({
      title: t('notification-log.resendDialog.title'),
      message: t('notification-log.resendDialog.note', { address: d.recipientAddress ?? '—', channel: this.channelText(d.channel) }),
      facts: [
        { label: t('notification-log.triggerName'), value: this.triggerText(d.triggerCode), isTranslate: false },
        { label: t('notification-log.channel'), value: this.channelText(d.channel), isTranslate: false },
        { label: t('notification-log.recipientAddress'), value: d.recipientAddress ?? '—', isTranslate: false },
        { label: t('notification-log.attemptNo'), value: d.attemptNo, isTranslate: false },
      ],
      showNote: false,
      confirmLabel: t('notification-log.resendDialog.ok'),
      confirmColor: 'primary',
    }, () => resendCall(intent, 'resend', { logId: d.id }, (requestId) => this.service.resend({ requestId, logId: d.id })), {
      onSuccess: (res) => this.afterResend(res?.result, turn),
    });
  }

  /** M4 — hộp gửi tới địa chỉ khác (tự dựng, dialog-md). */
  openResendOther(): void {
    const d = this.detail;
    if (!d || !d.canResendOther) return;
    this.openEditDialog(NotificationResendOtherComponent, d, 'dialog-md', (result: NotificationResendResultDTO | null) => {
      if (!result || this.closed) return;
      this.markChanged();
      void this.load();
    });
  }

  /** Sau khi gửi lại thành công: báo câu máy chủ (Đã gửi / nhà cung cấp lỗi), nạp lại hộp (nút ẩn vì đã có dòng nối tiếp). */
  private afterResend(res: any, turn: unknown): void {
    if (mustStop(this.closed, turn, this.roleContext.currentDepartment)) return;
    const message = typeof res?.message === 'string' && res.message ? res.message : this.translate.instant('notification-log.resendDone');
    if (res?.data?.isDuplicate) this.gSnack.warn({ title: this.translate.instant('notification-log.duplicate') });
    else this.gSnack.success({ title: message });
    this.markChanged();
    void this.load();
  }

  /** Tên loại thông báo (i18n theo mã). */
  private triggerText(code: string): string { return this.translate.instant(`notification-log.triggers.${code}`); }

  /** Tên kênh. */
  private channelText(channel: number | null): string { return channel == null ? '—' : this.translate.instant(`notification-log.channels.${channel}`); }

  /** Khung thông tin có nhóm (R-14-04-53; UI M2). Ô rỗng «—», cờ «Có» / «Không». */
  private buildInfo(d: NotificationLogDetailDTO): CtInfoOption[] {
    const t = (k: string) => this.translate.instant(k);
    const v = (value: unknown) => (value == null || value === '' ? '—' : value);
    const yes = (b: boolean) => t(b ? 'notification-log.yes' : 'notification-log.no');
    const head = (key: string): CtInfoOption => ({ header: key, label: '', value: null });
    const row = (label: string, value: unknown, extra?: Partial<CtInfoOption>): CtInfoOption => ({ label, value: v(value), ...extra });
    const list: CtInfoOption[] = [
      head('notification-log.section.notification'),
      row('notification-log.triggerName', this.triggerText(d.triggerCode)),
      row('notification-log.channel', d.channel, { cell: cellPill(CHANNEL_PILL) }),
      row('notification-log.createdDate', d.createdDate, { cell: cellDateTime() }),
      row('notification-log.attemptNo', d.attemptNo),
      row('notification-log.isManualResend', yes(d.isManualResend)),
      head('notification-log.section.result'),
      row('notification-log.status', d.status, { cell: cellPill(LOG_STATUS_PILL) }),
      row('notification-log.reasonName', d.reasonName),
      row('notification-log.errorMessage', d.errorMessage),
      row('notification-log.sentDate', d.sentDate, d.sentDate ? { cell: cellDateTime() } : undefined),
      head('notification-log.section.recipient'),
      row('notification-log.recipientAddress', d.recipientAddress),
      row('notification-log.isAddressMasked', yes(d.isAddressMasked)),
      head('notification-log.section.object'),
      row('notification-log.bookingReference', d.bookingReference),
    ];
    if (d.channel === NOTIFICATION_CHANNEL.Internal) {
      list.push(head('notification-log.section.alert'), row('notification-log.renderedSubject', d.renderedSubject), row('notification-log.renderedBody', d.renderedBody));
    }
    return list;
  }

  /** «Chi tiết kỹ thuật» (đóng sẵn): nhà cung cấp và các mã nội bộ — chỉ để tra lỗi, không phải nội dung đọc chính (S1a). */
  private buildTech(d: NotificationLogDetailDTO): CtInfoOption[] {
    const v = (value: unknown) => (value == null || value === '' ? '—' : value);
    const row = (label: string, value: unknown, extra?: Partial<CtInfoOption>): CtInfoOption => ({ label, value: v(value), ...extra });
    return [
      row('notification-log.providerCode', d.providerCode),
      row('notification-log.providerMessageId', d.providerMessageId, { copy: !!d.providerMessageId }),
      row('notification-log.templateId', d.templateId),
      row('notification-log.customerId', d.customerId),
      row('notification-log.reservationRoomId', d.reservationRoomId),
      row('notification-log.eInvoiceId', d.eInvoiceId),
      row('notification-log.batchId', d.batchId),
      row('notification-log.sourceEventId', d.sourceEventId),
    ];
  }
}
