// cancel/reservation-cancel-form.component.ts — F-06-08 M2 «Huỷ phòng / Khách không đến» MỘT phòng-đơn Booked (K08 / K09, dialog-lg, hộp tự dựng — UI-06-08-1) + M3 hộp nhắc «phí đã ghi, phòng chưa huỷ».
// Dải ngữ cảnh ở đầu hộp (đợt 2 UI 2026-12-09) → hậu quả → bill còn số dư (Làm mới, Mở Folio chồng lên — UI-06-08-5) → Phí huỷ (ô tiền `moneyInput`, Folio + trang đích, nút Ghi phí huỷ = lệnh RIÊNG ChargeCancelFee, RequestId riêng, commit TRƯỚC Huỷ
// — decisions #34) → Lý do (bắt buộc theo R-06-08-22 / -29). Nút Xác nhận khoá khi còn bill ≠ 0 theo lần đọc gần nhất, khi vướng GATE-04, khi thiếu lý do / quyền CancelHoldAny. Ô tiền: chuỗi bị từ chối
// KHÔNG coi là trống (lessons #18). RequestId theo ý định (lessons #22); dừng sau await (lessons #25).
// dev chốt 2026-12-03 (decisions #92, review A6): nút đóng «Đóng» (không «Huỷ bỏ» cạnh «Huỷ phòng»); NoShow chưa tới ngày nhận ⇒ TRẠNG THÁI CHẶN (không nút chính); khối tiền có cọc + kết luận; các bước
// Ghi phí › Thu / hoàn › Huỷ thay câu hướng dẫn; lỗi ô phí / lý do đỏ TRÊN ô (validator của ô; lõi hiện khi chạm ô / bấm nút chính — không dòng xám đáy).
// 2026-12-05 (Validate = CHỈ lõi, UL31): bỏ getter «lỗi đầu» errorKey — nút chính khoá theo `blockKey` (vướng nghiệp vụ, không thuộc ô); lỗi ô Lý do ⇒ markAllAsTouched + focusFirstInvalid của lõi.
// #115 (2026-12-06, rà 9 form UL31): bỏ getter «lỗi đầu» feeError. #117 (2026-12-06, review lần 7 W1 / W2): về THUẦN LÕI — bỏ cờ feeTried; validator ô Phí / Trang chỉ kiểm ĐỊNH DẠNG (cancelFeeValidator / cancelPageValidator);
// nút PHỤ «Ghi phí huỷ» KHOÁ tới khi Phí + Trang đủ và hợp lệ (cancelFeePostable); nút chính «Huỷ» khi form sai ⇒ markAllAsTouched + focusFirstInvalid của lõi như mọi hộp.
// Rà lần 8 (W1): phí gợi ý của máy chủ (-số dư, decimal) chỉ điền sẵn khi khối Phí hiện VÀ hợp lệ (cancelPrefill) — khối ẩn không còn làm form.invalid khoá nút chính; câu lỗi Phí theo R-06-08-13 (trần lấy từ RESERVATION_FEE_MAX).
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { SimpleTableColumn } from '@ui/simple-table';
import { formatMoneyVi } from '@core/utils/money.util';
import { notBlank } from '@core/utils/field-validators.util';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { RESERVATION_STATUS, ReservationRoomDTO, ReservationRoomSaveResultDTO } from '../reservation.model';
import { RESERVATION_REASON_MAX, ReservationBillDTO, ReservationCancelPrecheckDTO, ReservationFeeResultDTO } from '../reservation.edit.model';
import {
  blockingBills, buildCancel, buildChargeFee, cancelFeePostable, cancelFeeValidator, cancelHoldBlocked, cancelPageValidator, cancelPrefill, cancelReasonRequired, dayOf, feeAllowed, feeTargets, nonZeroBills, readMoney,
} from '../reservation.edit.util';
import { ReservationService } from '../reservation.service';
import { takeReady } from '../../../shared/stable-load.util';
import { ReservationWriteBase, ReservationWriteData } from '../reservation.write-base';
import { cancelCloseAction } from '../reservation.ui.util';
import { CancelStep, DIALOG_DAY, billTotal, cancelSteps, depositTotal, noShowBlocked } from '../reservation.dialog.util';
import { formatDateTime } from '@core/utils/date.util';
import { BandCell, bandCell, roomBandCell, stayBandCell } from '../reservation.band.util';
import { BAND_FORMAT, ReservationContextBandComponent } from '../context-band/reservation-context-band.component';
import { systemDayText } from '../reservation.detail.util';
import { owedText } from '../reservation.list.util';
import { billsTone } from '../../../shared/balance-tone.util';

