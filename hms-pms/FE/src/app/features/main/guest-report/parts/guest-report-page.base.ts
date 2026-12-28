// parts/guest-report-page.base.ts — LỚP NỀN CHUNG của sáu trang Báo cáo khách (khuôn «xuất sổ / thống kê» của analytics-dashboard; bảy điểm chung UI-15-xx-1…7 của MOD-15 — khuôn #46 / #47, lớp nền
// RIÊNG của module, KHÔNG dùng chung tệp của module khác). Kế thừa BaseMainModuleComponent của lõi (quyền, đổi vai trò, trợ giúp, phân trang qua `searchPage`):
//   · ngữ cảnh (GET GetContext: D, ngày mặc định, ô lọc) — chưa có D ⇒ khoá Xem (R-15-14-5); «Đặt lại bộ lọc» KHÔNG chạy lại;
//   · mở màn KHÔNG tự chạy (UI-15-14-3): chỉ «Xem» chụp bộ lọc (`applied`) rồi đọc — Xuất / In / đổi trang / hộp chi tiết dùng bộ lọc ĐÃ chụp (lessons #14, #23);
//   · đang tính quá 10 giây ⇒ chữ chờ (UI-15-xx chung); lỗi máy chủ / quá 60 giây ⇒ g-error-state, không hiện số nào, khoá Xuất / In (R-15-14-28); vượt trần Xuất 50.000 / In 2.000 ⇒ dải g-note;
//   · đổi khách sạn (vai trò) giữa chừng ⇒ bỏ kết quả lượt cũ, dừng sau mỗi `await` (lessons #25 — `mustStop`).
// Bản in: POST PrintPdf (máy chủ ghi nhật ký TRƯỚC, dựng PDF ở Report Service) ⇒ in thẳng tệp pdf (khung ẩn; lỗi ⇒ tải tệp). Khối in HTML cũ `app-guest-report-print` còn trong mã nhưng không còn được gọi.

import { DestroyRef, Directive, Injector, OnInit } from '@angular/core';
import { HttpResponse } from '@angular/common/http';
import { Observable, Subscription, filter as rxFilter, finalize, firstValueFrom, map } from 'rxjs';
import { BaseMainModuleComponent } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { ApiResponseData } from '@core/models/app.model';
import { downloadBlob, fileNameFromContentDisposition } from '@core/utils/download.util';
import { formatNumberText, resolveNumberLocale } from '@core/utils/number-format.util';
import {
  GUEST_REPORT_PAGE_SIZE, GUEST_REPORT_PAGE_SIZES, GUEST_REPORT_ROLE_ACTIONS, GUEST_REPORT_SLOW_MS,
  GuestReportContextDTO, GuestReportFilter, GuestReportHeaderDTO, GuestReportKind, GuestReportPrintDTO,
} from '../guest-report.model';
import { GuestReportService } from '../guest-report.service';
import {
  GuestReportFilterError, buildOutputCommand, defaultFilter, emptyFilter, failClosedRoleKeys, filterError, filtersDiffer, formatDmy, isLimitMessage, metricText, mustStop, outputBlock,
  sttOffset, toDateOnly, toIds, toListEnvelope, viewBlock,
} from '../guest-report.util';
import { stableDayDate } from '../../../shared/stable-day-date.util';
import { ReportPdfFile, printReportPdf } from '../../../shared/report-pdf.util';

/** Phần chung của mọi kết quả đọc. */
export interface GuestReportResult { header?: GuestReportHeaderDTO | null; rows?: unknown[]; total?: unknown; totalRows?: number; pageIndex?: number; }

@Directive()
export abstract class GuestReportPageBase<Row extends object> extends BaseMainModuleComponent<Row, GuestReportService> implements OnInit {
  override moduleName = 'GuestReport';                  // = id adm.RoleController (script sso-114)
  override tableColumnSettingKey = 'GuestReport';
  override modulePrefix = 'guest-report';
  override pageSizeOptions = [...GUEST_REPORT_PAGE_SIZES];   // 20 · 50 · 100 (DC-14)
  override isPathToParrams = false;                      // bộ lọc là tham số CHẠY (bấm Xem), không đọc / ghi URL
  override isChangeUrl = false;

  /** Báo cáo của trang. */
  abstract readonly kind: GuestReportKind;

