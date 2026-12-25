// housekeeping-batch.component.ts — M3 «Hộp đặt trạng thái cho nhiều phòng» (screens.yaml HousekeepingBatchDialog: dialog-md ở bước Chọn, nới dialog-xl khi sang Kết quả; HAI trạng thái trong một hộp — UI-05-03-4) + M4 «Xác nhận tiếp tục lô» (HousekeepingResumeConfirm, confirm dialog-md).
// F-05-03 R-05-03-15…21: Chọn (trạng thái đích*, «Đã chọn N phòng; hệ thống tự chia lô tối đa CF-10 phòng», ghi chú không đổi) → Xác nhận = MỘT RequestId cho mỗi NỘI DUNG gửi (bấm lại đúng nội dung giữ mã — `RequestIntent`, lessons #22),
// ExpectedDate = ngày hệ thống D (GetContext), giá trị mong đợi từng phòng = giá trị ĐANG HIỆN. Kết quả: dải tóm tắt bốn kết quả, bảng gộp mọi lô (g-simple-table của lõi, phân trang 100 — UI-05-03-8),
// «Thử lại [n] dòng lỗi» · «Tiếp tục» (lô Dừng do ERR-DAY ⇒ M4 nêu ngày cũ / mới + số dòng) · «Sao chép danh sách lỗi» · Đóng (lô đang chạy vẫn chạy — UI-05-03-9).
// Mất phản hồi / 5xx ⇒ nói «chưa nhận được kết quả» (Thử lại / Tiếp tục đọc lại bảng); máy chủ TỪ CHỐI (4xx) ⇒ nói lý do; phòng đã đổi tiếp sau lô, hoặc lần Thử lại / Tiếp tục trước đã chạy mà còn dòng lỗi ⇒ chỉ BÁO, không tự gửi lại (R-05-03-20).
// Cần đọc lại bảng thì báo NGAY (lượt đọc có thể chậm / treo), đọc xong báo LẠI vì thông báo chung của lượt đọc hỏng có thể đã đè — trừ khi đã có lệnh lô mới; nút còn khoá trong lúc đọc.
// Đóng hộp lúc đang gửi mà lệnh hỏng vẫn phải báo (cùng khách sạn): lõi không toast thay (RAW_ERROR) và hộp đã hứa «lô vẫn đang chạy».
// KHÔNG dùng confirmBulk / BulkResultDialog của khung (chỉ Thành công / Lỗi — F-05-03 UI-05-03-4). Lô chạy ĐỒNG BỘ trong một yêu cầu (decisions #6) ⇒ «đang xử lý» thay thanh X/Y.
// Ba điểm sau rà độc lập 2026-12-09 (nút «Tải lại kết quả» và câu «chưa có ngày hệ thống» là mục MỚI, chưa có mã UI ở F-05-03 — chờ đồng bộ spec; đã ghi ở screens.yaml): «Tiếp tục» có cờ `resuming` bật đồng bộ (bấm đúp không chồng hai hộp M4 / hai lệnh; sau M4 kiểm lại bảng); khách sạn chưa có ngày hệ thống ⇒ «Xác nhận» khoá + câu lý do trong hộp;
// lô còn «Đang chạy» (cổng 504 khi máy chủ còn chạy, bảng giữa chừng) ⇒ nút «Tải lại kết quả» CHỈ ĐỌC (GetBatch theo mã gốc, RAW_ERROR), lỗi thì giữ bảng cũ và báo.
// Bốn điểm sau «làm 4 điểm backlog» 2026-12-09: (1) dòng tóm tắt lô ghi dưới đối tượng của màn nên «xem kết quả ở Lịch sử» đúng (máy chủ); (2) REQUEST_ID_CONFLICT (mã đã dùng cho NỘI DUNG khác) là lỗi RÕ: nói lý do, khép mã, không đọc lại, không toast xanh;
// (3) ExpectedDate = ngày hệ thống lúc MỞ hộp và hộp HIỆN ngày đó ở bước Chọn (đóng ngày giữa chừng ⇒ máy chủ chặn ERR-DAY rồi «Tiếp tục»); (4) lô kẹt «Đang chạy» (tiến trình chết): sau «Tải lại kết quả» mà VẪN «Đang chạy» mới hiện «Gỡ lô kẹt và chạy tiếp»
// = lệnh Thử lại của CHÍNH lô (mã gốc) kèm dòng Lỗi + dòng chưa chạy; máy chủ tự phân biệt lô còn chạy thật (BATCH_RUNNING) với lô kẹt (gỡ rồi chạy lại), dòng đã có kết quả không chạy lại.

