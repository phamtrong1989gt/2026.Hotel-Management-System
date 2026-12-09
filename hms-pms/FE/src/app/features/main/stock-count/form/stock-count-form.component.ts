// form/stock-count-form.component.ts — M3 «Hộp phiếu kiểm kê» (screens.yaml StockCountForm, master-detail-dialog, dialog-3xl; F-12-04 M3 — xem + sửa theo trạng thái phiếu).
// Đầu hộp «Phiếu kiểm kê [số] · [Kho]» + pill; «Lịch sử» + menu ⋮ (Lấy lại tồn · Xoá phiếu nháp — chỉ Nháp chưa có dòng Đã ghi / Khớp / Bỏ qua). Khối cha ct-info chỉ đọc + g-note theo trạng thái.
// Khối dòng: lưới phân trang MÁY CHỦ (SearchLines, 50 / tối đa 100). GAP khung G3 / UI-12-04-2: child-grid chưa có ô nhập tại chỗ ⇒ bảng g-table + ct-money / ct-textbox theo dòng (ui-debt UI-39-1).
// ĐẾM MÙ (DEV CHỐT 1): dòng `stockHidden` hiện «—» ở Tồn lúc bắt đầu đếm / Lệch dự kiến / Giá trị lệch (máy chủ không trả — FE không tự tính). Số đếm đã sửa chưa lưu được Lưu nháp TRƯỚC khi đổi trang / Ghi phiếu (R-12-04-18).
// Footer (chỉ Nháp): Đóng · Lưu nháp · Ghi phiếu | Xác nhận tồn mới và ghi lại (khi có dòng Tồn đã đổi). Đóng khi còn sửa dở ⇒ hỏi «Bỏ các thay đổi chưa lưu?».
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit, ViewChild } from '@angular/core';
import { AbstractControl, FormControl, FormGroup, ValidationErrors } from '@angular/forms';
import { MatPaginator } from '@angular/material/paginator';
import { ControlOptions } from '@core/models/app.model';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription, forkJoin } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { pageBtn } from '@ui/base/base-main-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { formatMoneyVi } from '@core/utils/money.util';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import type { RequestIntent } from '../../../shared/request-intent.util';
import {
  STOCK_COUNT_CONFIRM_MAX, STOCK_COUNT_DECIMALS, STOCK_COUNT_DRAFT_LINES_MAX, STOCK_COUNT_LINE_RESULT, STOCK_COUNT_LINE_RESULT_KEYS, STOCK_COUNT_NOTE_MAX, STOCK_COUNT_PAGE_SIZE, STOCK_COUNT_PAGE_SIZES, STOCK_COUNT_STATUS,
  STOCK_COUNT_STATUS_PILL, StockCountDTO, StockCountDetailDTO, StockCountLineDTO, StockCountSaveResultDTO,
} from '../stock-count.model';
import { StockCountService } from '../stock-count.service';
import { StockCountWriteBase } from '../stock-count.write-base';
import {
  LineEdit, applySavedStamp, changedLines, countInputState, mergeSavedLines, confirmItems, countError, currentOf, dateOnly, deleteAllowed, formatDmy, hasInvalidEdit, idOrNull, lineEditable, lineErrorsOf, postAllowed,
  postPayload, statePayload, stockShown, summaryParams,
} from '../stock-count.util';

export interface StockCountFormData { dto: Pick<StockCountDTO, 'id'>; modulePrefix: string; roleKey: any; moduleName?: string }

