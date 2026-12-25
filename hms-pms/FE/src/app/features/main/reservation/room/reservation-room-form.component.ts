// room/reservation-room-form.component.ts — F-06-04 M1 «Thêm phòng vào đơn» (K03, mode `add`) và M2 «Sửa phòng-đơn» (mode `edit`; dialog-lg). Dev chốt 2026-12-03 (nhóm B, ui-review-ve-tinh-B.md mục 2; decisions #93):
// dải ngữ cảnh P1; thời gian TRƯỚC loại phòng (D2) — cặp [Ngày][Giờ] «n đêm →» [Ngày][Giờ] `.g-pair` như Tạo đơn, bám NGÀY HỆ THỐNG (minDate, đẩy ngày trả — R2); thêm phòng có dòng Giá + «✎ Nhập giá tay»
// (hộp giá tay của Tạo đơn — Q5 / Q7) và tồn `.g-progress-block`; sửa phòng-đơn có khối «Thay đổi khi lưu» P3 (đêm thêm / bỏ, giá ước tính, đêm đã ghi tiền phòng — R1); rút ngày trả: không quyền ⇒ ô
// chặn ngay (minDate — UI-06-04-5), có quyền ⇒ lý do nhập trong MỘT popup lúc Lưu (Q4 — R3). Lỗi đỏ dưới đúng ô, nút không khoá vì lỗi (P5); MỘT nút chính tô đặc ở cuối (P6).
// Nạp MỚI đơn / phòng-đơn + ngữ cảnh (ngày hệ thống làm ExpectedDate) TRƯỚC (lessons #27). Gửi ĐỦ trường (lessons #13); RequestId theo ý định (lessons #22); Tồn / giá chỉ tham khảo — máy chủ tính lại dưới khoá.
// ĐỢT 3 UI (decisions #124 — bản mẫu dev chốt 2026-12-09, ui-design «v3-Đ3»; thay `.g-pair` và dải chữ ở trên): dải ô đầu hộp + badge «Ngày HT»; các nhóm thành thẻ; «n đêm» là huy hiệu ở đầu thẻ lưu trú;
// popup rút ngày trả dùng cùng kiểu dải.
// NẠP MƯỢT #125 (dev 2026-12-09 «sửa luôn hai hộp đó»; khuôn Sửa đơn): nạp LẠI («Lưu và thêm mới» / Xếp phòng đóng / «Tải lại») GIỮ thân + ô đang sống (khung xương chỉ ở lượt đầu; mờ nhẹ theo `reloadView`;
// nút ghi khoá bằng `reloading`); mỗi lượt xoá dải báo cũ; nạp lại lỗi không xoá thân; Tồn không đổi ⇒ giữ mảng nguồn cũ (`keepList`).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { Observable, Subject, catchError, debounceTime, forkJoin, map, of, switchMap } from 'rxjs';
import { formatMoneyVi } from '@core/utils/money.util';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { RESERVATION_STATUS, ReservationDetailDTO, ReservationRoomDTO, ReservationRoomSaveResultDTO } from '../reservation.model';
import { ReservationAvailabilityDTO, ReservationFormContextDTO, ReservationPriceQuoteDTO } from '../reservation.command.model';
import { ReservationPriceGridDTO } from '../reservation.detail.model';
import { RESERVATION_ROOM_NOTE_MAX } from '../reservation.edit.model';
import { buildAddRoom, buildEditRoom, dayOf, guestCountIssue, isShortening, mergeReloaded } from '../reservation.edit.util';
import { defaultStay } from '../reservation.util';
import { stampToDate, toStamp } from '../reservation.form.util';
import {
  ManualPriceResult, RENTAL, addDays, applyManualResult, availablePercent, availableTone, beforeSystemDate, checkOutNotAfter, composeStay, dateKey, defaultStayParts, pushCheckOut, timeKey, validHours,
  roomServerField, editDayTime, standardTimes, stayTimeLocks,
} from '../reservation.create.util';
import {
  bookedCheckInPast, checkinCheckOutTooEarly, overRoomCapacity, postedRemoved, shortDays, shortenFloor, stayNightDiff, stayNights,
} from '../reservation.satellite.util';
import { ReservationService } from '../reservation.service';
import { ReservationWriteBase, ReservationWriteData } from '../reservation.write-base';
import { ReservationAssignFormComponent } from '../assign/reservation-assign-form.component';
import { ReservationManualPriceData, ReservationManualPriceDialogComponent } from '../create/reservation-manual-price-dialog.component';
import { BAND_FORMAT, ReservationContextBandComponent } from '../context-band/reservation-context-band.component';
import { type BandCell, bandCell, roomBandCell } from '../reservation.band.util';
import { systemDayText } from '../reservation.detail.util';
import { ReservationShortenData, ReservationShortenDialogComponent } from './reservation-shorten-dialog.component';
import { RoomNightPrice, RoomStayEstimate, missingPriceControl, roomStayEstimate } from './reservation-room-price.util';
import { ReservationUnsubscribe, ReloadView, keepList, reloadView, watchControls, withDisabled } from '../reservation.ui.util';
import { formatDateTime } from '@core/utils/date.util';
import { LoadGate, takeReady } from '../../../shared/stable-load.util';

/** Tồn nạp CÙNG lượt đầu (thêm phòng): khung ngày mặc định đã dùng + phản hồi (null = lỗi ⇒ hộp tự nạp lại theo ô). */
interface RoomFormStock { from: string; to: string; res: unknown }

export type ReservationRoomMode = 'add' | 'edit';

export interface ReservationRoomData extends ReservationWriteData {
  mode: ReservationRoomMode;
  reservationId: number;
  room?: ReservationRoomDTO;
}

/** Một dòng của khối «Thay đổi khi lưu» (P3): icon theo nghĩa, tông theo mức, chữ đã dịch. */
export interface RoomImpactLine { icon: string; tone: 'info' | 'warn' | 'error'; text: string }

/** Các ô — thứ tự = thứ tự Tab (D2: thời gian trước Loại phòng). */
const ROOM_FIELDS = ['stayFrom', 'timeIn', 'stayTo', 'timeOut', 'stayHours', 'roomTypeId', 'adults', 'childrens', 'babies', 'isBreakfast', 'note'] as const;