import { Component, OnInit, OnDestroy, Inject, Injector, ChangeDetectionStrategy } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Validators } from '@angular/forms';
import { EMPTY, Observable, firstValueFrom } from 'rxjs';
import type { SimpleTableColumn } from '@ui/simple-table';
import { SharedModule } from '@ui/shared.module';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { ConfirmationDialogComponent, ConfirmationDialogData } from '@ui/dialogs/confirmation/confirmation.component';
import { RequestIntent } from '../../../shared/request-intent.util';
import type { ContextChange } from '@core/services/role-context.service';
import {
  BATCH_ERROR, BATCH_NOT_PROCESSED, BATCH_PROCESSED, BATCH_STOPPED_BY_DAY, HK_STATUS_ICONS, HOUSEKEEPING_RESULT_PAGE,
  HousekeepingBatchDialogData, HousekeepingBatchItemDTO, HousekeepingBatchResultDTO, HousekeepingContextDTO, HousekeepingRoomDTO, HousekeepingUpdateCommand,
} from '../housekeeping.model';
import { HousekeepingService } from '../housekeeping.service';
import {
  BatchOutcomeKind, batchFingerprint, buildBatchItems, canResume, canRetry, changedSince, dayStoppedRows, errorListText, errorRows, hasRunningBatch, pageOf, readBatchOutcome,
  retryRows, rowCommands, settlesIntent, showDate, toDateOnly,
} from '../housekeeping.util';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';

/** Kho giữ lần chờ KHÔNG lưu qua tải lại trang (lệnh lô tự phục hồi bằng GetBatch / gửi lại cùng mã trong phiên). */
const NO_STORAGE = { getItem: () => null, setItem: () => undefined, removeItem: () => undefined };

/** Khoá câu báo riêng của «Thử lại» / «Tiếp tục» / «Gỡ lô kẹt»: mất phản hồi · lần trước đã chạy mà còn dòng lỗi · (chỉ «Gỡ lô kẹt») lô còn chạy THẬT. */
interface FollowText { noResult: string; ranBefore: string; running?: string }
const RETRY_TEXT: FollowText = { noResult: 'housekeeping.batch.retryNoResult', ranBefore: 'housekeeping.batch.retryRanBefore' };
const RESUME_TEXT: FollowText = { noResult: 'housekeeping.batch.resumeNoResult', ranBefore: 'housekeeping.batch.resumeRanBefore' };
const UNSTICK_TEXT: FollowText = { ...RETRY_TEXT, running: 'housekeeping.batch.unstickStillRunning' };

/** Kết cục mà bảng đang hiện có thể đã cũ ⇒ đọc lại (GetBatch); lỗi chung cũng vậy vì không biết đã ghi tới đâu. */
const REREAD_KINDS: readonly BatchOutcomeKind[] = ['dayChanged', 'stateInvalid', 'running', 'incomplete', 'error'];

/** Số lệnh lô đã gửi trong phiên, tính MỌI hộp: câu báo lại muộn của lệnh cũ không được đè lên kết quả của lệnh mới. */
let commandsSent = 0;

/** Cột bảng kết quả (UI-05-03-8): STT (đánh số liền qua mọi lô — dev 2026-12-24 bỏ cột «Lô») · Phòng · Kết quả · Lý do · Trạng thái hiện tại. */
const RESULT_COLUMNS: readonly SimpleTableColumn<HousekeepingBatchItemDTO>[] = [
  { key: 'stt', label: 'housekeeping.batch.colItemNo', type: 'stt', width: '5rem' },
  { key: 'roomCode', label: 'housekeeping.batch.colRoom', mono: true, width: '8rem' },
  { key: 'result', label: 'housekeeping.batch.colResult', width: '9rem' },
  { key: 'resultCode', label: 'housekeeping.batch.colReason' },
  { key: 'currentStatus', label: 'housekeeping.batch.colCurrent', width: '12rem' },
];

