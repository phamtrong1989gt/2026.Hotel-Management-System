// customer.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/Customer' (api.yaml; controller = tên module).
// Lớp nền cho sẵn searchPaged · getById · edit · delete · exportRequest · importTemplate · importExcel; module CHỈ override `create` (BE đặt tên action `CreateCustomer`) và thêm endpoint màn thực sự gọi.
// THEO KHÁCH SẠN (H1, A-83): khách sạn GHI do máy chủ suy từ vai trò; `hotelId` chỉ là khách sạn đang XEM / để đối chiếu. Dữ liệu cá nhân đi trong THÂN yêu cầu (FindDuplicates là POST).
// Hai lời gọi sang module Partner (SearchGroups, FindDuplicates) chỉ để dựng hộp «Tạo đối tác từ khách» (screens.yaml M5) — lệnh ghi vẫn là Customer/CreatePartner (một nơi giữ luật — dev chốt 5).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, of } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import type { StatusCountRow } from '@ui/status-chips';
import {
  CustomerCommand, CustomerConsentSheet, CustomerCreatedPartner, CustomerDTO, CustomerDuplicate, CustomerGuestClassOption, CustomerHotelOption, CustomerPartnerDuplicate, CustomerPartnerGroupOption, CustomerReferenceCountDTO,
} from './customer.model';
import type { CustomerDuplicateQuery, CustomerPartnerPayload } from './customer.util';

/** Ô có thể mang số giấy tờ: không được đi cùng bộ lọc nâng cao, vì bộ lọc đó nằm trên địa chỉ (A-243). */
const carriesCard = (sent: Record<string, unknown>): boolean => !!sent['cardKeyword'] || !!sent['keyword'];

/** Phản hồi «từ chối bộ lọc» dựng tại chỗ — KHÔNG gọi máy chủ; màn hiện câu ở vùng rỗng của lưới (`showSearchRejection`). */
const ADVANCED_WITH_CARD: Partial<ApiResponseData<unknown>> = { status: false, message: 'customer.advancedWithCard' };

@Injectable()
export class CustomerService extends BaseCrudService<CustomerDTO, CustomerCommand> {
  /** Gốc API của module Partner (chỉ dùng cho ô chọn nhóm và cảnh báo trùng của hộp tạo đối tác). */
  private readonly partnerUrl: string;

