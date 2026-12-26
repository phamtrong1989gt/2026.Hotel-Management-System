// undo/reservation-undo-form.component.ts — ĐỢT 3 (A-127) MỘT hộp hoàn tác cho phòng-đơn (dialog-md, hộp tự dựng — UI-06-10-1): Checkin ⇒ hoàn tác Check-in (K10, F-06-10) · Checkout ⇒ hoàn tác
// Check-out (K11, F-06-14) · Cancel / NoShow ⇒ hoàn tác Huỷ / NoShow (K12, F-06-15). Dải ngữ cảnh (mã đơn, phòng, giờ — không họ tên / giấy tờ) → hậu quả → vướng / cảnh báo của GetUndoPrecheck
// → Lý do bắt buộc ≤ 500 (nhắc không ghi số giấy tờ / điện thoại). Nút Xác nhận khoá khi lý do trống, đang xử lý, vướng đã biết; máy chủ kiểm lại dưới khoá. RequestId theo ý định (lessons #22);
// dừng sau await khi hộp đóng / khách sạn đổi (lessons #25). Quyền: mỗi loại một quyền riêng (UndoCheckIn / UndoCheckOut / UndoCancel).
// dev chốt 2026-12-03 (decisions #92, review A7): đối tượng MỘT cột (hết gãy chữ), ngày dd/MM/yyyy HH:mm qua formatter lõi, «còn hạn tới …» (UI-06-10-4), trạng thái cũ → mới, tiêu đề theo loại cũ (Huỷ / Khách không đến),
// MỘT nút Tải lại, «Mở Folio» khi chặn; lỗi Lý do đỏ trên ô (không ghi chú dưới ô / dòng xám).
// Đợt 2 UI (bản mẫu dev chốt 2026-12-09): đối tượng = dải 2×2 ở đầu hộp; nút «Hoàn tác …» ĐỎ (Đ2-1 — thay phần màu của #92).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { Validators } from '@angular/forms';
import { notBlank } from '@core/utils/field-validators.util';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { formatDateTime } from '@core/utils/date.util';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { RESERVATION_STATUS, ReservationRoomDTO, ReservationRoomSaveResultDTO } from '../reservation.model';
import { ReservationUndoKind, ReservationUndoPrecheckDTO } from '../reservation.undo.model';
import { RESERVATION_UNDO_REASON_MAX, buildUndo, undoBlockKey, undoKindOf, undoMatches } from '../reservation.undo.util';
import { undoDeadline } from '../reservation.dialog.util';
import { BandCell, bandCell, roomBandCell, stayBandCell } from '../reservation.band.util';
import { BAND_FORMAT, ReservationContextBandComponent } from '../context-band/reservation-context-band.component';
import { systemDayText } from '../reservation.detail.util';
import { ReservationService } from '../reservation.service';
import { takeReady } from '../../../shared/stable-load.util';
import { ReservationWriteBase, ReservationWriteData } from '../reservation.write-base';

export interface ReservationUndoData extends ReservationWriteData {
  room: ReservationRoomDTO;
  bookingReference?: string | null;
}

