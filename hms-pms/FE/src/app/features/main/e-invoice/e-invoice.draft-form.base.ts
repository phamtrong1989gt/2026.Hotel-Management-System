// e-invoice.draft-form.base.ts — LỚP NỀN của màn chi tiết hoá đơn (decisions #38): form người mua theo NĐ 254/2026 (Cá nhân · Đơn vị · Người tiêu dùng — khách nước ngoài dùng hộ chiếu + quốc tịch),
// ô tìm đối tác / khách (VW-09 — gõ chữ ⇒ máy chủ tìm tối đa 20, R-09-01-37), «Lấy từ khách của đơn», «Lấy số giấy tờ của khách» (VW-18 — chỉ khi bấm, R-09-01-23), «Tra cứu» mã số thuế (decisions #41 — máy chủ gọi),
// dựng thử dòng (PrepareDraft — chỉ đọc). Gửi lệnh theo ý định + dừng sau await: xem `EInvoiceDialogBase`. Kiểm lỗi theo ô bằng validator (UL30/31) mô phỏng luật máy chủ (EInvoiceBuyerRules);
// ô bị khoá theo kiểu người mua thì KHÔNG bị kiểm. Đổi nguồn người mua ⇒ xoá cột người mua cũ (R-09-01-28). Gửi ĐỦ trường (lessons #13).

import { Directive, Injector } from '@angular/core';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { notBlank } from '@core/utils/field-validators.util';
import { SelectableOptionsMemo } from '@core/utils/selectable-options-memo.util';
import type { SimpleTableColumn } from '@ui/simple-table';
import { cellNumber } from '@ui/base/base-main-module.component';
import {
  BUYER_ID_TYPE, BUYER_KIND, BUYER_SOURCE, EInvoiceBillInput, EInvoiceBuyer, EInvoiceBuyerOptionDTO, EInvoiceDraftPreviewDTO, EInvoiceIssueDTO, EInvoiceLineDTO, EInvoiceTaxSummaryDTO,
} from './e-invoice.model';
import { EInvoiceDialogBase } from './e-invoice.dialog.base';
import { BuyerFieldError, blocking, mustStop, normalizeBuyer, organizationIdentityError, warnings } from './e-invoice.util';

/** Một mục ô chọn. */
export interface EInvoiceChoice { id: number; name: string; }

/** Cột bảng dòng (chỉ xem — readonly-table). Số lượng là số thập phân không phải tiền ⇒ cellNumber; tiền ⇒ ô `price` (không tô màu). Dùng ở M7 (xác nhận ký) và hộp chuỗi quan hệ. */
export const LINE_COLUMNS: readonly SimpleTableColumn<EInvoiceLineDTO>[] = [
  { key: 'lineNo', label: 'e-invoice.lineNo', width: '4rem' },
  { key: 'description', label: 'e-invoice.description' },
  { key: 'itemCode', label: 'e-invoice.itemCode', width: '8rem' },
  { key: 'unit', label: 'e-invoice.unit', width: '6rem' },
  { key: 'quantity', label: 'e-invoice.quantity', width: '6rem', cell: cellNumber({ decimals: 3 }) },
  { key: 'unitPrice', label: 'e-invoice.unitPrice', width: '8rem', cell: { type: 'price' } },
  { key: 'amountBeforeTax', label: 'e-invoice.amountBeforeTax', width: '9rem', cell: { type: 'price' } },
  { key: 'taxRateType', label: 'e-invoice.taxRateType', width: '9rem' },
  { key: 'taxAmount', label: 'e-invoice.taxAmount', width: '8rem', cell: { type: 'price' } },
];

/** Cột bảng tổng hợp thuế. */
export const TAX_COLUMNS: readonly SimpleTableColumn<EInvoiceTaxSummaryDTO>[] = [
  { key: 'taxRateType', label: 'e-invoice.taxRateType' },
  { key: 'totalAmountBeforeTax', label: 'e-invoice.amountBeforeTax', width: '10rem', cell: { type: 'price' } },
  { key: 'totalTaxAmount', label: 'e-invoice.taxAmount', width: '10rem', cell: { type: 'price' } },
];

