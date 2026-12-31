// check-out/reservation-check-out-form.component.ts — F-06-07 M2 «Check-out» (K07, dialog-lg, hộp tự dựng — UI-06-07-1) + M3 «Rút ngày trả» GỘP MỘT BƯỚC (dev chốt 2026-12-03 #1, decisions #92 — thay hai bước UI-06-07-2):
// rời sớm (`isEarlyDeparture` / `earlyCutNights` của bản đọc) hiện hậu quả + ô «Lý do rút ngày trả» NGAY khi mở. Khối tiền (GetCheckOutPrecheck — VW-22 / GATE-03 / VW-06 qua Folio): tổng còn phải xử lý, kết luận
// đủ / chưa đủ điều kiện, tiền phòng đã ghi / thiếu (G5), bảng bill có pill «Cọc»; ⟳ + Mở Folio (chồng lên, UI-06-07-4) ở đầu khối. Giờ rời thực: mặc định giờ máy chủ, sửa được chỉ khi có EditActualCheckOut và chưa có
// giao dịch tiền giờ / phụ phí; CHỈ gửi khi người dùng đổi giờ (kèm lý do). Rời sớm / Ra trong ngày nhận phòng cần ShortenStay + lý do. Lỗi ô = lỗi đỏ trên ô (Validators — C3); nút chính khoá chỉ khi vướng không
// thuộc ô (C4). ExpectedStatus / ExpectedRoomId / ExpectedDate theo bản đọc; RequestId theo ý định (lessons #22); dừng sau await (lessons #25).
// Đợt 2 UI (bản mẫu dev chốt 2026-12-09): đối tượng + «Còn phải xử lý» ở dải ngữ cảnh đầu hộp; thân hộp hai cột (tiền | rời phòng).
// R-06-07-48 (dev 2026-12-13): khối «Phụ phí về muộn» dưới ô giờ — số tiền do Folio tính (RoomChargePreview EAL_OUT), «Ghi vào bill» ghi một dòng trang 1 rồi nạp lại hộp.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit } from '@angular/core';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { debounceTime, tap } from 'rxjs';
import { notBlank, requiredWithMessage } from '@core/utils/field-validators.util';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { roleKeyOf } from '@ui/base/object-history';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { SimpleTableColumn } from '@ui/simple-table';
import { formatMoneyVi } from '@core/utils/money.util';
import { TimeMarks, liveActualMax, receiveMarks } from '../time-marks.util';
import { BandCell, bandCell, roomBandCell } from '../reservation.band.util';
import { BAND_FORMAT, ReservationContextBandComponent } from '../context-band/reservation-context-band.component';
import { systemDayText } from '../reservation.detail.util';
import { owedText } from '../reservation.list.util';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { RESERVATION_STATUS, ReservationRoomDTO, ReservationRoomSaveResultDTO } from '../reservation.model';
import { RESERVATION_REASON_MAX, ReservationBillDTO, ReservationCheckOutPrecheckDTO } from '../reservation.edit.model';
import { buildCheckOut, dayOf, needsEarlyReason, nonZeroBills, stampChanged } from '../reservation.edit.util';
import { toStamp } from '../reservation.form.util';
import { withDisabled } from '../reservation.ui.util';
import { ReservationService } from '../reservation.service';
import { LoadGate, takeReady } from '../../../shared/stable-load.util';
import { ReservationWriteBase, ReservationWriteData } from '../reservation.write-base';
import { formatDateTime } from '@core/utils/date.util';
import {
  DIALOG_DAY, DIALOG_STAMP, actualIssue, billTotal, checkOutEligible, checkOutKind, composeActual, durationText, timeOfStamp, vsStandard,
} from '../reservation.dialog.util';
import { FolioService } from '../../folio/folio.service';
import type { FolioBatchResultDTO, FolioRoomChargePreviewDTO } from '../../folio/folio.model';
import { SurchargeBlockComponent, SurchargeView } from '../surcharge/surcharge-block.component';
import { SurchargeLine, SurchargeQuote, readSurcharge, surchargeParams, surchargePayload, surchargePostState } from '../surcharge/surcharge.util';
import { billsTone } from '../../../shared/balance-tone.util';

/** Đợi người dùng gõ xong giờ trả rồi mới hỏi lại số tiền phụ phí. */
const FEE_DEBOUNCE_MS = 350;

export interface ReservationCheckOutData extends ReservationWriteData {
  room: ReservationRoomDTO;
}

