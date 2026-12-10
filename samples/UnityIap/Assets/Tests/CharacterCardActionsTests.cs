using NUnit.Framework;
using Sample.Game.Shop;

/// <summary>
/// Every cell of the preview's button table: a pass state, whether the character is
/// the one in use, and the All Pass, which is no character.
/// </summary>
public class CharacterCardActionsTests
{
    [TestCase(PassState.Owned, false, CardAction.Use, CardAction.None)]
    [TestCase(PassState.Owned, true, CardAction.InUse, CardAction.None)]
    [TestCase(PassState.Subscribed, false, CardAction.Use, CardAction.Manage)]
    [TestCase(PassState.Subscribed, true, CardAction.InUse, CardAction.Manage)]
    [TestCase(PassState.Expiring, false, CardAction.Use, CardAction.Manage)]
    [TestCase(PassState.Expiring, true, CardAction.InUse, CardAction.Manage)]
    [TestCase(PassState.IncludedInAllPass, false, CardAction.Use, CardAction.None)]
    [TestCase(PassState.IncludedInAllPass, true, CardAction.InUse, CardAction.None)]
    [TestCase(PassState.NotSubscribed, false, CardAction.Subscribe, CardAction.None)]
    [TestCase(PassState.Expired, false, CardAction.Resubscribe, CardAction.None)]
    [TestCase(PassState.CheckAgain, false, CardAction.None, CardAction.CheckAgain)]
    [TestCase(PassState.CheckAgain, true, CardAction.None, CardAction.CheckAgain)]
    public void ACharacterPreviewShowsTheButtonsForItsState(PassState state, bool inUse, CardAction primary, CardAction secondary)
    {
        (CardAction Primary, CardAction Secondary) actions = CharacterCardActions.For(state, inUse, isAllPass: false);
        Assert.AreEqual(primary, actions.Primary, "primary");
        Assert.AreEqual(secondary, actions.Secondary, "secondary");
    }

    [TestCase(PassState.NotSubscribed, CardAction.Subscribe, CardAction.None)]
    [TestCase(PassState.Subscribed, CardAction.None, CardAction.Manage)]
    [TestCase(PassState.Expiring, CardAction.None, CardAction.Manage)]
    [TestCase(PassState.Expired, CardAction.Resubscribe, CardAction.None)]
    [TestCase(PassState.CheckAgain, CardAction.None, CardAction.CheckAgain)]
    public void TheAllPassHasNothingToUseOnlyToBuyOrManage(PassState state, CardAction primary, CardAction secondary)
    {
        (CardAction Primary, CardAction Secondary) actions = CharacterCardActions.For(state, inUse: false, isAllPass: true);
        Assert.AreEqual(primary, actions.Primary, "primary");
        Assert.AreEqual(secondary, actions.Secondary, "secondary");
    }
}
