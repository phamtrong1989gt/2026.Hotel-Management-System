// move/reservation-move-form.component.ts — F-06-06 M2 «Đổi phòng» (K06, dialog-lg) + M3 hộp xác nhận: phòng mới (GetMoveRooms; pill buồng phòng, cảnh báo phòng chưa sạch không chặn), lý do* ≤ 500,
// cách tính giá (chỉ thuê ngày; áp khi phòng mới khác loại — máy chủ quyết). Gửi ExpectedStatus Checkin + ExpectedRoomId = phòng ĐANG ở theo bản đọc MỚI (currentRoomId); KHÔNG ExpectedDate (R-06-06-32).
// ERR-ROOM ⇒ nạp lại danh sách phòng. Nhóm «Khoá phòng cũ» KHÔNG dựng: ChangeRoomCommand chưa có trường (báo GAP). RequestId theo ý định (lessons #22); dừng sau await (lessons #25).
// dev chốt 2026-12-03 (decisions #92, review A3; đợt 2 UI 2026-12-09: ngữ cảnh = dải ở đầu hộp); «Cách tính giá» chỉ khi thuê ngày + phòng mới khác loại (GetMoveRooms trả roomTypeId — G3); lỗi ô đỏ trên ô (bỏ dòng xám đáy); nút chính nêu phòng.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { ReservationEmptyRoomDTO, ReservationEmptyRoomsDTO, ReservationRoomDTO, ReservationRoomSaveResultDTO } from '../reservation.model';
import { RESERVATION_PRICE_MODE, RESERVATION_REASON_MAX } from '../reservation.edit.model';
import { Validators } from '@angular/forms';
import { notBlank } from '@core/utils/field-validators.util';
import { buildChangeRoom, intOrNull } from '../reservation.edit.util';
import { ReservationService } from '../reservation.service';
import { takeReady } from '../../../shared/stable-load.util';
import { ReservationWriteBase, ReservationWriteData } from '../reservation.write-base';
import { movePriceApplies, roomOptionName } from '../reservation.dialog.util';
import { BandCell, bandCell, roomBandCell, stayBandCell } from '../reservation.band.util';
import { BAND_FORMAT, ReservationContextBandComponent } from '../context-band/reservation-context-band.component';
import { systemDayText } from '../reservation.detail.util';

export interface ReservationMoveData extends ReservationWriteData {
  room: ReservationRoomDTO;
  bookingReference: string;
  /** Ngày hệ thống của khách sạn (badge «Ngày HT» — DTO phòng đổi được không trả); thiếu ⇒ không hiện badge. */
  systemDate?: string | null;
}

/** Buồng phòng sạch (Clean / Inspected) — còn lại cảnh báo «chưa sạch», không chặn (R-06-06-27). */
const CLEAN_STATES = [2, 3];