  /** Ngữ cảnh khách sạn (null = chưa nạp / lỗi). */
  context: GuestReportContextDTO | null = null;
  contextState: 'loading' | 'ready' | 'failed' = 'loading';
  /** Ô lọc đang chỉnh (chưa áp tới khi bấm Xem). */
  filter: GuestReportFilter = emptyFilter();
  /** Bộ lọc của lần Xem gần nhất (null = chưa Xem). */
  applied: GuestReportFilter | null = null;
  /** Đã bấm Xem ít nhất một lần cho khách sạn hiện tại. */
  viewed = false;
  /** Câu lỗi của lần chạy gần nhất — có thì KHÔNG hiện số. */
  failedMessage = '';
  /** Dải vượt trần Xuất / In (câu máy chủ). */
  limitNote = '';
  /** Đang Xuất / In. */
  running = false;
  /** Đang tính quá 10 giây ⇒ chữ chờ. */
  slow = false;
  /** Bản in đang hiện. */
  printData: GuestReportPrintDTO | null = null;
  /** Kết quả gần nhất (đầu báo cáo, hàng Tổng). */
  result: GuestReportResult | null = null;

  /** Số lượt Xem / đổi ngữ cảnh — kết quả của lượt cũ bị bỏ (lessons #25). */
  protected generation = 0;
  protected destroyed = false;
  private contextSub?: Subscription;
  private slowTimer: ReturnType<typeof setTimeout> | null = null;

  /** Gắn GuestReportService vào lớp nền; đánh dấu đã huỷ màn để mọi lượt bất đồng bộ dừng (lessons #25). */
  constructor(injector: Injector) {
    super(injector, GuestReportService);
    injector.get(DestroyRef).onDestroy(() => { this.destroyed = true; this.stopSlow(); });
  }

  /** Cỡ trang mặc định 50. */
  protected override get defaultPageSize(): number { return GUEST_REPORT_PAGE_SIZE; }

  /** Khởi tạo lớp nền (quyền, cột) rồi nạp ngữ cảnh — KHÔNG tự chạy báo cáo. */
  override ngOnInit() {
    super.ngOnInit();
    this.loadContext(false);
  }

  /** FAIL-CLOSED quyền (RD-75): vai trò khai controller mà thiếu hành động ⇒ khoá không ai có. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared, GUEST_REPORT_ROLE_ACTIONS);
  }

  /** Chưa bấm Xem ⇒ không tải. */
  override searchPage(): void {
    if (!this.viewed || !this.applied) {
      this.isProcess.listDataTable = false;
      this.cdr.markForCheck();
      return;
    }
    super.searchPage();
  }

  /** Đọc một trang của bộ lọc đã áp; lượt cũ bị bỏ; lỗi ⇒ danh sách rỗng + câu lỗi (không số một phần); quá 10 giây ⇒ chữ chờ. */
  override searchPageApi(): Observable<any> {
    const gen = this.generation;
    const turn = this.turn;
    const pageIndex = Number(this.params.pageIndex ?? 1);
    const pageSize = Number(this.params.pageSize ?? this.defaultPageSize);
    this.startSlow();
    return this.readPage(this.applied!, pageIndex, pageSize).pipe(
      finalize(() => this.stopSlow()),
      rxFilter(() => !mustStop(this.destroyed, turn, this.turn, gen, this.generation)),
      map((res) => {
        const outcome = this.responseAdapter.mutation(res);
        const page = outcome.ok ? this.responseAdapter.payload<GuestReportResult>(res) ?? null : null;
        this.failedMessage = page ? '' : outcome.message || this.translate.instant('guest-report.loadFailed');
        this.result = this.mergeResult(page);
        this.afterResult(page);
        return toListEnvelope<Row>(page as any, pageIndex);
      }),
    );
  }

  /** Endpoint đọc chính của báo cáo (một trang). */
  protected abstract readPage(applied: GuestReportFilter, pageIndex: number, pageSize: number): Observable<ApiResponseData<unknown>>;

  /** Gộp kết quả trang mới với kết quả cũ (lật trang F-15-17 / 18 / 19: giữ hàng Tổng + bảng tổng của lần gọi đầu). Mặc định: thay hẳn. */
  protected mergeResult(page: GuestReportResult | null): GuestReportResult | null { return page; }

  /** Hook sau mỗi lượt đọc. */
  protected afterResult(_result: GuestReportResult | null): void { /* màn con ghi đè khi cần */ }

  /** Hook sau khi nạp ngữ cảnh. */
  protected afterContext(_ctx: GuestReportContextDTO): void { /* màn con ghi đè khi cần */ }

  /** Bộ phận (khách sạn) đang dùng — đổi ⇒ dừng mọi lượt đang bay. */
  protected get turn(): unknown { return this.roleContext.currentDepartment; }

  /** Bật chữ chờ sau 10 giây đang tính. */
  private startSlow(): void {
    this.stopSlow();
    this.slowTimer = setTimeout(() => { this.slow = true; this.cdr.markForCheck(); }, GUEST_REPORT_SLOW_MS);
  }

  /** Tắt chữ chờ. */
  private stopSlow(): void {
    if (this.slowTimer) clearTimeout(this.slowTimer);
    this.slowTimer = null;
    this.slow = false;
  }

