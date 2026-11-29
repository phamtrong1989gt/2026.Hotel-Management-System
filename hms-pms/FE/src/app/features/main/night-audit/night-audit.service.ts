// night-audit.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/NightAudit' (api.yaml baseRoute api/main/NightAudit).
// Đợt 1 CHỈ ĐỌC (F-11-01): dùng DUY NHẤT `currentDate()`; các hàm CRUD của lớp nền KHÔNG được gọi (BE không có endpoint đó).
// THEO KHÁCH SẠN (H1, A-83): không tham số HotelId — vai trò chưa gắn khách sạn ⇒ 400 HOTEL_NOT_ASSIGNED (interceptor chung toast câu của máy chủ, hộp hiện trạng thái lỗi «Thử lại»).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { NightAuditCurrentDateDTO } from './night-audit.model';

@Injectable()
export class NightAuditService extends BaseCrudService<NightAuditCurrentDateDTO, never> {
  /** Dựng service với địa chỉ gốc của controller NightAudit. */
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/NightAudit');
  }

  /**
   * Ngày hệ thống của khách sạn đang làm việc (GET /CurrentDate, quyền Index). Lệnh ĐỌC nên dùng pipe mặc định (gọi lại an toàn).
   * Trả về: phong bì có `data` là NightAuditCurrentDateDTO (`hasBusinessDate: false` khi khách sạn chưa có dòng).
   */
  currentDate(): Observable<ApiResponseData<NightAuditCurrentDateDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NightAuditCurrentDateDTO>>(this.url + '/CurrentDate'));
  }
}
