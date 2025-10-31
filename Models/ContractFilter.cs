using System;

namespace QLTN.Models
{
    /// <summary>
    /// Filtering options for contract queries.
    /// </summary>
    public sealed class ContractFilter
    {
        private int page = 1;
        private int pageSize = 10;

        public string SearchTerm { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;

        public int Page
        {
            get => page;
            set => page = Math.Max(1, value);
        }

        public int PageSize
        {
            get => pageSize;
            set => pageSize = Clamp(value, 5, 100);
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }

            if (value > max)
            {
                return max;
            }

            return value;
        }
    }
}
