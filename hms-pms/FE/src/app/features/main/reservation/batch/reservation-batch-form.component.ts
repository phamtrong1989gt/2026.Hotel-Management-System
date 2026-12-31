// batch/reservation-batch-form.component.ts — ĐỢT 4 (A-137) F-06-11 M1–M3 «Thao tác hàng loạt» (dialog-xl, hộp tự dựng — UI-06-11-1): Check-in · Check-out · Huỷ · NoShow · Đổi ngày trả trên phòng-đơn ĐÃ
// CHỌN, và «Thêm nhiều phòng» (bảng dòng). Ba bước trong MỘT hộp: Tham số › Xem trước (BatchPreview — không ghi, không giữ chỗ; dòng Hợp lệ / Cảnh báo / Chặn / Bỏ qua; phí huỷ từng dòng + «Áp một số
// cho mọi dòng»; khối cảnh báo gộp + «Tôi đã đọc N cảnh báo») › Kết quả (BatchRun, Thử lại, Tiếp tục). RequestId của lô sinh MỘT lần theo ý định, giữ khi bấm lại / mất phản hồi (lessons #22).
// Đổi tham số sau khi xem trước ⇒ phải xem trước lại. Đóng hộp KHÔNG dừng lô (R-06-11-40). Quyền: kiểm ở hộp đơn trước khi mở + máy chủ kiểm lại từng dòng.
// dev chốt 2026-12-03 (decisions #92, review A8): dải bước + «Đã chọn N / tối đa M · Ngày HT»; bước 1 bảng «Phòng đã chọn» (chỉ đọc, từ `rooms` — không gọi API); một nút chính theo bước; khối «Cần xác nhận» đầu bảng;
// pill mức; Lý do sửa giờ chỉ khi đã nhập giờ; Ngày trả mới ≥ ngày HT + 1; Thêm nhiều phòng: ngày mặc định theo ĐƠN, lỗi dòng trên ĐÚNG ô; lỗi lý do đỏ trên ô (không dòng xám).
// Đợt 2 UI (bản mẫu dev chốt 2026-12-09): dải bước + số đã chọn ở đầu hộp; ô tham số / lý do đứng TRƯỚC bảng; lưu trú một dòng; «Số dư» chỉ ở lô có tiền; nút chạy màu theo việc; ẩn mã lỗi kỹ thuật.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, Validators } from '@angular/forms';
import { Subscription, firstValueFrom } from 'rxjs';
import { ControlOptions } from '@core/models/app.model';
import { SharedModule } from '@ui/shared.module';
import { GSkeletonComponent } from '@ui/states';
import { formatDateTime } from '@core/utils/date.util';
import type { SimpleTableColumn } from '@ui/simple-table';
import { ReservationRoomDTO } from '../reservation.model';
import { ReservationAvailabilityDTO, ReservationFormContextDTO } from '../reservation.command.model';
import { defaultStay, statusKey } from '../reservation.util';
import { DIALOG_DAY, composeActual, timeOfStamp } from '../reservation.dialog.util';
import { TimeMarks, checkInDefaultOf, checkInPastNote, receiveMarks } from '../time-marks.util';
import { batchRunColor, previewFallbackCode, stayShortText } from '../reservation.band.util';
import { BAND_FORMAT } from '../context-band/reservation-context-band.component';
import { systemDayText } from '../reservation.detail.util';
import { owedText, statusIconName, statusToneClass } from '../reservation.list.util';
import { RESERVATION_STATUS } from '../reservation.model';
import { stampToDate, toStamp } from '../reservation.form.util';
import { standardTimes, stayStampOf } from '../reservation.create.util';
import {
  BATCH_LEVEL, BATCH_OP, BATCH_OP_KEYS, BATCH_REASON_MAX, BatchAddRoomLine, BatchOp, BatchPreviewDTO, BatchPreviewPayload, BatchPreviewRowDTO, BatchResultDTO,
} from '../reservation.batch.model';
import { BATCH_STALE_FIELDS, addRoomLineIssue, applyFeeToAll, buildPreview, dayPart, feeInputState, feeLines, feeValid, resultMatches, runBlockKey, runPayloadOf } from '../reservation.batch.util';
import { ReservationService } from '../reservation.service';
import { ReservationBatchBase, ReservationBatchData } from './reservation-batch-base';
import { ReservationBatchResultComponent } from './reservation-batch-result.component';

export interface ReservationBatchFormData extends ReservationBatchData {
  op: BatchOp;
  /** Phòng-đơn đã chọn (đã lọc theo trạng thái đầu vào của loại). */
  roomIds: number[];
  /** Bảng phòng-đơn của đơn (mã phòng / trạng thái để hiện; máy chủ đọc lại). */
  rooms: ReservationRoomDTO[];
  /** Hình thức thuê của đơn (giờ ⇒ ngày trả theo giờ). */
  rentalType: number;
}

