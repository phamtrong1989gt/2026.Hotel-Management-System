namespace App.Tests.PMS;

/// <summary>
/// Collection cho test ĐỔI đồng hồ toàn cục (<c>AppClock.SetInstance</c>): chạy MỘT MÌNH, không song song với test khác. Định nghĩa của lõi nằm ở assembly PTCore.Tests nên
/// xUnit không thấy ở đây — phải khai lại cho assembly này.
/// </summary>
[CollectionDefinition("AppClockGlobal", DisableParallelization = true)]
public sealed class AppClockGlobalCollection
{
}
