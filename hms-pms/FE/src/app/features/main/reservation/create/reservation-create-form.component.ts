// create/reservation-create-form.component.ts — M5 + M6 «Form tạo đơn» (F-06-02, dialog-xl; K01 theo loại phòng, KHÔNG thanh toán / đặt cọc — A-104). MỘT RequestId cho mỗi ý định (giữ khi bấm lại / tải lại, mã mới chỉ sau OK — lessons #22).
// Nhóm: Đối tác và người đặt · Đặt phòng (thuê, ngày, tạm giữ, tuỳ chọn) · Dòng loại phòng (số phòng, người lớn, Tồn, giá tham khảo, giá nhập tay). Nút lưu khoá tới khi form hợp lệ (cùng luật máy chủ, `firstCreateError`).
// Tồn / giá chỉ để tham khảo, máy chủ tính lại dưới khoá. Lỗi giữ nguyên giá trị; dừng sau await khi hộp đóng / khách sạn đổi / hộp «bỏ thay đổi» mở (lessons #25). UI/UX HOÃN: control có sẵn, không SCSS riêng.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { FormGroup } from '@angular/forms';
import { Subscription } from 'rxjs';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import { GSkeletonComponent } from '@ui/states';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { UNSAVED_CHANGES_DIALOG_ID } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { ReservationDTO } from '../reservation.model';
import {
  CreateReservationLinePayload, ReservationAvailabilityDTO, ReservationFormContextDTO, ReservationPriceNightDTO, ReservationPriceQuoteDTO, ReservationSaveResultDTO,
} from '../reservation.command.model';
import { ReservationService } from '../reservation.service';
import { defaultStay, dupAccepted, fingerprintOf, mustStop, outcomeKind, overbookCount } from '../reservation.util';
import { buildCreatePayload, buildLine, CreateDraft, firstCreateError, lineTotal, phoneDigitWarning, stampToDate, toStamp, totalRooms } from '../reservation.form.util';
import { newReservationIntent, sendWithIntent } from '../reservation.intent';

export interface ReservationCreateData {
  modulePrefix: string;
  roleKey: any;
  moduleName?: string;
  onCreated?: (reservationId: number, open: boolean) => void;
}

/** Một dòng loại phòng của form: nhóm control riêng (+ tuỳ chọn) và kết quả Tồn / giá tham khảo. */
export interface CreateLineVm {
  form: FormGroup;
  options: any;
  stock: ReservationAvailabilityDTO | null;
  nights: ReservationPriceNightDTO[];
  quoteMissing: string | null;
  /** Số thứ tự lượt tra giá gần nhất — trả lời đến SAU lượt mới hơn bị bỏ qua. */
  quoteSeq: number;
}

