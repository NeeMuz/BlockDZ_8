using System.Globalization;

namespace BlockChain_P.Models
{
    public class Transaction
    {
        public string From { get; set; } = "";
        public string To { get; set; } = "";
        public double Amount { get; set; }
        public double Fee { get; set; }
        public DateTime ExpirationDate { get; set; }
        public string Signature { get; set; } = "";
        public string SenderPublicKey { get; set; } = "";

        public Transaction()
        {
            ExpirationDate = DateTime.UtcNow.AddHours(24);
        }

        public Transaction(string from, string to, double amount, double fee = 0)
        {
            From = from;
            To = to;
            Amount = amount;
            Fee = fee;
            ExpirationDate = DateTime.UtcNow.AddHours(24);
        }

        public string GetDataToSign()
        {
            return From + To
                + Amount.ToString(CultureInfo.InvariantCulture)
                + Fee.ToString(CultureInfo.InvariantCulture);
        }

        public bool IsValid()
        {
            if (From == "SYSTEM")
            {
                return true;
            }

            if (string.IsNullOrEmpty(Signature) || string.IsNullOrEmpty(SenderPublicKey))
            {
                return false;
            }

            if (Wallet.MakeAddress(SenderPublicKey) != From)
            {
                return false;
            }

            return Wallet.Verify(GetDataToSign(), Signature, SenderPublicKey);
        }
    }
}
