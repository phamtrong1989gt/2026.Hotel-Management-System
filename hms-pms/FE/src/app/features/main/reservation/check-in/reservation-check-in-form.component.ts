// check-in/reservation-check-in-form.component.ts — M12 + M13 «Check-in» (F-06-05, dialog-lg): chạy kiểm CHẶN ở máy chủ TRƯỚC (dừng ở lỗi đầu, hiện nguyên văn; thiếu khách / giấy tờ kèm lối sang khách trong phòng),
// qua hết mới hiện hộp xác nhận: banner khách hạng cao, cảnh báo mềm («Vẫn Check-in?»), danh sách khách kèm ô tick đồng ý nhận thông báo (mặc định KHÔNG tick). Gửi ĐỦ ExpectedStatus / ExpectedRoomId / ExpectedDate / AcknowledgedWarnings;
// RequestId theo ý định (lessons #22); ERR-DAY / ERR-STATE ⇒ nạp lại kiểm trước; lỗi giữ hộp. Hộp tự dựng vì cần ô tick THEO TỪNG khách (UI-06-05-6).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { ReservationCheckInPrecheckDTO, ReservationDTO, ReservationRoomDTO, ReservationRoomSaveResultDTO } from '../reservation.model';
import { ReservationService } from '../reservation.service';
import { buildCheckInPayload, dupAccepted, fingerprintOf, mustStop, outcomeKind } from '../reservation.util';
import { newReservationIntent, sendWithIntent } from '../reservation.intent';

export interface ReservationCheckInData {
  room: ReservationRoomDTO;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onChanged?: () => void;
}

@Component({
  selector: 'app-reservation-check-in-form',
  templateUrl: './reservation-check-in-form.component.html',
  imports: [SharedModule, GSkeletonComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationCheckInFormComponent extends BaseDialogModuleComponent<ReservationDTO, unknown, ReservationService> implements OnInit, OnDestroy {
  override moduleName = 'Reservation';
  override modulePrefix = 'reservation';

  loading = true;
  busy = false;
  failed = false;
  precheck: ReservationCheckInPrecheckDTO | null = null;
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;
  consent = new Set<number>();
  private readonly intent: RequestIntent;
  private destroyed = false;

  /** Dựng form / bộ giữ mã lệnh theo người dùng + khách sạn + việc và gắn dịch vụ đơn đặt phòng cho hộp. */
  constructor(
    dialogRef: MatDialogRef<ReservationCheckInFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationCheckInData,
    injector: Injector,
  ) {
    super(injector, ReservationService, dialogRef);
    this.form = this.fb.group({});
    this.intent = newReservationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `checkin:${data.room.id}`);
  }

  /** Khởi tạo màn: nạp dữ liệu đầu tiên của hộp / danh sách. */
  ngOnInit(): void {
    this.loadPrecheck();
  }

  /** Đánh dấu màn đã huỷ và huỷ các lượt nạp đang bay để không ghi đè màn đã đóng (lessons #25). */
  ngOnDestroy(): void {
    this.destroyed = true;
  }

  /** Đổi khách sạn / tài khoản giữa chừng: dữ liệu cũ không còn đúng nên đóng hộp. */
  protected override onContextChanged(): void {
    this.close();
  }

  /** Tiêu đề hộp dựng từ khoá dịch kèm mã bản ghi đang mở. */
  get titleText(): string { return this.translate.instant('reservation.checkIn.title', { id: this.data.room.id, room: this.data.room.roomCode ?? '' }); }

  /** Có cảnh báo mềm ⇒ hộp hỏi «Vẫn Check-in?» (người dùng xác nhận mới gửi AcknowledgedWarnings = true). */
  get hasWarnings(): boolean { return (this.precheck?.warnings.length ?? 0) > 0; }

  /** Kiểm trước ở máy chủ (không ghi); hộp xác nhận KHÔNG hiện trước khi mọi kiểm chặn đạt (R-06-05-4). */
  loadPrecheck(): void {
    this.loading = true;
    this.failed = false;
    const turn = this.roleContext.currentDepartment;
    this.service.checkInPrecheck(this.data.room.id).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const outcome = this.responseAdapter.mutation(res);
        this.precheck = outcome.ok ? this.responseAdapter.payload<ReservationCheckInPrecheckDTO>(res) : null;
        if (!this.precheck) this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('reservation.checkIn.failed') };
        this.loading = false;
        this.cdr.markForCheck();
      },
      error: () => { this.loading = false; this.failed = true; this.cdr.markForCheck(); },
    });
  }

  /** Tick / bỏ tick đồng ý nhận thông báo của một khách (mặc định KHÔNG tick, không bắt buộc, không đổi AcknowledgedWarnings). */
  toggleConsent(customerId: number, on: boolean): void {
    if (on) this.consent.add(customerId); else this.consent.delete(customerId);
  }

  /** Check-in: một ý định = một RequestId; lỗi giữ hộp; state / day ⇒ nạp lại kiểm trước. */
  async confirm(): Promise<void> {
    const p = this.precheck;
    if (!p?.canCheckIn || !p.systemDate || this.busy || !this.hasRole(this.data.roleKey.CheckIn)) return;
    this.busy = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const draft = buildCheckInPayload(this.data.room, p.systemDate.slice(0, 10), this.hasWarnings, [...this.consent], '');
      const sent = await sendWithIntent(this.intent, fingerprintOf({ ...draft, warnings: p.warnings }), (requestId) => this.service.checkIn({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const saved = this.responseAdapter.payload<ReservationRoomSaveResultDTO>(sent.res);
      if (kind === 'ok' || (kind === 'dup' && dupAccepted(sent.attempt, saved?.status === 3 && saved.reservationRoomId === this.data.room.id))) {
        this.data.onChanged?.();
        const messages = this.responseAdapter.payload<{ consentMessages?: string[] }>(sent.res)?.consentMessages ?? [];
        if (messages.length > 0) this.snackBar.open(messages.join(' '), undefined, { duration: 6000 });
        this.close(true);
        return;
      }
      if (kind === 'dup') {
        // ERR-DUP KHÔNG tự coi là thành công: chỉ khi đúng lần đang làm (mã do chính hộp này gửi, cùng nội dung, bản ghi trả khớp) — còn lại giữ hộp và cảnh báo (isSameDuplicate, lessons #22).
        this.topNote = { tone: 'warn', text: this.translate.instant('reservation.dupWarn') };
        this.data.onChanged?.();
        return;
      }
      this.topNote = { tone: kind === 'state' || kind === 'busy' || kind === 'day' || kind === 'room' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('reservation.checkIn.failed') };
      // CONFIRM_REQUIRED: cảnh báo mới xuất hiện / đã đổi sau lần kiểm trước ⇒ nạp lại kiểm trước để người dùng thấy ĐÚNG danh sách cảnh báo rồi xác nhận lại.
      if (kind === 'state' || kind === 'day' || sent.outcome.code === 'CONFIRM_REQUIRED') { this.data.onChanged?.(); this.loadPrecheck(); }
    } catch {
      // mất phản hồi: giữ hộp + mã chờ
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }
}