@Component({
  selector: 'app-reservation-undo-form',
  templateUrl: './reservation-undo-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ReservationContextBandComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationUndoFormComponent extends ReservationWriteBase implements OnInit {
  /** Đang nạp — chống nháy: khung xương chỉ hiện khi nạp > 250 ms, đã hiện thì giữ ≥ 300 ms (features/shared/stable-load.util.ts). Gán `loading = …` bật / tắt `loadGate`. */
  get loading(): boolean { return this.loadGate.pending; }
  /** Đặt trạng thái nạp: đi qua LoadGate (stable-load.util) — khung xương chỉ hiện khi chờ quá ~250 ms, tránh chớp khi mở hộp. Tham số: true = đang nạp. Trả về: không. */
  set loading(value: boolean) { this.loadGate.set(value); }
  failed = false;
  precheck: ReservationUndoPrecheckDTO | null = null;
  /** Số đọc bộ đếm đơn điệu lúc nhận bản đọc — để trừ thời gian trôi khỏi số giây máy chủ trả (A-233). */
  private receivedAt = 0;
  /** Dải ngữ cảnh 2×2: Phòng (mã đơn) · Trạng thái cũ → mới · mốc theo loại hoàn tác · Ngày HT. */
  band: BandCell[] = [];
  private readonly intent: RequestIntent;

  /** Dựng form (một ô Lý do) + bộ giữ mã của ý định hoàn tác phòng-đơn này. */
  constructor(
    dialogRef: MatDialogRef<ReservationUndoFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationUndoData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.intent = this.newIntent(`undo:${data.room.id}`);
    this.form = this.fb.group({ reason: ['', [Validators.required, notBlank, Validators.maxLength(RESERVATION_UNDO_REASON_MAX)]] });   // lỗi đỏ trên ô (A7-8); notBlank: chỉ khoảng trắng = trống (cùng luật máy chủ)
  }

  /** Lượt nạp đầu của hộp — hộp đơn gọi TRƯỚC khi mở (`openWhenReady`: API về nhanh ⇒ hộp mở ra đã đủ nội dung, không khung xương / đổi chiều cao); hộp tự gọi khi Thử lại / Làm mới. */
  static source(service: ReservationService, data: ReservationUndoData) {
    return service.undoPrecheck(data.room.id);
  }

  /** Khởi tạo: nhãn ô rồi nạp dữ liệu hộp. */
  ngOnInit(): void {
    this.initFormWithDto();
    const options = this.controlOptions?.['reason'];
    if (options) options.label = 'reservation.undo.reason';
    this.buildBand(null);
    this.loadPrecheck();
  }

  /** Loại hoàn tác: theo bản đọc của máy chủ, chưa nạp thì theo trạng thái dòng. */
  get kind(): ReservationUndoKind | null {
    return (this.precheck?.kind as ReservationUndoKind | undefined) ?? undoKindOf(this.data.room.status);
  }

  /** Người dùng có quyền của loại hoàn tác đang mở (mỗi loại một quyền — R67). */
  get permitted(): boolean { return !!this.kind && this.hasRole(this.data.roleKey[this.kind]); }

  /** Tiêu đề «Hoàn tác Check-in / Check-out / Huỷ hoặc NoShow phòng [mã]» (loại phòng ở dải ngữ cảnh). */
  get titleText(): string {
    const room = (this.precheck?.roomCode ?? this.data.room.roomCode) || this.translate.instant('reservation.dlg.unassigned');
    return this.translate.instant(this.wasNoShow ? 'reservation.undo.titleNoShow' : `reservation.undo.title.${this.kind ?? 'UndoCancel'}`, { room });
  }

  /** Loại cũ là Khách không đến (tiêu đề / dòng «Loại cũ» — A7-7). */
  private get wasNoShow(): boolean { return (this.precheck?.status ?? this.data.room.status) === RESERVATION_STATUS.NoShow; }

  /** Nút chính khoá khi vướng KHÔNG thuộc ô (chưa nạp, chặn, khác ngày); lỗi Lý do ⇒ bấm để báo đỏ (C4). */
  get locked(): boolean { return this.blockKey !== null; }

  /** «Hoàn tác Check-in» / «Hoàn tác Check-out» / «Hoàn tác Huỷ phòng» / «Hoàn tác Khách không đến» (C4). */
  get confirmText(): string { return this.translate.instant(this.wasNoShow ? 'reservation.undo.okNoShow' : `reservation.undo.ok.${this.kind ?? 'UndoCancel'}`); }

  /** Mở Folio khi bị chặn vì phí huỷ / tiền giờ / giao dịch (F-06-14 (3), F-06-15 (4)); quay về tự đọc lại. */
  openFolio(): void {
    const id = this.precheck?.reservationId ?? this.data.room.reservationId;
    if (id) this.openFolioOf(id, () => this.loadPrecheck());
  }

  /** Vướng nghiệp vụ KHÔNG thuộc ô (khoá nút chính) hoặc null; lỗi ô Lý do = validator của ô (UL31). */
  get blockKey(): string | null { return undoBlockKey(this.failed ? null : this.precheck, this.loading); }   // lượt đọc gần nhất hỏng ⇒ không cho bấm theo bản đọc cũ

  /** Đọc dữ liệu hộp (chỉ đọc): mở hộp, Làm mới, sau ERR-STATE / ERR-DAY. */
  loadPrecheck(): void {
    if (this.hotelChanged) return;   // chốt 1 A-146: khách sạn đã đổi sau khi mở hộp ⇒ không nạp dữ liệu khách sạn mới vào hộp cũ
    this.loading = true;
    this.failed = false;
    this.reloadable = false;
    const turn = this.roleContext.currentDepartment;
    takeReady(this.data, () => ReservationUndoFormComponent.source(this.service, this.data)).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        const outcome = this.responseAdapter.mutation(res);
        this.precheck = outcome.ok ? this.responseAdapter.payload<ReservationUndoPrecheckDTO>(res) : null;
        this.receivedAt = performance.now();
        if (!this.precheck) this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('reservation.undo.failed') };
        this.buildBand(this.precheck);
        this.loading = false;
        this.cdr.markForCheck();
      },
      error: () => { this.loading = false; this.failed = true; this.buildBand(null); this.cdr.markForCheck(); },   // đọc hỏng ⇒ dải về «—», không giữ mốc cũ
    });
  }

  /**
   * Dải ngữ cảnh: mã đơn, phòng, trạng thái cũ → mới, mốc theo loại (Check-in: giờ vào thực + hạn hoàn tác; Check-out: giờ rời thực; Huỷ / Không đến: lưu trú), ngày hệ thống.
   * Dựng NGAY khi mở (ô chưa có dữ liệu = «—») rồi điền khi bản đọc về. Không họ tên / giấy tờ khách (R-06-14-18).
   */
  private buildBand(p: ReservationUndoPrecheckDTO | null): void {
    const t = (key: string, params?: Record<string, unknown>) => this.translate.instant(key, params);
    const at = (value?: string | null) => (value ? BAND_FORMAT.stamp(value) : null);   // formatter lõi (A7-2)
    const room = this.data.room;
    const kind = this.kind;
    let moment: BandCell;
    if (kind === 'UndoCheckIn') {
      const left = p?.undoRemainingSeconds === null || p?.undoRemainingSeconds === undefined ? null : p.undoRemainingSeconds - (performance.now() - this.receivedAt) / 1000;   // giờ MÁY CHỦ trừ thời gian trôi (A-233)
      const due = undoDeadline(p?.statusChangedAt, p?.undoWithinMinutes, left);
      const key = !due ? null : due.expired ? 'expiredAt' : due.left < 1 ? 'untilSoon' : 'until';
      moment = bandCell(t('reservation.checkOut.checkedInAt'), at(p?.actualCheckInTime ?? room.actualCheckInTime),
        { sub: due ? t(`reservation.undo.${key}`, { at: formatDateTime(due.until, 'HH:mm'), n: due.left }) : undefined });
    } else if (kind === 'UndoCheckOut') {
      moment = bandCell(t('reservation.undo.actualOut'), at(p?.actualCheckOutTime));
    } else {
      moment = stayBandCell({ checkInTime: p?.checkInTime ?? room.checkInTime, checkOutTime: p?.checkOutTime ?? room.checkOutTime, nights: room.nights, rentalType: room.rentalType }, BAND_FORMAT, t, 1);
    }
    const transition = this.wasNoShow ? 'reservation.undo.transitionNoShow' : kind ? `reservation.undo.transition.${kind}` : null;
    this.band = [
      roomBandCell({ roomCode: p?.roomCode ?? room.roomCode, roomTypeName: room.roomTypeName }, [p?.bookingReference || this.data.bookingReference], t),
      bandCell(t('reservation.undo.stateLabel'), transition ? t(transition) : null),
      moment,
      bandCell(t('reservation.dlg.fact.systemDate'), systemDayText(p?.systemDate, (i) => t(`reservation.grid.dow.${i}`))),
    ];
  }

  /** Xác nhận hoàn tác; thành công ⇒ toast (kèm cảnh báo mềm của máy chủ), đóng, nạp lại hộp đơn. */
  async confirm(): Promise<void> {
    const p = this.precheck;
    const kind = this.kind;
    if (!p || !kind || this.locked || this.busy || !this.permitted) return;
    if (this.form.invalid) { await this.revealFieldErrors(); return; }   // lỗi đỏ trên ô Lý do + nhảy tới ô (C4, focusFirstInvalid của lõi)
    const draft = buildUndo(p, this.form.get('reason')?.value, '');
    const result = await this.write<ReservationRoomSaveResultDTO>(this.intent, draft, (requestId) => this.service.undo(kind, { ...draft, requestId }),
      (saved) => undoMatches(kind, p.reservationRoomId, saved), 'reservation.undo.failed');
    if (!result.done) {
      if (result.kind === 'state' || result.kind === 'day' || result.kind === 'blocked') this.loadPrecheck();
      return;
    }

    this.notifyDone(`reservation.undo.done.${kind}`, result.saved?.warnings, { room: p.roomCode ?? '' });
    this.data.onChanged?.();
    this.close(true);
  }
}
