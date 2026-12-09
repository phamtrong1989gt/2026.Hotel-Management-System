using System.Globalization;
using System.Reflection;
using App.Modules.PMS.Application.Command;
using App.Modules.PMS.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Primitives;
using Rig = App.Tests.PMS.Modules.NotificationTemplate.NotificationTemplateServiceRig;

namespace App.Tests.PMS.Modules.NotificationTemplate;

/// <summary>
/// Bind THẬT ô lọc chọn nhiều trên query (A-140 C4; khuôn ComplaintSearchBinderTests): <c>?TriggerCode=1,2</c> và <c>?Channel=0,1</c> đi qua ĐÚNG bộ ghép khai trên thuộc tính của
/// <see cref="NotificationTemplateSearchPagedCommand"/> (đọc <c>[ModelBinder]</c> bằng phản chiếu — bỏ thuộc tính ⇒ test ĐỎ), rồi danh sách đã ghép lọc đúng ở dịch vụ.
/// </summary>
public sealed class NotificationTemplateSearchBinderTests : IDisposable
{
    private readonly Rig _rig = new();

    /// <inheritdoc />
    public void Dispose() => _rig.Dispose();

    /// <summary>«?TriggerCode=1,2» ⇒ [Đặt phòng thành công, Nhắc Check-in]; lọc ở dịch vụ chỉ còn mẫu loại 1 (không có mẫu loại 2), mẫu loại 6 bị loại.</summary>
    [Fact]
    public async Task TriggerCode_1_2_BindThat_LocDung()
    {
        var (booking, _) = await SeedAsync();

        var bound = await BindAsync<ENotificationTriggerCode>(nameof(NotificationTemplateSearchPagedCommand.TriggerCode), "1,2");

        bound.Should().Equal(ENotificationTriggerCode.BookingConfirmed, ENotificationTriggerCode.CheckInReminder);
        (await IdsAsync(new NotificationTemplateSearchPagedCommand { TriggerCode = bound })).Should().Equal(booking);
    }

    /// <summary>«?Channel=0,1» ⇒ [Email, SMS] ⇒ cả hai mẫu; «?Channel=1» ⇒ chỉ mẫu SMS.</summary>
    [Fact]
    public async Task Channel_0_1_BindThat_LocDung()
    {
        var (booking, cancel) = await SeedAsync();

        var both = await BindAsync<ENotificationChannel>(nameof(NotificationTemplateSearchPagedCommand.Channel), "0,1");
        var sms = await BindAsync<ENotificationChannel>(nameof(NotificationTemplateSearchPagedCommand.Channel), "1");

        both.Should().Equal(ENotificationChannel.Email, ENotificationChannel.Sms);
        (await IdsAsync(new NotificationTemplateSearchPagedCommand { Channel = both })).Should().BeEquivalentTo([booking, cancel]);
        (await IdsAsync(new NotificationTemplateSearchPagedCommand { Channel = sms })).Should().Equal(cancel);
    }

    private async Task<(int Booking, int Cancel)> SeedAsync()
    {
        var booking = await _rig.CreateAsync(Rig.Dept1, "TPL_BOOK");
        var sms = Rig.NewTemplate("TPL_CANCEL");
        sms.TriggerCode = ENotificationTriggerCode.ReservationCancelled;
        sms.Channel = ENotificationChannel.Sms;
        sms.Subject = null;
        var created = await _rig.Request(Rig.Dept1).Service.Create(sms);
        created.Status.Should().BeTrue(created.Message);
        return (booking, created.Data!.Id);
    }

    private async Task<List<int>> IdsAsync(NotificationTemplateSearchPagedCommand command)
    {
        var response = await _rig.Request(Rig.Dept1).Service.SearchPagedAsync(command);
        response.Status.Should().BeTrue(response.Message);
        return response.Data!.Select(x => x.Id).ToList();
    }

    /// <summary>Hàm làm gì: ghép giá trị query <paramref name="raw"/> bằng bộ ghép KHAI TRÊN thuộc tính <paramref name="property"/> của lệnh tìm. Trả về: danh sách enum đã ghép. Tác dụng phụ: không.</summary>
    private static async Task<List<T>> BindAsync<T>(string property, string raw)
    {
        var attribute = typeof(NotificationTemplateSearchPagedCommand).GetProperty(property)!.GetCustomAttribute<ModelBinderAttribute>();
        attribute.Should().NotBeNull($"{property} phải khai bộ ghép danh sách — thiếu thì «?{property}=0,1» không vào lệnh tìm");
        var binder = (IModelBinder)Activator.CreateInstance(attribute!.BinderType!)!;
        var query = new QueryCollection(new Dictionary<string, StringValues> { [property] = new StringValues(raw) });
        var context = new DefaultModelBindingContext
        {
            ModelName = property,
            ValueProvider = new QueryStringValueProvider(BindingSource.Query, query, CultureInfo.InvariantCulture),
        };
        await binder.BindModelAsync(context);
        context.Result.IsModelSet.Should().BeTrue();
        return (List<T>)context.Result.Model!;
    }
}
