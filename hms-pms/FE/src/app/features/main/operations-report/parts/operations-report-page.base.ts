// parts/operations-report-page.base.ts — LỚP NỀN CHUNG của sáu trang Báo cáo vận hành (khuôn «xuất sổ / thống kê» của analytics-dashboard; bảy điểm chung UI-15-05-1…7 của MOD-15).
// Cùng cách làm với #46 RevenueReport (lớp nền riêng của module — KHÔNG dùng chung tệp của #46). Kế thừa BaseMainModuleComponent của lõi (quyền, đổi vai trò, trợ giúp, phân trang qua `searchPage`):
//   · ngữ cảnh (GET GetContext: D, ngày mặc định, ô Loại phòng / Kho) — chưa có D ⇒ khoá Xem (R-15-05-8); bộ lọc mặc định theo báo cáo; «Đặt lại bộ lọc» KHÔNG chạy lại;
//   · mở màn KHÔNG tự chạy (UI-15-05-3; Dashboard tự nạp — màn ghi đè): chỉ «Xem» chụp bộ lọc (`applied`) rồi đọc — Xuất / In / đổi trang / hộp chi tiết dùng bộ lọc ĐÃ chụp (lessons #14, #23);
//   · lỗi máy chủ / quá 60 giây ⇒ không hiện số nào, khoá Xuất / In (R-15-05-42); vượt trần Xuất 50.000 / In 2.000 ⇒ dải g-note dưới hàng lọc (không toast); lỗi nhật ký ⇒ toast (UI-15-05-4, 5);
//   · đổi khách sạn (vai trò) giữa chừng ⇒ bỏ kết quả lượt cũ, dừng sau mỗi `await` (lessons #25 — `mustStop`).
// Bản in: POST PrintPdf (máy chủ ghi nhật ký TRƯỚC, dựng PDF ở Report Service) ⇒ in thẳng tệp pdf (khung ẩn; lỗi ⇒ tải tệp). Khối in HTML cũ `app-operations-report-print` còn trong mã nhưng không còn được gọi.

import { DestroyRef, Directive, Injector, OnInit } from '@angular/core';
import { HttpResponse } from '@angular/common/http';
import { ActivatedRoute } from '@angular/router';
import { EMPTY, Observable, Subscription, catchError, filter as rxFilter, firstValueFrom, map, throwError } from 'rxjs';
import { BaseMainModuleComponent } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { ApiResponseData } from '@core/models/app.model';
import { downloadBlob, fileNameFromContentDisposition } from '@core/utils/download.util';
import { formatNumberText, resolveNumberLocale } from '@core/utils/number-format.util';
import { stableDayDate } from '../../../shared/stable-day-date.util';
import { ReportDrill } from '../../../shared/report-drill.util';
import { ReportPdfFile, printReportPdf } from '../../../shared/report-pdf.util';
import {
  OPERATIONS_REPORT_KIND, OPERATIONS_REPORT_PAGE_SIZE, OPERATIONS_REPORT_PAGE_SIZES, OPERATIONS_REPORT_ROLE_ACTIONS,
  OperationsReportContextDTO, OperationsReportFilter, OperationsReportHeaderDTO, OperationsReportPrintDTO,
} from '../operations-report.model';
import { OperationsReportService } from '../operations-report.service';
import {
  OperationsDrill, OperationsReportFilterError, OperationsReportKey, OperationsReportOutputBlock, OperationsReportViewBlock,
  applyDrill, asOfAfterSystem, buildOutputCommand, defaultFilter, emptyFilter, failClosedRoleKeys, filterError, filtersDiffer, formatDmy, hasExport, hasPrint, isLimitMessage, metricText, mustStop,
  outputBlock, readDrill, sttOffset, toDateOnly, toIds, toListEnvelope, viewBlock,
} from '../operations-report.util';

/** Phần chung của mọi kết quả đọc (trang báo cáo, trang Khách đến và đi, báo cáo một khối). */
export interface OperationsReportResult { header?: OperationsReportHeaderDTO | null; rows?: unknown[]; total?: unknown; totalRows?: number; pageIndex?: number; notes?: string[]; }

