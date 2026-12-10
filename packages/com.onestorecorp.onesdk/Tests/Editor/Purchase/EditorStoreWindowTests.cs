using System;
using System.Linq;
using NUnit.Framework;
using OneStoreCorp.Sdk.Editor;
using OneStoreCorp.Sdk.Purchase;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace OneStoreCorp.Sdk.Tests
{
    public class EditorStoreWindowTests
    {
        OneSdkProducts _catalog;

        [SetUp]
        public void SetUp()
        {
            EditorStoreChoices.Clear();
            _catalog = ScriptableObject.CreateInstance<OneSdkProducts>();
            _catalog.MutableProducts.AddRange(new[]
            {
                new OneSdkProduct { id = "coin_pack", kind = ProductKind.Consumable, oneStoreId = "", googlePlayId = "" },
                new OneSdkProduct { id = "no_ads", kind = ProductKind.NonConsumable, oneStoreId = "", googlePlayId = "" },
                new OneSdkProduct { id = "sub_pass", kind = ProductKind.Subscription, oneStoreId = "", googlePlayId = "" },
            });
        }

        [TearDown]
        public void TearDown()
        {
            EditorStoreChoices.Clear();
            Object.DestroyImmediate(_catalog);
        }

        EditorStoreView View(ProductStore store, bool playing = false) => new EditorStoreView(() => _catalog, store, () => playing);

        [Test]
        public void EveryScenarioHasARowAndEveryPartIsDescribed()
        {
            var scenarios = EditorStoreView.Scenarios.Select(r => r.Scenario).ToList();
            CollectionAssert.Contains(scenarios, null);
            foreach (EditorScenario scenario in Enum.GetValues(typeof(EditorScenario)))
            {
                CollectionAssert.Contains(scenarios, scenario, $"{scenario} needs a row in the window");
            }

            var view = View(ProductStore.OneStore);
            Assert.AreEqual(EditorStoreView.Scenarios.Length, view.Radios.Count);
            Assert.IsTrue(view.Query<Label>(className: OneSdkUI.DescriptionClass).ToList().All(l => !string.IsNullOrWhiteSpace(l.text)));
            Assert.IsTrue(view.Query<OneSdkUI.Setting>().ToList().All(s => !string.IsNullOrWhiteSpace(s.Description)));
            foreach (EditorScreen screen in Enum.GetValues(typeof(EditorScreen)))
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(EditorStoreView.DescribeScreen(screen)));
            }
        }

        [Test]
        public void EveryProductOfTheStoreCanBeOwnedInAWayThatFitsItsType()
        {
            var view = View(ProductStore.OneStore);

            CollectionAssert.AreEquivalent(new[] { "coin_pack", "no_ads", "sub_pass" }, view.OwnershipFields.Keys);
            CollectionAssert.DoesNotContain(EditorStoreView.OwnershipChoices(ProductKind.Consumable), EditorOwnership.Confirmed,
                "a confirmed consumable is consumed and never comes back from a query");
            CollectionAssert.Contains(EditorStoreView.OwnershipChoices(ProductKind.Subscription), EditorOwnership.RenewalCanceled);
            CollectionAssert.DoesNotContain(EditorStoreView.OwnershipChoices(ProductKind.NonConsumable), EditorOwnership.Expired);
            foreach (ProductKind kind in Enum.GetValues(typeof(ProductKind)))
            {
                foreach (var ownership in EditorStoreView.OwnershipChoices(kind))
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(EditorStoreView.DescribeOwnership(kind, ownership)));
                    Assert.IsFalse(string.IsNullOrWhiteSpace(EditorStoreView.OwnershipName(ownership)));
                }
            }
        }

        [Test]
        public void OneStoreScenariosAreOffWhenTheBuildIsForAnotherStore()
        {
            var view = View(ProductStore.GooglePlay);

            for (var i = 0; i < EditorStoreView.Scenarios.Length; i++)
            {
                Assert.AreEqual(!EditorStoreView.Scenarios[i].OneStoreOnly, view.Radios[i].enabledSelf, EditorStoreView.Scenarios[i].Name);
            }
        }

        [Test]
        public void ThePromotedPurchaseSectionIsThereOnlyForTheAppleAppStore()
        {
            Assert.IsNull(View(ProductStore.OneStore).PromotedField);
            Assert.IsNull(View(ProductStore.GooglePlay).PromotedField);

            var apple = View(ProductStore.AppleAppStore);
            CollectionAssert.AreEqual(new[] { "coin_pack", "no_ads", "sub_pass" }, apple.PromotedField.choices);
            Assert.AreEqual("coin_pack", apple.PromotedField.value);
            Assert.IsTrue(apple.Query<Label>(className: OneSdkUI.DescriptionClass).ToList().All(l => !string.IsNullOrWhiteSpace(l.text)));
            Assert.IsTrue(apple.Query<OneSdkUI.Setting>().ToList().All(s => !string.IsNullOrWhiteSpace(s.Description)));
        }

        [Test]
        public void AnEmptyCatalogPointsToTheProductCatalog()
        {
            Object.DestroyImmediate(_catalog);
            _catalog = ScriptableObject.CreateInstance<OneSdkProducts>();

            var view = View(ProductStore.OneStore);

            Assert.IsEmpty(view.OwnershipFields);
            Assert.IsTrue(view.Query<OneSdkUI.StateLine>().ToList().Any(l => l.State == OneSdkUI.State.Warning));
        }

        [Test]
        public void ChoicesMadeBeforePlayAreAppliedWhenPlayStarts()
        {
            EditorStoreChoices.SetScenario(EditorScenario.NeedLogin, EditorScreen.Cancel, false);
            EditorStoreChoices.SetOwnership("coin_pack", EditorOwnership.Unconfirmed, false);
            EditorStoreChoices.SetDelay(1.5f, false);
            Assert.IsNull(EditorStore.State.Next, "nothing reaches the editor store before Play");

            EditorStore.Reset();
            Assert.IsNotNull(EditorStore.PlayStarted, "the window hooks the start of Play");
            EditorStore.PlayStarted();

            Assert.AreEqual(EditorScenario.NeedLogin, EditorStore.State.Next);
            Assert.AreEqual(EditorScreen.Cancel, EditorStore.State.NextScreen);
            Assert.AreEqual(1.5f, EditorStore.Delay);
            CollectionAssert.Contains(EditorStore.State.ToOwn,
                new System.Collections.Generic.KeyValuePair<string, EditorOwnership>("coin_pack", EditorOwnership.Unconfirmed));
        }

        [Test]
        public void ChangesWhilePlayingApplyAtOnce()
        {
            EditorStoreChoices.SetScenario(EditorScenario.UserCanceled, EditorScreen.Succeed, true);
            Assert.AreEqual(EditorScenario.UserCanceled, EditorStore.State.Next);

            EditorStoreChoices.SetScenario(null, EditorScreen.Succeed, true);
            Assert.IsNull(EditorStore.State.Next);

            EditorStoreChoices.SetOwnership("sub_pass", EditorOwnership.Confirmed, true);
            EditorStoreChoices.SetOwnership("sub_pass", null, true);
            Assert.AreEqual(EditorOwnership.Expired, EditorStore.State.ToOwn.Last().Value, "taking a product away ends it in the editor store");
            Assert.IsNull(EditorStoreChoices.OwnershipOf("sub_pass"));

            EditorStoreChoices.SetDelay(2f, true);
            Assert.AreEqual(2f, EditorStore.Delay);
        }

        [Test]
        public void AUsedScenarioGoesBackToNormal()
        {
            EditorStoreChoices.SetScenario(EditorScenario.QueryFails, EditorScreen.Succeed, true);
            Assert.IsFalse(EditorStoreChoices.ForgetUsedScenario(true), "still armed");

            EditorStore.State.Next = null;
            Assert.IsFalse(EditorStoreChoices.ForgetUsedScenario(false), "outside Play nothing is used");
            Assert.IsTrue(EditorStoreChoices.ForgetUsedScenario(true));
            Assert.IsNull(EditorStoreChoices.Scenario);
        }

        [Test]
        public void ResetClearsTheChoicesAndTheEditorStore()
        {
            EditorStoreChoices.SetScenario(EditorScenario.Pending, EditorScreen.Succeed, true);
            EditorStoreChoices.SetOwnership("no_ads", EditorOwnership.Confirmed, true);
            EditorStoreChoices.SetDelay(1f, true);

            EditorStoreChoices.Clear();

            Assert.IsNull(EditorStoreChoices.Scenario);
            Assert.IsNull(EditorStoreChoices.OwnershipOf("no_ads"));
            Assert.AreEqual(0f, EditorStoreChoices.Delay);
            Assert.IsNull(EditorStore.State.Next);
            Assert.IsEmpty(EditorStore.State.ToOwn);
        }
    }
}
