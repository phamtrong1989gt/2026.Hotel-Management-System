// parts/folio-post-box.component.ts — HỘP «THÊM DỊCH VỤ» (`dialog-xl`, form-dialog create-only) trong khuôn hộp ghi (đợt 1): cột dịch vụ → ô nhập + tiền → dải số dư.
// Theo màn thật: hỏi xác nhận trước khi ghi; «Lưu và thêm mới» chụp giá trị lúc GỬI rồi giữ dịch vụ + phòng. Chiết khấu chọn «% hoặc số tiền» ở khối thu gọn (R-08-02-11, dòng 55); ô Giá khoá khi dịch vụ không cho sửa giá (R-08-02-10).
// Dev «2b»: loại «Phụ phí và đền bù» liệt kê cả dịch vụ không ghi tay được (mờ, kèm nơi ghi); bấm thì mở đúng hộp, đã gõ thì hỏi trước.
import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { AbstractControl, FormControl, FormGroup, Validators } from '@angular/forms';
import { Subscription, of } from 'rxjs';
import { SharedModule } from '@ui/shared.module';
import { GSnackbarService } from '@ui/feedback/g-snackbar/g-snackbar.service';
import { ControlOptions } from '@core/models/app.model';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { folioMoney, isProductService } from '../../../main/folio/folio.util';
import { ELSEWHERE } from '../folio-box.sample-data';
import { MAX_QUANTITY, POST_CASES, SERVICES, fakeAmount, serviceTypeById } from '../folio-write.sample-data';
import type { PostCase, PostState } from '../folio-write.sample-data';
import type { SampleDialogData } from '../folio-sample.nav';
import { FolioCompensationBoxComponent } from './folio-compensation-box.component';
import { FolioPostBodyComponent } from './folio-post-body.component';
import type { DiscountKind } from './folio-discount-field.component';
import { FolioSampleBarComponent } from './folio-sample-bar.component';
import { FolioWriteBoxBase } from './folio-write-box.base';
import { FolioWriteShellComponent } from './folio-write-shell.component';
import type { FolioAmountRow, FolioDebtBill, FolioElsewhereService, FolioProductRow, FolioServiceOption, FolioServiceType, FolioWriteCtx } from './folio-write.model';

export interface FolioPostBoxData extends SampleDialogData {
  state: PostState;
  /** Loại dịch vụ ĐÃ CHỌN SẴN (bấm nút loại ở thanh ghi — v2.8); vắng ⇒ theo ca (khung nhìn «Hộp Thêm dịch vụ»). */
  typeId?: number;
  /** Nơi ghi do Màn Folio truyền (Folio + bill đang chọn); vắng ⇒ theo ca. */
  ctx?: FolioWriteCtx;
  /** Số dư hiện tại của bill đang ghi (câu «Đã ghi … Số dư bill…»). */
  balance?: number;
  /** Phòng còn nhận ghi của đơn (ô «Phòng phát sinh»). */
  rooms?: { id: number; name: string }[];
  /** Các bill còn nợ (chuyển sang hộp Đền bù khi bấm dịch vụ ghi ở chỗ khác). */
  bills?: FolioDebtBill[];
}

/** Phần người ghi đã nhập cho MỘT dịch vụ: đổi qua dịch vụ khác rồi quay lại không mất, và không lẫn sang dịch vụ khác. */
interface Draft {
  price: number | null;
  quantity: number | null;
  discountKind: DiscountKind;
  discountRate: number | null;
  discountPrice: number | null;
  note: string | null;
  products: Record<number, number>;
}

@Component({
  selector: 'app-folio-post-box',
  standalone: true,
  imports: [SharedModule, FolioWriteShellComponent, FolioPostBodyComponent, FolioSampleBarComponent],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './folio-post-box.component.html',
  styleUrl: './folio-post-box.component.scss',
})
export class FolioPostBoxComponent extends FolioWriteBoxBase<FolioPostBoxData> implements OnInit {
  private readonly snack = inject(GSnackbarService);

