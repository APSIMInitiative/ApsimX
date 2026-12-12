using Models.CLEM.Extras;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for sort rules used to order items.
    /// </summary>
    public interface ISort
    {
        /// <summary>
        /// Gets a value specifying the direction of sorting to apply.
        /// </summary>
        ListSortDirection SortDirection { get; }

        /// <summary>
        /// An expression defining how the items should be sorted.
        /// </summary>
        /// <typeparam name="T">The type of item to be sorted.</typeparam>
        /// <param name="item">An instance of a sortable item.</param>
        /// <returns>Any object, which will be ordered using the default comparer.</returns>
        object OrderRule<T>(T item);
    }

    /// <summary>
    /// Represents contains extension methods for ISort.
    /// </summary>
    public static class Extensions
    {
        /// <summary>
        /// Sorts a collection based on the given sorting parameters.
        /// </summary>
        /// <param name="source">The items to sort.</param>
        /// <param name="sorts">The parameters to sort by.</param>
        /// <param name="randomiseBeforeSort">
        /// A value specifying whether to enforce a random sort before custom sorts to remove any inherent herd order.
        /// </param>
        /// <returns>An ordered sequence of items based on the specified sort rules.</returns>
        public static IOrderedEnumerable<T> Sort<T>(this IEnumerable<T> source, IEnumerable<ISort> sorts, bool randomiseBeforeSort = false)
        {
            var sorted = source.OrderBy(i => ((randomiseBeforeSort) ? RandomNumberGenerator.Generator.NextDouble() : 1));

            if (!sorts.Any())
                return sorted;

            foreach (ISort sort in sorts)
                sorted = (sort.SortDirection == ListSortDirection.Ascending)
                    ? sorted.ThenBy(sort.OrderRule)
                    : sorted.ThenByDescending(sort.OrderRule);

            return sorted;
        }
    }
}
