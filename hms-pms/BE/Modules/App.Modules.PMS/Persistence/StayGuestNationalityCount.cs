namespace App.Modules.PMS.Persistence;

/// <summary>
/// Một dòng của phép đếm «khách theo quốc tịch» trên hồ sơ khai báo còn hiệu lực (R-07-05-16): <see cref="NationalityId"/> trống = hồ sơ không có quốc tịch.
/// </summary>
/// <param name="NationalityId">Quốc tịch của lõi (<c>adm.Nationality.Id</c>) hoặc trống.</param>
/// <param name="GuestCount">Số khách khác nhau mang quốc tịch đó (mỗi khách chỉ ở MỘT dòng).</param>
public sealed record StayGuestNationalityCount(int? NationalityId, int GuestCount);
