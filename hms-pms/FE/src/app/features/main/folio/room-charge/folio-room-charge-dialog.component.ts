// room-charge/folio-room-charge-dialog.component.ts — M17 / M19 hộp «Tính tiền phòng toàn khách sạn» (form-dialog 2xl, hai trạng thái «Xem trước › Kết quả»; F-08-06 K14, quyền PostRoomCharge) + M18 xác nhận Commit.
// Mở từ nút đầu trang màn Folio: tiền phòng theo ngày cho MỌI phòng đang ở của khách sạn. Tiền phòng của một đơn là hộp khác (folio-room-due-dialog, dev 2026-12-28). Số tiền LUÔN do máy chủ tính (RoomChargePreview) — FE không tính thuế phí. Tập chọn giữ qua trang; «Chọn tất cả N dòng khớp bộ lọc»
// lấy TẬP CHỌN máy chủ trả. RequestId của lô theo Ý ĐỊNH (lessons #22): mất phản hồi ⇒ bấm lại dùng ĐÚNG mã (máy chủ chạy tiếp dòng chưa có kết quả / trả bảng cũ). Thử lại / Tiếp tục = mã MỚI + mã lô gốc
// + ĐỦ dòng như lần đầu (decisions #41); «Xác nhận lại» = LÔ MỚI với số tiền mới (R-08-06-19). KHÔNG tệp SCSS riêng (g-simple-table, g-note, g-status-chips có sẵn); chỉ MỘT dòng `styles` nội tuyến đặt token Material của công tắc trong dòng bảng gọn (xem chú thích ở `styles`), không ::ng-deep, không !important — lớp `pms-*` / lõi chưa có lớp tương đương.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnInit } from '@angular/core';
import { Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { SharedModule } from '@ui/shared.module';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { rangeWithMessage } from '@core/utils/field-validators.util';
import { FOLIO_BATCH_LINES_MAX, FOLIO_TEXT_MAX, FolioBatchResultDTO, FolioBatchRowDTO, FolioRoomChargeLinePayload, FolioRoomChargePreviewDTO, FolioRoomChargeRowDTO } from '../folio.model';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { fingerprintOf, folioMoney, folioRate, mustStop, postPageOf } from '../folio.util';
import { sendWithIntent } from '../folio.intent';
import {
  BatchView, RoomChargePick, batchRoomText, batchRowTone, batchView, buildRoomChargePayload, canPickRoomCharge, folioWhereText, pickLines, pickOverLimit, pickSummary, picksFromSelection, roomCodeIndex, togglePick,
} from '../folio.dot3.util';

export interface FolioRoomChargeData extends FolioWriteData {
  /** Mã gán của loại tiền phòng cần tính (nút đầu trang: ROOM_DAY). */
  bindingCode: string;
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
  previewState: 'loading' | 'ready' | 'error' = 'loading';
  rowFilter = '';
  pageIndex = 1;
  readonly pageSize = 50;
  picks = new Map<number, RoomChargePick>();
  result: FolioBatchResultDTO | null = null;
  view: BatchView = batchView(null);
  readonly noRows: FolioBatchRowDTO[] = [];
  /** Số phòng của từng phòng-đơn đã thấy ở các lần xem trước (cột «Phòng» của bảng kết quả, cột «Folio» của bảng xem trước) — giữ qua các trang. */
  private readonly roomCodes = new Map<number, string | null>();
  /** Khoá theo dõi dòng: phòng-đơn (công tắc chọn dòng đi theo phòng, không theo chỉ số khi đổi trang 50 / đổi lọc). */
  readonly trackRoom = (_index: number, row: FolioRoomChargeRowDTO): number => row.reservationRoomId;
  readonly trackBatchRow = (_index: number, row: FolioBatchRowDTO): string => `${row.batchNo}|${row.itemNo}`;
  readonly previewColumns: SimpleTableColumn<FolioRoomChargeRowDTO>[] = [
    { key: 'pick', label: 'folio.roomCharge.col.pick', hideLabel: true, width: '5rem' },
    { key: 'roomCode', label: 'folio.roomCharge.col.room' },
    { key: 'bookingReference', label: 'folio.roomCharge.col.booking' },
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
  private previewSeq = 0;

  /** Dựng form (Trang, Ghi chú dùng chung cho mọi dòng — R-08-06-20) và bộ giữ mã RequestIntent theo loại tiền phòng. */
  constructor(
    dialogRef: MatDialogRef<FolioRoomChargeDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioRoomChargeData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `roomcharge:${data.reservationId}:${data.bindingCode}`);
    this.form = this.fb.group({
      page: [postPageOf(data.page), [Validators.required, rangeWithMessage(1, 99, 'folio.err.page')]],
      note: [null, [Validators.maxLength(FOLIO_TEXT_MAX)]],
    });
  }

  /** Gắn nhãn rồi nạp trang xem trước đầu. */
  ngOnInit(): void {
    this.initFormWithDto();
    this.loadState = 'ready';
    this.loadPreview();
  }

  /** Thuế suất / phí phục vụ kiểu Việt «8,5%» (bộ định dạng có sẵn của Folio, không viết hàm mới). */
  rate(value: number | null | undefined): string { return folioRate(value ?? 0); }

  /** Tiêu đề theo biến thể (R-08-06-21; máy chủ trả). */
  get titleText(): string { return this.preview?.title || this.translate.instant('folio.roomCharge.title'); }

  /** Tóm tắt tập chọn (M18). */
  get summary(): { count: number; total: number; batches: number } { return pickSummary(this.picks, this.preview?.maxRowsPerBatch ?? 100); }

  /** Vượt trần một lần xác nhận (máy chủ tự chia lô) — khoá nút sớm. */
  get overLimit(): boolean { return pickOverLimit(this.summary.count); }

  /** Trần số dòng một lần tạo, cho câu báo. */
  readonly maxLines = FOLIO_BATCH_LINES_MAX;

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
    this.service.roomChargePreview({
      bindingCode: this.data.bindingCode, reservationId: null, rowFilter: this.rowFilter || null, selectAll, pageIndex: this.pageIndex, pageSize: this.pageSize,
    }).subscribe({
      next: (res) => {
        if (seq !== this.previewSeq || mustStop(this.destroyed, turn, this.roleContext.currentDepartment, false)) return;
        const dto = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<FolioRoomChargePreviewDTO>(res) : null;
        if (!dto) {
          const outcome = this.responseAdapter.mutation(res);
          this.previewState = this.preview ? 'ready' : 'error';
          this.topNote = { tone: 'error', text: outcome.message || this.translate.instant('folio.roomCharge.loadError') };
        } else {
          this.preview = dto;
          roomCodeIndex(dto, this.roomCodes);
          this.previewState = 'ready';
          this.topNote = null;
          if (selectAll) this.picks = picksFromSelection(dto.selection);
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
    await this.send(lines, page, note, retryOf, expectedDate);
    return null;
  }

  /** Gửi lô theo ý định (RequestIntent): OK / ERR-DUP / ERR-DAY ⇒ sang bảng kết quả; lỗi mạng giữ mã chờ để bấm lại. */
  private async send(lines: FolioRoomChargeLinePayload[], page: number | null, note: string | null, retryOf: string | null, expectedDate: string): Promise<void> {
    this.saving = true;
    this.topNote = null;
    const turn = this.roleContext.currentDepartment;
    const draft = buildRoomChargePayload(this.data.bindingCode, lines, page, note, expectedDate, null, null, retryOf, '');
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
      this.service.roomChargePreview({ bindingCode: this.data.bindingCode, reservationId: null, pageIndex: 1, pageSize: 1 }).subscribe({
        next: (res) => resolve(this.responseAdapter.payload<FolioRoomChargePreviewDTO>(res)?.systemDate ?? null),
        error: () => resolve(null),
      });
    });
  }
}
