using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace BlockChain_P.Models
{
    public class Block
    {
        public int Index { get; set; }
        public DateTime Timestamp { get; set; }
        public List<Transaction> Transactions { get; set; } = new List<Transaction>();
        public string Hash { get; set; } = "";
        public string PrevHash { get; set; } = "0";
        public int Nonce { get; set; }
        public double MiningDuration { get; set; }
        public int Difficulty { get; set; }

        public Block()
        {
        }

        public Block(int index, DateTime timestamp, List<Transaction> transactions, string prevHash)
        {
            Index = index;
            Timestamp = timestamp;
            Transactions = transactions;
            PrevHash = prevHash;
            Hash = CalculateHash();
        }

        public string CalculateHash()
        {
            string data = "";
            for (int i = 0; i < Transactions.Count; i++)
            {
                Transaction t = Transactions[i];
                data = data + t.From + t.To
                    + t.Amount.ToString(CultureInfo.InvariantCulture)
                    + t.Fee.ToString(CultureInfo.InvariantCulture);
            }

            string input = Index.ToString() + Timestamp.ToString("o") + data + PrevHash + Nonce.ToString();

            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                return BitConverter.ToString(bytes).Replace("-", "").ToLower();
            }
        }

        public void MineBlock(int difficulty)
        {
            Difficulty = difficulty;
            string target = new string('0', difficulty);
            Nonce = 0;
            Hash = CalculateHash();

            Stopwatch sw = Stopwatch.StartNew();

            while (Hash.Substring(0, difficulty) != target)
            {
                Nonce++;
                Hash = CalculateHash();

                if (Nonce % 100000 == 0)
                {
                    Console.Write(".");
                }
            }

            sw.Stop();
            MiningDuration = sw.ElapsedMilliseconds;
            Console.WriteLine();
            Console.WriteLine("Block Mined!!! : " + Hash);
        }
    }
}