@Directive()
export abstract class OperationsReportPageBase<Row extends object> extends BaseMainModuleComponent<Row, OperationsReportService> implements OnInit {
  override moduleName = 'OperationsReport';             // = id adm.RoleController (script sso-112)
  override tableColumnSettingKey = 'OperationsReport';
  override modulePrefix = 'operations-report';
  override pageSizeOptions = [...OPERATIONS_REPORT_PAGE_SIZES];   // 20 · 50 · 100 (R-15-05-39)
  override isPathToParrams = false;                      // bộ lọc là tham số CHẠY (bấm Xem), không đọc / ghi URL
  override isChangeUrl = false;

  /** Báo cáo đang xem (Sổ công nợ đổi theo thẻ con). */
  abstract get reportKey(): OperationsReportKey;

  /** Ngữ cảnh khách sạn (null = chưa nạp / lỗi). */
  context: OperationsReportContextDTO | null = null;
  contextState: 'loading' | 'ready' | 'failed' = 'loading';
  /** Ô lọc đang chỉnh (chưa áp tới khi bấm Xem). */
  filter: OperationsReportFilter = emptyFilter();
  /** Bộ lọc của lần Xem gần nhất (null = chưa Xem). */
  applied: OperationsReportFilter | null = null;
  /** Đã bấm Xem ít nhất một lần cho khách sạn hiện tại. */
  viewed = false;
  /** Câu lỗi của lần chạy gần nhất (lỗi bộ lọc của máy chủ / REPORT_FAILED) — có thì KHÔNG hiện số. */
  failedMessage = '';
  /** Dải vượt trần Xuất / In (câu máy chủ). */
  limitNote = '';
  /** Đang Xuất / In. */
  running = false;
  /** Bản in đang hiện. */
  printData: OperationsReportPrintDTO | null = null;
  /** Kết quả gần nhất (đầu báo cáo, hàng Tổng, chú thích). */
  result: OperationsReportResult | null = null;

  /** Số lượt Xem / đổi ngữ cảnh — kết quả của lượt cũ bị bỏ (lessons #25). */
  protected generation = 0;
  protected destroyed = false;
  private contextSub?: Subscription;
  /** Tham số Dashboard truyền sang (`?date=`), đọc MỘT lần khi mở màn; dùng xong là hết để đổi khách sạn / nạp lại ô lọc KHÔNG tự Xem lần nữa (D4b; ngoại lệ đồng bộ lại tài khoản: `shared/report-drill.util.ts`). */
  private readonly drill: ReportDrill<OperationsDrill>;

