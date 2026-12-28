// parts/revenue-report-page.base.ts — LỚP NỀN CHUNG của sáu trang báo cáo doanh thu (khuôn «xuất sổ / thống kê» của analytics-dashboard; bảy điểm chung UI-15-xx-1…7 của MOD-15).
// Kế thừa BaseMainModuleComponent của lõi (quyền, đổi vai trò, trợ giúp, phân trang qua `searchPage`). Lớp này lo phần GIỐNG NHAU của mọi báo cáo:
//   · ngữ cảnh (GET GetContext: D, ngày mặc định, trần, ô lọc) — chưa có D ⇒ khoá Xem (R-15-01-8); bộ lọc mặc định theo báo cáo; «Đặt lại bộ lọc» KHÔNG chạy lại;
//   · mở màn KHÔNG tự chạy (UI-15-01-3): chỉ «Xem» chụp bộ lọc (`applied`) rồi đọc — Xuất / In / đổi trang dùng bộ lọc ĐÃ chụp (lessons #14);
//   · lỗi máy chủ / quá 60 giây ⇒ không hiện số nào, khoá Xuất / In (R-15-01-35); vượt trần Xuất 50.000 / In 2.000 ⇒ dải g-note dưới hàng lọc (không toast); lỗi nhật ký ⇒ toast (UI-15-01-4, 5);
//   · đổi khách sạn (vai trò) giữa chừng ⇒ bỏ kết quả lượt cũ, dừng sau mỗi `await` (lessons #25 — `mustStop`).
// Bản in: POST PrintPdf (máy chủ ghi nhật ký TRƯỚC, dựng PDF ở Report Service) ⇒ in thẳng tệp pdf (khung ẩn; lỗi ⇒ tải tệp); «Xem bản in»: POST ViewPdf ⇒ hộp xem (viewer DevExpress). Khối in HTML cũ `app-revenue-report-print` còn trong mã nhưng không còn được gọi.

import { DestroyRef, Directive, Injector, OnInit } from '@angular/core';
import { HttpResponse } from '@angular/common/http';
import { ActivatedRoute } from '@angular/router';
import { Observable, Subscription, filter as rxFilter, firstValueFrom, map } from 'rxjs';
import { BaseMainModuleComponent } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { ApiResponseData } from '@core/models/app.model';
import { downloadBlob, fileNameFromContentDisposition } from '@core/utils/download.util';
import { formatNumberText, resolveNumberLocale } from '@core/utils/number-format.util';
import {
  REVENUE_REPORT_KIND, REVENUE_REPORT_PAGE_SIZE, REVENUE_REPORT_PAGE_SIZES, REVENUE_REPORT_ROLE_ACTIONS,
  REVENUE_REPORT_RECONCILIATION, RevenueReportContextDTO, RevenueReportFilter, RevenueReportKind, RevenueReportPageDTO, RevenueReportPageKind, RevenueReportPrintDTO,
} from '../revenue-report.model';
import { RevenueReportService } from '../revenue-report.service';
import {
  RevenueDrill, RevenueReportFilterError, RevenueReportNote, RevenueReportOutputBlock, RevenueReportViewBlock,
  applyDrill, buildOutputCommand, defaultFilter, emptyFilter, failClosedRoleKeys, filterError, filtersDiffer, formatDmy, isLimitMessage, metricText, mustStop, outputBlock, pageNotes,
  readDrill, sttOffset, toDateOnly, toListEnvelope, viewBlock,
} from '../revenue-report.util';
import type { RevenueReportColumnText } from './revenue-report-columns';
import { stableDayDate } from '../../../shared/stable-day-date.util';
import { ReportDrill } from '../../../shared/report-drill.util';
import { ReportPdfFile, printReportPdf } from '../../../shared/report-pdf.util';
import { ReportViewSession, openReportViewer } from '../../../shared/report-view.util';

