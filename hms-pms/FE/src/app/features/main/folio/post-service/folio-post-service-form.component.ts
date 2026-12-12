// post-service/folio-post-service-form.component.ts — M5 «Hộp Thêm giao dịch dịch vụ» (form-dialog create-only, dialog-xl khi loại có nhiều dịch vụ · dialog-lg khi chỉ MỘT; F-08-02 K13, kể cả bán theo sản phẩm). Hỏi «Bạn có muốn tạo không?» trước khi ghi;
// LƯU & ĐÓNG · LƯU & THÊM MỚI. KHÔNG tính thuế phí ở FE (MỘT hàm FolioMath.Compute ở máy chủ — DEV CHỐT 5): khối tiền xem trước bằng GET AmountPreview (dev 2026-12-03).
// `requestId` theo ý định (lessons #22); `expectedDate` = ngày hệ thống của ngữ cảnh (R-08-02-19).
// [dev 2026-12-09, bản mẫu đã chốt] Thân ba cột (app-folio-post-body): loại → dịch vụ → phần nhập; đích = Folio + trang đang xem, chỉ đọc cạnh tiêu đề (R-08-02-9); phòng, giảm giá, ghi chú LUÔN hiện;
// mỗi dịch vụ giữ phần nhập riêng (đổi dịch vụ không mang giảm giá / ghi chú theo); đang nhập dở mà đóng thì hỏi.
// [dev 2026-12-10, bản mẫu v2.8 «áp vào thật đi»] Mở từ NÚT LOẠI ở thanh ghi của M1 (`data.typeId`): tiêu đề «Thêm dịch vụ · <Loại>», loại đã chốt nên bỏ cột loại (hai cột); loại chỉ có MỘT dịch vụ thì TỰ CHỌN SẴN dịch vụ đó
// và bỏ luôn cột dịch vụ (một cột). Không có `typeId` (hoặc loại không còn dịch vụ ghi được) ⇒ hộp ba cột như cũ. Luật ghi (phòng bắt buộc, sửa giá, sản phẩm, tồn kho) KHÔNG đổi.
// [dev 2026-12-11, khuôn hộp ghi đợt 1] Đầu hộp «Ghi vào …» + dải số dư chung · chiết khấu chuẩn chung (`discountKind` + một ô, máy chủ vẫn chỉ nhận discountRate HOẶC discountPrice) · dịch vụ ghi ở chỗ khác hiện mờ, bấm thì mở đúng hộp.
import { ChangeDetectionStrategy, Component, DestroyRef, Inject, Injector, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { confirmDiscard } from '@ui/dialogs/unsaved-changes/unsaved-changes.guard';
import { ControlOptions } from '@core/models/app.model';
import { rangeWithMessage } from '@core/utils/field-validators.util';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { FOLIO_TEXT_MAX, FolioAmountQuery, FolioElsewhereServiceDTO, FolioServiceOptionDTO, FolioServiceType } from '../folio.model';
import { FolioService } from '../folio.service';
import { FolioWriteBase, FolioWriteData } from '../folio.write-base';
import { resetForNextValues } from '../folio.dot3.util';
import { amountQueryFromPost } from '../folio.amount.util';
import { FolioAmountSummaryComponent } from '../amount-summary/folio-amount-summary.component';
import { FolioPostBodyComponent } from './folio-post-body.component';
import { FolioWriteTargetComponent } from '../write-frame/folio-write-target.component';
import { FolioBalanceStripComponent } from '../write-frame/folio-balance-strip.component';
import { recentServiceIds, rememberService } from '../folio.session';
import {
  FolioPostDraft, ProductRowVm, WriteTarget, billBalance, buildPostServicePayload, defaultUseRoom, folioMoney, folioNumber, folioRoomName, folioSegments, freshPostDraft, moneyValueOf, isPositiveWithin, isPostDraftTouched,
  isProductService, isWholeMoney, lockedTypeOf, numOrNull, productQuantityError, productsIssue, roomIdOf, scaleOf, serviceTypesOf, singleServiceOfType, stepQuantity, writeTargetOf,
} from '../folio.util';

export interface FolioPostServiceData extends FolioWriteData {
  /** Dịch vụ chọn sẵn (mục của «Tiền phòng ▾»); không có thì chỉ chọn sẵn khi loại có đúng một dịch vụ. */
  serviceId?: number;
  /** Nơi ghi khác mà người dùng mở được từ hộp này (có quyền). */
  elsewhereRoutes?: FolioElsewhereServiceDTO['route'][];
  /** Màn Folio mở hộp ghi đúng chỗ cho dịch vụ không ghi được ở đây. */
  openElsewhere?: (route: FolioElsewhereServiceDTO['route']) => void;
}

/** Ô có trong form nhưng không vẽ thành ô nhập: dịch vụ chọn bằng danh sách ở cột 2; lỗi máy chủ của các ô này hiện ở đầu thân. */
const OFF_SCREEN: readonly string[] = ['folioReservationRoomId', 'page', 'serviceId'];

@Component({
  selector: 'app-folio-post-service-form',
  templateUrl: './folio-post-service-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, FolioAmountSummaryComponent, FolioPostBodyComponent, FolioWriteTargetComponent, FolioBalanceStripComponent],
  providers: [FolioService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class FolioPostServiceFormComponent extends FolioWriteBase implements OnInit {
  selectedService: FolioServiceOptionDTO | null = null;
  /** Loại đã chốt từ nút loại (null = hộp ba cột). Đặt khi nạp xong ngữ cảnh; chỉ khi loại còn dịch vụ ghi được. */
  lockedType: FolioServiceType | null = null;
  /** Dịch vụ ghi ở chỗ khác hiện trong hộp. TIỀN PHÒNG không liệt kê (dev 2026-12-11) — đã có «Tiền phòng ▾» ở thanh ghi. */
  elsewhere: FolioElsewhereServiceDTO[] = [];
  productRows: ProductRowVm[] = [];
  /** Ô số lượng của từng món: control nằm trong form (nhóm `productQuantities`) nên lõi tự báo đỏ đúng ô và «Lưu» nhảy tới. */
  quantityOptions: Record<number, ControlOptions> = {};
  useRoomOptions: { id: number; name: string }[] = [];
  /** «Ghi vào …» cạnh tiêu đề: đường dẫn đích và cờ tự chuyển ghi (đặt khi nạp xong ngữ cảnh). */
  targetPath: string[] = [];
  autoMoved = false;
  /** Dịch vụ vừa ghi trong phiên (tab «Gần đây»). */
  recentServices: { id: number; name: string }[] = [];
  /** Câu «Đã ghi …» sau «Lưu & thêm mới» (đứng trong dải số dư); người ghi gõ tiếp thì bỏ. */
  doneText: string | null = null;
  /** Số lần đã «Lưu và thêm mới» — ô chiết khấu thu lại cho lần ghi kế. */
  postedRounds = 0;
  /** Dịch vụ KHÁC còn nhập dở: mã dịch vụ → số món đã lấy (0 = nhập dở ô khác). */
  pending: Record<number, number> = {};
  /** Đã bấm Lưu khi chưa chọn món nào (lúc đó mới hiện câu nhắc). */
  productsTried = false;
  /** «Tổng» và tiền giảm do máy chủ tính (khối tiền phát ra) — null = chưa có. */
  readonly headerTotal = signal<{ total: number; discount: number | null; pending: boolean } | null>(null);
  protected override offScreenFields: readonly string[] = OFF_SCREEN;
  /** Phòng phát sinh do người ghi TỰ chọn ⇒ không bị điền đè khi đổi dịch vụ / «Lưu & thêm mới». */
  private roomChosen = false;
  /** Phần đã nhập của từng dịch vụ (đổi dịch vụ qua lại không mất, không lẫn sang nhau). */
  private readonly drafts = new Map<number, FolioPostDraft>();
  /** Lệnh vừa gửi đã ghi xong ⇒ đóng hộp không hỏi «bỏ phần đang nhập». */
  private sent = false;
  /** «Cái gì · bao nhiêu» của lệnh vừa ghi, cho câu sau «Lưu & thêm mới». */
  private sentSummary: { what: string; total: string } | null = null;
  private readonly destroyRef = inject(DestroyRef);

  /** Dựng form (mười ô) và bộ giữ mã RequestIntent của lệnh Thêm dịch vụ (một ý định mỗi đơn). */
  constructor(
    dialogRef: MatDialogRef<FolioPostServiceFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: FolioPostServiceData,
    injector: Injector,
  ) {
    super(injector, dialogRef, `service:${data.reservationId}`);
    this.form = this.fb.group({
      serviceId: [null, [(c: AbstractControl) => (c.value === null || c.value === '' ? { required: true } : null)]],
      useReservationRoomId: [null, [(c: AbstractControl) => this.useRoomRule(c)]],
      folioReservationRoomId: [null],
      page: [null, [Validators.required, (c: AbstractControl) => this.pageRule(c)]],
      quantity: [1, [(c: AbstractControl) => this.quantityRule(c)]],
      price: [null, [(c: AbstractControl) => this.priceRule(c)]],
      discountKind: ['percent'],
      discountRate: [null, [(c: AbstractControl) => this.rateRule(c)]],
      discountPrice: [null, [(c: AbstractControl) => this.discountPriceRule(c)]],
      note: [null, [Validators.maxLength(FOLIO_TEXT_MAX)]],
      productQuantities: this.fb.group({}),
    });
  }

  /** Gắn nhãn, đăng ký các ô phụ thuộc nhau và nạp ngữ cảnh «service». */
  ngOnInit(): void {
    this.initFormWithDto();
    this.form.get('serviceId')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((id) => this.onServiceChanged(numOrNull(id)));
    for (const name of ['price', 'quantity']) {
      this.form.get(name)!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.form.get('discountPrice')!.updateValueAndValidity({ emitEvent: false }));
    }
    this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => { if (this.form.dirty) this.doneText = null; });
    this.load();
  }

  /** Tiêu đề hộp: mở từ nút loại thì nêu loại («Thêm dịch vụ · Ăn uống») — loại đã chốt, không còn cột chọn loại. */
  get titleText(): string {
    return this.lockedType ? this.translate.instant('folio.post.service.titleType', { type: this.lockedType.name }) : this.translate.instant('folio.post.service.title');
  }

  /** Dịch vụ theo sản phẩm: ẩn số lượng / giá, hiện danh sách món. */
  get productMode(): boolean { return isProductService(this.selectedService); }

  /** Khối tóm tắt tiền (dev 2026-12-03): tham số xem trước dựng từ ĐÚNG thân lệnh PostService (cùng giá / SL / chiết khấu / sản phẩm) — máy chủ tính, FE không tính thuế phí. */
  get amountQuery(): FolioAmountQuery | null {
    return amountQueryFromPost(buildPostServicePayload(this.form.getRawValue(), this.reservationId, this.selectedService, this.productRows, this.expectedDate, ''));
  }

  /** Chưa chọn món nào — lỗi của cả lưới; số lượng sai / vượt trần là lỗi CỦA ô món đó ({@link bindProductRows}). */
  get productsError(): string | null {
    if (!this.productMode) return null;
    return productsIssue(this.productRows, this.context?.maxQuantity ?? 0) === 'none' ? 'folio.err.products.none' : null;
  }

  /** Gắn lưới món vào form: mỗi món một control số lượng kèm luật máy chủ; số gõ vào chép về dòng. Giá món không sửa được (luôn giá sản phẩm). */
  private bindProductRows(rows: ProductRowVm[]): void {
    const quantities = new FormGroup<Record<string, FormControl<number | null>>>({});
    this.productRows = rows;
    this.quantityOptions = {};
    for (const row of rows) {
      const key = String(row.productId);
      const quantity = new FormControl<number | null>(row.quantity, [(c: AbstractControl) => productQuantityError(c.value, this.context?.maxQuantity ?? 0)]);
      quantity.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((value) => {
        this.setRow(row, 'quantity', value);
      });
      quantities.addControl(key, quantity);
      this.quantityOptions[row.productId] = new ControlOptions({ form: quantities as FormGroup, key, label: 'folio.product.quantity' });
    }
    this.form.setControl('productQuantities', quantities, { emitEvent: false });
  }

  /** Bật / khoá một ô. `ct-*` bật / khoá lại control theo `ControlOptions` mỗi lần được DỰNG, nên options phải khớp — không thì ô vừa khoá tự mở lại. */
  private setEnabled(name: string, enabled: boolean): void {
    const control = this.form.get(name)!;
    if (enabled) control.enable({ emitEvent: false }); else control.disable({ emitEvent: false });
    if (this.controlOptions?.[name]?.disabled === enabled) this.updateControlOptionsValueByName(name);
  }

  /** Dịch vụ theo mã trong ngữ cảnh đang có. */
  private serviceOf(id: number): FolioServiceOptionDTO | undefined { return this.context?.services.find((s) => s.id === id); }

  /** Đích ghi của hộp (R-08-02-9): Folio + trang đang xem, hoặc sổ quỹ chung khi tự chuyển ghi. */
  private get target(): WriteTarget { return writeTargetOf(this.data.folioKey, this.data.page, this.data.autoMoveToMain, this.context?.maxPage); }

  /** Phạm vi nhớ tạm của phiên: tài khoản + khách sạn. */
  private get memoryScope(): string { return `${this.roleContext.accountInfo?.id}:${this.roleContext.currentDepartment}`; }

  /** Nạp ngữ cảnh (kind = service), dựng danh sách chọn, đặt đích ghi theo bill đang xem. */
  load(): void {
    this.loadContext('service', null, (ctx) => {
      const target = this.target;
      this.form.patchValue({ page: target.page, folioReservationRoomId: target.folioKey }, { emitEvent: false });
      this.autoMoved = target.autoMoved;
      const card = ctx.rooms.find((r) => r.folioKey === target.folioKey);
      this.targetPath = [...folioSegments(card, target.folioKey, (key, params) => this.translate.instant(key, params)), this.translate.instant('folio.ctx.page', { n: target.page })];
      this.rebuildUseRooms();
      this.syncUseRoom();
      this.rebuildRecent();
      this.form.get('page')!.updateValueAndValidity({ emitEvent: false });
      this.elsewhere = (ctx.elsewhereServices ?? []).filter((e) => e.route !== 'roomCharge');
      this.lockedType = lockedTypeOf(serviceTypesOf(ctx.services), this.data.typeId);
      this.preselectSingle();
      this.cdr.markForCheck();
    });
  }

  /**
   * Loại chỉ có MỘT dịch vụ ghi được ⇒ TỰ CHỌN SẴN dịch vụ đó (hộp một cột, không có cột dịch vụ — bấm nút loại là thấy ngay phần nhập). Không đánh dấu «đã chạm»: người ghi chưa nhập gì.
   * Loại nhiều dịch vụ ⇒ người ghi chọn ở cột dịch vụ.
   */
  private preselectSingle(): void {
    const services = this.context?.services ?? [];
    const only = this.lockedType ? services.find((s) => s.id === this.data.serviceId && s.serviceTypeId === this.lockedType!.id) ?? singleServiceOfType(services, this.lockedType.id) : null;
    if (only && !this.selectedService) this.form.get('serviceId')!.setValue(only.id);
  }

  /** Bấm một dịch vụ ở cột 2. */
  pickService(id: number): void {
    const control = this.form.get('serviceId')!;
    control.markAsDirty();
    control.setValue(id);
  }

  /** Danh sách «Gần đây»: chỉ dịch vụ còn trong ngữ cảnh. */
  private rebuildRecent(): void {
    const services = this.context?.services ?? [];
    this.recentServices = recentServiceIds(this.memoryScope).flatMap((id) => services.filter((s) => s.id === id).map((s) => ({ id: s.id, name: s.name })));
  }

  /** Điền sẵn phòng phát sinh theo Folio đang xem; phòng người ghi đã chọn thì giữ (trừ «Cấp cả đơn» khi dịch vụ mới đòi phòng). */
  private syncUseRoom(): void {
    const control = this.form.get('useReservationRoomId')!;
    if ((control.dirty || this.roomChosen) && !(control.value === 0 && this.selectedService?.requireRoom)) return;
    this.roomChosen = false;
    control.setValue(defaultUseRoom(this.data.folioKey, this.context?.rooms ?? [], this.selectedService), { emitEvent: false });
    control.markAsPristine();
  }

  /** Đổi dịch vụ: cất phần đang nhập của dịch vụ cũ, lấy lại phần của dịch vụ mới (chưa có thì giá niêm yết, số lượng 1, không giảm giá / ghi chú), đổi tập phòng chọn được. */
  private onServiceChanged(id: number | null): void {
    const next = this.context?.services.find((s) => s.id === id) ?? null;
    const previous = this.selectedService;
    if (previous && previous.id === next?.id) return;
    if (previous) this.drafts.set(previous.id, this.currentDraft());
    this.selectedService = next;
    this.doneText = null;
    this.applyDraft((next && this.drafts.get(next.id)) || freshPostDraft(next));
    this.syncPending();
    this.rebuildUseRooms();
    this.syncUseRoom();
    for (const name of ['useReservationRoomId', 'quantity', 'price']) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
    this.updateControlOptionsValueByName('useReservationRoomId');   // dấu * chỉ khi dịch vụ đang chọn đòi phòng
    this.cdr.markForCheck();
  }

  /** Phần đang nhập của dịch vụ đang chọn. */
  private currentDraft(): FolioPostDraft {
    const v = this.form.getRawValue();
    return { price: v.price, quantity: v.quantity, discountRate: v.discountRate, discountPrice: v.discountPrice, note: v.note, rows: this.productRows };
  }

  /** Kiểu chiết khấu đang hiện: có số tiền thì «Số tiền», còn lại «Theo %». Đặt mà không phát sự kiện — người ghi chưa đổi gì. */
  private showDiscountKind(discountPrice: number | null): void {
    const kind = this.form.get('discountKind')!;
    kind.setValue(discountPrice !== null && discountPrice !== undefined ? 'amount' : 'percent', { emitEvent: false });
    kind.markAsPristine();
  }

  /** Đổ phần nhập vào form; ô giá khoá khi dịch vụ không cho sửa giá (R-08-02-10); dựng danh sách món. */
  private applyDraft(draft: FolioPostDraft): void {
    const service = this.selectedService;
    this.form.patchValue({ price: draft.price, quantity: draft.quantity, discountRate: draft.discountRate, discountPrice: draft.discountPrice, note: draft.note }, { emitEvent: false });
    this.setEnabled('price', !service || (service.isAllowEditPrice && !this.productMode));
    this.productsTried = false;
    this.offScreenFields = this.productMode ? [...OFF_SCREEN, 'quantity'] : OFF_SCREEN;
    const stock = new Map((service?.products ?? []).map((p) => [p.productId, p.stock ?? null]));
    this.bindProductRows(draft.rows.map((r) => ({ ...r, stock: stock.get(r.productId) ?? null })));   // phần nhập cất lâu: số tồn lấy bản mới
    this.showDiscountKind(draft.discountPrice);
    this.form.get('discountPrice')!.updateValueAndValidity({ emitEvent: false });
  }

  /** Ghi lại các dịch vụ KHÁC dịch vụ đang chọn còn nhập dở. */
  private syncPending(): void {
    this.pending = Object.fromEntries(
      [...this.drafts]
        .filter(([id, d]) => id !== this.selectedService?.id && isPostDraftTouched(this.serviceOf(id), d))
        .map(([id, d]) => [id, d.rows.filter((r) => (r.quantity ?? 0) > 0).length] as const),
    );
  }

  /** «Ăn sáng, Minibar (2 món)»: phần còn nhập dở ở dịch vụ khác. */
  private pendingText(): string {
    return Object.entries(this.pending).map(([id, n]) => {
      const name = this.serviceOf(Number(id))?.name ?? '';
      return n ? `${name} (${this.translate.instant('folio.postCols.itemCount', { n })})` : name;
    }).join(', ');
  }

  /** Ngữ cảnh mới sau một lệnh ghi: lấy bản dịch vụ mới và số tồn mới, giữ nguyên số đang nhập. */
  protected override onContextReloaded(): void {
    const current = this.context?.services.find((s) => s.id === this.selectedService?.id);
    if (!current) return;
    this.selectedService = current;
    const stock = new Map(current.products.map((p) => [p.productId, p.stock ?? null]));
    this.productRows = this.productRows.map((r) => ({ ...r, stock: stock.get(r.productId) ?? null }));
    this.cdr.markForCheck();
  }

  /** Phòng phát sinh: chỉ phòng-đơn (không MAIN); dịch vụ không bắt buộc phòng thì có thêm «Cấp cả đơn» (id 0). */
  private rebuildUseRooms(): void {
    const rooms = (this.context?.rooms ?? []).filter((r) => r.folioKey !== 0).map((r) => ({ id: r.folioKey, name: folioRoomName(r, this.translate.instant('folio.card.noRoom')) }));
    this.useRoomOptions = this.selectedService && !this.selectedService.requireRoom ? [{ id: 0, name: this.translate.instant('folio.post.service.wholeOrder') }, ...rooms] : rooms;
  }

  /** Giá × số lượng của phần đang nhập (máy chủ không cho giảm tiền vượt số này); chưa đủ số ⇒ null. */
  private gross(): number | null {
    if (this.productMode) return Math.round(this.productRows.reduce((sum, r) => sum + (r.quantity ?? 0) * (r.price ?? r.defaultPrice), 0));
    const price = moneyValueOf(this.form?.get('price')?.value);
    const quantity = moneyValueOf(this.form?.get('quantity')?.value);
    return price === null || quantity === null ? null : Math.round(price * quantity);
  }

  /** Kiểm ô phòng phát sinh: bắt buộc khi dịch vụ đòi phòng. */
  private useRoomRule(control: AbstractControl): { [key: string]: unknown } | null {
    const needs = !!this.selectedService?.requireRoom;
    return needs && roomIdOf(control.value) === null ? { required: true } : null;
  }

  /** Kiểm ô trang trong khoảng 1 đến CF-08. */
  private pageRule(control: AbstractControl): { [key: string]: unknown } | null {
    const max = this.context?.maxPage ?? 99;
    return rangeWithMessage(1, max, 'folio.err.page')(control);
  }

  /** Kiểm ô số lượng theo luật máy chủ (dương, tối đa 3 chữ số lẻ, trong giới hạn). */
  private quantityRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (this.productMode) return null;
    const value = moneyValueOf(control.value);
    if (value === null) return { required: true };
    return isPositiveWithin(value, 3, this.context?.maxQuantity ?? 9999.999) ? null : { quantity: { messageKey: 'folio.err.quantity' } };
  }

  /** Kiểm ô giá: số nguyên đồng không âm; bỏ qua khi ô khoá. */
  private priceRule(control: AbstractControl): { [key: string]: unknown } | null {
    if (this.productMode || control.disabled) return null;
    const value = moneyValueOf(control.value);
    if (value === null) return { required: true };
    return isWholeMoney(value) ? null : { wholeMoney: { messageKey: 'folio.err.wholeMoney' } };
  }

  /** Kiểm ô chiết khấu %: từ 0 đến 100, tối đa 3 chữ số lẻ. */
  private rateRule(control: AbstractControl): { [key: string]: unknown } | null {
    const value = moneyValueOf(control.value);
    if (value === null) return null;
    return value >= 0 && value <= 100 && scaleOf(value) <= 3 ? null : { rate: { messageKey: 'folio.err.rate' } };
  }

  /** Kiểm ô chiết khấu tiền: số nguyên đồng không âm, không lớn hơn số tiền của giao dịch. */
  private discountPriceRule(control: AbstractControl): { [key: string]: unknown } | null {
    const value = moneyValueOf(control.value);
    if (value === null) return null;
    if (!isWholeMoney(value)) return { wholeMoney: { messageKey: 'folio.err.wholeMoney' } };
    const gross = this.gross();
    return gross !== null && gross > 0 && value > gross ? { discountOver: { messageKey: 'folio.postCols.discountOver' } } : null;
  }

  /** Nút − / + của một món: trong khoảng 0…trần số lượng của khách sạn. */
  step(row: ProductRowVm, delta: number): void {
    const control = this.quantityOptions[row.productId].form.get(String(row.productId))!;
    control.markAsDirty();
    control.setValue(stepQuantity(row.quantity, delta, this.context?.maxQuantity ?? 0));
  }

  /** «Tổng» + tiền giảm máy chủ trả ở khối tiền (cho câu xác nhận). */
  onTotal(state: { total: number | null; discount: number | null; pending: boolean }): void {
    this.headerTotal.set(state.total === null ? null : { total: state.total, discount: state.discount, pending: state.pending });
  }

  /** Cập nhật số lượng của một món. Thay MẢNG mới (không sửa tại chỗ) để thân hộp tính lại. */
  setRow(row: ProductRowVm, key: 'quantity', value: unknown): void {
    const n = typeof value === 'number' ? value : value === '' || value === null || value === undefined ? null : Number(value);
    const next = n === null || Number.isNaN(n) ? null : n;
    this.productRows = this.productRows.map((r) => (r.productId === row.productId ? { ...r, [key]: next } : r));
    this.form.get('discountPrice')?.updateValueAndValidity({ emitEvent: false });
    this.doneText = null;
    this.cdr.markForCheck();
  }

  override saveApi = (_isEdit: boolean): any => {
    if (this.asking) return null;   // đang hỏi xác nhận: bỏ lần bấm thừa, không báo lỗi
    if (this.productsError) {
      this.productsTried = true;
      this.cdr.markForCheck();
      return this.errorResult(this.translate.instant(this.productRows.length ? this.productsError : 'folio.post.products.notLinked'));
    }
    if (!this.canSend || !this.form.valid) return this.errorResult(this.translate.instant('validate.format'));
    return this.save();
  };

  /** Hỏi «Ghi dịch vụ?» (việc · số tiền · nơi ghi) rồi gửi lệnh Thêm dịch vụ theo ý định. */
  private async save(): Promise<any> {
    const total = this.headerTotal();
    const ok = await this.confirmWrite(this.translate.instant('folio.write.action.service'), this.what(), total && !total.pending ? folioMoney(total.total) : '—', this.targetPath, this.target.page, this.confirmExtras(), { focusOk: true });
    if (!ok || this.destroyed) return null;
    const draft = buildPostServicePayload(this.form.getRawValue(), this.reservationId, this.selectedService, this.productRows, this.expectedDate, '');
    const snapshot = this.form.getRawValue() as Record<string, unknown>;
    const summary = total && !total.pending ? { what: this.what(), total: folioMoney(total.total) } : null;
    this.roomChosen = this.roomChosen || this.form.get('useReservationRoomId')!.dirty;
    const result = await this.submit(draft, (requestId) => this.service.postService({ ...draft, requestId }), { kind: 'service', paymentKind: null });
    this.keptForNext = result ? snapshot : null;   // chỉ giữ khi ĐÃ ghi (OK / kết quả cũ đúng lần này)
    if (this.lastResult && draft.serviceId !== null) {
      this.sent = true;
      this.sentSummary = summary;
      rememberService(this.memoryScope, draft.serviceId);
      this.rebuildRecent();
      this.drafts.delete(draft.serviceId);   // chỉ bỏ phần của dịch vụ vừa ghi; dịch vụ khác còn nhập dở thì giữ
      this.syncPending();
    }
    return result;
  }

  /** «Ăn sáng × 2» hoặc «Minibar: 2 × Bia, 1 × Snack». */
  private what(): string {
    const name = this.selectedService?.name ?? '';
    if (this.productMode) return `${name}: ${this.productRows.filter((r) => (r.quantity ?? 0) > 0).map((r) => `${folioNumber(r.quantity!)} × ${r.name}`).join(', ')}`;
    return `${name} × ${folioNumber(numOrNull(this.form.getRawValue().quantity))}`;
  }

  /** Dòng thêm của câu xác nhận (ngoài «việc · số tiền · nơi ghi»): phòng phát sinh, giảm giá, và món ở dịch vụ khác KHÔNG ghi lần này. */
  private confirmExtras(): string[] {
    const t = (key: string, params?: Record<string, unknown>): string => this.translate.instant(key, params);
    const total = this.headerTotal();
    const discount = total && !total.pending ? total.discount : null;
    const room = this.form.getRawValue().useReservationRoomId;
    const lines = [
      t('folio.postCols.confirmRoom', { room: room === 0 ? t('folio.ctx.wholeOrder') : this.useRoomOptions.find((o) => o.id === room)?.name ?? '—' }),
      ...(discount ? [t('folio.postCols.confirmDiscount', { cut: folioMoney(discount) })] : []),
    ];
    const left = this.pendingText();
    if (left) lines.push('', t('folio.postCols.confirmPending', { list: left }));
    return lines;
  }

  /** Số dư bill đang ghi (ngữ cảnh máy chủ); chưa nạp ⇒ null. */
  get balanceNow(): number | null {
    if (!this.context) return null;
    return billBalance(this.context.bills, roomIdOf(this.target.folioKey), this.target.page);
  }

  /** Số dư sau khi ghi = số dư hiện tại + «Tổng» máy chủ vừa tính; chưa có ⇒ null. */
  get balanceAfter(): number | null {
    const now = this.balanceNow;
    const total = this.headerTotal();
    return now !== null && this.selectedService && total && !total.pending ? now + total.total : null;
  }

  /** Dịch vụ ghi ở chỗ khác (dev «2b»): đóng hộp này (đang nhập dở thì hỏi) rồi để màn Folio mở đúng hộp. */
  async goElsewhere(row: FolioElsewhereServiceDTO): Promise<void> {
    if (!this.data.elsewhereRoutes?.includes(row.route) || !(await this.confirmClose())) return;
    const open = this.data.openElsewhere;
    this.close(null);
    open?.(row.route);
  }

  /** Người ghi đang có phần nhập chưa ghi (ở dịch vụ đang chọn hoặc dịch vụ khác)? */
  private hasInput(): boolean {
    if (this.loadState !== 'ready') return false;
    const current = this.selectedService;
    if (!this.sent && current && isPostDraftTouched(current, this.currentDraft())) return true;
    return Object.keys(this.pending).length > 0;
  }

  /** Hộp hỏi bỏ phần nhập (của lõi); `message` nêu rõ phần sẽ mất. */
  private askDiscard(message?: string): Promise<boolean> {
    return firstValueFrom(confirmDiscard(this.dialog, this.translate, { title: this.translate.instant('folio.postCols.discardTitle'), ...(message ? { message } : {}) }));
  }

  /** Dấu ×: đang gửi thì không đóng — hộp hỏi mở lúc này làm mất kết quả lệnh ghi, bấm Lưu lại sẽ ghi lần hai; còn phần nhập chưa ghi thì hỏi trước. */
  override readonly confirmClose = async (): Promise<boolean> => !this.saving && (!this.hasInput() || this.askDiscard());

  /**
   * Chân hộp gọi khi «Đóng», hoặc kèm kết quả sau «Lưu & đóng». Vừa ghi xong mà dịch vụ khác còn nhập dở thì hỏi;
   * chọn ở lại thì dọn phần vừa ghi như «Lưu và thêm mới» (không để bấm Lưu là ghi lần hai).
   */
  override readonly footerClose = (result?: unknown): void => {
    if (this.saving) return;
    if (!this.hasInput()) { this.close(result ?? null); return; }
    void this.askDiscard(result ? this.translate.instant('folio.postCols.discardOthers', { list: this.pendingText() }) : undefined).then((ok) => {
      if (ok) this.close(result ?? null);
      else if (result) this.afterResetForNext();
    });
  };

  /** Giá trị form lúc GỬI lệnh vừa thành công — khung footer đưa form về giá trị lúc mở TRƯỚC afterResetForNext nên phải giữ ở đây (BR-M08-047). */
  private keptForNext: Record<string, unknown> | null = null;

  /**
   * «Lưu & thêm mới» (BR-M08-047, R-08-02-17; ui-design §2.2): GIỮ dịch vụ, phòng phát sinh, Folio, trang của lần vừa ghi; số lượng 1, giá niêm yết, chiết khấu trống, ghi chú / lý do trống,
   * lưới món về 0 (bỏ số đã nhớ CỦA dịch vụ vừa ghi — không ghi lại lần hai; phần nhập dở của dịch vụ khác giữ nguyên). Mã RequestIntent của ý định kế là mã MỚI (lần trước đã khép khi máy chủ trả OK — lessons #22).
   */
  afterResetForNext = (): void => {
    const kept = this.keptForNext;
    this.doneText = this.lastResult
      ? this.sentSummary
        ? this.translate.instant('folio.postCols.done', { ...this.sentSummary, balance: folioMoney(this.lastResult.billBalance) })
        : this.translate.instant('folio.post.lastResult', { balance: folioMoney(this.lastResult.billBalance) })
      : null;
    this.lastResult = null;
    this.sentSummary = null;
    this.sent = false;
    this.postedRounds++;
    const posted = numOrNull(kept?.['serviceId']);
    if (posted !== null) this.drafts.delete(posted);   // footer đưa form về lúc mở trước hàm này nên phần vừa ghi có thể đã được cất lại
    this.productsTried = false;
    if (!kept) {
      this.selectedService = null;
      this.bindProductRows([]);
      this.roomChosen = false;
      const target = this.target;
      this.form.patchValue({ quantity: 1, page: target.page, folioReservationRoomId: target.folioKey }, { emitEvent: false });
      this.setEnabled('price', true);
      this.offScreenFields = OFF_SCREEN;
      this.rebuildUseRooms();
      this.syncUseRoom();
      this.syncPending();
      this.preselectSingle();   // hộp một cột không có cột dịch vụ để chọn lại ⇒ giữ dịch vụ duy nhất của loại
      this.cdr.markForCheck();
      return;
    }
    const service = this.context?.services.find((x) => x.id === numOrNull(kept['serviceId'])) ?? null;
    this.selectedService = service;
    this.syncPending();
    this.form.patchValue(resetForNextValues({ serviceId: kept['serviceId'], useReservationRoomId: kept['useReservationRoomId'], folioReservationRoomId: kept['folioReservationRoomId'], page: kept['page'] }, service), { emitEvent: false });
    this.setEnabled('price', !!service && service.isAllowEditPrice && !this.productMode);
    this.offScreenFields = this.productMode ? [...OFF_SCREEN, 'quantity'] : OFF_SCREEN;
    this.bindProductRows(freshPostDraft(service).rows);
    this.rebuildUseRooms();
    this.showDiscountKind(null);
    for (const name of ['useReservationRoomId', 'quantity', 'price', 'discountPrice']) this.form.get(name)!.updateValueAndValidity({ emitEvent: false });
    this.updateControlOptionsValueByName('useReservationRoomId');
    this.cdr.markForCheck();
  };
}