@Component({
  selector: 'app-reservation-move-form',
  templateUrl: './reservation-move-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ReservationContextBandComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationMoveFormComponent extends ReservationWriteBase implements OnInit {
  /** Đang nạp — chống nháy: khung xương chỉ hiện khi nạp > 250 ms, đã hiện thì giữ ≥ 300 ms (features/shared/stable-load.util.ts). Gán `loading = …` bật / tắt `loadGate`. */
  get loading(): boolean { return this.loadGate.pending; }
  /** Đặt trạng thái nạp: đi qua LoadGate (stable-load.util) — khung xương chỉ hiện khi chờ quá ~250 ms, tránh chớp khi mở hộp. Tham số: true = đang nạp. Trả về: không. */
  set loading(value: boolean) { this.loadGate.set(value); }
  /** Dải ngữ cảnh ở đầu hộp: Phòng (mã đơn) · Lưu trú · Khách (bỏ khi không có). */
  band: BandCell[] = [];
  rooms: ReservationEmptyRoomDTO[] = [];
  options: { id: number; name: string }[] = [];
  currentRoomId: number | null = null;
  emptyMessage: string | null = null;
  /** Lỗi mạng khi nạp phòng đổi được ⇒ g-error-state + Thử lại (KHÔNG hiện như «không còn phòng»). */
  failed = false;
  readonly priceModes = [{ id: RESERVATION_PRICE_MODE.Keep, name: '' }, { id: RESERVATION_PRICE_MODE.Recalculate, name: '' }];
  private readonly intent: RequestIntent;

  /** Dựng form (phòng mới, cách tính giá, lý do) + bộ giữ mã theo phòng-đơn. */
  constructor(
    dialogRef: MatDialogRef<ReservationMoveFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationMoveData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.intent = this.newIntent(`move:${data.room.id}`);
    this.form = this.fb.group({ roomId: [null, Validators.required], priceMode: [RESERVATION_PRICE_MODE.Keep], reason: ['', [Validators.required, notBlank, Validators.maxLength(RESERVATION_REASON_MAX)]] });   // lỗi dưới ô (FORM-REQ); notBlank: chỉ khoảng trắng = trống (cùng luật máy chủ)
  }

  /** Lượt nạp đầu của hộp — hộp đơn gọi TRƯỚC khi mở (`openWhenReady`: API về nhanh ⇒ hộp mở ra đã đủ nội dung, không khung xương / đổi chiều cao); hộp tự gọi khi Thử lại / Làm mới. */
  static source(service: ReservationService, data: ReservationMoveData) {
    return service.moveRooms(data.room.id);
  }

  /** Khởi tạo: nhãn ô rồi nạp danh sách phòng đổi được. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of ['roomId', 'priceMode', 'reason']) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `reservation.move.form.${name}`;
    }

    this.priceModes[0].name = this.translate.instant('reservation.sensitive.keepPrice');
    this.priceModes[1].name = this.translate.instant('reservation.sensitive.recalcPrice');
    this.buildBand();
    this.loadRooms();
  }

  /** Dựng dải ngữ cảnh từ phòng-đơn hộp đơn đã truyền: Phòng đang ở (mã đơn) · Lưu trú · Khách đại diện (chỉ khi có). */
  private buildBand(): void {
    const t = (key: string, params?: Record<string, unknown>) => this.translate.instant(key, params);
    const guest = this.data.room.representativeGuestName;
    this.band = [
      roomBandCell(this.data.room, [this.data.bookingReference], t, 1.1),
      stayBandCell(this.data.room, BAND_FORMAT, t, 1.25),
      ...(guest ? [bandCell(t('reservation.dlg.fact.guest'), guest)] : []),
    ];
  }

  /** Tiêu đề kèm mã phòng hiện tại. */
  get titleText(): string { return this.translate.instant('reservation.move.title', { room: this.data.room.roomCode ?? '' }); }

  /** Chữ badge «Ngày HT» của đầu hộp. */
  get systemDay(): string | null { return systemDayText(this.data.systemDate, (i) => this.translate.instant(`reservation.grid.dow.${i}`)); }

  /** Nhóm Giá chỉ khi phòng-đơn thuê ngày (thuê giờ ẩn — F-06-06 M2). */
  get dayRental(): boolean { return this.data.room.rentalType === 0; }

  /** Ô «Cách tính giá» hiện khi thuê ngày VÀ phòng mới khác loại phòng hiện tại (F-06-06 M2 — A3-1); ẩn ⇒ gửi «Giữ giá đã bán». */
  get priceApplies(): boolean { return movePriceApplies(this.dayRental, this.data.room.roomTypeId, this.selected); }

  /** Chú thích ô Cách tính giá (labelTooltip — Y1). */
  get priceTip(): string { return this.translate.instant('reservation.move.priceTip', { type: this.selected?.roomTypeName ?? '' }); }

  /** Nút chính khoá chỉ khi vướng KHÔNG thuộc ô (đang nạp, phòng-đơn chưa có phòng); lỗi ô ⇒ bấm để báo đỏ trên ô (C4). */
  get locked(): boolean { return this.blockKey !== null; }

  /** «Đổi sang phòng ‹mã›» / «Đổi phòng» (C4). */
  get confirmText(): string {
    const target = this.selected;
    return target ? this.translate.instant('reservation.move.okRoom', { room: target.code }) : this.translate.instant('reservation.move.ok');
  }

  /** Phòng mới đang chọn. */
  get selected(): ReservationEmptyRoomDTO | null {
    const id = intOrNull(this.form.get('roomId')?.value);
    return this.rooms.find((r) => r.roomId === id) ?? null;
  }

  /** Cảnh báo «phòng chưa sạch» ngay khi chọn (không chặn — UI-06-06-6). */
  get notClean(): boolean { return !!this.selected && !CLEAN_STATES.includes(this.selected.housekeepingStatus); }

  /** Nhãn buồng phòng đã dịch. */
  housekeepingText(status: number): string { return this.translate.instant(`reservation.housekeeping.${status}`); }

  /** Nạp lại phòng đổi được (phòng trống đổi liên tục — nút Làm mới). */
  loadRooms(): void {
    if (this.hotelChanged) return;   // chốt 1 A-146: khách sạn đã đổi sau khi mở hộp ⇒ không nạp dữ liệu khách sạn mới vào hộp cũ
    this.loading = true;
    this.failed = false;
    const turn = this.roleContext.currentDepartment;
    takeReady(this.data, () => ReservationMoveFormComponent.source(this.service, this.data)).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<ReservationEmptyRoomsDTO>(res) : null;
        this.rooms = dto?.rooms ?? [];
        this.currentRoomId = dto?.currentRoomId ?? null;
        // đổi phòng có thể sang loại khác ⇒ lựa chọn kèm tên loại ở cuối (mã vẫn đứng đầu để gõ tìm)
        this.options = this.rooms.map((r) => ({ id: r.roomId, name: [roomOptionName(r, (s) => this.housekeepingText(s), ''), r.roomTypeName].filter((x) => !!x).join(' · ') }));
        if (dto && this.selected === null) this.form.patchValue({ roomId: null }, { emitEvent: false });   // chỉ bỏ chọn khi ĐỌC ĐƯỢC và phòng đã chọn không còn; đọc hỏng không đè ô đã chọn
        this.emptyMessage = dto ? (dto.message ?? null) : (outcome.message ?? null);
        this.loading = false;
        this.cdr.markForCheck();
      },
      error: () => { this.loading = false; this.failed = true; this.cdr.markForCheck(); },
    });
  }

  /** Vướng nghiệp vụ KHÔNG thuộc ô (khoá nút chính) hoặc null — đang nạp / lượt đọc gần nhất hỏng, phòng-đơn chưa có phòng. Lỗi ô (phòng mới, lý do) = validator của ô (UL31). */
  get blockKey(): 'loading' | 'noRoom' | null {
    if (this.loading || this.failed) return 'loading';
    if (!this.currentRoomId) return 'noRoom';
    return null;
  }

  /** M3 xác nhận («Đổi phòng A sang B?») rồi ghi K06; ERR-ROOM ⇒ nạp lại danh sách, giữ lý do. */
  async save(): Promise<void> {
    if (this.locked || this.busy) return;
    if (this.form.invalid) { await this.revealFieldErrors(); return; }   // lỗi đỏ trên ô + nhảy tới ô lỗi đầu (C4, focusFirstInvalid của lõi)
    const target = this.selected;
    if (!target || !this.hasRole(this.data.roleKey.ChangeRoom)) return;
    const recalc = this.priceApplies && this.form.get('priceMode')?.value === RESERVATION_PRICE_MODE.Recalculate;
    const turn = this.turn;
    const ok = await this.askConfirm({
      title: this.translate.instant('reservation.move.confirmTitle', { from: this.data.room.roomCode ?? '', to: target.code }), message: this.translate.instant('reservation.move.confirmMessage') + (recalc ? ' ' + this.translate.instant('reservation.move.confirmRecalc', { type: target.roomTypeName ?? '' }) : ''),
      icon: 'swap_horiz', variant: 'primary', okLabel: this.translate.instant('reservation.move.ok'), cancelLabel: this.translate.instant('reservation.cancel'), focusOk: true,
    });
    if (!ok || this.afterAwaitStopped(turn)) return;   // lessons #25
    const v = this.form.getRawValue();
    const draft = buildChangeRoom({ ...this.data.room, roomId: this.currentRoomId }, target.roomId, this.priceApplies ? v.priceMode : RESERVATION_PRICE_MODE.Keep, v.reason, '');
    const result = await this.write<ReservationRoomSaveResultDTO>(this.intent, draft, (requestId) => this.service.changeRoom({ ...draft, requestId }),
      (saved) => saved?.reservationRoomId === this.data.room.id && saved?.roomId === target.roomId, 'reservation.move.failed');
    if (result.kind === 'room') this.loadRooms();
    if (!result.done) return;
    this.notifyDone('reservation.move.done', result.saved?.warnings, { room: target.code });
    this.data.onChanged?.();
    this.close(true);
  }
}
