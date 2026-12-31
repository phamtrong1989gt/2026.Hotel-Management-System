// remembered-linked-apps.service.ts — nguồn của nút «Phần mềm» ở thanh trên: trả NGAY danh sách đọc lần trước rồi mới trả danh sách mới (dev 2026-12-28).
// Vì sao: nút chỉ hiện khi biết còn phần mềm khác, nên chờ API thì nút mọc muộn và đẩy cả cụm bên trái («Ngày HT», khách sạn) sang trái. Gọi API, đọc phản hồi vẫn của lõi.
import { Injectable, inject } from '@angular/core';
import { Observable, defer, filter, map, merge, shareReplay, startWith, take, takeUntil, tap } from 'rxjs';
import { LinkedAppsResult } from '@modules/sso-client/linked-apps/linked-apps.model';
import { SsoLinkedAppsService } from '@modules/sso-client/linked-apps/linked-apps.service';
import { RoleContextService } from '@core/services/role-context.service';
import { appSessionStorage } from '@core/storage/ns-storage';
import { ScreenSnapshot } from '../screen-snapshot.util';

@Injectable()
export class RememberedLinkedAppsService extends SsoLinkedAppsService {
  private readonly roleContext = inject(RoleContextService);
  private readonly saved = new ScreenSnapshot<LinkedAppsResult>('snapshot.linked-apps', appSessionStorage);

  /** Danh sách đọc lần trước của đúng tài khoản (nếu có, khi biết tài khoản) rồi danh sách mới. Lỗi API vẫn ra kênh lỗi và xoá bản nhớ. */
  override apps(): Observable<LinkedAppsResult> {
    return defer(() => {
      const fresh = super.apps().pipe(
        tap({ next: (result) => this.remember(result), error: () => this.remember({ unavailable: true, apps: [] }) }),
        shareReplay({ bufferSize: 1, refCount: true }),
      );
      const last = this.roleContext.scope$.pipe(
        startWith(undefined),
        map(() => { const owner = this.owner(); return owner ? this.saved.read(owner) : null; }),
        filter((result): result is LinkedAppsResult => !!result),
        take(1),
        takeUntil(fresh),
      );
      return merge(fresh, last);   // `fresh` trước: `last` xong ngay cũng không làm bỏ rồi gọi lại API
    });
  }

  /** Nhớ danh sách vừa đọc cho lần mở sau; chưa biết tài khoản thì bỏ qua. */
  private remember(result: LinkedAppsResult): void {
    const owner = this.owner();
    if (owner) this.saved.save(owner, result);
  }

  /** Danh sách theo TÀI KHOẢN (mọi vai trò), không theo khách sạn; chưa biết tài khoản ⇒ rỗng. */
  private owner(): string {
    return String(this.roleContext.accountInfo?.id ?? '');
  }
}
