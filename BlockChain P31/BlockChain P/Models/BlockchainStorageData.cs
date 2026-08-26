namespace BlockChain_P.Models
{
    public class BlockchainStorageData
    {
        public List<Block> Chain { get; set; } = new List<Block>();
        public List<Transaction> PendingTransactions { get; set; } = new List<Transaction>();
    }
}