  services: FolioServiceOption[] = SERVICES;
  /** Loại đã chọn ở nút loại (tiêu đề hộp). */
  lockedType: FolioServiceType | null = null;
  rooms: { id: number; name: string }[] = [];
  postCase: PostCase = POST_CASES['room'];
  /** Câu «Đã ghi …» của lần «Lưu và thêm mới» vừa rồi. */
  done: string | null = null;
  ctx: FolioWriteCtx = POST_CASES['room'].ctx;
  selected: FolioServiceOption | null = null;
  amount: FolioAmountRow | null = null;
  /** Tiền trước giảm giá của giao dịch đang nhập (giá × số lượng, hoặc tổng tiền hàng). */
  gross = 0;
  recent: FolioServiceOption[] = [];
  /** Dịch vụ theo sản phẩm: một dòng mỗi sản phẩm đã gắn. */
  productRows: FolioProductRow[] = [];
  /** Ô số lượng của từng sản phẩm — ô số của lõi (đọc đúng dấu thập phân kiểu Việt Nam, tự hạ về trần khi rời ô). */
  quantityOptions: Record<number, ControlOptions> = {};
  /** Dịch vụ khác còn món đã chọn mà chưa ghi: mã dịch vụ → số món. */
  pending: Record<number, number> = {};
  /** Đã bấm Lưu khi chưa chọn sản phẩm nào (R-08-02-14). */
  productsMissing = false;
  private readonly drafts = new Map<number, Draft>();
  private quantitySubs = new Subscription();
  /** Phòng do người ghi tự chọn ⇒ không điền đè khi đổi dịch vụ / «Lưu và thêm mới» (như hộp thật). */
  private roomChosen = false;
  /** Phòng điền sẵn theo Folio đang xem (null = phải chọn). */
  private baseRoomId: number | null = null;
  /** Giá trị lúc GỬI lệnh vừa ghi (cho «Lưu và thêm mới»). */
  private keptForNext: { serviceId: number; useReservationRoomId: number | null; message: string } | null = null;
  billBalance = 0;

  get titleText(): string {
    // Hộp mở từ nút loại: tiêu đề nêu loại («Thêm dịch vụ · Ăn uống») — loại đã chốt, không còn cột chọn loại.
    return this.lockedType ? this.translate.instant('folio.post.service.titleType', { type: this.lockedType.name }) : this.translate.instant('folio.post.service.title');
  }
  /** Số dư sau khi ghi (chưa đủ dữ liệu ⇒ «—»). */
  get after(): number | null { return this.amount ? this.billBalance + this.amount.total : null; }
  /** Dịch vụ của loại này không ghi tay được (dev «2b»). */
  get elsewhere(): FolioElsewhereService[] { const type = this.lockedType; return type ? ELSEWHERE.filter((e) => e.serviceTypeId === type.id) : []; }

  ngOnInit(): void {
    this.destroyRef.onDestroy(() => this.quantitySubs.unsubscribe());
    this.boot(POST_CASES[this.data.state]);
  }

