// form/stock-count-form.component.ts — M3 «Hộp phiếu kiểm kê khi đếm» (screens.yaml StockCountForm, master-detail-dialog, dialog-3xl; F-12-04 M3, dev duyệt 2026-12-14 L2–L8). CHỈ cho phiếu Nháp; phiếu đã rời Nháp đóng hộp với kết quả `view` để danh sách mở màn xem.
// Đầu hộp «Phiếu kiểm kê [số] · [Kho]» + pill; «Lịch sử» + menu ⋮ (Thêm mọi sản phẩm · Lấy lại tồn · Xoá phiếu nháp — xoá chỉ khi chưa có dòng Đã ghi / Khớp / Bỏ qua). Khối cha ct-info một hàng (Ngày đếm · Người lập · Lý do) + g-note.
// Khối dòng: chip Tất cả · Chưa đếm · Tồn đã đổi + ô tìm + ô «Thêm sản phẩm» (chọn là thêm) + `parts/count-lines` phân trang MÁY CHỦ (SearchLines, 50 / tối đa 100).
// ĐẾM MÙ (DEV CHỐT 1): máy chủ không trả tồn sổ cho dòng chưa ghi nên bảng không có cột tồn (FE không tự tính). Số đếm đã sửa chưa lưu được Lưu nháp TRƯỚC khi đổi trang / chip / ô tìm / Ghi phiếu (R-12-04-18).
// Khi đang lưu / nạp chỉ khoá VÙNG BẢNG (ô tìm, chip giữ tiêu điểm và chữ gõ tiếp); các lượt đổi chip / tìm / trang xếp hàng nối nhau.
// Chân hộp: «Đã đếm x/y» · Đóng · Lưu nháp · Ghi phiếu | Xác nhận tồn mới và ghi lại. Ghi phiếu KHÔNG khoá vì thiếu số đếm: bấm thì lọc «Chưa đếm», báo đỏ ô trống, nhảy tới ô đầu (L6). Đóng khi còn sửa dở ⇒ hỏi.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit, ViewChild } from '@angular/core';
import { AbstractControl, FormControl, FormGroup, ValidationErrors } from '@angular/forms';
import { MatPaginator } from '@angular/material/paginator';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription, firstValueFrom, forkJoin } from 'rxjs';
import { ControlOptions } from '@core/models/app.model';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import { SharedModule } from '@ui/shared.module';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { GListToolbarComponent } from '@ui/advanced-search/g-list-toolbar.component';
import { pageBtn } from '@ui/base/base-main-module.component';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import type { StatusChip } from '@ui/status-chips/status-chips.state';
import { formatMoneyVi } from '@core/utils/money.util';
import type { RequestIntent } from '../../../shared/request-intent.util';
import {
  STOCK_COUNT_CONFIRM_MAX, STOCK_COUNT_DECIMALS, STOCK_COUNT_DRAFT_LINES_MAX, STOCK_COUNT_LINE_RESULT, STOCK_COUNT_PAGE_SIZE, STOCK_COUNT_PAGE_SIZES, STOCK_COUNT_STATUS, STOCK_COUNT_STATUS_PILL, StockCountDTO, StockCountDetailDTO,
  StockCountLineDTO, StockCountSaveResultDTO,
} from '../stock-count.model';
import { StockCountService } from '../stock-count.service';
import { StockCountWriteBase } from '../stock-count.write-base';
import {
  LineEdit, StockCountCountFilter, applySavedStamp, changedLines, confirmItems, countError, countInputState, countLineQuery, currentOf, dateOnly, deleteAllowed, formatDmy, hasInvalidEdit, idOrNull, lineEditable, lineErrorsOf,
  mergeSavedLines, missingNow, pageAfterCounted, pageBeyondEnd, postAllowed, postPayload, statePayload, summaryParams,
} from '../stock-count.util';
import { CountNoteChange, StockCountLinesComponent } from '../parts/count-lines.component';

export interface StockCountFormData { dto: Pick<StockCountDTO, 'id'>; modulePrefix: string; roleKey: any; moduleName?: string }

const COUNT_FILTERS: readonly StockCountCountFilter[] = ['all', 'missing', 'changed'];
/** Lượt đọc dòng bị huỷ (lượt mới / nạp lại thay) — không phải lỗi. */
const CANCELLED = Symbol('cancelled');