  /** Đổi VAI TRÒ (khách sạn khác — lessons #25): bỏ kết quả + lượt đang bay, nạp lại ngữ cảnh, bộ lọc về mặc định; KHÔNG tự chạy. «Tải lại tất cả» ⇒ chỉ nạp lại ô lọc. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account') {
      if (change.manual) this.loadContext(true);
      return;
    }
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
    this.stopSlow();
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
        const ctx = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<GuestReportContextDTO>(res) ?? null : null;
        this.context = ctx;
        this.contextState = ctx ? 'ready' : 'failed';
        if (ctx && !keepFilter) this.filter = defaultFilter(this.kind, ctx);
        if (ctx) this.afterContext(ctx);
        this.cdr.markForCheck();
      },
      error: () => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        this.contextState = 'failed';
        this.cdr.markForCheck();
      },
    });
  }

  /** Ngày hệ thống D (`yyyy-MM-dd`) hoặc null. */
  get systemDate(): string | null { return toDateOnly(this.context?.systemDate); }

  /** Lỗi bộ lọc đang chỉnh (mã) hoặc null. */
  get filterErrorCode(): GuestReportFilterError | null { return filterError(this.kind, this.filter, this.systemDate); }

  /** Câu lỗi bộ lọc (khoá i18n) hoặc null. */
  get filterErrorKey(): string | null {
    const code = this.filterErrorCode;
    return code ? `guest-report.err.${code}` : null;
  }

  /** Lý do khoá Xem (khoá i18n) hoặc null. */
  get viewBlockKey(): string | null {
    const b = viewBlock({ hasIndex: this.hasRole(this.roleKey['Index']), contextState: this.contextState, ctx: this.context, filterError: this.filterErrorCode, running: this.busy });
    return b ? `guest-report.viewBlock.${b}` : null;
  }

  /** Đang đọc báo cáo của lần Xem (khoá Xem / Xuất / In). */
  protected get busy(): boolean { return this.isProcess.listDataTable && this.viewed; }

  /** Đã bấm «Xem», số mới chưa về: bảng là khung xương, khối giữ nguyên chiều cao (`pmsHoldHeight`). Lật trang thì không tính (dòng cũ còn đó). */
  get waiting(): boolean { return this.viewed && this.isProcess.listDataTable && !this.result; }

  /** «Số liệu lúc» của lần Xem gần nhất (ISO) hoặc null. */
  get dataAt(): string | null { return this.result?.header?.dataAt ?? null; }

  /** Lần chạy gần nhất lỗi. */
  get failed(): boolean { return !!this.failedMessage || this.loadError; }

  /** Ô lọc đang chỉnh KHÁC bộ lọc của lần Xem (S8): Xuất / In khoá + nhắc «bấm Xem để cập nhật» — tệp luôn theo bộ lọc ĐÃ Xem. */
  get filterChanged(): boolean { return this.viewed && filtersDiffer(this.applied, this.filter); }

  /** Lý do khoá Xuất / In (khoá i18n) hoặc null. */
  get outputBlockKey(): string | null {
    const b = outputBlock(this.viewed, this.failed, this.running || this.busy, this.filterChanged);
    return b ? `guest-report.block.${b}` : null;
  }

  /** Nút Xuất Excel hiện không (quyền Export). */
  get showExport(): boolean { return this.hasRole(this.roleKey['Export']); }

  /** Nút In hiện không (quyền Print). */
  get showPrint(): boolean { return this.hasRole(this.roleKey['Print']); }

  /** Chú thích của máy chủ dưới bảng (Tạm tính, Tính theo, thuê giờ, luỹ kế…). */
  get notes(): string[] { return this.result?.header?.notes ?? []; }

  /** Số thứ tự bắt đầu của trang đang xem. */
  get sttStart(): number { return sttOffset(this.params.pageIndex, this.params.pageSize); }

  /** Ô ngày nhận Date. */
  asDate(day: string | null | undefined): Date | null { return stableDayDate(day ?? null); }

  /** «dd/MM/yyyy». */
  dmy(day: string | null | undefined): string { return formatDmy(day); }

  /** Ngày lớn nhất chọn được = D. */
  get maxDate(): Date | null { return stableDayDate(this.systemDate); }

  /** Ghi một ô ngày. */
  setDay(which: 'fromDate' | 'toDate', value: unknown): void { this.filter = { ...this.filter, [which]: toDateOnly(value) }; }

  /** Ghi một ô lọc khác. */
  setField<K extends keyof GuestReportFilter>(key: K, value: GuestReportFilter[K]): void { this.filter = { ...this.filter, [key]: value }; }