/** Ô người mua được bật theo kiểu (ô khoá không bị kiểm). */
const BUYER_FIELDS = ['buyerName', 'buyerIdCard', 'passport', 'buyerNationalityId', 'buyerAddress', 'foreignAddress', 'buyerTaxCode', 'buyerBudgetUnitCode', 'buyerEmail'] as const;

@Directive()
export abstract class EInvoiceDraftFormBase<TData> extends EInvoiceDialogBase<TData> {
  /** Danh mục ô chọn (đã dịch). */
  buyerKinds: EInvoiceChoice[] = [];
  buyerSources: EInvoiceChoice[] = [];
  invoiceTypes: EInvoiceChoice[] = [];
  paymentMethods: EInvoiceChoice[] = [];
  /** Thông báo của Lấy số giấy tờ. */
  idCardNote = '';
  /** Câu tình trạng mã số thuế của lần tra cứu gần nhất. */
  lookupNote = '';
  /** Đang tra cứu mã số thuế / đang tìm khách của đơn. */
  looking = false;
  findingGuest = false;
  /** Dựng thử gần nhất. */
  preview: EInvoiceDraftPreviewDTO | null = null;
  /** Đang dựng thử (nội dung cũ giữ nguyên). */
  previewing = false;
  /** Nhóm «Tuỳ chọn khác» đang mở. */
  moreOpen = false;

  /**
   * Tham số của ô tìm đối tác / khách (ô chọn gọi API của lõi gửi kèm chữ gõ). MỘT đối tượng cho mỗi (nguồn · bill); `keyword` ghi TẠI CHỖ theo chữ đang gõ ⇒ lõi không dựng lại danh sách
   * theo từng phím. null khi nguồn = Nhập tay.
   */
  lookupParams: Record<string, string> | null = null;
  /** Tên người mua đang chọn khi danh sách gọi về chưa có nó (mở nháp để sửa). */
  lookupSelectedLabel = '';

  private prevSource: number = BUYER_SOURCE.Manual;
  private applyingSource = false;
  private previewSeq = 0;
  private readonly nationalityMemo = new SelectableOptionsMemo<{ id: number; status?: boolean; name?: string }>();

  /** Mã đơn của các bill (khách gán phòng-đơn đứng trước khi tìm khách — R-09-01-22). */
  abstract get reservationIds(): number[];

