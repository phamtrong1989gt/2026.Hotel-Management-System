// einvoice-provider.component.ts — M1 «Cấu hình hoá đơn điện tử» (screens.yaml EInvoiceProviderPage, settings-page; MOD-09 · F-09-04, module #33). Gen bởi fe-developer.
// Bố cục A (dev chốt bản mẫu 2026-12-15, decisions #41): dải cảnh báo → (1) bảng gọn các cấu hình (MỘT trang 100 dòng, thứ tự cố định của máy chủ — R-09-04-40; không phân trang / Xoá / Excel / hàng tìm); (2) thiết lập, MỘT nút Lưu riêng;
// (3) nguồn tra cứu MST (thẻ riêng); (4) bộ chuyển đổi đã cài, chỉ đọc, đứng cuối.
// Quyền (R-09-04-35): Index xem · Create «Thêm cấu hình» · Edit «Sửa» · EditSetting ô + «Lưu thiết lập».
// Thiết lập: trước khi Lưu đọc lại, ô chưa chạm lấy giá trị mới (lessons #20) — bản đọc lại KHÔNG đụng lần chờ; `requestId` theo `RequestIntent` (R-09-04-33). Đang lưu / nạp ⇒ form `inert`. Đổi khách sạn giữa vòng Lưu ⇒ dừng sau mỗi `await` + báo `hotelChanged` (A-145).

