using System;
using System.Collections.Generic;
using Models.CLEM.Interfaces;

namespace Models.CLEM.Resources
{
    /// <summary>
    /// Represents list of attributes provided for an individual.
    /// </summary>
    [Serializable]
    public class IndividualAttributeList
    {
        /// <summary>The dictionary of individual attributes by name and value.</summary>
        private Dictionary<string, IIndividualAttribute> attributes = null;

        /// <summary>
        /// Gets the dictionary of available attributes for the individual.
        /// </summary>
        /// <returns>The available attributes.</returns>
        public Dictionary<string, IIndividualAttribute> Items
        {
            get
            {
                attributes ??= [];
                return attributes;
            }
        }

        /// <summary>
        /// Gets a value indicating whether the individual has any attributes.
        /// </summary>
        /// <returns>True if the individual has attributes, otherwise false.</returns>
        public bool AttributesPresent
        {
            get { return (attributes != null); }
        }

        /// <summary>
        /// Provides a check of whether the selected attribute exists on this individual.
        /// </summary>
        /// <param name="tag">Attribute label.</param>
        /// <returns>True if the attyribute found, otherwise false.</returns>
        public bool Exists(string tag)
        {
            return attributes is not null && attributes.ContainsKey(tag);
        }

        /// <summary>
        /// Adds or updates an attribute to the list.
        /// </summary>
        /// <param name="tag">Attribute label.</param>
        /// <param name="value">Value to set or change.</param>
        public void Add(string tag, IIndividualAttribute value = null)
        {
            attributes ??= [];

            if (!attributes.TryAdd(tag, value))
            {
                attributes[tag] = value;
            }
        }

        /// <summary>
        /// Provides the value of the selected attribute on this individual.
        /// </summary>
        /// <param name="tag">Attribute label.</param>
        /// <returns>Value of attribute if found, otherwise null.</returns>
        public IIndividualAttribute GetValue(string tag)
        {
            if (attributes is null || !attributes.TryGetValue(tag, out IIndividualAttribute value))
            {
                return null;
            }
            else
            {
                return value;
            }
        }

        /// <summary>
        /// Removes the attribute from this individual.
        /// </summary>
        /// <param name="tag">Attribute label.</param>
        public void Remove(string tag)
        {
            if (attributes != null && attributes.ContainsKey(tag))
            {
                attributes.Remove(tag);
            }
        }
    }
}