@Directive()
export abstract class RevenueReportPageBase<Row extends object> extends BaseMainModuleComponent<Row, RevenueReportService> implements OnInit {
  override moduleName = 'RevenueReport';                 // = id adm.RoleController (script sso-110)
  override tableColumnSettingKey = 'RevenueReport';
  override modulePrefix = 'revenue-report';
  override pageSizeOptions = [...REVENUE_REPORT_PAGE_SIZES];   // 20 · 50 · 100 (R-15-01-34)
  override isPathToParrams = false;                      // bộ lọc là tham số CHẠY (bấm Xem), không đọc / ghi URL
  override isChangeUrl = false;

  /** Báo cáo của trang. */
  abstract readonly kind: RevenueReportPageKind;
  /** Hành động quyền của nút «Xuất Excel» (trang đối chiếu có quyền Xuất riêng). */
  readonly exportAction: string = 'Export';
  /** Báo cáo có nút «In» (trang đối chiếu chỉ Xem và Xuất — R-15-11-30). */
  readonly printable: boolean = true;

  /** Ngữ cảnh khách sạn (null = chưa nạp / lỗi). */
  context: RevenueReportContextDTO | null = null;
  contextState: 'loading' | 'ready' | 'failed' = 'loading';
  /** Ô lọc đang chỉnh (chưa áp tới khi bấm Xem). */
  filter: RevenueReportFilter = emptyFilter();
  /** Bộ lọc của lần Xem gần nhất (null = chưa Xem). */
  applied: RevenueReportFilter | null = null;
  /** Đã bấm Xem ít nhất một lần cho khách sạn hiện tại. */
  viewed = false;
  /** Câu lỗi của lần chạy gần nhất (lỗi bộ lọc của máy chủ / REPORT_FAILED) — có thì KHÔNG hiện số. */
  failedMessage = '';
  /** Dải vượt trần Xuất / In (câu máy chủ). */
  limitNote = '';
  /** Đang Xuất / In. */
  running = false;
  /** Bản in đang hiện. */
  printData: RevenueReportPrintDTO | null = null;
  /** Trang kết quả gần nhất (đầu báo cáo, hàng Tổng, cờ Tạm tính). */
  result: RevenueReportPageDTO<Row> | null = null;

  /** Số lượt Xem / đổi ngữ cảnh — kết quả của lượt cũ bị bỏ (lessons #25). */
  protected generation = 0;
  protected destroyed = false;
  private contextSub?: Subscription;
  /** Tham số Dashboard vận hành truyền sang (`?date=`), đọc MỘT lần khi mở màn; dùng xong là hết để đổi khách sạn / nạp lại ô lọc KHÔNG tự Xem lần nữa (D4b; ngoại lệ đồng bộ lại tài khoản: `shared/report-drill.util.ts`). */
  private readonly drill: ReportDrill<RevenueDrill>;

