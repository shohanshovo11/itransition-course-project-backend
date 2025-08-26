namespace backend.Services
{
  public interface IInventoryService
  {
    string GenerateCustomId();
  }

  public class InventoryService : IInventoryService
  {
    private readonly Random _random = new Random();

    public string GenerateCustomId()
    {
      int randomNumber = _random.Next(100000, 999999);
      return randomNumber.ToString("D6");
    }
  }
}
