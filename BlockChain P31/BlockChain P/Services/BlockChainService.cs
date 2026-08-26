using BlockChain_P.Models;
using System.Text.Json;

namespace BlockChain_P.Services
{
    public class BlockChainService
    {
        public List<Block> Chain { get; set; }
        public List<Transaction> PendingTransactions { get; set; }

        public int Difficulty { get; set; } = 3;
        public double MiningReward { get; set; } = 50;
        public int MaxMempoolSize { get; set; } = 10;
        public int MaxBlockSize { get; set; } = 5;

        private readonly HashingService hashingService;
        private readonly string filePath;
        private readonly JsonSerializerOptions jsonOptions;

        public BlockChainService(HashingService hashingService)
        {
            this.hashingService = hashingService;
            Chain = new List<Block>();
            PendingTransactions = new List<Transaction>();
            filePath = Path.Combine(AppContext.BaseDirectory, "blockchain-data.json");
            jsonOptions = new JsonSerializerOptions { WriteIndented = true };
            Initialize();
        }

        public void Initialize()
        {
            try
            {
                if (File.Exists(filePath))
                {
                    LoadChain();
                    if (Chain.Count > 0)
                    {
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Saved data could not be loaded: " + ex.Message);
                Console.WriteLine("Creating a new genesis block...");
                Chain = new List<Block>();
                PendingTransactions = new List<Transaction>();
            }

            CreateGenesisBlock();
            SaveChain();
        }

        public double CalculateExpectedReward(int blockIndex)
        {
            if (blockIndex <= 0)
            {
                return 0;
            }

            return MiningReward;
        }

        private void CreateGenesisBlock()
        {
            List<Transaction> genesisTx = new List<Transaction>();
            genesisTx.Add(new Transaction("SYSTEM", "GENESIS", 0));
            Block genesisBlock = new Block(0, DateTime.Now, genesisTx, "0");
            genesisBlock.MineBlock(Difficulty);
            Chain.Add(genesisBlock);
        }

        public double GetBalance(string address)
        {
            double balance = 0;
            foreach (var block in Chain)
            {
                foreach (var transaction in block.Transactions)
                {
                    if (transaction.From == address)
                    {
                        balance -= transaction.Amount + transaction.Fee;
                    }
                    else if (transaction.To == address)
                    {
                        balance += transaction.Amount;
                    }
                }
            }
            return balance;
        }

        public double GetAvailableBalance(string address)
        {
            double balance = GetBalance(address);
            for (int i = 0; i < PendingTransactions.Count; i++)
            {
                Transaction t = PendingTransactions[i];
                if (t.From == address)
                {
                    balance -= t.Amount + t.Fee;
                }
            }
            return balance;
        }

        public void AddTransaction(Transaction transaction)
        {
            if (transaction.IsValid() == false)
            {
                throw new ArgumentException("Transaction signature is not valid.");
            }

            if (transaction.Amount <= 0)
            {
                throw new ArgumentException("Amount must be greater than 0.");
            }

            if (transaction.Fee < 0)
            {
                throw new ArgumentException("Fee cannot be negative.");
            }

            if (transaction.From != "SYSTEM")
            {
                double available = GetAvailableBalance(transaction.From);
                double needed = transaction.Amount + transaction.Fee;
                if (available < needed)
                {
                    throw new ArgumentException("Not enough funds. Available: " + available + ", needed: " + needed);
                }
            }

            if (PendingTransactions.Count >= MaxMempoolSize)
            {
                throw new ArgumentException("Mempool is full.");
            }

            PendingTransactions.Add(transaction);
        }

        public Block MinePendingTransactions(string minerAddress)
        {
            for (int i = PendingTransactions.Count - 1; i >= 0; i--)
            {
                if (PendingTransactions[i].ExpirationDate < DateTime.UtcNow)
                {
                    Transaction expired = PendingTransactions[i];
                    PendingTransactions.RemoveAt(i);
                    Console.WriteLine("Expired transaction cancelled: " + expired.From + " -> " + expired.To + " : " + expired.Amount);
                }
            }

            List<Transaction> blockTx = PendingTransactions
                .OrderByDescending(t => t.Fee)
                .Take(MaxBlockSize)
                .ToList();

            double totalFee = 0;
            for (int i = 0; i < blockTx.Count; i++)
            {
                totalFee += blockTx[i].Fee;
            }

            double expectedReward = CalculateExpectedReward(Chain.Count);
            double minerPayout = expectedReward + totalFee;
            blockTx.Add(new Transaction("SYSTEM", minerAddress, minerPayout));

            Console.WriteLine("Selected " + (blockTx.Count - 1) + " tx(s) for the block.");
            Console.WriteLine("Miner reward: " + expectedReward + " + fees " + totalFee + " = " + minerPayout);

            Block lastBlock = Chain[Chain.Count - 1];
            Block newBlock = new Block(lastBlock.Index + 1, DateTime.Now, blockTx, lastBlock.Hash);
            newBlock.MineBlock(Difficulty);

            if (IsBlockValid(newBlock, lastBlock) == false)
            {
                throw new InvalidOperationException("Mined block is not valid.");
            }

            Chain.Add(newBlock);

            for (int i = 0; i < blockTx.Count; i++)
            {
                if (blockTx[i].From == "SYSTEM")
                {
                    continue;
                }

                PendingTransactions.Remove(blockTx[i]);
            }

            SaveChain();
            return newBlock;
        }

        public bool IsBlockValid(Block newBlock, Block oldBlock)
        {
            if (newBlock.Index != oldBlock.Index + 1)
            {
                return false;
            }

            if (newBlock.PrevHash != oldBlock.Hash)
            {
                return false;
            }

            if (hashingService.ComputeHash(newBlock) != newBlock.Hash)
            {
                return false;
            }

            if (newBlock.Hash.StartsWith(new string('0', newBlock.Difficulty)) == false)
            {
                return false;
            }

            return true;
        }

        public bool IsValid()
        {
            return IsValidChain(Chain);
        }

        public bool IsValidChain(List<Block> chain)
        {
            if (chain == null || chain.Count == 0)
            {
                return false;
            }

            Block genesis = chain[0];
            if (hashingService.ComputeHash(genesis) != genesis.Hash)
            {
                return false;
            }
            if (genesis.PrevHash != "0")
            {
                return false;
            }

            for (int i = 1; i < chain.Count; i++)
            {
                if (IsBlockValid(chain[i], chain[i - 1]) == false)
                {
                    return false;
                }

                Transaction? systemTx = null;
                double totalFee = 0;

                for (int j = 0; j < chain[i].Transactions.Count; j++)
                {
                    Transaction tx = chain[i].Transactions[j];
                    if (tx.From == "SYSTEM")
                    {
                        if (systemTx != null)
                        {
                            return false;
                        }

                        systemTx = tx;
                        continue;
                    }

                    totalFee += tx.Fee;

                    if (tx.IsValid() == false)
                    {
                        return false;
                    }
                }

                if (systemTx == null)
                {
                    return false;
                }

                double expectedReward = CalculateExpectedReward(chain[i].Index);
                if (systemTx.Amount != expectedReward + totalFee)
                {
                    return false;
                }
            }

            return true;
        }

        public void SaveChain()
        {
            BlockchainStorageData data = new BlockchainStorageData
            {
                Chain = Chain,
                PendingTransactions = PendingTransactions
            };

            string json = JsonSerializer.Serialize(data, jsonOptions);
            File.WriteAllText(filePath, json);

            Console.WriteLine("Saved Chain + Mempool to " + filePath);
            Console.WriteLine("Blocks: " + Chain.Count + ", pending: " + PendingTransactions.Count);
        }

        public void LoadChain()
        {
            if (File.Exists(filePath) == false)
            {
                Console.WriteLine("No saved file found: " + filePath);
                return;
            }

            string json = File.ReadAllText(filePath);
            BlockchainStorageData? data = JsonSerializer.Deserialize<BlockchainStorageData>(json, jsonOptions);

            if (data == null || data.Chain == null || data.Chain.Count == 0)
            {
                throw new Exception("Invalid blockchain data in file.");
            }

            if (IsValidChain(data.Chain) == false)
            {
                throw new Exception("Invalid blockchain data in file.");
            }

            Chain = data.Chain;
            PendingTransactions = data.PendingTransactions ?? new List<Transaction>();

            if (Chain.Count > 0)
            {
                Difficulty = Chain[Chain.Count - 1].Difficulty;
            }

            Console.WriteLine("Loaded Chain + Mempool from " + filePath);
            Console.WriteLine("Blocks: " + Chain.Count + ", pending: " + PendingTransactions.Count + ", difficulty: " + Difficulty);
        }
    }
}
