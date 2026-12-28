// close/night-audit-close.component.ts — F-11-02 M1 «Đóng ngày» (screens.yaml NightAuditCloseBoard, analytics-dashboard mượn khuôn — UI-11-02-1). HỘP `dialog-2xl` mở từ trang Ngày hệ thống (dev 2026-12-13: không tách trang; cùng controller NightAudit, quyền CloseDay — decisions #19).
// Mở hộp / «Kiểm tra lại» = MỘT lượt xem trước MỚI (PreviewClose; R-11-02-6, 7; không tự làm mới định kỳ — UI-11-02-6). Đổi trang / lọc Module · Mức đọc bản lưu tạm (CloseIssues) — KHÔNG tải lại bảng Kết quả kiểm;
// quá 60 phút kể từ lần đọc cuối, hoặc máy chủ báo `restarted` (bản lưu tạm mất) ⇒ chạy lượt xem trước mới (PREVIEW_EXPIRED không báo lỗi). Nút «Đóng ngày» khoá theo `closeLockReason` (chú thích nêu lý do) và mở M2.
// Theo khách sạn (lessons #25): đổi vai trò / khách sạn ⇒ bỏ lượt đang bay, xoá lọc, xem trước lại; phản hồi của lượt cũ / khách sạn khác bị bỏ (số lượt + so `hotelId`).

import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GEmptyStateComponent, GErrorStateComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, pageBtn } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { NightAuditClosePreviewDTO, NightAuditIssueDTO, NightAuditIssueLevel, NightAuditPopupData } from '../night-audit.model';
import { NightAuditService } from '../night-audit.service';
import { NightAuditBandComponent, NightAuditFact } from '../parts/night-audit-band.component';
import {
  NIGHT_AUDIT_PAGE_SIZE, NightAuditFixTarget, afterCloseConfirm, closeLockReason, codeName, dayText, failClosedRoleKeys, moduleOptions, previewExpired, staleTurn, openInNewTab
} from '../night-audit.util';
import { NightAuditCloseSummaryComponent } from '../parts/night-audit-close-summary.component';
import { NightAuditChoice, NightAuditCloseWorkComponent } from '../parts/night-audit-close-work.component';
import { NightAuditCloseConfirmComponent } from './night-audit-close-confirm.component';
import { NightAuditLogComponent } from '../log/night-audit-log.component';

