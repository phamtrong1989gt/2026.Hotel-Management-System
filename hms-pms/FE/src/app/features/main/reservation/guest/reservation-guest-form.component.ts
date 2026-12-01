// guest/reservation-guest-form.component.ts — M22 «Chọn khách có sẵn» · M23 «Thêm khách mới» (+ M24 ứng viên trùng) · M25 «Cập nhật giờ» · M27 «Gỡ khách» (F-06-09, TX-10) trong MỘT hộp theo `mode`.
// Mọi lệnh mang ExpectedStatus + RequestId theo ý định (lessons #22); `forceCreate` là ý định MỚI (mã mới); `Existing` chỉ có «Dùng hồ sơ này» (KHÔNG Vẫn tạo mới — R-06-09-10), `Duplicate` có thêm «Vẫn tạo hồ sơ mới» (R-06-09-11).
// Cận giờ kiểm sớm cùng luật máy chủ (R-06-09-17); khách cuối của phòng-đơn Checkin không gỡ được (R-06-09-19). Lỗi giữ hộp + giá trị; dừng sau await khi hộp đóng / khách sạn đổi / hộp «bỏ thay đổi» mở (lessons #25).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { ReservationDTO, ReservationGuestDTO, ReservationRoomDTO } from '../reservation.model';
import { ReservationGuestSaveResultDTO } from '../reservation.command.model';
import { ReservationService } from '../reservation.service';
import { dupAccepted, fingerprintOf, mustStop, outcomeKind } from '../reservation.util';
import { buildAddGuest, buildAddNewGuest, buildRemove, buildUpdateTime, emailError, guestTimeError, idTypeRequired, isLastGuest, phoneError, stampToDate, toStamp } from '../reservation.form.util';
import { newReservationIntent, sendWithIntent } from '../reservation.intent';

export type ReservationGuestMode = 'pick' | 'new' | 'time' | 'remove';

export interface ReservationGuestData {
  mode: ReservationGuestMode;
  room: ReservationRoomDTO;
  guest?: ReservationGuestDTO;
  allGuests?: ReservationGuestDTO[];
  prefill?: { fullName?: string | null; phone?: string | null; email?: string | null } | null;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onChanged?: () => void;
}