  /** Gắn dịch vụ hoá đơn (và hộp) vào lớp nền; dựng form / ý định gửi của nơi này. */
  protected constructor(injector: Injector, dialogRef: MatDialogRef<any>, scope: string) {
    super(injector, dialogRef, scope);
    const identity = (c: AbstractControl): ValidationErrors | null => this.asErrors('identity', this.identityError(c));
    this.form = this.fb.group({
      buyerKind: [BUYER_KIND.Consumer as number, [Validators.required]],
      buyerSourceType: [BUYER_SOURCE.Manual as number, [Validators.required]],
      // Nguồn = Nhập tay ⇒ ô tìm khoá; bật khi chọn Đối tác / Khách. Ô tìm KHÔNG gắn bộ ô (`options`): ct-* gắn bộ ô sẽ bật / khoá lại control theo lúc dựng bộ ô.
      buyerSourceId: [{ value: null, disabled: true }, [Validators.required]],
      consumerName: [{ value: '', disabled: true }],
      buyerName: ['', [Validators.required, notBlank, Validators.maxLength(200)]],
      buyerIdCard: ['', [Validators.required, Validators.maxLength(12)]],
      passport: ['', [Validators.required, Validators.maxLength(20)]],
      buyerNationalityId: [null as number | null, [Validators.required]],
      foreigner: [false],
      buyerAddress: ['', [Validators.required, Validators.maxLength(500)]],
      foreignAddress: ['', [Validators.maxLength(500)]],
      buyerTaxCode: ['', [Validators.maxLength(20), identity]],
      buyerBudgetUnitCode: ['', [Validators.maxLength(7), Validators.pattern(/^[A-Za-z0-9]*$/), identity]],
      buyerEmail: ['', [Validators.maxLength(100), Validators.email]],
      invoiceDate: [{ value: '', disabled: true }],
      seriesSymbol: [{ value: '', disabled: true }],
      paymentMethod: [null as number | null, [Validators.required]],
      invoiceType: [0, [Validators.required]],
      hasTaxAuthorityCode: [true],
      linesMerged: [false],
      roomNightsGrouped: [true],
    });
    this.form.get('buyerSourceType')!.valueChanges.subscribe((v) => void this.onSourceTypeChanged(Number(v)));
    this.form.get('buyerKind')!.valueChanges.subscribe(() => this.onKindChanged());
    this.form.get('foreigner')!.valueChanges.subscribe(() => this.applyKind());
    // Đơn vị: mã số thuế HOẶC mã ngân sách — gõ ô này thì tính lại ô kia.
    this.form.get('buyerTaxCode')!.valueChanges.subscribe(() => this.form.get('buyerBudgetUnitCode')!.updateValueAndValidity({ emitEvent: false }));
    this.form.get('buyerBudgetUnitCode')!.valueChanges.subscribe(() => this.form.get('buyerTaxCode')!.updateValueAndValidity({ emitEvent: false }));
  }

  /** Danh mục đã dịch + bộ ô của form. Gọi khi MỌI ô người mua còn bật (bộ ô giữ trạng thái khoá lúc dựng); khoá theo kiểu bằng `applyKind` SAU đó. */
  protected initOptions(): void {
    const t = (k: string) => this.translate.instant(k);
    this.buyerKinds = [BUYER_KIND.Individual, BUYER_KIND.Organization, BUYER_KIND.Consumer].map((id) => ({ id, name: t(`e-invoice.detail.kinds.${id}`) }));
    this.buyerSources = [0, 1, 2].map((id) => ({ id, name: t(`e-invoice.buyerSources.${id}`) }));
    this.invoiceTypes = [0, 1].map((id) => ({ id, name: t(`e-invoice.invoiceTypes.${id}`) }));
    this.paymentMethods = [0, 1].map((id) => ({ id, name: t(`e-invoice.paymentMethods.${id}`) }));
    this.form.get('consumerName')!.setValue(t('e-invoice.detail.consumerName'), { emitEvent: false });
    this.controlOptions = this.appCommon.getAllControlOptions(this.form, this.modulePrefix);
    const labels: Record<string, string> = {
      buyerKind: 'e-invoice.detail.kind', buyerName: 'e-invoice.detail.name', consumerName: 'e-invoice.detail.name', buyerIdCard: 'e-invoice.detail.citizenId',
      passport: 'e-invoice.detail.passport', buyerNationalityId: 'e-invoice.detail.nationality', foreigner: 'e-invoice.detail.foreigner', foreignAddress: 'e-invoice.buyerAddress', roomNightsGrouped: 'e-invoice.pick.groupRoom',
    };
    for (const [key, label] of Object.entries(labels)) this.controlOptions[key]!.label = label;
  }

