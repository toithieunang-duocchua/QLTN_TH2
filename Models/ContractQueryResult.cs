using System;
using System.Collections.Generic;

namespace QLTN.Models
{
    /// <summary>
    /// Represents a paginated result for contract queries.
    /// </summary>
    public sealed class ContractQueryResult
    {
        public ContractQueryResult(IReadOnlyList<Contract> items, int totalCount, int page, int pageSize)
        {
            Items = items ?? Array.Empty<Contract>();
            TotalCount = Math.Max(0, totalCount);
            Page = Math.Max(1, page);
            PageSize = Clamp(pageSize, 1, 100);
        }

        public IReadOnlyList<Contract> Items { get; }
        public int TotalCount { get; }
        public int Page { get; }
        public int PageSize { get; }

        public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
        public bool HasPrevious => Page > 1;
        public bool HasNext => Page < TotalPages;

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