  /** Dựng gốc API khách (lớp nền) và gốc API đối tác từ `serverAPI`; không gọi mạng. */
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Customer');
    this.partnerUrl = appClientSettings.settings.serverAPI + '/api/main/Partner';
  }

  /** URL của ô chọn Nhân viên chăm sóc trong hộp khách (control tự gọi `?key=` khi gõ từ 2 ký tự). */
  get careStaffSearchUrl(): string {
    return `${this.url}/SearchCareStaff`;
  }

  /** URL của ô chọn Nhóm nguồn khách trong hộp tạo đối tác (`?key=`). */
  get partnerGroupSearchUrl(): string {
    return `${this.partnerUrl}/SearchGroups`;
  }

  /** Thêm khách (POST /CreateCustomer, quyền Create — key K68). Ghi ⇒ không tự thử lại. */
  override create(command: CustomerCommand): Observable<ApiResponseData<CustomerDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<CustomerDTO>>(`${this.url}/CreateCustomer`, command));
  }

  /** Khách sạn của ô lọc (GET /SearchHotels?key=, quyền Index): phần tử `isCurrent` = khách sạn của vai trò. */
  searchHotels(key = ''): Observable<ApiResponseData<CustomerHotelOption[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<CustomerHotelOption[]>>(`${this.url}/SearchHotels`, this.appCommon.getHeaders({ key })));
  }

  /**
   * Danh sách khách (quyền Index — A-243): bộ lọc mang họ tên / điện thoại / số giấy tờ nên đi trong THÂN lệnh (POST /SearchPaged), không nằm trên địa chỉ.
   * Riêng khi có «Bộ lọc nâng cao» (`filter`) phải dùng GET /AdvancedSearchPaged vì lõi chỉ nhận bộ lọc đó ở lệnh GET. Chỉ đọc ⇒ pipe mặc định.
   */
  override searchPaged(params: any): Observable<ApiResponseData<CustomerDTO[]>> {
    const sent = this.appCommon.cleanOject(params);
    if (!sent.filter) return this.applyDefaultPipe(this.http.post<ApiResponseData<CustomerDTO[]>>(`${this.url}/SearchPaged`, sent));
    if (carriesCard(sent)) return of(ADVANCED_WITH_CARD as ApiResponseData<CustomerDTO[]>);
    return this.applyDefaultPipe(this.http.get<ApiResponseData<CustomerDTO[]>>(`${this.url}/AdvancedSearchPaged`, this.appCommon.getHeaders(sent)));
  }

  /** Số khách theo hạng cho hàng chip (POST /Count, có bộ lọc nâng cao ⇒ GET /AdvancedCount; quyền Index): cùng tham số lọc với SearchPaged, máy chủ bỏ qua hạng đang chọn. */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    const sent = this.appCommon.cleanOject(params);
    if (!sent.filter) return this.applyDefaultPipe(this.http.post<ApiResponseData<StatusCountRow[]>>(`${this.url}/Count`, sent));
    if (carriesCard(sent)) return of(ADVANCED_WITH_CARD as ApiResponseData<StatusCountRow[]>);
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(`${this.url}/AdvancedCount`, this.appCommon.getHeaders(sent)));
  }

  /** Hạng khách của ô chọn / ô lọc (GET /SearchGuestClasses?hotelId=, quyền Index; danh mục theo khách sạn — A-97). `hotelId` null = khách sạn của vai trò; khác ⇒ đọc chéo chỉ đọc (R-03-03-16). */
  searchGuestClasses(hotelId: number | null = null): Observable<ApiResponseData<CustomerGuestClassOption[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<CustomerGuestClassOption[]>>(`${this.url}/SearchGuestClasses`, this.appCommon.getHeaders(hotelId === null ? {} : { hotelId })));
  }

  /** Khách có thể trùng (POST /FindDuplicates, quyền Index; R-03-03-24…26/31). Chỉ đọc, POST để số giấy tờ / điện thoại không nằm trên URL. */
  findDuplicates(query: CustomerDuplicateQuery): Observable<ApiResponseData<CustomerDuplicate[]>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<CustomerDuplicate[]>>(`${this.url}/FindDuplicates`, query));
  }

  /** Đếm bản ghi đang tham chiếu khách (GET /CountReferences/{id}, quyền Index) trước hộp xác nhận xoá (R-03-03-36). */
  countReferences(id: number): Observable<ApiResponseData<CustomerReferenceCountDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<CustomerReferenceCountDTO[]>>(`${this.url}/CountReferences/${id}`));
  }

  /** Dòng đồng ý mới nhất của khách (GET /GetConsents/{customerId}, quyền Index; F-03-04). */
  getConsents(customerId: number): Observable<ApiResponseData<CustomerConsentSheet>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<CustomerConsentSheet>>(`${this.url}/GetConsents/${customerId}`));
  }

  /** Lưu các công tắc ĐÃ ĐỔI (PUT /SaveConsents, quyền Edit; R-03-04-14). */
  saveConsents(command: { customerId: number; hotelId: number | null; channels: Array<{ channel: number; isAllowed: boolean }> }): Observable<ApiResponseData<CustomerConsentSheet>> {
    return this.applyMutationPipe(this.http.put<ApiResponseData<CustomerConsentSheet>>(`${this.url}/SaveConsents`, command));
  }

  /** Tạo đối tác từ khách (POST /CreatePartner, quyền Partner/Edit; R-03-03-55/56). */
  createPartner(command: CustomerPartnerPayload): Observable<ApiResponseData<CustomerCreatedPartner>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<CustomerCreatedPartner>>(`${this.url}/CreatePartner`, command));
  }

  /** Nhóm nguồn khách đang Sử dụng của khách sạn của vai trò (GET Partner/SearchGroups?key=). */
  searchPartnerGroups(key = ''): Observable<ApiResponseData<CustomerPartnerGroupOption[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<CustomerPartnerGroupOption[]>>(`${this.partnerUrl}/SearchGroups`, this.appCommon.getHeaders({ key })));
  }

  /** Đối tác trùng mềm theo tên / MST / điện thoại (POST Partner/FindDuplicates) cho hộp cảnh báo đối tác. */
  findPartnerDuplicates(query: { name: string; taxCode?: string | null; phone?: string | null }): Observable<ApiResponseData<CustomerPartnerDuplicate[]>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<CustomerPartnerDuplicate[]>>(`${this.partnerUrl}/FindDuplicates`, query));
  }
}
