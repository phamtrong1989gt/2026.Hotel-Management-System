// range/room-range.component.ts — M3 «Hộp Tạo theo dải» (screens.yaml RoomRangeForm, form-dialog create, dialog-xl; MỘT hộp đổi nội dung theo BA trạng thái, KHÔNG mat-stepper — F-02-05 M3; UI/UX HOÃN: bản cơ bản theo ux/kinds, KHÔNG CSS riêng).
//   1) NHẬP (dev duyệt xếp lại 2026-12-09, đợt «dễ nhập»): nhóm «Vị trí và loại» (Khu vực* · Tầng* phụ thuộc Khu vực · Loại phòng*) + nhóm «Cách đặt mã» (Tiền tố ≤ 40 · Số bắt đầu ≥ 0 · Số lượng 1–1000) + dòng tính tức thì «Mã đầu · mã cuối · số phòng»
//      + nhóm «Tuỳ chọn khác» (Bước nhảy ≥ 1 · Số chữ số 1–20, đều có sẵn 1).
//      Nút «Xem trước» KHÔNG khoá theo lỗi (chuẩn lõi): bấm khi form chưa hợp lệ (`canPreview` = form hợp lệ VÀ `isRangePayloadValid`) ⇒ hiện mọi lỗi dưới ô + nhảy tới ô lỗi đầu (`focusFirstInvalid` của lõi); máy chủ kiểm lại — RANGE_TOO_LARGE «Tối đa 1000 phòng mỗi lần».
//   2) XEM TRƯỚC (PreviewRange — KHÔNG ghi): bảng từng mã Hợp lệ / Bỏ qua (mã đã có — kể cả phòng Ngừng sử dụng — hoặc trùng trong dải) / Chặn (cha sai, mã > 50, Order > 9999) + chip lọc theo kết quả + phân trang 100 dòng ở giao diện (máy chủ trả toàn bộ ≤ 1000 dòng).
//      «Tạo» khoá khi còn dòng Chặn (`canCreate` của máy chủ); «Quay lại» giữ giá trị đã nhập; «Đóng» ở bước này KHÔNG ghi gì.
//   3) KẾT QUẢ (CreateRange — máy chủ KIỂM LẠI, mỗi phòng một giao dịch, phòng lỗi không hoàn lại phòng khác): bảng Đã tạo / Bỏ qua kèm lý do / Lỗi kèm lý do + chip lọc + phân trang 100; «Đóng» ⇒ lớp nền tải lại danh sách.
// Khu vực ĐỔI ⇒ xoá lựa chọn Tầng (decisions #18). Lỗi máy chủ theo trường (vd Số lượng) đặt lên đúng ô qua `placeServerFieldError`; còn lại toast. Cờ bận chặn bấm đôi Xem trước / Tạo.
// ĐỔI KHÁCH SẠN khi hộp đang mở (review Room 2026-12-02, lessons #25): `hotelChanged` khoá «Xem trước» / «Tạo» (cả khi đã gửi: kiểm lại trước lệnh ghi), bỏ Khu vực · Tầng · Loại phòng đang chọn, về bước Nhập, nạp lại hai danh sách.
// ⚠️ ngOnInit KHÔNG `override` (base dialog không khai ngOnInit — noImplicitOverride).

