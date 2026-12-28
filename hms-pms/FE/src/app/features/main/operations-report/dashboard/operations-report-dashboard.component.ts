// dashboard/operations-report-dashboard.component.ts — M9 «Dashboard quản lý khách sạn» (screens.yaml OperationsDashboard, chỉ đọc; F-15-10; ui-design.md mục 11 «một trang cho lãnh đạo»). Route `operations-report` (màn gốc của module — D4a 2026-12-24; đường cũ `operations-report/dashboard` chuyển hướng về đây).
// TỰ NẠP khi mở màn (R-15-10-6 — ngoại lệ C13), sau khi đổi khách sạn, khi đổi Ngày xem và khi «Đặt lại bộ lọc» (huỷ lượt đang bay); nút «Làm mới» thay cho «Xem»; KHÔNG Xuất / In / nhật ký (R-15-10-23). Hàng lọc một dòng: Ngày xem (mặc định D, ≤ D).
// Đọc từ trên xuống: hàng lọc (+ «Báo cáo chi tiết», nhãn trạng thái số liệu) → bốn ô chỉ số → ô tiền · ô vận hành → sáu thẻ ba cột. KHÔNG dải tab (dev 2026-12-26, decisions #39): năm báo cáo còn lại mở từ hộp chi tiết của ô liên quan hoặc nút «Báo cáo chi tiết».
// Ô TIỀN (R-15-10-44): số tổng của các báo cáo đang có, đọc SAU khi hai lệnh chính đã về, mỗi ô một trạng thái riêng (`OpsDashMoneyLoader`).
// HAI lệnh đọc độc lập chạy song song (R-15-10-43): `GetDashboard` (số liệu) và `GetOverview` (Khách đến và đi · Tình trạng phòng · bộ đếm «Cần chú ý»). Mỗi lệnh một pha nạp / lỗi riêng: lệnh nào lỗi thì
// CHỈ khối của lệnh đó báo lỗi + «Thử lại» gọi lại đúng lệnh đó (R-15-10-20, 42); không nạp được ngữ cảnh mới lỗi cả trang.
// TIỀN theo `revenueAllowed` CỦA MÁY CHỦ (R-15-10-29), không theo quyền suy ở client. NẠP MƯỢT: vẽ ngay bản đã lưu (tài khoản + khách sạn + vai trò + Ngày xem + ngày hệ thống; bản lưu còn phải qua quyền Doanh thu đang có)
// rồi thay bằng phản hồi; lần đầu chưa có bản lưu thì khung xương trễ (`LoadGate`, stable-load.util) để API nhanh không nháy.

