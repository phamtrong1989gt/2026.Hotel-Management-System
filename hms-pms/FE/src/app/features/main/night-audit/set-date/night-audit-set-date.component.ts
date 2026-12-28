// set-date/night-audit-set-date.component.ts — F-11-05 M1 «Sửa ngày hệ thống» (screens.yaml NightAuditSetDateBoard, analytics-dashboard mượn khuôn — đợt 3, A-135). HỘP `dialog-xl` mở từ trang Ngày hệ thống
// (cùng controller NightAudit, quyền SetDate — decisions #19, #29). Mở hộp ⇒ phần đầu (D · C · L · khoảng chọn được) KHÔNG chạy cổng; chọn N ⇒ xem trước GATE-06 (máy chủ kiểm ba điều kiện của N
// rồi chạy cổng với FromDate = min(N, D)); «Kiểm tra lại» = lượt mới. Đổi trang Vướng đọc bản lưu tạm (SetDateIssues); quá 60 phút / `restarted` ⇒ xem trước lại.
// Nút «Sửa ngày hệ thống» ở chân hộp, luôn hiện, khoá kèm chú thích (R-11-05-30); bấm ⇒ M2 (hộp xác nhận + lý do). Theo khách sạn (lessons #25): đổi vai trò ⇒ bỏ lượt cũ, đọc lại.

import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ValidationErrors } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Subscription } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import type { ControlOptions } from '@core/models/app.model';
import { NightAuditCountPipe } from '../night-audit-count.pipe';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, pageBtn } from '@ui/base/base-main-module.component';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { NightAuditIssueDTO, NightAuditPopupData, NightAuditSetDatePreviewDTO } from '../night-audit.model';
import { NightAuditService } from '../night-audit.service';
import { NightAuditBandComponent, NightAuditFact } from '../parts/night-audit-band.component';
import { NIGHT_AUDIT_PAGE_SIZE, NightAuditFixTarget, failClosedRoleKeys, previewExpired, staleTurn, openInNewTab, dayText } from '../night-audit.util';
import { NightAuditCheckTableComponent } from '../parts/night-audit-check-table.component';
import { NightAuditIssueTableComponent } from '../parts/night-audit-issue-table.component';
import { NightAuditSetDateConfirmComponent } from './night-audit-set-date-confirm.component';
import { isoDay, setDateLockReason, setDateRangeText } from './night-audit-set-date.util';