@Component({
  selector: 'app-reservation-guest-form',
  templateUrl: './reservation-guest-form.component.html',
  imports: [SharedModule],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationGuestFormComponent extends BaseDialogModuleComponent<ReservationDTO, unknown, ReservationService> implements OnInit, OnDestroy {
  override moduleName = 'Reservation';
  override modulePrefix = 'reservation';

  busy = false;
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;
  candidates: number[] = [];
  outcome: string | null = null;
  nameMismatch = false;
  private readonly intent: RequestIntent;
  private readonly forceIntent: RequestIntent;
  private destroyed = false;

  /** Dựng form theo `mode` và bộ giữ mã lệnh (mỗi việc một ý định; «vẫn tạo mới» một ý định riêng). */
  constructor(
    dialogRef: MatDialogRef<ReservationGuestFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationGuestData,
    injector: Injector,
  ) {
    super(injector, ReservationService, dialogRef);
    const scope = `${data.mode}:${data.guest?.id ?? data.room.id}`;
    this.intent = newReservationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `guest-${scope}`);
    this.forceIntent = newReservationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `guest-force-${scope}`);
    const now = new Date();
    this.form = this.fb.group({
      customerId: [null], checkInTime: [data.guest ? stampToDate((toStamp(data.guest.checkInTime) ?? toStamp(now))!) : null],
      checkOutTime: [data.guest?.checkOutTime ? stampToDate(toStamp(data.guest.checkOutTime)!) : data.mode === 'remove' ? now : null],
      fullName: [data.prefill?.fullName ?? ''], sex: [null], nationalityId: [null], identificationType: [null], identificationCard: [''], birthday: [null],
      phone: [data.prefill?.phone ?? ''], email: [data.prefill?.email ?? ''], address: [''], grantEmailConsent: [false], grantSmsConsent: [false],
    });
  }

  /** Khởi tạo hộp: dựng nhãn ô. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of Object.keys(this.form.controls)) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `reservation.guest.form.${name}`;
    }
  }

  /** Đánh dấu hộp đã huỷ (lessons #25). */
  ngOnDestroy(): void {
    this.destroyed = true;
  }

  /** Đổi khách sạn / tài khoản giữa chừng ⇒ đóng hộp. */
  protected override onContextChanged(): void {
    this.close();
  }

  /** Chế độ của hộp: chọn khách có sẵn (pick), thêm khách mới (new), sửa giờ (time) hoặc gỡ khách (remove). */
  get mode(): ReservationGuestMode { return this.data.mode; }
  /** Tiêu đề hộp theo chế độ (chọn có sẵn / thêm mới / cập nhật giờ / gỡ khách). */
  get titleText(): string { return this.translate.instant(`reservation.guest.title.${this.data.mode}`); }
  /** Danh mục giới tính của lõi cho ô chọn ở form khách mới. */
  get sexOptions(): any[] { return this.categoryData?.['sexs'] ?? []; }
  /** Quốc tịch ĐANG Sử dụng của lõi cho ô chọn ở form khách mới (quốc tịch bắt buộc, R-06-09-9). */
  get nationalityOptions(): any[] { return (this.categoryData?.['nationalities'] ?? []).filter((x: any) => x?.status !== false); }
  /** Danh mục loại giấy tờ của lõi cho ô chọn (loại bắt buộc khi có số giấy tờ, R-06-09-13). */
  get idTypeOptions(): any[] { return this.categoryData?.['identificationTypes'] ?? []; }

  /** Lỗi đầu tiên (khoá i18n) của hộp hoặc null ⇒ nút lưu mở. */
  get errorKey(): string | null {
    const v = this.form.getRawValue();
    if (this.mode === 'pick') return v.customerId ? null : 'customer';
    if (this.mode === 'new') {
      if (!String(v.fullName ?? '').trim()) return 'fullName';
      if (v.sex === null || v.sex === undefined || v.sex === '') return 'sex';
      if (!v.nationalityId) return 'nationality';
      if (idTypeRequired(v.identificationCard, v.identificationType)) return 'idType';
      if (phoneError(v.phone)) return 'phone';
      if (emailError(v.email)) return 'email';
      return null;
    }

    const checkIn = toStamp(v.checkInTime);
    const checkOut = this.mode === 'remove' ? toStamp(v.checkOutTime) : toStamp(v.checkOutTime);
    if (!checkIn) return 'checkIn';
    if (this.mode === 'remove' && !checkOut) return 'checkOut';
    const timeError = guestTimeError(this.data.room, checkIn, checkOut, toStamp(new Date()) ?? '');
    if (timeError) return `time.${timeError}`;
    if (checkOut && this.data.guest && isLastGuest(this.data.allGuests ?? [], this.data.guest.id, this.data.room.status)) return 'lastGuest';
    return null;
  }

  /** Gửi lệnh của hộp theo `mode`; lỗi giữ hộp và giá trị (CMD-04 báo lỗi thì hiện nguyên văn, không gán khách). */
  async save(force = false): Promise<void> {
    if (this.errorKey !== null || this.busy || !this.hasRole(this.data.roleKey.ManageGuest)) return;
    this.busy = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const v = this.form.getRawValue();
      const status = this.data.room.status;
      const checkIn = toStamp(v.checkInTime);
      const checkOut = toStamp(v.checkOutTime);
      const room = this.data.room.id;
      const intent = force ? this.forceIntent : this.intent;
      let draft: object;
      let call: (id: string) => any;
      switch (this.mode) {
        case 'pick': { const d = buildAddGuest(room, Number(v.customerId), checkIn, status, ''); draft = d; call = (id) => this.service.addGuest({ ...d, requestId: id }); break; }
        case 'new': { const d = buildAddNewGuest(room, { ...v, checkInTime: checkIn }, status, force, ''); draft = d; call = (id) => this.service.addNewGuest({ ...d, requestId: id }); break; }
        case 'time': { const d = buildUpdateTime(this.data.guest!.id, checkIn, checkOut, status, ''); draft = d; call = (id) => this.service.updateGuestTime({ ...d, requestId: id }); break; }
        default: { const d = buildRemove(this.data.guest!.id, checkOut, status, ''); draft = d; call = (id) => this.service.removeGuest({ ...d, requestId: id }); break; }
      }

      const sent = await sendWithIntent(intent, fingerprintOf(draft), call);
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const result = this.responseAdapter.payload<ReservationGuestSaveResultDTO>(sent.res);
      const expectedCustomer = this.mode === 'pick' ? Number(v.customerId) : null;
      const matches = this.mode === 'time' || this.mode === 'remove' ? result?.reservationRoomCustomerId === this.data.guest?.id : expectedCustomer !== null ? result?.customerId === expectedCustomer : (result?.reservationRoomCustomerId ?? 0) > 0 || !!result?.outcome;
      if (kind === 'ok' || (kind === 'dup' && dupAccepted(sent.attempt, matches))) {
        if (result?.outcome === 'Existing' || result?.outcome === 'Duplicate') {
          this.outcome = result.outcome;
          this.nameMismatch = result.nameMismatch;
          this.candidates = result.outcome === 'Existing' && result.customerId ? [result.customerId] : result.candidateIds;
          this.cdr.markForCheck();
          return;
        }

        if (result?.messages?.length) this.snackBar.open(result.messages.join(' '), undefined, { duration: 7000 });
        this.data.onChanged?.();
        this.close(true);
        return;
      }
      if (kind === 'dup') {
        // ERR-DUP KHÔNG tự coi là thành công: chỉ khi đúng lần đang làm (mã do chính hộp này gửi, cùng nội dung, bản ghi trả khớp) — còn lại giữ hộp và cảnh báo (isSameDuplicate, lessons #22).
        this.topNote = { tone: 'warn', text: this.translate.instant('reservation.dupWarn') };
        this.data.onChanged?.();
        return;
      }
      this.topNote = { tone: kind === 'state' || kind === 'busy' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('reservation.guest.failed') };
      if (kind === 'state') this.data.onChanged?.();
    } catch {
      // mất phản hồi: giữ giá trị + mã chờ
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }

  /** Dùng một hồ sơ có sẵn (ứng viên trùng): gán qua lệnh gán khách có sẵn, một ý định riêng. */
  async useCandidate(customerId: number): Promise<void> {
    if (this.busy || !this.hasRole(this.data.roleKey.ManageGuest)) return;
    this.busy = true;
    const turn = this.roleContext.currentDepartment;
    try {
      const d = buildAddGuest(this.data.room.id, customerId, toStamp(this.form.getRawValue().checkInTime), this.data.room.status, '');
      const intent = newReservationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `guest-use:${this.data.room.id}:${customerId}`);
      const sent = await sendWithIntent(intent, fingerprintOf(d), (id) => this.service.addGuest({ ...d, requestId: id }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const used = this.responseAdapter.payload<ReservationGuestSaveResultDTO>(sent.res);
      if (kind === 'ok' || (kind === 'dup' && dupAccepted(sent.attempt, used?.customerId === customerId))) {
        this.data.onChanged?.();
        this.close(true);
        return;
      }
      if (kind === 'dup') {
        // ERR-DUP KHÔNG tự coi là thành công: chỉ khi đúng lần đang làm (mã do chính hộp này gửi, cùng nội dung, bản ghi trả khớp) — còn lại giữ hộp và cảnh báo (isSameDuplicate, lessons #22).
        this.topNote = { tone: 'warn', text: this.translate.instant('reservation.dupWarn') };
        this.data.onChanged?.();
        return;
      }
      this.topNote = { tone: 'error', text: sent.outcome.message || this.translate.instant('reservation.guest.failed') };
    } catch {
      // giữ hộp
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }
}
