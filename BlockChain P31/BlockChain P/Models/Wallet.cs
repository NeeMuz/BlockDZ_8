using System.Security.Cryptography;
using System.Text;

namespace BlockChain_P.Models
{
    public class Wallet
    {
        private ECDsa privateKey;

        public string PublicKey { get; private set; }
        public string Address { get; private set; }

        public Wallet()
        {
            privateKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            PublicKey = Convert.ToBase64String(privateKey.ExportSubjectPublicKeyInfo());
            Address = MakeAddress(PublicKey);
        }

        private Wallet(ECDsa key)
        {
            privateKey = key;
            PublicKey = Convert.ToBase64String(privateKey.ExportSubjectPublicKeyInfo());
            Address = MakeAddress(PublicKey);
        }

        public string ExportPrivateKey()
        {
            return Convert.ToBase64String(privateKey.ExportECPrivateKey());
        }

        public static Wallet FromPrivateKey(string privateKeyBase64)
        {
            ECDsa key = ECDsa.Create();
            key.ImportECPrivateKey(Convert.FromBase64String(privateKeyBase64), out _);
            return new Wallet(key);
        }

        public static string MakeAddress(string publicKey)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(publicKey));
                return BitConverter.ToString(bytes).Replace("-", "").ToLower().Substring(0, 40);
            }
        }

        public string Sign(string data)
        {
            byte[] dataBytes = Encoding.UTF8.GetBytes(data);
            byte[] signature = privateKey.SignData(dataBytes, HashAlgorithmName.SHA256);
            return Convert.ToBase64String(signature);
        }

        public void SignTransaction(Transaction transaction)
        {
            if (transaction.From != Address)
            {
                throw new Exception("You cannot sign transactions for other wallets.");
            }

            transaction.SenderPublicKey = PublicKey;
            transaction.Signature = Sign(transaction.GetDataToSign());
        }

        public static bool Verify(string data, string signature, string publicKey)
        {
            try
            {
                using (ECDsa ecdsa = ECDsa.Create())
                {
                    ecdsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKey), out _);
                    byte[] dataBytes = Encoding.UTF8.GetBytes(data);
                    byte[] signatureBytes = Convert.FromBase64String(signature);
                    return ecdsa.VerifyData(dataBytes, signatureBytes, HashAlgorithmName.SHA256);
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
