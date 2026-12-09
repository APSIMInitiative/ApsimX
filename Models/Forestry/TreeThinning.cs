using System;
using APSIM.Core;
using Models.Core;
using Models.Functions;
using Models.PMF;
using Models.PMF.Interfaces;
using Models.PMF.Organs;
using Models.Soils.Nutrients;
using Models.Surface;

namespace Models.Forestry
{
    /// <summary>
    /// Removes trees from a plantation: commercial thinnings and stem mortality.
    ///
    /// A removal takes a fraction of stems and a fraction of biomass. Where the two differ, the trees removed were not
    /// average: a biomass fraction below the stem fraction is thinning from below (smaller trees taken), above it thinning
    /// from above. The stem size distribution (a StemSizeDistribution named SizeClass under the Stem organ) is updated to
    /// the retained trees.
    ///
    /// Removals of fewer than MortalityThreshold of the stems are treated as mortality, otherwise as a commercial thinning.
    /// In both cases stems leave the forest floor (harvested logs, or standing dead and coarse woody debris), leaves,
    /// branches and fine roots go to residue, and coarse roots are incorporated into soil fresh organic matter in
    /// proportion to the live fine roots in each layer.
    ///
    /// Stem mortality is applied at the start of each month, in three steps, each a removal by size:
    /// 1. The annual MortalityRate, converted to a monthly fraction 1 - (1 - rate)^(1/12), at MortalitySelectivity.
    /// 2. If the stand density index exceeds MaximumSDI, enough stems to bring it back (at most half), at MortalitySelectivity.
    /// 3. The annual DroughtMortalityRate, converted to a monthly fraction, at DroughtSelectivity.
    /// Annual rates are limited to 0-0.5.
    /// </summary>
    [Serializable]
    [ValidParent(ParentType = typeof(Plant))]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    public class TreeThinning : Model, IStructureDependency
    {
        /// <summary>Structure instance supplied by APSIM.Core.</summary>
        [field: NonSerialized]
        public IStructure Structure { private get; set; }

        [Link(Type = LinkType.Ancestor)]
        private Plant plant = null;

        // The plant's organs, found by name when the simulation commences.
        private IHasDamageableBiomass Leaf;
        private GenericOrgan Stem;
        private GenericOrgan Branch;
        private Root FineRoot;
        private GenericOrgan CoarseRoot;

        /// <summary>Annual stem mortality rate (0-1).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("/y")]
        private IFunction MortalityRate = null;

        /// <summary>Size selectivity of stem mortality and of removals above MaximumSDI (&gt; 0 smallest trees first).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("-")]
        private IFunction MortalitySelectivity = null;

        /// <summary>Maximum stand density index (Reineke, trees/ha at a quadratic mean DBH of 25.4 cm).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("/ha")]
        private IFunction MaximumSDI = null;

        /// <summary>Annual drought mortality rate (0-1).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("/y")]
        private IFunction DroughtMortalityRate = null;

        /// <summary>Size selectivity of drought mortality.</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("-")]
        private IFunction DroughtSelectivity = null;

        private StemSizeDistribution sizeClass;
        private INutrient nutrient;

        /// <summary>Removals of a smaller fraction of stems than this are treated as mortality rather than thinning.</summary>
        [Description("Stem fraction below which a removal is treated as mortality")]
        [Units("0-1")]
        public double MortalityThreshold { get; set; } = 0.1;

        /// <summary>Raised after stems and biomass have been removed and the population reduced.</summary>
        public event EventHandler Thinned;

        /// <summary>Fraction of stems taken by the most recent removal.</summary>
        [Units("0-1")]
        public double LastStemFraction { get; private set; }

        /// <summary>Fraction of biomass taken by the most recent removal.</summary>
        [Units("0-1")]
        public double LastBiomassFraction { get; private set; }

        /// <summary>Remove a fraction of stems, taking the same fraction of biomass (average trees).</summary>
        /// <param name="fraction">Fraction of stems and biomass removed (0-1).</param>
        public void DoThin(double fraction)
        {
            DoThin(fraction, fraction);
        }

        /// <summary>
        /// Remove a fraction of stems and a separate fraction of biomass. The size selectivity that reproduces the
        /// biomass fraction is inferred to update the stem size distribution.
        /// </summary>
        /// <param name="stemFraction">Fraction of stems removed (0-1).</param>
        /// <param name="biomassFraction">Fraction of biomass removed (0-1).</param>
        public void DoThin(double stemFraction, double biomassFraction)
        {
            sizeClass.ApplyRemoval(stemFraction, biomassFraction);
            RemoveStemsAndBiomass(stemFraction, biomassFraction);
        }

        /// <summary>
        /// Remove a fraction of stems chosen by size; the stem size distribution works out the biomass fraction removed.
        /// An explicit selectivity is honoured even above SizeClass.MaximumRemovalSelectivity, which only bounds the
        /// selectivity inferred from a biomass fraction in DoThin.
        /// </summary>
        /// <param name="stemFraction">Fraction of stems removed (0-1).</param>
        /// <param name="selectivity">Size selectivity: &gt; 0 from below, 0 random, &lt; 0 from above.</param>
        public void DoThinBySize(double stemFraction, double selectivity)
        {
            double cap = sizeClass.MaximumRemovalSelectivity;
            sizeClass.MaximumRemovalSelectivity = Math.Max(cap, Math.Abs(selectivity));
            double biomassFraction;
            try { biomassFraction = sizeClass.RemoveBySize(stemFraction, selectivity); }
            finally { sizeClass.MaximumRemovalSelectivity = cap; }
            RemoveStemsAndBiomass(stemFraction, biomassFraction);
        }

        [EventSubscribe("Commencing")]
        private void OnCommencing(object sender, EventArgs e)
        {
            Leaf = FindOrgan<IHasDamageableBiomass>("Leaf");
            Stem = FindOrgan<GenericOrgan>("Stem");
            Branch = FindOrgan<GenericOrgan>("Branch");
            FineRoot = FindOrgan<Root>("FineRoot");
            CoarseRoot = FindOrgan<GenericOrgan>("CoarseRoot");
            sizeClass = Structure.FindChild<StemSizeDistribution>("SizeClass", relativeTo: Stem);
            if (sizeClass == null)
                throw new Exception($"{FullPath}: cannot find a StemSizeDistribution named SizeClass under {Stem.FullPath}.");
            nutrient = Structure.Find<INutrient>(relativeTo: plant);
            LastStemFraction = 0;
            LastBiomassFraction = 0;
        }

        /// <summary>Find an organ of the plant by name, or throw if it is missing or of the wrong type.</summary>
        private T FindOrgan<T>(string name) where T : class
        {
            T organ = Structure.FindChild<T>(name, relativeTo: plant);
            if (organ == null)
                throw new Exception($"{FullPath}: {plant.Name} has no organ named {name} of type {typeof(T).Name}.");
            return organ;
        }

        [EventSubscribe("StartOfMonth")]
        private void OnStartOfMonth(object sender, EventArgs e)
        {
            if (!plant.IsAlive || plant.Population <= 0)
                return;
            double annual = Math.Min(0.5, Math.Max(0, MortalityRate.Value()));
            if (annual > 0)
                DoThinBySize(1 - Math.Pow(1 - annual, 1.0 / 12.0), MortalitySelectivity.Value());
            double sdi = sizeClass.StandDensityIndex, smax = MaximumSDI.Value();
            if (sdi > smax && sdi > 0)
                DoThinBySize(Math.Min(0.5, 1 - smax / sdi), MortalitySelectivity.Value());
            double drought = Math.Min(0.5, Math.Max(0, DroughtMortalityRate.Value()));
            if (drought > 1e-6)
                DoThinBySize(1 - Math.Pow(1 - drought, 1.0 / 12.0), DroughtSelectivity.Value());
        }

        private void RemoveStemsAndBiomass(double stemFraction, double biomassFraction)
        {
            plant.structure?.DoThin(biomassFraction);
            if (stemFraction < MortalityThreshold)
                Leaf.RemoveBiomass(liveToRemove: 0, deadToRemove: 0, liveToResidue: biomassFraction, deadToResidue: biomassFraction);
            else
                Leaf.RemoveBiomass(liveToRemove: 0, deadToRemove: 0, liveToResidue: biomassFraction, deadToResidue: 0);
            Stem.RemoveBiomass(liveToRemove: biomassFraction, deadToRemove: biomassFraction, liveToResidue: 0, deadToResidue: 0);
            Branch.RemoveBiomass(liveToRemove: 0, deadToRemove: 0, liveToResidue: biomassFraction, deadToResidue: biomassFraction);
            FineRoot.RemoveBiomass(liveToRemove: 0, deadToRemove: 0, liveToResidue: biomassFraction, deadToResidue: biomassFraction);
            CoarseRootToSoil(biomassFraction);

            plant.Population = plant.Population * (1 - stemFraction);
            LastStemFraction = stemFraction;
            LastBiomassFraction = biomassFraction;
            Thinned?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Move a fraction of coarse roots into soil fresh organic matter, distributed like the live fine roots.
        /// CoarseRoot is a GenericOrgan, so its residue would otherwise go to the surface.
        /// </summary>
        private void CoarseRootToSoil(double fraction)
        {
            double wt0 = CoarseRoot.Wt, n0 = CoarseRoot.N;
            CoarseRoot.RemoveBiomass(liveToRemove: fraction, deadToRemove: fraction, liveToResidue: 0, deadToResidue: 0);
            double dw = (wt0 - CoarseRoot.Wt) * 10, dn = (n0 - CoarseRoot.N) * 10;   // g/m2 to kg/ha
            if (dw <= 0)
                return;
            var layers = FineRoot.LayerLive;
            double total = 0;
            foreach (var b in layers)
                total += b.Wt;
            var fom = new FOMLayerLayerType[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                double f = total > 0 ? layers[i].Wt / total : (i == 0 ? 1 : 0);
                fom[i] = new FOMLayerLayerType
                {
                    FOM = new FOMType { amount = dw * f, N = dn * f, C = 0.4 * dw * f, P = 0, AshAlk = 0 },
                    CNR = 0,
                    LabileP = 0
                };
            }
            nutrient.DoIncorpFOM(new FOMLayerType { Type = plant.PlantType, Layer = fom });
        }
    }
}
