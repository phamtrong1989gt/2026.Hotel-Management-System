// room-charge/folio-room-charge-dialog.component.ts — M17 / M19 «Hộp tính tiền phòng» (form-dialog 2xl, hai trạng thái «Xem trước › Kết quả»; F-08-06 K14, quyền PostRoomCharge) + M18 xác nhận Commit.
// Bốn biến thể (ROOM_DAY / ROOM_HOUR / EAL_IN / EAL_OUT) mở CÙNG hộp; số tiền LUÔN do máy chủ tính (RoomChargePreview) — FE không tính thuế phí. Tập chọn giữ qua trang; «Chọn tất cả N dòng khớp bộ lọc»
// lấy TẬP CHỌN máy chủ trả. RequestId của lô theo Ý ĐỊNH (lessons #22): mất phản hồi ⇒ bấm lại dùng ĐÚNG mã (máy chủ chạy tiếp dòng chưa có kết quả / trả bảng cũ). Thử lại / Tiếp tục = mã MỚI + mã lô gốc
// + ĐỦ dòng như lần đầu (decisions #41); «Xác nhận lại» = LÔ MỚI với số tiền mới (R-08-06-19). KHÔNG tệp SCSS riêng (g-simple-table, g-note, g-status-chips có sẵn); chỉ MỘT dòng `styles` nội tuyến đặt token Material của công tắc trong dòng bảng gọn (xem chú thích ở `styles`), không ::ng-deep, không !important — lớp `pms-*` / lõi chưa có lớp tương đương.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { rangeWithMessage } from '@core/utils/field-validators.util';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import { stampToDate, toStamp } from '../../reservation/reservation.form.util';
import { TimeMarks, liveServerNow, receiveMarks } from '../../reservation/time-marks.util';
import { FOLIO_TEXT_MAX, FolioBatchResultDTO, FolioBatchRowDTO, FolioRoomChargeLinePayload, FolioRoomChargePreviewDTO, FolioRoomChargeRowDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { fieldKey, fingerprintOf, folioMoney, folioRate, mustStop, postPageOf } from '../folio.util';
import { sendWithIntent } from '../folio.intent';
import {
  BatchView, RoomChargePick, batchRoomText, batchRowTone, batchView, buildRoomChargePayload, canPickRoomCharge, checkoutTimeFor, folioWhereText, pickLines, pickOverLimit, pickSummary, picksFromSelection,
  roomChargeTimeIssue, roomChargeTimeRoom, roomCodeIndex, togglePick,
} from '../folio.dot3.util';

export interface FolioRoomChargeData extends FolioWriteData {
  /** Mã gán của biến thể (mục menu «Tiền phòng hệ thống»). */
  bindingCode: string;
  /** Mở từ nút đầu trang Folio «Tính tiền phòng toàn khách sạn»: tính cho MỌI phòng đang ở của khách sạn, không gắn đơn (`reservationId` bỏ qua). Mở từ Folio thì vắng — chỉ trong đơn. */
  hotelWide?: boolean;
}

@Component({
  selector: 'app-folio-room-charge-dialog',
  templateUrl: './folio-room-charge-dialog.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent],
  // Công tắc trong dòng bảng gọn: bỏ vùng chạm 48px, nếu không dòng thấp làm thân hộp cuộn thừa.
  styleUrl: './folio-room-charge-dialog.component.scss',
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioRoomChargeDialogComponent extends FolioWriteBase implements OnInit {
  mode: 'preview' | 'result' = 'preview';
  preview: FolioRoomChargePreviewDTO | null = null;
  /** Mốc giờ máy chủ của bản xem trước gần nhất (A-233). */
  private marks: TimeMarks | null = null;
  previewState: 'loading' | 'ready' | 'error' = 'loading';
  rowFilter = '';
  pageIndex = 1;
  readonly pageSize = 50;
  picks = new Map<number, RoomChargePick>();
  /** Phòng-đơn được thu hẹp bằng nút «Nhập giờ ra» trên dòng thiếu giờ; null = cả phạm vi (R-08-06-10). */
  scopeRoomId: number | null = null;
  /** Phòng-đơn đang có ô «Giờ ra»; null = ẩn ô. */
  timeRoomId: number | null = null;
  result: FolioBatchResultDTO | null = null;
  view: BatchView = batchView(null);
  readonly noRows: FolioBatchRowDTO[] = [];
  /** Số phòng của từng phòng-đơn đã thấy ở các lần xem trước (cột «Phòng» của bảng kết quả, cột «Folio» của bảng xem trước) — giữ qua các trang. */
  private readonly roomCodes = new Map<number, string | null>();
  /** Khoá theo dõi dòng: phòng-đơn (công tắc chọn dòng đi theo phòng, không theo chỉ số khi đổi trang 50 / đổi lọc). */
  readonly trackRoom = (_index: number, row: FolioRoomChargeRowDTO): number => row.reservationRoomId;
  readonly trackBatchRow = (_index: number, row: FolioBatchRowDTO): string => `${row.batchNo}|${row.itemNo}`;
  previewColumns: SimpleTableColumn<FolioRoomChargeRowDTO>[] = [
    { key: 'pick', label: 'folio.roomCharge.col.pick', hideLabel: true, width: '5rem' },
    { key: 'roomCode', label: 'folio.roomCharge.col.room' },
    { key: 'folio', label: 'folio.roomCharge.col.folio', value: (row) => folioWhereText(row.folioReservationRoomId, this.roomCodes, (key, params) => this.translate.instant(key, params)) },
    { key: 'inOut', label: 'folio.roomCharge.col.inOut' },
    { key: 'price', label: 'folio.roomCharge.col.price', type: 'number', format: (v) => folioMoney(v as number) },
    { key: 'totalFirstTax', label: 'folio.col.totalFirstTax', type: 'number', format: (v) => folioMoney(v as number) },
    { key: 'totalService', label: 'folio.col.totalService', type: 'number', format: (v, row) => (row.total === null || row.total === undefined ? null : folioMoney(v as number)) },
    { key: 'totalTax', label: 'folio.col.totalTax', type: 'number', format: (v, row) => (row.total === null || row.total === undefined ? null : folioMoney(v as number)) },
    { key: 'total', label: 'folio.roomCharge.col.total', type: 'number' },
    { key: 'status', label: 'folio.roomCharge.col.status' },
  ];
  readonly resultColumns: SimpleTableColumn<FolioBatchRowDTO>[] = [
    { key: 'roomCode', label: 'folio.roomCharge.col.room', value: (row) => batchRoomText(row, this.roomCodes) },
    { key: 'total', label: 'folio.roomCharge.col.total', type: 'number', format: (v) => folioMoney(v as number) },
    { key: 'result', label: 'folio.batch.col.result' },
    { key: 'message', label: 'folio.batch.col.message' },
  ];
  /** Dòng của lần xác nhận gần nhất — Thử lại / Tiếp tục gửi lại ĐÚNG các dòng này. */
  private lastLines: FolioRoomChargeLinePayload[] = [];
  private lastNote: string | null = null;
  private lastPage: number | null = null;
  private lastCheckout: string | null = null;
  private previewSeq = 0;
  /** Phòng đã chọn trước khi đổi «Giờ ra» — chọn lại bằng số tiền mới. */
  private repickRoomId: number | null = null;
  private readonly destroy = inject(DestroyRef);

  /** Dựng form (Trang, Ghi chú dùng chung cho mọi dòng — R-08-06-20) và bộ giữ mã RequestIntent theo (đơn, biến thể). */
  constructor(
    dialogRef: MatDialogRef<FolioRoomChargeDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioRoomChargeData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `roomcharge:${data.reservationId}:${data.bindingCode}`);
    this.form = this.fb.group({
      page: [postPageOf(data.page), [Validators.required, rangeWithMessage(1, 99, 'folio.err.page')]],
      note: [null, [Validators.maxLength(FOLIO_TEXT_MAX)]],
      checkoutTime: [null as Date | null, (c: AbstractControl) => this.checkoutIssue(c)],
    });
  }

  /** Lỗi ô «Giờ ra» đặt NGAY trên ô (ẩn ô ⇒ không có lỗi). */
  private checkoutIssue(control: AbstractControl): ValidationErrors | null {
    if (!this.form || this.timeRoomId === null) return null;
    const row = this.preview?.rows.find((r) => r.reservationRoomId === this.timeRoomId);
    const issue = roomChargeTimeIssue(toStamp(control.value), row?.inTime ?? null, liveServerNow(this.marks) ?? '9999-12-31T23:59');   // A-233, R-08-06-10: GIỜ MÁY CHỦ + thời gian trôi, KHÔNG cắt ở cuối ngày HT (tiền giờ nhập giờ thật sau nửa đêm); chưa có mốc ⇒ máy chủ quyết
    return issue ? { checkoutTime: { messageKey: `folio.err.checkoutTime.${issue}` } } : null;
  }

  /** Gắn nhãn rồi nạp trang xem trước đầu; tính cả khách sạn thì thêm cột Đơn sau cột Phòng. */
  ngOnInit(): void {
    this.initFormWithDto();
    if (this.data.hotelWide) {
      this.previewColumns = this.previewColumns.flatMap((col) => (col.key === 'roomCode' ? [col, { key: 'bookingReference', label: 'folio.roomCharge.col.booking' }] : [col]));
    }
    this.loadState = 'ready';
    this.form.get('checkoutTime')!.valueChanges.pipe(takeUntilDestroyed(this.destroy)).subscribe(() => this.onCheckoutTimeChanged());
    this.loadPreview();
  }

  /** Đổi «Giờ ra» ⇒ xem trước lại (bản đang hiện giữ nguyên — không nháy); ô còn lỗi ⇒ chỉ bỏ chọn, không gọi máy chủ. */
  private onCheckoutTimeChanged(): void {
    const roomId = this.timeRoomId;
    if (roomId === null) return;
    if (this.picks.has(roomId)) {
      this.repickRoomId = roomId;
      const next = new Map(this.picks);
      next.delete(roomId);
      this.picks = next;
    }
    this.cdr.markForCheck();
    if (this.form.get('checkoutTime')!.invalid) return;
    this.pageIndex = 1;
    this.loadPreview();
  }

  /** Dòng thiếu giờ ra: thu hẹp vào một phòng để nhập «Giờ ra». */
  enterTime(row: FolioRoomChargeRowDTO): void {
    this.scopeRoomId = row.reservationRoomId;
    this.picks = new Map();
    this.rowFilter = '';
    this.pageIndex = 1;
    this.loadPreview();
  }

  /** Trở lại danh sách mọi phòng của phạm vi. */
  leaveRoom(): void {
    this.scopeRoomId = null;
    this.setTimeRoom(null, null);
    this.picks = new Map();
    this.pageIndex = 1;
    this.loadPreview();
  }

  /** Bật / tắt ô «Giờ ra» với mốc mặc định (không phát sự kiện đổi giá trị). */
  private setTimeRoom(roomId: number | null, defaultTime: string | null | undefined): void {
    this.timeRoomId = roomId;
    this.repickRoomId = null;
    const stamp = roomId === null ? null : toStamp(defaultTime);
    this.form.get('checkoutTime')!.setValue(stamp ? stampToDate(stamp) : null, { emitEvent: false });
  }

  /** Đơn của lần tính; `null` = cả khách sạn (R-08-06-3). */
  private get scopeId(): number | null { return this.data.hotelWide ? null : this.reservationId; }

  /** Thuế suất / phí phục vụ kiểu Việt «8,5%» (bộ định dạng có sẵn của Folio, không viết hàm mới). */
  rate(value: number | null | undefined): string { return folioRate(value ?? 0); }

  /** Tiêu đề theo biến thể (R-08-06-21; máy chủ trả). */
  get titleText(): string { return this.preview?.title || this.translate.instant('folio.roomCharge.title'); }

  /** Tóm tắt tập chọn (M18). */
  get summary(): { count: number; total: number; batches: number } { return pickSummary(this.picks, this.preview?.maxRowsPerBatch ?? 100); }

  /** Vượt trần lô (một đơn: CF-10; cả khách sạn: trần một lần xác nhận) — khoá nút sớm. */
  get overLimit(): boolean { return pickOverLimit(this.summary.count, this.preview?.maxRowsPerBatch ?? 100, !this.data.hotelWide); }

  /** Không có gì để tạo (không dòng hợp lệ, chưa chọn dòng nào): ẩn Trang / Ghi chú / tóm tắt và khoá nút tạo. */
  get nothingToCharge(): boolean { return !this.preview?.countValid && this.picks.size === 0; }

  /** Chip trạng thái dòng (đếm từ máy chủ — R-08-06-22). */
  get chips(): { key: string; label: string; count: number }[] {
    const p = this.preview;
    return [
      { key: '', label: 'folio.roomCharge.chip.all', count: p?.countAll ?? 0 },
      { key: 'HOP_LE', label: 'folio.roomCharge.chip.valid', count: p?.countValid ?? 0 },
      { key: 'LOI', label: 'folio.roomCharge.chip.error', count: (p?.countError ?? 0) + (p?.countViewOnly ?? 0) },
      { key: 'TRUNG', label: 'folio.roomCharge.chip.duplicate', count: p?.countDuplicate ?? 0 },
    ];
  }

  /** Dòng chọn được (hợp lệ, có số tiền). */
  canPick(row: FolioRoomChargeRowDTO): boolean { return canPickRoomCharge(row); }

  /** Dòng đang nằm trong tập chọn. */
  isPicked(row: FolioRoomChargeRowDTO): boolean { return this.picks.has(row.reservationRoomId); }

  /** Đảo chọn một dòng. */
  toggle(row: FolioRoomChargeRowDTO): void {
    this.picks = togglePick(this.picks, row);
    this.cdr.markForCheck();
  }

  /** Tông màu nhãn kết quả của dòng lô. */
  tone(result: number): string { return batchRowTone(result); }

  /** Đổi chip trạng thái dòng rồi nạp lại trang đầu. */
  setRowFilter(key: string): void {
    this.rowFilter = key;
    this.pageIndex = 1;
    this.loadPreview();
  }

  /** Sang trang trước / sau của bảng xem trước (trong khoảng hợp lệ). */
  goPage(delta: number): void {
    const max = Math.max(1, Math.ceil((this.preview?.totalCount ?? 0) / this.pageSize));
    const next = Math.min(max, Math.max(1, this.pageIndex + delta));
    if (next === this.pageIndex) return;
    this.pageIndex = next;
    this.loadPreview();
  }

  /** Số trang của bảng xem trước. */
  get pageCount(): number { return Math.max(1, Math.ceil((this.preview?.totalCount ?? 0) / this.pageSize)); }

  /** Nạp MỘT trang xem trước (máy chủ tính số tiền từng dòng — R-08-06-22); `selectAll` ⇒ thay tập chọn bằng TẬP CHỌN theo bộ lọc. Lượt cũ về muộn bị bỏ (đổi lọc liên tiếp). */
  loadPreview(selectAll = false): void {
    const seq = ++this.previewSeq;
    const turn = this.roleContext.currentDepartment;
    if (this.preview === null) this.previewState = 'loading';
    const time = this.form.get('checkoutTime')!;
    this.service.roomChargePreview({
      bindingCode: this.data.bindingCode, reservationId: this.scopeId, rowFilter: this.rowFilter || null,
      reservationRoomId: this.timeRoomId ?? this.scopeRoomId, checkoutTime: this.timeRoomId !== null && time.valid ? toStamp(time.value) : null,
      selectAll, pageIndex: this.pageIndex, pageSize: this.pageSize,
    }).subscribe({
      next: (res) => {
        if (seq !== this.previewSeq || mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const dto = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<FolioRoomChargePreviewDTO>(res) : null;
        if (!dto) {
          const outcome = this.responseAdapter.mutation(res);
          this.previewState = this.preview ? 'ready' : 'error';
          if (this.timeRoomId === null || !placeServerFieldError(this.form, fieldKey(outcome.field ?? ''), outcome.message)) {
            this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('folio.roomCharge.loadError') };
          }
        } else {
          this.marks = receiveMarks(dto.timeMarks);
          const roomId = roomChargeTimeRoom(dto, this.scopeRoomId);
          if (roomId !== this.timeRoomId) {
            this.setTimeRoom(roomId, dto.defaultCheckoutTime);
            // một phòng thiếu giờ ra: xem trước LẠI kèm giờ mặc định trước khi vẽ (không nháy dòng chưa có tiền)
            if (roomId !== null) { this.loadPreview(selectAll); return; }
          }
          this.preview = dto;
          roomCodeIndex(dto, this.roomCodes);
          this.previewState = 'ready';
          this.topNote = null;
          if (selectAll) this.picks = picksFromSelection(dto.selection);
          this.repick();
          this.form.get('checkoutTime')!.updateValueAndValidity({ emitEvent: false });
        }
        this.cdr.markForCheck();
      },
      error: () => {
        if (seq !== this.previewSeq) return;
        this.previewState = this.preview ? 'ready' : 'error';
        this.cdr.markForCheck();
      },
    });
  }

  /** Phòng đã chọn trước khi đổi «Giờ ra»: chọn lại nếu dòng mới còn chọn được. */
  private repick(): void {
    const row = this.preview?.rows.find((r) => r.reservationRoomId === this.repickRoomId);
    this.repickRoomId = null;
    if (row && this.canPick(row) && !this.picks.has(row.reservationRoomId)) this.picks = togglePick(this.picks, row);
  }

  /** «Chọn tất cả N dòng khớp bộ lọc» — lấy tập chọn máy chủ trả. */
  selectAllByFilter(): void { this.loadPreview(true); }

  /** Bỏ chọn tất cả. */
  clearPicks(): void {
    this.picks = new Map();
    this.cdr.markForCheck();
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking || this.saving || this.mode !== 'preview') return null;
    if (!this.preview?.systemDate || this.preview.notConfiguredMessage || this.summary.count === 0 || this.overLimit || !this.form.valid) {
      return this.errorResult(this.translate.instant(this.summary.count === 0 ? 'folio.roomCharge.nothingPicked' : 'validate.format'));
    }
    return this.commit(pickLines(this.picks), null, this.preview.systemDate);
  };

  /** M18 xác nhận MỘT lần cho cả tập (R-08-06-27) rồi gửi lô; tiêu điểm vào «Tạo» (UI-08-03-10). */
  private async commit(lines: FolioRoomChargeLinePayload[], retryOf: string | null, expectedDate: string): Promise<null> {
    const sum = { count: lines.length, total: lines.reduce((s, l) => s + l.expectedTotal, 0), batches: Math.ceil(lines.length / Math.max(1, this.preview?.maxRowsPerBatch ?? 100)) };
    const ok = await this.askConfirm({
      title: this.translate.instant('folio.roomCharge.confirmTitle'),
      message: this.translate.instant(retryOf ? 'folio.roomCharge.confirmRetry' : 'folio.roomCharge.confirmMessage', { n: sum.count, total: folioMoney(sum.total), batches: sum.batches, date: expectedDate.slice(0, 10) }),
      icon: 'help_outline', variant: 'primary', okLabel: this.translate.instant('folio.post.create'), cancelLabel: this.translate.instant('folio.back'), focusOk: true,
    });
    if (!ok || this.destroyed) return null;
    const page = retryOf ? this.lastPage : this.form.get('page')!.value;
    const note = retryOf ? this.lastNote : this.form.get('note')!.value;
    const checkout = retryOf ? this.lastCheckout : checkoutTimeFor(lines, this.timeRoomId, toStamp(this.form.get('checkoutTime')!.value));
    await this.send(lines, page, note, retryOf, expectedDate, checkout);
    return null;
  }

  /** Gửi lô theo ý định (RequestIntent): OK / ERR-DUP / ERR-DAY ⇒ sang bảng kết quả; lỗi mạng giữ mã chờ để bấm lại. */
  private async send(lines: FolioRoomChargeLinePayload[], page: number | null, note: string | null, retryOf: string | null, expectedDate: string, checkout: string | null): Promise<void> {
    this.saving = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    const draft = buildRoomChargePayload(this.data.bindingCode, lines, page, note, expectedDate, this.scopeId, checkout, retryOf, '');
    try {
      const sent = await sendWithIntent(this.intent, fingerprintOf(draft), (requestId) => this.service.postRoomCharge({ ...draft, requestId }));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
      const dto = this.responseAdapter.payload<FolioBatchResultDTO>(sent.res);
      if (sent.outcome.ok && dto) {
        this.result = dto;
        this.view = batchView(dto);
        this.mode = 'result';
        this.lastLines = retryOf ? this.lastLines : lines;
        this.lastPage = page;
        this.lastNote = note;
        this.lastCheckout = checkout;
        if (this.view.dayStopped) this.topNote = { tone: 'warn', text: sent.outcome.message || this.translate.instant('folio.roomCharge.dayStopped') };
        if (this.view.processed > 0) this.data.onChanged?.();
      } else {
        this.topNote = { tone: 'error', text: sent.outcome.message || this.translate.instant('folio.saveFailed') };
      }
    } catch {
      // lỗi mạng: interceptor đã báo; mã chờ GIỮ để bấm lại cùng mã (máy chủ chạy tiếp dòng chưa có kết quả)
    } finally {
      this.saving = false;
      this.cdr.markForCheck();
    }
  }

  /** Thử lại dòng Lỗi / Tiếp tục sau ERR-DAY: nạp lại ngày hệ thống rồi chạy lại CHÍNH lô với mã mới (R-08-06-19, 25). */
  async retry(): Promise<void> {
    const root = this.result?.batchRequestId;
    if (!root || !this.view.canRetry || this.saving) return;
    const date = await this.freshSystemDate();
    if (!date) return;
    await this.commit(this.lastLines, root, date);
  }

  /** «Xác nhận lại N dòng»: LÔ MỚI chỉ gồm dòng «Cần xác nhận lại» với số tiền mới (R-08-06-19). */
  async reconfirm(): Promise<void> {
    if (this.view.reconfirm.length === 0 || this.saving) return;
    const date = await this.freshSystemDate();
    if (!date) return;
    // Dòng / trang / ghi chú của lô MỚI chỉ ghi nhận SAU khi máy chủ trả bảng (send) — bấm Huỷ ở hộp hỏi không làm Thử lại của lô cũ gửi sai dòng (review minor 6).
    await this.commit(this.view.reconfirm, null, date);
  }

  /** Trở lại xem trước (tập chọn bỏ, nạp lại trang). */
  backToPreview(): void {
    this.mode = 'preview';
    this.result = null;
    this.picks = new Map();
    this.topNote = null;
    this.loadPreview();
  }

  /** Ngày hệ thống hiện tại (đọc lại qua xem trước) — ExpectedDate của Thử lại / Tiếp tục. */
  private freshSystemDate(): Promise<string | null> {
    return new Promise((resolve) => {
      this.service.roomChargePreview({ bindingCode: this.data.bindingCode, reservationId: this.scopeId, pageIndex: 1, pageSize: 1 }).subscribe({
        next: (res) => resolve(this.responseAdapter.payload<FolioRoomChargePreviewDTO>(res)?.systemDate ?? null),
        error: () => resolve(null),
      });
    });
  }
}
