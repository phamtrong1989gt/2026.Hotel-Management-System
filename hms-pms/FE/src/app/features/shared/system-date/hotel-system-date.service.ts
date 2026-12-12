// hotel-system-date.service.ts — «Ngày HT» của khách sạn đang làm việc cho thanh trên cùng (dev 2026-12-11).
// Đọc từ API SẴN CÓ mà vai trò đang chọn được phép gọi: không thêm endpoint, không nới quyền. Request NỀN (lỗi thì ẩn, không toast).
// Nạp lại: đổi quyền, đổi đường dẫn (đổi lọc / trang trên cùng màn thì không), đóng MỖI hộp thoại (đóng ngày / mở lại / sửa ngày nằm trong hộp, hộp cha có thể còn mở), quay lại tab, và mỗi 5 phút (người khác đóng ngày).
// Khai ở `providers` của khung trang — huỷ khung thì ngừng nạp.
import { DestroyRef, Injectable, inject, signal } from '@angular/core';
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
import { roleKeyOf } from '@ui/base/object-history';
import { pickSystemDateSource, systemDayParts, type SystemDayParts } from './system-date.util';

@Injectable()
export class HotelSystemDateService {
  static readonly POLL_MS = 5 * 60_000;

  private readonly http = inject(HttpClient);
  private readonly settings = inject(AppClientSettings);
  private readonly responseAdapter = inject(RESPONSE_ADAPTER);
  private readonly roleContext = inject(RoleContextService);
  private readonly destroyRef = inject(DestroyRef);

  private readonly current = signal<SystemDayParts | null>(null);
  /** null = chưa có / vai trò không được xem ⇒ thanh trên cùng không vẽ. */
  readonly value = this.current.asReadonly();

  private request: Subscription | null = null;

  /** Gắn các dịp nạp lại (đổi quyền, đổi đường dẫn, đóng một hộp thoại, quay lại tab, mỗi 5 phút) rồi nạp lần đầu; huỷ khung thì ngừng và bỏ lượt đang bay. */
  constructor() {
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
      interval(HotelSystemDateService.POLL_MS),
    ).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.reload());
    this.destroyRef.onDestroy(() => this.request?.unsubscribe());
    this.reload();
  }

  /** Nạp lại; giữ ngày đang hiện tới khi có kết quả mới (không nháy). Lượt cũ đang bay bị bỏ. */
  reload(): void {
    if (document.visibilityState !== 'visible') return;
    this.request?.unsubscribe();
    const source = pickSystemDateSource((module) => this.canView(module));
    if (!source) { this.current.set(null); return; }
    const context = new HttpContext().set(BACKGROUND_REQUEST, true).set(DROP_WHILE_LOCKED, true).set(NOT_USER_ACTIVITY, true);
    this.request = this.http
      .get<ApiResponseData<Record<string, unknown>>>(this.settings.settings.serverAPI + source.path, { context })
      .subscribe({
        next: (res) => {
          const data = this.responseAdapter.mutation(res).ok ? this.responseAdapter.payload<Record<string, unknown>>(res) : null;
          this.current.set(systemDayParts(data?.[source.field]));
        },
        error: () => this.current.set(null),
      });
  }

  /** Quyền Index của chức năng ở vai trò đang chọn. Quyền chưa seed (không có khoá) ⇒ không được (khoá rỗng của lõi = luôn được). */
  private canView(module: string): boolean {
    const key = roleKeyOf(this.roleContext, module, 'Index');
    return !!key && CheckRolesDirective.allowed(key, this.roleContext.allowActions);
  }
}
