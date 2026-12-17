using APSIM.Core;
using APSIM.Shared.Utilities;
using Models.Core;
using Models.Interfaces;
using Models.PMF;
using Models.PMF.Organs;
using Models.Soils;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Models.Forestry
{
    /// <summary>
    /// Shallow groundwater under a tree plantation (rules suggested by Neil and Jim, after Benyon et al. 2006).
    /// Add it to the paddock (zone) and either set WaterTable (mm) and Nitrate (mg/L), or FileName and PGP for a driver file,
    /// for example with an Operation on the first day: "[Groundwater].WaterTable = 3500". The tree is the plant named TreeName.
    /// 1. At the start of each rotation the water table depth (D0) and groundwater NO3-N are fixed for the rotation (no seasonal
    ///    or year-to-year change): either the WaterTable and Nitrate values, or the driver-file means over the 12 months from sowing.
    /// 2. Groundwater is available only if D0 is no deeper than AccessDepth (6.5 m; Benyon et al. 2006: "6 m or less", plus a margin).
    /// 3. Each day lateral inflow refills the saturated zone back towards D0, from the bottom up. Inflow is LateralInflow (mm/yr)
    ///    scaled by recent rain: x (mean annual rain over the previous RainWindow years / the met file's long-term mean). Nitrate
    ///    arrives with the refill (see 6). LateralInflow = -1 restores the old refill (MaxSupply plus base drainage per day).
    /// 4. When the trees use the saturated zone faster than lateral inflow, the local water table falls (drawdown); inflow
    ///    continues, and the table recovers when the trees use less. Rain recharge that
    ///    raises the saturated zone above D0 drains away laterally (with its nitrate), so the table does not rise above D0.
    /// 5. Roots can reach the bottom of the layer holding the local water table (the capillary fringe), not the saturated layers
    ///    below, nor below AccessDepth; live roots in layers wholly saturated for more than AnoxiaDays die and go to soil FOM.
    /// 6. Nitrate in the refill comes first from legacy groundwater, at the rotation NO3-N, until LegacyVolume mm have been taken;
    ///    then from recharge water (profile drainage and lateral discharge, carrying only the nitrate leached or discharged from
    ///    the soil); then from nitrate-free regional water. LegacyVolume = -1 (default) takes the saturated water (SAT) between D0
    ///    and AccessDepth, so water below the access depth never counts; 0 restores unlimited supply at the rotation NO3-N.
    /// Driver file (CSV, header row): PGP,Date,DTW_mm,DTW_unc_mm,NO3N_mgL,NO3N_unc_mgL.
    /// Drawdown with LateralInflow = 40 mm/yr and AccessDepth 6.5 m (2026-11-17). With an unlimited refill the 15 OFO plots with
    /// water tables within 6.5 m (Ning's depths) over-grew by ~40%; observed growth there is no higher than on deeper plots
    /// (BA at age 10-20 34.1 vs 33.1 m2/ha). After deep drainage and floor retention 0.4, lateral inflow 150/100/75/50/25/0 mm/yr gave
    /// those plots BA bias +10/+6/+4/+1/-2/-5% and BA NSE -0.07/0.08/0.12/0.14/0.15/0.15; 40 mm/yr (plantation interiors, little
    /// lateral flow) sits at about zero bias. The Benyon et al. (2006) groundwater-use sites 10-12 measured about 600 mm/yr of net
    /// groundwater use and are given LateralInflow = 800 by Operation, as higher-flow positions.
    /// </summary>
    [Serializable]
    [ValidParent(ParentType = typeof(Zone))]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    public class PlantationGroundwater : Model, IStructureDependency
    {
        [Link] private Clock Clock = null;
        [Link] private Models.Climate.Weather Weather = null;
        [Link] private Simulation Simulation = null;
        [Link] private IPhysical Physical = null;
        [Link] private ISoilWater WaterBalance = null;
        private Plant tree;
        private Root FineRoot;

        /// <summary>Structure instance supplied by APSIM.Core.</summary>
        [field: NonSerialized]
        public IStructure Structure { private get; set; }

        /// <summary>Name of the tree plant whose roots use the groundwater.</summary>
        [Description("Name of the tree plant whose roots use the groundwater")]
        public string TreeName { get; set; } = "Pinus";

        /// <summary>Water table depth for the rotation (mm; 0 = no groundwater).</summary>
        [Description("Water table depth for the rotation (mm; 0 = no groundwater)")]
        public double WaterTable { get; set; }
        /// <summary>Groundwater NO3-N concentration (mg/L).</summary>
        [Description("Groundwater NO3-N concentration (mg/L)")]
        public double Nitrate { get; set; }
        /// <summary>Optional driver file (CSV: PGP,Date,DTW_mm,DTW_unc_mm,NO3N_mgL,NO3N_unc_mgL).</summary>
        [Description("Optional driver file instead (CSV: PGP,Date,DTW_mm,DTW_unc_mm,NO3N_mgL,NO3N_unc_mgL)")]
        public string FileName { get; set; }
        /// <summary>Plot (PGP) number in the driver file.</summary>
        [Description("Plot (PGP) number in the driver file")]
        public int PGP { get; set; }
        /// <summary>Driver file: depth offset in standard deviations of DTW uncertainty (+ = deeper).</summary>
        [Description("Driver file: depth offset (standard deviations of DTW uncertainty; + = deeper)")]
        public double DepthOffsetSD { get; set; }
        /// <summary>Driver file: nitrate offset in standard deviations of NO3-N uncertainty.</summary>
        [Description("Driver file: nitrate offset (standard deviations of NO3-N uncertainty)")]
        public double NitrateOffsetSD { get; set; }
        /// <summary>Deliver nitrate with the groundwater?</summary>
        [Description("Deliver nitrate with the groundwater?")]
        public bool SupplyNitrate { get; set; } = true;
        /// <summary>Deepest water table the trees can use (mm).</summary>
        [Description("Deepest water table the trees can use (mm)")]
        public double AccessDepth { get; set; } = 6500;
        /// <summary>Maximum net groundwater supply (mm/day).</summary>
        [Description("Maximum net groundwater supply (mm/day)")]
        public double MaxSupply { get; set; } = 2;
        /// <summary>Days a layer is saturated before its roots die (anoxia).</summary>
        [Description("Days a layer is saturated before its roots die (anoxia)")]
        public double AnoxiaDays { get; set; } = 10;
        /// <summary>Lateral groundwater inflow (mm/yr); -1 = refill at MaxSupply per day instead.</summary>
        [Description("Lateral groundwater inflow (mm/yr); -1 = refill at MaxSupply per day instead")]
        public double LateralInflow { get; set; } = 40;
        /// <summary>Years of rainfall that drive lateral inflow.</summary>
        [Description("Years of rainfall that drive lateral inflow (inflow scales with their mean annual rain / the long-term mean)")]
        public double RainWindow { get; set; } = 3;
        /// <summary>Lateral inflow today (mm/day).</summary>
        public double LateralToday { get; private set; }
        private SortedList<DateTime, double> cumRain;
        private double meanAnnualRain;
        /// <summary>Daily rain and its long-term annual mean from the met file (read once).</summary>
        private void LoadRain()
        {
            cumRain = new SortedList<DateTime, double>();
            string path = PathUtilities.GetAbsolutePath(Weather.FileName, Path.GetDirectoryName(Simulation.FileName));
            // Read through APSIM's shared reader so every weather format the Weather model accepts works here too
            // (text .met, csv and binary .bin), with dates resolved from year/day, year/month/day or date columns.
            var file = new ApsimTextFile();
            DataTable data;
            try
            {
                file.Open(path);
                data = file.ToTable();
            }
            finally
            {
                file.Close();
            }
            int ir = data.Columns.IndexOf("rain");
            if (ir < 0)
                throw new Exception($"{Name}: no rain column in weather file {path}");
            double total = 0;
            for (int row = 0; row < data.Rows.Count; row++)
            {
                if (data.Rows[row][ir] is DBNull) continue;
                total += Convert.ToDouble(data.Rows[row][ir], CultureInfo.InvariantCulture);
                cumRain[file.GetDateFromValues(data, row).Date] = total;
            }
            if (cumRain.Count == 0)
                throw new Exception($"{Name}: no rainfall read from weather file {path}");
            double days = (cumRain.Keys[cumRain.Count - 1] - cumRain.Keys[0]).TotalDays + 1;
            meanAnnualRain = total / days * 365.25;
        }
        /// <summary>Lateral inflow for today (mm/day), scaled by recent rainfall.</summary>
        private double Lateral()
        {
            if (cumRain == null) LoadRain();
            DateTime end = Clock.Today.Date.AddDays(-1), start = end.AddDays(-Math.Round(365.25 * RainWindow));
            DateTime first = cumRain.Keys[0], last = cumRain.Keys[cumRain.Count - 1];
            if (start < first) start = first; if (end > last) end = last;
            double years = (end - start).TotalDays / 365.25;
            if (years < 0.5 || meanAnnualRain <= 0) return LateralInflow / 365.25;
            double CumAt(DateTime t) { int i = cumRain.IndexOfKey(t); return i >= 0 ? cumRain.Values[i] : 0; }
            double recent = (CumAt(end) - CumAt(start)) / years;
            return LateralInflow / 365.25 * recent / meanAnnualRain;
        }
        /// <summary>Legacy groundwater carrying the starting nitrate (mm; 0 = unlimited; -1 = saturated water between the rotation water table and AccessDepth).</summary>
        [Description("Legacy groundwater carrying the starting nitrate (mm; 0 = unlimited; -1 = saturated water between the rotation water table and AccessDepth)")]
        public double LegacyVolume { get; set; } = -1;
        /// <summary>Legacy groundwater not yet taken up (mm).</summary>
        public double LegacyRemaining { get; private set; }
        /// <summary>Recharge water in the groundwater store (mm).</summary>
        public double RechargeWater { get; private set; }
        /// <summary>Nitrate in the recharge water store (kg N/ha).</summary>
        public double RechargeN { get; private set; }
        /// <summary>NO3-N concentration of today's groundwater supply (mg/L).</summary>
        public double SupplyConcentration { get; private set; }
        private bool legacySet;
        /// <summary>Legacy groundwater at the start (mm).</summary>
        public double LegacyStart { get; private set; }

        /// <summary>Water table depth set at the start of the rotation (mm); 0 when groundwater is off.</summary>
        public double RotationDepth { get; private set; }
        /// <summary>Local water table depth today, after tree drawdown (mm); 0 when groundwater is off.</summary>
        public double WaterTableDepth { get; private set; }
        /// <summary>Groundwater NO3-N concentration for the rotation (mg/L).</summary>
        public double NitrateConcentration { get; private set; }
        /// <summary>Water added to the saturated zone today (mm).</summary>
        public double Inflow { get; private set; }
        /// <summary>Inflow less yesterday's drainage from the profile base: net groundwater supply (mm).</summary>
        public double NetInflow { get; private set; }
        /// <summary>Water drained laterally from above the rotation water table today (mm).</summary>
        public double Discharge { get; private set; }
        /// <summary>Groundwater NO3-N delivered today (kg N/ha).</summary>
        public double NitrateSupplied { get; private set; }
        /// <summary>Live root mass killed by anoxia today (g/m2).</summary>
        public double RootsPruned { get; private set; }

        private double lastDrainage;
        private DateTime rotationStart = DateTime.MinValue;
        private List<DateTime> dates = new List<DateTime>();
        private List<double> dtw = new List<double>(), dtwU = new List<double>(), no3 = new List<double>(), no3U = new List<double>();
        private double[] satDays;

        [EventSubscribe("StartOfSimulation")]
        private void OnStartOfSimulation(object sender, EventArgs e)
        {
            satDays = new double[Physical.Thickness.Length];
            tree = Structure.Find<Plant>(TreeName, relativeTo: this);
            if (tree == null)
                throw new Exception($"{FullPath}: cannot find a plant named {TreeName}.");
            FineRoot = Structure.FindChild<Root>("FineRoot", relativeTo: tree);
            if (FineRoot == null)
                throw new Exception($"{FullPath}: {TreeName} has no Root organ named FineRoot.");
        }

        /// <summary>Read the driver-file rows for this PGP (on first use, or when FileName or PGP is changed by an operation).</summary>
        private void LoadFile()
        {
            loaded = (FileName, PGP);
            dates.Clear(); dtw.Clear(); dtwU.Clear(); no3.Clear(); no3U.Clear();
            rotationStart = DateTime.MinValue;
            string path = PathUtilities.GetAbsolutePath(FileName, Path.GetDirectoryName(Simulation.FileName));
            if (!File.Exists(path)) throw new Exception($"Groundwater: cannot find driver file {path}");
            foreach (string line in File.ReadLines(path).Skip(1))
            {
                var f = line.Split(',');
                if (f.Length < 6 || int.Parse(f[0], CultureInfo.InvariantCulture) != PGP) continue;
                dates.Add(DateTime.Parse(f[1], CultureInfo.InvariantCulture));
                dtw.Add(double.Parse(f[2], CultureInfo.InvariantCulture));
                dtwU.Add(double.Parse(f[3], CultureInfo.InvariantCulture));
                no3.Add(double.Parse(f[4], CultureInfo.InvariantCulture));
                no3U.Add(double.Parse(f[5], CultureInfo.InvariantCulture));
            }
            if (dates.Count == 0) throw new Exception($"Groundwater: no rows for PGP {PGP} in {path}");
        }

        private (string, int) loaded;
        private bool FromFile => dates.Count > 0;
        private bool Active => FromFile || WaterTable > 0;

        [EventSubscribe("EndOfDay")]
        private void OnEndOfDay(object sender, EventArgs e)
        {
            lastDrainage = Active ? WaterBalance.Drainage : 0;
            if (Active && LegacyVolume != 0) { RechargeWater += WaterBalance.Drainage; RechargeN += WaterBalance.LeachNO3; }
        }

        /// <summary>Fix the rotation water table and nitrate: the WaterTable and Nitrate values, or the driver-file means over
        /// the 12 months from the start of the rotation (or the nearest 12 months of data).</summary>
        private void SetRotation(DateTime start)
        {
            rotationStart = start;
            inputs = (WaterTable, Nitrate);
            initialise = true;
            if (!FromFile)
            {
                RotationDepth = WaterTable;
                NitrateConcentration = Nitrate;
                return;
            }
            int i0 = dates.FindIndex(d => d >= start);
            if (i0 < 0) i0 = Math.Max(0, dates.Count - 12);
            i0 = Math.Min(i0, Math.Max(0, dates.Count - 12));
            int n = Math.Min(12, dates.Count - i0);
            double Mean(List<double> v) => v.Skip(i0).Take(n).Average();
            RotationDepth = Math.Max(0, Mean(dtw) + DepthOffsetSD * Mean(dtwU));
            NitrateConcentration = Math.Max(0, Mean(no3) + NitrateOffsetSD * Mean(no3U));
        }
        /// <summary>Split today's inflow between legacy, recharge and regional water; returns NO3-N delivered (kg N/ha).</summary>
        private double SupplyNitrogen(double inflow)
        {
            if (LegacyVolume == 0) return NitrateConcentration * inflow * 0.01;
            if (!legacySet)
            {
                LegacyRemaining = LegacyVolume;
                if (LegacyVolume < 0)
                {   // only the groundwater the trees can reach: saturated water (SAT) between the rotation water table and AccessDepth
                    LegacyRemaining = 0; double top = 0;
                    for (int i = 0; i < Physical.Thickness.Length; i++)
                    {
                        double bottom = top + Physical.Thickness[i];
                        double overlap = Math.Max(0, Math.Min(bottom, AccessDepth) - Math.Max(top, RotationDepth));
                        LegacyRemaining += overlap * Physical.SAT[i];
                        top = bottom;
                    }
                }
                LegacyStart = LegacyRemaining; legacySet = true;
            }
            double fromLegacy = Math.Min(inflow, LegacyRemaining); LegacyRemaining -= fromLegacy;
            double rest = inflow - fromLegacy;
            double fromRecharge = Math.Min(rest, RechargeWater);
            double nRecharge = RechargeWater > 0 ? RechargeN * fromRecharge / RechargeWater : 0;
            RechargeWater -= fromRecharge; RechargeN -= nRecharge;
            return NitrateConcentration * fromLegacy * 0.01 + nRecharge;
        }
        private bool initialise;
        private (double, double) inputs = (double.NaN, double.NaN);

        [EventSubscribe("DoManagement")]
        private void OnDoManagement(object sender, EventArgs e)
        {
            Inflow = 0; NetInflow = 0; Discharge = 0; NitrateSupplied = 0; RootsPruned = 0; WaterTableDepth = 0; SupplyConcentration = 0;
            if (!string.IsNullOrWhiteSpace(FileName) && loaded != (FileName, PGP)) LoadFile();
            if (!Active) return;
            if (rotationStart == DateTime.MinValue) SetRotation(tree.IsAlive ? tree.SowingDate : Clock.Today);
            else if (tree.IsAlive && tree.SowingDate > rotationStart) SetRotation(tree.SowingDate);
            else if (!FromFile && inputs != (WaterTable, Nitrate)) SetRotation(Clock.Today);   // values set or changed by an operation

            double[] th = Physical.Thickness;
            double profile = th.Sum();
            if (initialise && RotationDepth > 0 && RotationDepth <= AccessDepth && RotationDepth < profile)
                WaterBalance.WaterTable = RotationDepth;   // start the rotation with the saturated zone in place
            initialise = false;
            double[] sw = (double[])WaterBalance.SWmm.Clone();
            double[] sat = th.Select((t, i) => Physical.SAT[i] * t).ToArray();
            double[] dul = th.Select((t, i) => Physical.DUL[i] * t).ToArray();
            double local = LocalWaterTable(sw, sat, dul, th);

            bool active = RotationDepth > 0 && RotationDepth <= AccessDepth && RotationDepth < profile;
            // Lateral discharge: rain recharge that raises the saturated zone above the rotation water table drains away
            // (with its nitrate), so the water table does not rise above its rotation level.
            if (active && local < RotationDepth)
            {
                double[] remove = new double[th.Length];
                double layerBottom = 0;
                for (int i = 0; i < th.Length; i++)
                {
                    double top = layerBottom; layerBottom += th[i];
                    if (layerBottom <= local || top >= RotationDepth) continue;
                    double target = RotationDepth <= top ? sat[i] : RotationDepth < layerBottom ? dul[i] + (layerBottom - RotationDepth) / th[i] * (sat[i] - dul[i]) : dul[i];
                    remove[i] = Math.Max(0, sw[i] - target);
                }
                if (remove.Sum() > 0)
                {
                    var no3Solute = Structure.Find<ISolute>("NO3", relativeTo: (INodeModel)Physical);
                    double[] nLoss = remove.Select((w, i) => -no3Solute.kgha[i] * w / sw[i]).ToArray();
                    no3Solute.AddKgHaDelta(SoluteSetterType.Other, nLoss);
                    for (int i = 0; i < th.Length; i++) sw[i] -= remove[i];
                    WaterBalance.SW = sw.Select((w, i) => w / th[i]).ToArray();
                    Discharge = remove.Sum();
                    if (LegacyVolume != 0) { RechargeWater += Discharge; RechargeN += -nLoss.Sum(); }
                    local = LocalWaterTable(sw, sat, dul, th);
                }
            }

            // Refill towards the rotation water table, bottom up, at most MaxSupply (net of base drainage) per day.
            if (active)
            {
                LateralToday = LateralInflow >= 0 ? Lateral() : 0;
                double budget = LateralInflow >= 0 ? LateralToday : MaxSupply + lastDrainage;
                double[] add = new double[th.Length];
                double bottom = profile;
                for (int i = th.Length - 1; i >= 0 && budget > 0; i--)
                {
                    double top = bottom - th[i];
                    double target = RotationDepth <= top ? sat[i]
                                  : RotationDepth < bottom ? dul[i] + (bottom - RotationDepth) / th[i] * (sat[i] - dul[i])
                                  : 0;
                    add[i] = Math.Min(budget, Math.Max(0, target - sw[i]));
                    budget -= add[i];
                    sw[i] += add[i];
                    bottom = top;
                }
                Inflow = add.Sum();
                if (Inflow > 0)
                {
                    WaterBalance.SW = sw.Select((w, i) => w / th[i]).ToArray();
                    double nTotal = SupplyNitrate ? SupplyNitrogen(Inflow) : 0;
                    SupplyConcentration = Inflow > 0 ? nTotal / Inflow * 100 : 0;
                    if (nTotal > 0)
                    {
                        double[] n = add.Select(w => nTotal * w / Inflow).ToArray();   // spread over the refilled layers
                        Structure.Find<ISolute>("NO3", relativeTo: (INodeModel)Physical).AddKgHaDelta(SoluteSetterType.Other, n);
                        NitrateSupplied = n.Sum();
                    }
                }
                local = LocalWaterTable(sw, sat, dul, th);
            }
            NetInflow = Inflow - lastDrainage - Discharge;
            if (LateralInflow >= 0 && tree.IsAlive && FineRoot.PlantZone != null && FineRoot.PlantZone.Depth > AccessDepth)
                FineRoot.PlantZone.Depth = AccessDepth;   // roots at groundwater sites stay above AccessDepth
            if (local >= profile) { Array.Clear(satDays, 0, satDays.Length); return; }
            WaterTableDepth = local;

            // Anoxia: roots stop at the local water table and die in layers saturated for more than AnoxiaDays.
            var zone = FineRoot.PlantZone;
            bool rooted = tree.IsAlive && zone?.LayerLive != null;
            double layerTop = 0;
            for (int i = 0; i < th.Length; i++)
            {
                satDays[i] = layerTop >= local ? satDays[i] + 1 : 0;
                if (rooted && satDays[i] > AnoxiaDays && zone.LayerLive[i].Wt > 0)
                    RootsPruned += KillLayerRoots(i);
                layerTop += th[i];
            }
            // Roots may occupy the layer holding the water table (the capillary fringe) but not the fully saturated layers below.
            double fringeBottom = 0;
            foreach (double t in th) { fringeBottom += t; if (fringeBottom > local) break; }
            if (rooted && zone.Depth > fringeBottom) zone.Depth = fringeBottom;
        }

        /// <summary>Top of the saturated zone, scanning up from the profile base (mm); profile depth if the base is not saturated.</summary>
        private static double LocalWaterTable(double[] sw, double[] sat, double[] dul, double[] th)
        {
            double bottom = th.Sum();
            for (int i = th.Length - 1; i >= 0; i--)
            {
                double frac = sat[i] > dul[i] ? Math.Min(1, Math.Max(0, (sw[i] - dul[i]) / (sat[i] - dul[i]))) : 0;
                if (frac < 0.999)
                    return bottom - frac * th[i];
                bottom -= th[i];
            }
            return 0;
        }

        /// <summary>Move the live roots in one layer to soil FOM in that layer; returns g/m2 killed.</summary>
        private double KillLayerRoots(int i)
        {
            var b = FineRoot.PlantZone.LayerLive[i];
            double wt = b.Wt, n = b.N;   // g/m2
            b.Clear();
            var nutrient = Structure.Find<Models.Soils.Nutrients.INutrient>(relativeTo: (INodeModel)tree);
            var L = new Models.Surface.FOMLayerLayerType[Physical.Thickness.Length];
            for (int j = 0; j < L.Length; j++)
                L[j] = new Models.Surface.FOMLayerLayerType { FOM = new Models.Surface.FOMType { amount = j == i ? wt * 10 : 0, N = j == i ? n * 10 : 0, C = j == i ? 0.4 * wt * 10 : 0, P = 0, AshAlk = 0 }, CNR = 0, LabileP = 0 };
            nutrient.DoIncorpFOM(new Models.Surface.FOMLayerType { Type = tree.PlantType, Layer = L });
            return wt;
        }
    }
}
