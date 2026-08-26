using BlockChain_P.Models;
using System.Text;

namespace BlockChain_P.Services
{
    public class HashingService
    {
        public string ComputeHash(Block block)
        {
            return block.CalculateHash();
        }

        public string ComputeHash(string input)
        {
            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(input);
                byte[] hashBytes = sha256.ComputeHash(bytes);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }
        }
    }
}