@Component({
  selector: 'app-night-audit-set-date',
  templateUrl: './night-audit-set-date.component.html',
  styleUrl: '../parts/night-audit-recheck-bar.scss',
  imports: [SharedModule, NightAuditCountPipe, NightAuditBandComponent, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, NightAuditCheckTableComponent, NightAuditIssueTableComponent],
  providers: [NightAuditService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NightAuditSetDateComponent extends BaseMainModuleComponent<NightAuditSetDatePreviewDTO, NightAuditService> implements OnInit, OnDestroy {
  override moduleName = 'NightAudit';
  override modulePrefix = 'night-audit';
  override tableColumnSettingKey = 'NightAuditSetDate';
  override isChangeUrl = false;
  override isPathToParrams = false;
  override isStaticData = true;
  override columnConfigs: TableColumnConfig[] = [];

  /** Thân màn: lần đầu đang đọc · đã có dữ liệu · lỗi tải. */
  state: 'loading' | 'ready' | 'error' = 'loading';
  /** Đang chạy lượt mới, giữ dữ liệu cũ. */
  refreshing = false;
  /** Đang đọc một trang Vướng. */
  issuesBusy = false;
  errorMessage = '';
  /** Lượt xem trước đang xem. */
  preview: NightAuditSetDatePreviewDTO | null = null;
  /** Ngày mới N đang chọn (`yyyy-MM-dd`). */
  picked: string | null = null;
  /**
   * Ô «Ngày mới N» là ô THẬT của một form (dev 2026-12-24 S5b): lỗi của ngày đã chọn (máy chủ kiểm ba điều kiện của N ở lượt xem trước) là validator của chính ô — lõi hiện dưới ô,
   * không còn khung báo lỗi riêng. Nút «Sửa ngày hệ thống» vẫn khoá theo cổng (`lockReason`, có chú thích).
   */
  readonly pickForm = new FormGroup({ newDate: new FormControl<Date | null>(null, [(c) => this.newDateRule(c)]) });
  readonly pickOptions: Record<string, ControlOptions> = this.appCommon.getAllControlOptions(this.pickForm, 'night-audit.setDate');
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
    private readonly dialogRef: MatDialogRef<NightAuditSetDateComponent>,
    @Inject(MAT_DIALOG_DATA) public data: NightAuditPopupData,
  ) {
    super(injector, NightAuditService);
    this.openedHotel = this.roleContext.currentDepartment;
  }

  /** Đóng hộp (nút «Đóng», nút × và Esc). */
  close(): void { this.dialogRef.close(); }

  /** FAIL-CLOSED quyền (RD-75) cho mọi hành động của controller NightAudit. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared);
  }

  /** Khởi tạo lớp nền rồi — CHỈ khi có quyền SetDate — đọc phần đầu (chưa chọn N, chưa chạy cổng). */
  override ngOnInit() {
    super.ngOnInit();
    this.watchNewDate();
    if (this.hasRole(this.roleKey.SetDate)) this.runPreview();
  }

  /** Đổi ô «Ngày mới N» (gõ hoặc chọn lịch) ⇒ ghi lại và xem trước với N mới. */
  private watchNewDate(): void {
    this.pickForm.controls.newDate.valueChanges.pipe(takeUntilDestroyed(this.injector.get(DestroyRef))).subscribe((value) => this.onNewDate(value));
  }

  /** Rời màn: lượt đang bay không được ghi vào màn đã đóng. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.sub?.unsubscribe();
  }

  /** Đổi vai trò / khách sạn: bỏ N và lượt cũ, đọc lại phần đầu. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account' || sameHotel(this.openedHotel as number, this.roleContext.currentDepartment)) return;
    this.openedHotel = this.roleContext.currentDepartment;
    this.preview = null;
    this.data.day = null;
    this.picked = null;
    this.pickForm.reset({ newDate: null }, { emitEvent: false });
    this.issues = [];
    if (this.hasRole(this.roleKey.SetDate)) this.runPreview();
  }

  /** Tiêu đề «Sửa ngày hệ thống · [khách sạn]». */
  get pageTitle(): string {
    const title = this.translate.instant('night-audit.setDate.title');
    const hotel = (this.preview ?? this.data.day)?.hotelName;
    return hotel ? `${title} · ${hotel}` : title;
  }

  /** Lý do khoá nút «Sửa ngày hệ thống» (khoá dịch) — null = mở. */
  get lockReason(): string | null {
    return setDateLockReason(this.preview, this.picked, this.state === 'loading' || this.refreshing);
  }

  /** Câu khoảng ngày chọn được (L, C + 1]. */
  get rangeText(): { key: string; params: Record<string, string> } {
    return setDateRangeText(this.preview);
  }

  /** Ba ngày đầu hộp: đang dùng · đồng hồ · đóng gần nhất. Chưa có lượt xem trước ⇒ hai ngày đầu lấy từ trang mở hộp. */
  get facts(): NightAuditFact[] {
    const known = this.preview ?? this.data.day;
    return [
      { label: 'night-audit.businessDate', value: dayText(known?.businessDate) || '—' },
      { label: 'night-audit.clockDate', value: dayText(known?.clockDate) || '—' },
      { label: 'night-audit.setDate.lastClosed', value: dayText(this.preview?.lastClosedDate) || '—' },
    ];
  }

  /** Dải trạng thái xanh (đủ điều kiện sửa ngày) — getter riêng thay vì đọc cờ ở template (A-138 (4)). */
  get bandOk(): boolean {
    return !!this.preview?.canSetDate;
  }

  /** Biểu tượng của dải trạng thái. */
  get bandIcon(): string {
    return this.bandOk ? 'check_circle' : 'block';
  }

  /** Đã chạy cổng cho N đang chọn (hiện dải trạng thái + hai thẻ). */
  get hasGate(): boolean {
    const p = this.preview;
    return !!p && !!this.picked && isoDay(p.newDate) === this.picked && !p.dateErrorCode && !!p.previewRunId;
  }

  /** Lỗi của ngày đã chọn do máy chủ trả ở lượt xem trước (validator của ô «Ngày mới N»): chỉ áp khi lượt xem trước trả lời đúng ngày đang chọn. */
  private newDateRule(control: AbstractControl): ValidationErrors | null {
    const p = this.preview;
    if (!p?.dateErrorCode || !p.dateErrorMessage || !control.value) return null;
    const answered = isoDay(p.newDate);
    return answered && answered !== isoDay(control.value) ? null : { server: p.dateErrorMessage };
  }

  /** Nút đầu hộp: Kiểm tra lại · Trợ giúp (nút ghi «Sửa ngày hệ thống» ở chân hộp). */
  get pageActions() {
    const busy = this.state === 'loading' || this.refreshing;
    return [
      pageBtn('refresh', this.translate.instant('night-audit.closeDay.recheck'), () => this.runPreview(), { role: this.roleKey.SetDate, out: true, loading: busy, readSafe: true }),
      this.baseHelpAction,
    ];
  }

  /** Đổi ô Ngày mới N: ghi lại rồi xem trước với N mới (ô trống ⇒ chỉ phần đầu). */
  onNewDate(value: unknown): void {
    this.picked = isoDay(value);
    this.runPreview();
  }

  /** Chạy MỘT lượt xem trước MỚI với N đang chọn: lần đầu skeleton; đã có dữ liệu thì giữ + vạch tiến trình. */
  runPreview(): void {
    const turn = ++this.seq;
    const department = this.roleContext.currentDepartment;
    if (this.preview) this.refreshing = true; else this.state = 'loading';
    this.errorMessage = '';
    this.sub?.unsubscribe();
    this.sub = this.service.previewSetDate({ newDate: this.picked, pageIndex: 1, pageSize: this.pageSize }).subscribe({
      next: (res) => {
        if (staleTurn(this.destroyed, turn, this.seq) || department !== this.roleContext.currentDepartment) return;
        const result = this.responseAdapter.mutation(res);
        const dto = this.responseAdapter.payload<NightAuditSetDatePreviewDTO>(res) ?? null;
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
  private apply(dto: NightAuditSetDatePreviewDTO): void {
    this.preview = dto;
    this.issues = dto.issues ?? [];
    this.issueTotal = dto.issueTotal ?? 0;
    this.pageIndex = 1;
    this.lastReadAt = Date.now();
    const control = this.pickForm.controls.newDate;
    control.updateValueAndValidity({ emitEvent: false });   // lỗi của N đổi theo lượt xem trước mới
    if (control.invalid) control.markAsTouched();
    this.state = 'ready';
    this.refreshing = false;
    this.issuesBusy = false;
  }

  /** Đọc lỗi: chưa có dữ liệu ⇒ thẻ lỗi + «Thử lại»; đã có ⇒ giữ dữ liệu cũ, báo câu lỗi. */
  private fail(message: string): void {
    this.refreshing = false;
    this.issuesBusy = false;
    this.errorMessage = message;
    if (this.preview) this.gSnack.error({ title: message || this.translate.instant('night-audit.setDate.loadError') });
    else this.state = 'error';
  }

  // Đang xem trước lại (`refreshing`): đọc riêng trang sẽ huỷ lượt đó và để vạch tiến trình kẹt ⇒ chạy lại lượt xem trước (đã mang bộ lọc đang chọn).
  /** Đọc một trang Vướng từ bản lưu tạm; quá hạn / máy chủ chạy lượt mới ⇒ xem trước lại cả màn. */
  loadIssues(): void {
    const p = this.preview;
    if (!p || !this.hasGate || this.refreshing || previewExpired(this.lastReadAt, Date.now())) { this.runPreview(); return; }
    const turn = ++this.seq;
    const department = this.roleContext.currentDepartment;
    this.issuesBusy = true;
    this.sub?.unsubscribe();
    this.sub = this.service.setDateIssues({ previewRunId: p.previewRunId, newDate: this.picked, pageIndex: this.pageIndex, pageSize: this.pageSize }).subscribe({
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

  /** Mở M2 «Hộp xác nhận sửa ngày» (`dialog-md`, Esc / nền không đóng) với lượt xem trước đang xem; xong / ERR-DAY / ERR-STATE / bị chặn ⇒ màn đọc lại. */
  openConfirm(): void {
    if (this.lockReason !== null || !this.preview || !this.hasRole(this.roleKey.SetDate)) return;
    this.dialog.open(NightAuditSetDateConfirmComponent, {
      data: { dto: null, modulePrefix: this.modulePrefix, moduleName: this.moduleName, roleKey: this.roleKey, preview: this.preview, onDone: (done: boolean) => this.afterConfirm(done) },
      autoFocus: false, disableClose: true, panelClass: ['dialog-md'],
    });
  }

  /**
   * Sau hộp: đã sửa ⇒ bỏ N (ngày hệ thống đã đổi) rồi đọc lại; kết cục khác ⇒ xem trước lại với N đang chọn.
   * Bỏ N là bỏ CẢ ô «Ngày mới» (giá trị, chạm, lỗi): ô vẫn giữ ngày cũ trong khi trang báo «chưa chọn» là lệch (review 24/12 R5). `emitEvent: false` để không kích một lượt xem trước thứ hai.
   * @param done true khi lệnh Sửa ngày đã ghi xong
   */
  private afterConfirm(done: boolean): void {
    if (done) {
      this.picked = null;
      this.pickForm.reset({ newDate: null }, { emitEvent: false });
    }
    this.runPreview();
  }

  /** Mở chỗ sửa của module sở hữu dữ liệu (đích đã lọc qua `resolveFixLink`) ở TAB MỚI — hộp giữ nguyên; sửa xong quay lại bấm «Kiểm tra lại». */
  openFix(target: NightAuditFixTarget): void {
    openInNewTab(this.router, this.roleContext.currentRoleCodePath, target.path, target.queryParams);
  }
}
