using Umbraco.Commerce.Portal.Services;

namespace Umbraco.Commerce.Portal.Tests.Services;

public class PortalOrderAccessTests
{
    private static readonly Guid StoreId = Guid.NewGuid();
    private static readonly Guid MemberKey = Guid.NewGuid();
    private const string MemberEmail = "member@example.com";

    [Fact]
    public void IsOrderOfMember_OrderWithTheMembersKeyAsReference_IsAllowed()
        => Assert.True(PortalOrderAccess.IsOrderOfMember(OrderFactory.Create(StoreId, MemberKey.ToString(), null), StoreId, MemberKey, MemberEmail));

    [Fact]
    public void IsOrderOfMember_OrderWithTheMembersEmail_IsAllowedIgnoringCase()
        => Assert.True(PortalOrderAccess.IsOrderOfMember(OrderFactory.Create(StoreId, Guid.NewGuid().ToString(), "Member@Example.com"), StoreId, MemberKey, MemberEmail));

    [Fact]
    public void IsOrderOfMember_OrderWithTheMembersEmailAsReference_IsAllowed()
        => Assert.True(PortalOrderAccess.IsOrderOfMember(OrderFactory.Create(StoreId, MemberEmail, null), StoreId, MemberKey, MemberEmail));

    [Fact]
    public void IsOrderOfMember_AnotherMembersOrder_IsRefused()
        => Assert.False(PortalOrderAccess.IsOrderOfMember(OrderFactory.Create(StoreId, Guid.NewGuid().ToString(), "other@example.com"), StoreId, MemberKey, MemberEmail));

    [Fact]
    public void IsOrderOfMember_OwnOrderInAnotherStore_IsRefused()
        => Assert.False(PortalOrderAccess.IsOrderOfMember(OrderFactory.Create(Guid.NewGuid(), MemberKey.ToString(), MemberEmail), StoreId, MemberKey, MemberEmail));

    [Fact]
    public void IsOrderOfMember_OwnOrderThatIsNotFinalized_IsRefused()
        => Assert.False(PortalOrderAccess.IsOrderOfMember(OrderFactory.Create(StoreId, MemberKey.ToString(), MemberEmail, finalized: false), StoreId, MemberKey, MemberEmail));

    [Fact]
    public void IsOrderOfMember_OrderWithNoCustomerAndMemberWithNoEmail_IsRefused()
        => Assert.False(PortalOrderAccess.IsOrderOfMember(OrderFactory.Create(StoreId, null, null), StoreId, MemberKey, null));
}