import { NgTemplateOutlet } from '@angular/common';
import { Component, OnInit, Inject, Injector, ChangeDetectionStrategy, ElementRef, inject } from '@angular/core';
import { MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import type { ContextChange } from '@core/services/role-context.service';
import { Validators } from '@angular/forms';
import { BehaviorSubject, Observable, catchError, distinctUntilChanged, firstValueFrom, map, of, shareReplay, switchMap } from 'rxjs';
import { patternWithMessage, rangeWithMessage } from '@core/utils/field-validators.util';
import { placeServerFieldError, serverErrorText } from '@core/utils/server-field-error.util';
import { SharedModule } from '@ui/shared.module';
import { CtSelectForApiComponent } from '@ui/forms/ct-select-for-api/ct-select-for-api.component';
import { BaseDialogModuleComponent } from '@ui/base/base-dialog-module.component';
import { focusFirstInvalid } from '@ui/dialogs/dialog-save-flow/focus-first-invalid';
import {
  ROOM_RANGE_LIMITS, ROOM_RANGE_PAGE_SIZE, ROOM_RANGE_RESULT,
  RoomCommand, RoomDTO, RoomFloorOptionDTO, RoomRangeItemDTO, RoomRangeResultDTO, RoomTypeOptionDTO, RoomZoneOptionDTO,
} from '../room.model';
import { RoomService } from '../room.service';
import { buildRangePayload, filterRangeItems, floorAfterZoneChange, isRangePayloadValid, optionsOf, positiveIntOrNull, rangeCounts, rangePageCount, rangePageOf, rangeResultOf, rangeSpan, roomContextEffect } from '../room.util';
import { RANGE_COLUMNS } from '../bulk/room-bulk.columns';

/** Ba trạng thái của hộp: Nhập → Xem trước → Kết quả (dải chữ «1 Nhập › 2 Xem trước › 3 Kết quả»). */
export type RoomRangeStep = 'input' | 'preview' | 'result';

@Component({
  selector: 'app-room-range',
  templateUrl: './room-range.component.html',
  imports: [SharedModule, NgTemplateOutlet, CtSelectForApiComponent],
  providers: [RoomService],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: true,
})
export class RoomRangeComponent
  extends BaseDialogModuleComponent<RoomDTO, RoomCommand, RoomService>
  implements OnInit {

  override modulePrefix = 'room';

  /** Khung hộp (gốc vùng tìm ô lỗi đầu cho `focusFirstInvalid`). */
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly columns = RANGE_COLUMNS;
  /** Khoá theo dõi dòng của bảng (mặc định của bảng là số thứ tự trong TRANG): số thứ tự dòng của dải. */
  readonly trackItem = (_index: number, row: RoomRangeItemDTO): number => row.index;
  readonly pageSize = ROOM_RANGE_PAGE_SIZE;
  readonly resultKeys = ROOM_RANGE_RESULT;

  /** Ba bước theo thứ tự (cho dải chữ «1 Nhập › 2 Xem trước › 3 Kết quả»). */
  readonly steps: RoomRangeStep[] = ['input', 'preview', 'result'];

  /** Bước hiện tại của hộp. */
  step: RoomRangeStep = 'input';

  /** Đang gọi PreviewRange / CreateRange (chặn bấm đôi + khoá nút). */
  busy = false;

  /** Kết quả máy chủ của bước hiện tại (Xem trước hoặc Kết quả sau Tạo); null ở bước Nhập. */
  result: RoomRangeResultDTO | null = null;

  /** Chip lọc theo kết quả (mã kết quả hoặc null = tất cả) và trang hiện tại (từ 1) của bảng. */
  resultFilter: string | null = null;
  page = 1;

  /** Các dòng ĐÃ lọc / đã cắt trang cho bảng (mảng MỚI mỗi lần đổi — g-simple-table là OnPush) và bộ đếm theo kết quả. */
  pageRows: RoomRangeItemDTO[] = [];
  filteredCount = 0;
  pageCount = 1;
  counts: Record<string, number> = {};

  /** Địa chỉ ô chọn Khu vực / Loại phòng (ct-select-for-api tự gọi tìm, nối `?key=`); ô Tầng dùng `floorApiUrl`. */
  readonly zoneApiUrl: string;
  readonly roomTypeApiUrl: string;

  /** Khu vực / Loại phòng ban đầu của hai ô chọn (đang Sử dụng) — nạp MỘT lần; lỗi nạp ⇒ rỗng. */
  zoneOptions$: Observable<RoomZoneOptionDTO[]> = of([]);
  roomTypeOptions$: Observable<RoomTypeOptionDTO[]> = of([]);

  /** Khu vực đang chọn — nguồn của danh sách Tầng (đổi ⇒ nạp lại tầng của khu vực mới; trống ⇒ rỗng). */
  private readonly zoneId$ = new BehaviorSubject<number | null>(null);
  readonly floorOptions$: Observable<RoomFloorOptionDTO[]> = this.zoneId$.pipe(
    distinctUntilChanged(),
    switchMap((zoneId) => (zoneId === null ? of([] as RoomFloorOptionDTO[]) : this.service.searchFloors(zoneId, '').pipe(
      map((res) => (this.responseAdapter.mutation(res).ok ? optionsOf<RoomFloorOptionDTO>(this.responseAdapter.payload<unknown>(res)) : [])),
      catchError(() => of([] as RoomFloorOptionDTO[])),
    ))),
    shareReplay({ bufferSize: 1, refCount: false }),
  );

  /** Dựng hộp: gắn service + dialogRef vào base và khai form (ô + validator khớp RoomRangeCommand của BE: Khu vực / Tầng / Loại phòng bắt buộc; Số lượng 1–1000; Bước nhảy ≥ 1 mặc định 1; Số chữ số 1–20 mặc định 1). */
  constructor(
    dialogRef: MatDialogRef<RoomRangeComponent>,
    @Inject(MAT_DIALOG_DATA) public override data: { roleKey: any; modulePrefix: string; moduleName: string; dto: null; command: null },
    injector: Injector,
  ) {
    super(injector, RoomService, dialogRef);   // TOKEN lớp service (base tự injector.get) — KHÔNG truyền instance
    this.zoneApiUrl = this.service.zoneSearchUrl;
    this.roomTypeApiUrl = this.service.roomTypeSearchUrl;
    const L = ROOM_RANGE_LIMITS;
    const int = patternWithMessage(/^-?\d+$/, 'room.integerOnly');
    this.form = this.fb.group({
      zoneId: [null, [Validators.required]],                                                                                           // R-02-05-21 · khu vực loại Hotel, đang Sử dụng
      floorId: [null, [Validators.required]],                                                                                          // R-02-05-21 · tầng THUỘC khu vực
      roomTypeId: [null, [Validators.required]],                                                                                       // R-02-05-21 · loại phòng đang Sử dụng
      prefix: ['', [Validators.maxLength(L.prefixMax)]],                                                                               // R-02-05-21 · tiền tố ≤ 40, có thể trống
      startNumber: [null, [Validators.required, rangeWithMessage(L.startMin, L.startMax, 'room.range.startRange'), int]],               // Số bắt đầu ≥ 0
      count: [null, [Validators.required, rangeWithMessage(L.countMin, L.countMax, 'room.range.countRange'), int]],                    // R-02-05-22 · 1–1000
      step: [1, [Validators.required, rangeWithMessage(L.stepMin, L.stepMax, 'room.range.stepRange'), int]],                           // Bước nhảy ≥ 1, mặc định 1
      digits: [1, [Validators.required, rangeWithMessage(L.digitsMin, L.digitsMax, 'room.range.digitsRange'), int]],                   // Số chữ số 1–20, mặc định 1
    });
  }

  /** Khởi tạo hộp: dựng `controlOptions` (nhãn / dấu *) và nạp Khu vực / Loại phòng ban đầu (SearchZones · SearchRoomTypes). Không có bản ghi nên base không gọi GetById. */
  ngOnInit() {
    this.initFormWithDto();
    this.zoneOptions$ = this.loadOptions<RoomZoneOptionDTO>(this.service.searchZones(''));
    this.roomTypeOptions$ = this.loadOptions<RoomTypeOptionDTO>(this.service.searchRoomTypes(''));
  }

  /** Đơn vị của vai trò LÚC MỞ hộp — máy chủ suy khách sạn từ đơn vị (A-83), nên đơn vị đổi = khách sạn đổi. */
  private readonly openedDepartment = this.roleContext.currentDepartment;

  /** Khách sạn đã đổi sau khi mở hộp ⇒ KHÔNG gửi Xem trước / Tạo nữa (ba Id đã chọn thuộc khách sạn cũ); người dùng đóng hộp rồi mở lại. */
  hotelChanged = false;

  /**
   * Ngữ cảnh đổi khi hộp đang mở (`roomContextEffect`): đổi khách sạn ⇒ bật `hotelChanged`, XOÁ Khu vực · Tầng · Loại phòng đang chọn (và danh sách Tầng), về bước Nhập (bảng Xem trước là của khách sạn cũ); cần nạp lại ⇒ nạp lại Khu vực / Loại phòng.
   * Bước Kết quả giữ nguyên (chỉ báo việc đã làm). Tác dụng phụ: GET SearchZones / SearchRoomTypes.
   */
  protected override onContextChanged(change: ContextChange): void {
    const effect = roomContextEffect(change, this.openedDepartment, this.roleContext.currentDepartment);
    if (effect.hotelChanged) {
      this.hotelChanged = true;
      for (const name of ['zoneId', 'floorId', 'roomTypeId']) this.form.get(name)?.setValue(null);
      this.zoneId$.next(null);
      if (this.step === 'preview') this.back();
    }
    if (effect.reloadLookups) {
      this.zoneOptions$ = this.loadOptions<RoomZoneOptionDTO>(this.service.searchZones(''));
      this.roomTypeOptions$ = this.loadOptions<RoomTypeOptionDTO>(this.service.searchRoomTypes(''));
    }
    this.cdr.markForCheck();
  }

  /** Nạp MỘT danh sách rút gọn cho ô chọn: phong bì lỗi / lỗi mạng ⇒ rỗng; chia sẻ kết quả. Tham số: `source` Observable phong bì của API tìm. Trả về: Observable danh sách đã làm sạch. */
  private loadOptions<T extends { id: number; code: string; name: string; displayName: string }>(source: Observable<any>): Observable<T[]> {
    return source.pipe(
      map((res) => (this.responseAdapter.mutation(res).ok ? optionsOf<T>(this.responseAdapter.payload<unknown>(res)) : [])),
      catchError(() => of([] as T[])),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
  }

  // ── BA Ô CHỌN (Khu vực → Tầng · Loại phòng) ──────────────────────────────────

  /** Địa chỉ ô chọn Tầng: kèm `?zoneId=` của khu vực đang chọn (chưa chọn ⇒ không có tham số ⇒ máy chủ trả rỗng). */
  get floorApiUrl(): string {
    return this.service.floorSearchUrl(positiveIntOrNull(this.form.get('zoneId')?.value));
  }

  /** Người dùng chọn / xoá Khu vực: ghi Id vào ô `zoneId`; ĐỔI sang khu vực khác ⇒ XOÁ lựa chọn Tầng (`floorAfterZoneChange`) và nạp lại tầng của khu vực mới. Tham số: `value` giá trị ô chọn phát ra (Id số, '' khi xoá). Tác dụng phụ: GET /SearchFloors (qua `zoneId$`). */
  onZonePicked(value: unknown): void {
    const zone = this.form.get('zoneId');
    const floor = this.form.get('floorId');
    if (!zone || !floor) return;
    const next = positiveIntOrNull(value);
    const keptFloor = floorAfterZoneChange(zone.value, next, floor.value);
    zone.setValue(next);
    zone.markAsDirty();
    zone.markAsTouched();
    if (keptFloor !== positiveIntOrNull(floor.value)) { floor.setValue(keptFloor); floor.markAsDirty(); }
    this.zoneId$.next(next);
    this.cdr.markForCheck();
  }

  /** Người dùng chọn / xoá Tầng hoặc Loại phòng: ghi Id vào ô tương ứng + đánh dấu đã sửa / đã chạm. Tham số: `field` tên ô; `value` giá trị ô chọn phát ra. */
  onPicked(field: 'floorId' | 'roomTypeId', value: unknown): void {
    const ctrl = this.form.get(field);
    if (!ctrl) return;
    ctrl.setValue(positiveIntOrNull(value));
    ctrl.markAsDirty();
    ctrl.markAsTouched();
    this.cdr.markForCheck();
  }

  /** Câu lỗi dưới một ô chọn (`ct-select-for-api` KHÔNG phải CVA): lỗi máy chủ (khoá `server`) hoặc «bắt buộc» sau khi chạm ô; '' khi hợp lệ. Tham số: `name` tên ô trong form. */
  fieldError(name: string): string {
    const ctrl = this.form.get(name);
    const server = serverErrorText(ctrl);
    if (server) return server;
    return ctrl?.touched && ctrl.errors?.['required'] ? this.translate.instant('validate.required') : '';
  }

  // ── BƯỚC 1: NHẬP ────────────────────────────────────────────────────────────

  /** Thân lệnh hiện tại từ giá trị form (Xem trước và Tạo dùng CHUNG một thân). */
  private payload() {
    return buildRangePayload(this.form.getRawValue());
  }

  /** Dòng tính tức thì «Mã đầu P0501 · mã cuối P0514 · 14 phòng»: rỗng khi các số chưa hợp lệ (không đoán). */
  get spanText(): string {
    const span = rangeSpan(this.payload());
    return span ? this.translate.instant('room.range.span', { first: span.first, last: span.last, n: span.count }) : '';
  }

  /** Điều kiện để «Xem trước» ĐI TIẾP: form hợp lệ, thân lệnh trong miền (`isRangePayloadValid`), không đổi khách sạn, không đang gọi máy chủ. KHÔNG dùng để khoá nút (chuẩn lõi — nút chỉ khoá khi `hotelChanged`); chưa đủ ⇒ `preview()` hiện mọi lỗi + nhảy tới ô lỗi đầu. Máy chủ kiểm lại. */
  get canPreview(): boolean {
    return !this.hotelChanged && this.form.valid && isRangePayloadValid(this.payload()) && !this.busy;
  }

  /**
   * Bấm «Xem trước»: POST PreviewRange (KHÔNG ghi). Thành công ⇒ sang bước Xem trước với bảng + chip lọc; phong bì lỗi ⇒ lỗi theo trường đặt lên đúng ô (vd Số lượng — RANGE_TOO_LARGE) hoặc toast, ở lại bước Nhập.
   * Tác dụng phụ: POST /PreviewRange. Cờ bận chặn bấm đôi.
   */
  async preview(): Promise<void> {
    if (this.busy || this.hotelChanged) return;
    if (!this.canPreview) {
      // Nút KHÔNG khoá theo lỗi (chuẩn lõi — form-dialog «Validate chuẩn form», dev 2026-12-09): hiện MỌI lỗi dưới ô + nhảy tới ô lỗi đầu bằng `focusFirstInvalid` của lõi.
      this.form.markAllAsTouched();
      this.cdr.detectChanges();
      await focusFirstInvalid(this.host.nativeElement, { form: this.form, beforeFocus: () => this.cdr.detectChanges() });   // ô chọn chỉ mang `ng-invalid` sau lần vẽ kế ⇒ ép vẽ trước khi tìm
      return;
    }
    this.busy = true;
    try {
      const res = await firstValueFrom(this.service.previewRange(this.payload()));
      if (this.hotelChanged) return;   // khách sạn đổi trong lúc chờ: bảng thuộc khách sạn cũ ⇒ bỏ (hộp đã về bước Nhập, ô chọn đã xoá)
      const m = this.responseAdapter.mutation(res);
      const out = m.ok ? rangeResultOf(this.responseAdapter.payload<unknown>(res)) : null;
      if (out) this.show('preview', out);
      else this.reportFailure(m);
    } catch {
      // lỗi mạng / HTTP: interceptor chung đã báo — ở lại bước Nhập
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }

  /** Bấm «Quay lại» ở bước Xem trước: về bước Nhập, GIỮ giá trị đã nhập. */
  back(): void {
    this.step = 'input';
    this.result = null;
    this.cdr.markForCheck();
  }

  // ── BƯỚC 2: XEM TRƯỚC → TẠO ──────────────────────────────────────────────────

  /** Nút «Tạo N phòng» mở khi máy chủ cho tạo (`canCreate`, không còn dòng Chặn), có ít nhất một dòng Hợp lệ và không đang gọi máy chủ. */
  get canCreate(): boolean {
    return !this.hotelChanged && this.step === 'preview' && this.result?.canCreate === true && (this.counts[ROOM_RANGE_RESULT.Valid] ?? 0) > 0 && !this.busy;
  }

  /** Số phòng Hợp lệ sẽ tạo (hiện trên nút «Tạo N phòng»). */
  get validCount(): number {
    return this.counts[ROOM_RANGE_RESULT.Valid] ?? 0;
  }

  /**
   * Bấm «Tạo N phòng»: POST CreateRange — máy chủ KIỂM LẠI (có dòng Chặn ⇒ không tạo phòng nào; chỉ Bỏ qua ⇒ tạo phần Hợp lệ), mỗi phòng một giao dịch + EV-31 THEM_PHONG. Thành công ⇒ sang bước Kết quả (Đã tạo / Bỏ qua / Lỗi từng mã) + toast tổng kết;
   * phong bì lỗi ⇒ toast / lỗi theo trường, ở lại bước Xem trước. Tác dụng phụ: POST /CreateRange. Cờ bận chặn bấm đôi.
   */
  async create(): Promise<void> {
    if (!this.canCreate) return;
    this.busy = true;
    try {
      const res = await firstValueFrom(this.service.createRange(this.payload()));
      const m = this.responseAdapter.mutation(res);
      const out = m.ok ? rangeResultOf(this.responseAdapter.payload<unknown>(res)) : null;
      if (out) {
        this.show('result', out);
        const created = this.counts[ROOM_RANGE_RESULT.Created] ?? 0;
        this.gSnack.success({ title: this.translate.instant('room.range.created', { n: created }) });
      } else this.reportFailure(m);
    } catch {
      // lỗi mạng / HTTP: interceptor chung đã báo — ở lại bước Xem trước
    } finally {
      this.busy = false;
      this.cdr.markForCheck();
    }
  }

  /** Báo lỗi của phong bì không ok / dữ liệu lạ: đặt lên ô theo `field` nếu có ô; không thì toast câu của máy chủ (hoặc câu «không đọc được»). Tham số: `m` kết quả `mutation` của phong bì. */
  private reportFailure(m: { ok: boolean; message?: string; field?: string | null }): void {
    if (placeServerFieldError(this.form, m.field, m.message)) { this.step = 'input'; return; }
    this.gSnack.warn({ title: m.message || this.translate.instant('base.msg-not-data') });
  }

  // ── BẢNG: LỌC + PHÂN TRANG 100 ───────────────────────────────────────────────

  /** Nạp kết quả vào bảng: đặt bước, bộ đếm, xoá chip lọc, về trang 1. Tham số: `step` bước mới; `out` kết quả máy chủ đã làm sạch. */
  private show(step: RoomRangeStep, out: RoomRangeResultDTO): void {
    this.step = step;
    this.result = out;
    this.counts = rangeCounts(out.items);
    this.resultFilter = null;
    this.page = 1;
    this.refreshRows();
  }

  /** Dựng lại các dòng của trang hiện tại theo chip lọc + số trang (mảng MỚI): kẹp trang trong [1, số trang]. */
  private refreshRows(): void {
    const filtered = filterRangeItems(this.result?.items ?? [], this.resultFilter);
    this.filteredCount = filtered.length;
    this.pageCount = rangePageCount(filtered.length, this.pageSize);
    this.page = Math.min(Math.max(1, this.page), this.pageCount);
    this.pageRows = rangePageOf(filtered, this.page, this.pageSize);
  }

  /** Bấm chip lọc theo kết quả (null = Tất cả): về trang 1 và dựng lại bảng. Tham số: `result` mã kết quả hoặc null. */
  setFilter(result: string | null): void {
    this.resultFilter = result;
    this.page = 1;
    this.refreshRows();
  }

  /** Đổi trang của bảng: kẹp trong [1, số trang] rồi dựng lại bảng. Tham số: `delta` +1 trang sau / −1 trang trước. */
  turnPage(delta: number): void {
    this.page += delta;
    this.refreshRows();
  }

  /** Khoá i18n của nhãn kết quả một dòng: «room.range.result.<MÃ>» (VALID · SKIPPED · BLOCKED · CREATED · FAILED). Tham số: `result` mã kết quả. */
  resultKey(result: string): string {
    return `room.range.result.${result}`;
  }

  /** Các chip lọc của bước hiện tại: Xem trước ⇒ Hợp lệ · Bỏ qua · Chặn; Kết quả ⇒ Đã tạo · Bỏ qua · Lỗi — chỉ chip có dòng (đếm > 0) ngoài chip «Tất cả». */
  get filterKeys(): string[] {
    const keys = this.step === 'result' ? [ROOM_RANGE_RESULT.Created, ROOM_RANGE_RESULT.Skipped, ROOM_RANGE_RESULT.Failed] : [ROOM_RANGE_RESULT.Valid, ROOM_RANGE_RESULT.Skipped, ROOM_RANGE_RESULT.Blocked];
    return keys.filter((k) => (this.counts[k] ?? 0) > 0);
  }
}