@Component({
  selector: 'app-night-audit-close',
  templateUrl: './night-audit-close.component.html',
  styleUrl: './night-audit-close.component.scss',
  imports: [SharedModule, NightAuditBandComponent, GEmptyStateComponent, GErrorStateComponent, NightAuditCloseSummaryComponent, NightAuditCloseWorkComponent],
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
  /** Lựa chọn của ô lọc Module (dựng từ bảng Kết quả kiểm của lượt đang xem). */
  moduleChoices: NightAuditChoice[] = [];

  /** Lần đọc bản lưu tạm gần nhất (ms) — quá 60 phút ⇒ xem trước lại. */
  private lastReadAt: number | null = null;
  /** Số lượt đọc: phản hồi của lượt cũ bị bỏ. */
  private seq = 0;
  private destroyed = false;
  private openedHotel: unknown;
  private sub?: Subscription;

  /** Dựng hộp: gắn service vào lớp nền (quyền, hộp thoại), nhớ khách sạn lúc mở. */
  constructor(
    injector: Injector,
    private readonly dialogRef: MatDialogRef<NightAuditCloseComponent>,
    @Inject(MAT_DIALOG_DATA) public data: NightAuditPopupData,
  ) {
    super(injector, NightAuditService);
    this.openedHotel = this.roleContext.currentDepartment;
  }

  /** Đóng hộp (nút × và Esc). */
  close(): void { this.dialogRef.close(); }

  /** Đóng hộp SAU KHI đã đóng ngày: trả ngày vừa đóng để trang «Ngày hệ thống» mở lối sang báo cáo (A-238). */
  leaveClosed(closedDay: string | null | undefined): void { this.dialogRef.close(closedDay ?? undefined); }

  /** FAIL-CLOSED quyền (RD-75) cho Index · Detail · CloseDay · ReopenDay. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared);
  }

  /** Khởi tạo lớp nền rồi — CHỈ khi có quyền CloseDay — chạy lượt xem trước đầu tiên. */
  override ngOnInit() {
    super.ngOnInit();
    if (this.hasRole(this.roleKey.CloseDay)) this.runPreview();
  }

  /** Đóng hộp: lượt đang bay không được ghi vào hộp đã đóng. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.sub?.unsubscribe();
  }

  /** Đổi khách sạn thật (không tính đồng bộ danh mục): dữ liệu cũ thuộc khách sạn khác ⇒ xoá, bỏ lọc, xem trước lại. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account' || sameHotel(this.openedHotel as number, this.roleContext.currentDepartment)) return;
    this.openedHotel = this.roleContext.currentDepartment;
    this.preview = null;
    this.data.day = null;
    this.issues = [];
    this.moduleFilter = '';
    this.levelFilter = '';
    this.moduleChoices = [];
    if (this.hasRole(this.roleKey.CloseDay)) this.runPreview();
  }

  /** Tiêu đề «Đóng ngày · [khách sạn]». */
  get pageTitle(): string {
    const title = this.translate.instant('night-audit.closeDay.title');
    const hotel = (this.preview ?? this.data.day)?.hotelName;
    return hotel ? `${title} · ${hotel}` : title;
  }

  /** Dải ô đầu hộp: Ngày hệ thống D · Ngày đồng hồ C · Ngày sau khi đóng D + 1. Chưa có lượt xem trước ⇒ D và C lấy từ trang mở hộp. */
  get facts(): NightAuditFact[] {
    const known = this.preview ?? this.data.day;
    return [
      { label: 'night-audit.businessDate', value: dayText(known?.businessDate) || '—' },
      { label: 'night-audit.clockDate', value: dayText(known?.clockDate) || '—' },
      { label: 'night-audit.closeDay.nextDate', value: dayText(this.preview?.nextDate) || '—' },
    ];
  }

  /** Lý do khoá nút «Đóng ngày» (khoá dịch) — null = mở. */
  get lockReason(): string | null {
    return closeLockReason(this.preview, this.state === 'loading' || this.refreshing);
  }

  /** Nút đầu trang (header lọc theo quyền): Kiểm tra lại (viền, khoá khi chưa có ngày hệ thống) · Nhật ký đóng ngày (hiện thẳng) · Trợ giúp. «Đóng ngày» nằm TRONG khối trạng thái (dev 2026-12-12). KHÔNG Xuất / Lịch sử (UI-11-02-8). */
  get pageActions() {
    const busy = this.state === 'loading' || this.refreshing;
    return [
      pageBtn('refresh', this.translate.instant('night-audit.closeDay.recheck'), () => this.runPreview(), { role: this.roleKey.CloseDay, out: true, loading: busy, readSafe: true, disabled: this.preview?.hasBusinessDate === false }),
      pageBtn('history', this.translate.instant('night-audit.log.title'), () => this.openLog(), { role: this.roleKey.Index, out: true, readSafe: true }),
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
    this.moduleChoices = moduleOptions(dto.checks, (m) => codeName((key) => this.translate.instant(key), 'module', m));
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

  // Đang xem trước lại (`refreshing`): đọc riêng trang sẽ huỷ lượt đó và để vạch tiến trình kẹt ⇒ chạy lại lượt xem trước (đã mang bộ lọc đang chọn).
  /** Đọc một trang Vướng từ bản lưu tạm của lượt đang xem; quá hạn / máy chủ chạy lượt mới ⇒ xem trước lại cả màn. */
  loadIssues(): void {
    const p = this.preview;
    if (!p || this.refreshing || previewExpired(this.lastReadAt, Date.now())) { this.runPreview(); return; }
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

  /** Mở M2 «Hộp xác nhận đóng ngày» (`dialog-xl`, Esc / nền không đóng); hộp tự chạy lại xem trước. Đóng ngày xong ⇒ đóng cả hộp này về trang «Ngày hệ thống» (D2, dev 2026-12-24); ERR-DAY / bị chặn ⇒ màn xem trước lại. */
  openConfirm(): void {
    if (this.lockReason !== null || !this.hasRole(this.roleKey.CloseDay)) return;
    const day = this.preview?.businessDate;
    this.dialog.open(NightAuditCloseConfirmComponent, {
      data: { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, seed: this.preview, onDone: (closed: boolean) => (afterCloseConfirm(closed) === 'leave' ? this.leaveClosed(day) : this.runPreview()) },
      autoFocus: false, disableClose: true, panelClass: ['dialog-xl'],
    });
  }

  /** Mở chỗ sửa của module sở hữu dữ liệu (đích đã lọc qua `resolveFixLink`) ở TAB MỚI — hộp giữ nguyên; sửa xong quay lại bấm «Kiểm tra lại». */
  openFix(target: NightAuditFixTarget): void {
    openInNewTab(this.router, this.roleContext.currentRoleCodePath, target.path, target.queryParams);
  }

  /** «Nhật ký đóng ngày»: mở hộp F-11-04 đè lên hộp này, không mất lượt xem trước đang xem. */
  openLog(): void {
    if (!this.hasRole(this.roleKey.Index)) return;
    this.dialog.open(NightAuditLogComponent, {
      data: { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey }, autoFocus: false, panelClass: ['dialog-2xl'],
    });
  }
}
