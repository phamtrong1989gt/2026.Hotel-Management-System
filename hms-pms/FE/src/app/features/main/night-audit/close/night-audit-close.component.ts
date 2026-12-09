// close/night-audit-close.component.ts — F-11-02 M1 «Màn Đóng ngày» (screens.yaml NightAuditCloseBoard, analytics-dashboard mượn khuôn — UI-11-02-1). Route `night-audit/close` (cùng controller NightAudit, quyền CloseDay — decisions #19).
// Mở màn / «Kiểm tra lại» = MỘT lượt xem trước MỚI (PreviewClose; R-11-02-6, 7; không tự làm mới định kỳ — UI-11-02-6). Đổi trang / lọc Module · Mức đọc bản lưu tạm (CloseIssues) — KHÔNG tải lại bảng Kết quả kiểm;
// quá 60 phút kể từ lần đọc cuối, hoặc máy chủ báo `restarted` (bản lưu tạm mất) ⇒ chạy lượt xem trước mới (PREVIEW_EXPIRED không báo lỗi). Nút «Đóng ngày» khoá theo `closeLockReason` (chú thích nêu lý do) và mở M2.
// Theo khách sạn (lessons #25): đổi vai trò / khách sạn ⇒ bỏ lượt đang bay, xoá lọc, xem trước lại; phản hồi của lượt cũ / khách sạn khác bị bỏ (số lượt + so `hotelId`).

import { ChangeDetectionStrategy, Component, Injector, OnDestroy, OnInit } from '@angular/core';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, pageBtn } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import type { CtInfoOption } from '@ui/forms/ct-info/ct-info.model';
import { NightAuditClosePreviewDTO, NightAuditIssueDTO, NightAuditIssueLevel } from '../night-audit.model';
import { NightAuditService } from '../night-audit.service';
import {
  NIGHT_AUDIT_LEVELS, NIGHT_AUDIT_PAGE_SIZE, NightAuditBand, NightAuditFixTarget, closeBand, closeLockReason, dayText, failClosedRoleKeys, moduleOptions, previewExpired, staleTurn,
} from '../night-audit.util';
import { NightAuditCheckTableComponent } from '../parts/night-audit-check-table.component';
import { NightAuditIssueTableComponent } from '../parts/night-audit-issue-table.component';
import { NightAuditCloseConfirmComponent } from './night-audit-close-confirm.component';

