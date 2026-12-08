namespace OrderSystem.Models
{
    public class BenchmarkRow
    {
        public int Size { get; set; }
        public int Repeats { get; set; }
        public double LinearMs { get; set; }
        public double BinaryMs { get; set; }
    }
}