  /** Gắn RevenueReportService vào lớp nền; đánh dấu đã huỷ màn để mọi lượt bất đồng bộ dừng (lessons #25); đọc tham số URL của Dashboard. */
  constructor(injector: Injector) {
    super(injector, RevenueReportService);
    const route = injector.get(ActivatedRoute, null);
    this.drill = new ReportDrill(readDrill((k) => route?.snapshot.queryParamMap.get(k) ?? null));
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; });
  }

  /** Cỡ trang mặc định 50 (R-15-01-34). */
  protected override get defaultPageSize(): number { return REVENUE_REPORT_PAGE_SIZE; }

  /** Khởi tạo lớp nền (quyền, cột) rồi nạp ngữ cảnh khách sạn — KHÔNG tự chạy báo cáo (UI-15-01-3). */
  override ngOnInit() {
    super.ngOnInit();
    this.loadContext(false);
  }

  /** FAIL-CLOSED quyền (RD-75): vai trò khai controller mà thiếu hành động ⇒ khoá không ai có. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, REVENUE_REPORT_ROLE_ACTIONS);
  }

  /** Chưa bấm Xem ⇒ không tải (UI-15-01-3). */
  override searchPage(): void {
    if (!this.viewed || !this.applied) {
      this.isProcess.listDataTable = false;
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /** Đọc một trang báo cáo của bộ lọc đã áp; lượt cũ (đổi khách sạn / Xem lại) bị bỏ; lỗi ⇒ danh sách rỗng + câu lỗi (không số một phần). */
  override searchPageApi(): Observable<any> {
    const gen = this.generation;
    const turn = this.turn;
    const pageIndex = Number(this.params.pageIndex ?? 1);
    const pageSize = Number(this.params.pageSize ?? this.defaultPageSize);
    return this.readPage(this.applied!, pageIndex, pageSize).pipe(
      rxFilter(() => !mustStop(this.destroyed, turn, this.turn, gen, this.generation)),
      map((res) => {
        const outcome = this.responseAdapter.mutation(res);
        const page = outcome.ok ? this.responseAdapter.payload<RevenueReportPageDTO<Row>>(res) ?? null : null;
        this.failedMessage = page ? '' : outcome.message || this.translate.instant('revenue-report.loadFailed');
        this.result = page;
        return toListEnvelope(page, pageIndex);
      }),
    );
  }

  /** Endpoint đọc chính của báo cáo (một trang). */
  protected abstract readPage(applied: RevenueReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<RevenueReportPageDTO<Row>>>;

  /** Hook sau khi nạp ngữ cảnh (M7 nạp ngày đã đóng, M9 nạp đối tác). */
  protected afterContext(_ctx: RevenueReportContextDTO): void { /* màn con ghi đè khi cần */ }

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
        const ctx = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<RevenueReportContextDTO>(res) ?? null : null;
        this.context = ctx;
        this.contextState = ctx ? 'ready' : 'failed';
        if (ctx && !keepFilter) this.filter = defaultFilter(this.kind, ctx);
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

  /** Mở từ Dashboard vận hành (`?date=`): áp ngày vào ô lọc rồi «Xem» đúng MỘT lần (D4b); không có tham số / trang không nhận ⇒ không làm gì (mở màn vẫn KHÔNG tự chạy — UI-15-01-3). */
  private runDrill(): void {
    const drill = this.drill.take();
    const next = applyDrill(this.kind, this.filter, drill, this.systemDate);
    if (!drill || !next) return;
    this.filter = next;
    this.view();
    this.drill.viewed(drill, this.turn, this.applied);
  }

  /** Ngày hệ thống D (`yyyy-MM-dd`) hoặc null. */
  get systemDate(): string | null { return toDateOnly(this.context?.systemDate); }

  /** Số ngày đã đóng (chỉ M7 dùng — mặc định 1 để các màn khác không bị khoá). */
  protected get closedDayCount(): number { return 1; }

  /** Lỗi bộ lọc đang chỉnh (mã) hoặc null. */
  get filterErrorCode(): RevenueReportFilterError | null {
    return filterError(this.kind, this.filter, this.systemDate, this.context?.maxDays ?? 0);
  }

  /** Câu lỗi bộ lọc (khoá i18n) hoặc null. */
  get filterErrorKey(): string | null {
    const code = this.filterErrorCode;
    if (code === 'DATE_AFTER_SYSTEM' && this.kind === REVENUE_REPORT_KIND.Occupancy) return 'revenue-report.err.DATE_AFTER_SYSTEM_OCCUPANCY';   // câu riêng của F-15-01 (MsgOccupancyAfterSystem)
    if (code === 'DATE_AFTER_SYSTEM' && this.kind === REVENUE_REPORT_RECONCILIATION) return 'revenue-report.err.DATE_AFTER_SYSTEM_RECONCILIATION';   // câu riêng của F-15-11
    return code ? `revenue-report.err.${code}` : null;
  }

  /** Lý do khoá Xem (khoá i18n) hoặc null. */
  get viewBlockKey(): string | null {
    const b: RevenueReportViewBlock | null = viewBlock(this.kind, {
      hasIndex: this.hasRole(this.roleKey['Index']), contextState: this.contextState, ctx: this.context, closedDayCount: this.closedDayCount,
      filterError: this.filterErrorCode, running: this.busy,
    });
    return b ? `revenue-report.viewBlock.${b}` : null;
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
    const b: RevenueReportOutputBlock | null = outputBlock(this.viewed, this.failed, this.running || this.busy, this.filterChanged);
    return b ? `revenue-report.block.${b}` : null;
  }

  /** Dòng chú thích dưới bảng (Tạm tính, ngày mở lại, đổi loại phòng). */
  get notes(): RevenueReportNote[] { return pageNotes(this.kind, this.applied?.viewMode ?? 0, this.result); }

  /** Số thứ tự bắt đầu của trang đang xem. */
  get sttStart(): number { return sttOffset(this.params.pageIndex, this.params.pageSize); }

  /** Ô ngày (`ct-date`, `ct-date-range`) nhận Date — cùng ngày cùng MỘT đối tượng, không thì ô ghi lại ở mọi lượt vẽ và treo trang. */
  asDate(day: string | null | undefined): Date | null { return stableDayDate(day ?? null); }

  /** «dd/MM/yyyy». */
  dmy(day: string | null | undefined): string { return formatDmy(day); }

  /** Ngày lớn nhất chọn được = D. */
  get maxDate(): Date | null { return stableDayDate(this.systemDate); }

  /** Ghi ô Từ ngày / Đến ngày / Ngày. */
  setDay(which: 'fromDate' | 'toDate' | 'date', value: unknown): void { this.filter = { ...this.filter, [which]: toDateOnly(value) }; }

  /** Ghi một ô lọc khác. */
  setField<K extends keyof RevenueReportFilter>(key: K, value: RevenueReportFilter[K]): void { this.filter = { ...this.filter, [key]: value }; }

  /** Ghi ô chọn nhiều (mảng số). */
  setIds(key: 'roomTypeIds' | 'serviceTypeIds' | 'partnerGroupIds' | 'partnerIds', value: unknown): void {
    const ids = Array.isArray(value) ? value.map(Number).filter((n) => Number.isFinite(n)) : [];
    this.setField(key, ids);
  }

  /** «Đặt lại bộ lọc»: về mặc định theo D của khách sạn (giữ khách sạn); KHÔNG chạy lại (UI-15-01-2). */
  resetFilter(): void { this.filter = defaultFilter(this.kind, this.context); }

  /** «Xem»: chụp bộ lọc, về trang 1, đọc (UI-15-01-3). */
  view(): void {
    if (this.viewBlockKey) return;
    this.generation++;
    this.applied = { ...this.filter, roomTypeIds: [...this.filter.roomTypeIds], serviceTypeIds: [...this.filter.serviceTypeIds], partnerGroupIds: [...this.filter.partnerGroupIds], partnerIds: [...this.filter.partnerIds] };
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

  /** Chữ một số ngoài bảng: null ⇒ «—» (mẫu 0 — R-15-01-23); `decimals` chữ số lẻ. */
  num(value: number | null | undefined, decimals = 0): string {
    const locale = resolveNumberLocale(this.translate.getCurrentLang());
    return metricText(value, (n) => formatNumberText(n, locale, { min: decimals, max: decimals }));
  }

  /** Thuế suất kèm «%» («8%», «5,5%»): tối đa 2 số lẻ, bỏ số 0 thừa; null ⇒ «—» (review UX 2026-12-24 S2). */
  pct(value: number | null | undefined): string {
    const locale = resolveNumberLocale(this.translate.getCurrentLang());
    return metricText(value, (n) => `${formatNumberText(n, locale, { min: 0, max: 2 })}%`);
  }

  /** Chữ dùng ở cột chữ của bản in / bảng (đã dịch). */
  protected columnText(): RevenueReportColumnText {
    const t = (k: string) => this.translate.instant(`revenue-report.${k}`);
    return { provisional: t('provisional'), yes: t('yes'), no: t('no'), noShift: t('noShift'), shift: t('shiftOf'), matched: t('matched'), mismatched: t('mismatched') };
  }

  /** «Xuất Excel» (POST Export, bộ lọc của lần Xem): tệp ⇒ tải; vượt trần ⇒ dải g-note; lỗi khác (LOG_FAILED…) ⇒ toast đúng câu máy chủ. */
  async exportReport(): Promise<void> {
    if (this.outputBlockKey || !this.applied || !this.hasRole(this.roleKey[this.exportAction])) return;
    const gen = this.generation;
    const turn = this.turn;
    this.running = true;
    this.limitNote = '';
    try {
      const resp = await firstValueFrom(this.requestExportFile(this.applied));
      if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
      const message = await this.saveFile(resp);
      if (message && isLimitMessage(message)) this.limitNote = message;
      else if (message) this.gSnack.error({ title: message });
    } catch {
      if (!mustStop(this.destroyed, turn, this.turn, gen, this.generation)) this.gSnack.error({ title: this.translate.instant('revenue-report.exportFailed') });
    } finally {
      this.running = false;
      this.cdr.markForCheck();
    }
  }

  /** Lệnh Xuất của trang (mặc định: POST Export của sáu báo cáo). */
  protected requestExportFile(applied: RevenueReportFilter): Observable<HttpResponse<Blob>> {
    return this.service.exportReport(buildOutputCommand(this.kind as RevenueReportKind, applied));
  }

  /** Tệp ⇒ tải về, trả ''; JSON từ chối ⇒ trả câu máy chủ. */
  private async saveFile(resp: HttpResponse<Blob>): Promise<string> {
    const fallback = this.translate.instant('revenue-report.exportFailed');
    if (!resp.body) return fallback;
    if ((resp.headers.get('content-type') ?? '').includes('json')) {
      try {
        const env = JSON.parse(await resp.body.text()) as { message?: string };
        return env?.message || fallback;
      } catch {
        return fallback;
      }
    }
    downloadBlob(resp.body, fileNameFromContentDisposition(resp.headers.get('content-disposition'), 'BaoCaoDoanhThu.xlsx'));
    return '';
  }

  /** «In» (POST PrintPdf — máy chủ ghi nhật ký TRƯỚC rồi dựng PDF): in thẳng (khung ẩn; lỗi ⇒ tải tệp). */
  async print(): Promise<void> {
    await this.runPrint(
      (applied) => this.service.printPdf(buildOutputCommand(this.kind as RevenueReportKind, applied)),
      (file: ReportPdfFile) => printReportPdf(file),
    );
  }

  /** «Xem bản in» (POST ViewPdf — cùng quyền, trần và nhật ký với «In»): mở hộp xem trên trình duyệt. */
  async preview(): Promise<void> {
    await this.runPrint(
      (applied) => this.service.viewPdf(buildOutputCommand(this.kind as RevenueReportKind, applied)),
      (session: ReportViewSession) => openReportViewer(this.dialog, session, this.result?.header?.reportName || this.translate.instant('revenue-report.preview')),
    );
  }

  /** Phần chung của «In» và «Xem bản in»: vượt trần ⇒ dải g-note; lỗi khác ⇒ toast đúng câu máy chủ; lượt cũ (đổi khách sạn / Xem lại) bị bỏ. */
  private async runPrint<T>(request: (applied: RevenueReportFilter) => Observable<ApiResponseData<T>>, deliver: (result: T) => void | Promise<void>): Promise<void> {
    if (this.outputBlockKey || !this.applied || !this.hasRole(this.roleKey['Print'])) return;
    const gen = this.generation;
    const turn = this.turn;
    this.running = true;
    this.limitNote = '';
    try {
      const res = await firstValueFrom(request(this.applied));
      if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
      const outcome = this.responseAdapter.mutation(res);
      const result = outcome.ok ? this.responseAdapter.payload<T>(res) ?? null : null;
      if (!result) {
        const message = outcome.message || this.translate.instant('revenue-report.printFailed');
        if (isLimitMessage(message)) this.limitNote = message;
        else this.gSnack.error({ title: message });
        return;
      }
      await deliver(result);
    } catch {
      if (!mustStop(this.destroyed, turn, this.turn, gen, this.generation)) this.gSnack.error({ title: this.translate.instant('revenue-report.printFailed') });
    } finally {
      this.running = false;
      this.cdr.markForCheck();
    }
  }

  /** Đóng khối in. */
  closePrint(): void { this.printData = null; }

  /** Nút trang: chỉ trợ giúp (UI-15-01-7 — không Thêm / Lịch sử). */
  get pageActions() {
    return [this.baseHelpAction];
  }
}