@Component({
  selector: 'app-night-audit-close',
  templateUrl: './night-audit-close.component.html',
  imports: [SharedModule, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, NightAuditCheckTableComponent, NightAuditIssueTableComponent],
  providers: [NightAuditService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NightAuditCloseComponent extends BaseMainModuleComponent<NightAuditClosePreviewDTO, NightAuditService> implements OnInit, OnDestroy {
  override moduleName = 'NightAudit';
  override modulePrefix = 'night-audit';
  override tableColumnSettingKey = 'NightAuditClose';
  override isChangeUrl = false;
  override isPathToParrams = false;
  override isStaticData = true;
  override columnConfigs: TableColumnConfig[] = [];

  /** Thân màn: lần đầu đang chạy kiểm · đã có kết quả · lỗi tải (không có kết quả nào). */
  state: 'loading' | 'ready' | 'error' = 'loading';
  /** Đang chạy lượt xem trước mới mà vẫn giữ dữ liệu cũ (vạch tiến trình). */
  refreshing = false;
  /** Đang đọc một trang Vướng. */
  issuesBusy = false;
  /** Câu của máy chủ khi đọc không thành công. */
  errorMessage = '';
  /** Lượt xem trước đang xem. */
  preview: NightAuditClosePreviewDTO | null = null;
  /** Trang Vướng đang xem. */
  issues: NightAuditIssueDTO[] = [];
  issueTotal = 0;
  pageIndex = 1;
  pageSize = NIGHT_AUDIT_PAGE_SIZE;
  /** Lọc bảng Vướng (trống = Tất cả). */
  moduleFilter = '';
  levelFilter = '';
  /** Lựa chọn của ô lọc Mức (đã dịch). */
  levelOptions: { id: string; name: string }[] = [];

  /** Lần đọc bản lưu tạm gần nhất (ms) — quá 60 phút ⇒ xem trước lại. */
  private lastReadAt: number | null = null;
  /** Số lượt đọc: phản hồi của lượt cũ bị bỏ. */
  private seq = 0;
  private destroyed = false;
  private sub?: Subscription;

  /** Dựng màn: gắn service vào lớp nền (quyền, hộp thoại). */
  constructor(injector: Injector) {
    super(injector, NightAuditService);
  }

  /** FAIL-CLOSED quyền (RD-75) cho Index · Detail · CloseDay · ReopenDay. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared);
  }

  /** Khởi tạo lớp nền, dựng lựa chọn Mức, rồi — CHỈ khi có quyền CloseDay — chạy lượt xem trước đầu tiên. */
  override ngOnInit() {
    super.ngOnInit();
    this.levelOptions = [{ id: '', name: this.translate.instant('night-audit.filter.all') }, ...NIGHT_AUDIT_LEVELS.map((l) => ({ id: l, name: this.translate.instant(`night-audit.level.${l}`) }))];
    if (this.hasRole(this.roleKey.CloseDay)) this.runPreview();
  }

  /** Rời màn: lượt đang bay không được ghi vào màn đã đóng. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.sub?.unsubscribe();
  }

  /** Đổi vai trò / khách sạn: dữ liệu cũ thuộc khách sạn khác ⇒ xoá, bỏ lọc, xem trước lại. */
  protected override onContextChanged(_change: ContextChange): void {
    this.preview = null;
    this.issues = [];
    this.moduleFilter = '';
    this.levelFilter = '';
    if (this.hasRole(this.roleKey.CloseDay)) this.runPreview();
  }

  /** Tiêu đề «Đóng ngày · [khách sạn]». */
  get pageTitle(): string {
    const title = this.translate.instant('night-audit.closeDay.title');
    return this.preview?.hotelName ? `${title} · ${this.preview.hotelName}` : title;
  }

  /** Lý do khoá nút «Đóng ngày» (khoá dịch) — null = mở. */
  get lockReason(): string | null {
    return closeLockReason(this.preview, this.state === 'loading' || this.refreshing);
  }

  /** Dải trạng thái (null khi khách sạn chưa có ngày hệ thống). */
  get band(): NightAuditBand | null {
    return closeBand(this.preview);
  }

  /** Hàng thông tin chỉ đọc: Ngày hệ thống D · Ngày đồng hồ C · Ngày sau khi đóng D + 1. */
  get infoOptions(): CtInfoOption[] {
    const p = this.preview;
    return [
      { label: this.translate.instant('night-audit.businessDate'), isTranslate: false, value: dayText(p?.businessDate), valueClass: 'g-text--strong' },
      { label: this.translate.instant('night-audit.clockDate'), isTranslate: false, value: dayText(p?.clockDate) },
      { label: this.translate.instant('night-audit.closeDay.nextDate'), isTranslate: false, value: dayText(p?.nextDate), valueClass: 'g-text--strong' },
    ];
  }

  /** Lựa chọn ô lọc Module (từ bảng Kết quả kiểm). */
  get moduleChoices(): { id: string; name: string }[] {
    return [{ id: '', name: this.translate.instant('night-audit.filter.all') }, ...moduleOptions(this.preview?.checks)];
  }

  /** Nút đầu trang (header lọc theo quyền): Kiểm tra lại (viền) · Đóng ngày (chính, khoá kèm chú thích) · Nhật ký đóng ngày · Trợ giúp. KHÔNG Xuất / Lịch sử (UI-11-02-8). */
  get pageActions() {
    const busy = this.state === 'loading' || this.refreshing;
    const lock = this.lockReason;
    return [
      pageBtn('refresh', this.translate.instant('night-audit.closeDay.recheck'), () => this.runPreview(), { role: this.roleKey.CloseDay, out: true, loading: busy, readSafe: true }),
      pageBtn('event_available', this.translate.instant('night-audit.closeDay.title'), () => this.openConfirm(), {
        role: this.roleKey.CloseDay, out: true, primary: true, disabled: lock !== null, tooltip: lock ? this.translate.instant(lock) : '',
      }),
      pageBtn('history', this.translate.instant('night-audit.log.title'), () => this.go(['night-audit', 'log']), { role: this.roleKey.Index, out: false, readSafe: true }),
      this.baseHelpAction,
    ];
  }

  /** Chạy MỘT lượt xem trước MỚI (mở màn, «Kiểm tra lại», bản lưu tạm hết hạn, sau lệnh): lần đầu skeleton; đã có dữ liệu thì giữ + vạch tiến trình. */
  runPreview(): void {
    const turn = ++this.seq;
    const department = this.roleContext.currentDepartment;
    if (this.preview) this.refreshing = true; else this.state = 'loading';
    this.errorMessage = '';
    this.sub?.unsubscribe();
    this.sub = this.service.previewClose({ module: this.moduleFilter || null, level: (this.levelFilter || null) as NightAuditIssueLevel | null, pageIndex: 1, pageSize: this.pageSize }).subscribe({
      next: (res) => {
        if (staleTurn(this.destroyed, turn, this.seq) || department !== this.roleContext.currentDepartment) return;
        const result = this.responseAdapter.mutation(res);
        const dto = this.responseAdapter.payload<NightAuditClosePreviewDTO>(res) ?? null;
        if (!result.ok || !dto) this.fail(result.message ?? '');
        else this.apply(dto);
        this.cdr.markForCheck();
      },
      error: () => {
        if (staleTurn(this.destroyed, turn, this.seq)) return;
        this.fail('');
        this.cdr.markForCheck();
      },
    });
  }

  /** Nhận một lượt xem trước: thay toàn bộ (tổng quan, Kết quả kiểm, trang đầu Vướng), về trang 1, ghi mốc đọc. */
  private apply(dto: NightAuditClosePreviewDTO): void {
    this.preview = dto;
    this.issues = dto.issues ?? [];
    this.issueTotal = dto.issueTotal ?? 0;
    this.pageIndex = 1;
    this.lastReadAt = Date.now();
    this.state = 'ready';
    this.refreshing = false;
    this.issuesBusy = false;
  }

  /** Đọc lỗi: chưa có dữ liệu ⇒ thẻ lỗi + «Thử lại»; đã có ⇒ giữ dữ liệu cũ, báo câu lỗi. */
  private fail(message: string): void {
    this.refreshing = false;
    this.issuesBusy = false;
    this.errorMessage = message;
    if (this.preview) this.gSnack.error({ title: message || this.translate.instant('night-audit.closeDay.loadError') });
    else this.state = 'error';
  }

  /** Đọc một trang Vướng từ bản lưu tạm của lượt đang xem; quá hạn / máy chủ chạy lượt mới ⇒ xem trước lại cả màn. */
  loadIssues(): void {
    const p = this.preview;
    if (!p || previewExpired(this.lastReadAt, Date.now())) { this.runPreview(); return; }
    const turn = ++this.seq;
    const department = this.roleContext.currentDepartment;
    this.issuesBusy = true;
    this.sub?.unsubscribe();
    this.sub = this.service.closeIssues({ previewRunId: p.previewRunId, module: this.moduleFilter || null, level: (this.levelFilter || null) as NightAuditIssueLevel | null, pageIndex: this.pageIndex, pageSize: this.pageSize }).subscribe({
      next: (res) => {
        if (staleTurn(this.destroyed, turn, this.seq) || department !== this.roleContext.currentDepartment) return;
        const result = this.responseAdapter.mutation(res);
        const page = this.responseAdapter.payload<{ previewRunId: string; restarted: boolean; items: NightAuditIssueDTO[]; total: number }>(res) ?? null;
        if (!result.ok || !page) { this.fail(result.message ?? ''); this.cdr.markForCheck(); return; }
        if (page.restarted || page.previewRunId !== p.previewRunId) { this.issuesBusy = false; this.runPreview(); return; }
        this.issues = page.items ?? [];
        this.issueTotal = page.total ?? 0;
        this.lastReadAt = Date.now();
        this.issuesBusy = false;
        this.cdr.markForCheck();
      },
      error: () => {
        if (staleTurn(this.destroyed, turn, this.seq)) return;
        this.fail('');
        this.cdr.markForCheck();
      },
    });
  }

  /** Ô lọc Module đổi ⇒ về trang 1 và đọc lại bảng Vướng. */
  setModule(value: string | null): void { this.moduleFilter = value ?? ''; this.pageIndex = 1; this.loadIssues(); }

  /** Ô lọc Mức đổi ⇒ về trang 1 và đọc lại bảng Vướng. */
  setLevel(value: string | null): void { this.levelFilter = value ?? ''; this.pageIndex = 1; this.loadIssues(); }

  /** «Xóa lọc»: bỏ cả hai ô lọc rồi đọc lại bảng Vướng. */
  clearFilters(): void { this.moduleFilter = ''; this.levelFilter = ''; this.pageIndex = 1; this.loadIssues(); }

  /** Đổi trang / cỡ trang của bảng Vướng. */
  onIssuePage(e: { pageIndex: number; pageSize: number }): void { this.pageIndex = e.pageIndex; this.pageSize = e.pageSize; this.loadIssues(); }

  /** Mở M2 «Hộp xác nhận đóng ngày» (`dialog-xl`, Esc / nền không đóng); hộp tự chạy lại xem trước; xong / ERR-DAY / bị chặn ⇒ màn xem trước lại. */
  openConfirm(): void {
    if (this.lockReason !== null || !this.hasRole(this.roleKey.CloseDay)) return;
    this.dialog.open(NightAuditCloseConfirmComponent, {
      data: { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, onDone: () => this.runPreview() },
      autoFocus: false, disableClose: true, panelClass: ['dialog-xl'],
    });
  }

  /** Mở chỗ sửa của module sở hữu dữ liệu (đích đã lọc qua `resolveFixLink`). */
  openFix(target: NightAuditFixTarget): void {
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, ...target.path], { queryParams: target.queryParams });
  }

  /** Sang một màn trong ứng dụng dưới vai trò đang dùng. */
  go(path: string[]): void {
    void this.router.navigate(['/manage', this.roleContext.currentRoleCodePath, ...path]);
  }
}