export type ReservationCancelMode = 'cancel' | 'noShow';

export interface ReservationCancelData extends ReservationWriteData {
  mode: ReservationCancelMode;
  room: ReservationRoomDTO;
  ordererFullName?: string | null;
  /** Mã đặt phòng (dòng phụ của ô «Phòng» ở dải ngữ cảnh). */
  bookingReference?: string | null;
}

@Component({
  selector: 'app-reservation-cancel-form',
  templateUrl: './reservation-cancel-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ReservationContextBandComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationCancelFormComponent extends ReservationWriteBase implements OnInit {
  /** Đang nạp — chống nháy: khung xương chỉ hiện khi nạp > 250 ms, đã hiện thì giữ ≥ 300 ms (features/shared/stable-load.util.ts). Gán `loading = …` bật / tắt `loadGate`. */
  get loading(): boolean { return this.loadGate.pending; }
  /** Đặt trạng thái nạp: đi qua LoadGate (stable-load.util) — khung xương chỉ hiện khi chờ quá ~250 ms, tránh chớp khi mở hộp. Tham số: true = đang nạp. Trả về: không. */
  set loading(value: boolean) { this.loadGate.set(value); }
  failed = false;
  precheck: ReservationCancelPrecheckDTO | null = null;
  /** Dải ngữ cảnh ở đầu hộp: Phòng (mã đơn · người đặt) · Lưu trú · Đã cọc · Số dư Folio. */
  band: BandCell[] = [];
  bills: ReservationBillDTO[] = [];
  targets: { id: number; name: string }[] = [];
  /** Phí huỷ đã ghi ở hộp này (chưa huỷ) — hiện dòng xác nhận, khoá nút Ghi lần hai, hỏi M3 khi đóng. */
  feePosted: { amount: number; transactionIds: number[] } | null = null;
  /** `[trackBy]` bảng bill — theo Folio + trang (dev 2026-12-24, S4). */
  readonly trackBill = (_: number, row: ReservationBillDTO): string => `${row.folioReservationRoomId ?? 'main'}:${row.page}`;
  /** Cột bảng bill: Trang 72 canh phải · Folio (còn lại, nhãn «Cọc») · Số dư 150 canh phải, dấu trừ chuẩn (C6). */
  readonly billColumns: SimpleTableColumn<ReservationBillDTO>[] = [
    { key: 'page', label: 'reservation.checkOut.page', width: '72px', align: 'end' },
    { key: 'folioName', label: 'reservation.checkOut.folio' },
    { key: 'balance', label: 'reservation.checkOut.balance', width: '150px', align: 'end', format: (v) => this.owed(Number(v)) },
  ];
  private readonly intent: RequestIntent;
  private readonly feeIntent: RequestIntent;

  /** Dựng form (phí, Folio + trang đích, lý do) + HAI bộ giữ mã: lệnh Huỷ / NoShow và lệnh Ghi phí huỷ (RequestId riêng). */
  constructor(
    dialogRef: MatDialogRef<ReservationCancelFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationCancelData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.intent = this.newIntent(`${data.mode === 'cancel' ? 'cancel' : 'noshow'}:${data.room.id}`);
    this.feeIntent = this.newIntent(`cancel-fee:${data.room.id}`);
    this.form = this.fb.group({
      feeAmount: [null, cancelFeeValidator],
      folioReservationRoomId: [0],
      page: [1, cancelPageValidator],
      reason: ['', [Validators.maxLength(RESERVATION_REASON_MAX)]],
    });
  }

  /** Lượt nạp đầu của hộp — hộp đơn gọi TRƯỚC khi mở (`openWhenReady`: API về nhanh ⇒ hộp mở ra đã đủ nội dung, không khung xương / đổi chiều cao); hộp tự gọi khi Thử lại / Làm mới. */
  static source(service: ReservationService, data: ReservationCancelData) {
    return service.cancelPrecheck(data.room.id);
  }

  /** Khởi tạo: nhãn ô rồi nạp dữ liệu hộp. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of ['feeAmount', 'folioReservationRoomId', 'page', 'reason']) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `reservation.cancelRoom.form.${name}`;
    }

    this.buildBand(null);
    this.loadPrecheck();
  }

  /** Chế độ hộp: huỷ phòng (K08) hoặc khách không đến (K09). */
  get mode(): ReservationCancelMode { return this.data.mode; }

  /** Tiêu đề «Huỷ phòng ‹mã›» / «Khách không đến phòng ‹mã›» (mã đơn và loại phòng ở dải ngữ cảnh). */
  get titleText(): string {
    const room = (this.precheck?.roomCode ?? this.data.room.roomCode) || this.translate.instant('reservation.dlg.unassigned');
    return this.translate.instant(`reservation.cancelRoom.title.${this.mode}`, { room });
  }

  /** Chữ badge «Ngày HT» của đầu hộp. */
  get systemDay(): string | null { return systemDayText(this.precheck?.systemDate, (i) => this.translate.instant(`reservation.grid.dow.${i}`)); }

  /** Trạng thái CHẶN (C1): vướng mở hộp của máy chủ hoặc NoShow chưa tới ngày nhận (A6-2) ⇒ chỉ đối tượng + một note lỗi + «Đóng». */
  get blockedState(): boolean { return !!this.precheck && (!!this.precheck.blockCode || noShowBlocked(this.mode, this.precheck)); }

  /** Câu chặn NoShow nêu ngày nhận (R-06-08). */
  get notYetText(): string { return this.translate.instant('reservation.cancelRoom.notYetArrivalOn', { date: formatDateTime(this.precheck?.checkInTime ?? this.data.room.checkInTime, DIALOG_DAY) || '—' }); }

  /** Còn bill của CHÍNH phòng-đơn khác 0 ⇒ chưa huỷ được (R-06-08-8). */
  get billsBlocking(): boolean { return !!this.precheck && blockingBills(this.precheck.bills, this.precheck.reservationRoomId).length > 0; }

  /** Tiền khách đã cọc còn ở bill (khối tiền — A6-4). */
  get deposit(): number { return depositTotal(this.bills); }

  /** Ba bước Ghi phí › Thu / hoàn › Huỷ (A6-3); rỗng ⇒ không vẽ. */
  get steps(): CancelStep[] { return cancelSteps(this.feeVisible, !!this.feePosted, this.billsBlocking); }

  /** Số dư viết cho ô nhãn «Còn nợ»: khách thừa tiền thì «Thừa …», không dấu âm. */
  private owed(value: number): string { return owedText(value, (key, params) => this.translate.instant(key, params)); }

  /** Chữ một bước (bước 1 nêu số đã ghi — dev 2026-12-24, S1: không nêu mã giao dịch; bước 2 nêu số còn lại theo chiều: thu khoản khách còn nợ hay hoàn khoản khách thừa). */
  stepText(key: CancelStep['key']): string {
    if (key === 'fee' && this.feePosted) return this.translate.instant('reservation.cancelRoom.step.feeDone', { amount: this.money(this.feePosted.amount) });
    const left = key === 'collect' && this.billsBlocking ? billTotal(blockingBills(this.precheck?.bills, this.precheck?.reservationRoomId ?? 0)) : 0;
    if (left !== 0) return this.translate.instant(`reservation.cancelRoom.step.${left > 0 ? 'collectLeft' : 'refundLeft'}`, { amount: this.money(Math.abs(left)) });
    return this.translate.instant(`reservation.cancelRoom.step.${key}`);
  }

  /** Chú thích ô Lý do (labelTooltip — thay `[note]` dưới ô, Y1). */
  get reasonTip(): string { return this.translate.instant(this.reasonRequired ? 'reservation.cancelRoom.reasonTipRequired' : 'reservation.dlg.reasonTip'); }

  /** Nút chính khoá khi vướng KHÔNG thuộc ô (chặn, bill, GATE-04, tạm giữ của người khác); lỗi ô ⇒ bấm để báo đỏ (C4). */
  get locked(): boolean { return this.blockKey !== null; }

  /** «Huỷ phòng ‹mã›» / «Đánh dấu khách không đến» (C4). */
  get confirmText(): string { return this.translate.instant(`reservation.cancelRoom.confirm.${this.mode}`, { room: this.precheck?.roomCode ?? this.data.room.roomCode ?? '' }); }

  /** Nút PHỤ «Ghi phí huỷ» mở khi Phí + Trang ĐỦ và hợp lệ (#117; đọc CHÍNH hai ô, ô tiền bị từ chối tính là chưa hợp lệ — lessons #18). Nút chính «Huỷ» không phụ thuộc phí. */
  get feePostable(): boolean {
    const fee = this.form.get('feeAmount')!;
    return cancelFeePostable(fee.value, fee.errors, this.form.get('page')!.value);
  }

  /** Lý do bắt buộc (dấu * và khoá nút). */
  get reasonRequired(): boolean { return !!this.precheck && cancelReasonRequired(this.precheck, this.mode); }

  /** Khối Phí huỷ hiện ô nhập: có quyền ChargeCancelFee + đã gán CANCEL_FEE + đơn không tạm giữ (UI-06-08-7). */
  get feeVisible(): boolean { return !!this.precheck && feeAllowed(this.precheck) && this.hasRole(this.data.roleKey.ChargeCancelFee); }

  /** Định dạng số tiền. */
  money(value: number): string { return formatMoneyVi(value, { maxDecimals: 0 }); }

  /** Đọc dữ liệu hộp (chỉ đọc): mở hộp, Làm mới, quay về từ Folio, sau khi ghi phí / ERR-STATE / ERR-DAY. */
  loadPrecheck(): void {
    if (this.hotelChanged) return;   // chốt 1 A-146: khách sạn đã đổi sau khi mở hộp ⇒ không nạp dữ liệu khách sạn mới vào hộp cũ
    this.loading = true;
    this.failed = false;
    this.reloadable = false;
    const turn = this.roleContext.currentDepartment;
    takeReady(this.data, () => ReservationCancelFormComponent.source(this.service, this.data)).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        const outcome = this.responseAdapter.mutation(res);
        const first = this.precheck === null;
        this.precheck = outcome.ok ? this.responseAdapter.payload<ReservationCancelPrecheckDTO>(res) : null;
        if (!this.precheck) {
          this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('reservation.cancelRoom.failed') };
        } else {
          this.fill(this.precheck, first);
        }

        this.buildBand(this.precheck);
        this.loading = false;
        this.cdr.markForCheck();
      },
      // đọc hỏng ⇒ dải về «—» (không giữ số cũ); `failed` khoá nút chính (blockKey). Bản đọc cũ vẫn giữ để lần Thử lại không điền đè ô người dùng đã nhập.
      error: () => { this.loading = false; this.failed = true; this.buildBand(null); this.cdr.markForCheck(); },
    });
  }

  /**
   * Dải ngữ cảnh: dựng NGAY khi mở từ phòng-đơn đã truyền, điền tiền khi bản đọc về (mở / Làm mới / sau ghi phí). «Số dư Folio» = số dư của RIÊNG Folio phòng-đơn (không cộng sổ quỹ chung —
   * khớp bước «Thu / hoàn» và cột «Folio» của bảng phòng), đỏ khi còn bill chặn Huỷ; chưa đọc được / đọc hỏng / máy chủ chặn mở hộp ⇒ «—».
   */
  private buildBand(p: ReservationCancelPrecheckDTO | null): void {
    const t = (key: string, params?: Record<string, unknown>) => this.translate.instant(key, params);
    const r = this.data.room;
    const money = p && !p.blockCode ? p : null;
    this.band = [
      roomBandCell({ roomCode: p?.roomCode ?? r.roomCode, roomTypeName: r.roomTypeName }, [p?.bookingReference ?? this.data.bookingReference, this.data.ordererFullName], t, 1.15),
      stayBandCell(r, BAND_FORMAT, t, 1.25),
      bandCell(t('reservation.cancelRoom.deposit'), money ? this.money(this.deposit) : null, { flex: 0.75 }),
      bandCell(t('reservation.room.folio'), money ? this.owed(billTotal(blockingBills(money.bills, money.reservationRoomId))) : null,
        { tone: money ? billsTone(billTotal(blockingBills(money.bills, money.reservationRoomId)), this.billsBlocking) : undefined, flex: 0.75 }),
    ];
  }

  /** Bill khác 0, đích phí mặc định (DC-17) và phí gợi ý |số dư âm| — chỉ điền ô phí ở lần đọc đầu. */
  private fill(p: ReservationCancelPrecheckDTO, first: boolean): void {
    const t = (key: string) => this.translate.instant(key);
    const reason = this.form.get('reason')!;
    // Lý do bắt buộc ⇒ thêm notBlank (chỉ khoảng trắng = trống — cùng luật reasonIssue / máy chủ): lỗi đỏ TRÊN ô Lý do (Validate = CHỈ lõi)
    reason.setValidators(this.reasonRequired ? [Validators.required, notBlank, Validators.maxLength(RESERVATION_REASON_MAX)] : [Validators.maxLength(RESERVATION_REASON_MAX)]);
    reason.updateValueAndValidity({ emitEvent: false });
    // dấu * theo luật (thay [note] «Lý do bắt buộc» — A6-6): dựng LẠI controlOptions của ô từ validator vừa đổi (required + maxLength — FORM-REQ-03 / -04, decisions #106 mục 6), gắn lại nhãn của hộp
    this.updateControlOptionsValueByName('reason');
    const reasonOptions = this.controlOptions?.['reason'];
    if (reasonOptions) reasonOptions.label = 'reservation.cancelRoom.form.reason';
    this.bills = nonZeroBills(p.bills);
    this.targets = feeTargets(p, t('reservation.cancelRoom.sharedFolio'));
    // #117 (review lần 8 W1): điền sẵn Phí chỉ khi khối Phí HIỆN và gợi ý hợp lệ — khối ẩn / gợi ý lẻ (-số dư decimal) KHÔNG đưa giá trị sai vào ô người dùng không thấy (form.invalid khoá nút «Huỷ»)
    if (first) this.form.patchValue({ ...cancelPrefill(this.feeVisible, p.suggestedFee, p.defaultPage), folioReservationRoomId: p.defaultFolioReservationRoomId ?? 0 }, { emitEvent: false });
  }

  /**
   * Vướng NGHIỆP VỤ khoá nút chính (KHÔNG thuộc ô) hoặc null: chưa nạp · máy chủ chặn · NoShow chưa tới ngày nhận · thiếu ngày hệ thống · GATE-04 · còn bill · tạm giữ của người khác.
   * Lỗi ô Lý do (bắt buộc / quá dài) do validator trên control — bấm nút chính ⇒ lõi hiện lỗi + nhảy ô (Validate = CHỈ lõi, UL31).
   */
  get blockKey(): 'loading' | 'blocked' | 'notYetArrival' | 'noSystemDate' | 'gate' | 'bills' | 'holdAny' | null {
    const p = this.precheck;
    if (this.loading || this.failed || !p) return 'loading';   // lượt đọc gần nhất hỏng ⇒ không cho bấm theo bản đọc cũ
    if (p.blockCode) return 'blocked';
    if (noShowBlocked(this.mode, p)) return 'notYetArrival';   // A6-2: nút chính KHÔNG mở trước ngày nhận (máy chủ cũng từ chối)
    if (!dayOf(p.systemDate)) return 'noSystemDate';
    if (p.blocks.length > 0) return 'gate';
    // CHỈ bill khác 0 của Folio CHÍNH phòng-đơn chặn (R-06-08-8); bill sổ quỹ chung / phòng khác do GATE-04 quyết qua p.blocks (DC-16) — review #28 đợt 2 (blocker).
    if (blockingBills(p.bills, p.reservationRoomId).length > 0) return 'bills';
    if (cancelHoldBlocked(p, this.mode, this.hasRole(this.data.roleKey.CancelHoldAny))) return 'holdAny';
    return null;
  }

  /**
   * Ghi phí huỷ NGAY (commit riêng, không hỏi xác nhận riêng — UI-06-08-2); thành công ⇒ dòng «đã ghi, chưa huỷ», đọc lại bill.
   * #117 (Validate = CHỈ lõi): nút PHỤ này KHOÁ tới khi `cancelFeePostable` (Phí + Trang đủ và hợp lệ) nên không có đường «lỗi khi bấm»; ở đây chỉ đọc lại làm lưới an toàn rồi gửi.
   */
  async postFee(): Promise<void> {
    const p = this.precheck;
    if (!p || !this.feeVisible || this.feePosted || this.busy || !this.feePostable) return;
    const fee = this.form.get('feeAmount')!;
    const read = readMoney(fee.value, fee.errors);
    if (read.kind !== 'ok') return;
    const v = this.form.getRawValue();
    const draft = buildChargeFee(p, read.value, v.folioReservationRoomId, v.page, '');
    const result = await this.write<ReservationFeeResultDTO>(this.feeIntent, draft, (requestId) => this.service.chargeCancelFee({ ...draft, requestId }),
      (saved) => (saved?.transactionIds?.length ?? 0) > 0, 'reservation.cancelRoom.feeFailed');
    if (!result.done) return;
    this.feePosted = { amount: read.value, transactionIds: result.saved?.transactionIds ?? [] };
    for (const name of ['feeAmount', 'folioReservationRoomId', 'page']) this.form.get(name)!.disable({ emitEvent: false });   // đã ghi ⇒ khoá ô phí (bước ① xong)
    this.notifyDone('reservation.cancelRoom.feeDone', result.saved?.warnings, { amount: this.money(read.value) });
    this.data.onChanged?.();
    this.loadPrecheck();
  }

  /** Xác nhận Huỷ / NoShow; thành công ⇒ đóng, nạp lại hộp đơn. */
  async confirm(): Promise<void> {
    const p = this.precheck;
    const permitted = this.hasRole(this.data.roleKey[this.mode === 'cancel' ? 'Cancel' : 'NoShow']);
    if (!p || this.locked || this.busy || !permitted) return;
    if (this.form.invalid) { await this.revealFieldErrors(); return; }   // lỗi đỏ trên ô sai + con trỏ tới ô lỗi ĐẦU (C4 — lõi, như mọi hộp)
    const target = this.mode === 'cancel' ? RESERVATION_STATUS.Cancel : RESERVATION_STATUS.NoShow;
    const draft = buildCancel(p, this.form.get('reason')?.value, '');
    const call = (requestId: string) => (this.mode === 'cancel' ? this.service.cancelRoom({ ...draft, requestId }) : this.service.noShowRoom({ ...draft, requestId }));
    const result = await this.write<ReservationRoomSaveResultDTO>(this.intent, draft, call,
      (saved) => saved?.reservationRoomId === p.reservationRoomId && saved?.status === target, 'reservation.cancelRoom.failed');
    if (!result.done) {
      if (result.kind === 'state' || result.kind === 'day' || result.kind === 'blocked') this.loadPrecheck();
      return;
    }

    this.feePosted = null;
    this.notifyDone(`reservation.cancelRoom.done.${this.mode}`, result.saved?.warnings, { room: p.roomCode ?? '' });
    this.data.onChanged?.();
    this.close(true);
  }

  /** Đóng hộp: đã ghi phí mà chưa huỷ ⇒ LUÔN M3 «Phí huỷ đã ghi, phòng chưa huỷ» (nút chính «Ở lại»), kể cả khi khách sạn đã đổi (chốt 1 A-146). */
  async tryClose(): Promise<void> {
    if (cancelCloseAction(this.feePosted) === 'remind' && this.feePosted) {
      const leave = await this.askConfirm({
        title: this.translate.instant('reservation.cancelRoom.remindTitle'), message: this.translate.instant('reservation.cancelRoom.remindMessage', { amount: this.money(this.feePosted.amount), room: this.precheck?.roomCode ?? '' }),
        icon: 'warning', variant: 'warn', okLabel: this.translate.instant('reservation.close'), cancelLabel: this.translate.instant('reservation.cancelRoom.stay'),
      });
      if (!leave) return;
    }

    this.close();
  }

  /** Mở Folio (thanh toán / hoàn tiền) chồng lên hộp, quay về thì Làm mới. */
  openFolio(): void {
    if (this.precheck) this.openFolioOf(this.precheck.reservationId, () => this.loadPrecheck());
  }
}