  // ── Kiểu người mua ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Kiểu người mua đang chọn (Cá nhân / Đơn vị / Người tiêu dùng). */
  get kind(): number { return Number(this.form.get('buyerKind')!.value); }
  /** Người mua là «người tiêu dùng»: hoá đơn ghi «Bán cho người tiêu dùng», không nhập gì. */
  get isConsumer(): boolean { return this.kind === BUYER_KIND.Consumer; }
  /** Người mua là đơn vị: cần MST hoặc mã đơn vị quan hệ ngân sách. */
  get isUnit(): boolean { return this.kind === BUYER_KIND.Organization; }
  /** Người mua là cá nhân: cần tên, địa chỉ và số định danh (khách nước ngoài: hộ chiếu + quốc tịch). */
  get isPerson(): boolean { return this.kind === BUYER_KIND.Individual; }
  /** Cá nhân là khách nước ngoài (công tắc «Khách nước ngoài» bật). */
  get foreign(): boolean { return this.isPerson && !!this.form.get('foreigner')!.value; }

  /** Lỗi «mã số thuế hoặc mã đơn vị ngân sách» — chỉ khi là đơn vị (hiện ở cả hai ô). */
  private identityError(c: AbstractControl): BuyerFieldError | null {
    const p = c.parent;
    if (!p || Number(p.get('buyerKind')?.value) !== BUYER_KIND.Organization) return null;
    return organizationIdentityError(p.get('buyerTaxCode')?.value, p.get('buyerBudgetUnitCode')?.value);
  }

  /** Chuyển lỗi của validator thuần sang dạng lõi hiển thị trên ô (khoá câu + tham số). */
  private asErrors(name: string, error: BuyerFieldError | null): ValidationErrors | null { return error ? { [name]: error } : null; }

  /** Bật / khoá ô theo kiểu người mua (ô khoá không bị kiểm). Form đang khoá cả (chỉ đọc) ⇒ không đụng. */
  protected applyKind(): void {
    if (this.readOnlyForm) return;
    const person = this.isPerson;
    const unit = this.isUnit;
    const foreign = this.foreign;
    const on: Record<(typeof BUYER_FIELDS)[number], boolean> = {
      buyerName: person || unit, buyerIdCard: person && !foreign, passport: foreign, buyerNationalityId: foreign, buyerAddress: (person && !foreign) || unit, foreignAddress: foreign,
      buyerTaxCode: unit, buyerBudgetUnitCode: unit, buyerEmail: person || unit,
    };
    for (const name of BUYER_FIELDS) {
      const control = this.form.get(name)!;
      if (on[name]) control.enable({ emitEvent: false });
      else control.disable({ emitEvent: false });
    }
    this.cdr.markForCheck();
  }

  /** Màn đang chỉ đọc (lớp con quyết). */
  protected get readOnlyForm(): boolean { return false; }

  /** Đổi kiểu: nguồn «Đối tác» chỉ hợp với đơn vị (đổi kiểu khác ⇒ về Nhập tay, giữ chữ đang có); người tiêu dùng không có nguồn. */
  private onKindChanged(): void {
    const source = this.sourceType;
    if ((source === BUYER_SOURCE.Partner && !this.isUnit) || (source !== BUYER_SOURCE.Manual && this.isConsumer)) this.setSource(BUYER_SOURCE.Manual);
    this.applyKind();
  }

  /** Đổi nguồn IM LẶNG (không xoá người mua) + bật / khoá ô tìm. */
  private setSource(type: number): void {
    this.prevSource = type;
    this.form.patchValue({ buyerSourceType: type, buyerSourceId: null }, { emitEvent: false });
    this.lookupSelectedLabel = '';
    this.syncSourceIdState(type);
    this.refreshLookupParams();
  }

  // ── Dữ liệu hiển thị ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Nguồn người mua đang chọn. */
  get sourceType(): number { return Number(this.form.get('buyerSourceType')?.value ?? 0); }
  /** Nhãn + gợi ý của ô tìm theo nguồn. */
  get lookupLabel(): string { return this.translate.instant(`e-invoice.lookup.label.${this.sourceType}`); }
  /** Câu gợi ý trong ô tìm đối tác / khách theo nguồn đang chọn. */
  get lookupPlaceholder(): string { return this.translate.instant(`e-invoice.lookup.hint.${this.sourceType}`); }
  /** Đường API tìm người mua của ô chọn. */
  get lookupUrl(): string { return this.service.searchBuyersUrl; }
  /** Ô chọn đối tác / khách. */
  get lookupControl(): AbstractControl { return this.form.get('buyerSourceId')!; }
  /** Danh mục quốc tịch (bỏ mục ngừng, giữ mục đang gán). */
  get nationalities() {
    return this.nationalityMemo.get(this.categoryData?.nationalities, (this.form.get('buyerNationalityId')!.value as number | null) ?? null);
  }