  /** Gắn OperationsReportService vào lớp nền; đánh dấu đã huỷ màn để mọi lượt bất đồng bộ dừng (lessons #25); đọc tham số URL của Dashboard. */
  constructor(injector: Injector) {
    super(injector, OperationsReportService);
    const route = injector.get(ActivatedRoute, null);
    this.drill = new ReportDrill(readDrill((k) => route?.snapshot.queryParamMap.get(k) ?? null));
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; });
  }

  /** Cỡ trang mặc định 50 (R-15-05-39). */
  protected override get defaultPageSize(): number { return OPERATIONS_REPORT_PAGE_SIZE; }

  /** Khởi tạo lớp nền (quyền, cột) rồi nạp ngữ cảnh khách sạn — KHÔNG tự chạy báo cáo (UI-15-05-3). */
  override ngOnInit() {
    super.ngOnInit();
    this.loadContext(false);
  }

  /** FAIL-CLOSED quyền (RD-75): vai trò khai controller mà thiếu hành động ⇒ khoá không ai có. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, OPERATIONS_REPORT_ROLE_ACTIONS);
  }

  /** Chưa bấm Xem ⇒ không tải (UI-15-05-3). */
  override searchPage(): void {
    if (!this.viewed || !this.applied) {
      this.isProcess.listDataTable = false;
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /**
   * Đọc một trang báo cáo của bộ lọc đã áp; lượt cũ (đổi khách sạn / Xem lại / đổi thẻ) bị bỏ — CẢ phản hồi thành công LẪN lỗi HTTP (lỗi của thẻ cũ về muộn không được bật cờ lỗi của thẻ mới; review 2026-12-24 R12-G b);
   * lỗi của lượt hiện tại ⇒ danh sách rỗng + câu lỗi (không số một phần).
   */
  override searchPageApi(): Observable<any> {
    const gen = this.generation;
    const turn = this.turn;
    const pageIndex = Number(this.params.pageIndex ?? 1);
    const pageSize = Number(this.params.pageSize ?? this.defaultPageSize);
    return this.readPage(this.applied!, pageIndex, pageSize).pipe(
      rxFilter(() => !mustStop(this.destroyed, turn, this.turn, gen, this.generation)),
      map((res) => {
        const outcome = this.responseAdapter.mutation(res);
        const page = outcome.ok ? this.responseAdapter.payload<OperationsReportResult>(res) ?? null : null;
        this.failedMessage = page ? '' : outcome.message || this.translate.instant('operations-report.loadFailed');
        this.result = page;
        this.afterResult(page);
        return toListEnvelope<Row>(page as any, pageIndex, page ? this.pickRows(page) : undefined);
      }),
      catchError((err) => (mustStop(this.destroyed, turn, this.turn, gen, this.generation) ? EMPTY : throwError(() => err))),
    );
  }

  /** Endpoint đọc chính của báo cáo (một trang). */
  protected abstract readPage(applied: OperationsReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<unknown>>;

  /** Dòng của lưới chính trong kết quả (mặc định `rows`; Gom theo đơn ⇒ `groups`). */
  protected pickRows(result: OperationsReportResult): Row[] { return (result.rows ?? []) as Row[]; }

  /** Hook sau mỗi lượt đọc thành công / lỗi (màn ghi bảng phụ). */
  protected afterResult(_result: OperationsReportResult | null): void { /* màn con ghi đè khi cần */ }

  /** Hook sau khi nạp ngữ cảnh (nạp ô Loại phòng / Kho / Đối tác; Dashboard tự nạp). */
  protected afterContext(_ctx: OperationsReportContextDTO): void { /* màn con ghi đè khi cần */ }

  /** Bộ phận (khách sạn) đang dùng — đổi ⇒ dừng mọi lượt đang bay. */
  protected get turn(): unknown { return this.roleContext.currentDepartment; }

  /** Đổi VAI TRÒ (khách sạn khác — lessons #25): bỏ kết quả + lượt đang bay, nạp lại ngữ cảnh, bộ lọc về mặc định; KHÔNG tự chạy (trừ lượt mở từ Dashboard khi khách sạn vẫn thế — `ReportDrill`). «Tải lại tất cả» ⇒ chỉ nạp lại ô lọc. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') {
      if (change.manual) this.loadContext(true);
      return;
    }
    this.drill.accountSynced(this.turn, this.applied);
    this.generation++;
    this.viewed = false;
    this.applied = null;
    this.result = null;
    this.failedMessage = '';
    this.limitNote = '';
    this.printData = null;
    this.running = false;
    this.listData = [];
    this.loadError = false;
    this.isProcess.listDataTable = false;
    this.resetOnContext();
    this.loadContext(false);
  }

  /** Hook dọn dữ liệu riêng của màn khi đổi khách sạn. */
  protected resetOnContext(): void { /* màn con ghi đè khi cần */ }

  /** Nạp ngữ cảnh; `keepFilter` = giữ ô lọc đang chỉnh (chỉ nạp lại danh mục). */
  protected loadContext(keepFilter: boolean): void {
    this.contextSub?.unsubscribe();
    if (!this.hasRole(this.roleKey['Index'])) { this.contextState = 'failed'; return; }
    const turn = this.turn;
    const gen = this.generation;
    this.contextState = 'loading';
    this.contextSub = this.service.context().subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        const ctx = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<OperationsReportContextDTO>(res) ?? null : null;
        this.context = ctx;
        this.contextState = ctx ? 'ready' : 'failed';
        if (ctx && !keepFilter) this.filter = defaultFilter(this.reportKey, ctx);
        if (ctx) this.afterContext(ctx);
        if (ctx && !keepFilter) this.runDrill();
        this.cdr.markForCheck();
      },
      error: () => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        this.contextState = 'failed';
        this.cdr.markForCheck();
      },
    });
  }

  /** Mở từ Dashboard (`?date=`): áp ngày vào ô lọc rồi «Xem» đúng MỘT lần (D4b); không có tham số / trang không nhận ⇒ không làm gì (mở màn vẫn KHÔNG tự chạy — UI-15-05-3). */
  private runDrill(): void {
    const drill = this.drill.take();
    const next = applyDrill(this.reportKey, this.filter, drill);
    if (!drill || !next) return;
    this.filter = next;
    this.view();
    this.drill.viewed(drill, this.turn, this.applied);
  }

  /** Ngày hệ thống D (`yyyy-MM-dd`) hoặc null. */
  get systemDate(): string | null { return toDateOnly(this.context?.systemDate); }

  /** Lỗi bộ lọc đang chỉnh (mã) hoặc null. */
  get filterErrorCode(): OperationsReportFilterError | null { return filterError(this.reportKey, this.filter, this.systemDate); }

  /** Câu lỗi bộ lọc (khoá i18n) hoặc null — câu Đến ngày / Ngày sau D theo báo cáo (MsgStockAfterSystem · MsgDayAfterSystem · MsgToAfterSystem của BE). */
  get filterErrorKey(): string | null {
    const code = this.filterErrorCode;
    if (code === 'DATE_AFTER_SYSTEM' && this.reportKey === OPERATIONS_REPORT_KIND.Stock) return 'operations-report.err.DATE_AFTER_SYSTEM_STOCK';
    if (code === 'DATE_AFTER_SYSTEM' && (this.reportKey === OPERATIONS_REPORT_KIND.DailyFlash || this.reportKey === 'dashboard')) return 'operations-report.err.DATE_AFTER_SYSTEM_DAY';
    return code ? `operations-report.err.${code}` : null;
  }

  /** Đến ngày của City Ledger sau D ⇒ chú thích (không chặn — R-15-05-31). */
  get asOfNote(): boolean { return asOfAfterSystem(this.reportKey, this.filter, this.systemDate); }

  /** Lý do khoá Xem (khoá i18n) hoặc null. */
  get viewBlockKey(): string | null { return this.blockKeyOf(this.busy); }

  /** Lý do khoá Xem với cờ «đang đọc» cho trước (khoá i18n) hoặc null; `running = false` ⇒ chỉ xét quyền / ngữ cảnh / ô lọc (đọc lại đè lượt đang bay — `restartView`). */
  private blockKeyOf(running: boolean): string | null {
    const b: OperationsReportViewBlock | null = viewBlock({
      hasIndex: this.hasRole(this.roleKey['Index']), contextState: this.contextState, ctx: this.context, filterError: this.filterErrorCode, running,
    });
    return b ? `operations-report.viewBlock.${b}` : null;
  }

  /** Đang đọc báo cáo của lần Xem (khoá Xem / Xuất / In). */
  protected get busy(): boolean { return this.isProcess.listDataTable && this.viewed; }

  /** Đã bấm «Xem», số mới chưa về: bảng là khung xương, khối giữ nguyên chiều cao (`pmsHoldHeight`). Lật trang thì không tính (dòng cũ còn đó). */
  get waiting(): boolean { return this.viewed && this.isProcess.listDataTable && !this.result; }

  /** «Số liệu lúc» của lần Xem gần nhất (ISO) hoặc null. */
  get dataAt(): string | null { return this.result?.header?.dataAt ?? null; }

  /** Lần chạy gần nhất lỗi (câu máy chủ hoặc lỗi mạng). */
  get failed(): boolean { return !!this.failedMessage || this.loadError; }

  /** Ô lọc đang chỉnh KHÁC bộ lọc của lần Xem (S8): Xuất / In khoá + nhắc «bấm Xem để cập nhật» — tệp luôn theo bộ lọc ĐÃ Xem. */
  get filterChanged(): boolean { return this.viewed && filtersDiffer(this.applied, this.filter); }

  /** Lý do khoá Xuất / In (khoá i18n) hoặc null. */
  get outputBlockKey(): string | null {
    const b: OperationsReportOutputBlock | null = outputBlock(this.viewed, this.failed, this.running || this.busy, this.filterChanged);
    return b ? `operations-report.block.${b}` : null;
  }

  /** Nút Xuất Excel hiện không (báo cáo có Xuất + quyền Export). */
  get showExport(): boolean { return hasExport(this.reportKey) && this.hasRole(this.roleKey['Export']); }

  /** Nút In hiện không (báo cáo có In + quyền Print). */
  get showPrint(): boolean { return hasPrint(this.reportKey) && this.hasRole(this.roleKey['Print']); }

  /** Chú thích của máy chủ dưới bảng (R-15-05-24, R-15-09-19, R-15-12-15). */
  get notes(): string[] { return this.result?.notes ?? []; }

  /** Số thứ tự bắt đầu của trang đang xem. */
  get sttStart(): number { return sttOffset(this.params.pageIndex, this.params.pageSize); }

  /** Ô ngày (`ct-date`, `ct-date-range`) nhận Date — Date ỔN ĐỊNH theo ngày: Date mới mỗi lượt kiểm làm `[ngModel]` lặp kiểm thay đổi vô hạn (treo màn 2026-12-03). */
  asDate(day: string | null | undefined): Date | null { return stableDayDate(day); }

  /** «dd/MM/yyyy». */
  dmy(day: string | null | undefined): string { return formatDmy(day); }

  /** Ngày lớn nhất chọn được = D. */
  get maxDate(): Date | null { return stableDayDate(this.systemDate); }

  /** Ghi một ô ngày. */
  setDay(which: 'fromDate' | 'toDate' | 'date' | 'asOfDate', value: unknown): void { this.filter = { ...this.filter, [which]: toDateOnly(value) }; }

  /** Ghi một ô lọc khác. */
  setField<K extends keyof OperationsReportFilter>(key: K, value: OperationsReportFilter[K]): void { this.filter = { ...this.filter, [key]: value }; }

  /** Ghi ô chọn nhiều (mảng số). */
  setIds(key: 'statuses' | 'roomTypeIds' | 'warehouseIds', value: unknown): void { this.setField(key, toIds(value)); }

  /** «Đặt lại bộ lọc»: về mặc định theo D của khách sạn (giữ khách sạn); KHÔNG chạy lại (UI-15-05-2). */
  resetFilter(): void { this.filter = defaultFilter(this.reportKey, this.context); }

  /** Chụp bộ lọc (sao chép mảng — đổi ô sau khi Xem không làm lệch lần Xem — lessons #14). */
  protected snapshot(f: OperationsReportFilter): OperationsReportFilter {
    return { ...f, keyword: (f.keyword ?? '').trim(), statuses: [...f.statuses], roomTypeIds: [...f.roomTypeIds], warehouseIds: [...f.warehouseIds] };
  }

  /** «Xem»: chụp bộ lọc, về trang 1, đọc (UI-15-05-3). Đang đọc (lượt trước chưa về) ⇒ khoá, không làm gì. */
  view(): void {
    if (this.viewBlockKey) return;
    this.runView();
  }

  /**
   * Đọc lại NGAY theo ô lọc mới dù lượt Xem trước còn đang bay — dùng khi người dùng đổi thẻ nhanh (Khách đến ↔ Khách đi; review 2026-12-24 R12-G b): `view()` bị khoá bởi «đang đọc»
   * nên thẻ mới không được đọc mà phản hồi của thẻ CŨ về sau lại hiện dưới thẻ mới. Ở đây lượt cũ bị BỎ (`generation` tăng ⇒ bộ lọc ở `searchPageApi` bỏ phản hồi cũ, `searchPage` huỷ đăng ký cũ)
   * và lượt SAU CÙNG thắng. Vẫn khoá khi thiếu quyền / ngữ cảnh / ô lọc lỗi (không đọc gì).
   */
  protected restartView(): void {
    if (this.blockKeyOf(false)) return;
    this.runView();
  }

  /** Thân chung của «Xem» / đọc lại: số lượt + 1, chụp bộ lọc, xoá kết quả cũ, đọc. */
  private runView(): void {
    this.generation++;
    this.applied = this.snapshot(this.filter);
    this.viewed = true;
    this.result = null;
    this.failedMessage = '';
    this.limitNote = '';
    this.printData = null;
    this.onView();
  }

  /** Phần đọc của «Xem» (mặc định: lưới chính về trang 1). */
  protected onView(): void { this.search(); }

  /** «Thử lại» sau lỗi: chạy lại với bộ lọc đã áp. */
  retry(): void {
    if (!this.applied) return;
    this.failedMessage = '';
    this.onView();
  }

  /** Chữ một số ngoài bảng: null ⇒ «—» (mẫu 0); `decimals` chữ số lẻ. */
  num(value: number | null | undefined, decimals = 0): string {
    const locale = resolveNumberLocale(this.translate.getCurrentLang());
    return metricText(value, (n) => formatNumberText(n, locale, { min: decimals, max: decimals }));
  }

  /** «Xuất Excel» (POST Export, bộ lọc của lần Xem): tệp ⇒ tải; vượt trần ⇒ dải g-note; lỗi khác (LOG_FAILED…) ⇒ toast đúng câu máy chủ. */
  async exportReport(): Promise<void> {
    const key = this.reportKey;
    if (this.outputBlockKey || !this.applied || !this.showExport || key === 'dashboard') return;
    const gen = this.generation;
    const turn = this.turn;
    this.running = true;
    this.limitNote = '';
    try {
      const resp = await firstValueFrom(this.service.exportReport(buildOutputCommand(key, this.applied)));
      if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
      const message = await this.saveFile(resp);
      if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
      if (message && isLimitMessage(message)) this.limitNote = message;
      else if (message) this.gSnack.error({ title: message });
    } catch {
      if (!mustStop(this.destroyed, turn, this.turn, gen, this.generation)) this.gSnack.error({ title: this.translate.instant('operations-report.exportFailed') });
    } finally {
      this.running = false;
      this.cdr.markForCheck();
    }
  }

  /** Tệp ⇒ tải về, trả ''; JSON từ chối ⇒ trả câu máy chủ. */
  private async saveFile(resp: HttpResponse<Blob>): Promise<string> {
    const fallback = this.translate.instant('operations-report.exportFailed');
    if (!resp.body) return fallback;
    if ((resp.headers.get('content-type') ?? '').includes('json')) {
      try {
        const env = JSON.parse(await resp.body.text()) as { message?: string };
        return env?.message || fallback;
      } catch {
        return fallback;
      }
    }
    downloadBlob(resp.body, fileNameFromContentDisposition(resp.headers.get('content-disposition'), 'BaoCaoVanHanh.xlsx'));
    return '';
  }

  /** «In» (POST PrintPdf — máy chủ ghi nhật ký TRƯỚC rồi dựng PDF): in thẳng (khung ẩn; lỗi ⇒ tải tệp); vượt trần ⇒ dải g-note; lỗi khác ⇒ toast đúng câu máy chủ. */
  async print(): Promise<void> {
    const key = this.reportKey;
    if (this.outputBlockKey || !this.applied || !this.showPrint || key === 'dashboard') return;
    const gen = this.generation;
    const turn = this.turn;
    this.running = true;
    this.limitNote = '';
    try {
      const res = await firstValueFrom(this.service.printPdf(buildOutputCommand(key, this.applied)));
      if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
      const outcome = this.responseAdapter.mutation(res);
      const file = outcome.ok ? this.responseAdapter.payload<ReportPdfFile>(res) ?? null : null;
      if (!file) {
        const message = outcome.message || this.translate.instant('operations-report.printFailed');
        if (isLimitMessage(message)) this.limitNote = message;
        else this.gSnack.error({ title: message });
        return;
      }
      printReportPdf(file);
    } catch {
      if (!mustStop(this.destroyed, turn, this.turn, gen, this.generation)) this.gSnack.error({ title: this.translate.instant('operations-report.printFailed') });
    } finally {
      this.running = false;
      this.cdr.markForCheck();
    }
  }

  /** Đóng khối in. */
  closePrint(): void { this.printData = null; }

  /** Nút trang: chỉ trợ giúp (UI-15-05-7 — không Thêm / Lịch sử). */
  get pageActions() {
    return [this.baseHelpAction];
  }
}
