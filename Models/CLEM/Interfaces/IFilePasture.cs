using Models.CLEM.DataReaders;
using System;
using System.Collections.Generic;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for pasture data reader components.
    /// </summary>
    public interface IFilePasture
    {
        /// <summary>
        /// Provides pasture data intervals for the specified query values.
        /// </summary>
        /// <param name="region">The region identifier.</param>
        /// <param name="soil">The soil identifier.</param>
        /// <param name="grassBasalArea">The grass basal area value.</param>
        /// <param name="landCondition">The land condition value.</param>
        /// <param name="stockingRate">The stocking rate value.</param>
        /// <param name="ecolCalculationDate">The date used for the ecol calculation.</param>
        /// <param name="ecolCalculationInterval">The interval used for the ecol calculation.</param>
        /// <returns>A list of <see cref="PastureDataType"/> entries.</returns>
        List<PastureDataType> GetIntervalsPastureData(int region, string soil, double grassBasalArea, double landCondition, double stockingRate,
                                         DateTime ecolCalculationDate, int ecolCalculationInterval);

        /// <summary>
        /// Determines whether matching records exist in the specified table.
        /// </summary>
        /// <param name="table">The table name to query.</param>
        /// <param name="value">The value to match.</param>
        /// <returns>The number of matching records.</returns>
        int RecordsFound(string table, object value);
    }
}
