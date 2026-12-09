using System;
using System.Collections.Generic;
using APSIM.Core;
using Models.Core;
using Models.Functions;
using Models.Interfaces;
using Models.PMF;
using Models.Soils;
using Models.Surface;

namespace Models.Forestry
{
    /// <summary>
    /// Forest-floor nitrogen exchange with the stand: mycorrhizal mining of floor N and fungal import of soil N into the floor.
    ///
    /// Each day, before plant N uptake (on DoWaterArbitration):
    /// 1. Import: if NImportRate &gt; 0, a fraction NImportRate of the floor's N deficit to CriticalCN is drawn from top-layer
    ///    NH4, then NO3 (at most 90% of each), into the floor's standing and lying pools.
    /// 2. Mining: a fraction NAccessRate x (1 - NStatus) x Occupancy^OccupancyExponent of floor N moves to top-layer NH4, so
    ///    N-replete stands take little and open stands less. CAccessRatio times that fraction of floor C, mass and P goes with it
    ///    (respired): 0 mines N only, 1 mines organic matter whole.
    /// 3. Carbon cost: each kg of N mined costs CarbonCost kg C (as dry matter at 0.5 g C/g). The debt is paid by reducing
    ///    fixation through CarbonCostFactor (the plant's fixation should be multiplied by it), by at most half of potential
    ///    fixation a day; overpayment carries forward as credit.
    /// </summary>
    [Serializable]
    [ValidParent(ParentType = typeof(Plant))]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    public class MycorrhizalFloorN : Model, IStructureDependency
    {
        /// <summary>Structure instance supplied by APSIM.Core.</summary>
        [field: NonSerialized]
        public IStructure Structure { private get; set; }

        [Link(Type = LinkType.Ancestor)]
        private Plant plant = null;

        /// <summary>Daily fraction of floor N mined at full N stress and full occupancy (0 = off).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("/d")]
        private IFunction NAccessRate = null;

        /// <summary>Floor C, mass and P mined with the N, as a multiple of the N fraction.</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("-")]
        private IFunction CAccessRatio = null;

        /// <summary>Daily fraction of the floor N deficit to CriticalCN imported from top-layer mineral N (0 = off).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("/d")]
        private IFunction NImportRate = null;

        /// <summary>Floor C:N above which the floor imports N.</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("g/g")]
        private IFunction CriticalCN = null;

        /// <summary>Carbon cost of mined N (kg C per kg N; 0 = free).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("kg/kg")]
        private IFunction CarbonCost = null;

        /// <summary>Exponent on Occupancy scaling mining (0 = no scaling).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("-")]
        private IFunction OccupancyExponent = null;

        /// <summary>Plant N status (0 = N-starved, 1 = N-replete), for example the leaf N function Fn.</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("0-1")]
        private IFunction NStatus = null;

        /// <summary>Crown occupancy of the site (0-1).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("0-1")]
        private IFunction Occupancy = null;

        /// <summary>The plant's realised fixation of the previous day (g DM/m2).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("g/m2")]
        private IFunction Fixation = null;

        private SurfaceOrganicMatter surfaceOM;
        private Solute nh4;
        private Solute no3;

        /// <summary>Floor N moved to the soil by mining today (kg N/ha).</summary>
        [Units("kg/ha")]
        public double NAccessed { get; private set; }

        /// <summary>Top-layer mineral N imported into the floor today (kg N/ha).</summary>
        [Units("kg/ha")]
        public double NImported { get; private set; }

        /// <summary>Forest-floor C:N (standing and lying residue).</summary>
        [Units("g/g")]
        public double FloorCN { get; private set; }

        /// <summary>Crown occupancy seen by mining.</summary>
        [Units("0-1")]
        public double MiningOccupancy => Occupancy.Value();

        /// <summary>Multiplier on today's fixation that pays the carbon debt of mining.</summary>
        [Units("0-1")]
        public double CarbonCostFactor { get; private set; } = 1;

        /// <summary>Unpaid carbon cost of mining (g DM/m2).</summary>
        [Units("g/m2")]
        public double CarbonCostDebt { get; private set; }

        /// <summary>Carbon cost paid from the previous day's fixation (g DM/m2).</summary>
        [Units("g/m2")]
        public double CarbonCostPaid { get; private set; }

        [EventSubscribe("Commencing")]
        private void OnCommencing(object sender, EventArgs e)
        {
            surfaceOM = Structure.Find<SurfaceOrganicMatter>(relativeTo: this);
            nh4 = Structure.Find<Solute>("NH4", relativeTo: this);
            no3 = Structure.Find<Solute>("NO3", relativeTo: this);
            if (surfaceOM == null || nh4 == null || no3 == null)
                throw new Exception($"{FullPath}: needs SurfaceOrganicMatter and NH4 and NO3 solutes in scope.");
            NAccessed = 0;
            NImported = 0;
            FloorCN = 0;
            CarbonCostFactor = 1;
            CarbonCostDebt = 0;
            CarbonCostPaid = 0;
        }

        [EventSubscribe("DoWaterArbitration")]
        private void OnDoWaterArbitration(object sender, EventArgs e)
        {
            NAccessed = 0;
            ImportN();
            MineN();
            PayCarbonCost();
        }

        private void PayCarbonCost()
        {
            double fix = plant.IsAlive ? Fixation.Value() : 0;
            double f0 = Math.Max(0.01, CarbonCostFactor);
            CarbonCostPaid = fix * (1 - f0) / f0;
            CarbonCostDebt -= CarbonCostPaid;
            CarbonCostDebt += NAccessed / 10.0 * CarbonCost.Value() / 0.5;
            double pot = fix / f0;
            CarbonCostFactor = (pot > 0 && CarbonCostDebt > 0) ? 1 - Math.Min(CarbonCostDebt, 0.5 * pot) / pot : 1;
        }

        private void MineN()
        {
            double rate = NAccessRate.Value();
            if (rate <= 0 || !plant.IsAlive)
                return;
            double f = Math.Min(1, rate * Math.Max(0, 1 - NStatus.Value()) * Math.Pow(Math.Max(0, Math.Min(1, Occupancy.Value())), OccupancyExponent.Value()));
            if (f <= 0)
                return;
            double fc = Math.Min(1, f * CAccessRatio.Value());
            double got = 0;
            foreach (var om in surfaceOM.SurfOM)
                foreach (var x in FloorPools(om))
                {
                    double d = x.N * f;
                    x.N -= d;
                    got += d;
                    x.C *= 1 - fc;
                    x.amount *= 1 - fc;
                    x.P *= 1 - fc;
                }
            if (got <= 0)
                return;
            double[] delta = new double[nh4.kgha.Length];
            delta[0] = got;
            nh4.AddKgHaDelta(SoluteSetterType.Plant, delta);
            NAccessed = got;
        }

        private void ImportN()
        {
            NImported = 0;
            double c = 0, n = 0;
            foreach (var om in surfaceOM.SurfOM)
                foreach (var x in FloorPools(om)) { c += x.C; n += x.N; }
            FloorCN = n > 0 ? c / n : 0;
            double rate = NImportRate.Value();
            if (rate <= 0 || !plant.IsAlive)
                return;
            double critical = CriticalCN.Value();
            double deficit = 0;
            foreach (var om in surfaceOM.SurfOM)
                foreach (var x in FloorPools(om))
                    deficit += Math.Max(0, x.C / critical - x.N);
            if (deficit <= 0)
                return;
            double want = rate * deficit;
            double fromNH4 = Math.Min(want, 0.9 * nh4.kgha[0]);
            double fromNO3 = Math.Min(want - fromNH4, 0.9 * no3.kgha[0]);
            double got = fromNH4 + fromNO3;
            if (got <= 0)
                return;
            double[] d = new double[nh4.kgha.Length];
            d[0] = -fromNH4;
            nh4.AddKgHaDelta(SoluteSetterType.Plant, d);
            d = new double[no3.kgha.Length];
            d[0] = -fromNO3;
            no3.AddKgHaDelta(SoluteSetterType.Plant, d);
            double share = got / deficit;
            foreach (var om in surfaceOM.SurfOM)
                foreach (var x in FloorPools(om))
                    x.N += share * Math.Max(0, x.C / critical - x.N);
            NImported = got;
        }

        private static IEnumerable<OMFractionType> FloorPools(SurfOrganicMatterType om)
        {
            foreach (var x in om.Standing)
                yield return x;
            foreach (var x in om.Lying)
                yield return x;
        }
    }
}
