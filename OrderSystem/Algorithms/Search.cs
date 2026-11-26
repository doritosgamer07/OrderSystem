using OrderSystem.Models;

namespace OrderSystem.Algorithms
{
    public static class Search
    {
        
        public static int LinearSearch(List<MenuItem> a, string code)
        {
            for (int i = 0; i < a.Count; i++)
            {
                if (a[i].Code == code)
                    return i;
            }
            return -1;
        }

        
        public static int BinarySearch(List<MenuItem> a, string code)
        {
            int low = 0, high = a.Count - 1;

            while (low <= high)
            {
                int mid = low + (high - low) / 2;

                if (a[mid].Code == code)
                    return mid;
                else if (string.CompareOrdinal(a[mid].Code, code) < 0)
                    low = mid + 1;
                else
                    high = mid - 1;
            }
            return -1;
        }
    }
}