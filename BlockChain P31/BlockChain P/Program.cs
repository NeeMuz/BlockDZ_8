using BlockChain_P.Models;
using BlockChain_P.Services;
using System.Text.Json;

HashingService hashingService = new HashingService();
BlockChainDisplayService displayService = new BlockChainDisplayService();

string walletsPath = Path.Combine(AppContext.BaseDirectory, "wallets.json");
JsonSerializerOptions walletJson = new JsonSerializerOptions { WriteIndented = true };

Wallet alice;
Wallet bob;
Wallet miner;

if (File.Exists(walletsPath))
{
    SavedWallets? saved = JsonSerializer.Deserialize<SavedWallets>(File.ReadAllText(walletsPath), walletJson);
    if (saved == null || string.IsNullOrEmpty(saved.Alice) || string.IsNullOrEmpty(saved.Bob) || string.IsNullOrEmpty(saved.Miner))
    {
        throw new Exception("Invalid wallets.json");
    }

    alice = Wallet.FromPrivateKey(saved.Alice);
    bob = Wallet.FromPrivateKey(saved.Bob);
    miner = Wallet.FromPrivateKey(saved.Miner);
    Console.WriteLine("Wallets loaded from " + walletsPath);
}
else
{
    alice = new Wallet();
    bob = new Wallet();
    miner = new Wallet();
    SavedWallets created = new SavedWallets
    {
        Alice = alice.ExportPrivateKey(),
        Bob = bob.ExportPrivateKey(),
        Miner = miner.ExportPrivateKey()
    };
    File.WriteAllText(walletsPath, JsonSerializer.Serialize(created, walletJson));
    Console.WriteLine("New wallets saved to " + walletsPath);
}

Console.WriteLine("Alice : " + alice.Address);
Console.WriteLine("Bob   : " + bob.Address);
Console.WriteLine("Miner : " + miner.Address);
Console.WriteLine();
Console.WriteLine("Starting blockchain...");
BlockChainService blockchain = new BlockChainService(hashingService);
Console.WriteLine("Genesis PrevHash: " + blockchain.Chain[0].PrevHash);
Console.WriteLine("Mining reward: " + blockchain.MiningReward);

bool running = true;

while (running)
{
    Console.WriteLine();
    Console.WriteLine("1 - Mine pending");
    Console.WriteLine("2 - Show blockchain");
    Console.WriteLine("3 - Validate chain");
    Console.WriteLine("4 - Show balances");
    Console.WriteLine("5 - Alice -> Bob : 15 (to mempool)");
    Console.WriteLine("6 - Show pending (mempool)");
    Console.WriteLine("7 - Save chain + mempool");
    Console.WriteLine("8 - Load chain + mempool");
    Console.WriteLine("0 - Exit");
    Console.Write("Choice: ");

    string choice = Console.ReadLine() ?? "";

    if (choice == "1")
    {
        string minerAddress = blockchain.GetBalance(alice.Address) > 0 ? miner.Address : alice.Address;
        Console.WriteLine("Miner = " + (minerAddress == alice.Address ? "Alice" : "Miner") + " (reward " + blockchain.MiningReward + ")");
        blockchain.MinePendingTransactions(minerAddress);
        Console.WriteLine("Pending left in mempool: " + blockchain.PendingTransactions.Count);
    }
    else if (choice == "2")
    {
        displayService.ShowBlockChain(blockchain.Chain);
    }
    else if (choice == "3")
    {
        displayService.ShowValidationResult(blockchain.IsValid());
    }
    else if (choice == "4")
    {
        displayService.ShowBalance("Alice", alice.Address, blockchain.GetBalance(alice.Address));
        displayService.ShowBalance("Bob  ", bob.Address, blockchain.GetBalance(bob.Address));
        displayService.ShowBalance("Miner", miner.Address, blockchain.GetBalance(miner.Address));
    }
    else if (choice == "5")
    {
        try
        {
            Transaction tx = new Transaction(alice.Address, bob.Address, 15, 1);
            alice.SignTransaction(tx);
            blockchain.AddTransaction(tx);
            Console.WriteLine("Alice -> Bob : 15 (Fee 1) added to mempool.");
            Console.WriteLine("Pending now: " + blockchain.PendingTransactions.Count);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Rejected: " + ex.Message);
        }
    }
    else if (choice == "6")
    {
        displayService.ShowPending(blockchain.PendingTransactions);
    }
    else if (choice == "7")
    {
        blockchain.SaveChain();
    }
    else if (choice == "8")
    {
        try
        {
            blockchain.LoadChain();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Load failed: " + ex.Message);
        }
    }
    else if (choice == "0")
    {
        blockchain.SaveChain();
        running = false;
    }
    else
    {
        Console.WriteLine("Unknown choice");
    }
}

class SavedWallets
{
    public string Alice { get; set; } = "";
    public string Bob { get; set; } = "";
    public string Miner { get; set; } = "";
}