import { ChangeDetectionStrategy, Component, DestroyRef, Injector, OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { EMPTY, Observable, Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent } from '@ui/states';
import { roleKeyOf } from '@ui/base/object-history';
import { ApiResponseData } from '@core/models/app.model';
import { LoadGate } from '../../../shared/stable-load.util';
import { GuestReportService } from '../../guest-report/guest-report.service';
import { OperationsReportContextDTO, OperationsReportDashboardDTO, OperationsReportFilter } from '../operations-report.model';
import { OperationsReportService } from '../operations-report.service';
import { OperationsReportKey, buildQuery, mustStop } from '../operations-report.util';
import { OperationsReportPageBase } from '../parts/operations-report-page.base';
import type { AttentionKey, DashPermissions, DashPhase, KpiId, OperationsReportOverviewDTO } from '../parts/operations-dashboard.model';
import { DashLinks, buildDashLinks, hasActivity } from '../parts/operations-dashboard.util';
import { dashboardCacheOwner, moneyAwaited, normalizeDashboard, normalizeOverview, shouldReloadDay } from '../parts/operations-dashboard-data.util';
import { OpsDashAttentionListComponent } from '../parts/ops-dash-attention-list.component';
import type { DashDetailId, MoneyTileId } from '../parts/ops-dash-compact.model';
import { DASH_DETAILS, buildDetail } from '../parts/ops-dash-detail.util';
import { OpsDashFilterComponent } from '../parts/ops-dash-filter.component';
import { OpsDashForwardComponent } from '../parts/ops-dash-forward.component';
import { OpsDashKpiTilesComponent } from '../parts/ops-dash-kpi-tiles.component';
import { OpsDashMoneyTilesComponent } from '../parts/ops-dash-money-tiles.component';
import { OpsDashMoneyLoader } from '../parts/ops-dash-money.loader';
import { MONEY_TILES } from '../parts/ops-dash-money.util';
import { OpsDashRoomTilesComponent } from '../parts/ops-dash-room-tiles.component';
import { OpsDashStatusBandComponent } from '../parts/ops-dash-status-band.component';
import { OpsDashTodayTilesComponent } from '../parts/ops-dash-today-tiles.component';
import { OpsDashTomorrowListComponent } from '../parts/ops-dash-tomorrow-list.component';
import { OpsDashTopServicesComponent } from '../parts/ops-dash-top-services.component';
import { OpsDashTrendComponent } from '../parts/ops-dash-trend.component';
import { OperationsReportDashboardDetailComponent } from '../dashboard-detail/operations-report-dashboard-detail.component';
import { OperationsReportDashboardSnapshot } from './operations-report-dashboard.snapshot';
import { OperationsReportOverviewSnapshot } from './operations-report-overview.snapshot';

/** Nhóm đã có ô trạng thái riêng ⇒ không lặp lại trong «Cần chú ý». */
const STATUS_TILE_GROUPS: readonly AttentionKey[] = ['nightAudit', 'shift'];

const NO_PERMISSIONS: DashPermissions = { revenue: false, declaration: false, nightAudit: false, shift: false, reservation: false, complaint: false, roomPlan: false, stock: false, folio: false };

@Component({
  selector: 'app-operations-report-dashboard',
  templateUrl: './operations-report-dashboard.component.html',
  styleUrl: './operations-report-dashboard.component.scss',
  imports: [
    SharedModule, RouterLink, GEmptyStateComponent, GErrorStateComponent, OpsDashFilterComponent, OpsDashStatusBandComponent, OpsDashKpiTilesComponent, OpsDashMoneyTilesComponent, OpsDashTodayTilesComponent,
    OpsDashTrendComponent, OpsDashForwardComponent, OpsDashAttentionListComponent, OpsDashTopServicesComponent, OpsDashTomorrowListComponent, OpsDashRoomTilesComponent,
  ],
  providers: [OperationsReportService, GuestReportService, OpsDashMoneyLoader],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class OperationsReportDashboardComponent extends OperationsReportPageBase<object> implements OnInit {
  readonly statusTileGroups = STATUS_TILE_GROUPS;

  /** Dashboard đang giữ (bản đã lưu hoặc phản hồi mới nhất), đã chuẩn hoá. */
  report: OperationsReportDashboardDTO | null = null;
  reportLoading = false;
  /** Quyền mở màn đích của «Đi tới» — tính MỘT lần mỗi khi nạp ngữ cảnh (đối tượng ổn định cho input của khối). */
  can: DashPermissions = NO_PERMISSIONS;
  private reportSub?: Subscription;
  /** Lượt đọc này đã có số trên màn từ trước (giữ nguyên bố cục, không khung xương). */
  private painted = false;
  /** Khung xương trễ / vạch tiến trình trễ (API nhanh thì không nháy). */
  private readonly gate = new LoadGate(() => this.cdr.markForCheck());
  private readonly savedStore: OperationsReportDashboardSnapshot;

  /** Phần GetOverview đang giữ (bản đã lưu hoặc phản hồi mới nhất), đã chuẩn hoá; pha nạp / lỗi RIÊNG (R-15-10-43). */
  overview: OperationsReportOverviewDTO | null = null;
  overviewFailed = false;
  /** Lượt GetOverview ĐANG ÁP đã về thành công — bản đã lưu / số của lượt trước còn trên màn KHÔNG tính (R-15-10-42). */
  overviewFresh = false;
  /** Lượt GetOverview đang bay. */
  private overviewLoading = false;
  /** Ngày xem mà phần GetOverview đang giữ được đọc cho (theo ngày YÊU CẦU) — «Khách đến và đi» không vẽ số của ngày khác. */
  private overviewFor: string | null = null;
  private overviewSub?: Subscription;
  private overviewPainted = false;
  private readonly overviewGate = new LoadGate(() => this.cdr.markForCheck());
  private readonly overviewStore: OperationsReportOverviewSnapshot;
  /** Bốn ô tiền (đọc sau hai lệnh chính). */
  readonly moneyLoader: OpsDashMoneyLoader;
  /** Liên kết đã dựng + khoá của lần dựng (đối tượng ổn định cho input của các khối). */
  private linksMemo: { key: string; links: DashLinks } | null = null;

  /** Lấy kho bản lưu của Dashboard và hẹn huỷ đồng hồ khung xương khi trang đóng. */
  constructor(injector: Injector) {
    super(injector);
    this.savedStore = injector.get(OperationsReportDashboardSnapshot);
    this.overviewStore = injector.get(OperationsReportOverviewSnapshot);
    this.moneyLoader = injector.get(OpsDashMoneyLoader);
    injector.get(DestroyRef).onDestroy(() => { this.gate.dispose(); this.overviewGate.dispose(); });
  }

  /** Báo cáo của trang (Dashboard — không có `EOperationsReportKind`). */
  get reportKey(): OperationsReportKey { return 'dashboard'; }

  /** Trang này không có lưới phân trang. */
  protected readPage(_applied: OperationsReportFilter, _pageIndex: number, _pageSize: number): Observable<ApiResponseData<unknown>> { return EMPTY; }

  /** Nạp ngữ cảnh: bật khung xương trễ từ đây (lượt đọc Dashboard chạy ngay sau). */
  protected override loadContext(keepFilter: boolean): void {
    if (!keepFilter) {
      this.gate.start();
      this.overviewGate.start();
      this.prepareMoney(null);   // giữ chỗ các ô tiền ngay từ khung nạp để hàng ô không nhảy
    }
    super.loadContext(keepFilter);
  }

  /** TỰ NẠP sau khi có ngữ cảnh (R-15-10-6) — chỉ khi khách sạn có D (không thì khoá «Làm mới»). */
  protected override afterContext(_ctx: OperationsReportContextDTO): void {
    this.can = this.permissions();
    if (!this.viewBlockKey) this.view();
    else { this.gate.stop(); this.overviewGate.stop(); }
  }

  /** Đang nạp. */
  protected override get busy(): boolean { return this.reportLoading; }

  /** Lỗi cấp báo cáo. */
  override get failed(): boolean { return !!this.failedMessage; }

  /** «Số liệu lúc». */
  override get dataAt(): string | null { return this.report?.dataAt ?? null; }

  /** Không có lưới ⇒ không gọi phân trang của lõi. */
  override searchPage(): void {
    this.isProcess.listDataTable = false;
  }

  /** Đổi khách sạn: bỏ số cũ (lớp nền nạp lại ngữ cảnh ⇒ tự nạp lại; bản lưu của khách sạn khác không đọc được). */
  protected override resetOnContext(): void {
    this.reportSub?.unsubscribe();
    this.report = null;
    this.reportLoading = false;
    this.painted = false;
    this.overviewSub?.unsubscribe();
    this.overview = null;
    this.overviewFailed = false;
    this.overviewFresh = false;
    this.overviewFor = null;
    this.overviewPainted = false;
    this.overviewLoading = false;
    this.can = NO_PERMISSIONS;
    this.moneyLoader.clear();
    this.gate.stop();
    this.overviewGate.stop();
  }

  /** «Làm mới»: đọc HAI phần của Ngày xem song song (mỗi phần huỷ lượt cũ của nó); ô tiền chờ tới khi cả hai đã về (`loadMoney`). */
  protected override onView(): void {
    const applied = this.applied!;
    this.overviewLoading = true;
    this.prepareMoney(applied.date ?? this.systemDate);
    this.loadDashboard(applied);
    this.loadOverview(applied);
  }

  /**
   * GET GetDashboard của Ngày xem. Trước đó vẽ ngay bản đã lưu của đúng Ngày xem (nếu màn chưa hiện ngày đó); đang hiện số thì giữ nguyên bố cục khi nạp lại.
   * Lỗi ⇒ KHÔNG số nào (UI-15-10-6) và bỏ bản lưu. Kết quả của lượt cũ / khách sạn cũ bị bỏ (`mustStop`).
   */
  private loadDashboard(applied: OperationsReportFilter): void {
    this.reportSub?.unsubscribe();
    const gen = this.generation;
    const turn = this.turn;
    if (this.report?.date !== applied.date) {
      const saved = normalizeDashboard(this.savedStore.read(this.cacheOwner(applied.date, this.systemDate)), this.canOpenRevenue);
      if (saved) this.report = saved;
    }
    this.painted = !!this.report;
    this.reportLoading = true;
    this.gate.start();
    this.reportSub = this.service.dashboard(buildQuery('dashboard', applied, 1, this.defaultPageSize)).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        const outcome = this.responseAdapter.mutation(res);
        this.report = normalizeDashboard(outcome.ok ? this.responseAdapter.payload<OperationsReportDashboardDTO>(res) : null);
        this.failedMessage = this.report ? '' : outcome.message || this.translate.instant('operations-report.loadFailed');
        this.savedStore.save(this.cacheOwner(this.report?.date ?? applied.date, this.report?.systemDate ?? this.systemDate), this.report);
        this.finishLoading();
      },
      error: () => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        this.report = null;
        this.failedMessage = this.translate.instant('operations-report.loadFailed');
        this.savedStore.save(this.cacheOwner(applied.date, this.systemDate), null);
        this.finishLoading();
      },
    });
  }

  /**
   * GET GetOverview của Ngày xem — cùng cách với GetDashboard (bản đã lưu vẽ ngay, giữ số cũ khi nạp lại, bỏ lượt cũ) nhưng pha nạp / lỗi RIÊNG; lỗi ⇒ bỏ số và bản lưu (R-15-10-42, 43).
   */
  private loadOverview(applied: OperationsReportFilter): void {
    this.overviewSub?.unsubscribe();
    const gen = this.generation;
    const turn = this.turn;
    const day = applied.date ?? this.systemDate;
    if (this.overview?.date !== applied.date) {
      const saved = normalizeOverview(this.overviewStore.read(this.cacheOwner(applied.date, this.systemDate)), this.permissions());
      if (saved) { this.overview = saved; this.overviewFor = day; }
    }
    this.overviewPainted = !!this.overview;
    this.overviewFailed = false;
    this.overviewFresh = false;
    this.overviewGate.start();
    this.overviewSub = this.service.overview(buildQuery('dashboard', applied, 1, this.defaultPageSize)).subscribe({
      next: (res) => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        const outcome = this.responseAdapter.mutation(res);
        this.overview = normalizeOverview(outcome.ok ? this.responseAdapter.payload<OperationsReportOverviewDTO>(res) : null);
        this.overviewFor = day;
        this.overviewFresh = !!this.overview;
        this.overviewFailed = !this.overview;
        this.overviewStore.save(this.cacheOwner(this.overview?.date ?? applied.date, this.overview?.systemDate ?? this.systemDate), this.overview);
        this.finishOverview();
      },
      error: () => {
        if (mustStop(this.destroyed, turn, this.turn, gen, this.generation)) return;
        this.overview = null;
        this.overviewFailed = true;
        this.overviewStore.save(this.cacheOwner(applied.date, this.systemDate), null);
        this.finishOverview();
      },
    });
  }

  /** «Thử lại» của khối lấy số từ GetDashboard: chỉ đọc lại lệnh đó (R-15-10-20). */
  override retry(): void {
    if (!this.applied) return;
    this.failedMessage = '';
    this.loadDashboard(this.applied);
  }

  /** «Thử lại» của khối lấy số từ GetOverview. */
  retryOverview(): void {
    if (this.applied) this.loadOverview(this.applied);
  }

  /** Phần GetOverview đang VẼ (cùng luật giữ khung xương với `dashboardData`). */
  get overviewData(): OperationsReportOverviewDTO | null { return this.overviewPainted || !this.overviewGate.pending ? this.overview : null; }

  /** Pha của các khối lấy số từ GetOverview. */
  get overviewPhase(): DashPhase { return this.overviewFailed ? 'error' : this.overviewData ? 'ready' : this.overviewGate.shown ? 'loading' : 'pending'; }

  /** Phần vẽ cho «Khách đến và đi» (số theo Ngày xem): chỉ khi số đang giữ là của đúng ngày đang áp (R-15-10-43). Tình trạng phòng và bộ đếm không theo Ngày xem nên giữ số cũ. */
  get movementData(): OperationsReportOverviewDTO | null { return this.overviewFor === (this.applied?.date ?? this.systemDate) ? this.overviewData : null; }

  /** Pha của «Khách đến và đi»: đang giữ số của ngày khác ⇒ chờ (khung xương trễ) tới khi lượt này về. */
  get movementPhase(): DashPhase { return this.overviewFailed ? 'error' : this.movementData ? 'ready' : this.overviewGate.shown ? 'loading' : 'pending'; }

  /** «Cần chú ý» chỉ được khẳng định sạch khi CẢ HAI lệnh của lượt đang áp đã về và số của GetOverview đang được vẽ (R-15-10-42). */
  get attentionFresh(): boolean { return this.overviewFresh && !!this.overviewData && !this.reportLoading; }

  /** Vẽ «Tình trạng phòng»? Đã có phản hồi ⇒ theo máy chủ (vắng = không quyền); chưa có ⇒ theo quyền Sơ đồ phòng đang có để bố cục không nhảy. */
  get showRoomMix(): boolean { return this.overviewData ? !!this.overviewData.roomMix : this.can.roomPlan; }

  /** Pha của «Cần chú ý»: GetDashboard lỗi thì khối vẫn vẽ (hàng «chưa tải được» + phần GetOverview). */
  get attentionPhase(): DashPhase { return this.failed ? 'ready' : this.blockPhase; }

  /** Số đang VẼ: lượt đầu giữ khung xương cho đủ thời gian tối thiểu; đã có số trên màn thì vẽ luôn. */
  get dashboardData(): OperationsReportDashboardDTO | null { return this.painted || !this.gate.pending ? this.report : null; }

  /** Pha chung của các khối lấy số từ GetDashboard. */
  get blockPhase(): DashPhase { return this.failed ? 'error' : this.dashboardData ? 'ready' : this.gate.shown ? 'loading' : 'pending'; }

  /**
   * Pha của hai khối vẽ tiền (7 ngày · Dịch vụ doanh thu cao): bản đọc lại từ sessionStorage không mang số tiền ⇒ còn đang đọc thì để khung chờ, KHÔNG vẽ cột 0 / «không có dịch vụ».
   */
  get trendPhase(): DashPhase { return this.moneyPhase('trend'); }
  /** Pha của «Dịch vụ doanh thu cao» — cùng luật khối vẽ tiền như trên. */
  get topServicesPhase(): DashPhase { return this.moneyPhase('topServices'); }

  /** Pha của một khối vẽ tiền: số tiền của khối chưa về thì giữ khung chờ, còn lại theo pha chung của khối. */
  private moneyPhase(block: 'trend' | 'topServices'): DashPhase {
    if (!moneyAwaited(this.dashboardData, this.reportLoading, block)) return this.blockPhase;
    return this.gate.shown ? 'loading' : 'pending';
  }

  /** Vạch tiến trình khi nạp lại trên số đã có (chỉ khi lượt đọc của một trong hai phần chậm quá ngưỡng trễ). */
  get refreshing(): boolean { return (this.painted && this.gate.shown) || (this.overviewPainted && this.overviewGate.shown); }

  /**
   * Vẽ khối tiền? Đã có số ⇒ theo `revenueAllowed` của máy chủ. Chưa có số (khung nạp, mọi ô «—») ⇒ giữ chỗ theo quyền Doanh thu đang có để bố cục không nhảy —
   * không số tiền nào được vẽ ở bước này.
   */
  get showMoney(): boolean { return this.dashboardData ? this.dashboardData.revenueAllowed : this.canOpenRevenue; }

  /** Khách sạn đã có số liệu (khách sạn mới ⇒ dải «Chưa có số liệu», không mũi tên). */
  get hasData(): boolean { return hasActivity(this.dashboardData); }

  /** Khách sạn chưa có ngày hệ thống (R-15-10-5) — chỉ kết luận khi đã nạp xong ngữ cảnh. */
  get noSystemDate(): boolean { return this.contextState === 'ready' && !this.systemDate; }

  /** Khoá i18n lý do «Làm mới» đang khoá (bộ lọc sai ⇒ câu cụ thể của bộ lọc — UL34); chạy được ⇒ null. */
  get viewTitleKey(): string | null {
    const block = this.viewBlockKey;
    return block === 'operations-report.viewBlock.filter' ? this.filterErrorKey ?? block : block;
  }

  /** Vai trò mở được báo cáo doanh thu #46 (quyền RevenueReport/Index): nút «Xem chi tiết» và lớp chặn thêm của bản đã lưu. */
  get canOpenRevenue(): boolean {
    const key = roleKeyOf(this.roleContext, 'RevenueReport', 'Index');
    return !!key && this.hasRole(key);
  }

  /** Đổi «Ngày xem» (R-15-10-6): đã thành một ngày ⇒ nạp lại ngay; đang gõ dở / sai dạng (ô phát null) ⇒ chờ. */
  changeDay(value: unknown): void {
    this.setDay('date', value);
    if (this.filter.date) this.reload();
  }

  /** Rời ô khi để trống ⇒ lấy ngày hệ thống (R-15-10-6). */
  clearDay(): void {
    this.setDay('date', null);
    this.reload();
  }

  /** «Đặt lại bộ lọc»: Ngày xem về ngày hệ thống rồi nạp lại. */
  resetDay(): void {
    this.resetFilter();
    this.reload();
  }

  /** Tự nạp sau khi đổi ô: huỷ lượt đang bay rồi «Làm mới» (cờ «đang đọc» không được chặn). Không cần nạp ⇒ lượt đang bay giữ nguyên. */
  private reload(): void {
    if (!shouldReloadDay(this.viewBlockKey, this.filter.date, this.applied, this.systemDate)) return;
    this.reportSub?.unsubscribe();
    this.reportLoading = false;
    this.view();
  }

  /** «Thử lại» sau lỗi nạp ngữ cảnh khách sạn. */
  retryContext(): void { this.loadContext(false); }

  /** Liên kết của mọi ô theo vai trò, Ngày xem và quyền đang có — dựng lại chỉ khi một trong ba đổi. */
  get links(): DashLinks {
    const role = this.roleContext.currentRoleCodePath;
    const day = this.drillDay;
    const live = this.applied?.date ?? this.filter.date ?? this.systemDate;
    const key = JSON.stringify([role, day, live, this.can]);
    if (this.linksMemo?.key !== key) this.linksMemo = { key, links: buildDashLinks(role, day, this.can, live) };
    return this.linksMemo.links;
  }

  /** Bấm một ô / dòng chỉ có trên Dashboard ⇒ hộp chi tiết chỉ xem (R-15-10-47). Kỳ, tham số đọc và liên kết: `buildDetail`; ô không có báo cáo gốc mở được hoặc chưa có ngày ⇒ không mở. */
  openDetail(id: DashDetailId | KpiId): void {
    if (id === 'tomorrow') return;
    const d = this.dashboardData;
    const detail = buildDetail(id, this.links, {
      drawnDay: this.drillDay, liveDay: this.applied?.date ?? this.systemDate, systemDate: this.systemDate, monthFrom: d?.monthFrom ?? null, uncharged: !!d?.roomRevenueMissing, notConfigured: !!d?.roomDayNotConfigured, showMoney: !!d?.revenueAllowed,
    });
    if (detail) this.openEditDialogAny(OperationsReportDashboardDetailComponent, detail, DASH_DETAILS[id].size, () => undefined, undefined, { disableClose: false });
  }

  /** Ngày xem đang hiện trên Dashboard (số đã vẽ → bộ lọc đã áp → ô lọc → ngày hệ thống) — ngày mang sang báo cáo đích (D4b). */
  private get drillDay(): string | null { return this.dashboardData?.date ?? this.applied?.date ?? this.filter.date ?? this.systemDate; }

  /** Quyền mở từng màn đích theo vai trò đang dùng. */
  private permissions(): DashPermissions {
    const has = (controller: string): boolean => {
      const key = roleKeyOf(this.roleContext, controller, 'Index');
      return !!key && this.hasRole(key);
    };
    return {
      revenue: has('RevenueReport'), declaration: has('Declaration'), nightAudit: has('NightAudit'), shift: has('Shift'), reservation: has('Reservation'), complaint: has('Complaint'),
      roomPlan: has('RoomPlan'), stock: this.hasRole(this.roleKey['Index']), folio: has('Folio'),
    };
  }

  /** Khoá bản lưu của lượt đọc. */
  private cacheOwner(date: string | null | undefined, systemDate: string | null | undefined): string {
    return dashboardCacheOwner(this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, this.roleContext.currentRoleCodePath, date, systemDate);
  }

  /** Kết thúc một lượt GetDashboard (được hay lỗi): tắt cờ đang nạp, dừng khung xương và vẽ lại. */
  private finishLoading(): void {
    this.reportLoading = false;
    this.gate.stop();
    this.loadMoney();
    this.cdr.markForCheck();
  }

  /** Kết thúc một lượt GetOverview (được hay lỗi). */
  private finishOverview(): void {
    this.overviewLoading = false;
    this.overviewGate.stop();
    this.loadMoney();
    this.cdr.markForCheck();
  }

  /** Bốn ô tiền mà vai trò mở được: Thực thu cần quyền Báo cáo khách, ba ô còn lại cùng quyền với trang; không được xem tiền (R-15-10-29) ⇒ không ô nào. */
  private moneyTiles(allowed: boolean): MoneyTileId[] {
    const key = roleKeyOf(this.roleContext, 'GuestReport', 'Index');
    const payments = !!key && this.hasRole(key);
    return allowed ? MONEY_TILES.filter((id) => id !== 'payments' || payments) : [];
  }

  /** Đầu một lượt đọc: huỷ lượt cũ của ô tiền và giữ chỗ các ô theo quyền đang có (chưa gọi máy chủ). */
  private prepareMoney(day: string | null): void { this.moneyLoader.prepare(this.moneyTiles(this.canOpenRevenue), day); }

  /** Đọc các ô tiền khi CẢ HAI lệnh chính đã về; máy chủ nói vai trò không được xem tiền ⇒ bỏ hết ô, không gọi lệnh nào. */
  private loadMoney(): void {
    if (this.reportLoading || this.overviewLoading) return;
    if (this.report ? this.report.revenueAllowed : this.canOpenRevenue) this.moneyLoader.load();
    else this.moneyLoader.clear();
  }
}
