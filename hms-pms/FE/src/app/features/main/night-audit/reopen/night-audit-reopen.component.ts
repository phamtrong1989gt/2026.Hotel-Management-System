// reopen/night-audit-reopen.component.ts — F-11-03 M1 «Mở lại ngày» (screens.yaml NightAuditReopenBoard, analytics-dashboard mượn khuôn — UI-11-03-1). HỘP `dialog-xl` mở từ trang Ngày hệ thống (cùng controller NightAudit, quyền ReopenDay — decisions #19).
// Mở màn / «Kiểm tra lại» = MỘT lượt xem trước GATE-06 MỚI (PreviewReopen; làm mới ExpectedDate, ExpectedLogId, Hạn mở lại — R-11-03-5). Đổi trang Vướng đọc bản lưu tạm (ReopenIssues); quá 60 phút / `restarted` ⇒ xem trước lại.
// Ô «Hạn mở lại»: CF-30 = 0 ⇒ «Không cho mở lại» + cách bật (decisions #15, UI-11-03-4: liên kết sang Khách sạn chỉ khi vai trò thấy controller Hotel). Dòng mới nhất không phải Close / quá hạn / CF-30 = 0 ⇒ ẩn thẻ Vướng.
// Nút «Mở lại ngày» ở chân hộp, luôn hiện, khoá kèm chú thích (UI-11-03-3); bấm ⇒ M2 (hộp cảnh báo trách nhiệm). Theo khách sạn (lessons #25): đổi vai trò ⇒ bỏ lượt cũ, xem trước lại.

import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { NightAuditCountPipe } from '../night-audit-count.pipe';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, pageBtn } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { NightAuditIssueDTO, NightAuditPopupData, NightAuditReopenPreviewDTO } from '../night-audit.model';
import { NightAuditService } from '../night-audit.service';
import { NightAuditBandComponent, NightAuditFact } from '../parts/night-audit-band.component';
import {
  NIGHT_AUDIT_PAGE_SIZE, NightAuditDeadlineView, NightAuditFixTarget, dayText, deadlineView, failClosedRoleKeys, previewExpired, reopenHidesIssues, reopenLockReason, staleTurn, openInNewTab
} from '../night-audit.util';
import { NightAuditCheckTableComponent } from '../parts/night-audit-check-table.component';
import { NightAuditIssueTableComponent } from '../parts/night-audit-issue-table.component';
import { NightAuditReopenConfirmComponent } from './night-audit-reopen-confirm.component';

