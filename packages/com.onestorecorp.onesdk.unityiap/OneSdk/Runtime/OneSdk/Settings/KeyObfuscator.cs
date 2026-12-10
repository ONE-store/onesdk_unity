using System;
using System.Text;

namespace OneStoreCorp.Sdk
{
    /// <summary>
    /// Keeps the license key out of plain-text searches on the built player.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The UTF-8 bytes are shuffled with a random permutation and XOR-ed with a random byte, like Unity IAP's Tangle
    /// classes for Google Play. This is tamper resistance against a naive key swap only. It is not encryption and
    /// does not replace server-side validation of purchases.
    /// </para>
    /// <para>
    /// Thread-safe; stateless.
    /// </para>
    /// <para>
    /// Available since 1.0.0.
    /// </para>
    /// </remarks>
    public static class KeyObfuscator
    {
        /// <summary>
        /// Obfuscates a key with a new random permutation and XOR byte on every call.
        /// </summary>
        /// <param name="plain">the key, or <see langword="null"/> or empty for an empty payload</param>
        /// <param name="data">the shuffled, XOR-ed UTF-8 bytes; empty for an empty key</param>
        /// <param name="order">for each byte of <paramref name="data"/>, its index in the plain bytes</param>
        /// <param name="xorKey">the XOR byte, 2 to 255; 0 for an empty key</param>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static void Obfuscate(string plain, out byte[] data, out int[] order, out int xorKey)
        {
            if (string.IsNullOrEmpty(plain))
            {
                data = new byte[0];
                order = new int[0];
                xorKey = 0;
                return;
            }

            var bytes = Encoding.UTF8.GetBytes(plain);
            var random = new Random();
            xorKey = random.Next(2, 256);

            order = new int[bytes.Length];
            for (var i = 0; i < order.Length; i++)
            {
                order[i] = i;
            }

            // Fisher-Yates: order[i] is the index of the plain byte stored at data[i].
            for (var i = order.Length - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                var tmp = order[i];
                order[i] = order[j];
                order[j] = tmp;
            }

            data = new byte[bytes.Length];
            for (var i = 0; i < data.Length; i++)
            {
                data[i] = (byte)(bytes[order[i]] ^ xorKey);
            }
        }

        /// <summary>
        /// Restores a key obfuscated by <see cref="Obfuscate"/>.
        /// </summary>
        /// <param name="data">the obfuscated bytes</param>
        /// <param name="order">the permutation that came with <paramref name="data"/></param>
        /// <param name="xorKey">the XOR byte that came with <paramref name="data"/></param>
        /// <returns>
        /// the key, or <see langword="null"/> when the payload is missing, empty or inconsistent
        /// </returns>
        /// <remarks>
        /// Available since 1.0.0.
        /// </remarks>
        public static string Deobfuscate(byte[] data, int[] order, int xorKey)
        {
            if (data == null || order == null || data.Length == 0 || data.Length != order.Length)
            {
                return null;
            }

            var bytes = new byte[data.Length];
            for (var i = 0; i < data.Length; i++)
            {
                var index = order[i];
                if (index < 0 || index >= bytes.Length)
                {
                    return null;
                }

                bytes[index] = (byte)(data[i] ^ xorKey);
            }

            return Encoding.UTF8.GetString(bytes);
        }
    }
}