  /** Dựng form + trạng thái. Chỉ MỘT ô bắt buộc phải chạm (Dịch vụ); giá, số lượng, phòng điền sẵn. */
  private boot(c: PostCase): void {
    const fromMain = this.data.ctx;
    const ctx: FolioWriteCtx = fromMain ? { ...fromMain, info: fromMain.info ?? c.ctx.info } : c.ctx;
    this.postCase = { ...c, ctx };
    this.ctx = ctx;
    this.rooms = this.data.rooms ?? c.rooms;
    this.billBalance = this.data.balance ?? 1_830_000;
    this.done = null;
    this.drafts.clear();
    this.recent = c.recent.map((id) => SERVICES.find((s) => s.id === id)).filter((s): s is FolioServiceOption => !!s);
    this.services = SERVICES;
    // Loại: mở từ nút loại ⇒ `data.typeId`; mở thẳng ở khung nhìn «Hộp Thêm dịch vụ» ⇒ loại của ca.
    const typeId = this.data.typeId ?? c.typeId;
    this.lockedType = serviceTypeById(typeId);
    // v2.8.7: loại chỉ có MỘT dịch vụ ⇒ TỰ CHỌN SẴN dịch vụ đó; loại nhiều dịch vụ ⇒ người ghi chọn ở cột dịch vụ.
    const ofType = this.lockedType ? SERVICES.filter((x) => x.serviceTypeId === this.lockedType!.id) : [];
    const serviceId = ofType.length === 1 ? ofType[0].id : this.data.typeId !== undefined && this.data.typeId !== c.typeId ? null : c.serviceId;
    const s = this.services.find((x) => x.id === serviceId) ?? null;
    this.selected = s;
    this.baseRoomId = fromMain ? fromMain.roomId ?? null : ctx.roomMode === 'pick' ? null : ctx.roomMode === 'whole' ? 103 : c.roomId;
    this.roomChosen = false;

    this.form = this.fb.group({
      serviceId: [serviceId, [Validators.required]],
      useReservationRoomId: [this.defaultRoom(s), [(x: AbstractControl) => this.roomRule(x)]],
      price: [c.priceEdit ?? s?.price ?? null, [Validators.required, Validators.min(0)]],
      quantity: [1, [Validators.required, Validators.min(0.001), Validators.max(MAX_QUANTITY)]],
      discountKind: ['percent'],
      discountRate: [null, [Validators.min(0), Validators.max(100)]],
      discountPrice: [null, [Validators.min(0), (x: AbstractControl) => this.discountRule(x)]],
      note: [null, [Validators.maxLength(500)]],
    });
    this.options = this.appCommon.getAllControlOptions(this.form, 'folio');
    this.syncRequired();
    this.setProducts(s, c.quantities ?? {});
    this.recompute();
    this.form.get('serviceId')!.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((id) => this.onServicePicked(Number(id)));
    this.form.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => { this.done = null; this.recompute(); });
    if (c.typedQuantity) this.typeIn({ quantity: c.typedQuantity });
  }

  /** Dấu * của «Phòng phát sinh»: lõi đọc validator MỘT lần lúc dựng (khi chưa chọn dịch vụ thì không thấy) ⇒ đặt lại theo dịch vụ đang chọn / loại đang mở. */
  private syncRequired(): void {
    const ofType = this.services.filter((x) => x.serviceTypeId === this.lockedType?.id);
    const required = this.selected ? this.selected.requireRoom : !!ofType.length && ofType.every((x) => x.requireRoom);
    const o = this.options['useReservationRoomId'];
    if (o && o.required !== required) this.options = { ...this.options, useReservationRoomId: new ControlOptions({ ...o, required }) };
  }

  /** Điền sẵn phòng phát sinh: dịch vụ không đòi phòng ⇒ «Cả đơn» (0); còn lại theo Folio đang xem (cùng luật `defaultUseRoom` của hộp thật). */
  private defaultRoom(s: FolioServiceOption | null): number | null {
    return s && !s.requireRoom ? 0 : this.baseRoomId;
  }

  /** Đổi dịch vụ: giữ phòng người ghi đã tự chọn, trừ «Cả đơn» khi dịch vụ mới đòi phòng. */
  private syncRoom(s: FolioServiceOption): void {
    const control = this.form.get('useReservationRoomId')!;
    if ((control.dirty || this.roomChosen) && !(control.value === 0 && s.requireRoom)) return;
    this.roomChosen = false;
    control.setValue(this.defaultRoom(s), { emitEvent: false });
    control.markAsPristine();
  }

  private roomRule(control: AbstractControl): { [key: string]: unknown } | null {
    return this.selected?.requireRoom && !(Number(control.value) > 0) ? { required: true } : null;
  }

  /** Giảm giá không được lớn hơn tiền của giao dịch (trước đây tự cắt còn bằng tiền, ra giao dịch 0 đồng mà không báo). */
  private discountRule(control: AbstractControl): { [key: string]: unknown } | null {
    return this.gross > 0 && Number(control.value) > this.gross ? { discountOver: { messageKey: 'folio.postCols.discountOver' } } : null;
  }

  /** Phần đang nhập của dịch vụ đang chọn. */
  private currentDraft(): Draft {
    const v = this.form.getRawValue() as Draft;
    return { price: v.price, quantity: v.quantity, discountKind: v.discountKind, discountRate: v.discountRate, discountPrice: v.discountPrice, note: v.note, products: Object.fromEntries(this.productRows.map((r) => [r.productId, r.quantity])) };
  }

  private freshDraft(s: FolioServiceOption): Draft {
    return { price: s.price, quantity: 1, discountKind: 'percent', discountRate: null, discountPrice: null, note: null, products: {} };
  }

  /** Đổi dịch vụ ⇒ cất phần đang nhập của dịch vụ cũ, lấy lại phần của dịch vụ mới (chưa có thì giá niêm yết, số lượng 1, không giảm giá / ghi chú). */
  private onServicePicked(id: number): void {
    const next = this.services.find((x) => x.id === id);
    const previous = this.selected;
    if (!next || previous?.id === next.id) return;
    if (previous) this.drafts.set(previous.id, this.currentDraft());
    this.selected = next;
    this.syncRequired();
    this.done = null;
    const draft = this.drafts.get(next.id) ?? this.freshDraft(next);
    this.form.patchValue({ price: draft.price, quantity: draft.quantity, discountKind: draft.discountKind, discountRate: draft.discountRate, discountPrice: draft.discountPrice, note: draft.note }, { emitEvent: false });
    this.setProducts(next, draft.products);
    this.syncRoom(next);
    this.recompute();
  }

  /** Dựng bảng sản phẩm (ô số của lõi cho từng món) và khoá ô Giá / Số lượng theo cấu hình dịch vụ. */
  private setProducts(s: FolioServiceOption | null, quantities: Record<number, number>): void {
    const byProduct = isProductService(s);
    this.productRows = byProduct ? (s?.products ?? []).map((p) => ({ ...p, quantity: quantities[p.productId] ?? 0 })) : [];
    this.quantitySubs.unsubscribe();
    this.quantitySubs = new Subscription();
    const group = new FormGroup<Record<string, FormControl<number | null>>>({});
    this.quantityOptions = {};
    for (const row of this.productRows) {
      const key = String(row.productId);
      const control = new FormControl<number | null>(row.quantity);
      this.quantitySubs.add(control.valueChanges.subscribe((value) => this.onQuantity(row.productId, value)));
      group.addControl(key, control);
      this.quantityOptions[row.productId] = new ControlOptions({ form: group as FormGroup, key, label: '', min: 0, max: MAX_QUANTITY });
    }
    this.productsMissing = false;
    const price = this.form.get('price')!;
    const quantity = this.form.get('quantity')!;
    if (byProduct || !s || !s.allowEditPrice) price.disable({ emitEvent: false }); else price.enable({ emitEvent: false });
    if (byProduct) quantity.disable({ emitEvent: false }); else quantity.enable({ emitEvent: false });
  }

  /** Enter ở ô tìm sản phẩm: thêm một của món đầu. */
  step(change: { productId: number; delta: number }): void {
    const control = this.quantityOptions[change.productId]?.form.get(String(change.productId));
    if (!control) return;
    const value = Math.min(MAX_QUANTITY, Math.max(0, Math.round(((Number(control.value) || 0) + change.delta) * 1000) / 1000));
    control.setValue(value);
  }

  private onQuantity(productId: number, value: number | null): void {
    const quantity = Math.min(MAX_QUANTITY, Math.max(0, Number(value) || 0));
    this.productRows = this.productRows.map((r) => (r.productId === productId ? { ...r, quantity } : r));
    this.productsMissing = false;
    this.done = null;
    this.recompute();
  }

  /** Tính lại thứ chỉ để HIỂN THỊ: tiền của giao dịch (máy chủ giả), món còn chưa ghi ở dịch vụ khác. */
  private recompute(): void {
    const v = this.form.getRawValue() as Record<string, unknown>;
    const s = this.selected;
    const num = (x: unknown): number | null => (x === null || x === '' || x === undefined ? null : Number(x));
    const byProduct = isProductService(s);
    const price = byProduct ? this.productRows.reduce((sum, r) => sum + r.price * r.quantity, 0) : num(v['price']);
    const quantity = byProduct ? 1 : num(v['quantity']);
    this.gross = price !== null && quantity !== null ? Math.round(price * quantity) : 0;
    this.form.get('discountPrice')!.updateValueAndValidity({ emitEvent: false });
    this.form.get('useReservationRoomId')!.updateValueAndValidity({ emitEvent: false });
    this.pending = Object.fromEntries(
      [...this.drafts].filter(([id]) => id !== s?.id).map(([id, d]) => [id, Object.values(d.products).filter((q) => q > 0).length] as const).filter(([, n]) => n > 0),
    );
    const ready = !!s && price !== null && quantity !== null && (!byProduct || price > 0);
    this.amount = ready ? fakeAmount(price!, quantity!, num(v['discountRate']), num(v['discountPrice']), undefined, undefined, s!.isNET) : null;
  }

  pickService(id: number): void {
    if (this.selected?.id !== id) this.form.get('serviceId')!.setValue(id);
  }

  /** Lưu: chặn khi chưa chọn món; còn lại hỏi xác nhận như hộp thật. */
  readonly saveApi = () => {
    if (this.asking) return null;
    if (isProductService(this.selected) && !this.productRows.some((r) => r.quantity > 0)) {
      this.productsMissing = true;
      return of({ status: false, message: this.translate.instant(this.productRows.length ? 'folio.err.products.none' : 'folio.post.products.notLinked'), data: {} });
    }
    return this.confirmThenSave();
  };

  /** «Ăn sáng buffet × 2» hoặc «Minibar: 2 × Bia lon, 1 × Snack». */
  private what(): string {
    if (isProductService(this.selected)) return `${this.selected!.name}: ${this.productRows.filter((r) => r.quantity > 0).map((r) => `${r.quantity} × ${r.name}`).join(', ')}`;
    return `${this.selected?.name ?? ''} × ${this.form.getRawValue().quantity}`;
  }

  private roomName(): string {
    const id = this.form.getRawValue().useReservationRoomId;
    return id === 0 ? this.translate.instant('folio.post.service.wholeOrder') : this.rooms.find((r) => r.id === id)?.name ?? '—';
  }

  /** Một mẫu xác nhận «việc · số tiền · nơi ghi»; thêm dòng phòng, giảm giá và món ở dịch vụ khác KHÔNG ghi lần này (cái gì sẽ ghi thì phải nhìn thấy). */
  private confirmLines(): string[] {
    const t = (key: string, params?: object): string => this.translate.instant(key, params);
    const lines = [
      t('folio.postCols.confirmRoom', { room: this.roomName() }),
      ...(this.amount?.totalDiscount ? [t('folio.postCols.confirmDiscount', { cut: folioMoney(this.amount.totalDiscount) })] : []),
    ];
    const left = Object.entries(this.pending).map(([id, n]) => `${this.services.find((x) => x.id === Number(id))?.name} (${t('folio.postCols.itemCount', { n })})`);
    if (left.length) lines.push('', t('folio.postCols.confirmPending', { list: left.join(', ') }));
    return lines;
  }

  private async confirmThenSave(): Promise<{ status: boolean; message: string; data: object } | null> {
    const total = this.amount?.total ?? 0;
    const action = this.translate.instant('folio.write.action.service');
    if (!(await this.confirmWrite(action, this.what(), total, this.ctx, this.confirmLines()))) return null;
    const v = this.form.getRawValue() as Record<string, unknown>;
    const message = this.translate.instant('folio.postCols.done', { what: this.what(), total: folioMoney(total), balance: folioMoney(this.billBalance + total) });
    this.billBalance += total;
    this.roomChosen = this.roomChosen || this.form.get('useReservationRoomId')!.dirty;
    this.keptForNext = { serviceId: Number(v['serviceId']), useReservationRoomId: (v['useReservationRoomId'] as number | null) ?? null, message };
    return { status: true, message, data: {} };
  }

  /** «Lưu và thêm mới» (BR-M08-047): giữ dịch vụ + phòng; số lượng 1, giá niêm yết, bỏ giảm giá / ghi chú, bảng sản phẩm về 0; hiện câu vừa ghi gì. */
  readonly afterResetForNext = (): void => {
    const kept = this.keptForNext;
    const s = kept ? this.services.find((x) => x.id === kept.serviceId) ?? null : null;
    if (!kept || !s) return;
    this.recent = [s, ...this.recent.filter((x) => x.id !== s.id)].slice(0, 5);
    this.drafts.delete(s.id);
    this.selected = s;
    const draft = this.freshDraft(s);
    this.form.patchValue({ serviceId: s.id, useReservationRoomId: kept.useReservationRoomId, price: draft.price, quantity: draft.quantity, discountKind: 'percent', discountRate: null, discountPrice: null, note: null }, { emitEvent: false });
    this.setProducts(s, {});
    this.recompute();
    this.form.markAsPristine();
    this.done = kept.message;
  };

  /** Người ghi đã nhập gì chưa (khác giá trị điền sẵn)? Chỉ chọn dịch vụ thì chưa tính. */
  protected override hasInput(): boolean {
    if (this.postCase.phase !== 'ready') return false;
    const changed = (id: number, d: Draft): boolean => {
      const s = this.services.find((x) => x.id === id);
      if (!s) return false;
      return Object.values(d.products).some((q) => q > 0) || !!d.discountRate || !!d.discountPrice || !!d.note
        || (s.billType !== 1 && (d.price !== s.price || d.quantity !== 1));
    };
    if (this.selected && changed(this.selected.id, this.currentDraft())) return true;
    return [...this.drafts].some(([id, d]) => id !== this.selected?.id && changed(id, d));
  }

  /** Dịch vụ không ghi tay được (dev «2b»): đã gõ thì hỏi trước, rồi đóng hộp này và mở đúng hộp. Phí huỷ phòng chỉ ghi ở luồng Huỷ đơn / NoShow ⇒ không bấm được. */
  async goElsewhere(target: FolioElsewhereService): Promise<void> {
    if (target.route === 'cancelFee' || !(await this.confirmClose())) return;
    this.closeFn();
    if (target.route === 'compensation') {
      const { nav, fromMain, ctx, balance, bills, rooms } = this.data;
      this.dialog.open(FolioCompensationBoxComponent, { data: { nav, fromMain, state: 'default', ctx, balance, bills, rooms }, autoFocus: false, panelClass: ['dialog-lg'], disableClose: true });
      return;
    }
    this.snack.info({ title: this.translate.instant('folio.adjustPreview.sample.notDrawn') });
  }

  /** «Thử lại» khi tải hộp lỗi: giả lập một lượt nạp rồi hiện hộp sẵn sàng. */
  retry(): void {
    this.postCase = { ...POST_CASES['room'], phase: 'loading' };
    setTimeout(() => { this.boot(POST_CASES['room']); }, 500);
  }
}