@Component({
  selector: 'app-reservation-check-out-form',
  templateUrl: './reservation-check-out-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ReservationContextBandComponent, SurchargeBlockComponent],
  providers: [ReservationService, FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationCheckOutFormComponent extends ReservationWriteBase implements OnInit {
  /** Đang nạp — chống nháy: khung xương chỉ hiện khi nạp > 250 ms, đã hiện thì giữ ≥ 300 ms (features/shared/stable-load.util.ts). Gán `loading = …` bật / tắt `loadGate`. */
  get loading(): boolean { return this.loadGate.pending; }
  /** Đặt trạng thái nạp: đi qua LoadGate (stable-load.util) — khung xương chỉ hiện khi chờ quá ~250 ms, tránh chớp khi mở hộp. Tham số: true = đang nạp. Trả về: không. */
  set loading(value: boolean) { this.loadGate.set(value); }
  failed = false;
  precheck: ReservationCheckOutPrecheckDTO | null = null;
  /** Mốc giờ máy chủ của lượt đọc gần nhất (A-233). */
  private marks: TimeMarks | null = null;
  /** Dải ngữ cảnh ở đầu hộp: Phòng (mã đơn · hình thức thuê) · Check-in lúc · Ngày trả dự kiến · Còn phải xử lý. */
  band: BandCell[] = [];
  bills: ReservationBillDTO[] = [];
  /** `[trackBy]` bảng bill — theo Folio + trang (dev 2026-12-24, S4). */
  readonly trackBill = (_: number, row: ReservationBillDTO): string => `${row.folioReservationRoomId ?? 'main'}:${row.page}`;
  /** Cột bảng bill: Trang 64 canh phải · Folio (còn lại) · Số dư 120 canh phải, dấu trừ chuẩn (C6). */
  readonly billColumns: SimpleTableColumn<ReservationBillDTO>[] = [
    { key: 'page', label: 'reservation.checkOut.page', width: '64px', align: 'end' },
    { key: 'folioName', label: 'reservation.checkOut.folio' },
    { key: 'balance', label: 'reservation.checkOut.balance', width: '120px', align: 'end', format: (v) => this.owed(Number(v)) },
  ];
  private defaultActual: string | null = null;
  private readonly intent: RequestIntent;

  /** Khối phụ phí về muộn (R-06-07-48). */
  surcharge: SurchargeView = { kind: 'none' };
  /** Dòng «Cần lưu ý» đang vẽ — bỏ cảnh báo về muộn khi khối phụ phí đã hiện. */
  attention: string[] = [];
  readonly loadingFee: SurchargeView = { kind: 'loading', shown: true };
  /** Khung xương của khối phụ phí chỉ hiện khi Folio trả lời chậm (chống nháy). */
  readonly feeGate = new LoadGate(() => this.cdr.markForCheck());
  private feeLine: SurchargeLine | null = null;
  /** Số tiền vừa ghi từ CHÍNH hộp này (xem trước chỉ báo «đã có», không trả lại số đã ghi). */
  private postedFee: number | null = null;
  private feeSeq = 0;
  /** Giờ trả mà Folio vừa trả lời; khác giờ đang chọn (hoặc null) ⇒ chưa có câu trả lời cho giờ này. */
  private feeFor: string | null = null;
  private readonly feeIntent: RequestIntent;
  private readonly folio: FolioService;

  /** Dựng form (giờ rời thực, lý do sửa giờ, công tắc 0 đêm, lý do rút ngày trả) + bộ giữ mã theo phòng-đơn. Lỗi ô = validator mang câu (lỗi đỏ trên ô, chỉ sau khi chạm / bấm — Y2). */
  constructor(
    dialogRef: MatDialogRef<ReservationCheckOutFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationCheckOutData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.intent = this.newIntent(`checkout:${data.room.id}`);
    this.feeIntent = this.newIntent(`eal-out:${data.room.id}`);
    this.folio = injector.get(FolioService);
    injector.get(DestroyRef).onDestroy(() => this.feeGate.dispose());
    this.form = this.fb.group({
      // Bắt buộc khai ở FormControl (FORM-REQ-04 — decisions #106 mục 6): Validators.required cấp dấu *, requiredWithMessage giữ câu «Nhập giờ trả thực tế»; ô khoá (giờ đã tính tiền) ⇒ Angular bỏ qua validator
      actualCheckOutTime: [null as string | null, [Validators.required, requiredWithMessage('reservation.checkOut.err.actual.required'), (c: AbstractControl) => this.actualIssue(c)]],   // «HH:mm» — ngày = ngày của mốc mặc định (dev chốt 2026-12-04, decisions #101)
      actualReason: ['', [Validators.maxLength(RESERVATION_REASON_MAX)]],   // lý do sửa giờ TUỲ CHỌN (decisions #101 — R-06-07-7 ĐỔI); hộp không còn vẽ ô này
      sameDayCheckout: [false],
      // Ô chỉ VẼ khi bắt buộc (needsEarly) và nút chính chỉ xét ô này khi needsEarly (fieldsInvalid), không theo form.valid ⇒ required tĩnh = dấu * đúng luật lõi (FORM-REQ-04, decisions #106 mục 6);
      // notBlank: chỉ khoảng trắng = trống (cùng luật reasonIssue / máy chủ) — lỗi đỏ TRÊN ô (Validate = CHỈ lõi, UL31)
      earlyReason: ['', [Validators.required, notBlank, Validators.maxLength(RESERVATION_REASON_MAX)]],
    });
  }

  /** Lượt nạp đầu của hộp — hộp đơn gọi TRƯỚC khi mở (`openWhenReady`: API về nhanh ⇒ hộp mở ra đã đủ nội dung, không khung xương / đổi chiều cao); hộp tự gọi khi Thử lại / Làm mới. */
  static source(service: ReservationService, data: ReservationCheckOutData) {
    return service.checkOutPrecheck(data.room.id);
  }

  /** Khởi tạo: nhãn ô rồi nạp dữ liệu hộp. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of ['actualCheckOutTime', 'actualReason', 'sameDayCheckout', 'earlyReason']) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `reservation.checkOut.form.${name}`;
    }
    // dấu * / giới hạn độ dài của actualCheckOutTime, earlyReason lấy từ validator của ô (không gán tay — FORM-REQ-04)

    // đổi giờ trả ⇒ số đang hiện hết đúng (mờ + khoá nút ngay), gõ xong mới hỏi lại Folio
    this.form.get('actualCheckOutTime')!.valueChanges.pipe(tap(() => this.staleFee()), debounceTime(FEE_DEBOUNCE_MS)).subscribe(() => { if (!this.destroyed) this.loadFee(); });
    this.buildBand(null);
    this.loadPrecheck();
  }

  /** Tiêu đề «Check-out phòng ‹mã›» (loại phòng ở dải ngữ cảnh; không lặp câu hỏi trong thân — A5-4). */
  get titleText(): string {
    return this.translate.instant('reservation.checkOut.title', { room: this.precheck?.roomCode ?? this.data.room.roomCode ?? '' });
  }

  /** Chữ badge «Ngày HT» của đầu hộp. */
  get systemDay(): string | null { return systemDayText(this.precheck?.systemDate, (i) => this.translate.instant(`reservation.grid.dow.${i}`)); }

  /** Có quyền rút ngày trả (rời sớm / 0 đêm) — mã gắn tham số, máy chủ kiểm lại. */
  get canShorten(): boolean { return this.hasRole(this.data.roleKey.ShortenStay); }

  /** Đang bật «Ra trong ngày nhận phòng». */
  get sameDay(): boolean { return this.form.get('sameDayCheckout')?.value === true; }

  /** Rời sớm / 0 đêm ⇒ cần lý do + quyền ShortenStay. */
  get needsEarly(): boolean { return !!this.precheck && needsEarlyReason(this.precheck, this.sameDay); }

  /** Kiểu Check-out (thường · rời sớm · 0 đêm) — quyết hậu quả đầu thân + chữ nút chính. */
  get action(): { kind: 'normal' | 'early' | 'sameDay'; nights: number } { return checkOutKind(this.precheck, this.sameDay); }

  /** Người dùng đã đổi giờ rời thực so với mặc định ⇒ ô lý do sửa giờ hiện + bắt buộc. */
  get actualEdited(): boolean {
    const value = this.actualStamp;
    return value !== null && stampChanged(value, this.defaultActual);
  }

  /** Mốc giờ trả thực tế đang chọn «yyyy-MM-ddTHH:mm» = ngày của mốc mặc định (giờ máy chủ lúc mở hộp) + giờ ở ô; sai ⇒ null. */
  get actualStamp(): string | null { return composeActual(this.defaultActual, this.form.get('actualCheckOutTime')?.value); }

  /** Ngày của giờ trả thực tế (dd/MM/yyyy — tooltip của ô giờ). */
  get actualDay(): string { return this.defaultActual ? formatDateTime(this.defaultActual, DIALOG_DAY) || '' : ''; }

  /** «Bây giờ» để chặn giờ tương lai = mốc MÁY CHỦ + thời gian đã trôi (A-233); lấy lớn hơn với giờ trả mặc định của máy chủ (không trước giờ nhận, hoặc giờ đã tính tiền). Chưa có mốc ⇒ không chặn. */
  private get nowStamp(): string | null {
    const live = liveActualMax(this.marks);
    return live && this.defaultActual && this.defaultActual > live ? this.defaultActual : live;
  }

  /** So giờ trả thực tế với giờ chuẩn trả phòng: «Muộn 2 giờ (chuẩn 12:00)»; thuê ngày nói rõ khi KHÔNG tính phụ phí (trong ân hạn · rời trước ngày trả). */
  get vsText(): string {
    const v = vsStandard(this.actualStamp, this.precheck?.checkOutTimeStandard, 'out');
    if (!v) return '';
    const t = (key: string, params?: Record<string, unknown>) => this.translate.instant(key, params);
    const std = this.precheck?.checkOutTimeStandard ?? '';
    if (v.tone !== 'late') return t('reservation.checkOut.vs.normal', { std });
    const grace = this.precheck?.minutesBlock ?? 0;
    const key = this.precheck?.rentalType !== 0 ? 'vsLate' : v.minutes <= grace ? 'vsLateGrace' : this.beforeDeparture ? 'vsLateBeforeDeparture' : 'vsLate';
    return t(`reservation.surcharge.${key}`, { d: durationText(v.minutes, t), std, grace });
  }

  /** Tô cảnh báo dòng so sánh khi muộn CÓ phát sinh tiền (thuê ngày: quá ân hạn và không rời trước ngày trả). */
  get late(): boolean {
    const day = this.precheck?.rentalType === 0;
    return this.minutesLate > (day ? this.precheck?.minutesBlock ?? 0 : 0) && !(day && this.beforeDeparture);
  }

  /** Số phút giờ trả đang chọn muộn hơn giờ chuẩn (0 khi không muộn hoặc chưa biết giờ chuẩn). */
  private get minutesLate(): number {
    const v = vsStandard(this.actualStamp, this.precheck?.checkOutTimeStandard, 'out');
    return v?.tone === 'late' ? v.minutes : 0;
  }

  /** Rời trước ngày trả dự kiến — Folio không tính phụ phí về muộn (phút muộn tính theo ngày trả). */
  private get beforeDeparture(): boolean { return (dayOf(this.precheck?.checkOutTime) ?? '') > (dayOf(this.precheck?.systemDate) ?? ''); }

  /** Quyền ghi tiền phòng hệ thống (Folio/PostRoomCharge) — chưa cấp ⇒ không hiện khối phụ phí. */
  get surchargeAllowed(): boolean {
    const key = roleKeyOf(this.roleContext, 'Folio', 'PostRoomCharge');
    return !!key && this.hasRole(key);
  }

  /** Khối đang vẽ: chưa có gì mà Folio trả lời chậm ⇒ khung xương. */
  get feeView(): SurchargeView { return this.surcharge.kind === 'none' && this.feeGate.shown ? this.loadingFee : this.surcharge; }

  /** Giờ đang chọn có thể phải thu phụ phí về muộn không: thuê ngày, trả đúng ngày trả, muộn quá ân hạn. */
  private get feeApplies(): boolean {
    const p = this.precheck;
    return !!p && !p.blockCode && p.rentalType === 0 && !this.beforeDeparture && !!this.actualStamp
      && !(p.checkOutTimeStandard && this.minutesLate <= (p.minutesBlock ?? 0));
  }

  /**
   * Phụ phí về muộn còn treo với giờ ĐANG chọn. Folio đã trả lời cho đúng giờ này ⇒ theo câu trả lời (chưa ghi, thiếu giá, đọc hỏng = còn treo). Chưa có câu trả lời (đang chờ, vừa gõ, không có quyền ghi)
   * ⇒ giờ mặc định thì máy chủ đã xét (`lateFeeWarning`), giờ tự sửa thì coi như còn treo.
   */
  private get feeOpen(): boolean {
    if (!this.feeApplies) return false;
    const warned = !!this.precheck?.lateFeeWarning;
    if (this.feeFor === this.actualStamp) return this.surcharge.kind === 'none' ? warned : this.surcharge.kind !== 'posted';
    return warned || this.actualStamp !== this.defaultActual;
  }

  /** Dòng «Cần lưu ý» khác ngoài chuyện về muộn (chuyện đó do `feeOpen` quyết theo giờ đang chọn). */
  private get otherNotes(): string[] { return this.attention.filter((w) => w !== this.precheck?.lateFeeWarning); }

  /** Đọc phụ phí về muộn theo giờ đang chọn (máy chủ tính); lượt cũ về muộn bị bỏ. Không phải thu (`feeApplies`) hoặc không có quyền ghi ⇒ ẩn khối. */
  loadFee(): void {
    const p = this.precheck;
    const seq = ++this.feeSeq;
    const stamp = this.actualStamp;
    const actual = this.form.get('actualCheckOutTime')!;
    this.feeFor = null;   // câu trả lời cũ hết giá trị kể cả khi giờ quay về như trước
    if (!p || !stamp || !this.feeApplies || !this.surchargeAllowed || (actual.enabled && actual.invalid)) {
      this.feeGate.set(false);
      this.showFee({ kind: 'none' });
      return;
    }
    if (this.surcharge.kind !== 'amount' && this.surcharge.kind !== 'posted') {
      this.feeGate.set(true);
      this.attention = p.warnings.filter((w) => w !== p.lateFeeWarning);   // khối sắp hiện — không chớp dòng cảnh báo rồi mất
    }
    const done = (view: SurchargeView): void => { this.feeFor = stamp; this.feeGate.set(false); this.showFee(view); };
    this.folio.roomChargePreview(surchargeParams('EAL_OUT', p.reservationId, p.reservationRoomId, stamp)).subscribe({
      next: (res) => {
        if (seq !== this.feeSeq || this.destroyed) return;
        const dto = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<FolioRoomChargePreviewDTO>(res) : null;
        done(dto ? this.feeViewOf(readSurcharge(dto, p.reservationRoomId), p.minutesBlock ?? 0) : { kind: 'error' });
      },
      error: () => { if (seq === this.feeSeq && !this.destroyed) done({ kind: 'error' }); },
    });
  }

  /** Đổi kết quả xem trước thành khối để vẽ, giữ dòng giá cho nút ghi; `grace` = phút ân hạn. */
  private feeViewOf(quote: SurchargeQuote, grace: number): SurchargeView {
    this.feeLine = quote.kind === 'amount' ? quote.line : null;
    if (quote.kind === 'amount') { this.postedFee = null; return { kind: 'amount', amount: quote.line.total, hours: quote.line.hours, grace, overMax: quote.line.overMax, busy: false }; }
    if (quote.kind === 'posted') return { kind: 'posted', amount: this.postedFee };
    return quote.kind === 'noPrice' ? { kind: 'noPrice', message: quote.message } : { kind: 'none' };
  }

  /** Đổi khối phụ phí + danh sách «Cần lưu ý»: khối (hoặc câu «rời trước ngày trả nên không tính phụ phí» dưới ô giờ) đã nói về khoản về muộn, hoặc giờ đang chọn không còn muộn, thì bỏ dòng cảnh báo trùng / trái ngược. */
  private showFee(view: SurchargeView): void {
    this.surcharge = view;
    const earlyLeave = this.precheck?.rentalType === 0 && this.beforeDeparture;   // Folio chỉ ghi EAL_OUT khi ngày trả = ngày hệ thống
    const covered = (view.kind === 'none' || view.kind === 'error') && this.late && !earlyLeave ? null : this.precheck?.lateFeeWarning;
    this.attention = (this.precheck?.warnings ?? []).filter((w) => w !== covered);
    this.cdr.markForCheck();
  }

  /** Giờ trả vừa đổi: số đang hiện mờ + khoá nút ghi tới khi Folio trả số mới. */
  private staleFee(): void {
    if (this.surcharge.kind === 'amount') this.surcharge = { ...this.surcharge, busy: true };
  }

  /** «Ghi vào bill»: ghi MỘT dòng phụ phí về muộn vào trang 1 Folio phòng theo số đang hiện, rồi nạp lại hộp (giờ rời khoá, bill hiện số dư — R-06-07-48). */
  async postFee(): Promise<void> {
    const p = this.precheck;
    const view = this.surcharge;
    const line = this.feeLine;
    const stamp = this.actualStamp;
    if (!p || !line || !stamp || view.kind !== 'amount' || view.busy || this.busy || this.loading || this.hotelChanged || !this.surchargeAllowed) return;
    const draft = surchargePayload('EAL_OUT', p.reservationId, p.reservationRoomId, line, stamp, '');
    const result = await this.write<FolioBatchResultDTO>(this.feeIntent, draft, (requestId) => this.folio.postRoomCharge({ ...draft, requestId }),
      (saved) => surchargePostState(saved) === 'done', 'reservation.surcharge.postFailed');
    if (!result.done) return;
    const state = surchargePostState(result.saved);
    if (state !== 'done') this.topNote = { tone: state === 'stale' ? 'warn' : 'error', text: result.saved?.rows[0]?.message || this.translate.instant('reservation.surcharge.postFailed') };
    if (state === 'failed') { this.cdr.markForCheck(); return; }
    if (state === 'done') { this.postedFee = line.total; this.data.onChanged?.(); }
    this.loadPrecheck();
  }

  /** Tổng số dư các bill khác 0 (khối tiền — A5-1). */
  get total(): number { return billTotal(this.bills); }

  /** Kết luận khối tiền: đủ / chưa đủ điều kiện Check-out. */
  get eligible(): boolean { return !!this.precheck && checkOutEligible(this.bills, this.precheck.blocks, this.precheck.roomFeeEnough); }

  /** Dòng tiền phòng (G5): thuê ngày «đã ghi n đêm · thiếu m đêm (dd/MM…)» / thuê giờ «tiền giờ đã ghi …»; máy chủ chưa trả ⇒ chữ trung tính. */
  get roomFeeText(): string {
    const p = this.precheck;
    if (!p || p.roomFeeEnough === undefined || p.roomFeeEnough === null) return this.translate.instant('reservation.checkOut.roomFeeUnknown');
    if (p.rentalType === 1) {
      return p.roomHourTotal ? this.translate.instant('reservation.checkOut.roomHour', { amount: this.money(p.roomHourTotal) }) : this.translate.instant('reservation.checkOut.roomHourNone');
    }
    const missing = p.missingNights ?? [];
    if (missing.length === 0) return this.translate.instant('reservation.checkOut.roomFeeEnough', { n: p.chargedNightCount ?? 0 });
    const days = missing.slice(0, 5).map((d) => formatDateTime(d, 'dd/MM') || d).join(', ') + (missing.length > 5 ? '…' : '');
    return this.translate.instant('reservation.checkOut.roomFeeMissing', { n: p.chargedNightCount ?? 0, m: missing.length, days });
  }

  /** Chú thích ô Giờ rời thực (labelTooltip — thay ghi chú dưới ô, Y1): khoá vì tiền giờ / phụ phí, hoặc mặc định giờ máy chủ + giờ chuẩn trả. */
  get actualTip(): string {
    if (this.precheck?.actualTimeLocked) return this.translate.instant('reservation.checkOut.actualLocked');
    return this.translate.instant('reservation.checkOut.actualTip', { standard: this.precheck?.checkOutTimeStandard ?? '—', day: this.actualDay });
  }

  /** Nút chính khoá khi vướng KHÔNG thuộc ô (đang nạp, chặn, chưa có ngày HT, GATE-03, thiếu quyền rút ngày trả); lỗi ô ⇒ bấm để báo đỏ (C4). */
  get locked(): boolean { return this.blockKey !== null; }

  /** Chữ nút chính = động từ + đối tượng (C4): «Check-out phòng ‹mã›» · «Check-out rời sớm · bỏ n đêm» · «Check-out 0 đêm». */
  get confirmText(): string {
    const a = this.action;
    if (a.kind === 'early') return this.translate.instant('reservation.checkOut.okEarly', { n: a.nights });
    if (a.kind === 'sameDay') return this.translate.instant('reservation.checkOut.okSameDay');
    return this.translate.instant('reservation.checkOut.okRoom', { room: this.precheck?.roomCode ?? this.data.room.roomCode ?? '' });
  }

  /** Định dạng số dư bill. */
  money(value: number): string { return formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Phần ngày (dd/MM/yyyy) qua formatter lõi (chốt 7). */
  day(value: string | null | undefined): string { return value ? formatDateTime(value, DIALOG_DAY) || '—' : '—'; }

  /** Đọc dữ liệu hộp (chỉ đọc) — mở hộp, Làm mới, quay về từ Folio, sau ERR-STATE / ERR-DAY / DEPARTURE_CHANGED. */
  loadPrecheck(): void {
    if (this.hotelChanged) return;   // chốt 1 A-146: khách sạn đã đổi sau khi mở hộp ⇒ không nạp dữ liệu khách sạn mới vào hộp cũ
    this.loading = true;
    this.failed = false;
    this.reloadable = false;
    const turn = this.roleContext.currentDepartment;
    takeReady(this.data, () => ReservationCheckOutFormComponent.source(this.service, this.data)).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        const outcome = this.responseAdapter.mutation(res);
        this.precheck = outcome.ok ? this.responseAdapter.payload<ReservationCheckOutPrecheckDTO>(res) : null;
        this.marks = receiveMarks(this.precheck?.timeMarks);
        if (!this.precheck) {
          this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('reservation.checkOut.failed') };
        } else {
          this.fill(this.precheck);
        }

        this.buildBand(this.precheck);
        this.loading = false;
        if (this.precheck) this.loadFee();
        this.cdr.markForCheck();
      },
      // đọc hỏng ⇒ dải về «—» (không giữ số cũ); `failed` khoá nút chính (blockKey). Bản đọc cũ vẫn giữ để lần Thử lại không điền đè giờ người dùng đã sửa.
      error: () => { this.loading = false; this.failed = true; this.buildBand(null); this.cdr.markForCheck(); },
    });
  }

  /** Số dư viết cho ô nhãn «Còn nợ»: khách thừa tiền thì «Thừa …», không dấu âm. */
  private owed(value: number): string { return owedText(value, (key, params) => this.translate.instant(key, params)); }

  /**
   * Dải ngữ cảnh: dựng NGAY khi mở từ phòng-đơn đã truyền (chiều cao đầu hộp không đổi), điền tiếp khi bản đọc về. «Còn nợ» = tổng bill khác 0 (A5-1): còn bill ⇒ đỏ, hết ⇒ xanh;
   * chưa đọc được / bị chặn ⇒ «—». Không lộ mã nội bộ phòng-đơn.
   */
  private buildBand(p: ReservationCheckOutPrecheckDTO | null): void {
    const t = (key: string, params?: Record<string, unknown>) => this.translate.instant(key, params);
    const room = this.data.room;
    const rental = t((p?.rentalType ?? room.rentalType) === 1 ? 'reservation.rental.hour' : 'reservation.rental.day');
    const stamp = (value: string | null | undefined) => (value ? BAND_FORMAT.stamp(value) : null);
    const money = p && !p.blockCode ? p : null;
    this.band = [
      roomBandCell({ roomCode: p?.roomCode ?? room.roomCode, roomTypeName: p?.roomTypeName ?? room.roomTypeName }, [p?.bookingReference, rental], t, 1.15),
      bandCell(t('reservation.checkOut.checkedInAt'), stamp(room.actualCheckInTime ?? p?.checkInTime)),
      bandCell(t('reservation.checkOut.departure'), stamp(p?.checkOutTime ?? room.checkOutTime), { sub: p?.checkOutTimeStandard ? t('reservation.checkOut.standard', { at: p.checkOutTimeStandard }) : undefined }),
      bandCell(t('reservation.checkOut.remaining'), money ? this.owed(this.total) : null,
        { sub: money ? t('reservation.checkOut.billCount', { n: this.bills.length }) : undefined, tone: money ? billsTone(this.total, this.bills.length > 0) : undefined, flex: 0.8 }),
    ];
  }

  /** Điền bill khác 0 + giờ rời mặc định; khoá ô theo quyền / giao dịch tiền giờ. Giờ người dùng ĐÃ sửa giữ nguyên khi Làm mới. */
  private fill(p: ReservationCheckOutPrecheckDTO): void {
    this.bills = nonZeroBills(p.bills);
    const wasEdited = this.actualEdited;
    this.defaultActual = toStamp(p.defaultCheckOutTime);
    const actual = this.form.get('actualCheckOutTime')!;
    if ((!wasEdited || p.actualTimeLocked) && this.defaultActual) actual.setValue(timeOfStamp(this.defaultActual), { emitEvent: false });   // mặc định giờ máy chủ; đã sửa thì giữ khi Làm mới
    // dev chốt 2026-12-04 (decisions #101): giờ trả thực tế SỬA TUỲ Ý (không cần EditActualCheckOut); CHỈ khoá khi đã có tiền giờ / phụ phí về muộn (R-06-07-6, dev 2026-12-13: phụ phí đến sớm không khoá)
    if (p.actualTimeLocked) actual.disable({ emitEvent: false }); else actual.enable({ emitEvent: false });
    const sameDay = this.form.get('sameDayCheckout')!;
    if (!p.canSameDayCheckout) sameDay.setValue(false, { emitEvent: false });
    if (!p.canSameDayCheckout || !this.canShorten) sameDay.disable({ emitEvent: false }); else sameDay.enable({ emitEvent: false });
    const early = this.form.get('earlyReason')!;
    if (this.canShorten) early.enable({ emitEvent: false }); else early.disable({ emitEvent: false });   // thiếu quyền ⇒ ô khoá + câu trong hộp rời sớm (A5)
    // Ô của lõi mở / khoá control theo `options.disabled` lúc được DỰNG (ô vẽ SAU lượt nạp này) ⇒ ghi khoá cả vào options, không thì ba dòng trên bị mở lại (ô khoá vẫn gõ được; máy chủ mới từ chối).
    for (const [name, locked] of [['actualCheckOutTime', !!p.actualTimeLocked], ['sameDayCheckout', !p.canSameDayCheckout || !this.canShorten], ['earlyReason', !this.canShorten]] as const) {
      const options = this.controlOptions?.[name];
      if (options) this.controlOptions[name] = withDisabled(options, locked);
    }
  }

  /** Validator ô Giờ trả thực tế: thiếu / sau hiện tại / trước giờ nhận thực tế ⇒ lỗi mang câu đỏ trên ô (R-06-07-7 giữ giới hạn — decisions #101). */
  private actualIssue(c: AbstractControl): ValidationErrors | null {
    if (!this.precheck || c.disabled) return null;
    const issue = actualIssue(composeActual(this.defaultActual, c.value), this.nowStamp, toStamp(this.data.room.actualCheckInTime ?? null));
    return issue ? { actualCheckOut: { messageKey: `reservation.checkOut.err.actual.${issue}` } } : null;
  }

  /** Vướng nghiệp vụ KHÔNG thuộc ô (khoá nút chính) hoặc null — đang nạp, chặn, chưa có ngày HT, GATE-03, thiếu quyền rút ngày trả. Lỗi ô KHÔNG ở đây (validator của ô — UL31). */
  get blockKey(): 'loading' | 'blocked' | 'noSystemDate' | 'gate' | 'shortenNotAllowed' | null {
    const p = this.precheck;
    if (this.loading || this.failed || !p) return 'loading';   // lượt đọc gần nhất hỏng ⇒ không cho bấm theo bản đọc cũ
    if (p.blockCode) return 'blocked';
    if (!dayOf(p.systemDate)) return 'noSystemDate';
    if (p.blocks.length > 0) return 'gate';
    if (this.needsEarly && !this.canShorten) return 'shortenNotAllowed';
    return null;
  }

  /** Ô đang VẼ có lỗi: giờ trả thực tế (khi sửa được) + lý do rút ngày trả (chỉ khi needsEarly — ô ẩn không chặn). */
  private fieldsInvalid(): boolean {
    const actual = this.form.get('actualCheckOutTime')!;
    if (actual.enabled && actual.invalid) return true;
    return this.needsEarly && this.form.get('earlyReason')!.invalid;
  }

  /**
   * Có cần hỏi lại trước khi ghi không: chỉ khi phụ phí về muộn còn treo hoặc hộp đang có dòng «Cần lưu ý» (dev 2026-12-31, decisions #198). Còn nợ / thiếu tiền phòng thì nút đã khoá;
   * rời sớm và 0 đêm đã phải gõ lý do và nút chính nói rõ số đêm bỏ ⇒ không hỏi thêm.
   */
  get askAgain(): boolean { return this.feeOpen || this.otherNotes.length > 0; }

  /** Check-out MỘT bước (chốt 1): lỗi ô ⇒ chạm mọi ô + nhảy tới ô lỗi đầu (focusFirstInvalid của lõi), không gửi; hỏi lại CHỈ khi có điều cần lưu ý (`askAgain`); còn lại ghi K07; lỗi giữ hộp + giá trị. */
  async confirm(): Promise<void> {
    const p = this.precheck;
    if (!p || this.locked || this.busy || !this.hasRole(this.data.roleKey.CheckOut)) return;
    for (const c of Object.values(this.form.controls)) c.updateValueAndValidity({ emitEvent: false });   // «sau hiện tại» đổi theo giờ ⇒ kiểm lại lúc bấm
    if (this.fieldsInvalid()) { await this.revealFieldErrors(); return; }

    const v = this.form.getRawValue();
    const actual = p.actualTimeLocked ? null : this.actualStamp;
    if (this.askAgain) {
      const turn = this.turn;
      const ok = await this.askConfirm({
        title: this.translate.instant('reservation.checkOut.summaryTitle', { room: this.precheck?.roomCode ?? this.data.room.roomCode ?? '' }),
        message: this.summaryText(actual ?? this.defaultActual),
        icon: 'logout', variant: 'primary', okLabel: this.confirmText, cancelLabel: this.translate.instant('reservation.cancel'), focusOk: true,
      });
      if (!ok || this.afterAwaitStopped(turn)) return;   // lessons #25
    }
    // gửi ĐÚNG giờ đã xác nhận (kể cả khi không sửa); đã có tiền giờ / phụ phí về muộn ⇒ không gửi (máy chủ dùng giờ ra đã tính — R-06-07-6)
    const draft = buildCheckOut(p, { actual, defaultActual: actual ? null : this.defaultActual, actualReason: v.actualReason, sameDay: v.sameDayCheckout === true, earlyReason: v.earlyReason }, '');
    const result = await this.write<ReservationRoomSaveResultDTO>(this.intent, draft, (requestId) => this.service.checkOut({ ...draft, requestId }),
      (saved) => saved?.reservationRoomId === p.reservationRoomId && saved?.status === RESERVATION_STATUS.Checkout, 'reservation.checkOut.failed');
    if (!result.done) {
      // máy chủ từ chối giờ trả thực tế (field ActualCheckOutTime) ⇒ `write` của khung chung đã đặt câu máy chủ TRÊN ô (placeServerFieldError của lõi — #115: bỏ setErrors tay)
      if (result.kind === 'state' || result.kind === 'day' || result.kind === 'blocked') this.loadPrecheck();
      return;
    }

    this.busy = true;   // ghi xong thì giữ khoá nút tới khi hộp tắt hẳn, bấm thêm không gửi lệnh nữa
    this.notifyDone('reservation.checkOut.done', result.saved?.warnings, { room: p.roomCode ?? '' });
    this.data.onChanged?.();
    this.close(true);
  }

  /** Câu của hộp hỏi lại: giờ trả thực tế so giờ chuẩn, phụ phí về muộn chưa ghi (biết số tiền thì nêu), rồi các dòng «Cần lưu ý» khác. */
  private summaryText(stamp: string | null): string {
    const t = (key: string, params?: Record<string, unknown>) => this.translate.instant(key, params);
    const parts = [t('reservation.checkOut.summaryAt', { at: stamp ? formatDateTime(stamp, DIALOG_STAMP) || stamp : '—', vs: this.vsText })];
    const fee = this.surcharge;
    if (this.feeOpen) parts.push(fee.kind === 'amount' && !fee.busy ? t('reservation.surcharge.notPosted', { amount: this.money(fee.amount) }) : t('reservation.surcharge.notPostedYet'));
    return [...parts, ...this.otherNotes].join(' ');
  }

  /** Mở Folio của đơn chồng lên hộp (ghi tiền phòng / thanh toán), quay về thì Làm mới. */
  openFolio(): void {
    if (this.precheck) this.openFolioOf(this.precheck.reservationId, () => this.loadPrecheck());
  }
}
