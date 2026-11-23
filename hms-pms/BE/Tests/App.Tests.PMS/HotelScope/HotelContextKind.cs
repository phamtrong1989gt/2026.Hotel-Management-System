namespace App.Tests.PMS.HotelScope;

/// <summary>Loại DbContext được thử — cả hai CÙNG kế thừa <c>HotelScopedDbContext</c>: context thử, và <c>OperationalContext</c> THẬT của host (<see cref="ProbeOperationalContext"/>).</summary>
public enum HotelContextKind
{
    /// <summary><see cref="HotelScopeTestDbContext"/>.</summary>
    Test,

    /// <summary><see cref="ProbeOperationalContext"/> = <c>OperationalContext</c> thật + entity thử.</summary>
    Operational,
}
