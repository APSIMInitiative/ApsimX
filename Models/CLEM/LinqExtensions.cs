using System;
using System.Collections.Generic;

namespace Models.CLEM
{
    /// <summary>
    /// Represents additional linq extensions.
    /// </summary>
    public static class LinqExtensions
    {
        /// <summary>
        /// Extend linq and allow DistinctBy for unions.
        /// </summary>
        /// <remarks>
        /// Provided by MoreLinQ.
        /// </remarks>
        /// <typeparam name="TSource"></typeparam>
        /// <typeparam name="TKey"></typeparam>
        /// <param name="source">The source.</param>
        /// <param name="keySelector">The keySelector.</param>
        /// <returns>An enumerable sequence that contains distinct elements selected by key.</returns>
        public static IEnumerable<TSource> DistinctBy<TSource, TKey>
         (this IEnumerable<TSource> source, Func<TSource, TKey> keySelector)
        {
            HashSet<TKey> knownKeys = [];
            foreach (TSource element in source)
            {
                if (knownKeys.Add(keySelector(element)))
                {
                    yield return element;
                }
            }
        }

    }

}