@Component({
  selector: 'app-night-audit-reopen',
  templateUrl: './night-audit-reopen.component.html',
  styleUrl: '../parts/night-audit-recheck-bar.scss',
  imports: [SharedModule, NightAuditCountPipe, NightAuditBandComponent, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, NightAuditCheckTableComponent, NightAuditIssueTableComponent],
  providers: [NightAuditService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NightAuditReopenComponent extends BaseMainModuleComponent<NightAuditReopenPreviewDTO, NightAuditService> implements OnInit, OnDestroy {
  override moduleName = 'NightAudit';
  override modulePrefix = 'night-audit';
  override tableColumnSettingKey = 'NightAuditReopen';
  override isChangeUrl = false;
  override isPathToParrams = false;
  override isStaticData = true;
  override columnConfigs: TableColumnConfig[] = [];

  /** Thân màn: lần đầu đang kiểm · đã có kết quả · lỗi tải. */
  state: 'loading' | 'ready' | 'error' = 'loading';
  /** Đang chạy lượt mới, giữ dữ liệu cũ. */
  refreshing = false;
  /** Đang đọc một trang Vướng. */
  issuesBusy = false;
  errorMessage = '';
  /** Lượt xem trước đang xem. */
  preview: NightAuditReopenPreviewDTO | null = null;
  issues: NightAuditIssueDTO[] = [];
  issueTotal = 0;
  pageIndex = 1;
  pageSize = NIGHT_AUDIT_PAGE_SIZE;

  private lastReadAt: number | null = null;
  private seq = 0;
  private destroyed = false;
  /** Khách sạn lúc mở hộp (lessons #25). */
  private openedHotel: unknown;
  private sub?: Subscription;

  /** Dựng hộp: gắn service vào lớp nền (quyền, hộp thoại). */
  constructor(
    injector: Injector,
    private readonly dialogRef: MatDialogRef<NightAuditReopenComponent>,
    @Inject(MAT_DIALOG_DATA) public data: NightAuditPopupData,
  ) {
    super(injector, NightAuditService);
    this.openedHotel = this.roleContext.currentDepartment;
  }

  /** Đóng hộp (nút «Đóng», nút × và Esc). */
  close(): void { this.dialogRef.close(); }

  /** FAIL-CLOSED quyền (RD-75) cho Index · Detail · CloseDay · ReopenDay. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared);
  }

  /** Khởi tạo lớp nền rồi — CHỈ khi có quyền ReopenDay — chạy lượt xem trước đầu tiên. */
  override ngOnInit() {
    super.ngOnInit();
    if (this.hasRole(this.roleKey.ReopenDay)) this.runPreview();
  }

  /** Rời màn: lượt đang bay không được ghi vào màn đã đóng. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.sub?.unsubscribe();
  }

  /** Đổi vai trò / khách sạn: xoá dữ liệu cũ, xem trước lại. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account' || sameHotel(this.openedHotel as number, this.roleContext.currentDepartment)) return;
    this.openedHotel = this.roleContext.currentDepartment;
    this.preview = null;
    this.data.day = null;
    this.issues = [];
    if (this.hasRole(this.roleKey.ReopenDay)) this.runPreview();
  }

  /** Tiêu đề «Mở lại ngày · [khách sạn]». */
  get pageTitle(): string {
    const title = this.translate.instant('night-audit.reopen.title');
    const hotel = (this.preview ?? this.data.day)?.hotelName;
    return hotel ? `${title} · ${hotel}` : title;
  }

  /** Lý do khoá nút «Mở lại ngày» (khoá dịch) — null = mở. */
  get lockReason(): string | null {
    return reopenLockReason(this.preview, this.state === 'loading' || this.refreshing);
  }

  /** Ô «Hạn mở lại». */
  get deadline(): NightAuditDeadlineView {
    return deadlineView(this.preview?.deadlineState, this.preview?.deadline);
  }

  /** Đầu hộp: ngày đang dùng · ngày được mở lại · hạn mở lại. */
  get facts(): NightAuditFact[] {
    const p = this.preview;
    const limit = this.deadline.text;
    return [
      { label: 'night-audit.businessDate', value: dayText((p ?? this.data.day)?.businessDate) || '—' },
      { label: 'night-audit.reopen.reopenDate', value: dayText(p?.reopenDate) || '—' },
      { label: 'night-audit.reopen.deadline', value: limit ? this.translate.instant(limit.key, limit.params) : '—' },
    ];
  }

  /** Ẩn thẻ Vướng (dòng mới nhất không phải Close / quá hạn / CF-30 = 0). */
  get hideIssues(): boolean {
    return reopenHidesIssues(this.preview);
  }

  /** Vai trò thấy controller Hotel (menu Khách sạn) ⇒ hiện liên kết sang cấu hình khách sạn khi CF-30 = 0 (UI-11-03-4). */
  get canOpenHotel(): boolean {
    return (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === 'Hotel');
  }

  /** Ngày `dd/MM/yyyy`. */
  day(iso: string | null | undefined): string { return dayText(iso); }

  /** Chữ nút chính ở chân hộp: kèm ngày được mở lại khi đã đọc được. */
  get reopenLabel(): string {
    const date = this.preview?.reopenDate;
    return date ? this.translate.instant('night-audit.reopen.reopenTo', { date: this.day(date) }) : this.translate.instant('night-audit.reopen.title');
  }

  /** Nút đầu hộp: Kiểm tra lại · Trợ giúp (nút ghi «Mở lại ngày» ở chân hộp). KHÔNG Xuất / Lịch sử (UI-11-03-8). */
  get pageActions() {
    const busy = this.state === 'loading' || this.refreshing;
    return [
      pageBtn('refresh', this.translate.instant('night-audit.closeDay.recheck'), () => this.runPreview(), { role: this.roleKey.ReopenDay, out: true, loading: busy, readSafe: true }),
      this.baseHelpAction,
    ];
  }

  /** Chạy MỘT lượt xem trước GATE-06 MỚI: lần đầu skeleton; đã có dữ liệu thì giữ + vạch tiến trình. */
  runPreview(): void {
    const turn = ++this.seq;
    const department = this.roleContext.currentDepartment;
    if (this.preview) this.refreshing = true; else this.state = 'loading';
    this.errorMessage = '';
    this.sub?.unsubscribe();
    this.sub = this.service.previewReopen({ pageIndex: 1, pageSize: this.pageSize }).subscribe({
      next: (res) => {
        if (staleTurn(this.destroyed, turn, this.seq) || department !== this.roleContext.currentDepartment) return;
        const result = this.responseAdapter.mutation(res);
        const dto = this.responseAdapter.payload<NightAuditReopenPreviewDTO>(res) ?? null;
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

  /** Nhận một lượt xem trước: thay toàn bộ, về trang 1, ghi mốc đọc. */
  private apply(dto: NightAuditReopenPreviewDTO): void {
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
    if (this.preview) this.gSnack.error({ title: message || this.translate.instant('night-audit.reopen.loadError') });
    else this.state = 'error';
  }

  // Đang xem trước lại (`refreshing`): đọc riêng trang sẽ huỷ lượt đó và để vạch tiến trình kẹt ⇒ chạy lại lượt xem trước (đã mang bộ lọc đang chọn).
  /** Đọc một trang Vướng từ bản lưu tạm; quá hạn / máy chủ chạy lượt mới ⇒ xem trước lại cả màn. */
  loadIssues(): void {
    const p = this.preview;
    if (!p || this.refreshing || previewExpired(this.lastReadAt, Date.now())) { this.runPreview(); return; }
    const turn = ++this.seq;
    const department = this.roleContext.currentDepartment;
    this.issuesBusy = true;
    this.sub?.unsubscribe();
    this.sub = this.service.reopenIssues({ previewRunId: p.previewRunId, pageIndex: this.pageIndex, pageSize: this.pageSize }).subscribe({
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

  /** Đổi trang / cỡ trang của bảng Vướng. */
  onIssuePage(e: { pageIndex: number; pageSize: number }): void { this.pageIndex = e.pageIndex; this.pageSize = e.pageSize; this.loadIssues(); }

  /** Mở M2 «Hộp cảnh báo trách nhiệm» (`dialog-md`, Esc / nền không đóng) với lượt xem trước đang xem; xong / ERR-DAY / ERR-STATE / bị chặn ⇒ màn xem trước lại. */
  openConfirm(): void {
    if (this.lockReason !== null || !this.preview || !this.hasRole(this.roleKey.ReopenDay)) return;
    this.dialog.open(NightAuditReopenConfirmComponent, {
      data: { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, preview: this.preview, onDone: () => this.runPreview() },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }

  /** Mở chỗ sửa của module sở hữu dữ liệu (đích đã lọc qua `resolveFixLink`) ở TAB MỚI — hộp giữ nguyên; sửa xong quay lại bấm «Kiểm tra lại». */
  openFix(target: NightAuditFixTarget): void {
    openInNewTab(this.router, this.roleContext.currentRoleCodePath, target.path, target.queryParams);
  }

  /** Sang một màn trong ứng dụng (tab mới) dưới vai trò đang dùng. */
  go(path: string[]): void {
    openInNewTab(this.router, this.roleContext.currentRoleCodePath, path);
  }
}