@Component({
  selector: 'app-reservation-create-form',
  templateUrl: './reservation-create-form.component.html',
  imports: [SharedModule, GSkeletonComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationCreateFormComponent extends BaseDialogModuleComponent<ReservationDTO, unknown, ReservationService> implements OnInit, OnDestroy {
  override moduleName = 'Reservation';
  override modulePrefix = 'reservation';

  loading = true;
  busy = false;
  context: ReservationFormContextDTO | null = null;
  topNote: { tone: 'warn' | 'error'; text: string } | null = null;
  lines: CreateLineVm[] = [];
  typeOptions: { id: number; name: string }[] = [];
  readonly rentalOptions = [{ id: 0, name: '' }, { id: 1, name: '' }];
  private stocks: ReservationAvailabilityDTO[] = [];
  private stockSeq = 0;
  private readonly subscriptions: Subscription[] = [];
  private readonly intent: RequestIntent;
  private destroyed = false;

  /** Dựng form / bộ giữ mã lệnh (RequestIntent theo người dùng + khách sạn + việc `create`) và gắn dịch vụ cho hộp. */
  constructor(
    dialogRef: MatDialogRef<ReservationCreateFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationCreateData,
    injector: Injector,
  ) {
    super(injector, ReservationService, dialogRef);
    this.intent = newReservationIntent(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, 'create');
    this.form = this.fb.group({
      partnerId: [null], ordererFullName: [''], ordererPhone: [''], ordererEmail: [''], ordererCustomerId: [null],
      paymentId: [null], bookingStatusId: [null], rentalType: [0], checkInTime: [null], checkOutTime: [null],
      isHold: [false], holdUntil: [null], autoMoveToMain: [false], isBreakfast: [false], isVisitors: [false], bookingName: [''], onlineCode: [''], note: [''],
    });
  }

  /** Khởi tạo hộp: dựng nhãn ô, nạp ngữ cảnh (ngày hệ thống, giờ chuẩn, CF-10, thanh toán) rồi điền khung ngày mặc định và một dòng loại phòng. */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of Object.keys(this.form.controls)) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `reservation.form.${name}`;
    }

    for (const name of ['checkInTime', 'checkOutTime', 'rentalType']) {
      this.subscriptions.push(this.form.get(name)!.valueChanges.subscribe(() => this.onStayChanged()));
    }

    this.rentalOptions[0].name = this.translate.instant('reservation.rental.day');
    this.rentalOptions[1].name = this.translate.instant('reservation.rental.hour');
    this.loadContext();
  }

  /** Đánh dấu hộp đã huỷ để lượt nạp / lệnh đang bay không ghi đè (lessons #25). */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.subscriptions.forEach((x) => x.unsubscribe());
  }

  /** Đổi khách sạn / tài khoản giữa chừng: ngữ cảnh cũ không còn đúng ⇒ đóng hộp. */
  protected override onContextChanged(): void {
    this.close();
  }

  /** Nạp ngữ cảnh form; chưa có ngày hệ thống ⇒ khoá lưu (NO_SYSTEM_DATE). */
  loadContext(): void {
    this.loading = true;
    const turn = this.roleContext.currentDepartment;
    this.service.formContext().subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const outcome = this.responseAdapter.mutation(res);
        this.context = outcome.ok ? this.responseAdapter.payload<ReservationFormContextDTO>(res) : null;
        if (!this.context) {
          this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('reservation.create.noContext') };
        } else if (this.context.systemDate) {
          const stay = defaultStay(this.context.systemDate, this.context.checkInTimeStandard, this.context.checkOutTimeStandard);
          this.form.patchValue({ checkInTime: stampToDate(stay.checkIn), checkOutTime: stampToDate(stay.checkOut) }, { emitEvent: false });
          if (this.lines.length === 0) this.addLine();
          this.refreshStock();
        }
        this.loading = false;
        this.cdr.markForCheck();
      },
      error: () => { this.loading = false; this.cdr.markForCheck(); },
    });
  }

  /** Giá trị hiện tại của một ô datetime ở dạng chuỗi so sánh được. */
  stamp(name: string): string | null { return toStamp(this.form.get(name)?.value); }

  /** Nạp lại Tồn mọi loại phòng cho khoảng ngày của đơn (nút Làm mới — Tồn đổi liên tục, R-06-02-7). */
  refreshStock(): void {
    const range = this.stayRange();
    if (!range) return;
    const turn = this.roleContext.currentDepartment;
    const seq = ++this.stockSeq;
    this.service.availability({ from: range.from.slice(0, 10), to: range.to.slice(0, 10) }).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || seq !== this.stockSeq) return;
        this.stocks = this.responseAdapter.payload<ReservationAvailabilityDTO[]>(res) ?? [];
        this.typeOptions = this.stocks.map((s) => ({ id: s.roomTypeId, name: s.roomTypeName ?? String(s.roomTypeId) }));
        for (const line of this.lines) this.applyStock(line);
        this.cdr.markForCheck();
      },
    });
  }

  /** Khoảng ngày bao mọi dòng (dòng có ngày riêng mở rộng khoảng) để Tồn phủ đủ các đêm cần. */
  private stayRange(): { from: string; to: string } | null {
    let from = this.stamp('checkInTime');
    let to = this.stamp('checkOutTime');
    if (!from || !to) return null;
    for (const line of this.lines) {
      const a = toStamp(line.form.get('checkInTime')?.value);
      const b = toStamp(line.form.get('checkOutTime')?.value);
      if (a && a < from) from = a;
      if (b && b > to) to = b;
    }

    return { from, to };
  }

  /** Đổi ngày nhận / trả hoặc hình thức thuê ⇒ nạp lại Tồn và giá mọi dòng (Tồn, giá phụ thuộc khoảng ngày và hình thức thuê). */
  private onStayChanged(): void {
    this.refreshStock();
    for (const line of this.lines) this.refreshQuote(line);
  }

  /** Gắn kết quả Tồn của loại phòng đang chọn vào dòng (không có loại phòng ⇒ bỏ Tồn). */
  private applyStock(line: CreateLineVm): void {
    const id = Number(line.form.get('roomTypeId')?.value);
    line.stock = this.stocks.find((s) => s.roomTypeId === id) ?? null;
  }

  /** Thêm một dòng loại phòng (ngày nhận / trả để trống = theo đơn). */
  addLine(): void {
    const form = this.fb.group({
      roomTypeId: [null], count: [1], adults: [null], checkInTime: [null], checkOutTime: [null], useManualPrice: [false], manualPrice: [null], manualPriceReason: [''],
    });
    const options = this.appCommon.getAllControlOptions(form, this.modulePrefix);
    for (const name of Object.keys(form.controls)) if (options[name]) options[name].label = `reservation.form.line.${name}`;
    for (const name of ['checkInTime', 'checkOutTime']) form.get(name)!.valueChanges.subscribe(() => { this.refreshStock(); this.refreshQuote(vm); });
    const vm: CreateLineVm = { form, options, stock: null, nights: [], quoteMissing: null, quoteSeq: 0 };
    this.lines.push(vm);
    this.cdr.markForCheck();
  }

  /** Bỏ một dòng loại phòng. */
  removeLine(index: number): void {
    this.lines.splice(index, 1);
    this.cdr.markForCheck();
  }

  /** Chọn loại phòng của một dòng ⇒ hiện Tồn và tra giá tham khảo (VW-08, MỘT lần mỗi dòng). */
  onRoomTypeChanged(line: CreateLineVm): void {
    this.applyStock(line);
    this.refreshQuote(line);
  }

  /** Tra giá từng đêm (thuê ngày) hoặc kiểm bảng giá giờ cho dòng; thiếu ⇒ câu thiếu giá, chặn lưu ở máy chủ nếu không có giá nhập tay. */
  refreshQuote(line: CreateLineVm): void {
    const typeId = Number(line.form.get('roomTypeId')?.value);
    const partnerId = Number(this.form.get('partnerId')?.value);
    const from = toStamp(line.form.get('checkInTime')?.value) ?? this.stamp('checkInTime');
    const to = toStamp(line.form.get('checkOutTime')?.value) ?? this.stamp('checkOutTime');
    line.nights = [];
    line.quoteMissing = null;
    line.quoteSeq++;
    if (!typeId || !partnerId || !from || !to) return;
    const turn = this.roleContext.currentDepartment;
    const seq = ++line.quoteSeq;
    this.service.priceQuote({ roomTypeId: typeId, partnerId, rentalType: this.form.get('rentalType')?.value ?? 0, from: from.slice(0, 10), to: to.slice(0, 10) }).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false) || seq !== line.quoteSeq) return;
        const quote = this.responseAdapter.payload<ReservationPriceQuoteDTO>(res);
        line.nights = quote?.nights ?? [];
        line.quoteMissing = quote?.missingMessage ?? (quote?.missingCode ? this.translate.instant('reservation.create.priceMissing') : null);
        this.cdr.markForCheck();
      },
    });
  }

  /** Đổi đối tác ⇒ nhóm nguồn khách đổi theo ⇒ tra lại giá mọi dòng. */
  onPartnerChanged(): void {
    for (const line of this.lines) this.refreshQuote(line);
  }

  /** Tổng ước tính chưa thuế phí của một dòng (null khi còn đêm thiếu giá). */
  total(line: CreateLineVm): number | null {
    return lineTotal(line.nights, Math.max(Number(line.form.get('count')?.value) || 0, 0));
  }

  /** Cảnh báo mềm «Vượt N phòng trống» (vẫn cho lưu — R-06-02-8). */
  overbook(line: CreateLineVm): number | null {
    return line.stock ? overbookCount(Number(line.form.get('count')?.value) || 0, line.stock.available) : null;
  }

  /** Tổng số phòng-đơn của các dòng loại phòng đang nhập (R-06-02-4); dòng Count không hợp lệ tính 0. */
  get sumRooms(): number { return totalRooms(this.draft().lines); }
  /** Tổng số phòng vượt CF-10 của khách sạn (đúng bằng CF-10 vẫn tạo được) — hiện dải lỗi và khoá lưu. */
  get overLimit(): boolean { return !!this.context && this.sumRooms > this.context.maxRoomsPerReservation; }

  /** Cảnh báo mềm điện thoại ngoài 9–15 chữ số sau chuẩn hoá (không chặn). */
  get phoneWarning(): number | null { return phoneDigitWarning(this.form.get('ordererPhone')?.value); }

  /** Dữ liệu form dạng thuần để kiểm bằng `firstCreateError`. */
  private draft(): CreateDraft {
    const v = this.form.getRawValue();
    return {
      partnerId: v.partnerId, paymentId: v.paymentId, rentalType: v.rentalType, ordererFullName: v.ordererFullName, ordererPhone: v.ordererPhone, ordererEmail: v.ordererEmail,
      checkInTime: toStamp(v.checkInTime), checkOutTime: toStamp(v.checkOutTime), isHold: v.isHold === true, holdUntil: toStamp(v.holdUntil),
      lines: this.lines.map((l) => {
        const r = l.form.getRawValue();
        return { roomTypeId: r.roomTypeId, count: r.count, adults: r.adults, checkInTime: toStamp(r.checkInTime), checkOutTime: toStamp(r.checkOutTime), useManualPrice: r.useManualPrice === true, manualPrice: r.manualPrice, manualPriceReason: r.manualPriceReason };
      }),
    };
  }

  /** Lỗi đầu tiên (khoá i18n) hoặc null ⇒ nút lưu mở; hiển thị ở biểu tượng hợp lệ. */
  get errorKey(): string | null {
    if (!this.context?.systemDate) return 'noSystemDate';
    const now = toStamp(new Date()) ?? '';
    return firstCreateError(this.draft(), this.context.maxRoomsPerReservation, now);
  }

  /** Lưu theo nút đã bấm: «Đặt phòng & đóng» (open = false) hoặc «Đặt phòng & cập nhật» (open = true, mở hộp đơn vừa tạo — R-06-02-29). */
  async save(open: boolean): Promise<void> {
    if (this.errorKey !== null || this.busy || !this.hasRole(this.data.roleKey.Create)) return;
    this.busy = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    try {
      const d = this.draft();
      const lines: CreateReservationLinePayload[] = d.lines.map((l) => buildLine(l));
      const draft = buildCreatePayload({ ...this.form.getRawValue(), checkInTime: d.checkInTime, checkOutTime: d.checkOutTime, holdUntil: d.holdUntil }, lines, '');
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => this.service.createReservation({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID))) return;
      const kind = outcomeKind(sent.outcome.ok, sent.outcome.code, sent.outcome.field);
      const result = this.responseAdapter.payload<ReservationSaveResultDTO>(sent.res);
      if (kind === 'ok' || (kind === 'dup' && dupAccepted(sent.attempt, (result?.reservationId ?? 0) > 0 && !!result?.bookingReference))) {
        if (result?.warnings?.length) this.snackBar.open(result.warnings.join(' · '), undefined, { duration: 8000 });
        this.data.onCreated?.(result?.reservationId ?? 0, open);
        this.close(true);
        return;
      }
      if (kind === 'dup') {
        // ERR-DUP KHÔNG tự coi là thành công: chỉ khi đúng lần đang làm (mã do chính hộp này gửi, cùng nội dung, bản ghi trả khớp) — còn lại giữ hộp và cảnh báo (isSameDuplicate, lessons #22).
        this.topNote = { tone: 'warn', text: this.translate.instant('reservation.dupWarn') };
        return;
      }
      this.topNote = { tone: kind === 'busy' || kind === 'state' ? 'warn' : 'error', text: sent.outcome.message || this.translate.instant('reservation.create.failed') };
    } catch {
      // mất phản hồi: giữ giá trị + mã chờ (bấm lại dùng đúng mã)
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }
}
