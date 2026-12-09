// parts/rsv-batch-box.component.ts — HỘP «Thao tác hàng loạt» (F-06-11, dialog-xl): Tham số → Xem trước → Kết quả. Khung = màn thật `main/reservation/batch`; bảng kết quả = component THẬT `app-reservation-batch-result`.
// ĐỔI: dải bước + «Đã chọn / tối đa» lên đầu hộp (hết xuống dòng) · ô tham số / lý do đứng TRƯỚC bảng (đoàn đông vẫn thấy ô bắt buộc) · cột «Lưu trú» chỉ ghi ngày (một dòng) · cột «Số dư» chỉ ở lô có tiền.
import { ChangeDetectionStrategy, Component, ElementRef, OnInit, inject } from '@angular/core';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { ControlOptions } from '@core/models/app.model';
import { notBlank, requiredWithMessage } from '@core/utils/field-validators.util';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BATCH_LEVEL, BATCH_OP, BATCH_OP_KEYS, BATCH_STATUS } from '../../../main/reservation/reservation.batch.model';
import type { BatchOp, BatchPreviewDTO, BatchPreviewRowDTO, BatchResultDTO } from '../../../main/reservation/reservation.batch.model';
import { ReservationBatchResultComponent } from '../../../main/reservation/batch/reservation-batch-result.component';
import { RESERVATION_STATUS_PILL, statusIconName, statusToneClass } from '../../../main/reservation/reservation.list.util';
import { ADD_ROOM_TYPES, BOOKING_REF, batchCase, batchPreview, batchResult } from '../reservation-ops.sample-data';
import type { BatchCase, BatchRoom } from '../reservation-ops.sample-data';
import { SYSTEM_DATE, addDays } from '../reservation.sample-data';
import { RsvOpBase } from './rsv-op.base';
import { RsvSampleBarComponent } from './rsv-sample-bar.component';

interface AddLine { no: number; type: string; quantity: number; stay: string; guests: string; breakfast: string }
const date = (iso: string, hour: number): Date => new Date(+iso.slice(0, 4), +iso.slice(5, 7) - 1, +iso.slice(8, 10), hour, 0);

@Component({
  selector: 'app-rsv-batch-box',
  standalone: true,
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, ReservationBatchResultComponent, RsvSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './rsv-batch-box.component.html',
})
export class RsvBatchBoxComponent extends RsvOpBase implements OnInit {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  readonly OP = BATCH_OP;
  readonly LEVEL = BATCH_LEVEL;
  readonly stepKeys = ['params', 'preview', 'result'] as const;
  readonly roomTypes = ADD_ROOM_TYPES;
  c!: BatchCase;
  op!: BatchOp;
  step: 'params' | 'preview' | 'result' = 'params';
  preview: BatchPreviewDTO | null = null;
  result: BatchResultDTO | null = null;
  acknowledged = false;
  lines: AddLine[] = [];
  form!: FormGroup;
  options: Record<string, ControlOptions> = {};
  feeForm = new FormGroup<Record<string, FormControl<number | null>>>({});
  feeOptions: Record<number, ControlOptions> = {};
  previewColumns: SimpleTableColumn<BatchPreviewRowDTO>[] = [];
  readonly selectedColumns: SimpleTableColumn<BatchRoom>[] = [
    { key: 'room', label: 'reservation.room.room', width: '96px', value: (r) => r.room || this.t('reservation.dlg.unassigned') },
    { key: 'type', label: 'reservation.room.type', ellipsis: true },
    { key: 'stay', label: 'reservation.dlg.fact.stay', width: '270px', value: (r) => this.stayShort(r.stay.checkInTime, r.stay.checkOutTime, r.stay.nights) },
    { key: 'status', label: 'reservation.status', width: '140px' },
    { key: 'guest', label: 'reservation.batch.colGuest', width: '200px', ellipsis: true, value: (r) => r.guest || '—' },
  ];
  readonly lineColumns: SimpleTableColumn<AddLine>[] = [
    { key: 'type', label: 'reservation.room.type', ellipsis: true },
    { key: 'quantity', label: 'reservation.batch.form.quantity', width: '88px', align: 'end' },
    { key: 'stay', label: 'reservation.dlg.fact.stay', width: '270px' },
    { key: 'guests', label: 'reservation.batch.colGuests', width: '110px' },
    { key: 'breakfast', label: 'reservation.batch.form.isBreakfast', width: '96px' },
    { key: 'remove', label: 'reservation.batch.removeLine', hideLabel: true, width: '56px' },
  ];