@Component({
  selector: 'app-stock-count-form',
  templateUrl: './stock-count-form.component.html',
  imports: [SharedModule, CtSelectForApiComponent, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent],
  providers: [StockCountService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class StockCountFormComponent extends StockCountWriteBase implements OnInit, OnDestroy {
  loadState: 'loading' | 'ready' | 'missing' | 'error' = 'loading';
  errorMessage = '';
  detail: StockCountDetailDTO | null = null;
  info: CtInfoOption[] = [];
  lines: StockCountLineDTO[] = [];
  lineTotal = 0;
  linePage = 1;
  linePageSize = STOCK_COUNT_PAGE_SIZE;
  readonly linePageSizes = STOCK_COUNT_PAGE_SIZES;
  lineKey = '';
  lineResult: number | null = null;
  /** Ô lọc Kết quả (đã dịch). */
  resultOptions: { id: number; name: string }[] = [];
  readonly statusPill = STOCK_COUNT_STATUS_PILL;
  readonly noteMax = STOCK_COUNT_NOTE_MAX;
  /** Số đếm / ghi chú đã sửa chưa lưu (theo Id dòng). */
  readonly edits = new Map<number, LineEdit>();
  /** Thông báo chặn đổi trang (R-12-04-18). */
  pageBlocked = false;
  productId: number | null = null;
  productApiUrl = '';

  /** Ô Số đếm theo dòng: FormGroup + ControlOptions để validator `moneyInput` của ct-money có hiệu lực (A-139 (4); ct-money không chuyển tiếp NG_VALIDATORS ở [ngModel]). */
  linesForm = new FormGroup<Record<string, FormControl<number | null>>>({});
  /** Cấu hình ô Số đếm theo Id dòng. */
  countOptions: Record<number, ControlOptions> = {};
  /** Dòng có ô Số đếm đang sai (chuỗi xấu / ngoài khoảng) — khoá Lưu nháp / Ghi phiếu / đổi trang, KHÔNG xoá số đã lưu. */
  readonly badInputs = new Set<number>();

  @ViewChild(MatPaginator) linePaginator?: MatPaginator;
  private countSubscriptions = new Subscription();

  private readonly intents: Record<'draft' | 'add' | 'addAll' | 'remove' | 'refresh' | 'delete' | 'post' | 'confirm', RequestIntent>;
  private loadSubscription?: Subscription;
  private lineSubscription?: Subscription;

  /** Gắn dịch vụ Kiểm kê, dựng form và bộ giữ RequestId của hộp. */
  constructor(
    dialogRef: MatDialogRef<StockCountFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: StockCountFormData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.form = this.fb.group({});
    const id = data.dto.id;
    this.intents = {
      draft: this.newIntent(`draft:${id}`), add: this.newIntent(`add:${id}`), addAll: this.newIntent(`add-all:${id}`), remove: this.newIntent(`remove:${id}`),
      refresh: this.newIntent(`refresh:${id}`), delete: this.newIntent(`delete:${id}`), post: this.newIntent(`post:${id}`), confirm: this.newIntent(`confirm:${id}`),
    };
    this.productApiUrl = `${this.service.productSearchUrl}?stockCountId=${id}`;
  }

  /** Dựng nhãn / danh mục đã dịch rồi nạp dữ liệu ban đầu. */
  ngOnInit(): void {
    this.resultOptions = Object.keys(STOCK_COUNT_LINE_RESULT_KEYS).map((k) => ({ id: Number(k), name: this.translate.instant(this.resultKey(Number(k))) }));
    this.reload();
  }

  /** Huỷ lượt đọc còn đang bay khi đóng hộp. */
  ngOnDestroy(): void {
    this.loadSubscription?.unsubscribe();
    this.lineSubscription?.unsubscribe();
    this.countSubscriptions.unsubscribe();
  }

  /** Tiêu đề «Phiếu kiểm kê [số] · [Kho]». */
  get titleText(): string {
    return this.translate.instant('stock-count.form.title', { id: this.data.dto.id, warehouse: this.detail?.warehouseName ?? '' });
  }

  /** Phiếu đang Nháp (chế độ sửa). */
  get isDraft(): boolean { return this.detail?.status === STOCK_COUNT_STATUS.Draft; }

  /** Có sửa dở chưa lưu (hỏi khi đóng / đổi trang). */
  get dirty(): boolean { return changedLines(this.lines, this.edits).length > 0; }

  /** Có số đếm / ghi chú sai đang hiện (khoá Lưu nháp, Ghi phiếu, đổi trang). */
  get invalidEdit(): boolean {
    // ô tiền của lõi gặp chuỗi xấu ⇒ mô hình null + lỗi `moneyInput` (lessons #18): KHÔNG coi là «xoá số đếm» — khoá Lưu nháp / Ghi phiếu / đổi trang.
    return hasInvalidEdit(this.edits, this.badInputs);
  }

  /** Ghi phiếu bật (R-12-04-9, 15, 20). */
  get canPost(): boolean { return !this.busy && !!this.detail && postAllowed(this.dirty ? { ...this.detail, missingCountLineCount: 0 } : this.detail, this.invalidEdit) && this.hasRole(this.data.roleKey?.Post); }

  /** Có dòng Tồn đã đổi ⇒ «Xác nhận tồn mới và ghi lại» thay «Ghi phiếu». */
  get hasStockChanged(): boolean { return (this.detail?.stockChangedLineCount ?? 0) > 0; }

  /** Lưu nháp bật. */
  get canSaveDraft(): boolean { return !this.busy && this.isDraft && !this.invalidEdit && this.dirty && this.hasRole(this.data.roleKey?.Edit); }

  /** Nút đầu hộp: Lịch sử (lõi) + ⋮ Lấy lại tồn · Xoá phiếu nháp (nguy hiểm, cuối menu — UI-12-04-3). */
  get headerActions() {
    const draft = this.isDraft;
    return [
      ...this.dialogHeaderActions,
      ...(draft ? [pageBtn('sync', this.translate.instant('stock-count.form.refreshStock'), () => void this.refreshStock(), { role: this.data.roleKey?.Edit, out: false })] : []),
      ...(this.detail && deleteAllowed(this.detail) ? [pageBtn('delete', this.translate.instant('stock-count.form.deleteDraft'), () => void this.deleteDraft(), { role: this.data.roleKey?.Delete, out: false, danger: true } as any)] : []),
    ];
  }

  /** Nạp đầu phiếu + trang dòng hiện tại (bỏ sửa dở). */
  reload(): void {
    this.loadSubscription?.unsubscribe();
    this.loadState = 'loading';
    this.errorMessage = '';
    this.edits.clear();
    const turn = this.turn;
    const id = this.data.dto.id;
    this.loadSubscription = forkJoin({ head: this.service.detail(id), lines: this.service.lines(this.lineQuery()) }).subscribe({
      next: ({ head, lines }) => {
        if (this.readStopped(turn)) return;
        const result = this.responseAdapter.mutation(head);
        const dto = result.ok ? this.responseAdapter.payload<StockCountDetailDTO>(head) : null;
        if (!dto) {
          this.loadState = 'missing';
          this.errorMessage = result.message ?? '';
        } else if (!this.responseAdapter.mutation(lines).ok) {
          this.loadState = 'error';
        } else {
          this.showHead(dto);
          this.showLines(lines);
          this.loadState = 'ready';
        }
        this.cdr.markForCheck();
      },
      error: () => { this.loadState = 'error'; this.cdr.markForCheck(); },
    });
  }

  /** Tham số trang dòng (StockCountId bắt buộc; Key / Result lọc ở tiêu đề cột). */
  private lineQuery(): Record<string, unknown> {
    const q: Record<string, unknown> = { stockCountId: this.data.dto.id, pageIndex: this.linePage, pageSize: this.linePageSize };
    if (this.lineKey.trim()) q['key'] = this.lineKey.trim();
    if (this.lineResult !== null) q['result'] = this.lineResult;
    return q;
  }

  /** Nạp lại riêng trang dòng (sau đổi trang / lọc). */
  private loadLines(): void {
    this.lineSubscription?.unsubscribe();
    const turn = this.turn;
    this.lineSubscription = this.service.lines(this.lineQuery()).subscribe({
      next: (res) => {
        if (this.readStopped(turn)) return;
        if (this.responseAdapter.mutation(res).ok) this.showLines(res);
        else this.topNote = { tone: 'error', text: this.responseAdapter.mutation(res).message || this.translate.instant('stock-count.form.linesFailed') };
        this.cdr.markForCheck();
      },
      error: () => { this.topNote = { tone: 'error', text: this.translate.instant('stock-count.form.linesFailed') }; this.cdr.markForCheck(); },
    });
  }

  /** Dựng khối thông tin đầu phiếu (ct-info) từ DTO. */
  private showHead(dto: StockCountDetailDTO): void {
    this.detail = dto;
    const user = (u?: { displayName?: string; userName?: string } | null) => u?.displayName || u?.userName || '';
    const row = (key: string, value: unknown, extra: Partial<CtInfoOption> = {}): CtInfoOption => ({ label: this.translate.instant(`stock-count.${key}`), isTranslate: false, value: value === '' ? null : value, ...extra });
    this.info = [
      row('id', dto.id),
      row('countDate', formatDmy(dto.countDate)),
      row('warehouseName', dto.warehouseName),
      row('status', this.translate.instant(this.statusPill[dto.status as 0 | 1 | 2 | 3]?.textKey ?? '')),
      row('reason', dto.reason),
      row('createdUser', user(dto.createdUserObject)),
      ...(dto.submittedUser ? [row('submittedUser', user(dto.submittedUserObject))] : []),
      ...(dto.resolvedUser ? [row('resolvedUser', user(dto.resolvedUserObject))] : []),
    ];
  }

  /** Gán trang dòng và tổng số dòng từ phong bì; dòng đã hiện được ghi nhớ. */
  private showLines(res: unknown): void {
    this.lines = this.responseAdapter.payload<StockCountLineDTO[]>(res) ?? [];
    this.lineTotal = Number((res as { total?: unknown })?.total ?? this.lines.length) || 0;
    this.pageBlocked = false;
    this.buildCountControls();
  }

  /** Dựng ô Số đếm cho các dòng sửa được của trang (validator số đếm của màn + `moneyInput` của lõi); mỗi lần gõ đi qua countInputState. */
  private buildCountControls(): void {
    this.countSubscriptions.unsubscribe();
    this.countSubscriptions = new Subscription();
    this.badInputs.clear();
    const controls: Record<string, FormControl<number | null>> = {};
    for (const line of this.lines) {
      if (!this.editable(line)) continue;
      const control = new FormControl<number | null>(this.current(line).countedQuantity, [(c: AbstractControl): ValidationErrors | null => (countError(c.value) ? { countInvalid: { messageKey: 'stock-count.err.count' } } : null)]);
      controls['c' + line.id] = control;
      this.countSubscriptions.add(control.valueChanges.subscribe(() => this.onCountInput(line, control)));
    }
    this.linesForm = new FormGroup(controls);
    const options: Record<number, ControlOptions> = {};
    for (const line of this.lines) if (controls['c' + line.id]) options[line.id] = new ControlOptions({ form: this.linesForm, key: 'c' + line.id, min: 0 });
    this.countOptions = options;
  }

  /** Một lần gõ ô Số đếm: ô sai ⇒ đánh dấu, GIỮ bản sửa cũ; ô đúng ⇒ ghi vào bản sửa. */
  private onCountInput(line: StockCountLineDTO, control: AbstractControl): void {
    const state = countInputState(control.value, control.errors);
    if (state.bad) { this.badInputs.add(line.id); return; }
    this.badInputs.delete(line.id);
    this.setCount(line, state.value);
  }

  /** Chọn sản phẩm để thêm dòng (ô chọn của lõi phát giá trị thô). */
  pickProduct(value: unknown): void { this.productId = idOrNull(value); }

  /** Ô dòng sửa được (R-12-04-17). */
  editable(line: StockCountLineDTO): boolean { return !!this.detail && lineEditable(this.detail.status, line.result) && this.hasRole(this.data.roleKey?.Edit); }

  /** Đếm mù: có hiện tồn sổ của dòng không. */
  shown(line: StockCountLineDTO): boolean { return stockShown(line); }

  /** Giá trị đang hiện của dòng. */
  current(line: StockCountLineDTO): LineEdit { return currentOf(line, this.edits); }

  /** Dòng có sửa chưa lưu (chấm đánh dấu). */
  edited(line: StockCountLineDTO): boolean { return changedLines([line], this.edits).length > 0; }

  /**
   * Lỗi theo dòng do máy chủ trả (COUNT_INVALID của Lưu nháp / Ghi phiếu): đặt khoá `server` lên ô Số đếm của dòng đang hiện — ô lõi tự đỏ + hiện câu,
   * sửa ô là tự mất (UL34: không hàng chữ lỗi tự vẽ). Dòng không có ô ở trang này: câu đầu đã ở g-note đầu thân (lỗi không thuộc ô đang hiện).
   */
  private showLineErrors(lines: readonly { lineId: number; message: string | null }[] | null | undefined): void {
    for (const [lineId, message] of lineErrorsOf(lines)) placeServerFieldError(this.linesForm, 'c' + lineId, message);
  }

  /** Ghi số đếm vào bản sửa. */
  setCount(line: StockCountLineDTO, value: unknown): void {
    const cur = this.current(line);
    this.edits.set(line.id, { ...cur, countedQuantity: typeof value === 'number' && Number.isFinite(value) ? value : null });
  }

  /** Ghi ghi chú vào bản sửa. */
  setNote(line: StockCountLineDTO, value: unknown): void {
    const cur = this.current(line);
    this.edits.set(line.id, { ...cur, note: typeof value === 'string' ? value : null });
  }

  /** Số kiểu Việt Nam, 3 chữ số thập phân. */
  qty(v: number | null | undefined): string { return v === null || v === undefined ? '—' : formatMoneyVi(v, { maxDecimals: STOCK_COUNT_DECIMALS }); }

  /** Tiền (đồng). */
  money(v: number | null | undefined): string { return v === null || v === undefined ? '—' : formatMoneyVi(v); }

  /** Khoá i18n của kết quả dòng. */
  resultKey(result: number): string { return `stock-count.resultName.${STOCK_COUNT_LINE_RESULT_KEYS[result] ?? 'notPosted'}`; }

  /** Dòng Tồn đã đổi (nền vàng + chữ). */
  isChanged(line: StockCountLineDTO): boolean { return line.result === STOCK_COUNT_LINE_RESULT.StockChanged; }

  /** Đổi trang / cỡ trang: Lưu nháp trước; số đếm sai ⇒ chặn (R-12-04-18). */
  async changePage(event: { pageIndex: number; pageSize: number }): Promise<void> {
    if (this.invalidEdit) { this.blockPageChange(); return; }
    if (this.dirty && !(await this.saveDraft(true))) { this.blockPageChange(false); return; }
    this.linePage = event.pageIndex + 1;
    this.linePageSize = event.pageSize;
    this.loadLines();
  }

  /** Lọc dòng ở tiêu đề cột: cùng luật như đổi trang. */
  async applyLineFilter(): Promise<void> {
    if (this.invalidEdit) { this.pageBlocked = true; return; }
    if (this.dirty && !(await this.saveDraft(true))) return;
    this.linePage = 1;
    this.loadLines();
  }

  /** Chặn đổi trang: đặt lại chỉ số trang của bộ phân trang về trang đang xem (review #39 minor 9). */
  private blockPageChange(showNote = true): void {
    this.pageBlocked = showNote;
    if (this.linePaginator) { this.linePaginator.pageIndex = this.linePage - 1; this.linePaginator.pageSize = this.linePageSize; }
  }

  /** Lưu nháp các dòng đã sửa của trang (mỗi lần bấm một ý định mới — R-12-04-38). `implicit` = lưu ngầm trước lệnh khác: KHÔNG nạp lại trang cũ, gán mốc mới ngay. Trả về true khi đã lưu (hoặc không có gì để lưu). */
  async saveDraft(implicit = false): Promise<boolean> {
    if (!this.detail) return false;
    const lines = changedLines(this.lines, this.edits);
    if (lines.length === 0) return true;
    if (this.invalidEdit || lines.length > STOCK_COUNT_DRAFT_LINES_MAX) return false;
    const draft = { ...statePayload(this.detail, ''), lines };
    const result = await this.submit<StockCountSaveResultDTO>(this.intents.draft, draft, (requestId) => this.service.saveDraft({ ...draft, requestId }), (saved) => saved?.id === this.detail?.id);
    if (result.kind === 'lines') this.showLineErrors(result.saved?.lines);
    if (!result.done || !this.detail) return false;
    // review #39 major 4: lệnh kế tiếp phải mang mốc MỚI ⇒ gán ngay (không chờ nạp lại), ghi giá trị đã lưu vào dòng và bỏ bản sửa.
    this.detail = applySavedStamp(this.detail, result.saved);
    this.lines = mergeSavedLines(this.lines, lines, this.edits);
    this.gSnack.success({ title: this.translate.instant('stock-count.form.draftSaved') });
    if (!implicit) this.reload();
    return true;
  }

  /** Thêm sản phẩm đã chọn (R-12-04-10, 11). */
  async addProduct(): Promise<void> {
    const productId = idOrNull(this.productId);
    if (!this.detail || productId === null || !(await this.saveDraft(true))) return;
    const draft = { ...statePayload(this.detail, ''), productId };
    const result = await this.submit<StockCountSaveResultDTO>(this.intents.add, draft, (requestId) => this.service.addLine({ ...draft, requestId }), (saved) => saved?.id === this.detail?.id);
    if (!result.done) return;
    this.productId = null;
    this.reload();
  }

  /** Thêm mọi sản phẩm theo dõi kho (R-12-04-12). */
  async addAll(): Promise<void> {
    if (!this.detail || !(await this.saveDraft(true))) return;
    const draft = statePayload(this.detail, '');
    const result = await this.submit<StockCountSaveResultDTO>(this.intents.addAll, draft, (requestId) => this.service.addAllLines({ ...draft, requestId }), (saved) => saved?.id === this.detail?.id);
    if (!result.done) return;
    this.gSnack.success({ title: this.translate.instant('stock-count.form.addedAll', { n: result.saved?.addedCount ?? 0 }) });
    this.reload();
  }

  /** Bỏ dòng Chưa ghi / Tồn đã đổi (R-12-04-17, 19). */
  async removeLine(line: StockCountLineDTO): Promise<void> {
    if (!this.detail || !this.editable(line) || !(await this.saveDraft(true))) return;
    const draft = { ...statePayload(this.detail, ''), lineId: line.id };
    const result = await this.submit<StockCountSaveResultDTO>(this.intents.remove, draft, (requestId) => this.service.removeLine({ ...draft, requestId }), (saved) => saved?.id === this.detail?.id);
    if (result.done) this.reload();
  }

  /** Lấy lại tồn (chạy ngay, toast — UI-12-04-5). */
  async refreshStock(): Promise<void> {
    if (!this.detail || !(await this.saveDraft(true))) return;
    const draft = statePayload(this.detail, '');
    const result = await this.submit<StockCountSaveResultDTO>(this.intents.refresh, draft, (requestId) => this.service.refreshStock({ ...draft, requestId }), (saved) => saved?.id === this.detail?.id);
    if (!result.done) return;
    this.gSnack.success({ title: this.translate.instant('stock-count.form.refreshed') });
    this.reload();
  }

  /** K62 Xoá phiếu nháp — M6 xác nhận nguy hiểm (nút không nhận tiêu điểm mặc định). */
  async deleteDraft(): Promise<void> {
    const d = this.detail;
    if (!d || !deleteAllowed(d)) return;
    const turn = this.turn;
    const ok = await this.askConfirm({
      title: this.translate.instant('stock-count.delete.title', { id: d.id }),
      message: this.translate.instant('stock-count.delete.message', { n: d.lineCount }),
      variant: 'danger', icon: 'delete', okLabel: this.translate.instant('stock-count.delete.ok'), cancelLabel: this.translate.instant('stock-count.cancel'),
    });
    if (!ok || this.stopped(turn)) return;
    const draft = statePayload(d, '');
    const result = await this.submit<StockCountSaveResultDTO>(this.intents.delete, draft, (requestId) => this.service.deleteDraft({ ...draft, requestId }), (saved) => saved?.id === d.id);
    if (!result.done) return;
    this.gSnack.success({ title: this.translate.instant('stock-count.delete.done', { id: d.id }) });
    this.close(true);
  }

  /** K61 Ghi phiếu: Lưu nháp trước, M4 xác nhận (không dự báo từng dòng — đếm mù), gửi lệnh KHÔNG mang tồn (R-12-04-21). */
  async post(): Promise<void> {
    if (!this.canPost || !(await this.saveDraft(true))) return;
    const d = this.detail!;
    const turn = this.turn;
    const ok = await this.askConfirm({
      title: this.translate.instant('stock-count.post.title', { id: d.id }),
      message: this.translate.instant('stock-count.post.message', { lines: d.pendingLineCount, warehouse: d.warehouseName, date: formatDmy(d.systemDate) }),
      variant: 'primary', icon: 'task_alt', okLabel: this.translate.instant('stock-count.post.ok'), cancelLabel: this.translate.instant('stock-count.cancel'), focusOk: true,
    });
    if (!ok || this.stopped(turn)) return;
    const draft = postPayload(d, dateOnly(d.systemDate), [], '');
    const result = await this.submit<StockCountSaveResultDTO>(this.intents.post, draft, (requestId) => this.service.post({ ...draft, requestId }), (saved) => saved?.id === d.id);
    this.afterPost(result);
  }

  /** «Xác nhận tồn mới và ghi lại» (R-12-04-34): M5 liệt kê dòng Tồn đã đổi (tồn lúc bắt đầu đếm · tồn lúc ghi · số đếm · lệch mới), lệnh mang tồn lúc ghi đã hiện. */
  async confirmStock(): Promise<void> {
    if (!this.detail || !this.hasRole(this.data.roleKey?.Post) || !(await this.saveDraft(true))) return;
    const d = this.detail;
    const turn = this.turn;
    // review #39 minor 8: đọc HẾT dòng Tồn đã đổi theo trang (100 / trang, trần 1000 = trần một lệnh).
    const changed: StockCountLineDTO[] = [];
    for (let page = 1; page <= STOCK_COUNT_CONFIRM_MAX / 100; page++) {
      const res = await new Promise<unknown>((resolve) => {
        this.service.lines({ stockCountId: d.id, result: STOCK_COUNT_LINE_RESULT.StockChanged, pageIndex: page, pageSize: 100 }).subscribe({ next: resolve, error: () => resolve(null) });
      });
      if (this.readStopped(turn)) return;
      if (!res || !this.responseAdapter.mutation(res).ok) { this.topNote = { tone: 'error', text: this.translate.instant('stock-count.form.linesFailed') }; return; }
      const rows = this.responseAdapter.payload<StockCountLineDTO[]>(res) ?? [];
      changed.push(...rows);
      const total = Number((res as { total?: unknown }).total ?? 0) || 0;
      if (rows.length < 100 || changed.length >= total) break;
    }
    const items = confirmItems(changed);
    if (items.length === 0) { this.reload(); return; }
    const table = changed
      .map((l) => this.translate.instant('stock-count.confirm.row', {
        product: l.productName, expected: this.qty(l.expectedStock), atPosting: this.qty(l.stockAtPosting), counted: this.qty(l.countedQuantity),
        diff: this.qty(l.countedQuantity !== null && l.stockAtPosting !== null ? l.countedQuantity - l.stockAtPosting : null),
      }))
      .join('\n');
    const ok = await this.askConfirm({
      title: this.translate.instant('stock-count.confirm.title'),
      message: `${table}\n\n${this.translate.instant('stock-count.confirm.message')}`,
      variant: 'warn', icon: 'published_with_changes', okLabel: this.translate.instant('stock-count.confirm.ok'), cancelLabel: this.translate.instant('stock-count.cancel'), focusOk: true,
    }, 'dialog-lg');
    if (!ok || this.stopped(turn)) return;
    const draft = postPayload(d, dateOnly(d.systemDate), items, '');
    const result = await this.submit<StockCountSaveResultDTO>(this.intents.confirm, draft, (requestId) => this.service.confirmPost({ ...draft, requestId }), (saved) => saved?.id === d.id);
    this.afterPost(result);
  }

  /** Sau Ghi phiếu / Xác nhận: toast tóm tắt («Phiếu đã chuyển Chờ duyệt» hoặc «Đã ghi X dòng · Khớp Y · …»), nạp lại; lỗi dưới dòng ⇒ giữ trang. */
  private afterPost(result: { done: boolean; kind: string; saved: StockCountSaveResultDTO | null }): void {
    if (result.kind === 'lines') this.showLineErrors(result.saved?.lines);
    if (!result.done) { if (this.reloadable) this.reload(); return; }
    const saved = result.saved;
    const key = saved?.movedToPending ? 'stock-count.post.pending' : 'stock-count.post.summary';
    this.gSnack.success({ title: this.translate.instant(key, summaryParams(saved)) });
    this.reload();
  }

  /** Đóng: còn sửa dở ⇒ hỏi «Bỏ các thay đổi chưa lưu?» (guardUnsaved). */
  async closeGuarded(): Promise<void> {
    if (this.dirty) {
      const ok = await this.askConfirm({
        title: this.translate.instant('stock-count.form.unsavedTitle'), message: this.translate.instant('stock-count.form.unsaved'),
        variant: 'warn', okLabel: this.translate.instant('stock-count.form.discard'), cancelLabel: this.translate.instant('stock-count.cancel'),
      });
      if (!ok) return;
    }
    this.close(true);
  }
}