  /** Ghi ô chọn nhiều (mảng số). */
  setIds(key: 'roomTypeIds' | 'serviceTypeIds' | 'serviceIds' | 'createdUserIds' | 'paymentKinds' | 'partnerIds', value: unknown): void { this.setField(key, toIds(value)); }

  /** «Đặt lại bộ lọc»: về mặc định theo D (giữ khách sạn); KHÔNG chạy lại. */
  resetFilter(): void { this.filter = defaultFilter(this.kind, this.context); }

  /** Chụp bộ lọc (sao chép mảng — đổi ô sau khi Xem không làm lệch lần Xem — lessons #14). */
  protected snapshot(f: GuestReportFilter): GuestReportFilter {
    return {
      ...f, keyword: (f.keyword ?? '').trim(), roomCode: (f.roomCode ?? '').trim(), roomTypeIds: [...f.roomTypeIds], serviceTypeIds: [...f.serviceTypeIds], serviceIds: [...f.serviceIds],
      createdUserIds: [...f.createdUserIds], paymentKinds: [...f.paymentKinds], partnerIds: [...f.partnerIds],
    };
  }

  /** «Xem»: chụp bộ lọc, về trang 1, đọc. */
  view(): void {
    if (this.viewBlockKey) return;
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

  /** Chữ một số ngoài bảng: null ⇒ «—»; `decimals` chữ số lẻ. */
  num(value: number | null | undefined, decimals = 0): string {
    const locale = resolveNumberLocale(this.translate.getCurrentLang());
    return metricText(value, (n) => formatNumberText(n, locale, { min: decimals, max: decimals }));
  }

  /** «Xuất Excel» (POST Export, bộ lọc của lần Xem): tệp ⇒ tải; vượt trần ⇒ dải g-note; lỗi khác (LOG_FAILED…) ⇒ toast đúng câu máy chủ. */
  async exportReport(): Promise<void> {
    if (this.outputBlockKey || !this.applied || !this.showExport) return;
    const gen = this.generation;
    const turn = this.turn;
    this.running = true;
    this.limitNote = '';
    try {
      const resp = await firstValueFrom(this.service.exportReport(buildOutputCommand(this.kind, this.applied)));
      if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
      const message = await this.saveFile(resp);
      if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
      if (message && isLimitMessage(message)) this.limitNote = message;
      else if (message) this.gSnack.error({ title: message });
    } catch {
      if (!mustStop(this.destroyed, turn, this.turn, gen, this.generation)) this.gSnack.error({ title: this.translate.instant('guest-report.exportFailed') });
    } finally {
      this.running = false;
      this.cdr.markForCheck();
    }
  }

  /** Tệp ⇒ tải về, trả ''; JSON từ chối ⇒ trả câu máy chủ. */
  private async saveFile(resp: HttpResponse<Blob>): Promise<string> {
    const fallback = this.translate.instant('guest-report.exportFailed');
    if (!resp.body) return fallback;
    if ((resp.headers.get('content-type') ?? '').includes('json')) {
      try {
        const env = JSON.parse(await resp.body.text()) as { message?: string };
        return env?.message || fallback;
      } catch {
        return fallback;
      }
    }
    downloadBlob(resp.body, fileNameFromContentDisposition(resp.headers.get('content-disposition'), 'BaoCaoKhach.xlsx'));
    return '';
  }

  /** «In» (POST PrintPdf — máy chủ ghi nhật ký TRƯỚC rồi dựng PDF): in thẳng (khung ẩn; lỗi ⇒ tải tệp); vượt trần ⇒ dải g-note; lỗi khác ⇒ toast đúng câu máy chủ. */
  async print(): Promise<void> {
    if (this.outputBlockKey || !this.applied || !this.showPrint) return;
    const gen = this.generation;
    const turn = this.turn;
    this.running = true;
    this.limitNote = '';
    try {
      const res = await firstValueFrom(this.service.printPdf(buildOutputCommand(this.kind, this.applied)));
      if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
      const outcome = this.responseAdapter.mutation(res);
      const file = outcome.ok ? this.responseAdapter.payload<ReportPdfFile>(res) ?? null : null;
      if (!file) {
        const message = outcome.message || this.translate.instant('guest-report.printFailed');
        if (isLimitMessage(message)) this.limitNote = message;
        else this.gSnack.error({ title: message });
        return;
      }
      printReportPdf(file);
    } catch {
      if (!mustStop(this.destroyed, turn, this.turn, gen, this.generation)) this.gSnack.error({ title: this.translate.instant('guest-report.printFailed') });
    } finally {
      this.running = false;
      this.cdr.markForCheck();
    }
  }

  /** Đóng khung in. */
  closePrint(): void { this.printData = null; }

  /** Nút trang: chỉ trợ giúp (không Thêm / Lịch sử — module chỉ đọc). */
  get pageActions() {
    return [this.baseHelpAction];
  }
}
