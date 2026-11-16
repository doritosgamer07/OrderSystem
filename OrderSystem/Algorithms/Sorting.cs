using OrderSystem.Models;

namespace OrderSystem.Algorithms
{
    public static class Sorting
    {
        
        public static void SortByCode(List<MenuItem> a)
        {
            for (int i = 1; i < a.Count; i++)
            {
                MenuItem key = a[i];
                int j = i - 1;

                while (j >= 0 && string.CompareOrdinal(a[j].Code, key.Code) > 0)
                {
                    a[j + 1] = a[j];
                    j--;
                }
                a[j + 1] = key;
            }
        }

        
        public static void SortByQuantityDesc(List<BestSellerRow> a)
        {
            for (int i = 1; i < a.Count; i++)
            {
                BestSellerRow key = a[i];
                int j = i - 1;

                while (j >= 0 && a[j].Quantity < key.Quantity)
                {
                    a[j + 1] = a[j];
                    j--;
                }
                a[j + 1] = key;
            }
        }
    }

    public class BestSellerRow
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public int Quantity { get; set; }
        public decimal Revenue { get; set; }
    }
}