  /** Vướng Chặn của dựng thử + máy chủ. */
  override get blockIssues(): EInvoiceIssueDTO[] { return [...blocking(this.preview?.issues), ...blocking(this.serverIssues)]; }
  /** Vướng mức Cảnh báo (dựng thử + máy chủ). */
  override get warnIssues(): EInvoiceIssueDTO[] { return [...warnings(this.preview?.issues), ...warnings(this.serverIssues)]; }
  /**
   * Dựng thử của dữ liệu ĐANG có trong hộp còn vướng Chặn ⇒ không gửi. Vướng máy chủ (Kiểm tra / lần Lưu trước) chỉ để đọc: người dùng sửa xong là gửi lại được, máy chủ xét lại.
   */
  protected get previewBlocked(): boolean { return blocking(this.preview?.issues).length > 0; }

  // ── Đổi nguồn / chọn người mua ──────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Hộp hỏi «đổi nguồn sẽ xoá thông tin người mua hiện tại?» — mặc định đồng ý ngay; lớp con ghi đè để hỏi khi đã có thông tin. */
  protected confirmSourceChange(): Promise<boolean> { return Promise.resolve(true); }

  /** Đã có thông tin người mua trong các ô (để hỏi trước khi xoá). */
  protected get hasBuyerData(): boolean {
    return ['buyerName', 'buyerTaxCode', 'buyerAddress', 'buyerEmail'].some((k) => !!String(this.form.get(k)?.value ?? '').trim());
  }

  /** Đổi nguồn ⇒ (có thể hỏi) xoá toàn bộ cột người mua cũ (R-09-01-28), bật / khoá ô tìm, nạp sẵn danh sách của nguồn mới; không đồng ý ⇒ trả nguồn cũ. */
  private async onSourceTypeChanged(next: number): Promise<void> {
    if (this.applyingSource) return;
    if (this.hasBuyerData && !(await this.confirmSourceChange())) {
      this.applyingSource = true;
      this.form.get('buyerSourceType')!.setValue(this.prevSource, { emitEvent: false });
      this.applyingSource = false;
      this.cdr.markForCheck();
      return;
    }
    this.prevSource = next;
    this.idCardNote = '';
    this.lookupNote = '';
    this.lookupSelectedLabel = '';
    this.form.patchValue({ buyerSourceId: null, buyerName: '', buyerTaxCode: '', buyerAddress: '', foreignAddress: '', buyerEmail: '', buyerIdCard: '', passport: '', buyerNationalityId: null, buyerBudgetUnitCode: '', foreigner: false }, { emitEvent: false });
    // Đối tác là đơn vị, khách là cá nhân (vẫn đổi lại được bằng ô «Người mua là»).
    if (next === BUYER_SOURCE.Partner) this.form.get('buyerKind')!.setValue(BUYER_KIND.Organization, { emitEvent: false });
    else if (next === BUYER_SOURCE.Customer) this.form.get('buyerKind')!.setValue(BUYER_KIND.Individual, { emitEvent: false });
    this.syncSourceIdState(next);
    this.applyKind();
    for (const k of BUYER_FIELDS) this.form.get(k)!.markAsUntouched();
    this.refreshLookupParams();
    this.cdr.markForCheck();
  }

