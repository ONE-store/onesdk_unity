using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine.Purchasing;

namespace OneStoreCorp.Sdk.Purchase.UnityIap.Tests
{
    // Unity IAP's ProductType, not the ONE SDK one this namespace sits under (that one is Sdk.Purchase.ProductType).
    using ProductType = UnityEngine.Purchasing.ProductType;

    /// <summary>The ONE SDK design's Unity IAP table (PurchaseStatus → PurchaseFailureReason), and the fetch reasons.</summary>
    public class FailureMapperTests
    {
        static readonly PurchaseStatus[] AllStatuses = Enum.GetValues(typeof(PurchaseStatus)).Cast<PurchaseStatus>().ToArray();

        static PurchaseResult Result(PurchaseStatus status, int storeCode = ResultBase.NoStoreCode)
            => new PurchaseResult { Status = status, StoreCode = storeCode, StoreCodeName = "NAME", ErrorCode = "ONESTORE-" + storeCode, Message = "store message" };

        [Test]
        public void EveryStatusMapsWithoutThrowing([ValueSource(nameof(AllStatuses))] PurchaseStatus status)
        {
            var result = Result(status);
            Assert.DoesNotThrow(() => FailureMapper.ToPurchaseFailureReason(result));
            Assert.DoesNotThrow(() => FailureMapper.ToProductFetchFailureReason(result));
            Assert.DoesNotThrow(() => FailureMapper.ToPurchasesFetchFailureReason(result));
            Assert.DoesNotThrow(() => FailureMapper.ToConnectionFailure(result));
        }

        [TestCase(PurchaseStatus.UserCanceled, PurchaseFailureReason.UserCancelled)]
        [TestCase(PurchaseStatus.ItemAlreadyOwned, PurchaseFailureReason.DuplicateTransaction)]
        [TestCase(PurchaseStatus.ItemUnavailable, PurchaseFailureReason.ProductUnavailable)]
        [TestCase(PurchaseStatus.FeatureNotSupported, PurchaseFailureReason.NotSupported)]
        [TestCase(PurchaseStatus.PaymentFailed, PurchaseFailureReason.PaymentDeclined)]
        [TestCase(PurchaseStatus.SignatureInvalid, PurchaseFailureReason.SignatureInvalid)]
        [TestCase(PurchaseStatus.PurchaseInProgress, PurchaseFailureReason.ExistingPurchasePending)]
        [TestCase(PurchaseStatus.ServiceUnavailable, PurchaseFailureReason.PurchasingUnavailable)]
        [TestCase(PurchaseStatus.PurchaseNotAllowed, PurchaseFailureReason.PurchasingUnavailable)]
        [TestCase(PurchaseStatus.StoreActionRequired, PurchaseFailureReason.PurchasingUnavailable)]
        [TestCase(PurchaseStatus.ModuleNotInstalled, PurchaseFailureReason.PurchasingUnavailable)]
        [TestCase(PurchaseStatus.NotInitialized, PurchaseFailureReason.PurchasingUnavailable)]
        [TestCase(PurchaseStatus.ItemNotOwned, PurchaseFailureReason.Unknown)]
        [TestCase(PurchaseStatus.DeveloperError, PurchaseFailureReason.Unknown)]
        [TestCase(PurchaseStatus.Error, PurchaseFailureReason.Unknown)]
        public void PurchaseFailureReasonFollowsTheDesignTable(PurchaseStatus status, PurchaseFailureReason expected)
            => Assert.AreEqual(expected, FailureMapper.ToPurchaseFailureReason(Result(status)));

        [Test]
        public void ASignInRequestMeansNotAuthenticatedForPurchasesAndFetches()
        {
            var signIn = Result(PurchaseStatus.StoreActionRequired, FailureMapper.StoreCodeNeedLogin);
            var update = Result(PurchaseStatus.StoreActionRequired, FailureMapper.StoreCodeNeedUpdate);

            Assert.AreEqual(PurchaseFailureReason.UserNotAuthenticated, FailureMapper.ToPurchaseFailureReason(signIn));
            Assert.AreEqual(PurchaseFailureReason.PurchasingUnavailable, FailureMapper.ToPurchaseFailureReason(update));
            Assert.AreEqual(ProductFetchFailureReason.UserNotAuthenticated, FailureMapper.ToProductFetchFailureReason(signIn));
            Assert.AreEqual(PurchasesFetchFailureReason.UserNotAuthenticated, FailureMapper.ToPurchasesFetchFailureReason(signIn));
            Assert.AreEqual(ProductFetchFailureReason.ProviderUnavailable, FailureMapper.ToProductFetchFailureReason(update));
            Assert.AreEqual(PurchasesFetchFailureReason.PurchasingUnavailable, FailureMapper.ToPurchasesFetchFailureReason(update));
        }

        [Test]
        public void OnlyServiceUnavailableIsRetryable([ValueSource(nameof(AllStatuses))] PurchaseStatus status)
            => Assert.AreEqual(status == PurchaseStatus.ServiceUnavailable, FailureMapper.ToConnectionFailure(Result(status)).isRetryable);

        [Test]
        public void DescriptionKeepsEveryDiagnostic()
        {
            var text = FailureMapper.Describe(Result(PurchaseStatus.StoreActionRequired, 10));

            StringAssert.Contains("StoreActionRequired", text);
            StringAssert.Contains("10 NAME", text);
            StringAssert.Contains("ONESTORE-10", text);
            StringAssert.Contains("store message", text);
            StringAssert.DoesNotContain("-1", FailureMapper.Describe(new PurchaseResult { Status = PurchaseStatus.NotInitialized }),
                "a result ONE SDK answered itself has no store code to show");
        }

        [TestCase(ProductType.Consumable, OneStoreCorp.Sdk.Purchase.ProductType.Inapp)]
        [TestCase(ProductType.NonConsumable, OneStoreCorp.Sdk.Purchase.ProductType.Inapp)]
        [TestCase(ProductType.Subscription, OneStoreCorp.Sdk.Purchase.ProductType.Subs)]
        public void ProductTypeMapping(ProductType unityType, OneStoreCorp.Sdk.Purchase.ProductType expected)
            => Assert.AreEqual(expected, FailureMapper.ToSdkProductType(unityType));

        [Test]
        public void UnknownTypeDoesNotMap() => Assert.IsNull(FailureMapper.ToSdkProductType(ProductType.Unknown));
    }
}