  ngOnInit(): void {
    this.c = batchCase(this.data.state, this.data.picked, this.data.op);
    this.op = this.c.op;
    this.step = this.c.step;
    this.result = this.c.result;
    const money = this.isMoney;
    const reasonNeeded = money && this.c.rooms.length > 1;
    this.form = this.fb.group({
      actualCheckInTime: ['14:10', this.op === BATCH_OP.CheckIn ? [Validators.required, requiredWithMessage('reservation.checkIn.err.actual.required')] : []],
      actualCheckOutTime: ['11:35', this.op === BATCH_OP.CheckOut ? [Validators.required, requiredWithMessage('reservation.checkOut.err.actual.required')] : []],
      newCheckOutDate: [null as Date | null, this.op === BATCH_OP.ChangeCheckOutDate ? [Validators.required] : []],
      reason: ['', reasonNeeded ? [Validators.required, notBlank, Validators.maxLength(500)] : [Validators.maxLength(500)]],
      feeAll: [null as number | null],
      roomTypeId: [null as number | null], quantity: [1], checkInTime: [date(SYSTEM_DATE, 14)], checkOutTime: [date(addDays(SYSTEM_DATE, 3), 12)],
      adults: [2], childrens: [0], babies: [0], isBreakfast: [false],
    });
    this.options = this.appCommon.getAllControlOptions(this.form, 'reservation.batch.form');
    if (this.op === BATCH_OP.AddRooms) this.lines = [this.line(1, 'Standard đôi', 3, 2, true)];
    if (this.step === 'preview') this.setPreview(this.c.preview!);
  }

  get isMoney(): boolean { return this.op === BATCH_OP.Cancel || this.op === BATCH_OP.NoShow; }
  get needsReason(): boolean { return this.isMoney || this.op === BATCH_OP.CheckOut || this.op === BATCH_OP.ChangeCheckOutDate; }
  get hasParams(): boolean { return this.op !== BATCH_OP.AddRooms; }
  get opName(): string { return this.t(`reservation.batch.op.${BATCH_OP_KEYS[this.op]}`); }
  get title(): string {
    return this.op === BATCH_OP.AddRooms ? `${this.opName} — ${this.t('reservation.dlg.ofBooking', { ref: BOOKING_REF })}` : this.t('reservation.batch.title', { op: this.opName, count: this.c.rooms.length, ref: BOOKING_REF });
  }
  get countLine(): string {
    return this.op === BATCH_OP.AddRooms ? this.t('reservation.batch.addLeft', { m: this.c.roomCount, k: this.c.maxBatch - this.c.roomCount }) : this.t('reservation.batch.selected', { count: this.c.rooms.length, max: this.c.maxBatch });
  }
  get paramsTitle(): string {
    if (this.op === BATCH_OP.CheckIn) return this.t('reservation.checkIn.actualGroup');
    if (this.op === BATCH_OP.CheckOut) return this.t('reservation.checkOut.leaveGroup');
    return this.op === BATCH_OP.ChangeCheckOutDate ? this.opName : this.t('reservation.batch.form.reason');
  }
  get minNewDate(): Date { return date(addDays(SYSTEM_DATE, 1), 0); }
  get reasonTip(): string { return this.t(this.isMoney && this.c.rooms.length > 1 ? 'reservation.batch.reasonRequired' : 'reservation.batch.reasonNote'); }
  statusText(status: number): string { const p = RESERVATION_STATUS_PILL[status]; return p ? this.t(p.textKey) : '—'; }
  statusClass(status: number): string { return statusToneClass(status); }
  statusIcon(status: number): string { return statusIconName(status) || 'help'; }
  countOf(level: number): number { return this.preview?.rows.filter((r) => r.level === level).length ?? 0; }
  get runText(): string { return this.t('reservation.batch.runN', { n: this.preview?.runnableCount ?? 0 }); }
  /** Cùng màu với hộp một phòng: Huỷ đỏ · Không đến nhấn · còn lại chính. */
  get runColor(): 'primary' | 'accent' | 'danger' { return this.op === BATCH_OP.Cancel ? 'danger' : this.op === BATCH_OP.NoShow ? 'accent' : 'primary'; }
  get runLocked(): boolean { return!this.preview?.runnableCount || (!!this.preview.warnings.length && !this.acknowledged); }
  get canRetry(): boolean { return this.result?.status === BATCH_STATUS.CompletedWithErrors; }
  get canResume(): boolean { return this.result?.status === BATCH_STATUS.StoppedByDayError; }

