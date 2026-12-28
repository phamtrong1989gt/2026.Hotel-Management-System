// hotel-background-value.ts — khuôn NẠP NỀN của các ô tình trạng ở thanh trên («Ngày HT», ca của tôi — K4-3, A-237 mục 5). Rút từ «Ngày HT» (dev 2026-12-11).
// Đọc API SẴN CÓ mà vai trò đang chọn được phép gọi: không thêm quyền. Request NỀN (lỗi thì ẩn, không toast, không gia hạn phiên); giữ giá trị cũ tới khi có giá trị mới (không nháy).
// Nạp lại: đổi quyền, đổi đường dẫn (đổi lọc / trang trên cùng màn thì không), đóng MỖI hộp thoại (đóng ngày / mở ca nằm trong hộp, hộp cha có thể còn mở), quay lại tab, và mỗi 5 phút (người khác đóng ngày).
// Mở lại ứng dụng (F5): vẽ NGAY giá trị đọc lần trước của đúng người + khách sạn + vai trò rồi mới cập nhật ⇒ các ô bên cạnh không bị đẩy (dev 2026-12-28; `screen-snapshot.util.ts`).
// Lớp con khai ở `providers` của khung trang — huỷ khung thì ngừng nạp.
import { DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpClient, HttpContext } from '@angular/common/http';
import { NavigationEnd, Router } from '@angular/router';
import { MatDialog } from '@angular/material/dialog';
import { Subscription, distinctUntilChanged, filter, fromEvent, interval, map, merge, mergeMap } from 'rxjs';
import { BACKGROUND_REQUEST } from '@core/http/error.interceptor';
import { DROP_WHILE_LOCKED, NOT_USER_ACTIVITY } from '@core/http/jwt.interceptor';
import { RESPONSE_ADAPTER } from '@core/base/response-adapter';
import { ApiResponseData } from '@core/models/app.model';
import { AppClientSettings } from '@core/services/settings.service';
import { RoleContextService } from '@core/services/role-context.service';
import { CheckRolesDirective } from '@core/services/app.check-role';
import { appSessionStorage } from '@core/storage/ns-storage';
import { roleKeyOf } from '@ui/base/object-history';
import { ScreenSnapshot, snapshotOwner } from '../screen-snapshot.util';

/** Một lượt đọc: đường dẫn API và hàm đổi `data` của phản hồi thành giá trị hiện (null ⇒ không vẽ). */
export interface BackgroundSource<T> {
  path: string;
  read: (data: Record<string, unknown> | null | undefined) => T | null;
}

export abstract class HotelBackgroundValue<T> {
  static readonly POLL_MS = 5 * 60_000;

  private readonly http = inject(HttpClient);
  private readonly settings = inject(AppClientSettings);
  private readonly responseAdapter = inject(RESPONSE_ADAPTER);
  protected readonly roleContext = inject(RoleContextService);
  private readonly destroyRef = inject(DestroyRef);

  private readonly current = signal<T | null>(null);
  /** null = chưa có / vai trò không được xem ⇒ thanh trên cùng không vẽ. */
  readonly value = this.current.asReadonly();

  private request: Subscription | null = null;
  private readonly saved: ScreenSnapshot<T | null>;

  /**
   * Gắn các dịp nạp lại rồi nạp lần đầu; huỷ khung thì ngừng và bỏ lượt đang bay. Lớp con KHÔNG giữ trường riêng mà {@link source} cần.
   * @param key khoá lưu giá trị đọc lần trước (sessionStorage)
   */
  constructor(key: string) {
    this.saved = new ScreenSnapshot<T | null>(key, appSessionStorage);
    const router = inject(Router);
    const dialog = inject(MatDialog);
    merge(
      this.roleContext.changed$,
      router.events.pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        map((event) => event.urlAfterRedirects.split(/[?#]/)[0]),
        distinctUntilChanged(),
      ),
      dialog.afterOpened.pipe(mergeMap((ref) => ref.afterClosed())),
      fromEvent(document, 'visibilitychange'),
      interval(HotelBackgroundValue.POLL_MS),
    ).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.reload());
    // Quyền vừa nạp xong (F5): vẽ bản đã lưu cùng lúc với tên khách sạn; việc đọc lại vẫn theo các dịp ở trên.
    this.roleContext.scope$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.restore());
    this.destroyRef.onDestroy(() => this.request?.unsubscribe());
    this.reload();
  }

  /** Nguồn đọc theo quyền của vai trò đang chọn; không được xem ⇒ null. */
  protected abstract source(): BackgroundSource<T> | null;

  /** Nạp lại; giữ giá trị đang hiện (chưa có thì vẽ bản đọc lần trước) tới khi có kết quả mới. Lượt cũ đang bay bị bỏ. */
  reload(): void {
    if (document.visibilityState !== 'visible') return;
    this.request?.unsubscribe();
    const source = this.source();
    if (!source) { this.current.set(null); return; }
    const owner = snapshotOwner(this.roleContext);
    this.restore();
    const show = (value: T | null): void => { this.current.set(value); this.saved.save(owner, value); };
    const context = new HttpContext().set(BACKGROUND_REQUEST, true).set(DROP_WHILE_LOCKED, true).set(NOT_USER_ACTIVITY, true);
    this.request = this.http
      .get<ApiResponseData<Record<string, unknown>>>(this.settings.settings.serverAPI + source.path, { context })
      .subscribe({
        next: (res) => show(source.read(this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<Record<string, unknown>>(res) : null)),
        error: () => show(null),
      });
  }

  /** Chưa có giá trị thì vẽ bản đọc lần trước — chỉ khi vai trò đang chọn được xem. */
  private restore(): void {
    if (this.current() === null && this.source()) this.current.set(this.saved.read(snapshotOwner(this.roleContext)));
  }

  /** Quyền Index của chức năng ở vai trò đang chọn. Quyền chưa seed (không có khoá) ⇒ không được (khoá rỗng của lõi = luôn được). */
  protected canView(module: string): boolean {
    return this.can(module, 'Index');
  }

  /** Quyền `action` của chức năng ở vai trò đang chọn; không có khoá ⇒ không được. */
  protected can(module: string, action: string): boolean {
    const key = roleKeyOf(this.roleContext, module, action);
    return !!key && CheckRolesDirective.allowed(key, this.roleContext.allowActions);
  }
}
