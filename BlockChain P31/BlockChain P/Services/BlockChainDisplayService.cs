using BlockChain_P.Models;

namespace BlockChain_P.Services
{
    public class BlockChainDisplayService
    {
        public void ShowBlockChain(List<Block> chain)
        {
            for (int i = 0; i < chain.Count; i++)
            {
                Block block = chain[i];
                Console.WriteLine("Index: " + block.Index);
                Console.WriteLine("Timestamp: " + block.Timestamp);
                Console.WriteLine("Transactions:");
                for (int j = 0; j < block.Transactions.Count; j++)
                {
                    Transaction t = block.Transactions[j];
                    Console.WriteLine("  " + t.From + " -> " + t.To + " : " + t.Amount + " | Fee " + t.Fee);
                    if (string.IsNullOrEmpty(t.Signature) == false)
                    {
                        string shortSign = t.Signature.Length > 24 ? t.Signature.Substring(0, 24) + "..." : t.Signature;
                        Console.WriteLine("    Signature: " + shortSign);
                    }
                }
                Console.WriteLine("Hash: " + block.Hash);
                Console.WriteLine("Nonce: " + block.Nonce);
                Console.WriteLine("Previous Hash: " + block.PrevHash);
                Console.WriteLine("Difficulty: " + block.Difficulty);
                Console.WriteLine("--------------------------------------------------");
            }
        }

        public void ShowPending(List<Transaction> pending)
        {
            if (pending.Count == 0)
            {
                Console.WriteLine("Mempool is empty.");
                return;
            }

            Console.WriteLine("Mempool (" + pending.Count + " pending):");
            for (int i = 0; i < pending.Count; i++)
            {
                Transaction t = pending[i];
                Console.WriteLine((i + 1) + ". " + t.From + " -> " + t.To + " : " + t.Amount + " | Fee " + t.Fee);
            }
        }

        public void ShowBalance(string name, string address, double balance)
        {
            Console.WriteLine(name + " (" + Short(address) + "): " + balance);
        }

        public void ShowValidationResult(bool isValid)
        {
            if (isValid)
            {
                Console.WriteLine("The blockchain is valid.");
            }
            else
            {
                Console.WriteLine("The blockchain is NOT valid.");
            }
        }

        private string Short(string value)
        {
            if (value.Length <= 16)
            {
                return value;
            }
            return value.Substring(0, 16) + "...";
        }
    }
}