  private stayShort(from: string, to: string, nights: number): string { return `${this.day(from)} → ${this.day(to)}${nights > 0 ? ` · ${this.t('reservation.dlg.nights', { n: nights })}` : ''}`; }
  private line(no: number, type: string, quantity: number, adults: number, breakfast: boolean): AddLine {
    return { no, type, quantity, stay: this.stayShort(SYSTEM_DATE, addDays(SYSTEM_DATE, 3), 3), guests: `${adults} / 0 / 0`, breakfast: this.t(breakfast ? 'reservation.panel.breakfast' : 'reservation.panel.noBreakfast') };
  }
  addLine(): void {
    const type = this.roomTypes.find((t) => t.id === this.form.get('roomTypeId')!.value);
    if (!type) { this.form.get('roomTypeId')!.setErrors({ required: true }); this.form.get('roomTypeId')!.markAsTouched(); return; }
    this.lines = [...this.lines, this.line(this.lines.length + 1, type.name, this.form.get('quantity')!.value, this.form.get('adults')!.value, this.form.get('isBreakfast')!.value)];
    this.cdr.markForCheck();
  }
  removeLine(row: AddLine): void { this.lines = this.lines.filter((l) => l !== row); this.cdr.markForCheck(); }

  private setPreview(preview: BatchPreviewDTO): void {
    this.preview = preview;
    this.acknowledged = false;
    this.previewColumns = [
      { key: 'itemNo', label: 'reservation.autoAssign.colNo', width: '56px', align: 'end' },
      { key: 'roomCode', label: 'reservation.room.room', width: '80px', value: (r) => r.roomCode || this.t('reservation.dlg.unassigned') },
      { key: 'roomTypeId', label: 'reservation.room.type', width: '128px', ellipsis: true, value: (r) => this.c.rooms[r.itemNo - 1]?.type ?? '' },
      { key: 'level', label: 'reservation.batch.col.result', width: '120px' },
      { key: 'message', label: 'reservation.batch.col.message' },
      ...(this.isMoney || this.op === BATCH_OP.CheckOut ? [{ key: 'balance', label: 'reservation.batch.col.balance', width: '112px', align: 'end' as const, value: (r: BatchPreviewRowDTO) => (r.balance == null ? '' : this.signed(r.balance)) }] : []),
      ...(this.isMoney ? [{ key: 'fee', label: 'reservation.batch.col.fee', width: '148px' }] : []),
    ];
    const controls: Record<string, FormControl<number | null>> = {};
    preview.rows.filter((r) => r.level < BATCH_LEVEL.Block).forEach((r) => { controls[`f${r.reservationRoomId}`] = new FormControl<number | null>(null); });
    this.feeForm = new FormGroup(controls);
    this.feeOptions = Object.fromEntries(Object.keys(controls).map((key) => [Number(key.slice(1)), new ControlOptions({ form: this.feeForm, key, min: 0 })]));
  }
  applyFeeAll(): void {
    const v = this.form.get('feeAll')!.value;
    if (v !== null) Object.values(this.feeForm.controls).forEach((c) => c.setValue(v));
  }

  runPreview(): void {
    const field = this.op === BATCH_OP.ChangeCheckOutDate ? 'newCheckOutDate' : this.op === BATCH_OP.CheckIn ? 'actualCheckInTime' : this.op === BATCH_OP.CheckOut ? 'actualCheckOutTime' : null;
    if (field && this.form.get(field)!.invalid) { this.form.markAllAsTouched(); void focusFirstInvalid(this.host.nativeElement); return; }
    this.setPreview(batchPreview(this.op, this.c.rooms));
    this.step = 'preview';
    this.cdr.markForCheck();
  }
  run(): void {
    if (this.form.get('reason')!.invalid) { this.form.markAllAsTouched(); void focusFirstInvalid(this.host.nativeElement); return; }
    this.result = batchResult(this.op, this.c.rooms.filter((_r, i) => this.preview!.rows[i].level < BATCH_LEVEL.Block));
    this.step = 'result';
    this.cdr.markForCheck();
  }
  back(): void { this.step = 'params'; this.cdr.markForCheck(); }
}
