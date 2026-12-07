using Models.CLEM.DataReaders;
using Models.Core;
using System;
using System.Collections.Generic;

namespace Models.CLEM.Interfaces
{
    /// <summary>
    /// Defines a contract for crop data reader components.
    /// </summary>
    public interface IFileCrop : IModel
    {
        /// <summary>
        /// Provides crop data for the specified soil, crop, and date range.
        /// </summary>
        /// <param name="soilID">The soil identifier.</param>
        /// <param name="cropName">The crop name.</param>
        /// <param name="startDate">The start date of the period.</param>
        /// <param name="endDate">The end date of the period.</param>
        /// <returns>A list of <see cref="CropDataType"/> entries for the requested period.</returns>
        List<CropDataType> GetCropDataForEntireRun(string soilID, string cropName,
                                        DateTime startDate, DateTime endDate);

        /// <summary>
        /// Gets or sets the source file name.
        /// </summary>
        string FileName { get; set; }
    }
}