const LINE_FIELDS = ['roomTypeId', 'quantity', 'checkInTime', 'checkOutTime', 'adults', 'childrens', 'babies', 'isBreakfast'] as const;
const PARAM_FIELDS = ['reason', 'actualCheckOutTime', 'actualCheckOutChangeReason', 'newCheckOutDate', 'feeAll', 'actualCheckInTime'] as const;
/** Ô của mỗi mã lỗi dòng Thêm nhiều phòng (lỗi đỏ trên ĐÚNG ô — A8-6). */
const LINE_ISSUE_FIELD: Record<string, string> = { type: 'roomTypeId', quantity: 'quantity', dates: 'checkInTime', past: 'checkInTime', order: 'checkOutTime', guests: 'adults' };

/** Một dòng bảng «Phòng đã chọn» (bước 1, chỉ đọc). */
interface SelectedRow { id: number; room: string; type: string; stay: string; status: number; statusText: string; guest: string }
/** Một dòng bảng Thêm nhiều phòng đã nhập (trình bày). */
interface AddLineRow { key: number; type: string; quantity: number | null; stay: string; guests: string; breakfast: string }

@Component({
  selector: 'app-reservation-batch-form',
  templateUrl: './reservation-batch-form.component.html',
  imports: [SharedModule, GSkeletonComponent, ReservationBatchResultComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationBatchFormComponent extends ReservationBatchBase implements OnInit {
  readonly LEVEL = BATCH_LEVEL;
  readonly OP = BATCH_OP;
  step: 'params' | 'preview' | 'result' = 'params';
  /** Đang nạp — chống nháy: khung xương chỉ hiện khi nạp > 250 ms, đã hiện thì giữ ≥ 300 ms (`loadGate` của ReservationWriteBase). */
  get loading(): boolean { return this.loadGate.pending; }
  /** Đặt trạng thái nạp: đi qua LoadGate (stable-load.util) — khung xương chỉ hiện khi chờ quá ~250 ms, tránh chớp khi mở hộp. Tham số: true = đang nạp. Trả về: không. */
  set loading(value: boolean) { this.loadGate.set(value); }
  /** Ba bước của dải bước (không mat-stepper — UI-06-11-1). */
  readonly stepKeys: ('params' | 'preview' | 'result')[] = ['params', 'preview', 'result'];
  /** Bảng «Phòng đã chọn» (dev chốt 2026-12-03 #5). */
  selectedRows: SelectedRow[] = [];
  readonly selectedColumns: SimpleTableColumn<SelectedRow>[] = [
    { key: 'room', label: 'reservation.room.room', width: '96px' },
    { key: 'type', label: 'reservation.room.type', ellipsis: true },
    { key: 'stay', label: 'reservation.dlg.fact.stay', width: '270px' },
    { key: 'statusText', label: 'reservation.status', width: '140px' },
    { key: 'guest', label: 'reservation.batch.colGuest', width: '200px', ellipsis: true },
  ];
  /** Bảng dòng Thêm nhiều phòng (đủ cột — A8-6). */
  lineRows: AddLineRow[] = [];
  readonly lineColumns: SimpleTableColumn<AddLineRow>[] = [
    { key: 'type', label: 'reservation.room.type', ellipsis: true },
    { key: 'quantity', label: 'reservation.batch.form.quantity', width: '88px', type: 'number' },
    { key: 'stay', label: 'reservation.dlg.fact.stay', width: '270px' },
    { key: 'guests', label: 'reservation.batch.colGuests', width: '110px' },
    { key: 'breakfast', label: 'reservation.batch.form.isBreakfast', width: '96px' },
    { key: 'remove', label: 'reservation.batch.removeLine', hideLabel: true, width: '56px' },
  ];
  /** Cột bảng xem trước: STT · Phòng · Loại · Kết quả (pill) · Chi tiết · (Số dư bill — lô có tiền) · (Phí huỷ). */
  previewColumns: SimpleTableColumn<BatchPreviewRowDTO>[] = [];
  context: ReservationFormContextDTO | null = null;
  /** Mốc giờ máy chủ của ngữ cảnh đang dùng (A-233). */
  private marks: TimeMarks | null = null;
  typeOptions: { id: number; name: string }[] = [];
  lines: BatchAddRoomLine[] = [];
  /** Khoá ổn định của từng dòng Thêm phòng (sinh lúc thêm, song song `lines`) — `[trackBy]` của bảng, không theo số thứ tự (dev 2026-12-24, S4). */
  private lineUids: number[] = [];
  private nextLineUid = 1;
  lineError: string | null = null;
  preview: BatchPreviewDTO | null = null;
  /** Thân xem trước đã gửi — lệnh Chạy gửi ĐÚNG thân này (không lấy giá trị ô sau xem trước). */
  previewPayload: BatchPreviewPayload | null = null;
  stale = false;
  acknowledged = false;
  fees: Record<number, number> = {};
  /** Dòng có ô Phí huỷ đang sai (chuỗi xấu / số sai) — khoá «Xác nhận và chạy», KHÔNG xoá phí đã nhập. */
  badFees = new Set<number>();
  /** Ô Phí huỷ theo dòng: FormGroup + ControlOptions (validator moneyInput của lõi có hiệu lực). */
  feeForm = new FormGroup<Record<string, FormControl<number | null>>>({});
  feeOptions: Record<number, ControlOptions> = {};
  private feeSubscriptions = new Subscription();

  /** Dựng form tham số + ô dòng Thêm nhiều phòng. */
  constructor(
    dialogRef: MatDialogRef<ReservationBatchFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationBatchFormData,
    injector: Injector,
  ) {
    super(injector, dialogRef, data);
    this.form = this.fb.group({
      ...Object.fromEntries(PARAM_FIELDS.map((name) => [name, [null]])),
      ...Object.fromEntries(LINE_FIELDS.map((name) => [name, [name === 'isBreakfast' ? false : null]])),
    });
  }

  /** Khởi tạo: nhãn ô; đổi tham số ⇒ bản xem trước cũ hết hiệu lực; mở lô cũ ⇒ bước Kết quả; còn lại nạp ngữ cảnh (ngày hệ thống, giờ chuẩn, CF-10). */
  ngOnInit(): void {
    this.initFormWithDto();
    for (const name of [...PARAM_FIELDS, ...LINE_FIELDS]) {
      const options = this.controlOptions?.[name];
      if (options) options.label = `reservation.batch.form.${name}`;
    }
    for (const name of BATCH_STALE_FIELDS) this.form.get(name)!.valueChanges.subscribe(() => this.markStale());   // lý do KHÔNG làm cũ xem trước (review R4 A-146)
    if (this.data.batchId) {
      this.step = 'result';
      this.loading = false;
      this.loadBatch(this.data.batchId);
      return;
    }
    this.loadContext();
  }

  /** Loại lô của hộp (do hộp đơn truyền). */
  get op(): BatchOp { return this.data.op; }

  /**
   * Tiêu đề: tên loại + số PHÒNG + mã đặt phòng (R-06-11-5; «dòng» là từ của máy — A8-10). Mở lại lô cũ: số phòng lấy từ bảng kết quả
   * (không có phòng-đơn nào được chọn). Chưa biết số (đang nạp / chưa nhập dòng nào) ⇒ không ghi «0 phòng».
   */
  get titleText(): string {
    const typed = this.op === BATCH_OP.AddRooms ? this.lines.reduce((s, l) => s + (l.quantity ?? 0), 0) : this.data.roomIds.length;
    const count = this.data.batchId ? this.result?.items.length ?? 0 : typed;
    const ref = this.data.bookingReference ?? '';
    if (!count) return `${this.opName} — ${this.translate.instant('reservation.dlg.ofBooking', { ref })}`;
    return this.translate.instant('reservation.batch.title', { op: this.opName, count, ref });
  }

  /** Tên loại lô đã dịch. */
  private get opName(): string { return this.translate.instant(`reservation.batch.op.${BATCH_OP_KEYS[this.op]}`); }

  /** Chữ badge «Ngày HT» của đầu hộp: ngữ cảnh form ⇒ bảng kết quả ⇒ ngày hộp đơn truyền (mở lại lô cũ không nạp ngữ cảnh). */
  get systemDay(): string | null {
    return systemDayText(this.context?.systemDate ?? this.result?.currentSystemDate ?? this.data.systemDate, (i) => this.translate.instant(`reservation.grid.dow.${i}`));
  }

  /** Chữ bên phải dải bước: số đã chọn / tối đa (Thêm nhiều phòng: còn thêm được bao nhiêu); chưa có ngữ cảnh / mở lại lô cũ ⇒ để trống. */
  get countLine(): string {
    if (!this.context) return '';
    if (this.op === BATCH_OP.AddRooms) return this.translate.instant('reservation.batch.addLeft', { m: this.data.rooms.length, k: this.addLeft });
    return this.translate.instant('reservation.batch.selected', { count: this.data.roomIds.length, max: this.context.maxRoomsPerReservation ?? '—' });
  }

  /** Tiêu đề thẻ tham số theo loại lô. */
  get paramsTitle(): string {
    if (this.op === BATCH_OP.CheckIn) return this.translate.instant('reservation.checkIn.actualGroup');
    if (this.op === BATCH_OP.CheckOut) return this.translate.instant('reservation.checkOut.leaveGroup');
    return this.op === BATCH_OP.ChangeCheckOutDate ? this.opName : this.translate.instant('reservation.batch.form.reason');
  }

  /** Chú thích ô Lý do chung (bắt buộc / tuỳ chọn). */
  get reasonTip(): string { return this.translate.instant(this.reasonRequired ? 'reservation.batch.reasonRequired' : 'reservation.batch.reasonNote'); }

  /** Lô Huỷ / Khách không đến (có phí huỷ). */
  get isCancelOp(): boolean { return this.op === BATCH_OP.Cancel || this.op === BATCH_OP.NoShow; }

  /** Loại lô có ô Lý do chung (Huỷ, Không đến, Check-out, Đổi ngày trả). */
  get needsReason(): boolean { return this.isCancelOp || this.op === BATCH_OP.CheckOut || this.op === BATCH_OP.ChangeCheckOutDate; }

  /** Màu nút «Chạy …» — cùng việc cùng màu với hộp một phòng. */
  get runColor(): 'danger' | 'accent' | 'primary' { return batchRunColor(this.op); }

  /** Mã máy chủ còn phải hiện ở dòng xem trước (chỉ khi dòng không có chữ nào khác). */
  fallbackCode(row: BatchPreviewRowDTO): string | null { return previewFallbackCode(row); }

  /** Lớp tông và biểu tượng pill trạng thái phòng-đơn (cùng bảng với danh sách đơn). */
  statusClass(status: number): string { return statusToneClass(status); }
  /** Biểu tượng pill trạng thái phòng-đơn. */
  statusIcon(status: number): string { return statusIconName(status) || 'help'; }

  /** Lý do chung bắt buộc: máy chủ báo ở xem trước, hoặc Huỷ / NoShow từ 2 phòng-đơn (R-06-11). */
  get reasonRequired(): boolean {
    return !!this.preview?.reasonRequired || ((this.op === BATCH_OP.Cancel || this.op === BATCH_OP.NoShow) && this.data.roomIds.length >= 2);
  }

  /** Check-out lô: đã nhập giờ rời chung ⇒ hiện «Lý do sửa giờ» CÙNG hàng (A8-7). */
  get actualSet(): boolean { return !!this.form.get('actualCheckOutTime')?.value; }

  /** Ngày của giờ thực tế chung = ngày của mốc mặc định MÁY CHỦ (#102 mục 4, A-233); chưa có mốc ⇒ rỗng (không gửi giờ — máy chủ quyết). */
  private get actualDay(): string { return this.marks?.actualDefault.slice(0, 10) ?? ''; }

  /** Ngày hệ thống dd/MM/yyyy hiện cạnh ô giờ thực tế chung (#102 mục 4). */
  get actualDayText(): string { return this.marks ? formatDateTime(this.marks.actualDefault, DIALOG_DAY) || '' : ''; }

  /** Lô có phòng thuê giờ ⇒ giờ nhận mặc định không dùng 23:59 (giữ thời lượng — R-06-05-19 (b)). */
  private get hourly(): boolean { return this.data.rentalType === 1 || this.data.rooms.some((r) => this.data.roomIds.includes(r.id) && r.rentalType === 1); }

  /** Câu nhắc đã qua nửa đêm chưa Đóng ngày (chỉ Check-in thuê ngày). */
  get clockPastNote(): boolean { return this.op === BATCH_OP.CheckIn && checkInPastNote(this.marks, this.hourly); }

  /** Giờ «HH:mm» mặc định của ô giờ nhận / trả thực tế chung (mốc máy chủ — sửa được). */
  private get nowTime(): string | null { return timeOfStamp(this.op === BATCH_OP.CheckIn ? checkInDefaultOf(this.marks, this.hourly) : this.marks?.actualDefault); }

  /** Ngày trả mới tối thiểu = ngày HT + 1 (Y8). */
  get minCheckOutDate(): Date | undefined {
    const day = dayPart(this.context?.systemDate ?? null);
    if (!day) return undefined;
    const d = new Date(day + 'T00:00:00');
    d.setDate(d.getDate() + 1);
    return d;
  }

  /** Còn thêm tối đa K phòng (CF-10 trừ số phòng-đơn hiện có và số đã nhập). */
  get addLeft(): number {
    const used = this.lines.reduce((s, l) => s + (l.quantity ?? 0), 0);
    return Math.max((this.context?.maxRoomsPerReservation ?? 100) - this.data.rooms.length - used, 0);
  }

  /** Nút «Chạy» khoá chỉ khi vướng KHÔNG thuộc ô (C4): lỗi Lý do ⇒ bấm để báo đỏ trên ô. */
  get runLocked(): boolean {
    const key = this.runBlock;
    return key !== null && key !== 'reason' && key !== 'reasonLong';
  }

  /** «Chạy n dòng» (n = số dòng chạy được của bản xem trước). */
  get runText(): string { return this.translate.instant('reservation.batch.runN', { n: this.preview?.runnableCount ?? 0 }); }

  /** Dựng bảng «Phòng đã chọn» (không gọi API — dữ liệu hộp đơn). */
  private buildSelection(): void {
    const t = (key: string, params?: Record<string, unknown>) => this.translate.instant(key, params);
    const ids = new Set(this.data.roomIds);
    this.selectedRows = this.data.rooms.filter((r) => ids.has(r.id)).map((r) => ({
      id: r.id, room: r.roomCode ?? t('reservation.dlg.unassigned'), type: r.roomTypeName ?? '—', stay: stayShortText(r, BAND_FORMAT, t),
      status: r.status, statusText: t(`reservation.statusName.${statusKey(r.status)}`), guest: r.representativeGuestName ?? '—',
    }));
  }

  /** Bảng dòng Thêm nhiều phòng (trình bày, đủ cột). */
  private buildLineRows(): void {
    const t = (key: string, params?: Record<string, unknown>) => this.translate.instant(key, params);
    this.lineRows = this.lines.map((l, i) => ({
      key: this.lineUids[i], type: this.typeName(l.roomTypeId), quantity: l.quantity,
      stay: stayShortText({ checkInTime: l.checkInTime, checkOutTime: l.checkOutTime, rentalType: this.data.rentalType }, BAND_FORMAT, t, this.stdTimes),
      guests: `${l.adults ?? 0} / ${l.childrens ?? 0} / ${l.babies ?? 0}`, breakfast: t(l.isBreakfast ? 'reservation.yes' : 'reservation.no'),
    }));
  }

  /** Cột bảng xem trước (cột Số dư chỉ ở Check-out / Huỷ / Không đến; cột Phí huỷ chỉ khi có quyền + đã gán CANCEL_FEE). */
  private buildPreviewColumns(): void {
    const cols: SimpleTableColumn<BatchPreviewRowDTO>[] = [
      { key: 'itemNo', label: 'reservation.autoAssign.colNo', width: '56px', align: 'end' },
      { key: 'roomCode', label: 'reservation.room.room', width: '80px', value: (row) => this.roomCode(row) },
      { key: 'roomTypeId', label: 'reservation.room.type', width: '128px', ellipsis: true, value: (row) => this.typeOf(row) },
      { key: 'level', label: 'reservation.batch.col.result', width: '120px' },
      { key: 'message', label: 'reservation.batch.col.message' },
    ];
    if (this.isCancelOp || this.op === BATCH_OP.CheckOut) cols.push({ key: 'balance', label: 'reservation.batch.col.balance', width: '112px', align: 'end', format: (v) => owedText(v as number | null, (key, params) => this.translate.instant(key, params)) });
    if (this.feeColumn) cols.push({ key: 'fee', label: 'reservation.batch.col.fee', width: '148px' });
    this.previewColumns = cols;
  }

  /** Tên loại phòng của dòng xem trước (bảng phòng-đơn hộp đơn; trống ⇒ «—»). */
  private typeOf(row: BatchPreviewRowDTO): string {
    return this.data.rooms.find((r) => r.id === row.reservationRoomId)?.roomTypeName ?? this.typeOptions.find((x) => x.id === row.roomTypeId)?.name ?? '—';
  }

  /** Bỏ một dòng Thêm nhiều phòng (theo khoá dòng trình bày). */
  removeLineOf(row: AddLineRow): void { this.removeLine(this.lineUids.indexOf(row.key)); }

  /** `[trackBy]` bảng «Phòng đã chọn» — theo Id phòng-đơn (dev 2026-12-24, S4). */
  readonly trackSelected = (_: number, row: SelectedRow): number => row.id;
  /** `[trackBy]` bảng dòng Thêm phòng — theo khoá sinh lúc thêm, không theo vị trí (dev 2026-12-24, S4). */
  readonly trackLine = (_: number, row: AddLineRow): number => row.key;
  /** `[trackBy]` bảng Xem trước lô — theo số thứ tự dòng của lô (ô nhập phí huỷ từng dòng; dev 2026-12-24, S4). */
  readonly trackPreview = (_: number, row: BatchPreviewRowDTO): number => row.itemNo;

  /** Hộp Huỷ / NoShow có cột phí huỷ khi khách sạn đã gán CANCEL_FEE (máy chủ trả ở xem trước). */
  get feeColumn(): boolean {
    // phí > 0 cần quyền ChargeCancelFee (OQ-M06-028, R-06-08-31) — thiếu quyền ⇒ ẩn cột phí + «Áp một số» (máy chủ cũng từ chối)
    return (this.op === BATCH_OP.Cancel || this.op === BATCH_OP.NoShow) && !!this.preview?.hasCancelFeeBinding && this.hasRole(this.data.roleKey?.ChargeCancelFee);
  }

  /** Lý do khoá nút Xác nhận và chạy (null = mở). */
  get runBlock(): string | null {
    const key = runBlockKey(this.preview, this.stale, this.acknowledged, this.form.get('reason')?.value, this.busy);
    return key ?? (this.badFees.size > 0 ? 'fee' : null);
  }

  /** Mã phòng của phòng-đơn (bảng hộp đơn) để hiện ở bảng xem trước khi máy chủ chưa trả. */
  roomCode(row: BatchPreviewRowDTO): string {
    return row.roomCode ?? this.data.rooms.find((r) => r.id === row.reservationRoomId)?.roomCode ?? '—';
  }

  /** Tham số đổi sau khi xem trước ⇒ bản xem trước hết hiệu lực, phải xem trước lại. */
  private markStale(): void {
    if (this.preview && this.step === 'preview') this.stale = true;
  }

  /** Ngữ cảnh: ngày hệ thống, giờ chuẩn, CF-10; Thêm nhiều phòng ⇒ thêm Tồn / danh sách loại phòng (GetAvailability). */
  private loadContext(): void {
    if (this.hotelChanged) return;   // chốt 1 A-146: khách sạn đã đổi sau khi mở hộp ⇒ không nạp dữ liệu khách sạn mới vào hộp cũ
    this.loading = true;
    const turn = this.turn;
    this.service.formContext().subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        this.context = this.responseAdapter.payload<ReservationFormContextDTO>(res);
        this.marks = receiveMarks(this.context?.timeMarks);
        if (this.op === BATCH_OP.AddRooms && this.context?.systemDate) {
          const stay = this.orderStay(defaultStay(this.context.systemDate, this.context.checkInTimeStandard, this.context.checkOutTimeStandard));
          const first = this.data.rooms.find((r) => r.status === RESERVATION_STATUS.Booked || r.status === RESERVATION_STATUS.Checkin);
          this.form.patchValue({ checkInTime: stampToDate(stay.checkIn), checkOutTime: stampToDate(stay.checkOut), quantity: 1, adults: first?.adults ?? null, childrens: 0, babies: 0 }, { emitEvent: false });
          this.loadTypes(stay.checkIn, stay.checkOut);
        }
        if (this.op === BATCH_OP.CheckIn || this.op === BATCH_OP.CheckOut) {
          // dev chốt 2026-12-04 (decisions #101): giờ thực tế chung mặc định = giờ hiện tại, sửa được; bước Xem trước là bước xác nhận
          this.form.patchValue({ [this.op === BATCH_OP.CheckIn ? 'actualCheckInTime' : 'actualCheckOutTime']: this.nowTime }, { emitEvent: false });
        }
        this.buildSelection();
        this.loading = false;
        this.cdr.markForCheck();
      },
      error: () => { this.loading = false; this.topNote = { tone: 'error', text: this.translate.instant('reservation.batch.loadError') }; this.cdr.markForCheck(); },
    });
  }

  /**
   * Ngày mặc định Thêm nhiều phòng THEO ĐƠN (F-06-11 M2 — A8-6) [AI-PROPOSED]: nhận = sớm nhất, trả = muộn nhất của các phòng-đơn Đã đặt / Đang ở; nhận đã qua ngày HT ⇒ giữ mặc định ngày HT.
   */
  private orderStay(fallback: { checkIn: string; checkOut: string }): { checkIn: string; checkOut: string } {
    const live = this.data.rooms.filter((r) => r.status === RESERVATION_STATUS.Booked || r.status === RESERVATION_STATUS.Checkin);
    if (live.length === 0) return fallback;
    const checkIn = live.map((r) => String(r.checkInTime).slice(0, 16)).sort()[0];
    const checkOut = live.map((r) => String(r.checkOutTime).slice(0, 16)).sort().at(-1)!;
    return checkIn.slice(0, 10) < fallback.checkIn.slice(0, 10) || checkOut <= checkIn ? fallback : { checkIn, checkOut };
  }

  /** Nạp danh sách loại phòng (Tồn theo khoảng ngày — GetAvailability) cho ô Loại phòng của bảng Thêm nhiều phòng. */
  private loadTypes(from: string, to: string): void {
    const turn = this.turn;
    this.service.availability({ from: from.slice(0, 10), to: to.slice(0, 10) }).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        const stocks = this.responseAdapter.payload<ReservationAvailabilityDTO[]>(res) ?? [];
        this.typeOptions = stocks.map((s) => ({ id: s.roomTypeId, name: s.roomTypeName ?? String(s.roomTypeId) }));
        this.cdr.markForCheck();
      },
    });
  }

  /** Giờ nhận / trả CHUẨN của khách sạn (CF-07 — ngữ cảnh form; thiếu ⇒ 14:00 / 12:00) cho dòng thuê ngày. */
  private get stdTimes(): { timeIn: string; timeOut: string } { return standardTimes(this.context?.checkInTimeStandard, this.context?.checkOutTimeStandard); }

  /** Chú thích ô Nhận / Trả của lô Thêm phòng khi đơn thuê NGÀY: giờ MẶC ĐỊNH theo cấu hình khách sạn, chọn tay được (decisions #103 — thay #98); thuê giờ ⇒ không chú thích. */
  get dayTimeHint(): string { return this.data.rentalType === 1 ? '' : this.translate.instant('reservation.batch.dayTimeHint'); }

  /** Thêm MỘT dòng vào bảng Thêm nhiều phòng (kiểm ô R-06-11-19; tổng số lượng ≤ CF-10 trừ số phòng-đơn hiện có — R-06-11-20). */
  addLine(): void {
    const v = this.form.getRawValue() as Record<string, unknown>;
    const line: BatchAddRoomLine = {
      roomTypeId: Number(v['roomTypeId']) || null, quantity: v['quantity'] === null ? null : Number(v['quantity']),
      // Thuê NGÀY: GIỮ giờ người dùng chọn (mặc định giờ chuẩn của ô); mốc chỉ có ngày ⇒ giờ chuẩn (decisions #103 — thay #98; khớp máy chủ StayStamp).
      checkInTime: stayStampOf(this.data.rentalType, toStamp(v['checkInTime']), this.stdTimes.timeIn), checkOutTime: stayStampOf(this.data.rentalType, toStamp(v['checkOutTime']), this.stdTimes.timeOut),
      adults: v['adults'] === null || v['adults'] === '' ? null : Number(v['adults']), childrens: v['childrens'] === null ? null : Number(v['childrens']),
      babies: v['babies'] === null ? null : Number(v['babies']), isBreakfast: v['isBreakfast'] === true,
    };
    const used = this.lines.reduce((s, l) => s + (l.quantity ?? 0), 0);
    const left = (this.context?.maxRoomsPerReservation ?? 100) - this.data.rooms.length - used;
    const issue = addRoomLineIssue(line, left, dayPart(this.context?.systemDate ?? null), this.data.rentalType === 1);
    this.lineError = issue ? this.translate.instant(`reservation.batch.lineErr.${issue}`, { left: Math.max(left, 0) }) : null;
    if (issue) {
      // lỗi đỏ trên ĐÚNG ô (A8-6): validator «một lần» gắn lỗi mang câu, gỡ khi người dùng sửa ô
      const control = this.form.get(LINE_ISSUE_FIELD[issue] ?? 'roomTypeId')!;
      const lineIssue = { messageKey: `reservation.batch.lineErr.${issue}`, params: { left: Math.max(left, 0) } };
      control.setValidators((c: AbstractControl) => (c.pristine ? { lineIssue } : null));
      control.markAsPristine();
      control.updateValueAndValidity({ emitEvent: false });
      control.markAsTouched();
      return;
    }
    for (const name of Object.values(LINE_ISSUE_FIELD)) { const c = this.form.get(name)!; c.clearValidators(); c.updateValueAndValidity({ emitEvent: false }); }
    this.lines = [...this.lines, line];
    this.lineUids = [...this.lineUids, this.nextLineUid++];
    this.buildLineRows();
    this.markStale();
  }

  /** Bỏ một dòng khỏi bảng Thêm nhiều phòng. */
  removeLine(index: number): void {
    if (index < 0) return;
    this.lines = this.lines.filter((_, i) => i !== index);
    this.lineUids = this.lineUids.filter((_, i) => i !== index);
    this.buildLineRows();
    this.markStale();
  }

  /** Tên loại phòng của dòng. */
  typeName(id: number | null): string { return this.typeOptions.find((t) => t.id === id)?.name ?? String(id ?? '—'); }

  /** Xem trước (không ghi): thân lệnh đủ trường; dòng + khối cảnh báo gộp; bỏ tích «đã đọc». */
  async runPreview(): Promise<void> {
    if (this.hotelChanged) return;   // chốt 1 A-146: khách sạn đã đổi sau khi mở hộp ⇒ không nạp dữ liệu khách sạn mới vào hộp cũ
    if (this.busy) return;
    const v = this.form.getRawValue() as Record<string, unknown>;
    const payload = buildPreview(this.data.reservationId, this.op, {
      reservationRoomIds: this.data.roomIds, addRoomLines: this.lines, newCheckOutDate: toStamp(v['newCheckOutDate']) ?? (v['newCheckOutDate'] as string | null),
      actualCheckOutTime: composeActual(this.actualDay, v['actualCheckOutTime']), actualCheckOutChangeReason: v['actualCheckOutChangeReason'], reason: v['reason'], fees: this.fees,
      actualCheckInTime: composeActual(this.actualDay, v['actualCheckInTime']),   // decisions #101: giờ thực tế chung (ngày hôm nay + giờ ở ô)
    });
    this.busy = true;
    this.topNote = null;
    const turn = this.turn;
    try {
      const res = await firstValueFrom(this.service.batchPreview(payload));
      if (this.readStopped(turn)) return;
      const outcome = this.responseAdapter.mutation(res);
      const dto = outcome.ok ? this.responseAdapter.payload<BatchPreviewDTO>(res) : null;
      if (!dto) {
        this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('reservation.batch.previewFailed') };
        return;
      }
      this.preview = dto;
      this.previewPayload = payload;
      this.stale = false;
      this.acknowledged = false;
      this.step = 'preview';
      this.buildFeeControls();
      this.buildPreviewColumns();
      const reason = this.form.get('reason')!;
      reason.setValidators(this.reasonRequired ? [Validators.required, Validators.maxLength(BATCH_REASON_MAX)] : [Validators.maxLength(BATCH_REASON_MAX)]);
      reason.updateValueAndValidity({ emitEvent: false });
      // dấu * theo Validators.required vừa đổi: dựng LẠI controlOptions của ô từ validator (FORM-REQ-03 / -04 — decisions #106 mục 6) rồi gắn lại nhãn của hộp lô
      this.updateControlOptionsValueByName('reason');
      const reasonOptions = this.controlOptions?.['reason'];
      if (reasonOptions) reasonOptions.label = 'reservation.batch.form.reason';
    } catch {
      this.topNote = { tone: 'warn', text: this.translate.instant('reservation.lost') };
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }

  /**
   * Dựng ô Phí huỷ cho các dòng chạy được: MỖI ô là FormControl trong `feeForm` + ControlOptions để validator `moneyInput` của ô tiền lõi CÓ HIỆU LỰC
   * (ct-money ở [ngModel] KHÔNG chuyển NG_VALIDATORS — lỗi giống #39, cách sửa như features/main/stock-count/form). Mỗi lần gõ đi qua feeInputState.
   */
  private buildFeeControls(): void {
    this.feeSubscriptions.unsubscribe();
    this.feeSubscriptions = new Subscription();
    this.badFees.clear();
    const controls: Record<string, FormControl<number | null>> = {};
    const options: Record<number, ControlOptions> = {};
    if (this.feeColumn) {
      for (const row of this.preview?.rows ?? []) {
        const id = row.reservationRoomId;
        if (!id || (row.level !== BATCH_LEVEL.Valid && row.level !== BATCH_LEVEL.Warning)) continue;
        const control = new FormControl<number | null>(this.fees[id] ?? null,
          [(c: AbstractControl): ValidationErrors | null => (c.value === null || feeValid(c.value) ? null : { feeInvalid: { messageKey: 'reservation.batch.block.fee' } })]);
        controls['f' + id] = control;
        this.feeSubscriptions.add(control.valueChanges.subscribe(() => this.onFeeInput(id, control)));
      }
    }
    this.feeForm = new FormGroup(controls);
    for (const key of Object.keys(controls)) options[Number(key.slice(1))] = new ControlOptions({ form: this.feeForm, key, min: 0 });
    this.feeOptions = options;
  }

  /** Một lần gõ ô Phí huỷ: chuỗi xấu / số sai ⇒ đánh dấu sai, GIỮ phí đã nhập trước (không xoá) và khoá «Xác nhận và chạy»; trống ⇒ bỏ phí dòng; đúng ⇒ ghi phí. */
  private onFeeInput(reservationRoomId: number, control: AbstractControl): void {
    const state = feeInputState(control.value, control.errors);
    if (state.kind === 'bad') {
      this.badFees.add(reservationRoomId);
    } else {
      this.badFees.delete(reservationRoomId);
      const next = { ...this.fees };
      if (state.kind === 'ok') next[reservationRoomId] = state.value as number; else delete next[reservationRoomId];
      this.fees = next;
    }
    this.cdr.markForCheck();
  }

  /** «Áp một số cho mọi dòng» (R-06-11-15): ô chung đang sai (moneyInput) ⇒ không áp; đúng ⇒ ghi vào mọi ô dòng chạy được. */
  applyFeeAll(): void {
    const control = this.form.get('feeAll');
    const state = feeInputState(control?.value, control?.errors);
    if (state.kind !== 'ok') return;
    this.fees = applyFeeToAll(this.preview, state.value as number, this.fees);
    for (const [key, c] of Object.entries(this.feeForm.controls)) c.setValue(this.fees[Number(key.slice(1))] ?? null, { emitEvent: false });
    this.badFees.clear();
    this.cdr.markForCheck();
  }

  /** Xác nhận MỘT lần và chạy: thân đã xem trước + phí đang nhập (máy chủ kiểm lại phí / quyền) + đã xác nhận cảnh báo + RequestId của ý định; thành công ⇒ bước Kết quả, hộp đơn nạp lại. */
  async run(): Promise<void> {
    const payload = this.previewPayload;
    if (this.runBlock === 'reason' || this.runBlock === 'reasonLong') { this.form.get('reason')!.markAsTouched(); this.cdr.markForCheck(); return; }   // lỗi đỏ trên ô Lý do (C4)
    if (!payload || this.runBlock !== null) return;
    const draft = runPayloadOf(payload, this.form.get('reason')?.value, this.feeColumn ? feeLines(this.fees) : [], this.acknowledged, '');
    const scope = `batch:${this.data.reservationId}:${this.op}`;
    const sent = await this.write<BatchResultDTO>(this.intentOf(scope), draft, (requestId) => this.service.batchRun({ ...draft, requestId }),
      (saved) => resultMatches(saved, this.op, this.data.reservationId), 'reservation.batch.runFailed');
    if (sent.done && sent.saved) {
      this.result = sent.saved;
      this.step = 'result';
      this.data.onChanged?.();
    } else if (sent.saved?.resultCode === 'CONFIRM_REQUIRED') {
      await this.runPreview();
    }
    this.cdr.markForCheck();
  }

  /** Về bước Tham số (sửa tham số rồi xem trước lại). */
  back(): void {
    this.step = 'params';
    this.cdr.markForCheck();
  }

  /** Mở lại bảng kết quả mới nhất của lô (đóng hộp không dừng lô — R-06-11-40). */
  refreshResult(): void {
    if (this.hotelChanged) return;   // chốt 1 A-146: khách sạn đã đổi sau khi mở hộp ⇒ không nạp dữ liệu khách sạn mới vào hộp cũ
    const id = this.result?.batchIds[0];
    if (id) this.loadBatch(id);
  }

  /** Ép kiểu để template đọc tổng dòng xem trước theo mức. */
  countOf(level: number): number { return this.preview?.rows.filter((r) => r.level === level).length ?? 0; }
}
