using APSIM.Shared.Extensions;
using Models.CLEM.Groupings;
using Models.CLEM.Interfaces;
using Models.CLEM.Resources;
using Models.Core;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Xml.Serialization;

namespace Models.CLEM.Groupings
{
    /// <summary>
    /// Provides individuals based on a list of filters.
    /// </summary>
    [Serializable]
    public abstract class FilterGroup<TFilter> : CLEMModel, IFilterGroup, IActivityCompanionModel
        where TFilter : IFilterable
    {
        /// <summary>Represents the <c>IFilterable</c> value.</summary>
        [NonSerialized]
        private protected IEnumerable<Func<IFilterable, bool>> filterRules = null;
        
        /// <summary>Represents the <c>sortList</c> value.</summary>
        [NonSerialized]
        private protected IEnumerable<ISort> sortList = null;

        /// <inheritdoc/>
        [Description("Remove inherent order before sorting")]
        [Core.Display(Order = 7000)]
        public bool RandomiseBeforeSorting { get; set; }

        /// <summary>
        /// Gets or sets the identifier for this filter group based on parent requirements.
        /// </summary>
        [Description("Group identifier")]
        [Core.Display(Type = DisplayType.DropDown, Values = "ParentSuppliedIdentifiers", VisibleCallback = "ParentSuppliedIdentifiersPresent")]
        public string Identifier { get; set; }

        /// <summary>
        /// The properties available for filtering.
        /// </summary>
        [NonSerialized]
        protected Dictionary<string, List<PropertyInfo>> properties;

        /// <inheritdoc/>
        [XmlIgnore]
        public virtual string Measure
        {
            get { return ""; }
            set {; }
        }

        /// <inheritdoc/>
        [JsonIgnore]
        public IEnumerable<string> Parameters => properties?.Keys;

                /// <inheritdoc/>
        public IEnumerable<string> GetParameterNames()
        {
            if (properties is null)
            {
                InitialiseFilters(false);
            }

            return properties.Keys.OrderBy(k => k);
        }

        /// <inheritdoc/>
        public IEnumerable<PropertyInfo> GetProperty(string name) 
        {
            if (properties is null)
            {
                InitialiseFilters(false);
            }

            if (properties.TryGetValue(name, out List<PropertyInfo> value))
            {
                return value;
            }
            else
            {
                return [];
            }
        }

        /// <summary>A dictionary of property accessors used.</summary>
        [NonSerialized]
        private Dictionary<string, Func<object, object>> propertyAccessors;

        /// <inheritdoc/>
        public object GetPropertyValue(string name, object parentTopLevel)
        {
            if (properties is null)
                InitialiseFilters(false);

            if (!properties.TryGetValue(name, out List<PropertyInfo> value))
                return 0;

            propertyAccessors ??= new Dictionary<string, Func<object, object>>(StringComparer.Ordinal);

            if (!propertyAccessors.TryGetValue(name, out Func<object, object> accessor))
            {
                accessor = BuildAccessor(value);
                propertyAccessors[name] = accessor;
            }

            return accessor(parentTopLevel);
        }

        /// <summary>Builds a property accessor delegate from a nested property chain.</summary>
        /// <param name="chain">The ordered property chain used to build the accessor.</param>
        /// <returns>A delegate that returns the nested property value for a supplied object instance.</returns>
        private static Func<object, object> BuildAccessor(IReadOnlyList<PropertyInfo> chain)
        {
            var input = Expression.Parameter(typeof(object), "input");
            Expression current = input;

            foreach (var prop in chain)
                current = Expression.Property(Expression.Convert(current, prop.DeclaringType), prop);

            return Expression.Lambda<Func<object, object>>(
                Expression.Convert(current, typeof(object)),
                input).Compile();
        }

        /// <summary>
        /// Clears all filter rules.
        /// </summary>
        public void ClearRules()
        {
            foreach (Filter filter in Structure.FindChildren<Filter>())
            {
                filter.ClearRule();
            }
        }

        /// <summary>An event handler responding to <c>Commencing</c> for handling the event.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("Commencing")]
        protected void OnSimulationCommencing(object sender, EventArgs e)
        {
            filterRules = null;
            sortList = null;
            if (!GetType().Name.Contains("Linked"))
            {
                InitialiseFilters();
            }
        }

        /// <summary>
        /// Initialises all filter rules.
        /// </summary>
        /// <param name="includeBuildRules">A value specifying whether filter rules are built after initialisation.</param>
        public void InitialiseFilters(bool includeBuildRules = true)
        {
            var pp = GetNestedPropertiesYield(typeof(TFilter), []);
            properties = pp.ToDictionary(pair => pair.Key, pair => pair.Value);

            var types = Assembly.GetExecutingAssembly()
                .GetTypes()
                .Where(t => t.Namespace != null && t.Namespace.Contains(nameof(Models.CLEM)))
                .Where(t => t.IsSubclassOf(typeof(TFilter)));

            // get parameters specific for each type of ruminant (male and female)
            foreach (var subtype in types)
            {
                foreach (var sub in GetNestedPropertiesYield(subtype, []))
                {
                    properties.Add($"{subtype.Name[8..]}.{sub.Key}", sub.Value);
                }
            }

            properties =  properties.OrderBy(x => x.Key).ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (Filter filter in Structure.FindChildren<Filter>())
            {
                filter.Initialise();
                if (includeBuildRules)
                {
                    filter.BuildRule();
                }
            }

            sortList = Structure.FindChildren<ISort>();
        }

        /// <summary>
        /// Retrieves all properties of a type where <see cref="FilterByPropertyAttribute"/> is present.
        /// </summary>
        /// <param name="type">The type to get properties from.</param>
        /// <param name="nestedPropertyList">The list of parent properties accumulated while traversing nested properties.</param>
        /// <returns>A list of PropertyInfo objects representing the properties.</returns>
        public static IEnumerable<KeyValuePair<string, List<PropertyInfo>>> GetNestedPropertiesYield(Type type, List<PropertyInfo> nestedPropertyList)
        {
            var props = type.GetProperties(BindingFlags.Public | BindingFlags.DeclaredOnly | BindingFlags.Instance)
               .Where(prop => Attribute.IsDefined(prop, typeof(FilterByPropertyAttribute)));

            if (!props.Any())
            {
                yield return new KeyValuePair<string, List<PropertyInfo>>(string.Join('.', nestedPropertyList.Select(a => a.Name)) , nestedPropertyList);
            }

            foreach (var prop in props)
            {
                foreach (var sub in GetNestedPropertiesYield(prop.PropertyType, [.. nestedPropertyList.Concat(([prop]))]))
                {
                    yield return new KeyValuePair<string, List<PropertyInfo>>(sub.Key, sub.Value);
                }
            }
        }

        /// <inheritdoc/>
        public virtual IEnumerable<T> Filter<T>(IEnumerable<T> source) where T : IFilterable
        {
            if (source is null)
            {
                throw new NullReferenceException("Cannot filter a null object");
            }

            filterRules ??= Structure.FindChildren<Filter>().Select(filter => filter.Rule);

            var filtered = filterRules.Any() ? source.Where(item => filterRules.All(rule => rule is not null && rule(item))) : source;

            if (sortList?.Any() ?? false)
            {
                filtered = filtered.Sort(sortList, RandomiseBeforeSorting);
            }

            foreach (var take in Structure.FindChildren<TakeFromFiltered>())
            {
                int number = 0;
                switch (take.TakeStyle)
                {
                    case TakeFromFilterStyle.TakeProportion:
                    case TakeFromFilterStyle.SkipProportion:
                        number = take.NumberToTake(filtered.Count());
                        break;
                    case TakeFromFilterStyle.TakeIndividuals:
                    case TakeFromFilterStyle.SkipIndividuals:
                        number = take.NumberToTake(filtered.Count());
                        break;
                }
                switch (take.TakeStyle)
                {
                    case TakeFromFilterStyle.TakeProportion:
                    case TakeFromFilterStyle.TakeIndividuals:
                        if (take.TakePositionStyle == TakeFromFilteredPositionStyle.Start)
                        {
                            filtered = filtered.Take(number);
                        }
                        else
                        {
                            filtered = filtered.TakeLast(number);
                        }

                        break;
                    case TakeFromFilterStyle.SkipProportion:
                    case TakeFromFilterStyle.SkipIndividuals:
                        if (take.TakePositionStyle == TakeFromFilteredPositionStyle.Start)
                        {
                            filtered = filtered.Skip(number);
                        }
                        else
                        {
                            filtered = filtered.SkipLast(number);
                        }

                        break;
                }
            }
            return filtered;
        }

        ///<inheritdoc/>
        public virtual bool Filter<T>(T item) where T : IFilterable
        {
            if (item == null)
            {
                throw new NullReferenceException("Cannot filter a null object");
            }

            filterRules ??= Structure.FindChildren<Filter>().Select(filter => filter.Rule);

            return filterRules.All(rule => rule is not null && rule(item));
        }

        /// <inheritdoc/>
        public virtual void PrepareForTimestep()
        {
        }

        /// <inheritdoc/>
        public virtual List<ResourceRequest> RequestResourcesForTimestep(double activityMetric)
        {
            return null;
        }

        /// <inheritdoc/>
        public virtual void PerformTasksForTimestep(double activityMetric)
        {
        }

    }
}


