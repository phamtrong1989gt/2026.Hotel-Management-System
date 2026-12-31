// check-in/reservation-check-in-form.component.ts — M12 + M13 «Check-in» (F-06-05, dialog-lg): chạy kiểm CHẶN ở máy chủ TRƯỚC (dừng ở lỗi đầu, hiện nguyên văn; thiếu khách / giấy tờ kèm lối sang khách trong phòng),
// qua hết mới hiện hộp xác nhận: banner khách hạng cao, cảnh báo mềm («Vẫn Check-in?»), danh sách khách kèm ô tick đồng ý nhận thông báo (mặc định KHÔNG tick). Gửi ĐỦ ExpectedStatus / ExpectedRoomId / ExpectedDate / AcknowledgedWarnings;
// RequestId theo ý định (lessons #22); ERR-DAY / ERR-STATE ⇒ nạp lại kiểm trước; lỗi giữ hộp. Hộp tự dựng vì cần ô tick THEO TỪNG khách (UI-06-05-6).
// dev chốt 2026-12-03 (decisions #92, review A4): dialog-md; MỘT hộp «Cần lưu ý»; bảng khách; chặn vì khách ⇒ nút «Mở khách trong phòng» đóng hộp với kết quả 'openGuests' (hộp đơn chọn phòng-đơn).
// Đợt 2 UI (bản mẫu dev chốt 2026-12-09): đối tượng = dải ngữ cảnh ở đầu hộp (thay bảng nhiều dòng), hậu quả = một câu ngắn dưới bảng khách.
// R-06-05-31 (dev 2026-12-13): Check-in xong phòng thuê ngày đến sớm ⇒ hỏi thu phụ phí đến sớm ở hộp nhỏ (surcharge/early-fee-dialog) — Folio tính, «Để sau» không ghi gì.
import { ChangeDetectionStrategy, Component, ElementRef, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { requiredWithMessage } from '@core/utils/field-validators.util';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import { revealInvalidFields } from '../reservation.write-base';
import { firstValueFrom } from 'rxjs';
import { ConfirmationDialogComponent } from '@ui/dialogs/confirmation/confirmation.component';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import type { Observable } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { SimpleTableColumn } from '@ui/simple-table';
import { formatDateTime } from '@core/utils/date.util';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import type { ContextChange } from '@core/services/role-context.service';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { ReservationCheckInPrecheckDTO, ReservationDTO, ReservationGuestDTO, ReservationRoomDTO, ReservationRoomSaveResultDTO } from '../reservation.model';
import { ReservationService } from '../reservation.service';
import { LoadGate, takeReady } from '../../../shared/stable-load.util';
import { buildCheckInPayload, dupAccepted, fingerprintOf, mustStop, outcomeKind } from '../reservation.util';
import { newReservationIntent, sendWithIntent } from '../reservation.intent';
import { dialogContextReaction } from '../reservation.ui.util';
import { DIALOG_DAY, DIALOG_STAMP, actualIssue, composeActual, durationText, timeOfStamp, vsStandard } from '../reservation.dialog.util';
import { TimeMarks, checkInPastNote, liveActualMax, receiveMarks } from '../time-marks.util';
import { BandCell, roomBandCell, stayBandCell } from '../reservation.band.util';
import { BAND_FORMAT, ReservationContextBandComponent } from '../context-band/reservation-context-band.component';
import { systemDayText } from '../reservation.detail.util';
import { roleKeyOf } from '@ui/base/object-history';
import { FolioService } from '../../folio/folio.service';
import type { FolioRoomChargePreviewDTO } from '../../folio/folio.model';
import { ReservationEarlyFeeData, ReservationEarlyFeeDialogComponent } from '../surcharge/early-fee-dialog.component';
import { readSurcharge, surchargeParams } from '../surcharge/surcharge.util';

/** Kết quả đóng hộp khi người dùng bấm «Mở khách trong phòng» ở trạng thái chặn (G8 — hộp đơn chọn phòng-đơn, mở khu khách). */
export const CHECK_IN_OPEN_GUESTS = 'openGuests';

export interface ReservationCheckInData {
  room: ReservationRoomDTO;
  /** Mã đặt phòng + người đặt (dải ngữ cảnh — G1). */
  bookingReference?: string | null;
  ordererFullName?: string | null;
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onChanged?: () => void;
  /** Kết quả lượt nạp đầu đã gọi trước khi mở hộp (`openWhenReady`) — dùng MỘT lần qua `takeReady`. */
  ready?: Observable<any> | null;
}

@Component({
  selector: 'app-reservation-check-in-form',
  templateUrl: './reservation-check-in-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ReservationContextBandComponent],
  providers: [ReservationService, FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationCheckInFormComponent extends BaseDialogModuleComponent<ReservationDTO, unknown, ReservationService> implements OnInit, OnDestroy {
  override moduleName = 'Reservation';
  override modulePrefix = 'reservation';

  /** Đang nạp — chống nháy: khung xương chỉ hiện khi nạp > 250 ms, đã hiện thì giữ ≥ 300 ms (features/shared/stable-load.util.ts). Gán `loading = …` bật / tắt `loadGate`. */
  get loading(): boolean { return this.loadGate.pending; }
  /** Đặt trạng thái nạp: đi qua LoadGate (stable-load.util) — khung xương chỉ hiện khi chờ quá ~250 ms, tránh chớp khi mở hộp. Tham số: true = đang nạp. Trả về: không. */
  set loading(value: boolean) { this.loadGate.set(value); }
  readonly loadGate = new LoadGate(() => this.cdr.markForCheck());
  busy = false;
  failed = false;
  precheck: ReservationCheckInPrecheckDTO | null = null;
  /** Mốc giờ máy chủ của lượt đọc gần nhất (A-233). */
  private marks: TimeMarks | null = null;
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;
  consent = new Set<number>();
  /** Dải ngữ cảnh ở đầu hộp: Phòng (mã đơn · khách) · Lưu trú. */
  band: BandCell[] = [];
  /** `[trackBy]` bảng khách (có ô tick nhận thông báo) — theo Id dòng khách của phòng-đơn (dev 2026-12-24, S4). */
  readonly trackGuest = (_: number, row: ReservationGuestDTO): number => row.id;
  /** Cột bảng khách: Họ tên (còn lại) · Giấy tờ 124 · Nhận thông báo 128 (cột cố định — Y4). */
  readonly guestColumns: SimpleTableColumn<ReservationGuestDTO>[] = [
    { key: 'fullName', label: 'reservation.fullName', ellipsis: true },
    { key: 'documentState', label: 'reservation.checkIn.colDocument', width: '124px' },
    { key: 'consent', label: 'reservation.checkIn.colConsent', width: '128px' },
  ];
  /** Khách sạn đã đổi sau khi mở hộp ⇒ giữ hộp, khoá Check-in (chốt 1 A-146). */
  hotelChanged = false;
  private readonly intent: RequestIntent;
  private destroyed = false;
  /** Đơn vị của vai trò LÚC MỞ hộp (A-83). */
  private readonly openedDepartment = this.roleContext.currentDepartment;
  /** Phần tử gốc của hộp — `revealInvalidFields` (write-base; `focusFirstInvalid` của lõi) tìm ô lỗi ĐẦU theo DOM trong phần tử này (#115). */
  private readonly host: HTMLElement;
  private readonly folio: FolioService;

  /** Dựng form / bộ giữ mã lệnh theo người dùng + khách sạn + việc và gắn dịch vụ đơn đặt phòng cho hộp. */
  constructor(
    dialogRef: MatDialogRef<ReservationCheckInFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationCheckInData,
    injector: Injector,
  ) {
    super(injector, ReservationService, dialogRef);
    this.host = injector.get(ElementRef).nativeElement as HTMLElement;
    this.folio = injector.get(FolioService);
    // dev chốt 2026-12-04 (decisions #101): «Giờ nhận thực tế» = ngày của mốc mặc định (giờ máy chủ lúc mở hộp) + giờ người dùng chọn; lỗi đỏ trên ô (validator)
    // Bắt buộc khai ở FormControl (FORM-REQ-04 — decisions #106 mục 6): Validators.required cấp dấu *, requiredWithMessage giữ đúng câu «Nhập giờ nhận thực tế» như trước
    this.form = this.fb.group({
      actualCheckInTime: [null as string | null, [Validators.required, requiredWithMessage('reservation.checkIn.err.actual.required'), (c: AbstractControl) => this.actualValidator(c)]],
    });
    this.intent = newReservationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, `checkin:${data.room.id}`);
  }

  /** Lượt nạp đầu của hộp — hộp đơn gọi TRƯỚC khi mở (`openWhenReady`: API về nhanh ⇒ hộp mở ra đã đủ nội dung, không khung xương / đổi chiều cao); hộp tự gọi khi Thử lại / Làm mới. */
  static source(service: ReservationService, data: ReservationCheckInData) {
    return service.checkInPrecheck(data.room.id);
  }

  /** Khởi tạo màn: nạp dữ liệu đầu tiên của hộp / danh sách. */
  ngOnInit(): void {
    this.initFormWithDto();
    const options = this.controlOptions?.['actualCheckInTime'];
    if (options) options.label = 'reservation.checkIn.form.actualCheckInTime';   // dấu * từ Validators.required của ô (không gán tay)
    this.buildBand();
    this.loadPrecheck();
  }

  /** Đánh dấu màn đã huỷ và huỷ các lượt nạp đang bay để không ghi đè màn đã đóng (lessons #25). */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.loadGate.dispose();
  }

  /** Ngữ cảnh đổi khi hộp mở (chốt 1 A-146): CHỈ tài khoản đổi + khách sạn khác lúc mở ⇒ GIỮ hộp, khoá Check-in, báo; danh mục / làm mới cùng khách sạn ⇒ bỏ qua. */
  protected override onContextChanged(change: ContextChange): void {
    if (dialogContextReaction(change, this.openedDepartment, this.roleContext.currentDepartment) !== 'lock') return;
    this.hotelChanged = true;
    this.topNote = { tone: 'error', text: this.translate.instant('reservation.hotelChanged') };
    this.cdr.markForCheck();
  }

  /** Mã phòng ở tiêu đề / nút chính (loại phòng đã ở dải ngữ cảnh); phòng-đơn chưa xếp ⇒ «Chưa xếp». */
  private get roomLabel(): string { return this.data.room.roomCode || this.translate.instant('reservation.dlg.unassigned'); }

  /** Tiêu đề hộp dựng từ khoá dịch kèm mã phòng đang mở. */
  get titleText(): string {
    const room = this.roomLabel;
    return this.translate.instant(this.precheck && !this.precheck.canCheckIn ? 'reservation.checkIn.titleBlocked' : 'reservation.checkIn.title', { room });
  }

  /** Chữ nút chính: «Check-in phòng ‹mã›» / «Vẫn Check-in» khi có cảnh báo (C4). */
  get confirmText(): string {
    if (this.hasWarnings) return this.translate.instant('reservation.checkIn.confirmAnyway');
    return this.translate.instant('reservation.checkIn.confirmRoom', { room: this.roomLabel });
  }

  /** Dựng dải ngữ cảnh từ phòng-đơn hộp đơn đã truyền (không chờ API — chiều cao đầu hộp không đổi khi kiểm trước về). */
  private buildBand(): void {
    const t = (key: string, params?: Record<string, unknown>) => this.translate.instant(key, params);
    this.band = [
      roomBandCell(this.data.room, [this.data.bookingReference, this.data.room.representativeGuestName ?? this.data.ordererFullName], t, 1.1),
      stayBandCell(this.data.room, BAND_FORMAT, t),
    ];
  }

  /** Chữ badge «Ngày HT» của đầu hộp (ngày hệ thống máy chủ trả ở kiểm trước). */
  get systemDay(): string | null { return systemDayText(this.precheck?.systemDate, (i) => this.translate.instant(`reservation.grid.dow.${i}`)); }

  /** Khách hạng cao của phòng-đơn «Họ tên (Hạng)» — MỘT hộp thông tin gọn (không chặn, A4-4); rỗng ⇒ không hiện. */
  get vipText(): string { return (this.precheck?.vipGuests ?? []).map((v) => `${v.fullName ?? ''} (${v.guestClassName ?? ''})`).join(', '); }

  /** Lối ra khi chặn vì thiếu khách / giấy tờ: đóng hộp với kết quả 'openGuests' — hộp đơn chọn phòng-đơn này và mở khu khách (G8, UI-06-05-2). */
  openGuests(): void { this.close(CHECK_IN_OPEN_GUESTS); }

  /** Nút chính khoá khi đang nạp hoặc lượt đọc gần nhất hỏng — không cho bấm theo kiểm trước cũ. Giờ đã nhập + ô đồng ý giữ nguyên để Thử lại không đè. */
  get locked(): boolean { return this.loading || this.failed; }

  /** Có cảnh báo mềm ⇒ hộp hỏi «Vẫn Check-in?» (người dùng xác nhận mới gửi AcknowledgedWarnings = true). */
  get hasWarnings(): boolean { return (this.precheck?.warnings.length ?? 0) > 0; }

  /** Kiểm trước ở máy chủ (không ghi); hộp xác nhận KHÔNG hiện trước khi mọi kiểm chặn đạt (R-06-05-4). */
  loadPrecheck(): void {
    if (this.hotelChanged) return;
    this.loading = true;
    this.failed = false;
    const turn = this.roleContext.currentDepartment;
    takeReady(this.data, () => ReservationCheckInFormComponent.source(this.service, this.data)).subscribe({
      next: (res) => {
        if (this.hotelChanged || mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const outcome = this.responseAdapter.mutation(res);
        this.precheck = outcome.ok ? this.responseAdapter.payload<ReservationCheckInPrecheckDTO>(res) : null;
        this.marks = receiveMarks(this.precheck?.timeMarks);
        if (!this.precheck) this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('reservation.checkIn.failed') };
        const time = this.form.get('actualCheckInTime')!;
        if (this.precheck && time.pristine) time.setValue(timeOfStamp(this.precheck.defaultActualCheckInTime ?? null), { emitEvent: false });   // mặc định = giờ máy chủ; người dùng đã sửa thì giữ khi nạp lại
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

  /** Mốc giờ nhận thực tế đang chọn «yyyy-MM-ddTHH:mm» (ngày của mốc mặc định + giờ ở ô); sai ⇒ null. */
  get actualStamp(): string | null { return composeActual(this.precheck?.defaultActualCheckInTime, this.form.get('actualCheckInTime')?.value); }

  /** Ngày của giờ nhận thực tế (dd/MM/yyyy — tooltip của ô giờ). */
  get actualDay(): string { return this.precheck?.defaultActualCheckInTime ? formatDateTime(this.precheck.defaultActualCheckInTime, DIALOG_DAY) || '' : ''; }

  /** Validator ô giờ nhận thực tế: thiếu / sau hiện tại / trước ngày hệ thống ⇒ lỗi mang câu (đỏ trên ô — Y2). */
  private actualValidator(c: AbstractControl): ValidationErrors | null {
    if (!this.precheck) return null;
    const issue = actualIssue(composeActual(this.precheck.defaultActualCheckInTime, c.value), liveActualMax(this.marks), this.marks?.actualMin ?? null);   // A-233: chặn trên / dưới theo mốc MÁY CHỦ; chưa có mốc ⇒ máy chủ quyết
    const key = issue === 'before' && this.marks?.clockBehind ? 'beforeToday' : issue;
    return issue ? { actualCheckIn: { messageKey: `reservation.checkIn.err.actual.${key}` } } : null;
  }

  /** Câu nhắc khi đã qua nửa đêm mà chưa Đóng ngày (thuê ngày — R-06-05-19 (b)). */
  get clockPastNote(): boolean { return checkInPastNote(this.marks, this.data.room.rentalType === 1); }

  /** So giờ nhận thực tế với giờ chuẩn nhận phòng: «Sớm 3 giờ 10 phút (chuẩn 14:00)»; thuê ngày trong ân hạn nói rõ không tính phụ phí (R-06-05-13 (b)). */
  get vsText(): string {
    const v = vsStandard(this.actualStamp, this.precheck?.checkInTimeStandard, 'in');
    if (!v) return '';
    const t = (key: string, params?: Record<string, unknown>) => this.translate.instant(key, params);
    const std = this.precheck?.checkInTimeStandard ?? '';
    if (v.tone !== 'early') return t('reservation.checkIn.vs.normal', { std });   // vsStandard(…, 'in') chỉ trả early | normal — khoá `vs.late` trùng nội dung đã bỏ (dev 2026-12-24, S11)
    const grace = this.precheck?.minutesBlock ?? 0;
    const key = this.data.room.rentalType === 0 && v.minutes <= grace ? 'vsEarlyGrace' : 'vsEarly';
    return t(`reservation.surcharge.${key}`, { d: durationText(v.minutes, t), std, grace });
  }

  /** Giờ nhận thực tế sớm tới mức đáng chú ý (thuê ngày: quá ân hạn) — tô cảnh báo dòng so sánh. */
  get early(): boolean {
    const v = vsStandard(this.actualStamp, this.precheck?.checkInTimeStandard, 'in');
    return v?.tone === 'early' && v.minutes > (this.data.room.rentalType === 0 ? this.precheck?.minutesBlock ?? 0 : 0);
  }

  /** Chỉ phòng thuê NGÀY và có quyền ghi tiền phòng hệ thống (Folio/PostRoomCharge) mới hỏi thu phụ phí đến sớm. */
  private get feeCandidate(): boolean {
    if (this.data.room.rentalType !== 0) return false;
    const key = roleKeyOf(this.roleContext, 'Folio', 'PostRoomCharge');
    return !!key && this.hasRole(key);
  }

  /** Báo trước sẽ hỏi thu sau khi Check-in. */
  get willAsk(): boolean { return this.early && this.feeCandidate; }

  /** Phụ phí đến sớm của phòng vừa Check-in (R-06-05-31): có số tiền ⇒ `offer` (dữ liệu hộp hỏi thu); thiếu giá / đọc hỏng ⇒ `note` (câu để `tellDone` báo); không phải thu ⇒ rỗng. */
  private async earlyFeeOffer(): Promise<{ offer?: ReservationEarlyFeeData; note?: string }> {
    if (!this.feeCandidate) return {};
    const room = this.data.room;
    const failed = { note: this.translate.instant('reservation.surcharge.previewFailed') as string };
    try {
      const res = await firstValueFrom(this.folio.roomChargePreview(surchargeParams('EAL_IN', room.reservationId, room.id)));
      const dto = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<FolioRoomChargePreviewDTO>(res) : null;
      if (!dto) return failed;
      const quote = readSurcharge(dto, room.id);
      if (quote.kind === 'noPrice') return { note: `${this.translate.instant('reservation.surcharge.titleIn')}: ${this.translate.instant('reservation.surcharge.noPrice', { message: quote.message })}` };
      if (quote.kind !== 'amount') return {};
      return { offer: {
        reservationId: room.reservationId, reservationRoomId: room.id, roomCode: this.roomLabel, line: quote.line, vsText: this.vsText, grace: this.precheck?.minutesBlock ?? 0,
        modulePrefix: this.data.modulePrefix, moduleName: this.data.moduleName, roleKey: this.data.roleKey, onChanged: this.data.onChanged,
      } };
    } catch {
      return failed;
    }
  }

  /** Báo đã Check-in bằng ĐÚNG MỘT câu (thông báo sau đè mất thông báo trước): chưa thu được phụ phí ⇒ cảnh báo kèm lý do; có câu đồng ý nhận thông báo ⇒ câu đó; hộp phụ phí sắp mở ⇒ thôi, tiêu đề hộp đã nói. */
  private tellDone(messages: string[], note: string | undefined, asking: boolean): void {
    const title = this.translate.instant('reservation.checkIn.done', { room: this.roomLabel });
    if (note) this.gSnack.warn({ title, description: [note, ...messages].join(' '), duration: 9000 });
    else if (messages.length > 0) this.gSnack.info({ title: this.translate.instant('reservation.checkIn.consentDone'), description: messages.join(' '), duration: 6000 });
    else if (!asking) this.gSnack.success({ title });
  }

  /**
   * Có cần hỏi lại trước khi ghi không: hộp đang nhắc điều cần lưu ý (cảnh báo mềm, thuê NGÀY đến sớm quá ân hạn, đã qua nửa đêm mà chưa Đóng ngày) ⇒ hỏi lại.
   * Thuê giờ vào lúc nào cũng được, không có phụ phí đến sớm ⇒ sớm hơn giờ chuẩn không phải điều cần lưu ý.
   * Không có gì để lưu ý thì chính hộp này là bước xác nhận, bấm nút là ghi (dev 2026-12-31, decisions #197).
   */
  get askAgain(): boolean { return this.hasWarnings || (this.early && this.data.room.rentalType === 0) || this.clockPastNote; }

  /** Hộp HỎI LẠI khi có điều cần lưu ý (dev chốt 2026-12-04, thu hẹp 2026-12-31): phòng, giờ nhận thực tế, so giờ chuẩn / phụ thu — hộp xác nhận ngắn của lõi. */
  private async confirmSummary(stamp: string): Promise<boolean> {
    const room = this.roomLabel;
    const at = formatDateTime(stamp, DIALOG_STAMP) || stamp;
    const ref = this.dialog.open(ConfirmationDialogComponent, {
      data: {
        title: this.translate.instant('reservation.checkIn.summaryTitle', { room }), message: this.translate.instant('reservation.checkIn.summary', { at, vs: this.vsText }),
        icon: 'login', variant: 'primary', okLabel: this.translate.instant('reservation.checkIn.summaryOk'), cancelLabel: this.translate.instant('reservation.cancel'), focusOk: true,
      },
      disableClose: true, autoFocus: false, panelClass: ['dialog-sm', 'dialog-confirmation'],
    });
    return !!(await firstValueFrom(ref.afterClosed()));
  }

  /** Check-in: giờ nhận thực tế hợp lệ (lỗi ⇒ đỏ trên ô) → hỏi lại CHỈ khi có điều cần lưu ý (`askAgain`) → ghi; một ý định = một RequestId; lỗi giữ hộp; state / day ⇒ nạp lại kiểm trước. */
  async confirm(): Promise<void> {
    const p = this.precheck;
    if (this.hotelChanged || this.locked || !p?.canCheckIn || !p.systemDate || this.busy || !this.hasRole(this.data.roleKey.CheckIn)) return;
    const time = this.form.get('actualCheckInTime')!;
    time.updateValueAndValidity({ emitEvent: false });
    const actual = this.actualStamp;
    if (time.invalid || !actual) { await revealInvalidFields([this.form], this.host, this.cdr, this.destroyed); return; }   // #115: lõi hiện lỗi TRÊN ô + nhảy tới ô
    if (this.askAgain) {
      const asked = this.roleContext.currentDepartment;
      if (!(await this.confirmSummary(actual)) || mustStop(this.destroyed, asked, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID)) || this.hotelChanged) return;   // lessons #25
    }
    this.busy = true;
    let done = false;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const draft = buildCheckInPayload(this.data.room, p.systemDate.slice(0, 10), this.hasWarnings, [...this.consent], '', actual);
      const sent = await sendWithIntent(this.intent, fingerprintOf({ ...draft, warnings: p.warnings }), (requestId) => this.service.checkIn({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const saved = this.responseAdapter.payload<ReservationRoomSaveResultDTO>(sent.res);
      if (kind === 'ok' || (kind === 'dup' && dupAccepted(sent.attempt, saved?.status === 3 && saved.reservationRoomId === this.data.room.id))) {
        this.data.onChanged?.();
        const messages = this.responseAdapter.payload<{ consentMessages?: string[] }>(sent.res)?.consentMessages ?? [];
        const fee = await this.earlyFeeOffer();   // hỏi Folio khi hộp còn mở (nút đang bận) rồi mới đóng
        // đóng hộp hoặc đổi khách sạn trong lúc hỏi Folio ⇒ không mở hộp thu của phòng khách sạn cũ, nhưng vẫn báo đã Check-in
        const offer = !this.destroyed && turn === this.roleContext.currentDepartment ? fee.offer : undefined;
        this.tellDone(messages, fee.note, !!offer);
        if (this.destroyed) return;
        done = true;
        this.close(true);
        if (offer) this.dialog.open(ReservationEarlyFeeDialogComponent, { data: offer, autoFocus: false, panelClass: ['dialog-sm'], disableClose: true });
        return;
      }
      if (kind === 'dup') {
        // ERR-DUP KHÔNG tự coi là thành công: chỉ khi đúng lần đang làm (mã do chính hộp này gửi, cùng nội dung, bản ghi trả khớp) — còn lại giữ hộp và cảnh báo (isSameDuplicate, lessons #22).
        this.topNote = { tone: 'warn', text: this.translate.instant('reservation.dupWarn') };
        this.data.onChanged?.();
        return;
      }
      // máy chủ từ chối giờ nhận thực tế (field ActualCheckInTime — sau hiện tại / trước ngày hệ thống) ⇒ câu máy chủ TRÊN ô, không g-note (#115: placeServerFieldError của lõi, bỏ setErrors tay)
      if (placeServerFieldError(this.form, sent.outcome.field, sent.outcome.message)) return;
      this.topNote = { tone: kind === 'state' || kind === 'busy' || kind === 'day' || kind === 'room' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('reservation.checkIn.failed') };
      // CONFIRM_REQUIRED: cảnh báo mới xuất hiện / đã đổi sau lần kiểm trước ⇒ nạp lại kiểm trước để người dùng thấy ĐÚNG danh sách cảnh báo rồi xác nhận lại.
      if (kind === 'state' || kind === 'day' || sent.outcome.code === 'CONFIRM_REQUIRED') { this.data.onChanged?.(); this.loadPrecheck(); }
    } catch {
      // mất phản hồi: giữ hộp + mã chờ — báo rõ, không im lặng
      this.topNote = { tone: 'warn', text: this.translate.instant('reservation.lost') };
    } finally {
      this.busy = done;   // ghi xong thì giữ khoá nút tới khi hộp tắt hẳn, bấm thêm không gửi lệnh nữa
      this.cdr.markForCheck();
    }
  }
}
