using NUnit.Framework;
using Sample.Game.Shop;

namespace Sample.Game.Tests
{
    /// <summary>
    /// The shop shows the store's own price text, adding the currency code only when the store sent digits alone.
    /// </summary>
    public class PriceLabelTests
    {
        [TestCase("1320", "KRW", "1320 KRW")]
        [TestCase("10,890", "KRW", "10,890 KRW")]
        [TestCase("₩1,200", "KRW", "₩1,200")]
        [TestCase("$4.99", "USD", "$4.99")]
        [TestCase("US$0.99", "USD", "US$0.99")]
        [TestCase("1320", "", "1320")]
        [TestCase(null, "KRW", "")]
        public void CurrencyCodeOnlyAfterBareDigits(string priceText, string currencyCode, string expected)
        {
            Assert.AreEqual(expected, ShopPanel.PriceLabel(priceText, currencyCode));
        }
    }
}