@Component({
  selector: 'app-stock-count-form',
  templateUrl: './stock-count-form.component.html',
  imports: [SharedModule, CtSelectForApiComponent, GListToolbarComponent, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, StockCountLinesComponent],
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
  /** Chip đang chọn (Tất cả · Chưa đếm · Tồn đã đổi) và chữ tìm — máy chủ lọc. */
  filter: StockCountCountFilter = 'all';
  search = '';
  chips: StatusChip[] = [];
  readonly statusPill = STOCK_COUNT_STATUS_PILL;
  /** Số đếm / ghi chú đã sửa chưa lưu (theo Id dòng). */
  readonly edits = new Map<number, LineEdit>();
  /** Ghi chú đang gõ (theo Id dòng) — bảng dòng đọc để giữ chữ. */
  readonly notes = new Map<number, string>();
  /** Dòng có sửa chưa lưu (chấm đánh dấu). */
  edited: ReadonlySet<number> = new Set();
  /** Thông báo chặn đổi trang / lọc (R-12-04-18). */
  pageBlocked = false;
  /** Đang nạp lại ngầm (giữ nội dung cũ, khoá thao tác). */
  reloading = false;
  /** Đang nạp trang dòng khác (khoá vùng bảng: số gõ vào dòng cũ lúc này sẽ mất). */
  loadingLines = false;
  /** Hàng đợi các lượt đổi chip / tìm / trang. */
  private moveQueue: Promise<unknown> = Promise.resolve();
  /** Lượt Lưu nháp đang bay — lượt gọi kế chờ nó xong rồi mới xét, không gửi trùng. */
  private draftInFlight: Promise<boolean> | null = null;
  /** Ô «Thêm sản phẩm»: giá trị đang chọn (đặt lại sau khi thêm) + tham số tìm (đổi khi số dòng đổi để danh sách nạp lại). */
  productId: number | null = null;
  productParams: Record<string, string> | null = null;

  /** Ô Số đếm theo dòng: FormGroup + ControlOptions để validator `moneyInput` của ct-money có hiệu lực (A-139 (4); ct-money không chuyển tiếp NG_VALIDATORS ở [ngModel]). */
  linesForm = new FormGroup<Record<string, FormControl<number | null>>>({});
  /** Cấu hình ô Số đếm theo Id dòng. */
  countOptions: Record<number, ControlOptions> = {};
  /** Dòng có ô Số đếm đang sai (chuỗi xấu / ngoài khoảng) — chặn Lưu nháp / đổi trang, KHÔNG xoá số đã lưu. */
  readonly badInputs = new Set<number>();
  /** Đã bấm Ghi phiếu khi còn thiếu ⇒ ô trống báo lỗi. */
  private requireAll = false;
  /** Sản phẩm vừa thêm: đưa con trỏ tới ô đếm của dòng đó sau khi nạp lại. */
  private focusProductId: number | null = null;

  @ViewChild(MatPaginator) linePaginator?: MatPaginator;
  @ViewChild(StockCountLinesComponent) table?: StockCountLinesComponent;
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
  }

  /** Nạp dữ liệu ban đầu. */
  ngOnInit(): void { this.reload(); }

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

  /** Đường dẫn ô chọn sản phẩm. */
  get productApiUrl(): string { return this.service.productSearchUrl; }

  /** Phiếu đang Nháp. */
  get isDraft(): boolean { return this.detail?.status === STOCK_COUNT_STATUS.Draft; }

  /** Chỉ xem (không có quyền sửa). */
  get readonly(): boolean { return !this.isDraft || !this.hasRole(this.data.roleKey?.Edit); }

  /** Số dòng của phiếu. */
  get total(): number { return this.detail?.lineCount ?? 0; }

  /** Khoá vùng bảng dòng: đang gửi lệnh, nạp lại hoặc nạp trang khác. */
  get linesLocked(): boolean { return this.busy || this.reloading || this.loadingLines; }

  /** Số dòng còn chưa đếm (tính cả số vừa gõ chưa lưu). */
  get missing(): number { return missingNow(this.detail?.missingCountLineCount ?? 0, this.lines, this.edits); }

  /** Số dòng Tồn đã đổi. */
  get changedCount(): number { return this.detail?.stockChangedLineCount ?? 0; }

  /** Có sửa dở chưa lưu (hỏi khi đóng / đổi trang). */
  get dirty(): boolean { return changedLines(this.lines, this.edits).length > 0; }

  /** Có số đếm / ghi chú sai đang hiện (chặn Lưu nháp, đổi trang). */
  get invalidEdit(): boolean {
    // ô tiền của lõi gặp chuỗi xấu ⇒ mô hình null + lỗi `moneyInput` (lessons #18): KHÔNG coi là «xoá số đếm».
    return hasInvalidEdit(this.edits, this.badInputs);
  }

  /** Nút Ghi phiếu bật (R-12-04-9, 20): thiếu / sai số đếm KHÔNG khoá nút (L6). */
  get canPost(): boolean { return !this.busy && !!this.detail && postAllowed(this.detail) && this.hasRole(this.data.roleKey?.Post); }

  /** Có dòng Tồn đã đổi ⇒ «Xác nhận tồn mới và ghi lại» thay «Ghi phiếu». */
  get hasStockChanged(): boolean { return this.changedCount > 0; }

  /** Lưu nháp bật. */
  get canSaveDraft(): boolean { return !this.busy && this.isDraft && !this.invalidEdit && this.dirty && this.hasRole(this.data.roleKey?.Edit); }

  /** Chữ khi bảng không có dòng nào khớp. */
  get emptyText(): string { return this.filter === 'missing' && !this.search ? 'stock-count.form.noneMissing' : 'stock-count.form.noneMatched'; }

  /** Nút đầu hộp: Lịch sử (lõi) + ⋮ Thêm mọi sản phẩm · Lấy lại tồn · Xoá phiếu nháp (nguy hiểm, cuối menu — UI-12-04-3). */
  get headerActions() {
    const draft = this.isDraft;
    return [
      ...this.dialogHeaderActions,
      ...(draft && this.total > 0 ? [pageBtn('playlist_add', this.translate.instant('stock-count.form.addAll'), () => void this.addAll(), { role: this.data.roleKey?.Edit, out: false })] : []),
      ...(draft ? [pageBtn('sync', this.translate.instant('stock-count.form.refreshStock'), () => void this.refreshStock(), { role: this.data.roleKey?.Edit, out: false })] : []),
      ...(this.detail && deleteAllowed(this.detail) ? [pageBtn('delete', this.translate.instant('stock-count.form.deleteDraft'), () => void this.deleteDraft(), { role: this.data.roleKey?.Delete, out: false, danger: true } as any)] : []),
    ];
  }

  /** Nạp đầu phiếu + trang dòng hiện tại (bỏ sửa dở). Lần đầu hiện khung xương; nạp lại sau lệnh giữ nội dung cũ tới khi có dữ liệu mới. Phiếu đã rời Nháp ⇒ đóng và mở màn xem. */
  reload(): void {
    this.loadSubscription?.unsubscribe();
    this.lineSubscription?.unsubscribe();
    this.loadingLines = false;
    if (this.loadState === 'ready') this.reloading = true;
    else this.loadState = 'loading';
    this.errorMessage = '';
    const turn = this.turn;
    const id = this.data.dto.id;
    this.loadSubscription = forkJoin({ head: this.service.detail(id), lines: this.service.lines(this.lineQuery()) }).subscribe({
      next: ({ head, lines }) => {
        if (this.readStopped(turn)) return;
        this.reloading = false;
        const result = this.responseAdapter.mutation(head);
        const dto = result.ok ? this.responseAdapter.payload<StockCountDetailDTO>(head) : null;
        if (!dto) {
          this.loadState = 'missing';
          this.errorMessage = result.message ?? '';
        } else if (dto.status !== STOCK_COUNT_STATUS.Draft) {
          this.close('view');
        } else if (!this.responseAdapter.mutation(lines).ok) {
          this.loadState = 'error';
        } else {
          this.edits.clear();
          this.notes.clear();
          this.showHead(dto);
          this.showLines(lines);
          this.loadState = 'ready';
          this.afterReload();
        }
        this.cdr.markForCheck();
      },
      error: () => {
        this.reloading = false;
        if (this.loadState === 'ready') this.topNote = { tone: 'error', text: this.translate.instant('stock-count.form.linesFailed') };
        else this.loadState = 'error';
        this.cdr.markForCheck();
      },
    });
  }

  /** Sau khi nạp lại: chip «Tồn đã đổi» không còn thì về «Tất cả»; dòng vừa thêm thì nhận con trỏ. */
  private afterReload(): void {
    if (this.filter === 'changed' && this.changedCount === 0) { this.filter = 'all'; this.linePage = 1; void this.loadLines(); }
    else if (this.stepBack()) void this.loadLines();
    const productId = this.focusProductId;
    if (productId === null) return;
    this.focusProductId = null;
    const line = this.lines.find((l) => l.productId === productId);
    if (!line) return;
    this.cdr.detectChanges();
    this.table?.focusLine(line.id);
    this.gSnack.success({ title: this.translate.instant('stock-count.form.added', { product: line.productName }) });
  }

  /** Tham số trang dòng theo chip / ô tìm / trang. */
  private lineQuery(): Record<string, unknown> {
    return countLineQuery(this.data.dto.id, this.filter, this.search, this.linePage, this.linePageSize);
  }

  /** Nạp lại riêng trang dòng (sau đổi trang / chip / tìm). Trả true khi có dữ liệu; lượt bị huỷ (lượt mới / nạp lại thay) kết thúc im lặng. */
  private async loadLines(): Promise<boolean> {
    this.lineSubscription?.unsubscribe();
    const turn = this.turn;
    this.loadingLines = true;
    this.cdr.markForCheck();
    const res = await new Promise<unknown>((resolve) => {
      const subscription = this.service.lines(this.lineQuery()).subscribe({ next: resolve, error: () => resolve(null) });
      subscription.add(() => resolve(CANCELLED));
      this.lineSubscription = subscription;
    });
    if (res === CANCELLED || this.readStopped(turn)) return false;
    this.loadingLines = false;
    const ok = !!res && this.responseAdapter.mutation(res).ok;
    if (ok) {
      this.showLines(res);
      if (this.stepBack()) return this.loadLines();
    } else this.topNote = { tone: 'error', text: (res ? this.responseAdapter.mutation(res).message : '') || this.translate.instant('stock-count.form.linesFailed') };
    this.cdr.markForCheck();
    return ok;
  }

  /** Trang đang xem vượt trang cuối ⇒ đặt về trang cuối (trả true để nạp lại). */
  private stepBack(): boolean {
    const back = pageBeyondEnd(this.linePage, this.linePageSize, this.lineTotal, this.lines.length);
    if (back === null) return false;
    this.linePage = back;
    this.syncPaginator();
    return true;
  }

  /** Bộ phân trang giữ chỉ số riêng khi bấm: đặt lại theo trang đang xem. */
  private syncPaginator(): void {
    if (this.linePaginator) { this.linePaginator.pageIndex = this.linePage - 1; this.linePaginator.pageSize = this.linePageSize; }
  }

  /** Dựng khối thông tin đầu phiếu (ct-info) từ DTO; số dòng đổi thì đổi tham số ô chọn sản phẩm. */
  private showHead(dto: StockCountDetailDTO): void {
    this.detail = dto;
    const rev = String(dto.lineCount);
    if (this.productParams?.['rev'] !== rev) this.productParams = { stockCountId: String(dto.id), rev };
    const user = (u?: { displayName?: string; userName?: string } | null) => u?.displayName || u?.userName || '';
    const row = (key: string, value: unknown): CtInfoOption => ({ label: this.translate.instant(`stock-count.${key}`), isTranslate: false, value: value === '' ? null : value });
    this.info = [
      row('countDate', formatDmy(dto.countDate)),
      row('createdUser', user(dto.createdUserObject)),
      row('reason', dto.reason),
    ];
  }

  /** Gán trang dòng và tổng số dòng khớp bộ lọc từ phong bì. */
  private showLines(res: unknown): void {
    this.lines = this.responseAdapter.payload<StockCountLineDTO[]>(res) ?? [];
    this.lineTotal = Number((res as { total?: unknown })?.total ?? this.lines.length) || 0;
    this.pageBlocked = false;
    this.buildCountControls();
    this.refreshMarks();
  }

  /** Dựng ô Số đếm cho các dòng sửa được của trang (validator số đếm của màn + `moneyInput` của lõi); mỗi lần gõ đi qua countInputState. */
  private buildCountControls(): void {
    this.countSubscriptions.unsubscribe();
    this.countSubscriptions = new Subscription();
    this.badInputs.clear();
    const controls: Record<string, FormControl<number | null>> = {};
    for (const line of this.lines) {
      if (!this.editable(line)) continue;
      const control = new FormControl<number | null>(this.current(line).countedQuantity, [(c: AbstractControl): ValidationErrors | null => this.countValidator(c)]);
      controls['c' + line.id] = control;
      this.countSubscriptions.add(control.valueChanges.subscribe(() => this.onCountInput(line, control)));
    }
    this.linesForm = new FormGroup(controls);
    const options: Record<number, ControlOptions> = {};
    for (const line of this.lines) if (controls['c' + line.id]) options[line.id] = new ControlOptions({ form: this.linesForm, key: 'c' + line.id, min: 0 });
    this.countOptions = options;
  }

  /** Số đếm sai (R-12-04-15); ô trống chỉ báo lỗi sau khi bấm Ghi phiếu khi còn thiếu (L6). */
  private countValidator(control: AbstractControl): ValidationErrors | null {
    if (countError(control.value)) return { countInvalid: { messageKey: 'stock-count.err.count' } };
    return this.requireAll && (control.value === null || control.value === '') ? { countRequired: { messageKey: 'stock-count.err.countRequired' } } : null;
  }

  /** Một lần gõ ô Số đếm: ô sai ⇒ đánh dấu, GIỮ bản sửa cũ; ô đúng ⇒ ghi vào bản sửa. */
  private onCountInput(line: StockCountLineDTO, control: AbstractControl): void {
    const state = countInputState(control.value, control.errors);
    if (state.bad) { this.badInputs.add(line.id); return; }
    this.badInputs.delete(line.id);
    this.setCount(line, state.value);
  }

  /** Đánh dấu dòng sửa dở + cập nhật số trên chip (KHÔNG lọc lại: dòng đang gõ không biến khỏi «Chưa đếm»). */
  private refreshMarks(): void {
    this.edited = new Set(changedLines(this.lines, this.edits).map((l) => l.lineId));
    const t = (key: string) => this.translate.instant(key);
    this.chips = [
      { key: 'all', id: null, name: '', count: this.total },
      { key: 'missing', id: 1, name: t('stock-count.form.chipMissing'), count: this.missing },
      ...(this.changedCount ? [{ key: 'changed', id: 2, name: t('stock-count.form.chipChanged'), count: this.changedCount }] : []),
    ];
  }

  readonly isChipActive = (chip: StatusChip): boolean => chip.key === this.filter;

  /** Đổi chip lọc dòng: Lưu nháp trước. */
  async selectChip(chip: StatusChip): Promise<void> {
    const filter = COUNT_FILTERS.find((f) => f === chip.key) ?? 'all';
    await this.moveTo(() => { this.filter = filter; this.linePage = 1; });
  }

  /** Tìm trong phiếu (tên / mã sản phẩm): Lưu nháp trước. So với chữ tìm trong lượt đã xếp hàng — không so với chữ đang áp. */
  async applySearch(value: string): Promise<void> {
    await this.moveTo(() => { this.search = value; this.linePage = 1; }, () => value.trim() !== this.search.trim());
  }

  /** Đổi trang / cỡ trang: Lưu nháp trước; số đếm sai ⇒ chặn (R-12-04-18). */
  async changePage(event: { pageIndex: number; pageSize: number }): Promise<void> {
    await this.moveTo(() => {
      const target = event.pageIndex + 1;
      // lọc «Chưa đếm»: dòng đã đếm của trang này đã rời tập lọc ⇒ lùi trang đích, không nhảy qua dòng chưa xem
      this.linePage = this.filter === 'missing' && event.pageSize === this.linePageSize
        ? pageAfterCounted(target, this.linePage, this.linePageSize, this.lines.filter((l) => l.countedQuantity !== null).length)
        : target;
      this.linePageSize = event.pageSize;
    });
    // bị chặn hoặc trang đích đã lùi: đặt lại chỉ số trang của bộ phân trang (review #39 minor 9)
    this.syncPaginator();
  }

  /** Cửa chung khi đổi chip / tìm / trang — xếp hàng: lượt sau chờ lượt trước lưu và nạp xong (gõ ô tìm trong lúc đang lưu không mất). `needed` xét KHI tới lượt. */
  private moveTo(apply: () => void, needed: () => boolean = () => true): Promise<boolean> {
    const run = this.moveQueue.then(() => (needed() ? this.move(apply) : true));
    this.moveQueue = run.catch(() => false);
    return run;
  }

  /** Ô sai ⇒ chặn; còn sửa dở ⇒ Lưu nháp; xong mới đổi và nạp. Đang nạp lại cả phiếu ⇒ nạp lại theo bộ lọc mới. */
  private async move(apply: () => void): Promise<boolean> {
    if (this.invalidEdit) { this.pageBlocked = true; return false; }
    if (this.dirty && !(await this.saveDraft(true))) return false;
    apply();
    if (this.reloading) this.reload();
    else await this.loadLines();
    return true;
  }

  /** Ô dòng sửa được (R-12-04-17). */
  editable(line: StockCountLineDTO): boolean { return !!this.detail && lineEditable(this.detail.status, line.result) && this.hasRole(this.data.roleKey?.Edit); }

  /** Giá trị đang hiện của dòng — đọc dòng HIỆN HÀNH theo Id: Lưu nháp thay đối tượng dòng, ô Số đếm còn giữ đối tượng cũ (mất ghi chú vừa lưu). */
  current(line: StockCountLineDTO): LineEdit { return currentOf(this.lines.find((l) => l.id === line.id) ?? line, this.edits); }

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
    this.refreshMarks();
  }

  /** Ghi ghi chú vào bản sửa. */
  setNote(change: CountNoteChange): void {
    const cur = this.current(change.line);
    this.notes.set(change.line.id, change.value);
    this.edits.set(change.line.id, { ...cur, note: change.value });
    this.refreshMarks();
  }

  /** Số kiểu Việt Nam, 3 chữ số thập phân. */
  qty(v: number | null | undefined): string { return v === null || v === undefined ? '—' : formatMoneyVi(v, { maxDecimals: STOCK_COUNT_DECIMALS }); }

  /** Lưu nháp các dòng đã sửa của trang (mỗi lần bấm một ý định mới — R-12-04-38). `implicit` = lưu ngầm trước lệnh khác. Không nạp lại trang: ghi giá trị đã lưu vào dòng. Trả về true khi đã lưu (hoặc không có gì để lưu). */
  async saveDraft(implicit = false): Promise<boolean> {
    while (this.draftInFlight) await this.draftInFlight;
    const run = this.sendDraft(implicit);
    this.draftInFlight = run;
    try { return await run; } finally { if (this.draftInFlight === run) this.draftInFlight = null; }
  }

  /** Gửi các dòng đang sửa lên máy chủ (một lệnh); `false` khi còn ô sai, quá trần dòng hoặc máy chủ từ chối. */
  private async sendDraft(implicit: boolean): Promise<boolean> {
    if (!this.detail) return false;
    const lines = changedLines(this.lines, this.edits);
    if (lines.length === 0) return true;
    if (this.invalidEdit || lines.length > STOCK_COUNT_DRAFT_LINES_MAX) return false;
    const draft = { ...statePayload(this.detail, ''), lines };
    const result = await this.submit<StockCountSaveResultDTO>(this.intents.draft, draft, (requestId) => this.service.saveDraft({ ...draft, requestId }), (saved) => saved?.id === this.detail?.id);
    if (result.kind === 'lines') this.showLineErrors(result.saved?.lines);
    if (!result.done || !this.detail) return false;
    // review #39 major 4: lệnh kế tiếp phải mang mốc MỚI ⇒ gán ngay; số «chưa đếm» chỉnh theo các dòng vừa lưu; ghi giá trị đã lưu vào dòng và bỏ bản sửa.
    const missingCountLineCount = this.missing;
    this.detail = { ...applySavedStamp(this.detail, result.saved), missingCountLineCount };
    this.lines = mergeSavedLines(this.lines, lines, this.edits);
    for (const line of lines) this.notes.delete(line.lineId);
    this.refreshMarks();
    if (!implicit) this.gSnack.success({ title: this.translate.instant('stock-count.form.draftSaved') });
    return true;
  }

  /** Chọn sản phẩm là thêm dòng ngay (L5): xong thì về «Tất cả», sang trang cuối (dòng mới có Id lớn nhất) và đưa con trỏ tới ô đếm của dòng. */
  async pickProduct(value: unknown): Promise<void> {
    const productId = idOrNull(value);
    if (productId === null || !this.detail) return;
    this.productId = productId;
    this.cdr.detectChanges();
    const added = !this.busy && (await this.addProduct(productId));
    this.productId = null;   // đổi giá trị ⇒ ô chọn trống lại
    if (added) {
      this.filter = 'all';
      this.search = '';
      this.linePage = Math.max(1, Math.ceil((this.total + 1) / this.linePageSize));
      this.focusProductId = productId;
      this.reload();
    }
    this.cdr.markForCheck();
  }

  /** Thêm một sản phẩm (R-12-04-10, 11). */
  async addProduct(productId: number): Promise<boolean> {
    if (!this.detail || (await this.blockedByInvalid()) || !(await this.saveDraft(true))) return false;
    const draft = { ...statePayload(this.detail, ''), productId };
    const result = await this.submit<StockCountSaveResultDTO>(this.intents.add, draft, (requestId) => this.service.addLine({ ...draft, requestId }), (saved) => saved?.id === this.detail?.id);
    if (!result.done && this.reloadable) this.reload();
    return result.done;
  }

  /** Thêm mọi sản phẩm theo dõi kho (R-12-04-12). */
  async addAll(): Promise<void> {
    if (!this.detail || (await this.blockedByInvalid()) || !(await this.saveDraft(true))) return;
    const draft = statePayload(this.detail, '');
    const result = await this.submit<StockCountSaveResultDTO>(this.intents.addAll, draft, (requestId) => this.service.addAllLines({ ...draft, requestId }), (saved) => saved?.id === this.detail?.id);
    if (!result.done) return;
    this.gSnack.success({ title: this.translate.instant('stock-count.form.addedAll', { n: result.saved?.addedCount ?? 0 }) });
    this.reload();
  }

  /** Bỏ dòng Chưa ghi / Tồn đã đổi (R-12-04-17, 19); dòng đã có số đếm / ghi chú thì hỏi trước. */
  async removeLine(line: StockCountLineDTO): Promise<void> {
    if (!this.detail || !this.editable(line)) return;
    const value = this.current(line);
    if (value.countedQuantity !== null || value.note) {
      const turn = this.turn;
      const ok = await this.askConfirm({
        title: this.translate.instant('stock-count.form.removeTitle'), message: this.translate.instant('stock-count.form.removeMessage', { product: line.productName }),
        variant: 'warn', icon: 'delete_outline', okLabel: this.translate.instant('stock-count.form.removeLine'), cancelLabel: this.translate.instant('stock-count.cancel'),
      });
      if (!ok || this.stopped(turn)) return;
    }
    // ô sai của CHÍNH dòng đang bỏ không chặn việc bỏ nó; ô sai ở dòng khác thì chỉ ra
    if (await this.blockedByInvalid(this.invalidExcept(line.id))) return;
    this.discardEdit(line);
    if (!(await this.saveDraft(true))) return;
    const draft = { ...statePayload(this.detail, ''), lineId: line.id };
    const result = await this.submit<StockCountSaveResultDTO>(this.intents.remove, draft, (requestId) => this.service.removeLine({ ...draft, requestId }), (saved) => saved?.id === this.detail?.id);
    if (result.done) this.reload();
  }

  /** Còn số đếm / ghi chú sai thì lệnh không chạy: nói rõ và đưa con trỏ tới ô sai (không im lặng). */
  private async blockedByInvalid(invalid = this.invalidEdit): Promise<boolean> {
    if (!invalid) return false;
    this.gSnack.warn({ title: this.translate.instant('stock-count.form.fixInvalid') });
    await this.revealFormErrors(this.linesForm);
    const bad = this.lines.find((l) => this.badInputs.has(l.id));
    if (bad) this.table?.focusLine(bad.id);
    return true;
  }

  /** Còn ô sai ở dòng KHÁC dòng này. */
  private invalidExcept(lineId: number): boolean {
    const edits = new Map(this.edits);
    const bad = new Set(this.badInputs);
    edits.delete(lineId);
    bad.delete(lineId);
    return hasInvalidEdit(edits, bad);
  }

  /** Bỏ bản sửa chưa lưu của một dòng (dòng sắp bị bỏ). */
  private discardEdit(line: StockCountLineDTO): void {
    this.edits.delete(line.id);
    this.notes.delete(line.id);
    this.badInputs.delete(line.id);
    this.linesForm.controls['c' + line.id]?.setValue(line.countedQuantity, { emitEvent: false });
    this.refreshMarks();
  }

  /** Lấy lại tồn (chạy ngay, toast — UI-12-04-5). */
  async refreshStock(): Promise<void> {
    if (!this.detail || (await this.blockedByInvalid()) || !(await this.saveDraft(true))) return;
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

  /** Trước khi ghi: ô sai ⇒ nhảy tới ô; còn thiếu số đếm ⇒ chỉ ra dòng thiếu (L6); đủ thì Lưu nháp. */
  private async readyToPost(): Promise<boolean> {
    if (!this.canPost) return false;
    if (this.invalidEdit) { await this.revealFormErrors(this.linesForm); return false; }
    if (this.missing > 0) { await this.showMissing(); return false; }
    return this.saveDraft(true);
  }

  /** Lưu số đang gõ, lọc «Chưa đếm», báo đỏ ô trống và đưa con trỏ tới ô đầu tiên. */
  private async showMissing(): Promise<void> {
    if (!(await this.saveDraft(true))) return;
    this.requireAll = true;
    this.filter = 'missing';
    this.search = '';
    this.linePage = 1;
    if (!(await this.loadLines())) return;
    this.gSnack.warn({ title: this.translate.instant('stock-count.form.countFirst', { n: this.missing }) });
    await this.revealFormErrors(this.linesForm);
  }

  /** K61 Ghi phiếu: Lưu nháp trước, M4 xác nhận (không dự báo từng dòng — đếm mù), gửi lệnh KHÔNG mang tồn (R-12-04-21). */
  async post(): Promise<void> {
    if (!(await this.readyToPost())) return;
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
    if (!(await this.readyToPost())) return;
    const d = this.detail!;
    const turn = this.turn;
    // review #39 minor 8: đọc HẾT dòng Tồn đã đổi theo trang (100 / trang, trần 1000 = trần một lệnh).
    const changed: StockCountLineDTO[] = [];
    for (let page = 1; page <= STOCK_COUNT_CONFIRM_MAX / 100; page++) {
      let res: unknown = null;
      try { res = await firstValueFrom(this.service.lines({ stockCountId: d.id, result: STOCK_COUNT_LINE_RESULT.StockChanged, pageIndex: page, pageSize: 100 })); } catch { res = null; }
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

  /** Sau Ghi phiếu / Xác nhận: toast tóm tắt («Phiếu đã chuyển Chờ duyệt» hoặc «Đã ghi X dòng · Khớp Y · …»); phiếu rời Nháp ⇒ đóng và mở màn xem (L8), còn Nháp ⇒ ở lại; lỗi dưới dòng ⇒ giữ trang. */
  private afterPost(result: { done: boolean; kind: string; saved: StockCountSaveResultDTO | null }): void {
    if (result.kind === 'lines') this.showLineErrors(result.saved?.lines);
    if (!result.done) { if (this.reloadable) this.reload(); return; }
    const saved = result.saved;
    const key = saved?.movedToPending ? 'stock-count.post.pending' : 'stock-count.post.summary';
    this.gSnack.success({ title: this.translate.instant(key, summaryParams(saved)) });
    if (typeof saved?.status === 'number' && saved.status !== STOCK_COUNT_STATUS.Draft) { this.close('view'); return; }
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