@Component({
  selector: 'app-housekeeping-batch',
  templateUrl: './housekeeping-batch.component.html',
  imports: [SharedModule],
  providers: [HousekeepingService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class HousekeepingBatchComponent
  extends BaseDialogModuleComponent<HousekeepingRoomDTO, HousekeepingUpdateCommand, HousekeepingService>
  implements OnInit, OnDestroy {
  override modulePrefix = 'housekeeping';

  readonly columns = RESULT_COLUMNS;
  readonly statusIcons = HK_STATUS_ICONS;
  readonly resultKeys = { NotProcessed: BATCH_NOT_PROCESSED, Processed: BATCH_PROCESSED, Error: BATCH_ERROR };

  /** Trạng thái hộp: Chọn → Kết quả. */
  step: 'choose' | 'result' = 'choose';

  /** Ngữ cảnh (ngày hệ thống D, CF-10). */
  context: HousekeepingContextDTO | null = null;

  /** Bảng kết quả gộp hiện tại. */
  result: HousekeepingBatchResultDTO | null = null;

  /** Mã ý định GỐC của lô (để Thử lại / Tiếp tục / GetBatch). */
  rootRequestId = '';

  /** Đang gửi một lệnh (khoá nút). */
  running = false;

  /**
   * «Tiếp tục» đã được bấm và chưa xong (đọc ngày mới → hộp M4 → lệnh): bật ĐỒNG BỘ ngay đầu `resume()` — `running` chỉ bật sau khi người dùng xác nhận ở M4,
   * nên bấm đúp trong khoảng đọc ngày / M4 mở sẽ chồng hai hộp M4 và gửi hai lệnh (R-05-03-21).
   */
  resuming = false;

  /** Đang đọc lại bảng kết quả bằng nút «Tải lại kết quả» (khoá nút, chặn bấm đôi; không xen «Thử lại» / «Tiếp tục»). */
  reloading = false;

  /**
   * «Tải lại kết quả» vừa đọc được bảng mà lô VẪN «Đang chạy» ⇒ mới mời «Gỡ lô kẹt và chạy tiếp» (không mời ngay lần đầu để không gỡ nhầm lô đang chạy thật). Hạ xuống khi bảng đổi theo bất kỳ lượt nào khác (lệnh, đọc lại).
   */
  stillRunningAfterReload = false;

  /** Trang của bảng kết quả (0-based). */
  page = 0;

  /** Các dòng của bảng đang hiện mà phòng đã đổi sang trạng thái khác sau khi lô xử lý (`changedSince`). */
  changed: ReadonlySet<HousekeepingBatchItemDTO> = new Set<HousekeepingBatchItemDTO>();

  /**
   * Ý định THEO NỘI DUNG gửi (Xác nhận: đích · ngày · phòng + giá trị mong đợi; Thử lại / Tiếp tục: lô gốc · ngày · dòng + giá trị đang hiện). Bấm lại đúng nội dung thì giữ MỘT mã (lessons #22), nội dung khác là mã khác:
   * máy chủ chỉ so ĐÍCH và TẬP PHÒNG của mã đã dùng (khác ⇒ REQUEST_ID_CONFLICT, không ghi gì), KHÔNG so ngày và giá trị mong đợi — nên mã còn chờ mà mang sang nội dung khác CHỈ ở ngày / giá trị mong đợi vẫn nhận lại kết quả CŨ và không ghi gì (R-05-03-20).
   */
  private readonly intents = new Map<string, RequestIntent>();

  /** Hộp đã đóng (dừng xử lý kết quả về muộn — lessons #25). */
  private closed = false;

  /** Dựng hộp lô: TOKEN lớp service cho lớp nền; form một ô Trạng thái đích (bắt buộc). Tham số: dialogRef, dữ liệu mở hộp (các phòng đã chọn + quyền), injector. */
  constructor(
    dialogRef: MatDialogRef<HousekeepingBatchComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { dto: HousekeepingBatchDialogData; roleKey: any; modulePrefix: string; moduleName: string; command: null },
    injector: Injector,
  ) {
    super(injector, HousekeepingService, dialogRef);
    this.form = this.fb.group({ targetStatus: [null, [Validators.required]] });   // R-05-03-16 — MỘT trạng thái đích
  }

  /** Hộp lô không có bản ghi theo `id` để nạp: trả rỗng để `initFormWithDto` không gọi `getById` (bản mặc định của lõi ném lỗi, chặn luôn lượt đọc ngày hệ thống ⇒ «Xác nhận» khoá mãi). */
  override detailApi(): Observable<never> {
    return EMPTY;
  }

  /** Mở hộp: dựng `controlOptions`, đọc ngày hệ thống + CF-10 (GetContext). */
  ngOnInit(): void {
    this.initFormWithDto();
    void this.loadContext();
  }

  /** Đóng hộp: dừng xử lý kết quả về muộn. */
  ngOnDestroy(): void {
    this.closed = true;
  }

  /** Số phòng đã chọn (sau khi bỏ trùng). */
  get roomCount(): number {
    return buildBatchItems(this.data?.dto?.rooms ?? []).length;
  }

  /** Ngữ cảnh đã đọc mà khách sạn CHƯA có ngày hệ thống (R-05-03-16: ExpectedDate = ngày hệ thống) ⇒ «Xác nhận» khoá và hộp nói lý do. Chưa đọc xong ngữ cảnh thì chưa nói. */
  get noSystemDate(): boolean { return this.context !== null && !toDateOnly(this.context.systemDate); }

  /** Nút Xác nhận dùng được: có trạng thái đích, có phòng, biết ngày hệ thống, không đang gửi. */
  get canConfirm(): boolean {
    return this.form.valid && this.roomCount > 0 && !!toDateOnly(this.context?.systemDate) && !this.running;
  }

  /** Ngày hệ thống D đã đọc lúc MỞ hộp, dạng dd/MM/yyyy ('' khi khách sạn chưa có) — chính ngày sẽ gửi làm ExpectedDate (R-05-03-16). */
  get systemDateText(): string { return showDate(this.context?.systemDate); }

  /** Hiện nút «Thử lại [n] dòng lỗi» (có dòng Lỗi, không lô dừng, không đang gửi — R-05-03-19); khi đã mời «Gỡ lô kẹt» thì nút đó làm luôn việc này nên ẩn. */
  get showRetry(): boolean { return canRetry(this.result) && !this.running && !this.reloading && !this.showUnstick; }

  /** Hiện nút «Gỡ lô kẹt và chạy tiếp»: bảng còn lô «Đang chạy» SAU KHI đã bấm «Tải lại kết quả» mà vẫn thấy vậy; không xen vào lúc đang gửi / đọc / «Tiếp tục». */
  get showUnstick(): boolean { return this.stillRunningAfterReload && hasRunningBatch(this.result) && !this.running && !this.reloading && !this.resuming; }

  /** Hiện nút «Tiếp tục» (có lô Dừng do ERR-DAY, không đang gửi — R-05-03-21). */
  get showResume(): boolean { return canResume(this.result) && !this.running && !this.reloading; }

  /** Hiện nút «Tải lại kết quả»: bảng đang hiện còn lô «Đang chạy» (lô chạy lâu, cổng trả 504 khi máy chủ còn chạy — bảng chỉ là ảnh chụp giữa chừng); không xen vào lúc đang gửi lệnh. */
  get showReload(): boolean { return hasRunningBatch(this.result) && !this.running && !this.resuming; }

  /** Số dòng Lỗi của bảng kết quả. */
  get errorCount(): number { return errorRows(this.result).length; }

  /** Các dòng của trang đang xem (100 dòng mỗi trang — UI-05-03-8). */
  get pageRows(): HousekeepingBatchItemDTO[] { return pageOf(this.result?.items ?? [], this.page); }

  /** Số trang của bảng kết quả (tối thiểu 1). */
  get pageCount(): number { return Math.max(1, Math.ceil((this.result?.items?.length ?? 0) / HOUSEKEEPING_RESULT_PAGE)); }

  /** Khoá i18n nhãn kết quả của một dòng. */
  resultLabel(result: number): string { return `housekeeping.batch.result.${result}`; }

  /** Nhãn lý do (mã lạ ⇒ câu chung, KHÔNG hiện mã thô — dev 2026-12-24 chốt review UX S1). */
  codeLabel(code: string | null | undefined): string {
    if (!code) return '';
    const key = `housekeeping.resultCode.${code}`;
    const text = this.translate.instant(key);
    return text && text !== key ? text : this.translate.instant('housekeeping.resultCode.unknown');
  }

  /** Mốc STT của trang đang xem: số dòng đứng trước trang (đánh số liền qua mọi trang). */
  get sttOffset(): number { return this.page * HOUSEKEEPING_RESULT_PAGE; }

  /** Khoá dòng ổn định của bảng kết quả (lô + số dòng trong lô). */
  readonly trackRow = (_index: number, row: HousekeepingBatchItemDTO): string => `${row.batchNo}:${row.itemNo}`;

  /** Nhãn trạng thái buồng phòng (categoryData `housekeepingStatuses`). */
  statusLabel(id: number | null | undefined): string {
    if (id === null || id === undefined) return '';
    const list = (this.categoryData?.['housekeepingStatuses'] ?? []) as { id: number; name: string }[];
    return list.find((x) => x.id === id)?.name ?? String(id);
  }

  /** Lật trang bảng kết quả. */
  turnPage(delta: number): void {
    this.page = Math.min(this.pageCount - 1, Math.max(0, this.page + delta));
  }

  /** Đọc ngày hệ thống + CF-10 (mở hộp; trước M4 đọc lại để nêu ngày MỚI). */
  private async loadContext(): Promise<HousekeepingContextDTO | null> {
    const res = await firstValueFrom(this.service.getContext());
    if (this.closed) return null;
    this.context = this.responseAdapter.payload<HousekeepingContextDTO>(res) ?? null;
    this.cdr.markForCheck();
    return this.context;
  }

  /**
   * Xác nhận (K65 lô): mã theo NỘI DUNG gửi, ExpectedDate = D, danh sách phòng + giá trị mong đợi đang hiện. Kết quả ⇒ trạng thái «Kết quả». Lỗi chung / bận ⇒ toast, giữ ở «Chọn».
   * Mất phản hồi ⇒ giữ ở «Chọn», báo chưa nhận được kết quả (máy chủ có thể đã ghi). Tác dụng phụ: POST /BatchUpdate.
   */
  async confirm(): Promise<void> {
    if (!this.canConfirm) return;
    const items = buildBatchItems(this.data?.dto?.rooms ?? []);
    const target = this.form.get('targetStatus')?.value as number;
    const expectedDate = toDateOnly(this.context?.systemDate);
    const { intent, requestId } = this.attemptFor(batchFingerprint(target, expectedDate, items));
    this.running = true;
    const run = ++commandsSent;
    try {
      const res = await this.answerOf(this.service.batchUpdate({ requestId, targetStatus: target, expectedDate, items }));
      if (this.closed) {
        this.reportAfterClose(res, 'housekeeping.batch.noResultClosed');
        return;
      }
      if (res === null) {
        this.gSnack.error({ title: this.translate.instant('housekeeping.batch.noResult') });
        return;
      }
      await this.applyResult(res, this.closeIntent(intent, requestId, res), requestId, run);
    } finally {
      this.running = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /**
   * «Thử lại [n] dòng lỗi» (R-05-03-19): giá trị mong đợi = cột «Trạng thái hiện tại» đang hiện; mã theo nội dung đó. Mất phản hồi ⇒ báo chưa nhận được kết quả + đọc lại bảng. Tác dụng phụ: POST /BatchRetry.
   */
  async retry(): Promise<void> {
    if (!this.showRetry) return;
    await this.sendRetry(RETRY_TEXT, errorRows(this.result));
  }

  /**
   * «Gỡ lô kẹt và chạy tiếp» (điểm 4 «làm 4 điểm backlog»): CÙNG lệnh Thử lại của CHÍNH lô (mã gốc không đổi, mã lệnh theo nội dung) — máy chủ gỡ lô kẹt (nhịp gần nhất của CẢ ý định cũ hơn 2 × (CF-31 + 5 giây)) TRƯỚC khi kiểm dòng Lỗi: dòng chưa chạy thành Lỗi ERR-ROW rồi chạy lại,
   * dòng đã có kết quả KHÔNG chạy lại; lô còn chạy thật ⇒ BATCH_RUNNING ⇒ hộp nói «còn chạy thật, chờ thêm» (không đổi gì). Chống bấm đúp: `running` bật đồng bộ trong `sendRetry` trước mọi `await`. Tác dụng phụ: POST /BatchRetry.
   */
  async unstick(): Promise<void> {
    if (!this.showUnstick) return;
    await this.sendRetry(UNSTICK_TEXT, retryRows(this.result));
  }

  /**
   * Gửi lệnh Thử lại; mã theo nội dung các dòng. «Thử lại» chỉ gửi dòng Lỗi (như trước); «Gỡ lô kẹt» gửi thêm dòng chưa chạy của lô Đang chạy (`retryRows`) vì máy chủ gỡ lô sẽ đổi chúng thành Lỗi và đòi giá trị đang hiện của MỌI dòng Lỗi.
   * Tham số: bộ câu báo riêng của nút bấm; các dòng gửi.
   */
  private async sendRetry(text: FollowText, rows: readonly HousekeepingBatchItemDTO[]): Promise<void> {
    this.running = true;
    try {
      const items = rowCommands(rows);
      const { intent, requestId } = this.attemptFor(this.rowsFingerprint('retry', null, items));
      const run = ++commandsSent;
      const res = await this.answerOf(this.service.batchRetry({ requestId, batchRequestId: this.rootRequestId, items }));
      await this.applyFollowUp(res, intent, requestId, run, text);
    } finally {
      this.running = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /**
   * «Tiếp tục» (R-05-03-21): đọc lại ngày hệ thống MỚI (không đọc được ⇒ báo chưa gửi gì), hộp M4 nêu ngày cũ → mới + số dòng «Chưa xử lý (ERR-DAY)» + nhắc dòng đã có kết quả không chạy lại; xác nhận ⇒ POST /BatchResume với ngày MỚI.
   * Ngày lại đổi trước khi máy chủ nhận ⇒ máy chủ từ chối ERR-DAY ⇒ toast + nạp lại bảng. Mất phản hồi ⇒ báo chưa nhận được kết quả + đọc lại bảng.
   * Cờ `resuming` bật ĐỒNG BỘ trước mọi `await` và hạ ở `finally` (huỷ M4 · không gửi · lệnh xong): bấm đúp không mở hai hộp M4, không gửi hai lệnh, và lệnh thứ hai không hạ `running` của lệnh thứ nhất.
   * Sau khi M4 đóng, đọc LẠI bảng đang hiện (không còn lô dừng vì đổi ngày ⇒ không gửi) và gửi theo các dòng của bảng lúc đó, không theo bản chụp trước M4.
   */
  async resume(): Promise<void> {
    if (!this.showResume || this.resuming) return;
    this.resuming = true;
    try {
      const context = await this.loadContext().catch(() => null);
      const newDate = toDateOnly(context?.systemDate);
      if (this.closed) return;
      if (!newDate) {
        this.gSnack.warn({ title: this.translate.instant('housekeeping.batch.resumeNotSent') });
        return;
      }
      const shown = dayStoppedRows(this.result);
      const oldDate = this.result?.batches?.find((b) => b.status === BATCH_STOPPED_BY_DAY)?.expectedDate;
      const confirmData: ConfirmationDialogData = {
        title: this.translate.instant('housekeeping.resume.title', { n: shown.length }),
        message: this.translate.instant('housekeeping.resume.message', { from: showDate(oldDate), to: showDate(newDate), n: shown.length }),
        variant: 'primary',
        icon: 'play_arrow',
        okLabel: this.translate.instant('housekeeping.resume.ok'),
        cancelLabel: this.translate.instant('housekeeping.resume.cancel'),
        focusOk: true,
      };
      const ok = await firstValueFrom(this.dialog.open(ConfirmationDialogComponent, { data: confirmData, disableClose: true, autoFocus: false, panelClass: 'dialog-md' }).afterClosed());
      if (!ok || this.closed) return;
      if (!canResume(this.result)) return;   // bảng đã đổi trong lúc M4 mở (không còn lô dừng vì đổi ngày): không gửi theo bản chụp cũ
      const rows = dayStoppedRows(this.result);
      this.running = true;
      try {
        const items = rowCommands(rows);
        const { intent, requestId } = this.attemptFor(this.rowsFingerprint('resume', newDate, items));
        const run = ++commandsSent;
        const res = await this.answerOf(this.service.batchResume({ requestId, batchRequestId: this.rootRequestId, expectedDate: newDate, items }));
        await this.applyFollowUp(res, intent, requestId, run, RESUME_TEXT);
      } finally {
        this.running = false;
        if (!this.closed) this.cdr.markForCheck();
      }
    } finally {
      this.resuming = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /**
   * «Tải lại kết quả» (mục MỚI, chưa có mã UI ở F-05-03 — đã ghi ở screens.yaml, chờ đồng bộ spec; lô lớn chạy quá lâu: cổng trả 504 khi máy chủ còn chạy, bảng hiện giữa chừng với phần lớn dòng «Chưa xử lý»): CHỈ ĐỌC (GET /GetBatch theo mã gốc) — không lệnh ghi, không đổi mã yêu cầu.
   * Đọc được ⇒ bảng theo máy chủ; hết «Đang chạy» thì nút ẩn và báo theo bảng VỪA ĐỌC (xong · cảnh báo «đã đổi sau đó» · lô dừng vì đổi ngày ⇒ cảnh báo ERR-DAY, hiện «Tiếp tục», không toast xanh), còn chạy thì nói «vẫn đang chạy». Không đọc được ⇒ GIỮ bảng cũ và báo (mất mạng / 5xx ⇒ chưa tải lại được; máy chủ từ chối ⇒ nêu lý do; lỗi nguyên RAW_ERROR như ba lệnh lô).
   * Cờ `reloading` bật đồng bộ ngay đầu hàm: bấm đúp chỉ ra MỘT lượt đọc. Tác dụng phụ: GET /GetBatch.
   */
  async reload(): Promise<void> {
    if (!this.showReload || this.reloading || !this.rootRequestId) return;
    this.reloading = true;
    try {
      const res = await this.answerOf(this.service.reloadBatch(this.rootRequestId));
      if (this.closed) return;
      const payload = (res as { status?: unknown } | null)?.status === true ? this.responseAdapter.payload<HousekeepingBatchResultDTO>(res) : null;
      if (!payload) {
        const refused = (res as { message?: string } | null)?.message;
        this.gSnack.error({ title: refused || this.translate.instant('housekeeping.batch.reloadFailed') });
        return;
      }
      this.show(payload);
      this.stillRunningAfterReload = hasRunningBatch(payload);   // vẫn «Đang chạy» sau khi đã đọc lại ⇒ mới mời gỡ lô kẹt
      this.page = Math.min(this.page, this.pageCount - 1);
      if (hasRunningBatch(payload)) this.gSnack.info({ title: this.translate.instant('housekeeping.batch.reloadStillRunning') });
      else this.sayOutcome(canResume(payload) ? 'stoppedByDay' : 'ok', undefined, undefined);   // lô vừa dừng vì đổi ngày thì KHÔNG báo xanh «đã chạy xong» (R-05-03-20, -21; decisions #19)
    } finally {
      this.reloading = false;
      if (!this.closed) this.cdr.markForCheck();
    }
  }

  /** «Sao chép danh sách lỗi»: mỗi dòng Lỗi / Chưa xử lý «STT (liền 1..n) · Phòng · Lý do đọc được · Mã gốc» cách nhau bằng tab (hàm thuần `errorListText`; dev 2026-12-24, Q7). */
  async copyErrors(): Promise<void> {
    await this.copyWithToast(errorListText(this.result, (c) => this.codeLabel(c)), this.translate.instant('housekeeping.batch.copied'));
  }

  /** Đóng hộp; lô đang chạy thì vẫn chạy tiếp ở máy chủ (UI-05-03-9). */
  closeDialog(): void {
    if (this.running) this.gSnack.warn({ title: this.translate.instant('housekeeping.batch.stillRunning') });
    this.close(this.result ? { reload: true } : null);
  }

  /** Ý định + mã cho lần gửi một NỘI DUNG (xem `intents`). Tác dụng phụ: ghi lần chờ TRƯỚC khi gọi API. */
  private attemptFor(content: string): { intent: RequestIntent; requestId: string } {
    const intent = this.intents.get(content) ?? new RequestIntent(NO_STORAGE, null);
    this.intents.set(content, intent);
    return { intent, requestId: intent.next(content).requestId };
  }

  /** Phản hồi của một lời gọi; mất phản hồi / 5xx ⇒ null (KHÔNG biết máy chủ đã ghi tới đâu — mã còn chờ). Từ chối 4xx của lệnh lô đã thành phong bì ở service. */
  private async answerOf(command$: Observable<unknown>): Promise<unknown> {
    try {
      return await firstValueFrom(command$);
    } catch {
      return null;
    }
  }

  /** Phản hồi của Thử lại / Tiếp tục: mất phản hồi ⇒ báo + đọc lại bảng (`sayAndReload`); có phản hồi ⇒ khép mã và áp. `run` = số thứ tự lệnh. */
  private async applyFollowUp(res: unknown, intent: RequestIntent, requestId: string, run: number, text: FollowText): Promise<void> {
    if (this.closed) {
      this.reportAfterClose(res, text.noResult);
      return;
    }
    if (res === null) {
      await this.sayAndReload(run, () => this.gSnack.error({ title: this.translate.instant(text.noResult) }));
      return;
    }
    await this.applyResult(res, this.closeIntent(intent, requestId, res), this.rootRequestId, run, text);
  }

  /** Hộp đã đóng lúc lệnh còn gửi: chỉ nói khi lệnh HỎNG (mất phản hồi · máy chủ từ chối); đã đổi khách sạn thì im. Tác dụng phụ: thông báo. */
  private reportAfterClose(res: unknown, noResultKey: string): void {
    if (this.movedHotel()) return;
    const refused = res as { status?: unknown; message?: string } | null;
    if (!refused) this.gSnack.error({ title: this.translate.instant(noResultKey) });
    else if (refused.status === false) this.gSnack.error({ title: refused.message || this.translate.instant('housekeeping.batch.failed') });
  }

  /** Báo NGAY, đọc lại bảng, rồi báo LẠI — trừ khi đã đổi khách sạn hoặc đã có lệnh lô mới. Chưa có bảng để đọc ⇒ chỉ báo một lần. */
  private async sayAndReload(run: number, say: () => void): Promise<void> {
    say();
    if (!this.rootRequestId) return;
    await this.reloadResult();
    if (run === commandsSent && !this.movedHotel()) say();
  }

  /** Hiện một bảng kết quả và tính các dòng đã đổi sau đó. */
  private show(table: HousekeepingBatchResultDTO): void {
    this.result = table;
    this.changed = new Set(changedSince(table));
    this.stillRunningAfterReload = false;   // bảng mới: chỉ «Tải lại kết quả» (đọc xong mà vẫn Đang chạy) mới bật lại
  }

  /**
   * Áp phản hồi lệnh lô: có bảng ⇒ hiện «Kết quả» (giữ trang trong giới hạn); Thử lại / Tiếp tục bị phát lại mà còn dòng lỗi ⇒ cảnh báo lần trước đã chạy; phòng trong bảng đã đổi tiếp ⇒ cảnh báo thay câu thành công (KHÔNG tự gửi lại);
   * ERR-DAY khi Tiếp tục / BATCH_STATE_INVALID / lỗi chung ⇒ báo + đọc lại bảng (`sayAndReload`); bận ⇒ toast, giữ nguyên.
   * Tham số: phong bì; loại kết cục; mã ý định gốc; số thứ tự lệnh; bộ câu báo riêng (chỉ Thử lại / Tiếp tục / Gỡ lô kẹt).
   */
  private async applyResult(res: unknown, kind: BatchOutcomeKind, root: string, run: number, text?: FollowText): Promise<void> {
    const payload = this.responseAdapter.payload<HousekeepingBatchResultDTO>(res);
    const message = (res as any)?.message as string | undefined;
    if (payload && (payload.items?.length ?? 0) > 0) {
      this.show(payload);
      this.rootRequestId = payload.requestId || root;
      this.step = 'result';
      // Bước Chọn mở hẹp (dialog-md); bảng sáu cột cần rộng.
      this.dialogRef?.removePanelClass('dialog-md');
      this.dialogRef?.addPanelClass('dialog-xl');
      this.page = Math.min(this.page, this.pageCount - 1);
    }
    const say = (): void => this.sayOutcome(kind, message, text);
    if (REREAD_KINDS.includes(kind)) await this.sayAndReload(run, say);
    else say();
  }

  /** Câu báo của một kết cục. Tác dụng phụ: thông báo. */
  private sayOutcome(kind: BatchOutcomeKind, message: string | undefined, text: FollowText | undefined): void {
    switch (kind) {
      case 'ok':
      case 'duplicate':
        // Mã đã khép (closeIntent) nên bấm lần nữa là lệnh mới, chạy thật.
        if (kind === 'duplicate' && text?.ranBefore && this.errorCount) this.gSnack.warn({ title: this.translate.instant(text.ranBefore, { n: this.errorCount }) });
        else if (this.changed.size) this.gSnack.warn({ title: this.translate.instant('housekeeping.batch.changedSince', { n: this.changed.size }) });
        else this.gSnack.success({ title: this.translate.instant(kind === 'ok' ? 'housekeeping.batch.done' : 'housekeeping.batch.duplicate') });
        break;
      case 'stoppedByDay': this.gSnack.warn({ title: message || this.translate.instant('housekeeping.resultCode.ERR-DAY') }); break;
      case 'dayChanged':
      case 'stateInvalid':
      case 'incomplete':
        this.gSnack.warn({ title: message || this.translate.instant('housekeeping.batch.failed') });
        break;
      case 'running':
        // «Gỡ lô kẹt» gặp lô còn chạy THẬT: nói rõ chưa gỡ gì; các lệnh khác giữ câu của máy chủ.
        this.gSnack.warn({ title: text?.running ? this.translate.instant(text.running) : (message || this.translate.instant('housekeeping.batch.failed')) });
        break;
      case 'conflict':
        // Lỗi RÕ (máy chủ không ghi gì): mã đã dùng cho nội dung khác — nói lý do, KHÔNG phải «chưa rõ kết quả»; mã đã khép (closeIntent) nên bấm lại là mã mới.
        this.gSnack.error({ title: this.translate.instant('housekeeping.batch.requestIdConflict') });
        break;
      default:
        this.gSnack.error({ title: message || this.translate.instant('housekeeping.batch.failed') });
        break;
    }
  }

  /** Dấu nội dung của lệnh Thử lại / Tiếp tục (lô gốc + ngày + dòng / mong đợi) cho RequestIntent — không chứa bí mật. */
  private rowsFingerprint(kind: string, date: string | null, items: readonly { batchId: number; itemNo: number; expectedHousekeepingStatus: number | null }[]): string {
    return `${kind}|${this.rootRequestId}|${date ?? ''}|${items.map((x) => `${x.batchId}.${x.itemNo}:${x.expectedHousekeepingStatus}`).join(',')}`;
  }

  /** Khép / trả ý định theo kết quả: đã nhận bảng (OK / ERR-DUP / dừng vì đổi ngày) hoặc mã đã dùng cho việc khác ⇒ khép (lần sau mã mới); từ chối RÕ ⇒ trả lần gửi; mất phản hồi không đi qua đây ⇒ giữ mã. Trả về: loại kết cục. */
  private closeIntent(intent: RequestIntent, requestId: string, res: unknown): BatchOutcomeKind {
    const kind = readBatchOutcome(res);
    if (settlesIntent(kind) || kind === 'conflict') intent.settle(requestId);
    else if ((res as any)?.status === false) intent.reject(requestId);
    return kind;
  }

  /** Khách sạn lúc mở hộp. */
  private readonly openedHotel = this.roleContext.currentDepartment;

  /** Khách sạn đang chọn đã khác lúc mở hộp (câu về lô của khách sạn cũ không hiện nữa). */
  private movedHotel(): boolean {
    return !sameHotel(this.openedHotel, this.roleContext.currentDepartment);
  }

  /** Đổi khách sạn khi hộp đang mở ⇒ dừng và đóng (lessons #14, #25). Mở khoá màn / đồng bộ lại quyền ở CÙNG khách sạn thì GIỮ hộp — không làm mất phần đang nhập. */
  protected override onContextChanged(change: ContextChange): void {
    super.onContextChanged(change);
    if (change.kind !== 'account' || this.closed || sameHotel(this.openedHotel, this.roleContext.currentDepartment)) return;
    this.closed = true;
    this.close(null);
  }

  /** Nạp lại bảng kết quả (GET /GetBatch) theo mã ý định gốc; đọc không được ⇒ giữ bảng đang hiện. */
  private async reloadResult(): Promise<void> {
    if (!this.rootRequestId) return;
    const res = await this.answerOf(this.service.getBatch(this.rootRequestId));
    if (this.closed) return;
    const payload = this.responseAdapter.payload<HousekeepingBatchResultDTO>(res);
    if (payload) this.show(payload);
    this.cdr.markForCheck();
  }
}