import { Component, DestroyRef, ElementRef, HostListener, Injector, ChangeDetectionStrategy, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormGroup, ValidatorFn, Validators } from '@angular/forms';
import { Observable, firstValueFrom, tap } from 'rxjs';
import { appSessionStorage } from '@core/storage/ns-storage';
import { ControlOptions } from '@core/models/app.model';
import type { ContextChange } from '@core/services/role-context.service';
import { patternWithMessage, rangeWithMessage } from '@core/utils/field-validators.util';
import { placeServerFieldError } from '@core/utils/server-field-error.util';
import { SharedModule } from '@ui/shared.module';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import { BaseMainModuleComponent, TableColumnConfig, editRow } from '@ui/base/base-main-module.component';
import { UNSAVED_CHANGES_DIALOG_ID, confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import type { SimpleTableColumn } from '@ui/simple-table';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { sameHotel } from '../../shared/catalog-edit-stamp.util';
import { RequestIntent, pendingKey, readCommandOutcome } from '../../shared/request-intent.util';
import {
  EINVOICE_ENVIRONMENT, EINVOICE_PROVIDER_PAGE_SIZE, EINVOICE_PROVIDER_ROLE_ACTIONS,
  EInvoiceProviderAdapterDTO, EInvoiceProviderConfigDTO, EInvoiceProviderOverviewDTO, EInvoiceSettingDTO, EInvoiceSettingSaveResultDTO,
} from './einvoice-provider.model';
import { EInvoiceProviderService } from './einvoice-provider.service';
import {
  ConfigState, EInvoiceSettingForm, buildSettingPayload, capabilityText, configState, displayMoment, isSettingChanged, mergeUntouchedSetting,
  settingFingerprint, settingFormValues, settingRange, settingSaveStop,
} from './einvoice-provider.util';
import { EInvoiceProviderFormComponent } from './form/einvoice-provider-form.component';
import { EInvoiceProviderCapabilityComponent } from './capability/einvoice-provider-capability.component';
import { EInvoiceTaxLookupSourceCardComponent } from '../e-invoice/tax-lookup/tax-lookup-source-card.component';

/** Validator của một ô số nguyên của thiết lập, câu nêu khoảng hợp lệ (R-09-04-28). */
function settingValidators(key: Parameters<typeof settingRange>[0], required: boolean): ValidatorFn[] {
  const { min, max } = settingRange(key);
  const messageKey = `einvoice-provider.range.${key}`;
  const rules = [rangeWithMessage(min, max, messageKey), patternWithMessage(/^-?\d+$/, messageKey)];
  return required ? [Validators.required, ...rules] : rules;
}

@Component({
  selector: 'app-einvoice-provider',
  templateUrl: './einvoice-provider.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, EInvoiceTaxLookupSourceCardComponent],
  providers: [EInvoiceProviderService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class EInvoiceProviderComponent extends BaseMainModuleComponent<EInvoiceProviderConfigDTO, EInvoiceProviderService> implements OnInit {
  override moduleName = 'EInvoiceProvider';             // = id adm.RoleController (script sso-089) và tên đối tượng nhật ký
  override tableColumnSettingKey = this.moduleName;
  override modulePrefix = 'einvoice-provider';
  override isAutoHeightTable = false;
  // Bảng gọn, không phân trang: một trang cỡ tối đa của máy chủ (100) đủ cho mọi cấu hình của khách sạn; trang không đọc / ghi `pageIndex` `pageSize` lên địa chỉ.
  override isChangeUrl = false;
  override isPathToParrams = false;
  override pageSizeOptions = [EINVOICE_PROVIDER_PAGE_SIZE];
  /** Cỡ trang của danh sách cấu hình (R-09-04-40). */
  protected override get defaultPageSize(): number { return EINVOICE_PROVIDER_PAGE_SIZE; }

  /** Không còn lưới `g-table-template` (bảng gọn `g-simple-table` ở `providerColumns`); lớp nền vẫn đọc mảng này nên để rỗng. */
  override columnConfigs: TableColumnConfig[] = [];

  /**
   * Năm cột + thao tác (bản mẫu đã chốt): «Mẫu số · Ký hiệu» và «Hiệu lực từ → đến» mỗi cái một cột; địa chỉ kết nối, tên đăng nhập, số hoá đơn đã dùng chỉ còn trong hộp Sửa.
   * Không sắp (thứ tự cố định R-09-04-40), không ô lọc (SearchPaged chỉ đọc trang).
   */
  readonly providerColumns: readonly SimpleTableColumn<EInvoiceProviderConfigDTO>[] = [
    { key: 'providerCode', label: 'einvoice-provider.providerCode', width: '12rem' },
    { key: 'series', label: 'einvoice-provider.seriesColumn', width: '11rem', value: (r) => `${r.templateNo} · ${r.seriesSymbol}` },
    { key: 'environmentLabel', label: 'einvoice-provider.environmentLabel', width: '8rem' },
    { key: 'effective', label: 'einvoice-provider.effectiveRange', value: (r) => this.effectiveText(r) },
    { key: 'state', label: 'einvoice-provider.state', width: '9rem' },
    { key: 'action', label: 'base.action', width: '6rem', align: 'center' },
  ];
  readonly trackConfig = (_index: number, row: EInvoiceProviderConfigDTO): number => row.id;

  /** Các cột chỉ xem của bộ chuyển đổi (dev 2026-12-24 chốt review UX S1: bỏ cột «Hỗ trợ thử kết nối» — module không có nút thử kết nối) + nút «Xem khả năng»; hai cột chữ dài để xuống dòng (không `ellipsis`). */
  readonly adapterColumns: readonly SimpleTableColumn<EInvoiceProviderAdapterDTO>[] = [
    { key: 'providerCode', label: 'einvoice-provider.providerCode', width: '10rem' },
    { key: 'issueMode', label: 'einvoice-provider.issueMode', value: (a) => capabilityText(a, '1') },
    { key: 'viewIssued', label: 'einvoice-provider.viewIssued', value: (a) => capabilityText(a, '20') },
    { key: 'keyCount', label: 'einvoice-provider.keyCount', width: '8rem', type: 'number', decimals: 0, value: (a) => a.keys.length },
    { key: 'action', label: 'base.action', width: '10rem', align: 'center' },
  ];
  readonly trackAdapter = (_index: number, row: EInvoiceProviderAdapterDTO): string => row.providerCode;

  /** Nút «Lịch sử» của trang xem nhật ký cả cấu hình lẫn thiết lập. */
  override get historyObjectNames(): string[] { return [this.moduleName, 'EInvoiceSetting']; }

  /** «Lịch sử» của MỘT dòng chỉ xem nhật ký của cấu hình đó (Id thiết lập trùng số không được lẫn vào). */
  override openHistory(el: any, objectName: string | string[] = this.moduleName): void { super.openHistory(el, objectName); }

  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly hostElement = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly environment = EINVOICE_ENVIRONMENT;

  overview: EInvoiceProviderOverviewDTO | null = null;
  overviewFailed = false;
  /** Mốc tính «Chưa hiệu lực / Đã đóng» — đổi mỗi lần lưới nạp xong. */
  now = new Date();

  readonly settingForm: FormGroup = this.fb.group({
    maxLinesPerInvoice: [null, settingValidators('maxLinesPerInvoice', true)],
    maxOrdersPerInvoice: [null, settingValidators('maxOrdersPerInvoice', true)],
    lateInvoiceWarnDays: [null, settingValidators('lateInvoiceWarnDays', false)],
    maxIssueAttempts: [null, settingValidators('maxIssueAttempts', true)],
    retentionYears: [null, settingValidators('retentionYears', true)],
    sendBuyerIdToProvider: [false],
  });
  readonly settingOptions: { [key: string]: ControlOptions } = this.appCommon.getAllControlOptions(this.settingForm, this.modulePrefix);
  setting: EInvoiceSettingDTO | null = null;
  settingLoading = true;
  settingFailed = false;
  settingSaving = false;
  settingNote: string | null = null;
  /** Lần lưu trước chưa rõ kết quả ⇒ vẫn cho bấm Lưu lại (máy chủ trả kết quả cũ nếu đã ghi). */
  private settingUnconfirmed = false;
  private savedSetting: EInvoiceSettingForm | null = null;
  private settingIntent!: RequestIntent;
  /** Đơn vị (khách sạn) của thiết lập đang hiện — vòng «Lưu thiết lập» chụp giá trị này lúc bấm Lưu và so lại sau mỗi `await` (lessons #25, A-145). */
  private settingHotel: number | null = null;
  /** Khách sạn đổi khi đang Lưu: để vòng Lưu dừng rồi mới nạp lại trang theo khách sạn mới. */
  private contextStale = false;

  adapters: EInvoiceProviderAdapterDTO[] = [];
  adaptersLoading = true;
  adaptersFailed = false;

  constructor(injector: Injector) {
    super(injector, EInvoiceProviderService);
  }

  /** FAIL-CLOSED quyền (RD-75): màn đã khai ở danh mục mà hành động chưa có RoleAction ⇒ khoá giả để nút tự ẩn. */
  override initGetRoleKey() {
    super.initGetRoleKey();
    const declared = (this.categoryData?.roleControllers ?? []).some((m: any) => m.id === this.moduleName);
    if (declared) for (const a of EINVOICE_PROVIDER_ROLE_ACTIONS) this.roleKey[a] ??= `__no-role-${a}__`;
  }

  /** Lớp nền lo quyền + tham số; trang nạp danh sách cấu hình (không còn `g-table-template` để tự gọi lần nạp đầu), đầu trang, thiết lập, bộ chuyển đổi. */
  override ngOnInit() {
    super.ngOnInit();
    this.settingHotel = this.roleContext.currentDepartment;
    this.settingIntent = this.newSettingIntent();
    this.searchPage();
    this.loadOverview();
    this.loadSetting();
    this.loadAdapters();
  }

  /** Sau mỗi lần lưới nạp xong: đổi mốc «bây giờ» để tính trạng thái hiệu lực của các dòng. */
  override afterLoadData(): void { this.now = new Date(); }

  /**
   * Ngữ cảnh tài khoản đổi: CHỈ phản ứng khi khách sạn THẬT SỰ đổi (A-145 — làm mới tài khoản / quyền cùng khách sạn không xoá chữ đang sửa). Đang Lưu ⇒ để vòng Lưu dừng (nó tự so khách sạn sau mỗi `await`)
   * rồi mới nạp lại; không Lưu ⇒ nạp lại ngay cả trang, lần chờ của thiết lập theo khách sạn mới.
   */
  protected override onContextChanged(change: ContextChange): void {
    if (change.kind !== 'account' || sameHotel(this.settingHotel, this.roleContext.currentDepartment)) return;
    if (this.settingSaving) this.contextStale = true;
    else this.switchHotel();
  }

  /** Nút đầu trang: Tải lại · Lịch sử · Trợ giúp. */
  get pageActions() {
    return [
      { label: '', icon: 'refresh', out: true, tooltip: this.t('reload'), click: () => this.reload(), disabled: this.settingSaving },
      { ...this.historyPageAction, out: true },
      this.baseHelpAction,
    ];
  }

  /** Nút dòng, hiện thẳng (không menu «…» một mục): Sửa (quyền Edit) và Lịch sử của dòng cấu hình. */
  get rowActions() {
    return [
      editRow((el: EInvoiceProviderConfigDTO) => this.openConfig(el), this.roleKey.Edit),
      { ...this.historyRowAction, out: true },
    ];
  }

  /** Tổng số cấu hình của khách sạn (một trang 100 dòng đủ; vượt thì trang báo «Hiện n / tổng»). */
  listTotal = 0;

  /** Đọc thêm tổng số dòng từ phản hồi — lớp nền chỉ giữ tổng ở bộ phân trang, mà trang này không còn bộ phân trang. */
  override searchPageApi(): Observable<unknown> {
    return super.searchPageApi().pipe(tap((res) => { this.listTotal = this.responseAdapter.paged<EInvoiceProviderConfigDTO>(res).total; }));
  }

  /** «Hiệu lực» của một dòng: «từ → đến»; chưa có ngày đến ⇒ «Từ …». */
  effectiveText(row: EInvoiceProviderConfigDTO): string {
    const from = displayMoment(row.effectiveFrom);
    const to = displayMoment(row.effectiveTo);
    return to ? `${from}  →  ${to}` : this.t('effectiveOpen', { from });
  }

  /** Có quyền thêm cấu hình. */
  get canCreate(): boolean { return this.hasRole(this.roleKey.Create); }

  /** Có quyền lưu thiết lập. */
  get canEditSetting(): boolean { return this.hasRole(this.roleKey.EditSetting); }

  /** Trạng thái hiệu lực hiện trên lưới của một dòng. */
  stateOf(row: EInvoiceProviderConfigDTO): ConfigState { return configState(row, this.now); }

  /** Dòng «Cập nhật lần cuối…» / «đang dùng giá trị mặc định». */
  get settingStamp(): string {
    if (!this.setting) return '';
    return this.setting.isDefault ? this.t('settingDefaults') : this.t('settingUpdated', { at: displayMoment(this.setting.updatedDate) });
  }

  /** Form thiết lập khác bản đã lưu. */
  private get settingChanged(): boolean { return isSettingChanged(this.settingForm.getRawValue() as EInvoiceSettingForm, this.savedSetting); }

  /**
   * Nút «Lưu thiết lập» bật khi: có quyền, đã nạp, không bận, và có thay đổi (hoặc lần trước chưa rõ kết quả). Lỗi ô KHÔNG khoá nút (dev duyệt UI/UX đợt 5, 2026-12-09):
   * bấm khi còn ô sai thì `saveSetting()` hiện mọi lỗi và nhảy tới ô lỗi đầu.
   */
  get canSaveSetting(): boolean {
    return this.canEditSetting && !!this.setting && !this.settingLoading && !this.settingSaving && (this.settingChanged || this.settingUnconfirmed);
  }

  /** Bộ của LÕI cho nút tự dựng: hiện MỌI lỗi dưới ô (`markAllAsTouched`), vẽ lại rồi đưa con trỏ tới ô lỗi ĐẦU (`focusFirstInvalid`). */
  private async revealErrors(): Promise<void> {
    this.settingForm.markAllAsTouched();
    this.cdr.detectChanges();
    await focusFirstInvalid(this.hostElement.nativeElement);
  }

  /** Thêm (row null) hoặc sửa một dòng cấu hình. */
  openConfig(row: EInvoiceProviderConfigDTO | null): void {
    if (!this.hasRole(row ? this.roleKey.Edit : this.roleKey.Create)) return;
    this.openEditDialog(EInvoiceProviderFormComponent, row, 'dialog-lg', () => this.afterConfigDialog(),
      { historyObjectNames: [this.moduleName], onRecorded: () => this.afterConfigDialog() });
  }

  /** Mở hộp chỉ đọc «Bảng khả năng» của một bộ chuyển đổi. */
  openCapabilities(adapter: EInvoiceProviderAdapterDTO): void {
    this.dialog.open(EInvoiceProviderCapabilityComponent, { data: { adapter }, autoFocus: false, panelClass: 'dialog-xl' });
  }

  /** «Tải lại»: đang sửa thiết lập dở thì hỏi bỏ thay đổi trước. */
  reload(): void {
    if (!this.hasUnsaved) { this.reloadAll(); return; }
    this.askDiscard().subscribe((ok) => { if (ok) this.reloadAll(); });
  }

  /** Đầu trang; `announceLoss` = vừa đóng hộp cấu hình: mất cấu hình hiệu lực thì cảnh báo (UI-09-04-11). */
  loadOverview(announceLoss = false): void {
    const had = this.overview?.hasEffectiveConfig === true;
    this.overviewFailed = false;
    this.service.overview().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const dto = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<EInvoiceProviderOverviewDTO>(res) : null;
        if (!dto) { this.overviewFailed = true; return; }
        this.overview = dto;
        if (announceLoss && had && !dto.hasEffectiveConfig) this.gSnack.warn({ title: this.t('lostEffective') });
      },
      error: () => { this.overviewFailed = true; },
    });
  }

  /** Nạp thiết lập (thẻ 2). Lỗi ⇒ g-error-state «Thử lại». */
  loadSetting(): void {
    this.settingLoading = true;
    this.settingFailed = false;
    this.service.setting().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const outcome = this.responseAdapter.mutation(res);
        const dto = outcome.ok ? this.responseAdapter.payload<EInvoiceSettingDTO>(res) : null;
        if (dto) this.applySetting(dto);
        else {
          this.settingFailed = true;
          if (outcome.message) this.gSnack.warn({ title: outcome.message });
        }
        this.settingLoading = false;
      },
      error: () => { this.settingLoading = false; this.settingFailed = true; },
    });
  }

  /** Nạp danh sách bộ chuyển đổi đã cài (thẻ 3). Lỗi ⇒ g-error-state «Thử lại». */
  loadAdapters(): void {
    this.adaptersLoading = true;
    this.adaptersFailed = false;
    this.service.adapters().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (res) => {
        const list = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<EInvoiceProviderAdapterDTO[]>(res) : null;
        if (list) this.adapters = list;
        else this.adaptersFailed = true;
        this.adaptersLoading = false;
      },
      error: () => { this.adaptersLoading = false; this.adaptersFailed = true; },
    });
  }

  /**
   * Lưu thiết lập: đọc lại ⇒ gộp ô chưa chạm ⇒ kiểm lại ⇒ gửi với `requestId` của ý định. Lỗi giữ nguyên giá trị đã nhập.
   * Chụp khách sạn của thiết lập lúc bấm Lưu; SAU MỖI `await` trang đã huỷ / khách sạn đã đổi / hộp «Bỏ thay đổi?» đang mở ⇒ dừng (khách sạn đổi thì báo `hotelChanged`) — không ghi giá trị của khách sạn A sang B (A-145, lessons #25).
   */
  async saveSetting(): Promise<void> {
    if (!this.canSaveSetting) {
      if (this.canEditSetting) this.settingForm.markAllAsTouched();
      return;
    }
    if (!this.settingForm.valid) { await this.revealErrors(); return; }
    const hotel = this.settingHotel;   // khách sạn của những ô người dùng đang sửa — mọi bước sau phải đúng khách sạn này
    this.settingSaving = true;
    this.settingNote = null;
    const intent = this.settingIntent;
    try {
      if (!(await this.mergeLatestSetting(hotel))) return;   // gồm kiểm sau `await` (trang huỷ / khách sạn đổi / hộp «Bỏ thay đổi?» mở) — không còn `await` nào trước PUT
      const values = this.settingForm.getRawValue() as EInvoiceSettingForm;
      const attempt = intent.next(settingFingerprint(values));
      const payload = buildSettingPayload(values, attempt.requestId);
      this.settingUnconfirmed = true;
      const res = await firstValueFrom(this.service.saveSetting(payload));
      const outcome = readCommandOutcome(res);
      if (outcome.settled) intent.settle(attempt.requestId);
      else if (outcome.rejected) intent.reject(attempt.requestId);
      if (outcome.settled || outcome.rejected) this.settingUnconfirmed = false;
      // PUT đã gửi đúng khách sạn `hotel`; trang huỷ / khách sạn đổi trong lúc chờ ⇒ không đổ kết quả của khách sạn cũ vào form (nạp lại ở `finally`).
      if (this.destroyRef.destroyed || !sameHotel(hotel, this.roleContext.currentDepartment)) return;
      const result = this.responseAdapter.payload<EInvoiceSettingSaveResultDTO>(res);
      if (outcome.duplicate) {
        // Kết quả cũ là ẢNH CHỤP lúc ghi, có thể khác dữ liệu hiện tại ⇒ không báo «đã lưu»: cảnh báo và đọc lại (ô chưa chạm lấy giá trị mới, chữ đang gõ giữ nguyên).
        this.settingNote = this.t('duplicateCheck');
        await this.mergeLatestSetting(hotel);
        return;
      }
      if (!outcome.ok) {
        if (outcome.code === 'ERR-STATE') this.settingNote = outcome.message || this.t('saveFailed');
        else if (!placeServerFieldError(this.settingForm, outcome.field, outcome.message)) this.gSnack.warn({ title: outcome.message || this.t('saveFailed') });
        return;
      }
      this.gSnack.success({ title: this.t('settingSaved') });
      if (result?.item) this.applySetting(result.item);
      this.loadSetting();
    } catch {
      // lỗi mạng / HTTP: interceptor chung đã báo; giữ giá trị đã nhập và `requestId` đang chờ
    } finally {
      this.settingSaving = false;
      if (this.contextStale && !this.destroyRef.destroyed) {
        this.contextStale = false;
        this.switchHotel();
      }
    }
  }

  /** Rời trang khi thiết lập còn sửa dở: hỏi bỏ thay đổi (route `canDeactivate`). */
  canLeave(): boolean | Observable<boolean> {
    return this.hasUnsaved ? this.askDiscard() : true;
  }

  /** Đóng / tải lại tab trình duyệt khi thiết lập còn sửa dở: trình duyệt hỏi. */
  @HostListener('window:beforeunload', ['$event'])
  onBeforeUnload(event: BeforeUnloadEvent): void {
    if (this.hasUnsaved) event.preventDefault();
  }

  /** Còn sửa dở của người được sửa (điều kiện hỏi trước khi tải lại / rời trang). */
  private get hasUnsaved(): boolean { return this.canEditSetting && this.settingChanged; }

  /** Sau hộp cấu hình: nạp lại lưới và đầu trang, cảnh báo nếu vừa mất cấu hình hiệu lực. Trang đã huỷ ⇒ bỏ qua. */
  private afterConfigDialog(): void {
    if (this.destroyRef.destroyed) return;
    this.searchPage();
    this.loadOverview(true);
  }

  /** Khách sạn đã đổi: theo khách sạn mới — lần chờ mới, bỏ bản đang hiện, nạp lại cả trang. */
  private switchHotel(): void {
    this.settingHotel = this.roleContext.currentDepartment;
    this.settingIntent = this.newSettingIntent();
    this.overview = null;
    this.setting = null;
    this.savedSetting = null;
    this.reloadAll();
  }

  /**
   * Vòng «Lưu thiết lập» có phải dừng sau một `await` không (`settingSaveStop`): trang đã huỷ / hộp «Bỏ thay đổi?» đang mở ⇒ dừng im lặng; khách sạn đổi ⇒ dừng, báo `hotelChanged`
   * và đánh dấu nạp lại khi vòng Lưu kết thúc.
   */
  private saveStopped(hotel: number | null): boolean {
    const stop = settingSaveStop({
      destroyed: this.destroyRef.destroyed,
      shownHotel: hotel,
      currentHotel: this.roleContext.currentDepartment,
      asking: !!this.dialog.getDialogById(UNSAVED_CHANGES_DIALOG_ID),
    });
    if (stop === 'hotelChanged') {
      this.contextStale = true;
      this.gSnack.warn({ title: this.t('hotelChanged') });
    }
    return stop !== null;
  }

  /** Nạp lại cả ba thẻ và đầu trang. */
  private reloadAll(): void {
    this.search();
    this.loadOverview();
    this.loadSetting();
    this.loadAdapters();
  }

  /** Ý định lưu thiết lập theo người dùng + khách sạn đang mở. */
  private newSettingIntent(): RequestIntent {
    return new RequestIntent(appSessionStorage, pendingKey(this.modulePrefix, this.roleContext.accountInfo?.id, this.roleContext.currentDepartment, 'setting'));
  }

  /** Đổ thiết lập máy chủ vào form, đặt mốc so «đã đổi», khoá ô khi không có quyền EditSetting. Không đụng lần chờ. */
  private applySetting(dto: EInvoiceSettingDTO): void {
    this.setting = dto;
    this.savedSetting = settingFormValues(dto);
    this.settingUnconfirmed = false;
    this.settingNote = null;
    this.settingForm.reset(this.savedSetting);
    if (this.canEditSetting) this.settingForm.enable({ emitEvent: false });
    else this.settingForm.disable({ emitEvent: false });
  }

  /**
   * Đọc lại thiết lập và gộp vào ô chưa chạm; false = KHÔNG gửi: trang đã huỷ / khách sạn khác `hotel` (bản đọc là của khách sạn mới — không gộp) / đang hỏi «Bỏ thay đổi?»,
   * không đọc được, hoặc bản gộp không còn hợp lệ (hiện lỗi dưới ô). KHÔNG đụng lần chờ.
   */
  private async mergeLatestSetting(hotel: number | null): Promise<boolean> {
    const res = await firstValueFrom(this.service.setting());
    if (this.saveStopped(hotel)) return false;
    const outcome = this.responseAdapter.mutation(res);
    const fresh = outcome.ok ? this.responseAdapter.payload<EInvoiceSettingDTO>(res) : null;
    if (!fresh || !this.savedSetting) {
      this.gSnack.warn({ title: outcome.message || this.t('saveFailed') });
      return false;
    }
    const latest = settingFormValues(fresh);
    this.settingForm.patchValue(mergeUntouchedSetting(this.settingForm.getRawValue() as EInvoiceSettingForm, this.savedSetting, latest));
    this.setting = fresh;
    this.savedSetting = latest;
    if (this.settingForm.valid) return true;
    this.settingForm.markAllAsTouched();
    return false;
  }

  /**
   * Hộp hỏi bỏ thay đổi chưa lưu (hộp chung của lõi, mã `UNSAVED_CHANGES_DIALOG_ID` — vòng «Lưu thiết lập» nhận ra hộp đang mở và không ghi khi người dùng chưa quyết); true khi người dùng đồng ý bỏ.
   */
  private askDiscard(): Observable<boolean> {
    return confirmDiscard(this.dialog, this.translate, { title: this.t('discardTitle'), message: this.t('discardMessage'), okLabel: this.t('discardOk') });
  }

  /** Dịch một khoá i18n của trang này (tự nối `modulePrefix`). */
  private t(key: string, params?: Record<string, unknown>): string { return this.translate.instant(`${this.modulePrefix}.${key}`, params); }
}