  /** Ô tìm khoá khi Nhập tay, bật khi Đối tác / Khách (kèm tính lại «bắt buộc chọn»). */
  private syncSourceIdState(type: number): void {
    const ctl = this.form.get('buyerSourceId')!;
    if (type === BUYER_SOURCE.Manual || this.readOnlyForm) ctl.disable({ emitEvent: false }); else ctl.enable({ emitEvent: false });
  }

  /** Chọn / bỏ chọn một đối tác / khách ở ô tìm ⇒ ghi mã + chép giá trị điền sẵn (sửa được — R-09-01-19, 22); bỏ chọn thì giữ nguyên các ô đã điền. */
  pickBuyer(item: EInvoiceBuyerOptionDTO | null): void {
    const ctl = this.form.get('buyerSourceId')!;
    ctl.markAsDirty();
    ctl.markAsTouched();
    ctl.setValue(item?.id ?? null);
    this.lookupSelectedLabel = item?.name ?? '';
    if (!item) return;
    this.idCardNote = '';
    this.form.patchValue({ buyerName: item.name, buyerTaxCode: item.taxCode ?? '', buyerAddress: item.address ?? '', foreignAddress: item.address ?? '', buyerEmail: item.email ?? '', buyerIdCard: '', passport: '' }, { emitEvent: false });
    this.revalidateBuyer();
  }

  /** Tính lại các ô người mua sau khi đổ giá trị im lặng. */
  protected revalidateBuyer(): void {
    for (const k of BUYER_FIELDS) this.form.get(k)!.updateValueAndValidity({ emitEvent: false });
    this.cdr.markForCheck();
  }

  /** Dựng tham số tìm mới khi đổi nguồn / đổi bill (ô của lõi thấy tham số mới thì nạp lại danh sách). */
  protected refreshLookupParams(): void {
    const kind = this.sourceType;
    this.lookupParams = kind === BUYER_SOURCE.Manual ? null : { kind: String(kind), reservationIds: this.reservationIds.join(','), keyword: '' };
  }

  /**
   * Chữ đang gõ ở ô tìm ⇒ tham số `keyword` (VW-09: đối tác theo tên / mã / MST; khách theo tên). Ô của lõi gửi chữ gõ ở tham số `key`, máy chủ đọc `keyword`; dưới 2 ký tự lõi không gọi
   * API nên giữ rỗng (danh sách mặc định: khách gán các đơn đang lập đứng trước).
   */
  onLookupTyped(text: string): void {
    if (!this.lookupParams) return;
    const keyword = text.trim();
    this.lookupParams['keyword'] = keyword.length >= 2 ? keyword : '';
  }

  // ── Khách của đơn · số giấy tờ · tra cứu mã số thuế ─────────────────────────────────────────────────────────────────────────────────────
  /** «Lấy từ khách của đơn»: khách gán phòng-đơn của các bill ⇒ người mua cá nhân + số giấy tờ (chỉ khi người dùng bấm — R-09-01-23). */
  async fillFromGuest(): Promise<void> {
    if (this.findingGuest || this.readOnlyForm) return;
    const turn = this.roleContext.currentDepartment;
    this.findingGuest = true;
    try {
      const res = await firstValueFrom(this.service.searchGuests(this.reservationIds));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      const guest = (res?.data ?? []).find((x) => x.isAssigned);
      if (!guest) { this.gSnack.warn({ title: this.translate.instant('e-invoice.detail.noGuest') }); return; }
      this.form.get('buyerKind')!.setValue(BUYER_KIND.Individual, { emitEvent: false });
      this.setSource(BUYER_SOURCE.Customer);
      this.form.get('foreigner')!.setValue(false, { emitEvent: false });
      this.applyKind();
      this.pickBuyer(guest);
      this.form.markAsDirty();
      await this.loadIdCard();
    } catch {
      this.gSnack.error({ title: this.translate.instant('e-invoice.failed') });
    } finally {
      this.findingGuest = false;
      this.cdr.markForCheck();
    }
  }