@Component({
  selector: 'app-reservation-room-form',
  templateUrl: './reservation-room-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ReservationContextBandComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationRoomFormComponent extends ReservationWriteBase implements OnInit, OnDestroy {
  readonly RENTAL = RENTAL;
  /** Trạng thái nạp. Gán 'loading' ⇒ bật `loadGate` (khung xương có trễ — chống nháy, features/shared/stable-load.util.ts), gán khác ⇒ tắt. */
  get loadState(): 'loading' | 'ready' | 'failed' { return this.loadStateValue; }
  /** Đặt trạng thái nạp: đi qua LoadGate (stable-load.util) — khung xương chỉ hiện khi chờ quá ~250 ms, tránh chớp khi mở hộp. Tham số: trạng thái mới. Trả về: không. */
  set loadState(value: 'loading' | 'ready' | 'failed') { this.loadStateValue = value; this.loadGate.set(value === 'loading'); }
  private loadStateValue: 'loading' | 'ready' | 'failed' = 'loading';
  /** Đang NẠP LẠI (đã có bản đọc — «Lưu và thêm mới» / Xếp phòng đóng / «Tải lại»): thân + ô đang sống đứng yên, nút ghi khoá (Nạp mượt #110; khuôn Sửa đơn). Lượt nạp ĐẦU dùng `loadState`. */
  reloading = false;
  /** Cổng chống nháy RIÊNG của lượt nạp lại — không đụng `loadGate` của lượt đầu nên khung xương không quay lại. */
  readonly reloadGate = new LoadGate(() => this.cdr.markForCheck());
  reservation: ReservationDetailDTO | null = null;
  room: ReservationRoomDTO | null = null;
  context: ReservationFormContextDTO | null = null;
  stocks: ReservationAvailabilityDTO[] = [];
  /** Lần lưu gần nhất bị ERR-ROOM (phòng đang xếp trùng lịch với khoảng ngày mới) ⇒ hiện lối ra (Q1: đổi phòng đi qua Xếp phòng / Đổi phòng). */
  roomConflict = false;
  typeOptions: { id: number; name: string }[] = [];
  /** Giá tham khảo: thêm phòng ⇒ cả khung; sửa phòng-đơn ⇒ chỉ các đêm THÊM (giá bảng giá). null = chưa có / không đọc được (bỏ dòng giá — [AI-PROPOSED]). */
  quote: ReservationPriceQuoteDTO | null = null;
  /** #110 B3 / B5: báo giá đang tính lại (LoadGate) — khối «Thay đổi khi lưu» GIỮ dòng cũ (mờ) + dấu chờ nhỏ khi > 250 ms; nút ghi khoá (giữ chữ / độ rộng) tới khi có giá mới. */
  readonly quoteGate = new LoadGate(() => this.cdr.markForCheck());
  /** #110 B3: khối Thay đổi khi lưu luôn có câu (trung tính khi chưa đổi) ⇒ không khung xương, chỉ mờ + dấu chờ khi tính lại. */
  get impactView(): ReloadView { return reloadView(this.quoteGate.pending, this.quoteGate.shown, true); }
  /** Dải ngữ cảnh ở đầu hộp: đứng sẵn từ lúc mở (chưa có bản đọc ⇒ «—», sửa phòng lấy tạm dòng phòng hộp đơn đưa xuống). */
  band: BandCell[] = [];
  /** Giá tay khi thêm phòng (hộp giá tay của Tạo đơn — Q5 / Q7). */
  manual: { open: boolean; price: unknown; reason: unknown } = { open: false, price: null, reason: '' };
  /** Đêm đã có giao dịch tiền phòng của phòng-đơn (lưới giá — `isPosted`); null = không đọc được. */
  postedNights: string[] | null = null;
  /** Giá ĐANG LƯU theo đêm của phòng-đơn (lưới giá — cùng lượt đọc với `postedNights`) — đêm CŨ giữ giá này khi đổi ngày (decisions #97); null = không đọc được. */
  nightPrices: RoomNightPrice[] | null = null;
  /** minDate của ô Ngày nhận / Ngày trả (ngày hệ thống — R2). */
  minCheckIn: Date | null = null;
  minCheckOut: Date | null = null;
  private stockSeq = 0;
  /** Đã đổ form từ bản đọc lần đầu (lần sau — Tải lại — chỉ đè ô CHƯA sửa: mergeReloaded, lessons #20). */
  private filled = false;
  private readonly intent: RequestIntent;
  private readonly quote$ = new Subject<void>();
  private readonly subscriptions: ReservationUnsubscribe[] = [];

  /** Dựng form + validator mang câu (lỗi dưới đúng ô) + bộ giữ mã (thêm phòng theo đơn / sửa theo phòng-đơn). */
  constructor(
    dialogRef: MatDialogRef<ReservationRoomFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationRoomData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.intent = this.newIntent(data.mode === 'add' ? `add-room:${data.reservationId}` : `edit-room:${data.room?.id}`);
    this.form = this.fb.group(Object.fromEntries(ROOM_FIELDS.map((name) => [name, [name === 'isBreakfast' ? false : null]])));
    // FORM-REQ-DYN: đặt trong constructor TRƯỚC initFormWithDto() ở ngOnInit — controlOptions dựng sau nên dấu * đúng
    for (const name of ['stayFrom', 'timeIn', ...(data.mode === 'add' ? ['roomTypeId', 'adults'] : [])]) this.form.get(name)!.setValidators(Validators.required);
    for (const name of ['stayTo', 'timeOut', 'stayHours']) this.form.get(name)!.setValidators((c) => this.stayIssue(name, c));
    this.form.get('stayFrom')!.addValidators((c) => this.checkInIssue(c));
    for (const name of ['adults', 'childrens', 'babies']) this.form.get(name)!.addValidators((c) => (guestCountIssue(c.value, name === 'adults' && data.mode === 'add') ? { guests: { messageKey: 'reservation.roomForm.err.guests' } } : null));
    this.form.get('note')!.setValidators(Validators.maxLength(RESERVATION_ROOM_NOTE_MAX));
  }

  /** Vòng 10 (decisions #95): HET_PHONG của AddRoom (RoomTypeId) / EditRoom gia hạn · đổi ngày (CheckInTime / CheckOutTime) ⇒ lỗi máy chủ trên ĐÚNG ô của hộp (roomServerField). */
  protected override serverFieldName(field: string): string { return roomServerField(field, this.mode === 'add' && this.rentalType === RENTAL.Hour); }

  /** Khởi tạo: nhãn ô; đổi ngày ⇒ đẩy ngày trả + kiểm lại + nạp lại tồn / giá; rồi nạp dữ liệu mới. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of ROOM_FIELDS) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `reservation.roomForm.form.${name}`;
    }
    this.band = this.buildBand();

    const changed = (): void => { this.revalidateStay(); this.refreshStock(); this.quote$.next(); };
    this.subscriptions.push(watchControls(this.form, {
      stayFrom: () => { this.onStayFromChanged(); changed(); }, timeIn: changed, stayTo: () => { this.syncEditTimes(); changed(); }, timeOut: changed, stayHours: changed,
      roomTypeId: () => { this.manual = { open: false, price: null, reason: '' }; this.quote$.next(); },
    }));
    this.subscriptions.push(this.quote$.pipe(debounceTime(350), switchMap(() => this.fetchQuote())).subscribe((quote) => {
      if (this.destroyed) return;
      this.quoteGate.stop();
      this.quote = quote;
      if (this.mode === 'edit') this.revalidateStay();   // báo giá mới ⇒ kiểm lại lỗi «Chưa có giá …» trên ô ngày (decisions #97)
      this.cdr.markForCheck();
    }));
    this.load();
  }

  /** Huỷ theo dõi ô / lượt tra giá / cổng nạp lại. */
  ngOnDestroy(): void {
    for (const s of this.subscriptions) s.unsubscribe();
    this.reloadGate.dispose();
  }

  /** Cách vẽ thân khi nạp lại: giữ nội dung cũ, quá 250 ms mới mờ nhẹ (`is-loading` của lõi) — hàm chung `reloadView` của #110 B3 / B4. */
  get bodyView(): ReloadView { return reloadView(this.reloadGate.pending, this.reloadGate.shown, true); }

  /** Chế độ hộp: thêm phòng-đơn (K03) hoặc sửa phòng-đơn có sẵn. */
  get mode(): ReservationRoomMode { return this.data.mode; }

  /** Hình thức thuê áp cho hộp: phòng-đơn (sửa) hoặc đơn (thêm — R-06-04-15). */
  get rentalType(): number { return this.room?.rentalType ?? this.reservation?.rentalType ?? RENTAL.Day; }

  /** Nhãn phòng của phòng-đơn: mã phòng, hoặc «chưa xếp (‹loại›)». */
  get roomLabel(): string {
    const r = this.room ?? this.data.room;
    return r?.roomCode ? r.roomCode : this.translate.instant('reservation.ctx.unassignedType', { type: r?.roomTypeName ?? '' });
  }

  /** Tiêu đề theo chế độ — không dùng `#Id` (R7): «Thêm phòng vào đơn ‹BK›» / «Sửa phòng ‹mã› — đơn ‹BK›». */
  get titleText(): string {
    return this.translate.instant(`reservation.roomForm.title.${this.mode}`, { room: this.roomLabel, ref: this.reservation?.bookingReference ?? '' });
  }

  /** Chữ badge «Ngày HT» của đầu hộp (ngày hệ thống của ngữ cảnh form — cùng ngày làm ExpectedDate). */
  get systemDay(): string | null {
    return systemDayText(this.context?.systemDate ? String(this.context.systemDate) : null, (i) => this.translate.instant(`reservation.grid.dow.${i}`));
  }

  /**
   * Ô của dải đầu hộp: thêm ⇒ Hình thức thuê · Nhóm đối tác (bảng giá) · Bữa sáng của đơn; sửa ⇒ Phòng (trạng thái) · Hình thức thuê · Vào thực (chỉ khi đã nhận phòng) · Nhóm đối tác.
   * Chưa có bản đọc ⇒ «—», không đoán hình thức thuê.
   */
  private buildBand(): BandCell[] {
    const t = (key: string, p?: Record<string, unknown>): string => this.translate.instant(key, p);
    const reservation = this.reservation;
    const r = this.room ?? this.data.room;
    const known = r?.rentalType ?? reservation?.rentalType;
    const rental = bandCell(t('reservation.rentalType'), known === undefined ? null : t(known === RENTAL.Hour ? 'reservation.rental.hour' : 'reservation.rental.day'));
    const group = bandCell(t('reservation.sensitive.groupFilter'), reservation?.partnerGroupName, { flex: 1.4 });
    if (this.mode === 'add') return [rental, group, bandCell(t('reservation.ctx.breakfastLabel'), reservation ? t(reservation.isBreakfast ? 'reservation.ctx.yes' : 'reservation.ctx.no') : null)];
    if (!r) return [rental, group];
    const cells = [roomBandCell(r, [t(`reservation.statusName.${['noShow', 'booked', 'cancel', 'checkin', 'checkout'][r.status] ?? 'unknown'}`)], t, 1.2), rental];
    if (r.actualCheckInTime) cells.push(bandCell(t('reservation.ctx.actualIn'), BAND_FORMAT.stamp(r.actualCheckInTime), { flex: 1.2 }));
    return [...cells, group];
  }

  /** Phòng-đơn Checkin ⇒ ngày nhận khoá (R-06-04-3). */
  get checkedIn(): boolean { return this.room?.status === RESERVATION_STATUS.Checkin; }

  /** Quyền rút ngày trả (mã gắn tham số, máy chủ kiểm lại bằng PermissionFilter.Holds). */
  get canShorten(): boolean { return this.hasRole(this.data.roleKey.ShortenStay); }

  /** Người dùng giữ quyền nhập giá tay `Reservation/SetManualPrice` (dev chốt 2026-12-04, sso-122): không ⇒ ẨN nút ✎ giá tay (máy chủ cũng chặn AddRoom có giá tay — MANUAL_PRICE_FORBIDDEN). */
  get canManualPrice(): boolean { return this.hasRole(this.data.roleKey?.SetManualPrice); }

  /** Chữ tiền nguyên đồng theo bộ định dạng tiền của LÕI (formatMoneyVi «1.000.000» — cùng cách hiện hộp Tạo đơn / chi tiết đơn; hết «1,000,000» theo LOCALE_ID). */
  money(value: number | null | undefined): string { return value === null || value === undefined ? '—' : formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Mốc gửi lệnh ghép từ cặp ngày + giờ (Theo giờ khi thêm: + số giờ). */
  get stay(): { checkIn: string | null; checkOut: string | null } {
    const v = this.form.getRawValue();
    const hourAdd = this.mode === 'add' && this.rentalType === RENTAL.Hour;
    return composeStay(hourAdd ? RENTAL.Hour : RENTAL.Day, { from: v.stayFrom, to: v.stayTo, timeIn: v.timeIn, timeOut: v.timeOut, hours: v.stayHours });
  }

  /** Đang rút ngày trả của phòng-đơn Checkin (cần ShortenStay + lý do). */
  get shortening(): boolean { return !!this.room && isShortening(this.room, this.stay.checkOut); }

  /** Huy hiệu ở đầu thẻ lưu trú: «n đêm» (thuê ngày) / «Trả lúc HH:mm dd/MM» (thuê giờ khi thêm). */
  get lengthText(): string {
    const s = this.stay;
    if (this.mode === 'add' && this.rentalType === RENTAL.Hour) return s.checkOut ? this.translate.instant('reservation.create.checkOutAt', { t: formatDateTime(s.checkOut, 'HH:mm dd/MM') }) : '—';
    const n = stayNights(RENTAL.Day, s.checkIn, s.checkOut).length;
    return n > 0 ? this.translate.instant('reservation.band.nights', { n }) : '—';
  }

  /** Tồn của loại phòng đang chọn (thêm phòng — chỉ tham khảo). */
  get stock(): ReservationAvailabilityDTO | null {
    const id = Number(this.form.get('roomTypeId')?.value);
    return this.stocks.find((s) => s.roomTypeId === id) ?? null;
  }

  /** Thanh % còn trống (lõi `.g-progress-block` như Tạo đơn — 9.1 dòng 22). */
  get stockBar(): { percent: number; tone: 'warn' | 'primary' } {
    const s = this.stock;
    const percent = availablePercent(s?.available, s?.totalRooms);
    return { percent, tone: availableTone(percent) };
  }

  /** Người lớn + trẻ em vượt sức chứa của loại (cảnh báo mềm R-06-04-26; thêm phòng — sức chứa lấy từ tồn). */
  get overCapacity(): boolean {
    const v = this.form.getRawValue();
    return this.mode === 'add' && overRoomCapacity(v.adults, v.childrens, this.stock?.guestNumber);
  }

  /** Dòng Giá của thêm phòng: đủ giá ⇒ tổng; thiếu ⇒ các đêm thiếu + câu máy chủ; giá tay ⇒ giá × đêm. */
  get priceView(): { kind: 'none' | 'ok' | 'missing' | 'manual'; total: number | null; nights: number; missing: string } {
    const q = this.quote;
    const nights = q?.nights?.length ?? 0;
    if (this.manual.open) {
      const p = Number(this.manual.price);
      return { kind: 'manual', total: Number.isFinite(p) ? p * Math.max(nights, 1) : null, nights, missing: '' };
    }
    if (!q) return { kind: 'none', total: null, nights: 0, missing: '' };
    const missing = q.nights.filter((n) => n.price === null || n.price === undefined).map((n) => String(n.date));
    if (missing.length || q.missingMessage) return { kind: 'missing', total: null, nights, missing: shortDays(missing) };
    return { kind: 'ok', total: q.nights.reduce((s, n) => s + (n.price ?? 0), 0), nights, missing: '' };
  }

  /** Giá tay đang áp (số) cho dòng Giá; chưa có / sai ⇒ null. */
  get manualPrice(): number | null { const n = Number(this.manual.price); return this.manual.open && Number.isFinite(n) ? n : null; }

  /** Khối «Thay đổi khi lưu» P3 của sửa phòng-đơn (R1 — R-06-04-13 / -14): LUÔN có (câu trung tính khi chưa đổi) để không nhảy bố cục. */
  get impact(): RoomImpactLine[] {
    const r = this.room;
    if (!r) return [];
    const s = this.stay;
    const t = (key: string, p?: object) => this.translate.instant(key, p);
    const lines: RoomImpactLine[] = [];
    const sameRange = (s.checkIn ?? '').slice(0, 16) === String(r.checkInTime).slice(0, 16) && (s.checkOut ?? '').slice(0, 16) === String(r.checkOutTime).slice(0, 16);
    if (sameRange) return [{ icon: 'event', tone: 'info', text: t('reservation.roomForm.impact.none') }];
    const diff = stayNightDiff(r.rentalType, String(r.checkInTime), String(r.checkOutTime), s.checkIn, s.checkOut);
    const fmt = (n: number) => this.money(n);
    const est = this.estimate;
    if (diff.added.length) {
      // decisions #97 (dev chốt 2026-12-04): đêm THÊM LUÔN theo bảng giá cho MỌI phòng-đơn (kể cả phòng-đơn giá tay) — KHÔNG hiện room.price
      const price = est.missing.length ? t('reservation.roomForm.impact.tablePriceMissing', { days: shortDays(est.missing) })
        : est.addedTotal !== null ? t('reservation.roomForm.impact.tablePrice', { group: this.reservation?.partnerGroupName ?? '', total: fmt(est.addedTotal) }) : t('reservation.roomForm.impact.tablePriceUnknown');
      lines.push({ icon: 'add_circle', tone: est.missing.length ? 'error' : 'info', text: t('reservation.roomForm.impact.added', { n: diff.added.length, days: shortDays(diff.added), price }) });
    }
    if (diff.removed.length) lines.push({ icon: 'remove_circle', tone: 'warn', text: t('reservation.roomForm.impact.removed', { n: diff.removed.length, days: shortDays(diff.removed) }) });
    if ((diff.added.length || diff.removed.length) && est.total !== null) lines.push({ icon: 'payments', tone: 'info', text: t('reservation.roomForm.impact.total', { total: fmt(est.total) }) });
    const posted = postedRemoved(diff.removed, this.postedNights ?? []);
    if (posted.length) lines.push({ icon: 'lock', tone: 'error', text: t('reservation.roomForm.impact.posted', { days: shortDays(posted) }) });
    if (!diff.added.length && !diff.removed.length) lines.push({ icon: 'schedule', tone: 'info', text: t('reservation.roomForm.impact.timeOnly') });
    if (r.status === RESERVATION_STATUS.Booked && r.roomCode) lines.push({ icon: 'meeting_room', tone: 'info', text: t('reservation.roomForm.impact.conflictCheck', { room: r.roomCode }) });
    return lines;
  }

  /**
   * Giá ước tính của khoảng ngày đang nhập (sửa phòng-đơn thuê ngày — decisions #97): đêm CŨ giữ giá đang lưu (`nightPrices`), đêm THÊM theo báo giá bảng giá (`quote`);
   * thêm phòng / thuê giờ / chưa có phòng-đơn ⇒ rỗng. Thuần trên trạng thái hộp — không gọi API.
   */
  get estimate(): RoomStayEstimate {
    const r = this.room;
    if (this.mode !== 'edit' || !r || r.rentalType !== RENTAL.Day) return { keptTotal: null, addedTotal: null, total: null, missing: [] };
    const s = this.stay;
    const added = stayNightDiff(r.rentalType, String(r.checkInTime), String(r.checkOutTime), s.checkIn, s.checkOut).added;
    return roomStayEstimate(stayNights(r.rentalType, s.checkIn, s.checkOut), added, this.nightPrices, this.quote?.nights ?? null);
  }

  /** Lỗi «Chưa có giá …» cho ô `control` (stayFrom / stayTo) khi báo giá trả rõ đêm thêm thiếu giá — CÙNG ô máy chủ gắn (missingPriceControl). */
  private missingPriceIssue(control: 'stayFrom' | 'stayTo'): ValidationErrors | null {
    const missing = this.estimate.missing;
    if (missingPriceControl(missing, this.room ? String(this.room.checkInTime) : null) !== control) return null;
    return { tablePriceMissing: { messageKey: 'reservation.roomForm.err.tablePriceMissing', params: { days: shortDays(missing) } } };
  }

  /**
   * Lượt nạp đầu: đơn + ngữ cảnh + (sửa) phòng-đơn SONG SONG; thêm phòng ⇒ nối luôn Tồn của khung ngày MẶC ĐỊNH (cần ngày hệ thống của ngữ cảnh) vào CÙNG lượt
   * ⇒ hộp vẽ một lần. `readContext` vắng (Tải lại khi đã có ngày trên form) ⇒ không nối Tồn.
   */
  static source(service: ReservationService, data: ReservationRoomData, readContext?: (res: unknown) => ReservationFormContextDTO | null): Observable<[unknown, unknown, unknown, RoomFormStock | null]> {
    const room$: Observable<unknown> = data.mode === 'edit' && data.room ? service.room(data.room.id) : of(null);
    return forkJoin([service.detail(data.reservationId), service.formContext(), room$]).pipe(switchMap(([detailRes, contextRes, roomRes]) => {
      const context = data.mode === 'add' && readContext ? readContext(contextRes) : null;
      if (!context?.systemDate) return of<[unknown, unknown, unknown, RoomFormStock | null]>([detailRes, contextRes, roomRes, null]);
      const stay = defaultStay(context.systemDate, context.checkInTimeStandard, context.checkOutTimeStandard);
      const range = { from: stay.checkIn.slice(0, 10), to: stay.checkOut.slice(0, 10) };
      return service.availability(range).pipe(
        catchError(() => of(null)),
        map((res): [unknown, unknown, unknown, RoomFormStock | null] => [detailRes, contextRes, roomRes, res === null ? null : { ...range, res }]),
      );
    }));
  }

  /**
   * Nạp đơn MỚI (dấu UpdatedDate cho lệnh thêm phòng) + ngữ cảnh + (sửa) phòng-đơn mới nhất theo Id. Lần đầu dùng kết quả nạp trước.
   * Lần ĐẦU (chưa có bản đọc): khung xương thay thân. Lần SAU («Lưu và thêm mới» / Xếp phòng đóng / «Tải lại»): GIỮ thân + ô đang sống, mờ nhẹ khi chờ lâu, khoá nút ghi bằng `reloading` (Nạp mượt #110).
   * Mỗi lượt xoá dải báo cũ; bản đọc chỉ được gán khi cả lượt hợp lệ (lượt lỗi không để lại bản đọc nửa vời làm lượt sau tưởng là «nạp lại»).
   */
  load(): void {
    if (this.hotelChanged) return;   // chốt 1 A-146: khách sạn đã đổi sau khi mở hộp ⇒ không nạp dữ liệu khách sạn mới vào hộp cũ
    this.topNote = null;             // dải của lần Lưu / nạp trước hết hiệu lực khi nạp lại; lượt này lỗi thì đặt lại
    this.reloadable = false;
    if (this.reservation === null) {
      this.loadState = 'loading';
    } else {
      this.reloading = true;
      this.reloadGate.start();
    }
    const turn = this.roleContext.currentDepartment;
    const read = (res: unknown): ReservationFormContextDTO | null => this.responseAdapter.payload<ReservationFormContextDTO>(res as never);
    takeReady(this.data, () => ReservationRoomFormComponent.source(this.service, this.data, this.form.get('stayFrom')!.value === null ? read : undefined)).subscribe({
      next: ([detailRes, contextRes, roomRes, stock]) => {
        if (this.settle(turn)) return;
        const reservation = this.responseAdapter.payload<ReservationDetailDTO>(detailRes);
        const context = this.responseAdapter.payload<ReservationFormContextDTO>(contextRes);
        const room = this.mode === 'edit' ? this.responseAdapter.payload<ReservationRoomDTO>(roomRes) : null;
        const matched = room && room.id === this.data.room?.id ? room : null;
        if (!reservation || !context || (this.mode === 'edit' && !matched)) {
          this.failLoad(this.responseAdapter.mutation(detailRes).message || this.translate.instant('reservation.roomForm.loadError'));
        } else {
          this.reservation = reservation;
          this.context = context;
          this.room = matched;
          this.band = this.buildBand();
          this.fill(stock ?? null);
          this.loadState = 'ready';
          if (this.mode === 'edit') this.loadPosted();
          this.quote$.next();
        }

        this.cdr.markForCheck();
      },
      error: () => {
        if (this.settle(turn)) return;
        this.failLoad(this.translate.instant('reservation.roomForm.loadError'), true);
        this.cdr.markForCheck();
      },
    });
  }

  /** Hết một lượt nạp: tắt cờ nạp lại + cổng chống nháy (hộp đã đóng thì không chạm cổng). Trả về true khi kết quả phải BỎ (hộp đóng / khách sạn đổi — `readStopped`). */
  private settle(turn: unknown): boolean {
    this.reloading = false;
    if (!this.destroyed) this.reloadGate.stop();
    return this.readStopped(turn);
  }

  /**
   * Nạp lỗi. Chưa có bản đọc ⇒ khối lỗi «Thử lại» thay thân (kèm dải báo với câu máy chủ, trừ lỗi mạng `bare`). Đã có bản đọc (nạp lại) ⇒ GIỮ thân + ô đã nhập, chỉ hiện dải báo kèm «Tải lại»
   * — không xoá thân vì một lần nạp lại lỗi.
   */
  private failLoad(text: string, bare = false): void {
    if (this.reservation === null) {
      this.loadState = 'failed';
      if (!bare) this.topNote = { tone: 'error', text };
      return;
    }
    this.topNote = { tone: 'error', text };
    this.reloadable = true;
  }

  /** Điền form: thêm ⇒ khung ngày mặc định của ngày hệ thống + bữa sáng theo đơn; sửa ⇒ giá trị phòng-đơn vừa đọc — lần đầu đổ hết, Tải lại chỉ đè ô CHƯA sửa. */
  private fill(stock: RoomFormStock | null): void {
    const systemDay = dayOf(this.context?.systemDate);
    if (this.mode === 'add') {
      if (this.form.get('stayFrom')!.value === null && this.context?.systemDate) {
        const parts = defaultStayParts(this.context.systemDate, this.context.checkInTimeStandard, this.context.checkOutTimeStandard);
        this.form.patchValue({
          stayFrom: stampToDate(parts.from + 'T00:00'), timeIn: parts.timeIn, stayTo: stampToDate(parts.to + 'T00:00'), timeOut: parts.timeOut, stayHours: 1,
          adults: 1, childrens: 0, babies: 0, isBreakfast: this.reservation!.isBreakfast,
        }, { emitEvent: false });
      }
      this.minCheckIn = systemDay ? stampToDate(systemDay + 'T00:00') : null;
      // Tồn đã về CÙNG lượt cho đúng khung đang hiện ⇒ đổ luôn (không gọi lại); khác khung / chưa có ⇒ nạp theo ô.
      const s = this.stay;
      if (stock && stock.from === s.checkIn?.slice(0, 10) && stock.to === (s.checkOut ?? s.checkIn)?.slice(0, 10)) { ++this.stockSeq; this.applyStock(stock.res); } else this.refreshStock();
    } else {
      const r = this.room!;
      const inStamp = toStamp(r.checkInTime)!;
      const outStamp = toStamp(r.checkOutTime)!;
      const fresh: Record<string, unknown> = {
        stayFrom: stampToDate(inStamp.slice(0, 10) + 'T00:00'), timeIn: timeKey(inStamp.slice(11)), stayTo: stampToDate(outStamp.slice(0, 10) + 'T00:00'), timeOut: timeKey(outStamp.slice(11)),
        roomTypeId: r.roomTypeId, adults: r.adults, childrens: r.childrens, babies: r.babies, isBreakfast: r.isBreakfast, note: r.note ?? '',
      };
      const dirty = new Set(this.filled ? ROOM_FIELDS.filter((n) => this.form.get(n)!.dirty) : []);
      this.form.patchValue(mergeReloaded(this.form.getRawValue(), fresh, dirty), { emitEvent: false });
      this.filled = true;
      this.minCheckIn = null;   // Booked: ngày nhận ≥ ngày HT CHỈ khi đổi ⇒ validator, không minDate (giá trị cũ không bị tô đỏ — R2)
    }

    this.syncStayLocks();
    this.refreshCheckOutMin();
    this.revalidateStay();   // mở hộp KHÔNG có lỗi đỏ (P5): patchValue không chạm ô — lỗi chỉ hiện ở ô người dùng đã chạm / sau khi bấm Lưu
  }

  /** minDate ô Ngày trả: Ngày nhận + 1; Checkin thuê ngày ⇒ ≥ ngày HT + 1 (R-06-04-11); không quyền rút ⇒ ≥ ngày trả hiện tại (UI-06-04-5). Lấy mốc lớn nhất. */
  private refreshCheckOutMin(): void {
    const from = dateKey(this.form.get('stayFrom')?.value);
    const systemDay = dayOf(this.context?.systemDate);
    const candidates = [addDays(from, 1)];
    if (this.room && this.room.status === RESERVATION_STATUS.Checkin && this.room.rentalType === RENTAL.Day) candidates.push(addDays(systemDay, 1));
    if (this.room) candidates.push(shortenFloor(this.room.status, this.canShorten, String(this.room.checkOutTime)));
    const min = candidates.filter((x): x is string => !!x).sort().pop() ?? null;
    this.minCheckOut = min ? stampToDate(min + 'T00:00') : null;
  }

  /** Đổi Ngày nhận (thuê ngày): Ngày trả trống / ≤ Ngày nhận ⇒ TỰ đẩy = Ngày nhận + 1, giữ Giờ trả (9.1 dòng 26). */
  private onStayFromChanged(): void {
    const v = this.form.getRawValue();
    if (this.rentalType === RENTAL.Day || this.mode === 'edit') {
      const next = pushCheckOut(v.stayFrom, v.stayTo);
      if (next) this.form.get('stayTo')!.setValue(stampToDate(next + 'T00:00'), { emitEvent: false });
    }
    this.syncEditTimes();
    this.refreshCheckOutMin();
  }

  /**
   * ĐỔI 2026-12-04 theo dev (decisions #103 — thay #98): thuê NGÀY ⇒ Giờ nhận / Giờ trả NHẬP ĐƯỢC (mặc định giờ chuẩn của khách sạn); khoá qua options.disabled (đối tượng mới — lõi mở lại
   * nếu control.disable()) CHỈ khi phòng-đơn đã Check-in ⇒ Ngày nhận + Giờ nhận khoá (review Tạo đơn #4). Tác dụng phụ: controlOptions.stayFrom / timeIn / timeOut.
   */
  private syncStayLocks(): void {
    if (!this.controlOptions) return;
    const locks = stayTimeLocks(this.mode === 'add' && this.rentalType === RENTAL.Hour ? RENTAL.Hour : this.rentalType, this.mode === 'edit' && this.checkedIn);
    for (const name of ['stayFrom', 'timeIn', 'timeOut'] as const) {
      if (this.controlOptions[name]) this.controlOptions[name] = withDisabled(this.controlOptions[name], locks[name]);
    }
    this.cdr.markForCheck();
  }

  /**
   * Sửa phòng-đơn thuê NGÀY (ĐỔI 2026-12-04 theo dev, decisions #103): đổi ngày KHÔNG ghi đè giờ người dùng đã chọn / giờ đang lưu; ô giờ TRỐNG mới điền (ngày giữ ⇒ giờ đang lưu, đổi ⇒ giờ
   * CHUẨN). Thêm phòng: giờ chuẩn ngay khi điền form.
   */
  private syncEditTimes(): void {
    if (this.mode !== 'edit' || !this.room || this.rentalType !== RENTAL.Day) return;
    const std = standardTimes(this.context?.checkInTimeStandard, this.context?.checkOutTimeStandard);
    const v = this.form.getRawValue();
    const timeIn = editDayTime(RENTAL.Day, v.stayFrom, v.timeIn, toStamp(this.room.checkInTime), std.timeIn);
    const timeOut = editDayTime(RENTAL.Day, v.stayTo, v.timeOut, toStamp(this.room.checkOutTime), std.timeOut);
    this.form.patchValue({ ...(timeIn ? { timeIn } : {}), ...(timeOut ? { timeOut } : {}) }, { emitEvent: false });
  }

  /** Chú thích ô giờ khi thuê ngày (mặc định giờ chuẩn của khách sạn, chỉnh được — decisions #103); thuê giờ ⇒ không chú thích. */
  get stdTimeHint(): string {
    return this.rentalType === RENTAL.Day ? this.translate.instant('reservation.create.hint.stdTime') : '';
  }

  /** Kiểm lại các ô thời gian (lỗi chéo nhận ↔ trả). */
  private revalidateStay(): void {
    for (const name of ['stayFrom', 'timeIn', 'stayTo', 'timeOut', 'stayHours']) this.form.get(name)?.updateValueAndValidity({ emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Lỗi ô Ngày nhận: thêm ⇒ trước ngày hệ thống; sửa Booked ⇒ ĐỔI về trước ngày hệ thống (R-06-04-3 — ngày cũ đã qua mà không đổi thì không báo). */
  private checkInIssue(control: AbstractControl): ValidationErrors | null {
    if (!this.context) return null;
    const systemDay = dayOf(this.context.systemDate);
    if (this.mode === 'add') return beforeSystemDate(control.value, systemDay) ? { checkInPast: { messageKey: 'reservation.roomForm.err.checkInPast' } } : null;
    const r = this.room;
    if (!r) return null;
    const changed = (this.stay.checkIn ?? '').slice(0, 16) !== String(r.checkInTime).slice(0, 16);
    if (bookedCheckInPast(r.status, changed, dateKey(control.value), systemDay)) return { checkInPast: { messageKey: 'reservation.roomForm.err.checkInPast' } };
    return this.missingPriceIssue('stayFrom');   // kéo ngày nhận sớm vào đêm chưa có giá bảng giá (decisions #97)
  }

  /** Lỗi ô Ngày trả / Giờ trả / Số giờ: bắt buộc theo hình thức thuê, trả ≤ nhận, Checkin thuê ngày < ngày HT + 1 (R-06-04-11), rút mà không có quyền (UI-06-04-5). */
  private stayIssue(name: string, control: AbstractControl): ValidationErrors | null {
    if (!this.form) return null;
    const hourAdd = this.mode === 'add' && this.rentalType === RENTAL.Hour;
    if (name === 'stayHours') return hourAdd && !validHours(control.value) ? { hours: { messageKey: 'reservation.roomForm.err.hours' } } : null;
    if (hourAdd) return null;
    if (control.value === null || control.value === undefined || control.value === '') return { required: true };
    if (name === 'timeOut') return null;
    const from = this.form.get('stayFrom')?.value;
    if (checkOutNotAfter(RENTAL.Day, from, control.value)) return { stayOrder: { messageKey: 'reservation.roomForm.err.stayOrder' } };
    const r = this.room;
    if (r && checkinCheckOutTooEarly(r.status, r.rentalType, dateKey(control.value), dayOf(this.context?.systemDate))) return { checkOutMin: { messageKey: 'reservation.roomForm.err.checkOutMin' } };
    if (r && !this.canShorten && isShortening(r, this.stay.checkOut)) return { shortenNotAllowed: { messageKey: 'reservation.roomForm.err.shortenNotAllowed' } };
    return name === 'stayTo' && this.mode === 'edit' ? this.missingPriceIssue('stayTo') : null;   // gia hạn vào đêm chưa có giá bảng giá (decisions #97)
  }

  /** Nạp lại Tồn mọi loại phòng cho khoảng ngày đang nhập (thêm phòng; lượt cũ trả về sau bị bỏ). */
  refreshStock(): void {
    if (this.hotelChanged || this.mode !== 'add') return;   // chốt 1 A-146
    const s = this.stay;
    const from = s.checkIn;
    const to = s.checkOut ?? s.checkIn;
    if (!from || !to) return;
    const turn = this.roleContext.currentDepartment;
    const seq = ++this.stockSeq;
    this.service.availability({ from: from.slice(0, 10), to: to.slice(0, 10) }).subscribe({
      next: (res) => {
        if (this.readStopped(turn) || seq !== this.stockSeq) return;
        this.applyStock(res);
      },
    });
  }

  /** Đổ Tồn vào ô Loại phòng (chưa chọn ⇒ chọn sẵn loại CÒN phòng đầu tiên — đặc tả M1). */
  private applyStock(res: unknown): void {
    // Nạp lại / đổi ngày mà Tồn không đổi ⇒ giữ CHÍNH mảng cũ (ô Loại phòng không nhận nguồn mới ⇒ không chớp — Nạp mượt #110).
    this.stocks = keepList(this.stocks, this.responseAdapter.payload<ReservationAvailabilityDTO[]>(res as never) ?? []);
    this.typeOptions = keepList(this.typeOptions, this.stocks.map((s) => ({ id: s.roomTypeId, name: s.roomTypeName ?? String(s.roomTypeId) })));
    if (this.form.get('roomTypeId')!.value === null && this.stocks.length > 0) {
      const first = this.stocks.find((s) => s.available > 0) ?? this.stocks[0];
      this.form.patchValue({ roomTypeId: first.roomTypeId }, { emitEvent: false });
      this.quote$.next();
    }
    this.cdr.markForCheck();
  }

  /** Tra giá tham khảo (GetPriceQuote, nhóm đối tác của đơn): thêm ⇒ cả khung; sửa ⇒ chỉ các đêm THÊM, MỌI phòng-đơn thuê ngày kể cả giá tay (decisions #97). Lỗi / không cần ⇒ null. */
  private fetchQuote(): Observable<ReservationPriceQuoteDTO | null> {
    const res = this.reservation;
    if (!res || this.loadState !== 'ready' || this.hotelChanged) return of(null);
    const s = this.stay;
    let query: Record<string, unknown> | null = null;
    if (this.mode === 'add') {
      const type = Number(this.form.get('roomTypeId')?.value);
      if (type > 0 && s.checkIn && s.checkOut) query = { roomTypeId: type, partnerGroupId: res.partnerGroupId, rentalType: this.rentalType, from: s.checkIn, to: s.checkOut };
    } else if (this.room && this.room.rentalType === RENTAL.Day) {
      const added = stayNightDiff(this.room.rentalType, String(this.room.checkInTime), String(this.room.checkOutTime), s.checkIn, s.checkOut).added;
      if (added.length) query = { roomTypeId: this.room.roomTypeId, partnerGroupId: res.partnerGroupId, rentalType: RENTAL.Day, from: added[0], to: addDays(added[added.length - 1], 1) };
    }
    if (!query) return of(null);
    this.quoteGate.start();
    return this.service.priceQuote(query).pipe(map((r) => this.responseAdapter.payload<ReservationPriceQuoteDTO>(r) ?? null), catchError(() => of(null)));
  }

  /** Đêm đã ghi tiền phòng (`isPosted`) + giá ĐANG LƯU theo đêm (`nightPrices` — đêm cũ của giá ước tính, decisions #97) của phòng-đơn (lưới giá của đơn, trang 100 dòng); không thấy / lỗi ⇒ null (bỏ dòng — [AI-PROPOSED]). */
  private loadPosted(): void {
    const room = this.room;
    if (!room || room.rentalType !== RENTAL.Day) return;
    const turn = this.roleContext.currentDepartment;
    this.service.priceGrid({ reservationId: room.reservationId, pageIndex: 1, pageSize: 100 }).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        const row = this.responseAdapter.payload<ReservationPriceGridDTO>(res)?.rows?.find((x) => x.reservationRoomId === room.id);
        this.postedNights = row ? row.cells.filter((c) => c.isPosted).map((c) => String(c.date).slice(0, 10)) : null;
        this.nightPrices = row ? row.cells.map((c) => ({ date: String(c.date).slice(0, 10), price: c.price })) : null;
        this.cdr.markForCheck();
      },
      error: () => { this.postedNights = null; this.nightPrices = null; },
    });
  }

  /** ✎ Nhập giá tay khi thêm phòng (thuê ngày — Q5 / Q7): DÙNG LẠI hộp giá tay của Tạo đơn (dialog-md), không gọi API. */
  openManual(): void {
    if (this.rentalType !== RENTAL.Day || this.mode !== 'add' || !this.canManualPrice) return;
    const view = this.priceView;
    const fmt = (n: number) => this.money(n);
    const perNight = view.kind === 'ok' && view.nights > 0 && view.total !== null ? fmt(Math.round(view.total / view.nights)) : null;
    const data: ReservationManualPriceData = {
      modulePrefix: this.modulePrefix, roomTypeName: this.stock?.roomTypeName ?? '', priceText: perNight, hasManual: this.manual.open, manualPrice: this.manual.price, manualPriceReason: this.manual.reason,
    };
    this.dialog.open<ReservationManualPriceDialogComponent, ReservationManualPriceData, ManualPriceResult>(ReservationManualPriceDialogComponent, { data, autoFocus: false, panelClass: ['dialog-md'] })
      .afterClosed().subscribe((result) => {
        if (this.destroyed) return;
        const next = applyManualResult({ manualOpen: this.manual.open, manualPrice: this.manual.price, manualPriceReason: this.manual.reason }, result ?? null);
        this.manual = { open: next.manualOpen, price: next.manualPrice, reason: next.manualPriceReason };
        this.cdr.markForCheck();
      });
  }

  /** Popup rút ngày trả (Q4): hậu quả R-06-04-23 + đêm bị bỏ + Lý do*; trả lý do hoặc null (Huỷ). */
  private async askShortenReason(room: ReservationRoomDTO, checkOut: string): Promise<string | null> {
    const removed = stayNightDiff(room.rentalType, String(room.checkInTime), String(room.checkOutTime), String(room.checkInTime), checkOut).removed;
    const from = formatDateTime(room.checkOutTime, 'dd/MM/yyyy HH:mm') ?? '';
    const to = formatDateTime(checkOut, 'dd/MM/yyyy HH:mm') ?? '';
    const t = (key: string, p?: Record<string, unknown>): string => this.translate.instant(key, p);
    // Dải của popup 480px: hai ngày đủ năm ở dòng chính, giờ + phòng ở dòng phụ; tối đa 3 đêm bị bỏ rồi «+n» (số đêm đủ nằm trong câu hậu quả).
    const data: ReservationShortenData = {
      modulePrefix: this.modulePrefix, systemDate: this.context?.systemDate ? String(this.context.systemDate) : null,
      datesText: `${BAND_FORMAT.day(String(room.checkOutTime))} → ${BAND_FORMAT.day(checkOut)}`, timesText: `${BAND_FORMAT.time(String(room.checkOutTime))} → ${BAND_FORMAT.time(checkOut)}`,
      roomText: roomBandCell(room, [], t).value, removedText: shortDays(removed, 3),
      consequence: this.translate.instant('reservation.shorten.consequence', { room: this.roomLabel, ref: this.reservation?.bookingReference ?? '', from, to, n: removed.length }),
    };
    const ref = this.dialog.open<ReservationShortenDialogComponent, ReservationShortenData, string | null>(ReservationShortenDialogComponent, { data, autoFocus: false, panelClass: ['dialog-md'], disableClose: true });
    return new Promise((resolve) => ref.afterClosed().subscribe((reason) => resolve(reason ?? null)));
  }

  /** Lưu: thêm («Lưu và thêm mới» giữ hộp — đặt lại số khách / ghi chú, giữ ngày + loại) / sửa (rút ngắn ⇒ popup lý do). Còn lỗi ⇒ mọi ô hiện lỗi + nhảy tới ô lỗi đầu (focusFirstInvalid của lõi — P5). */
  async save(more = false): Promise<void> {
    const reservation = this.reservation;
    const systemDay = dayOf(this.context?.systemDate);
    if (!reservation || this.busy || this.reloading || this.hotelChanged) return;   // đang nạp lại ⇒ bản đọc cũ có thể không còn đúng (khoá cả nút và hàm — lessons #27)
    if (this.loadState !== 'ready' || !systemDay) return;   // chưa nạp xong / chưa có ngày hệ thống ⇒ khoá
    if (this.form.invalid) { await this.revealFieldErrors(); return; }
    const v = { ...this.form.getRawValue() };
    const { checkIn, checkOut } = this.stay;
    if (this.mode === 'add') {
      if (!this.hasRole(this.data.roleKey.AddRoom)) return;
      const draft = buildAddRoom(reservation, { ...v, useManualPrice: this.manual.open, manualPrice: this.manual.price, manualPriceReason: this.manual.reason }, checkIn, checkOut, systemDay, '');
      const result = await this.write<ReservationRoomSaveResultDTO>(this.intent, draft, (requestId) => this.service.addRoom({ ...draft, requestId }),
        (saved) => saved?.reservationId === reservation.id && (saved?.reservationRoomId ?? 0) > 0, 'reservation.roomForm.failed');
      if (!result.done) return;
      this.notifyDone('reservation.roomForm.added', result.saved?.warnings);
      this.data.onChanged?.();
      if (!more) { this.close(true); return; }
      this.form.patchValue({ adults: 1, childrens: 0, babies: 0, note: '' }, { emitEvent: false });
      this.form.markAsUntouched();
      this.form.markAsPristine();   // phòng vừa lưu xong: hộp quay về «chưa nhập gì» ⇒ «Đóng» ngay sau đó KHÔNG hỏi «Bỏ thông tin đã nhập?» (luồng hỏi đọc `form.dirty` — write-base.hasUnsavedInput)
      this.load();
      return;
    }

    const room = this.room;
    if (!room || !this.hasRole(this.data.roleKey.EditRoom)) return;
    const turn = this.turn;
    if (this.shortening) {
      const reason = await this.askShortenReason(room, checkOut!);
      if (reason === null || this.afterAwaitStopped(turn)) return;   // lessons #25
      v['shortenStayReason'] = reason;
    }
    const draft = buildEditRoom(room, v, checkIn, checkOut, systemDay, '');
    const result = await this.write<ReservationRoomSaveResultDTO>(this.intent, draft, (requestId) => this.service.editRoom({ ...draft, requestId }),
      (saved) => saved?.reservationRoomId === room.id, 'reservation.roomForm.failed');
    this.roomConflict = result.kind === 'room';
    if (!result.done) return;
    this.notifyDone('reservation.roomForm.saved', result.saved?.warnings);
    this.data.onChanged?.();
    this.close(true);
  }

  /** Lối ra khi trùng lịch: phòng-đơn Booked có quyền AssignRoom ⇒ mở Xếp phòng CHỒNG lên (giữ ngày đang nhập); Checkin ⇒ chỉ hướng dẫn dùng Đổi phòng. */
  get assignExitAllowed(): boolean { return this.room?.status === RESERVATION_STATUS.Booked && this.hasRole(this.data.roleKey.AssignRoom); }

  /** Mở hộp Xếp phòng cho phòng-đơn này; đóng hộp thì nạp lại phòng-đơn (dấu UpdatedDate mới) rồi người dùng lưu lại khoảng ngày. */
  openAssign(): void {
    const room = this.room;
    if (!room || !this.assignExitAllowed) return;
    const ref = this.dialog.open(ReservationAssignFormComponent, {
      data: { room, systemDate: this.context?.systemDate ?? null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.data.roleKey, onChanged: () => this.data.onChanged?.() }, autoFocus: false, panelClass: ['dialog-md'], disableClose: true,
    });
    ref.afterClosed().subscribe(() => { if (!this.destroyed) { this.roomConflict = false; this.load(); } });
  }
}
