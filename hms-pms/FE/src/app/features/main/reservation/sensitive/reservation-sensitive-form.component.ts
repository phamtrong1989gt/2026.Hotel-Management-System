// sensitive/reservation-sensitive-form.component.ts — F-06-04 M3 / M4: ba thao tác NHẠY CẢM, mỗi thao tác MỘT quyền riêng (decisions #33): đổi Nhóm đối tác (`priceGroup`), đổi đối tác (`partner`)
// của đơn, đổi loại phòng của phòng-đơn Booked (`roomType`). Dev chốt 2026-12-03 (nhóm B, ui-review-ve-tinh-B.md mục 3; decisions #93): MỘT hộp đồng thời là hộp xác nhận (Q3 — BỎ lớp xác nhận thứ hai),
// khuôn confirm.md «tự dựng»: hậu quả (câu mới sau #86 — S3) → khung đối tượng → ô đích → khối «Ảnh hưởng khi lưu» P3 (xem trước của MÁY CHỦ PreviewChange — CÙNG hàm tính với lệnh ghi, KHÔNG
// ước tính ở FE: đêm tính lại / giữ, giá cũ → mới, thiếu giá, đối tác ngoài nhóm — Q2, bỏ xếp) → Lý do* (khối P2). Điều kiện chặn (Checkout / từng ghi công nợ) hiện NGAY khi mở hộp (S5-3, GAP-4).
// ĐỔI 2026-12-04 theo dev (decisions #100): «Đổi đối tác» GỘP đổi nhóm — ô 1 Nhóm đối tác (GỬI đi; đổi nhóm cần THÊM quyền ChangePriceGroup, thiếu ⇒ ô khoá + chú thích) → ô 2 Đối tác lọc theo nhóm,
// bắt buộc THUỘC nhóm (PARTNER_NOT_IN_GROUP như Tạo đơn #84); nhóm đổi ⇒ tính lại giá, chỉ đổi đối tác cùng nhóm ⇒ giữ giá. Menu không còn «Đổi nhóm» riêng (mode `priceGroup` giữ tương thích, không lối vào).
// Trước đó: Đổi đối tác MÔ PHỎNG Tạo đơn (#84): Nhóm đối tác (chỉ để LỌC) → Đối tác lọc theo nhóm. Một tên «Nhóm đối tác» (Q1). Nạp đơn / phòng-đơn MỚI + ngày hệ thống (ExpectedDate) trước (lessons #27).
// ĐỢT 3 UI (decisions #124 — bản mẫu dev chốt 2026-12-09, ui-design «v3-Đ3»; thay «khung đối tượng» ở trên): dải ô ở đầu hộp + badge «Ngày HT»; tiêu đề chỉ còn động từ (đổi đối tác / loại phòng);
// ô đích → Ảnh hưởng → Lý do trong MỘT thẻ; câu «ước tính» thành ⓘ cạnh tiêu đề khối.
// NẠP MƯỢT #125 (dev 2026-12-09 «sửa luôn hai hộp đó»; khuôn Sửa đơn): «Tải lại» GIỮ thân + ô đang sống (khung xương chỉ ở lượt đầu; mờ nhẹ theo `reloadView`; nút ghi khoá bằng `reloading`); việc đặt lại ô
// (nhóm về nhóm hiện tại, bỏ đối tác đã chọn) chỉ ở lượt đầu; khoá theo quyền / điều kiện chặn CẢ HAI chiều ở control VÀ options (`withDisabled`); nạp lại lỗi không xoá thân.
import { ChangeDetectionStrategy, Component, Inject, Injector, OnDestroy, OnInit } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable, Subject, forkJoin, of } from 'rxjs';
import { catchError, debounceTime, map, switchMap } from 'rxjs/operators';
import { AbstractControl, ValidationErrors, Validators } from '@angular/forms';
import { formatMoneyVi } from '@core/utils/money.util';
import { notBlank, requiredWithMessage } from '@core/utils/field-validators.util';
import { SharedModule } from '@ui/shared.module';
import { GErrorStateComponent, GSkeletonComponent } from '@ui/states';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import type { RequestIntent } from '../../../shared/request-intent.util';
import { ReservationDetailDTO, ReservationRoomDTO } from '../reservation.model';
import { ReservationAvailabilityDTO, ReservationChangePreviewDTO, ReservationFormContextDTO } from '../reservation.command.model';
import { RESERVATION_PRICE_MODE, RESERVATION_REASON_MAX } from '../reservation.edit.model';
import { buildPartner, buildPriceGroup, buildRoomType, dayOf, intOrNull } from '../reservation.edit.util';
import { partnerQueryOf, sensitiveServerField } from '../reservation.create.util';
import { keptGroups, shortDays } from '../reservation.satellite.util';
import { BAND_FORMAT, ReservationContextBandComponent } from '../context-band/reservation-context-band.component';
import { type BandCell, bandCell, roomBandCell, stayBandCell } from '../reservation.band.util';
import { systemDayText } from '../reservation.detail.util';
import { ReservationService } from '../reservation.service';
import { ReservationWriteBase, ReservationWriteData } from '../reservation.write-base';
import {
  ReservationChoice, ReservationPartnerGroupOption, ReservationPartnerOption, ReservationUnsubscribe, ReloadView, activeOnlyUrl, keepList, partnerChoices, partnerGroupChoices, reloadView, watchControls, withDisabled,
} from '../reservation.ui.util';
import { LoadGate, takeReady } from '../../../shared/stable-load.util';

