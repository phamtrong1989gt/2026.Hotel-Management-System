// scan/night-audit-scan.component.ts — F-11-06 M1 «Rà soát dữ liệu» (screens.yaml NightAuditScanBoard, analytics-dashboard mượn khuôn — đợt 3, A-135). HỘP `dialog-2xl` mở từ trang Ngày hệ thống (cùng controller
// NightAudit; quyền ScanIndex xem · ScanRun chạy / chạy lại ngày · ScanExport xuất — decisions #30). Mở màn ⇒ ScanInfo (khoảng mặc định, danh mục bộ lọc) + lượt gần nhất còn hạn (R-11-06 VIEW 2);
// KHÔNG tự chạy. «Chạy rà soát» chạy ĐỒNG BỘ ở máy chủ (decisions #31): màn hiện vạch tiến trình, rời màn ⇒ huỷ yêu cầu (máy chủ dừng, không lưu). Kết quả nhóm theo module rồi ngày; ngày
// «Chưa rà soát xong» có nút Chạy lại riêng ngày; bảng Vướng đọc bản tạm (ScanIssues) theo bộ lọc Ngày / Mức; Xuất file = đúng phần đang hiển thị. Theo khách sạn (lessons #25).

import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ValidationErrors } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { DatePipe } from '@angular/common';
import { HttpResponse } from '@angular/common/http';
import { Subscription, firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import type { ControlOptions } from '@core/models/app.model';
import { NightAuditCountPipe } from '../night-audit-count.pipe';
import { NightAuditNamePipe } from '../night-audit-name.pipe';
import { GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { BaseMainModuleComponent, TableColumnConfig, pageBtn } from '@ui/base/base-main-module.component';
import type { SimpleTableColumn } from '@ui/simple-table/simple-table.state';
import type { ContextChange } from '@core/services/role-context.service';
import { sameHotel } from '../../../shared/catalog-edit-stamp.util';
import { downloadBlob, fileNameFromContentDisposition } from '@core/utils/download.util';
import { NightAuditPopupData, NightAuditScanDayDTO, NightAuditScanInfoDTO, NightAuditScanIssueDTO, NightAuditScanIssuePageDTO, NightAuditScanResultDTO, NightAuditScanRowDTO } from '../night-audit.model';
import { NightAuditService } from '../night-audit.service';
import { codeName, NIGHT_AUDIT_LEVELS, NIGHT_AUDIT_PAGE_SIZE, NightAuditFixTarget, NightAuditTone, dayText, failClosedRoleKeys, staleTurn, openInNewTab } from '../night-audit.util';
import { NightAuditIssueTableComponent } from '../parts/night-audit-issue-table.component';
import { isoDay } from '../set-date/night-audit-set-date.util';
import { stableDayDate } from '../../../shared/stable-day-date.util';
import {
  NIGHT_AUDIT_SCAN_EXPIRED, NightAuditScanFilter, NightAuditScanGroup, buildScanCommand, groupScanRows, scanCheckChoices, scanExportLocked, scanIssueQuery, scanRangeFieldErrors, scanRejectCode,
  scanStatusTone, unfinishedDays,
} from './night-audit-scan.util';

@Component({
  selector: 'app-night-audit-scan',
  templateUrl: './night-audit-scan.component.html',
  imports: [SharedModule, NightAuditCountPipe, NightAuditNamePipe, DatePipe, GEmptyStateComponent, GErrorStateComponent, GSkeletonComponent, NightAuditIssueTableComponent],
  providers: [NightAuditService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class NightAuditScanComponent extends BaseMainModuleComponent<NightAuditScanResultDTO, NightAuditService> implements OnInit, OnDestroy {
  override moduleName = 'NightAudit';
  override modulePrefix = 'night-audit';
  override tableColumnSettingKey = 'NightAuditScan';
  override isChangeUrl = false;
  override isPathToParrams = false;
  override isStaticData = true;
  override columnConfigs: TableColumnConfig[] = [];

  /** Đầu màn: đang đọc · sẵn sàng · lỗi tải. */
  state: 'loading' | 'ready' | 'error' = 'loading';
  errorMessage = '';
  info: NightAuditScanInfoDTO | null = null;
  /** Bộ lọc của hàng lọc (chưa chạy). */
  filter: NightAuditScanFilter = { from: null, to: null, module: null, checkCode: null };
  /**
   * Hai ô ngày của hàng lọc là ô THẬT của một form (dev 2026-12-24 S5b): luật khoảng ngày là validator của TỪNG ô — lõi hiện lỗi dưới ô, bấm «Chạy rà soát» khi còn lỗi thì tô đỏ và nhảy tới ô;
   * không còn khung báo lỗi riêng, nút «Chạy rà soát» không khoá theo lỗi này. Luật «Từ ≤ Đến» và «tối đa N ngày» đặt ở CẢ HAI ô.
   */
  readonly dateForm = new FormGroup({
    from: new FormControl<Date | null>(null, [(c) => this.rangeRule(c, 'from')]),
    to: new FormControl<Date | null>(null, [(c) => this.rangeRule(c, 'to')]),
  });
  readonly dateOptions: Record<string, ControlOptions> = this.appCommon.getAllControlOptions(this.dateForm, 'night-audit.scan');
  /** Đang chạy / chạy lại ngày ở máy chủ. */
  running = false;
  /** Đang xuất tệp. */
  exporting = false;
  /** Lượt đang xem đã hết hạn ở máy chủ (R-11-06-24) ⇒ bỏ kết quả, hiện «hãy chạy lại», khoá Xuất. */
  expired = false;
  /** Kết quả của lượt đang xem (bản tạm). */
  result: NightAuditScanResultDTO | null = null;
  issues: NightAuditScanIssueDTO[] = [];
  issueTotal = 0;
  issuesBusy = false;
  pageIndex = 1;
  pageSize = NIGHT_AUDIT_PAGE_SIZE;
  /** Bộ lọc bảng Vướng (đọc bản tạm). */
  viewDate: string | null = null;
  viewLevel: string | null = null;
  levelOptions: { id: string; name: string }[] = [];

  readonly rowColumns: SimpleTableColumn<NightAuditScanRowDTO>[] = [
    { key: 'stt', type: 'stt', label: 'base.order', width: '4rem' },
    { key: 'date', label: 'night-audit.scan.date', width: '110px' },
    { key: 'checkCode', label: 'night-audit.check.condition', width: '240px' },
    { key: 'status', label: 'night-audit.check.status', width: '190px' },
    { key: 'issueCount', label: 'night-audit.check.issueCount', width: '110px' },
    { key: 'note', label: 'night-audit.scan.note' },
  ];

  readonly dayColumns: SimpleTableColumn<NightAuditScanDayDTO>[] = [
    { key: 'stt', type: 'stt', label: 'base.order', width: '4rem' },
    { key: 'date', label: 'night-audit.scan.date', width: '120px' },
    { key: 'done', label: 'night-audit.scan.dayState', width: '200px' },
    { key: 'issueCount', label: 'night-audit.check.issueCount', width: '110px' },
    { key: 'action', label: 'base.action' },
  ];

  /** Bộ đếm lượt ĐỌC (đầu màn / kết quả / trang Vướng). */
  private seq = 0;
  /** Bộ đếm RIÊNG của lượt CHẠY (A-138 (3)): đổi bộ lọc / trang khi đang chạy không làm phản hồi của lượt chạy bị bỏ ⇒ không kẹt «đang chạy». */
  private runSeq = 0;
  private destroyed = false;
  /** Khách sạn lúc mở hộp (lessons #25). */
  private openedHotel: unknown;
  private runSub?: Subscription;
  private readSub?: Subscription;
  private readonly host: ElementRef<HTMLElement>;

  /** Dựng hộp: gắn service vào lớp nền (quyền, hộp thoại). */
  constructor(
    injector: Injector,
    private readonly dialogRef: MatDialogRef<NightAuditScanComponent>,
    @Inject(MAT_DIALOG_DATA) public data: NightAuditPopupData,
  ) {
    super(injector, NightAuditService);
    this.openedHotel = this.roleContext.currentDepartment;
    this.host = injector.get<ElementRef<HTMLElement>>(ElementRef);
  }

  /** Đóng hộp (nút «Đóng», nút × và Esc). */
  close(): void { this.dialogRef.close(); }

  /** FAIL-CLOSED quyền (RD-75) cho mọi hành động của controller NightAudit. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    failClosedRoleKeys(this.roleKey, declared);
  }

  /** Khởi tạo lớp nền rồi — CHỈ khi có quyền ScanIndex — đọc đầu màn (không tự chạy). */
  override ngOnInit() {
    super.ngOnInit();
    this.levelOptions = NIGHT_AUDIT_LEVELS.map((l) => ({ id: l, name: this.translate.instant(`night-audit.level.${l}`) }));
    this.watchDates();
    if (this.hasRole(this.roleKey.ScanIndex)) this.loadInfo();
  }

  /** Đổi một trong hai ô ngày ⇒ ghi vào bộ lọc và kiểm lại ô kia (luật «một trong hai»). */
  private watchDates(): void {
    const until = takeUntilDestroyed(this.injector.get(DestroyRef));
    for (const [name, other] of [['from', 'to'], ['to', 'from']] as const) {
      this.dateForm.controls[name].valueChanges.pipe(until).subscribe((value) => {
        this.setFilter(name, value);
        this.dateForm.controls[other].updateValueAndValidity({ emitEvent: false });   // luật «một trong hai» đổi theo ô kia
      });
    }
  }

  /** Rời màn: huỷ yêu cầu đang chạy (máy chủ nhận huỷ — dừng, không lưu) và lượt đọc đang bay. */
  ngOnDestroy(): void {
    this.destroyed = true;
    this.runSub?.unsubscribe();
    this.readSub?.unsubscribe();
  }

  /** Đổi vai trò / khách sạn: huỷ lượt đang chạy, bỏ kết quả cũ, đọc lại đầu màn. */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account' || sameHotel(this.openedHotel as number, this.roleContext.currentDepartment)) return;
    this.openedHotel = this.roleContext.currentDepartment;
    this.runSub?.unsubscribe();
    this.readSub?.unsubscribe();
    this.running = false;
    this.data.day = null;
    this.result = null;
    this.issues = [];
    if (this.hasRole(this.roleKey.ScanIndex)) this.loadInfo();
  }

  /** Tiêu đề «Rà soát dữ liệu · [khách sạn]». */
  get pageTitle(): string {
    const title = this.translate.instant('night-audit.scan.title');
    const hotel = (this.info ?? this.data.day)?.hotelName;
    return hotel ? `${title} · ${hotel}` : title;
  }

  /** Luật khoảng ngày của MỘT ô (giống máy chủ — R-11-06-29): validator của ô, xem {@link dateForm}. Chưa có ô cha / chưa đọc đầu màn ⇒ không kiểm. */
  private rangeRule(control: AbstractControl, name: 'from' | 'to'): ValidationErrors | null {
    const parent = control.parent;
    if (!parent || !this.info) return null;
    const error = scanRangeFieldErrors(isoDay(parent.get('from')?.value), isoDay(parent.get('to')?.value), this.info.businessDate ?? null, this.info.maxDays ?? 31)[name];
    return error ? { scanRange: { messageKey: error.key, params: error.params } } : null;
  }

  /** Nút Chạy rà soát khoá: chưa có ngày hệ thống · đang chạy (R-11-06-32). KHÔNG khoá theo lỗi khoảng ngày (S5b): bấm thì lõi tô đỏ ô và nhảy tới ô. */
  get runLocked(): boolean {
    return this.running || !this.info?.hasBusinessDate;
  }

  /** Lựa chọn Module có kiểm rà soát được («Tất cả» do ô chọn của lõi tự thêm). */
  get moduleChoices(): { id: string; name: string }[] {
    return (this.info?.modules ?? []).map((m) => ({ id: m, name: this.named('module', m) }));
  }

  /** Tên đọc được của mã module / mã kiểm. */
  private named(kind: 'module' | 'checkName', code: string): string { return codeName((key) => this.translate.instant(key), kind, code); }

  /** Lựa chọn Mã kiểm theo module đang chọn (mã chưa hỗ trợ ghi rõ). */
  get checkChoices(): { id: string; name: string }[] {
    const unsupported = this.translate.instant('night-audit.scan.unsupportedShort');
    return scanCheckChoices(this.info, this.filter.module).map((c) => {
      const name = `${this.named('checkName', c.checkCode)} · ${this.named('module', c.module)}`;
      return { id: c.checkCode, name: c.supported ? name : `${name} (${unsupported})` };
    });
  }

  /** Lựa chọn Ngày của bảng Vướng — các ngày của lượt. */
  get dateChoices(): { id: string; name: string }[] {
    return (this.result?.days ?? []).map((d) => ({ id: isoDay(d.date)!, name: dayText(d.date) }));
  }

  /** Nhóm kết quả theo module rồi ngày. */
  get groups(): NightAuditScanGroup[] { return groupScanRows(this.result?.rows); }

  /** Các ngày chưa xong. */
  get unfinished(): NightAuditScanDayDTO[] { return unfinishedDays(this.result); }

  /** Nút Xuất file khoá (chưa có kết quả / đang chạy / đang xuất). */
  get exportLocked(): boolean { return this.exporting || scanExportLocked(this.result, this.running); }

  /** Pill trạng thái dòng kết quả. */
  tone(status: string): NightAuditTone { return scanStatusTone(status); }

  /** Ô ngày (ct-date nhận Date) — Date ỔN ĐỊNH theo ngày: Date mới mỗi lượt kiểm làm `[ngModel]` lặp kiểm thay đổi vô hạn (treo màn 2026-12-03). */
  asDate(day: string | null): Date | null {
    return stableDayDate(isoDay(day));
  }

  /** Ghi một ô của hàng lọc; đổi module ⇒ bỏ mã kiểm không thuộc module. */
  setFilter(key: keyof NightAuditScanFilter, value: unknown): void {
    if (key === 'from' || key === 'to') this.filter = { ...this.filter, [key]: isoDay(value) };
    else this.filter = { ...this.filter, [key]: (value as string) || null };
    if (key === 'module' && this.filter.checkCode && !scanCheckChoices(this.info, this.filter.module).some((c) => c.checkCode === this.filter.checkCode)) this.filter = { ...this.filter, checkCode: null };
  }

  /** Nút đầu hộp: Xuất file · Trợ giúp (nút «Chạy rà soát» ở chân hộp). */
  get pageActions() {
    return [
      pageBtn('download', this.translate.instant('night-audit.scan.export'), () => void this.exportFile(), { role: this.roleKey.ScanExport, out: true, loading: this.exporting, disabled: this.exportLocked, readSafe: true }),
      this.baseHelpAction,
    ];
  }

  /** Đọc đầu màn + lượt gần nhất còn hạn. */
  loadInfo(): void {
    const turn = ++this.seq;
    const department = this.roleContext.currentDepartment;
    this.state = 'loading';
    this.readSub?.unsubscribe();
    this.readSub = this.service.scanInfo().subscribe({
      next: (res) => {
        if (staleTurn(this.destroyed, turn, this.seq) || department !== this.roleContext.currentDepartment) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = this.responseAdapter.payload<NightAuditScanInfoDTO>(res) ?? null;
        if (!outcome.ok || !dto) { this.errorMessage = outcome.message ?? ''; this.state = 'error'; this.cdr.markForCheck(); return; }
        this.info = dto;
        this.filter = { from: isoDay(dto.defaultFromDate), to: isoDay(dto.defaultToDate), module: null, checkCode: null };
        this.dateForm.reset({ from: this.asDate(this.filter.from), to: this.asDate(this.filter.to) }, { emitEvent: false });
        this.state = 'ready';
        if (dto.latestScanRunId) this.readResult(dto.latestScanRunId);
        this.cdr.markForCheck();
      },
      error: () => {
        if (staleTurn(this.destroyed, turn, this.seq)) return;
        this.state = 'error';
        this.cdr.markForCheck();
      },
    });
  }

  /** Đọc lại kết quả tổng của một lượt (bản tạm). */
  private readResult(scanRunId: string): void {
    const turn = ++this.seq;
    const department = this.roleContext.currentDepartment;
    this.readSub?.unsubscribe();
    this.readSub = this.service.scanResult({ scanRunId, pageIndex: 1, pageSize: NIGHT_AUDIT_PAGE_SIZE }).subscribe({
      next: (res) => {
        if (staleTurn(this.destroyed, turn, this.seq) || department !== this.roleContext.currentDepartment) return;
        const dto = this.responseAdapter.payload<NightAuditScanResultDTO>(res) ?? null;
        if (this.responseAdapter.mutation(res).ok && dto) this.applyResult(dto);
        else if (scanRejectCode(res) === NIGHT_AUDIT_SCAN_EXPIRED) this.dropExpired();
        this.cdr.markForCheck();
      },
    });
  }

  /** «Chạy rà soát» (POST Scan): giữ yêu cầu tới khi máy chủ trả; rời màn ⇒ huỷ. */
  run(): void {
    if (this.runLocked || !this.hasRole(this.roleKey.ScanRun)) return;
    if (!this.dateForm.valid) {
      void this.revealErrors();
      return;
    }
    this.startRun(this.service.scan(buildScanCommand(this.filter)));
  }

  /** Bấm «Chạy rà soát» khi khoảng ngày sai: lõi tô đỏ hai ô và nhảy tới ô lỗi đầu tiên (Validate = chỉ lõi). */
  private async revealErrors(): Promise<void> {
    this.dateForm.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.host.nativeElement);
  }

  /** «Chạy lại riêng ngày» (POST ScanDay) cho một ngày chưa xong của lượt đang xem (R-11-06-26). */
  rescanDay(day: NightAuditScanDayDTO): void {
    if (this.running || !this.result || !this.hasRole(this.roleKey.ScanRun)) return;
    this.startRun(this.service.scanDay(this.result.scanRunId, isoDay(day.date)!));
  }

  /**
   * Gửi MỘT lượt chạy (Scan / ScanDay) và giữ tới khi máy chủ trả. Bộ đếm riêng `runSeq`: lượt đọc chen giữa không làm bỏ phản hồi này; phản hồi của CHÍNH lượt chạy luôn đặt `running = false`.
   * Thành công ⇒ thay kết quả; lượt hết hạn ⇒ bỏ kết quả («hãy chạy lại»); từ chối khác ⇒ báo câu máy chủ.
   * @param call Observable lệnh chạy của service.
   */
  private startRun(call: ReturnType<NightAuditService['scan']>): void {
    const turn = ++this.runSeq;
    const department = this.roleContext.currentDepartment;
    this.running = true;
    this.runSub?.unsubscribe();
    this.runSub = call.subscribe({
      next: (res) => {
        if (staleTurn(this.destroyed, turn, this.runSeq) || department !== this.roleContext.currentDepartment) return;
        const outcome = this.responseAdapter.mutation(res);
        const dto = this.responseAdapter.payload<NightAuditScanResultDTO>(res) ?? null;
        this.running = false;
        if (outcome.ok && dto) this.applyResult(dto);
        else if (scanRejectCode(res) === NIGHT_AUDIT_SCAN_EXPIRED) this.dropExpired();
        else this.gSnack.error({ title: outcome.message || this.translate.instant('night-audit.scan.runFailed') });
        this.cdr.markForCheck();
      },
      error: () => {
        if (staleTurn(this.destroyed, turn, this.runSeq)) return;
        this.running = false;
        this.gSnack.error({ title: this.translate.instant('night-audit.scan.runFailed') });
        this.cdr.markForCheck();
      },
    });
  }

  /** Nhận kết quả tổng: thay toàn bộ, bỏ bộ lọc bảng Vướng, về trang 1. */
  private applyResult(dto: NightAuditScanResultDTO): void {
    ++this.seq;   // lượt đọc trang Vướng của kết quả CŨ còn bay ⇒ bị bỏ
    this.readSub?.unsubscribe();
    this.issuesBusy = false;
    this.expired = false;
    this.result = dto;
    this.issues = dto.issues ?? [];
    this.issueTotal = dto.issueTotal ?? 0;
    this.viewDate = null;
    this.viewLevel = null;
    this.pageIndex = 1;
    this.pageSize = NIGHT_AUDIT_PAGE_SIZE;   // kết quả tổng trả đúng trang đầu cỡ mặc định — giữ cỡ 100 cũ thì trang 2 bỏ sót dòng 51–100
  }

  /** Lượt hết hạn ở máy chủ: bỏ kết quả + bảng, hiện «hãy chạy lại», Xuất khoá (không có lượt). */
  private dropExpired(): void {
    this.result = null;
    this.issues = [];
    this.issueTotal = 0;
    this.issuesBusy = false;
    this.expired = true;
  }

  /** Đổi bộ lọc bảng Vướng (Ngày / Mức) ⇒ đọc trang 1 từ bản tạm. */
  setView(key: 'date' | 'level', value: unknown): void {
    if (key === 'date') this.viewDate = (value as string) || null; else this.viewLevel = (value as string) || null;
    this.pageIndex = 1;
    this.loadIssues();
  }

  /** Đọc một trang Vướng từ bản tạm; lượt hết hạn ⇒ báo câu máy chủ. */
  loadIssues(): void {
    const r = this.result;
    if (!r) return;
    const turn = ++this.seq;
    const department = this.roleContext.currentDepartment;
    this.issuesBusy = true;
    this.readSub?.unsubscribe();
    this.readSub = this.service.scanIssues(scanIssueQuery(r, { date: this.viewDate, level: this.viewLevel }, this.pageIndex, this.pageSize)).subscribe({
      next: (res) => {
        if (staleTurn(this.destroyed, turn, this.seq) || department !== this.roleContext.currentDepartment) return;
        const outcome = this.responseAdapter.mutation(res);
        const page = this.responseAdapter.payload<NightAuditScanIssuePageDTO>(res) ?? null;
        this.issuesBusy = false;
        if (outcome.ok && page) { this.issues = page.items ?? []; this.issueTotal = page.total ?? 0; }
        else if (scanRejectCode(res) === NIGHT_AUDIT_SCAN_EXPIRED) this.dropExpired();
        else this.gSnack.error({ title: outcome.message || this.translate.instant('night-audit.scan.runFailed') });
        this.cdr.markForCheck();
      },
      error: () => {
        if (staleTurn(this.destroyed, turn, this.seq)) return;
        this.issuesBusy = false;
        this.cdr.markForCheck();
      },
    });
  }

  /** Đổi trang / cỡ trang của bảng Vướng. */
  onIssuePage(e: { pageIndex: number; pageSize: number }): void { this.pageIndex = e.pageIndex; this.pageSize = e.pageSize; this.loadIssues(); }

  /** «Xuất file» (POST ScanExport — máy chủ ghi nhật ký TRƯỚC): đúng bộ lọc của bảng Vướng đang hiển thị (R-11-06-30). */
  async exportFile(): Promise<void> {
    const r = this.result;
    if (!r || this.exportLocked || !this.hasRole(this.roleKey.ScanExport)) return;
    const department = this.roleContext.currentDepartment;
    this.exporting = true;
    try {
      const resp = await firstValueFrom(this.service.scanExport(scanIssueQuery(r, { date: this.viewDate, level: this.viewLevel })));
      if (this.destroyed || department !== this.roleContext.currentDepartment) return;
      const saved = await this.saveFile(resp);
      if (saved.code === NIGHT_AUDIT_SCAN_EXPIRED) this.dropExpired();
      else if (saved.message) this.gSnack.error({ title: saved.message });
    } catch {
      if (!this.destroyed) this.gSnack.error({ title: this.translate.instant('night-audit.scan.exportFailed') });
    } finally {
      this.exporting = false;
      this.cdr.markForCheck();
    }
  }

  /** Tệp ⇒ tải về, trả câu rỗng; JSON từ chối ⇒ trả câu + mã của máy chủ. */
  private async saveFile(resp: HttpResponse<Blob>): Promise<{ message: string; code: string | null }> {
    const fallback = this.translate.instant('night-audit.scan.exportFailed');
    if (!resp.body) return { message: fallback, code: null };
    if ((resp.headers.get('content-type') ?? '').includes('json')) {
      try {
        const env = JSON.parse(await resp.body.text()) as { message?: string };
        return { message: env?.message || fallback, code: scanRejectCode(env) };
      } catch {
        return { message: fallback, code: null };
      }
    }
    downloadBlob(resp.body, fileNameFromContentDisposition(resp.headers.get('content-disposition'), 'RaSoatDuLieu.xlsx'));
    return { message: '', code: null };
  }

  /** Mở chỗ sửa của module sở hữu dữ liệu (đích đã lọc qua `resolveFixLink`) ở TAB MỚI — hộp giữ nguyên; sửa xong quay lại bấm «Kiểm tra lại». */
  openFix(target: NightAuditFixTarget): void {
    openInNewTab(this.router, this.roleContext.currentRoleCodePath, target.path, target.queryParams);
  }
}
