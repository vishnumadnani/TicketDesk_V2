using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using X.PagedList;

namespace TicketDesk.Domain.Model.ViewModel
{
    //public class PagedResult<T>
    //{
    //    public int TotalRecords { get; set; }
    //    public List<T> Items { get; set; } = new();
    //}

    public interface IPagedList<T>
    {
        IReadOnlyList<T> Items { get; }
        int PageNumber { get; }
        int PageSize { get; }
        int TotalCount { get; }
        int TotalPages { get; }
        bool HasPreviousPage { get; }
        bool HasNextPage { get; }
    }

    public class PagedList<T> : IPagedList<T>
    {
        public IReadOnlyList<T> Items { get; }

        public int PageNumber { get; }

        public int PageSize { get; }

        public int TotalCount { get; }

        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);

        public bool HasPreviousPage => PageNumber > 1;

        public bool HasNextPage => PageNumber < TotalPages;

        public PagedList(
            IReadOnlyList<T> items,
            int totalCount,
            int pageNumber,
            int pageSize)
        {
            Items = items;
            TotalCount = totalCount;
            PageNumber = pageNumber;
            PageSize = pageSize;
        }
    }
    public class FilterColumn
    {
        public string ColumnName { get; set; } = string.Empty;
        public string Operator { get; set; } = "=";
        public string ColumnValue { get; set; } = string.Empty;
    }

    public class SortColumn
    {
        public string ColumnName { get; set; } = string.Empty;
        public string SortDirection { get; set; } = "ASC";
    }

    public class TicketSearchRequest
    {
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;

        public List<FilterColumn> FilterColumns { get; set; } = new List<FilterColumn>();
        public List<SortColumn> SortColumns { get; set; } = new List<SortColumn>();

        public string UserId { get; set; }
        public string listName { get; set; }
    }
}