export type ReservationSensitiveMode = 'priceGroup' | 'partner' | 'roomType';

export interface ReservationSensitiveData extends ReservationWriteData {
  mode: ReservationSensitiveMode;
  reservationId: number;
  room?: ReservationRoomDTO;
}

/** Một dòng của khối «Ảnh hưởng khi lưu» (P3). */
export interface SensitiveImpactLine { icon: string; tone: 'info' | 'warn' | 'error'; text: string }

/** Thao tác ↔ `Mode` của PreviewChange. */
const PREVIEW_MODE: Record<ReservationSensitiveMode, string> = { priceGroup: 'PriceGroup', partner: 'Partner', roomType: 'RoomType' };

@Component({
  selector: 'app-reservation-sensitive-form',
  templateUrl: './reservation-sensitive-form.component.html',
  imports: [SharedModule, GErrorStateComponent, GSkeletonComponent, CtSelectForApiComponent, ReservationContextBandComponent],
  providers: [ReservationService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class ReservationSensitiveFormComponent extends ReservationWriteBase implements OnInit, OnDestroy {
  /** Trạng thái nạp. Gán 'loading' ⇒ bật `loadGate` (khung xương có trễ — chống nháy, features/shared/stable-load.util.ts), gán khác ⇒ tắt. */
  get loadState(): 'loading' | 'ready' | 'failed' { return this.loadStateValue; }
  /** Đặt trạng thái nạp: đi qua LoadGate (stable-load.util) — khung xương chỉ hiện khi chờ quá ~250 ms, tránh chớp khi mở hộp. Tham số: trạng thái mới. Trả về: không. */
  set loadState(value: 'loading' | 'ready' | 'failed') { this.loadStateValue = value; this.loadGate.set(value === 'loading'); }
  private loadStateValue: 'loading' | 'ready' | 'failed' = 'loading';
  /** Đang NẠP LẠI (đã có bản đọc — «Tải lại» / sau lỗi ghi `state`): thân + ô đang sống đứng yên, nút ghi khoá (Nạp mượt #110; khuôn Sửa đơn). Lượt nạp ĐẦU dùng `loadState`. */
  reloading = false;
  /** Cổng chống nháy RIÊNG của lượt nạp lại — không đụng `loadGate` của lượt đầu nên khung xương không quay lại. */
  readonly reloadGate = new LoadGate(() => this.cdr.markForCheck());
  reservation: ReservationDetailDTO | null = null;
  room: ReservationRoomDTO | null = null;
  context: ReservationFormContextDTO | null = null;
  /** Dải ngữ cảnh ở đầu hộp: đứng sẵn từ lúc mở (chưa có bản đọc ⇒ «—»; đổi loại phòng lấy tạm dòng phòng hộp đơn đưa xuống). */
  band: BandCell[] = [];
  /** Nguồn ô đích (nhóm đối tác / loại phòng); mục hiện tại bị khoá (`current`). */
  options: (ReservationChoice & { current?: boolean })[] = [];
  /** Nhóm đối tác đang Sử dụng — ô 1 của «Đổi đối tác» gộp (GỬI đi — dev 2026-12-04; nhóm hiện tại đã Ngừng vẫn có mục để ô không trống). */
  groupOptions: ReservationChoice[] = [];
  /** Tồn theo loại (đổi loại phòng — chỉ hiện ở khối Ảnh hưởng). */
  stocks: ReservationAvailabilityDTO[] = [];
  /** Ô chọn đối tác MỚI: chỉ đối tác đang Sử dụng (chốt 2 A-146), lọc theo nhóm (#84). */
  /** #110 A1 (B-1b): URL TUYỆT ĐỐI của service (ct-select-for-api không tự nối serverAPI). */
  get partnerApiUrl(): string { return activeOnlyUrl(this.service.partnerSearchUrl); }
  partnerInitial$: Observable<ReservationPartnerOption[]> = of([]);
  partnerQuery: Record<string, string> | null = null;
  readonly priceModes = [{ id: RESERVATION_PRICE_MODE.Keep, name: '' }, { id: RESERVATION_PRICE_MODE.Recalculate, name: '' }];
  /** Xem trước của máy chủ (null = chưa có / lỗi đọc). */
  preview: ReservationChangePreviewDTO | null = null;
  /**
   * #110 B3 / B4 / B5 («Nạp mượt» — ví dụ dev «Đổi loại phòng nháy»): tính lại xem trước qua LoadGate — GIỮ khối «Ảnh hưởng khi lưu» + khối chặn cũ (mờ nhẹ) tới khi có kết quả mới,
   * dấu chờ nhỏ ở tiêu đề khối chỉ khi chờ > 250 ms, khoá nút ghi (giữ chữ / độ rộng). Trước: thay CẢ danh sách bằng MỘT dòng «đang tải» rồi vẽ lại ⇒ hộp co giãn.
   */
  readonly previewGate = new LoadGate(() => this.cdr.markForCheck());
  /** Đang chờ máy chủ tính xem trước ảnh hưởng (đọc cổng nạp) — khoá nút ghi. */
  get previewLoading(): boolean { return this.previewGate.pending; }
  /** Bắt đầu / kết thúc chờ xem trước — chuyển cho cổng nạp (trễ hiện 250 ms). */
  set previewLoading(value: boolean) { this.previewGate.set(value); }
  private readonly intent: RequestIntent;
  private readonly preview$ = new Subject<void>();
  private readonly subscriptions: ReservationUnsubscribe[] = [];

  /** Dựng form (ô lọc nhóm, ô đích, cách tính giá, lý do) + bộ giữ mã theo thao tác và đơn / phòng-đơn. */
  constructor(
    dialogRef: MatDialogRef<ReservationSensitiveFormComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: ReservationSensitiveData,
    injector: Injector,
  ) {
    super(injector, dialogRef);
    this.intent = this.newIntent(`${data.mode}:${data.mode === 'roomType' ? data.room?.id : data.reservationId}`);
    this.form = this.fb.group({ partnerGroupId: [null], target: [null], priceMode: [RESERVATION_PRICE_MODE.Keep], reason: [''] });
    // Đối tác ngoài nhóm đã chọn (xem trước của máy chủ) = lỗi CỦA ô Đối tác (validator — UL31); lượt xem trước gọi lại updateValueAndValidity của ô này.
    // Ô Đối tác (ct-select-for-api [fieldControl], lõi 2026-12-05) TỰ hiện lỗi của control ⇒ «bắt buộc» mang câu riêng «Chọn giá trị mới»; chế độ khác là ô chọn của ct-field (dấu * đọc Validators.required).
    const required = data.mode === 'partner' ? requiredWithMessage('reservation.sensitive.err.target') : Validators.required;
    this.form.get('target')!.setValidators([required, (c) => this.sameIssue(c), (c) => (this.stockIssue && this.stockIssue.target === c.value ? { server: this.stockIssue.message } : null), (c) => this.notInGroupIssue(c)]);
    this.form.get('reason')!.setValidators([Validators.required, notBlank, Validators.maxLength(RESERVATION_REASON_MAX)]);   // notBlank: chỉ khoảng trắng = trống (cùng luật máy chủ)
    if (data.mode === 'partner') this.form.get('partnerGroupId')!.setValidators(Validators.required);   // FORM-REQ-DYN: ô 1 Nhóm đối tác bắt buộc (dev 2026-12-04)
  }

  /** Vòng 10 (decisions #95): lỗi máy chủ theo trường (RoomTypeId / PartnerId / PartnerGroupId — vd HET_PHONG của ChangeRoomType) ⇒ trên ô «mới» (`target`). */
  protected override serverFieldName(field: string): string { return sensitiveServerField(field); }

  /** Thiếu phòng của loại MỚI từ xem trước (`stockError` — câu HET_PHONG) gắn với giá trị ô đích lúc xem ⇒ lỗi TRÊN ô Loại phòng mới (không dòng ảnh hưởng). */
  private stockIssue: { target: unknown; message: string } | null = null;

  /** Khởi tạo: nhãn ô theo thao tác, đổi ô đích / cách tính giá ⇒ xem trước; rồi nạp dữ liệu. */
  ngOnInit(): void {
    this.initFormWithDto();
    const label = (name: string, key: string) => { if (this.controlOptions?.[name]) this.controlOptions[name].label = key; };
    label('target', `reservation.sensitive.target.${this.mode}`);
    label('partnerGroupId', 'reservation.sensitive.groupFilter');
    label('priceMode', 'reservation.sensitive.priceMode');
    label('reason', 'reservation.reasonBlock.label');
    this.priceModes[0].name = this.translate.instant('reservation.sensitive.keepPrice');
    this.priceModes[1].name = this.translate.instant('reservation.sensitive.recalcPrice');
    this.band = this.buildBand();
    this.subscriptions.push(watchControls(this.form, {
      target: () => this.preview$.next(), priceMode: () => this.preview$.next(), partnerGroupId: (value) => this.onGroupFilter(value),
    }));
    this.subscriptions.push(this.preview$.pipe(debounceTime(250), switchMap(() => this.fetchPreview())).subscribe((p) => {
      if (this.destroyed) return;
      this.previewLoading = false;
      this.preview = p;
      // decisions #95: loại mới không đủ phòng trống ⇒ lỗi TRÊN ô Loại phòng mới (ô chọn của lõi tự hiện khoá `server`), chặn Lưu như mọi lỗi ô.
      this.stockIssue = this.mode === 'roomType' && p?.stockError ? { target: this.form.get('target')?.value, message: p.stockError } : null;
      this.form.get('target')?.updateValueAndValidity({ emitEvent: false });
      if (this.stockIssue) this.form.get('target')?.markAsTouched();
      this.applyLocks();
      this.cdr.markForCheck();
    }));
    this.load();
  }

  /** Huỷ theo dõi ô / lượt xem trước / cổng nạp lại. */
  ngOnDestroy(): void {
    for (const s of this.subscriptions) s.unsubscribe();
    this.reloadGate.dispose();
  }

  /** Cách vẽ thân khi nạp lại: giữ nội dung cũ, quá 250 ms mới mờ nhẹ (`is-loading` của lõi) — hàm chung `reloadView` của #110 B3 / B4. */
  get bodyView(): ReloadView { return reloadView(this.reloadGate.pending, this.reloadGate.shown, true); }

  /** Đang khoá cả hộp vì điều kiện chặn của máy chủ (để mở lại đúng chiều khi lượt xem trước sau không còn chặn). */
  private blockLocked = false;

  /**
   * Khoá ô theo quyền và điều kiện chặn, CẢ HAI chiều, ở control VÀ ở options (ct-* của lõi mở / khoá control theo `options.disabled` lúc dựng ô và khi options đổi tham chiếu ⇒ `disable()` gọi tay
   * một mình bị lõi mở lại — `withDisabled`: đổi trạng thái ⇒ đối tượng MỚI, giữ nguyên ⇒ cùng đối tượng, ô đang gõ không bị dựng lại). Chặn (`preview.blockCode`) ⇒ khoá cả bốn ô; thiếu quyền
   * ChangePriceGroup ở «Đổi đối tác» ⇒ chỉ ô Nhóm đối tác khoá ở nhóm hiện tại. Gọi sau mỗi lượt nạp và mỗi lượt xem trước.
   */
  private applyLocks(): void {
    const blocked = !!this.preview?.blockCode;
    const groupLocked = this.mode === 'partner' && !this.canChangeGroup;
    if (blocked) {
      this.form.disable({ emitEvent: false });
    } else if (this.blockLocked) {
      this.form.enable({ emitEvent: false });
      if (this.mode === 'partner' && !this.partnerQuery) this.form.get('target')?.disable({ emitEvent: false });   // ô Đối tác khoá tới khi có nhóm (`[disabled]` của ô)
    }
    this.blockLocked = blocked;
    if (!blocked && this.mode === 'partner') {
      if (!this.canChangeGroup) this.form.get('partnerGroupId')?.disable({ emitEvent: false });   // thiếu quyền đổi nhóm ⇒ ô Nhóm khoá ở nhóm hiện tại (dev 2026-12-04)
    }
    for (const name of ['partnerGroupId', 'target', 'priceMode', 'reason']) {
      const options = this.controlOptions?.[name];
      if (options) this.controlOptions[name] = withDisabled(options, blocked || (name === 'partnerGroupId' && groupLocked));
    }
  }

  /** Thao tác nhạy cảm của hộp. */
  get mode(): ReservationSensitiveMode { return this.data.mode; }

  /** Tiêu đề: động từ, KHÔNG «?» (hộp nhập — S7); đối tượng và mã đơn ở dải. Chế độ `priceGroup` (không còn lối vào) giữ tiêu đề kèm mã đơn. */
  get titleText(): string {
    return this.mode === 'priceGroup'
      ? this.translate.instant('reservation.sensitive.title.priceGroup', { ref: this.reservation?.bookingReference ?? '' })
      : this.translate.instant(`reservation.sensitive.titleShort.${this.mode}`);
  }

  /** Chữ badge «Ngày HT» của đầu hộp (ngày hệ thống của ngữ cảnh form — cùng ngày làm ExpectedDate). */
  get systemDay(): string | null {
    return systemDayText(this.context?.systemDate ? String(this.context.systemDate) : null, (i) => this.translate.instant(`reservation.grid.dow.${i}`));
  }

  /**
   * Ô của dải đầu hộp (đối tượng — S7): đổi loại phòng ⇒ Phòng (mã đơn) · Lưu trú của PHÒNG; đổi đối tác / nhóm ⇒ Đối tác hiện tại (nhóm hiện tại) · Lưu trú của ĐƠN (mã đơn).
   */
  private buildBand(): BandCell[] {
    const t = (key: string, p?: Record<string, unknown>): string => this.translate.instant(key, p);
    const r = this.reservation;
    if (this.mode === 'roomType') {
      const room = this.room ?? this.data.room;
      return room ? [roomBandCell(room, [r?.bookingReference], t, 1), stayBandCell(room, BAND_FORMAT, t, 1.2)] : [];
    }
    const day = (value: string | null | undefined): string => (value ? BAND_FORMAT.day(value) : '—');
    return [
      bandCell(t('reservation.sensitive.currentPartner'), r?.partnerName, { sub: r?.partnerGroupName ?? undefined }),
      bandCell(t('reservation.ctx.stay'), r ? `${day(r.arrival)} → ${day(r.departure)}` : null, { sub: r?.bookingReference ?? undefined, flex: 1.3 }),
    ];
  }

  /** Câu hậu quả (S3 — sát R-06-04-16 / -18 / -20 sau #86); đổi loại phòng theo cách tính giá đang chọn. */
  get consequence(): string {
    if (this.mode !== 'roomType') return this.translate.instant(`reservation.sensitive.consequence.${this.mode}`);
    const recalc = Number(this.form.get('priceMode')?.value) === RESERVATION_PRICE_MODE.Recalculate;
    return this.translate.instant(recalc ? 'reservation.sensitive.consequence.roomTypeRecalc' : 'reservation.sensitive.consequence.roomTypeKeep');
  }

  /** Quyền riêng của thao tác (R67 / R73). */
  private get permitted(): boolean {
    const action = this.mode === 'priceGroup' ? 'ChangePriceGroup' : this.mode === 'partner' ? 'ChangePartner' : 'ChangeRoomType';
    return this.hasRole(this.data.roleKey[action]);
  }

  /**
   * Được đổi NHÓM của đơn trong hộp Đổi đối tác gộp (dev 2026-12-04): cần THÊM quyền ChangePriceGroup; thiếu ⇒ ô Nhóm đối tác khoá ở nhóm hiện tại (chỉ đổi đối tác cùng nhóm), máy chủ kiểm lại (NOT_ALLOWED).
   */
  get canChangeGroup(): boolean { return this.hasRole(this.data.roleKey?.ChangePriceGroup); }

  /** Giá trị hiện tại (chặn chọn trùng). */
  get currentId(): number | null {
    if (this.mode === 'priceGroup') return this.reservation?.partnerGroupId ?? null;
    if (this.mode === 'partner') return this.reservation?.partnerId ?? null;
    return this.room?.roomTypeId ?? null;
  }

  /** Khối Ảnh hưởng đang hiện SỐ của máy chủ (đã chọn đích khác hiện tại, không bị chặn, đối tác đúng nhóm) ⇒ ⓘ «ước tính» cạnh tiêu đề. */
  get estimated(): boolean {
    const target = intOrNull(this.form.get('target')?.value);
    return !!this.preview && !this.preview.blockCode && !!target && target !== this.currentId && !(this.mode === 'partner' && !!this.preview.partnerOutsideGroup);
  }

  /** Câu chặn của máy chủ (Checkout / từng ghi công nợ / phòng-đơn không còn Booked) — hiện NGAY khi mở, khoá ô và nút (S5-3, GAP-4). */
  get blockMessage(): string | null { return this.preview?.blockCode ? (this.preview.blockMessage ?? this.translate.instant('reservation.sensitive.failed')) : null; }

  /** Khối «Ảnh hưởng khi lưu» P3 — dựng từ xem trước của máy chủ; chưa chọn ô đích ⇒ câu trung tính (khối luôn có, không nhảy bố cục). */
  get impact(): SensitiveImpactLine[] {
    const t = (key: string, p?: object) => this.translate.instant(key, p);
    const p = this.preview;
    const target = intOrNull(this.form.get('target')?.value);
    if (!p || p.blockCode) return [];
    if (!target || target === this.currentId) return [{ icon: 'touch_app', tone: 'info', text: t(`reservation.sensitive.impact.pick.${this.mode}`) }];
    const fmt = (n: number) => formatMoneyVi(n, { maxDecimals: 0 });   // tiền theo bộ định dạng của LÕI («1.000.000» — không theo LOCALE_ID)
    const lines: SensitiveImpactLine[] = [];
    if (this.mode === 'partner' && p.newPartnerGroupName) {
      lines.push(p.newPartnerGroupId !== p.currentPartnerGroupId
        ? { icon: 'swap_horiz', tone: 'warn', text: t('reservation.sensitive.impact.groupChange', { from: p.currentPartnerGroupName ?? '—', to: p.newPartnerGroupName }) }
        : { icon: 'check_circle', tone: 'info', text: t('reservation.sensitive.impact.groupSame', { name: p.newPartnerGroupName }) });
    }
    if (this.mode === 'partner' && p.partnerOutsideGroup) return [{ icon: 'error', tone: 'error', text: t('reservation.sensitive.err.notInGroup') }];
    if (this.mode === 'priceGroup' && p.partnerOutsideGroup) lines.push({ icon: 'warning', tone: 'warn', text: t('reservation.sensitive.impact.partnerOutside', { name: p.partnerName ?? '' }) });
    if (this.mode === 'roomType') {
      // stockError ⇒ lỗi trên ô Loại phòng mới (stockIssue); stockWarning luôn null từ 2026-12-04 (decisions #95 — không còn «Vượt n phòng»).
      if (p.unassignRoomCode) lines.push({ icon: 'meeting_room', tone: 'warn', text: t('reservation.sensitive.impact.unassign', { room: p.unassignRoomCode, type: this.room?.roomTypeName ?? '' }) });
    }
    const keep = this.mode === 'roomType' && Number(this.form.get('priceMode')?.value) !== RESERVATION_PRICE_MODE.Recalculate;
    if (keep) lines.push({ icon: 'lock', tone: 'info', text: t('reservation.sensitive.impact.keepTotal', { total: fmt(p.oldTotal) }) });
    else if (p.recalculatedNights > 0) {
      lines.push({ icon: 'sync', tone: 'info', text: t('reservation.sensitive.impact.recalc', { n: p.recalculatedNights, rooms: p.affectedRooms, from: fmt(p.oldTotal), to: fmt(p.newTotal) }) });
    } else if (!(this.mode === 'partner' && p.newPartnerGroupId === p.currentPartnerGroupId)) {
      lines.push({ icon: 'sync_disabled', tone: 'info', text: t('reservation.sensitive.impact.noRecalc') });
    }
    if (!keep) {
      for (const g of keptGroups(p.kept, (code) => t('reservation.label.room', { code }))) {
        lines.push({ icon: 'lock', tone: 'info', text: t(`reservation.sensitive.impact.kept.${g.reason}`, { n: g.count, list: g.labels.join(', ') + (g.more ? ` +${g.more}` : '') }) });
      }
      if (p.missingDates.length) lines.push({ icon: 'error', tone: 'error', text: t('reservation.sensitive.impact.missing', { n: p.missingDates.length, days: shortDays(p.missingDates) }) });
    }
    return lines;
  }

  /** Lỗi ô đích: trùng giá trị hiện tại. */
  private sameIssue(control: AbstractControl): ValidationErrors | null {
    const value = intOrNull(control.value);
    return value !== null && value === this.currentId ? { same: { messageKey: 'reservation.sensitive.err.same' } } : null;
  }

  /** Lỗi ô Đối tác: đối tác vừa chọn KHÔNG thuộc nhóm đã chọn (xem trước của máy chủ — partnerNotInGroup); máy chủ chặn PARTNER_NOT_IN_GROUP. */
  private notInGroupIssue(control: AbstractControl): ValidationErrors | null {
    return this.mode === 'partner' && !!this.preview?.partnerOutsideGroup && !!intOrNull(control.value) ? { notInGroup: { messageKey: 'reservation.sensitive.err.notInGroup' } } : null;
  }

  /**
   * Lượt nạp đầu: đơn + ngữ cảnh + (đổi loại phòng) phòng-đơn theo Id + (đổi nhóm / đổi đối tác) nhóm đối tác đang Sử dụng — SONG SONG; đổi loại phòng nối Tồn theo khung
   * ngày của phòng-đơn VỪA đọc trong CÙNG lượt ⇒ hộp vẽ một lần.
   */
  static source(service: ReservationService, data: ReservationSensitiveData, readRoom: (res: unknown) => ReservationRoomDTO | null): Observable<[unknown, unknown, unknown, unknown]> {
    const room$: Observable<unknown> = data.mode === 'roomType' && data.room ? service.room(data.room.id) : of(null);
    const groups$: Observable<unknown> = data.mode !== 'roomType' ? service.partnerGroups('', true) : of(null);
    return forkJoin([service.detail(data.reservationId), service.formContext(), room$, groups$]).pipe(switchMap(([detailRes, contextRes, roomRes, groupsRes]) => {
      if (data.mode !== 'roomType') return of<[unknown, unknown, unknown, unknown]>([detailRes, contextRes, roomRes, groupsRes]);
      const room = readRoom(roomRes);
      if (!room || room.id !== data.room?.id) return of<[unknown, unknown, unknown, unknown]>([detailRes, contextRes, roomRes, null]);
      return service.availability({ from: String(room.checkInTime).slice(0, 10), to: String(room.checkOutTime).slice(0, 10) })
        .pipe(map((stockRes): [unknown, unknown, unknown, unknown] => [detailRes, contextRes, roomRes, stockRes]));
    }));
  }

  /**
   * Nạp đơn MỚI + ngữ cảnh + (đổi loại phòng) phòng-đơn mới nhất theo Id + nguồn ô đích; rồi xem trước (điều kiện chặn khi mở).
   * Lần ĐẦU (chưa có bản đọc): khung xương thay thân. Lần SAU («Tải lại»): GIỮ thân + ô đang sống (ô đích, cách tính giá, lý do), mờ nhẹ khi chờ lâu, khoá nút ghi bằng `reloading` (Nạp mượt #110).
   * Mỗi lượt xoá dải báo cũ; bản đọc chỉ được gán khi cả lượt hợp lệ (lượt lỗi không để lại bản đọc nửa vời làm lượt sau tưởng là «nạp lại»).
   */
  load(): void {
    if (this.hotelChanged) return;   // chốt 1 A-146
    this.topNote = null;             // dải của lần Lưu / nạp trước hết hiệu lực khi nạp lại; lượt này lỗi thì đặt lại
    this.reloadable = false;
    const first = this.reservation === null;
    if (first) {
      this.loadState = 'loading';
    } else {
      this.reloading = true;
      this.reloadGate.start();
    }
    const turn = this.roleContext.currentDepartment;
    const readRoom = (res: unknown): ReservationRoomDTO | null => this.responseAdapter.payload<ReservationRoomDTO>(res as never);
    takeReady(this.data, () => ReservationSensitiveFormComponent.source(this.service, this.data, readRoom)).subscribe({
      next: ([detailRes, contextRes, roomRes, optionsRes]) => {
        if (this.settle(turn)) return;
        const reservation = this.responseAdapter.payload<ReservationDetailDTO>(detailRes as never);
        const context = this.responseAdapter.payload<ReservationFormContextDTO>(contextRes as never);
        const room = this.mode === 'roomType' ? readRoom(roomRes) : null;
        const matched = room && room.id === this.data.room?.id ? room : null;
        if (!reservation || !context || (this.mode === 'roomType' && !matched)) {
          this.failLoad(this.responseAdapter.mutation(detailRes as never).message || this.translate.instant('reservation.sensitive.loadError'));
          this.cdr.markForCheck();
          return;
        }

        this.reservation = reservation;
        this.context = context;
        this.room = matched;
        this.band = this.buildBand();
        this.applyOptions(optionsRes, first);
        this.applyLocks();
        this.previewLoading = true;
        this.preview$.next();
      },
      error: () => {
        if (this.settle(turn)) return;
        this.failLoad(this.translate.instant('reservation.sensitive.loadError'), true);
        this.cdr.markForCheck();
      },
    });
  }

  /** Hết một lượt nạp: tắt cờ nạp lại + cổng chống nháy (hộp đã đóng thì không chạm cổng). Trả về true khi kết quả phải BỎ (hộp đóng / khách sạn đổi — `readStopped`). */
  private settle(turn: unknown): boolean {
    this.reloading = false;
    if (!this.destroyed) this.reloadGate.stop();
    return this.readStopped(turn);
  }

  /**
   * Nạp lỗi. Chưa có bản đọc ⇒ khối lỗi «Thử lại» thay thân (kèm dải báo với câu máy chủ, trừ lỗi mạng `bare`). Đã có bản đọc (nạp lại) ⇒ GIỮ thân + ô đã nhập, chỉ hiện dải báo kèm «Tải lại»
   * — không xoá thân vì một lần nạp lại lỗi.
   */
  private failLoad(text: string, bare = false): void {
    if (this.reservation === null) {
      this.loadState = 'failed';
      if (!bare) this.topNote = { tone: 'error', text };
      return;
    }
    this.topNote = { tone: 'error', text };
    this.reloadable = true;
  }

  /** Đổi ô LỌC nhóm (đổi đối tác): tìm lại đối tác trong nhóm; đối tác đã chọn không thuộc nhóm ⇒ bỏ chọn (như Tạo đơn #84). */
  private onGroupFilter(value: unknown): void {
    const groupId = intOrNull(value);
    this.partnerQuery = partnerQueryOf(groupId);
    this.partnerInitial$ = groupId ? this.service.partners('', true, groupId).pipe(map((res) => partnerChoices(this.responseAdapter.payload<ReservationPartnerOption[]>(res))), catchError(() => of([]))) : of([]);
    this.form.get('target')?.setValue(null);
    this.cdr.markForCheck();
  }

  /** Chọn đối tác MỚI (ô tìm của lõi) ⇒ ghi vào ô đích `target`. */
  onPartnerPicked(value: unknown): void {
    const control = this.form.get('target');
    control?.setValue(value === '' || value === undefined || value === null ? null : Number(value));
    control?.markAsDirty();
    control?.markAsTouched();
  }

  /** Nguồn ô đích (đã nạp cùng lượt): nhóm đối tác đang Sử dụng (mục hiện tại khoá) · loại phòng đang Sử dụng (tên — tồn ở khối Ảnh hưởng, S8); đổi đối tác: ô lọc nhóm mặc định nhóm hiện tại. */
  private applyOptions(optionsRes: unknown, first: boolean): void {
    const rows = this.responseAdapter.payload<any[]>(optionsRes as never) ?? [];
    const before = { stocks: this.stocks, options: this.options, groups: this.groupOptions };   // nạp lại mà nội dung không đổi ⇒ giữ CHÍNH mảng cũ (ô chọn không nhận nguồn mới ⇒ không chớp)
    if (this.mode === 'roomType') {
      // R-06-04-34: chỉ loại cùng kiểu lưu trú / «Không lưu trú» với phòng-đơn (máy chủ chặn lại khi ghi).
      this.stocks = (rows as ReservationAvailabilityDTO[]).filter((s) => !!s.isNonLodging === !!this.room?.isNonLodging);
      this.options = this.stocks.map((s) => ({ id: s.roomTypeId, name: s.roomTypeName ?? String(s.roomTypeId), current: s.roomTypeId === this.room?.roomTypeId }));
    } else {
      this.groupOptions = partnerGroupChoices(rows as ReservationPartnerGroupOption[]);
      this.options = this.groupOptions.map((g) => ({ ...g, current: g.id === this.reservation?.partnerGroupId }));
      if (this.mode === 'partner') {
        // Nhóm hiện tại đã Ngừng ⇒ thêm mục «(Ngừng)» để ô không trống (A-146); thiếu quyền đổi nhóm ⇒ ô khoá ở nhóm hiện tại (dev 2026-12-04) — khoá ở `applyLocks`.
        const current = this.reservation?.partnerGroupId ?? null;
        if (current && !this.groupOptions.some((g) => g.id === current)) this.groupOptions = [...this.groupOptions, { id: current, name: `${this.reservation?.partnerGroupName ?? '#' + current} ${this.translate.instant('reservation.stoppedSuffix')}`.trim(), stopped: true }];
        // Việc ĐẶT LẠI ô (nhóm về nhóm hiện tại, bỏ đối tác đã chọn — onGroupFilter) chỉ ở lượt ĐẦU. Nạp lại GIỮ ô người dùng đã chọn (Nạp mượt #110): nhóm người dùng đã đổi ⇒ giữ; nhóm
        // chưa đổi mà bản đọc mới có nhóm hiện tại KHÁC (đơn vừa bị người khác sửa) ⇒ theo bản đọc mới (bộ lọc đổi ⇒ onGroupFilter bỏ đối tác không còn thuộc nhóm); nhóm không đổi ⇒ không đụng.
        const group = this.form.get('partnerGroupId');
        if (first) {
          group?.setValue(current, { emitEvent: false });
          this.onGroupFilter(current);
        } else if (group && !group.dirty && intOrNull(group.value) !== current) {
          group.setValue(current, { emitEvent: false });
          this.onGroupFilter(current);
        }
      }
    }

    this.stocks = keepList(before.stocks, this.stocks);
    this.options = keepList(before.options, this.options);
    this.groupOptions = keepList(before.groups, this.groupOptions);
    if (first) this.form.markAsUntouched();   // mở hộp KHÔNG có lỗi đỏ (P5); nạp lại giữ cờ đã chạm của ô người dùng đang nhập
    this.loadState = 'ready';
    this.cdr.markForCheck();
  }

  /** Gọi xem trước của máy chủ cho ô đích / cách tính giá đang chọn (không ghi). Lỗi đọc ⇒ null (khối Ảnh hưởng bỏ số liệu). */
  private fetchPreview(): Observable<ReservationChangePreviewDTO | null> {
    if (!this.reservation || this.hotelChanged) return of(null);
    this.previewLoading = true;
    const target = intOrNull(this.form.get('target')?.value);
    const params: Record<string, unknown> = { mode: PREVIEW_MODE[this.mode], reservationId: this.reservation.id };
    if (target && target !== this.currentId) {
      if (this.mode === 'priceGroup') params['partnerGroupId'] = target;
      if (this.mode === 'partner') { params['partnerId'] = target; params['partnerGroupId'] = intOrNull(this.form.getRawValue().partnerGroupId); }
      if (this.mode === 'roomType') params['roomTypeId'] = target;
    }
    if (this.mode === 'roomType') { params['reservationRoomId'] = this.room?.id; params['priceMode'] = Number(this.form.get('priceMode')?.value) || 0; }
    return this.service.previewChange(params).pipe(map((res) => this.responseAdapter.payload<ReservationChangePreviewDTO>(res) ?? null), catchError(() => of(null)));
  }

  /** #110 B2 / B3: khối Ảnh hưởng — chưa chọn ô đích luôn có câu trung tính (có nội dung); đã chọn mà chưa có xem trước ⇒ khung xương đúng chỗ; nạp lại ⇒ giữ nội dung cũ (mờ). */
  get impactView(): ReloadView {
    const target = intOrNull(this.form.get('target')?.value);
    return reloadView(this.previewLoading, this.previewGate.shown, !!this.preview || !target || target === this.currentId);
  }

  /** Vướng nghiệp vụ KHÔNG thuộc ô (khoá ghi) hoặc null — chưa nạp / chưa có ngày hệ thống / đơn chỉ xem / bị chặn. Lỗi ô = validator của ô (UL31). */
  get blockKey(): 'loading' | 'noSystemDate' | 'readOnly' | 'blocked' | null {
    if (this.loadState !== 'ready') return 'loading';
    if (!dayOf(this.context?.systemDate)) return 'noSystemDate';
    if (this.reservation?.readOnly) return 'readOnly';
    if (this.preview?.blockCode) return 'blocked';
    return null;
  }

  /** Ghi NGAY (hộp này chính là hộp xác nhận — Q3); còn lỗi ⇒ lỗi dưới ô + nhảy tới ô lỗi đầu (focusFirstInvalid của lõi); lỗi máy chủ giữ hộp và lý do đã gõ. */
  async save(): Promise<void> {
    const reservation = this.reservation;
    const systemDay = dayOf(this.context?.systemDate);
    if (!reservation || this.busy || this.reloading || this.hotelChanged || !this.permitted) return;   // đang nạp lại ⇒ bản đọc cũ có thể không còn đúng (khoá cả nút và hàm — lessons #27)
    if (this.blockKey !== null) return;
    this.form.get('target')?.updateValueAndValidity({ emitEvent: false });   // xem trước vừa về (ngoài nhóm) ⇒ kiểm lại ô Đối tác lúc bấm
    if (this.form.invalid) { await this.revealFieldErrors(); return; }
    const v = this.form.getRawValue();
    let result;
    if (this.mode === 'roomType') {
      const room = this.room!;
      const draft = buildRoomType(room, v.target, v.priceMode, v.reason, systemDay, '');
      result = await this.write<{ reservationRoomId?: number; warnings?: string[] }>(this.intent, draft, (requestId) => this.service.changeRoomType({ ...draft, requestId }), (saved) => saved?.reservationRoomId === room.id, 'reservation.sensitive.failed');
    } else if (this.mode === 'priceGroup') {
      const draft = buildPriceGroup(reservation, v.target, v.reason, systemDay, '');
      result = await this.write<{ reservationId?: number; warnings?: string[] }>(this.intent, draft, (requestId) => this.service.changePriceGroup({ ...draft, requestId }), (saved) => saved?.reservationId === reservation.id, 'reservation.sensitive.failed');
    } else {
      const draft = buildPartner(reservation, v.target, v.partnerGroupId, v.reason, systemDay, '');
      result = await this.write<{ reservationId?: number; warnings?: string[] }>(this.intent, draft, (requestId) => this.service.changePartner({ ...draft, requestId }), (saved) => saved?.reservationId === reservation.id, 'reservation.sensitive.failed');
    }

    if (!result.done) return;
    this.notifyDone(`reservation.sensitive.done.${this.mode}`, result.saved?.warnings);
    this.data.onChanged?.();
    this.close(true);
  }
}