  /** «Lấy số giấy tờ của khách» (R-09-01-23): chỉ khi người dùng bấm; khách dùng hộ chiếu ⇒ bật «Khách nước ngoài» + quốc tịch. */
  async loadIdCard(): Promise<void> {
    const customerId = Number(this.form.get('buyerSourceId')?.value);
    if (this.sourceType !== BUYER_SOURCE.Customer || !customerId) return;
    const turn = this.roleContext.currentDepartment;
    try {
      const res = await firstValueFrom(this.service.loadIdCard(customerId));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment)) return;
      if (!res?.status || !res.data) { this.idCardNote = res?.message ?? this.translate.instant('e-invoice.failed'); return; }
      const foreigner = res.data.idType === BUYER_ID_TYPE.Passport;
      this.form.get('foreigner')!.setValue(foreigner, { emitEvent: false });
      this.applyKind();
      const address = this.form.get('buyerAddress')!.value || this.form.get('foreignAddress')!.value || '';
      this.form.patchValue({
        buyerIdCard: foreigner ? '' : (res.data.idCard ?? ''), passport: foreigner ? (res.data.idCard ?? '') : '', buyerNationalityId: foreigner ? (res.data.nationalityId ?? null) : null,
        buyerAddress: address, foreignAddress: address,
      }, { emitEvent: false });
      this.form.markAsDirty();
      this.revalidateBuyer();
      this.idCardNote = res.data.message ?? '';
    } catch {
      this.idCardNote = this.translate.instant('e-invoice.failed');
    }
    this.cdr.markForCheck();
  }

  /** «Tra cứu» (decisions #41): máy chủ gọi nguồn đã cấu hình ⇒ điền tên + địa chỉ. Gõ mã khác trong lúc chờ ⇒ bỏ kết quả cũ. */
  async lookupTaxCode(): Promise<void> {
    if (this.looking || this.readOnlyForm) return;
    const control = this.form.get('buyerTaxCode')!;
    const code = String(control.value ?? '').trim();
    if (!code) { control.markAsTouched(); this.gSnack.warn({ title: this.translate.instant('e-invoice.detail.lookupNeedCode') }); return; }
    const turn = this.roleContext.currentDepartment;
    this.looking = true;
    this.lookupNote = '';
    try {
      const res = await firstValueFrom(this.service.lookupTaxCode(code));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment) || String(control.value ?? '').trim() !== code) return;
      if (!res?.status || !res.data) { this.gSnack.warn({ title: res?.message || this.translate.instant('e-invoice.detail.lookupNotFound', { code }) }); return; }
      const found = res.data;
      this.form.patchValue({ buyerName: found.name, buyerAddress: found.address ?? this.form.get('buyerAddress')!.value, buyerEmail: this.form.get('buyerEmail')!.value || (found.email ?? '') }, { emitEvent: false });
      this.form.markAsDirty();
      this.revalidateBuyer();
      this.lookupNote = found.status ? this.translate.instant('e-invoice.detail.lookupStatus', { source: found.sourceName, status: found.status }) : '';
      this.gSnack.success({ title: this.translate.instant('e-invoice.detail.lookupDone') });
    } catch {
      this.gSnack.error({ title: this.translate.instant('e-invoice.failed') });
    } finally {
      this.looking = false;
      this.cdr.markForCheck();
    }
  }

  // ── Đổ / đọc người mua ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Kiểu người mua của hoá đơn lập trước khi có trường này [AI-PROPOSED]: có MST / mã ngân sách ⇒ đơn vị; không tên ⇒ người tiêu dùng; còn lại cá nhân. */
  private inferKind(buyer: EInvoiceBuyer): number {
    if (buyer.kind !== null && buyer.kind !== undefined) return buyer.kind;
    if (buyer.taxCode || buyer.budgetUnitCode) return BUYER_KIND.Organization;
    return buyer.name ? BUYER_KIND.Individual : BUYER_KIND.Consumer;
  }

  /** Điền form từ người mua có sẵn (dựng thử điền sẵn / chi tiết) — không xoá theo đổi nguồn; ô tìm giữ nhãn người mua đang chọn. */
  protected applyBuyer(buyer: EInvoiceBuyer | null | undefined): void {
    if (!buyer) { this.applyKind(); return; }
    this.applyingSource = true;
    const type = Number(buyer.sourceType ?? 0);
    const kind = this.inferKind(buyer);
    const passport = buyer.idType === BUYER_ID_TYPE.Passport;
    this.prevSource = type;
    this.lookupSelectedLabel = type !== BUYER_SOURCE.Manual && buyer.sourceId != null ? (buyer.name ?? '') : '';
    this.form.patchValue({
      buyerKind: kind, buyerSourceType: type, buyerSourceId: buyer.sourceId ?? null, buyerName: kind === BUYER_KIND.Consumer ? '' : (buyer.name ?? ''), buyerTaxCode: buyer.taxCode ?? '',
      buyerAddress: buyer.address ?? '', foreignAddress: buyer.address ?? '', buyerIdCard: passport ? '' : (buyer.idCard ?? ''), passport: passport ? (buyer.idCard ?? '') : '',
      foreigner: passport, buyerNationalityId: buyer.nationalityId ?? null, buyerBudgetUnitCode: buyer.budgetUnitCode ?? '', buyerEmail: buyer.email ?? '',
    }, { emitEvent: false });
    this.applyingSource = false;
    this.syncSourceIdState(type);
    this.applyKind();
    this.revalidateBuyer();
    this.refreshLookupParams();
  }

  /** Khối người mua gửi đi (đã cắt, đủ trường; kiểu không dùng trường nào thì bỏ trường đó). */
  protected buyerValue(): EInvoiceBuyer {
    const v = this.form.getRawValue();
    const foreign = this.foreign;
    return normalizeBuyer({
      kind: this.kind, sourceType: v.buyerSourceType, sourceId: v.buyerSourceId, name: v.buyerName, taxCode: v.buyerTaxCode, address: foreign ? v.foreignAddress : v.buyerAddress,
      idCard: foreign ? v.passport : v.buyerIdCard, idType: foreign ? BUYER_ID_TYPE.Passport : null, nationalityId: v.buyerNationalityId, budgetUnitCode: v.buyerBudgetUnitCode, email: v.buyerEmail,
    });
  }

  // ── Dựng thử ───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
  /** Dựng thử dòng (PrepareDraft — chỉ đọc) với bill + gộp dòng + gom tiền phòng hiện tại. Nội dung cũ GIỮ nguyên tới khi có kết quả mới (không nháy); trả lời của lần dựng CŨ bị bỏ. */
  protected async refreshPreview(bills: EInvoiceBillInput[], editingInvoiceId: number | null): Promise<EInvoiceDraftPreviewDTO | null> {
    const seq = ++this.previewSeq;
    const turn = this.roleContext.currentDepartment;
    this.previewing = true;
    try {
      const res = await firstValueFrom(this.service.prepareDraft(bills, !!this.form.get('linesMerged')!.value, !!this.form.get('roomNightsGrouped')!.value, editingInvoiceId));
      if (mustStop(this.destroyed, turn, this.roleContext.currentDepartment) || seq !== this.previewSeq) return null;
      if (!res?.status) { this.errorText = res?.message ?? this.translate.instant('e-invoice.failed'); return null; }
      this.errorText = '';
      this.preview = res.data ?? null;
      return this.preview;
    } catch {
      if (seq === this.previewSeq && !this.destroyed) this.errorText = this.translate.instant('e-invoice.failed');
      return null;
    } finally {
      if (seq === this.previewSeq) this.previewing = false;
      this.cdr.markForCheck();
    }
  }
}
