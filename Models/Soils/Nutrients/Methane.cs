using System;
using System.Collections.Generic;
using System.Linq;
using APSIM.Core;
using APSIM.Numerics;
using APSIM.Shared.Utilities;
using Models.Core;
using Models.Interfaces;
using Models.Functions;
using Models.PMF;
using Models.PMF.Organs;
using Models.PMF.Phen;
using Newtonsoft.Json;

namespace Models.Soils.Nutrients
{
    /// <summary>
    /// Methane: production, oxidation, transport and emission of methane (CH4) in flooded rice soils. Each process is taken from a published
    /// model of CH4 emission from rice fields:
    ///
    /// Process | Response to | Source
    /// --------|-------------|-------
    /// Substrate: carbon respired from soil organic matter, dead roots and residues (Nutrient) | residues, soil carbon, soil temperature, water | APSIM, as MERES uses CERES
    /// Root exudation, 0.6 mg C/g root/d until flowering and 1.6 after | root growth, thus N, CO2, cultivar and density | MERES
    /// Reduction of electron acceptors (NO3, Mn, Fe, SO4) before CH4 production | soil iron, NO3, ammonium sulfate, drainage | MERES
    /// Oxidation of the reduced acceptors in soil with air | drainage, percolation, rainfed periods | MERES
    /// Upper limit of CH4 production, 0.18 mmol/kg/h at 30 oC with Q10 4.6 | soil temperature | DNDC-Rice
    /// O2 diffusion into the soil and inhibition of CH4 production by O2 | air-filled porosity, floodwater depth | Arah and Kirk; diffusion in air-filled pores Millington and Quirk
    /// CH4 oxidation where O2 enters the soil, Q10 2 | floodwater, drainage, soil temperature | Arah and Kirk; Q10 DNDC-Rice
    /// CH4 oxidation around the roots, a fraction that changes during the season | development stage | van Bodegom et al. (2001)
    /// Transport through the plants = conductance of a tiller x tiller density x CH4 concentration | tiller density, plant age, soil temperature | DNDC-Rice
    /// Diffusion, bubbles, leaching and release of dissolved CH4 after drainage | floodwater, percolation, soil temperature | Arah and Kirk, MERES
    ///
    /// The model only reads the state of the soil, the floodwater and the crop. It changes nothing in them: the carbon that leaves as
    /// CH4 is a part of the carbon that Nutrient already reports as respired. The root exudates are an additional
    /// carbon source that is not subtracted from the crop.
    ///
    /// The O2 released by the roots stays within a few mm of them, at concentrations too low to stop CH4 production in the soil layer
    /// (van Bodegom et al. 2001); it only acts through the oxidation around the roots.
    ///
    /// The transport equations are solved with finite volumes and an implicit time step of one day, so that dissolved CH4 is carried from day
    /// to day and the CH4 balance closes.
    ///
    /// The amount of electron acceptors in the soil differs strongly between soils. It can be calculated from the reducible iron content:
    /// mol C/m3 = iron (mmol/kg) x bulk density (g/cm3) / 4.
    ///
    /// References: MERES, Matthews et al. (2000) Nutr. Cycl. Agroecosyst. 58, 141-159, and its code in DSSAT v4.8 (Methane.for, Methmod.for;
    /// Copyright 2021 DSSAT Foundation, BSD 3-Clause licence). Arah and Kirk (2000) Nutr. Cycl. Agroecosyst. 58, 221-230. DNDC-Rice, Fumoto et al.
    /// (2008) Glob. Change Biol. 14, 382-402. van Bodegom et al. (2001) Glob. Biogeochem. Cycles 15, 247-263. Millington and Quirk (1961)
    /// Trans. Faraday Soc. 57, 1200-1207. Temperature dependence of the solubility: Sander, Henry's law constants, NIST Chemistry WebBook.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(Nutrient))]
    public class Methane : Model, IStructureDependency
    {
        /// <summary>Structure instance supplied by APSIM.core.</summary>
        [field: NonSerialized]
        public IStructure Structure { private get; set; }

        [Link] private IPhysical physical = null;
        [Link] private ISoilWater soilWater = null;
        [Link] private ISoilTemperature soilTemperature = null;
        [Link(Type = LinkType.Ancestor)] private Nutrient nutrient = null;

        private Plant crop;
        private Root root;
        private Phenology phenology;
        private IFunction stemPopulation;
        private IFunction inSeedbed;
        private int daysInField;
        private double stageAtStart;
        private Fertiliser fertiliser;
        private Floodwater floodwater;
        private List<OrganicPool> pools;

        // Constants of Arah and Kirk (2000) as in DSSAT Methmod.for, at 25 oC.
        private const double secondsPerDay = 86400;
        private const double solubility = 0.03;             // O2 and CH4, mol/m3 water : mol/m3 air
        private const double ch4Saturation = 1.31;          // concentration above which bubbles form, mol/m3 water
        private const double o2Air = 7.76;                  // mol/m3 air
        private const double ch4Air = 7.5e-5;               // mol/m3 air
        private const double o2DiffusionAir = 2.02e-5;      // m2/s
        private const double ch4DiffusionAir = 1.06e-5;     // m2/s
        private const double o2DiffusionWater = 2.00e-9;    // m2/s
        private const double ch4DiffusionWater = 1.49e-9;   // m2/s
        private const double o2Inhibition = 400;            // O2 on CH4 production, m3/mol
        private const double kO2Respiration = 0.22;         // mol/m3
        private const double kO2Oxidation = 0.33;           // mol/m3
        private const double kCH4Oxidation = 0.44;          // mol/m3
        private const double cPerMol = 120;                 // kg C/ha per mol C/m2

        // Conductance of a rice tiller for CH4 at 25 oC (cm3/h) and days after transplanting: read from Fig. A4 of Fumoto et al. (2008).
        private static readonly double[] conductanceDays = { 0, 30, 40, 120 };
        private static readonly double[] conductance = { 6.7, 17, 17, 5.3 };

        // Time relative to the season from transplanting to maturity at panicle initiation, anthesis and maturity of IR72, the cultivar of
        // van Bodegom et al. (2001); mean of the APSIM simulations of the 1994 and 1998 experiments.
        private static readonly string[] stages = { "PanicleInitiation", "Anthesis", "HarvestRipe" };
        private static readonly double[] stageTimes = { 0.33, 0.68, 1 };

        // Compartments of the transport model: 0-2 floodwater, then the soil layers divided into thinner compartments.
        private const int nWater = 3;
        private int n;
        private double[] dz;            // m
        private int[] layerOf;
        private double[] o2;            // concentration in water, mol/m3
        private double[] ch4;           // amount, mol/m2

        /// <summary>Alternative electron acceptors, oxidised, at the start of the simulation (DSSAT default 26.5).</summary>
        [Description("Initial oxidised alternative electron acceptors (mol C equivalent/m3 soil)")]
        public double InitialElectronAcceptors { get; set; } = 26.5;

        /// <summary>Acceptor content above which no CH4 is produced (DSSAT 24).</summary>
        [Description("Electron acceptor content above which no CH4 is produced (mol C equivalent/m3 soil)")]
        public double CriticalElectronAcceptors { get; set; } = 24.0;

        /// <summary>Maximum CH4 production while electron acceptors are present (DSSAT 0.3).</summary>
        [Description("Maximum CH4 production while electron acceptors are present (mol C/m3 soil/d)")]
        public double MaximumProduction { get; set; } = 0.3;

        /// <summary>Oxidation of reduced acceptors in fully aerated soil (MERES 0.06).</summary>
        [Description("Oxidation rate of reduced electron acceptors in aerated soil (/d)")]
        public double ReoxidationRate { get; set; } = 0.06;

        /// <summary>Maximum CH4 oxidation rate (DSSAT 1.5e-5).</summary>
        [Description("Maximum CH4 oxidation rate (mol/m3/s)")]
        public double MaximumOxidation { get; set; } = 1.5e-5;

        /// <summary>Root exudation until flowering (MERES: 0.6 mg C/g root/d, from Lu et al. 1999. Biogeochemistry 47, 203-218).</summary>
        [Description("Root exudation until flowering (mg C/g root/d)")]
        public double ExudationBeforeFlowering { get; set; } = 0.6;

        /// <summary>Root exudation after flowering (MERES: 1.6 mg C/g root/d).</summary>
        [Description("Root exudation after flowering (mg C/g root/d)")]
        public double ExudationAfterFlowering { get; set; } = 1.6;

        /// <summary>Oxidation around the roots at transplanting (van Bodegom et al. 2001: 0.10).</summary>
        [Description("Fraction of the CH4 moving to the roots that is oxidised, minimum (0-1)")]
        public double RhizosphereOxidationMinimum { get; set; } = 0.10;

        /// <summary>Increase to the maximum, between panicle initiation and anthesis (van Bodegom et al. 2001: 0.63; season mean 32 %).</summary>
        [Description("Increase of that fraction when the roots are most active (0-1)")]
        public double RhizosphereOxidationIncrease { get; set; } = 0.63;

        /// <summary>Crop with gas transport through its stems.</summary>
        [Description("Name of the crop that transports gases (rice)")]
        public string CropName { get; set; } = "Rice";

        /// <summary>CH4 emission.</summary>
        [JsonIgnore] [Units("kg C/ha")] public double Emission { get; private set; }

        /// <summary>CH4 emission through the plants.</summary>
        [JsonIgnore] [Units("kg C/ha")] public double PlantEmission { get; private set; }

        /// <summary>CH4 emission as bubbles.</summary>
        [JsonIgnore] [Units("kg C/ha")] public double Ebullition { get; private set; }

        /// <summary>CH4 emission by diffusion from the soil or floodwater surface.</summary>
        [JsonIgnore] [Units("kg C/ha")] public double Diffusion { get; private set; }

        /// <summary>CH4 produced.</summary>
        [JsonIgnore] [Units("kg C/ha")] public double Production { get; private set; }

        /// <summary>CH4 production if no O2 entered the soil.</summary>
        [JsonIgnore] [Units("kg C/ha")] public double PotentialProduction { get; private set; }

        /// <summary>CH4 oxidised.</summary>
        [JsonIgnore] [Units("kg C/ha")] public double Oxidation { get; private set; }

        /// <summary>CH4 leached below the soil profile.</summary>
        [JsonIgnore] [Units("kg C/ha")] public double Leaching { get; private set; }

        /// <summary>CH4 dissolved in the soil and the floodwater.</summary>
        [JsonIgnore] [Units("kg C/ha")] public double Stored { get; private set; }

        /// <summary>Conductance of the crop for CH4.</summary>
        [JsonIgnore] [Units("m/d")] public double PlantConductance { get; private set; }

        /// <summary>Fraction of the CH4 moving to the roots that is oxidised.</summary>
        [JsonIgnore] [Units("0-1")] public double RhizosphereOxidation { get; private set; }

        /// <summary>Carbon available for the reduction of electron acceptors and CH4 production.</summary>
        [JsonIgnore] [Units("kg C/ha")] public double Substrate { get; private set; }

        /// <summary>Carbon exuded by the roots.</summary>
        [JsonIgnore] [Units("kg C/ha")] public double RootCarbon { get; private set; }

        /// <summary>CH4 emission since the start of the simulation.</summary>
        [JsonIgnore] [Units("kg C/ha")] public double CumulativeEmission { get; private set; }

        /// <summary>CH4 emission from transplanting (or emergence) until harvest; keeps the value of the last crop until the next one.</summary>
        [JsonIgnore] [Units("kg CH4/ha")] public double SeasonalEmission { get; private set; }

        /// <summary>Error in the CH4 balance since the start of the simulation.</summary>
        [JsonIgnore] [Units("kg C/ha")] public double BalanceError { get; private set; }

        /// <summary>CH4 emission in the units used in field measurements.</summary>
        [JsonIgnore] [Units("mg CH4/m2/d")] public double Flux => Emission * 16.0 / 12.0 * 100.0;

        /// <summary>Oxidised alternative electron acceptors in each layer.</summary>
        [JsonIgnore] [Units("kg C equivalent/ha")] public double[] Oxidised { get; private set; }

        /// <summary>Reduced alternative electron acceptors in each layer.</summary>
        [JsonIgnore] [Units("kg C equivalent/ha")] public double[] Reduced { get; private set; }

        /// <summary>Concentration of dissolved CH4 in each layer.</summary>
        [JsonIgnore] [Units("mol/m3")] public double[] Concentration { get; private set; }

        /// <summary>Part of each layer without O2.</summary>
        [JsonIgnore] [Units("0-1")] public double[] Anaerobic { get; private set; }

        [EventSubscribe("Commencing")]
        private void OnCommencing(object sender, EventArgs e)
        {
            // Nutrient is a scoped model, so links from inside it do not see the crops and the fertiliser of the zone.
            var soil = nutrient.Parent as INodeModel;
            crop = Structure.FindAll<Plant>(relativeTo: soil).FirstOrDefault(p => p.Name.Equals(CropName, StringComparison.OrdinalIgnoreCase));
            root = crop == null ? null : Structure.FindChild<Root>(relativeTo: crop);
            phenology = crop == null ? null : Structure.FindChild<Phenology>(relativeTo: crop);
            stemPopulation = crop == null ? null : Structure.FindChild<IFunction>("StemPopulation", relativeTo: crop, recurse: true);
            inSeedbed = phenology == null ? null : Structure.FindChild<IFunction>("InSeedbed", relativeTo: phenology);
            if (crop != null && (root == null || stemPopulation == null))
                throw new Exception($"Methane: {CropName} has no Root or no StemPopulation function.");
            fertiliser = Structure.Find<Fertiliser>(relativeTo: soil);
            floodwater = Structure.FindChild<Floodwater>(relativeTo: nutrient);
            pools = Structure.FindChildren<OrganicPool>(relativeTo: nutrient).ToList();
            if (fertiliser != null)
                fertiliser.Fertilised += OnFertilised;
        }

        [EventSubscribe("StartOfSimulation")]
        private void OnStartOfSimulation(object sender, EventArgs e)
        {
            int nLayers = physical.Thickness.Length;
            Oxidised = physical.Thickness.Select(t => InitialElectronAcceptors * t / 1000 * cPerMol).ToArray();
            Reduced = new double[nLayers];
            Concentration = new double[nLayers];
            Anaerobic = new double[nLayers];
            daysInField = 0;

            // Thin compartments at the soil surface, where O2 enters, and thicker ones below.
            var thickness = Enumerable.Repeat(0.0, nWater).ToList();
            var layers = Enumerable.Repeat(-1, nWater).ToList();
            double target = 0.004;
            for (int layer = 0; layer < nLayers; layer++)
            {
                double left = physical.Thickness[layer] / 1000;
                while (left > 1e-9)
                {
                    double size = left < 1.5 * target ? left : target;
                    thickness.Add(size);
                    layers.Add(layer);
                    left -= size;
                    target = Math.Min(0.1, target * 1.25);
                }
            }
            dz = thickness.ToArray();
            layerOf = layers.ToArray();
            n = dz.Length;
            o2 = new double[n];
            ch4 = new double[n];
            CumulativeEmission = SeasonalEmission = BalanceError = Stored = 0;
        }

        [EventSubscribe("EndOfSimulation")]
        private void OnEndOfSimulation(object sender, EventArgs e)
        {
            if (fertiliser != null)
                fertiliser.Fertilised -= OnFertilised;
        }

        /// <summary>Ammonium sulfate adds electron acceptors: 1 SO4 (8 electrons, 2 C) per 2 N, as in DSSAT.</summary>
        private void OnFertilised(object sender, FertiliserApplicationType application)
        {
            if (Oxidised == null || application.FertiliserType != "NH4SO4N")
                return;
            int layer = SoilUtilities.LayerIndexOfDepth(physical.Thickness, Math.Max(application.DepthTop, 0));
            Oxidised[layer] += application.Amount * 12.0 / 14.0;
        }

        /// <summary>Daily calculations, after the soil and the crop have been updated.</summary>
        [EventSubscribe("DoManagementCalculations")]
        private void OnDoManagementCalculations(object sender, EventArgs e)
        {
            int nLayers = physical.Thickness.Length;
            double pond = soilWater.Pond;
            double[] substrate = new double[nLayers];   // kg C/ha/d
            double[] air = new double[nLayers];         // air-filled porosity
            double[] rootShare = new double[nLayers];   // share of the root length in each layer

            // Crop.
            bool growing = crop != null && crop.IsAlive && crop.IsEmerged && (inSeedbed == null || inSeedbed.Value() < 0.5);
            daysInField = growing ? daysInField + 1 : 0;
            if (daysInField == 1)
                stageAtStart = Math.Min(phenology.Stage, phenology.StartStagePhaseIndex(stages[0]) + 0.9);
            RootCarbon = PlantConductance = RhizosphereOxidation = 0;
            if (growing && root.LengthDensity.Length == nLayers)
            {
                for (int i = 0; i < nLayers; i++)
                    rootShare[i] = root.LengthDensity[i] * physical.Thickness[i];
                double total = rootShare.Sum();
                if (total > 0)
                {
                    rootShare = MathUtilities.Divide_Value(rootShare, total);
                    // mg C/g root x g root/m2 / 100 = kg C/ha.
                    RootCarbon = root.Live.Wt * (phenology.Beyond("Anthesis") ? ExudationAfterFlowering : ExudationBeforeFlowering) / 100;
                    // Fig. A4 of Fumoto et al. (2008): 60 % of the conductance of 25 oC at 15 oC and 140 % at 35 oC. cm3/h x 24 / 1e6 = m3/d.
                    double temperature = Enumerable.Range(0, nLayers).Sum(i => rootShare[i] * soilTemperature.Value[i]);
                    PlantConductance = MathUtilities.LinearInterpReal(daysInField, conductanceDays, conductance, out bool _) * 24 / 1e6
                        * Math.Max(0, 1 + 0.04 * (temperature - 25)) * stemPopulation.Value();
                    double time = (RelativeTime() - 0.552) / 0.14;
                    RhizosphereOxidation = RhizosphereOxidationMinimum + RhizosphereOxidationIncrease * Math.Exp(-0.5 * time * time);
                }
            }

            // Substrate and air.
            for (int i = 0; i < nLayers; i++)
            {
                // Nutrient.Catm keeps the surface residue value of the last dry day while the field is flooded; the residue then
                // decomposes in the floodwater.
                double respired = nutrient.Catm[i];
                if (floodwater != null && floodwater.Active)
                    respired = pools.Sum(p => p.Catm[i]) + (i == 0 ? floodwater.ResidueCO2 : 0);
                // NO3 is the first electron acceptor: 5 C for 4 N.
                substrate[i] = Math.Max(0, respired + RootCarbon * rootShare[i] - nutrient.DenitrifiedN[i] * 5.0 / 4.0 * 12.0 / 14.0);
                air[i] = Math.Max(0, physical.SAT[i] - soilWater.SW[i]);
                // Flooded and saturated after the water movement of today: no air, although the crop has taken up water since.
                if (air[i] < 1e-4 || (pond > 0 && (floodwater == null || floodwater.IsAnaerobic(i))))
                    air[i] = 0;
            }
            Substrate = substrate.Sum();
            DoTransport(substrate, air, rootShare, pond);
            if (growing)
                SeasonalEmission = (daysInField == 1 ? 0 : SeasonalEmission) + Emission * 16.0 / 12.0;
        }

        /// <summary>Time relative to the season from transplanting (or emergence) to maturity, from the development stage.</summary>
        private double RelativeTime()
        {
            double[] x = { stageAtStart, 0, 0, 0 }, y = { 0, 0, 0, 0 };
            for (int i = 0; i < stages.Length; i++)
            {
                x[i + 1] = phenology.StartStagePhaseIndex(stages[i]) + 1;
                y[i + 1] = stageTimes[i];
            }
            return MathUtilities.LinearInterpReal(phenology.Stage, x, y, out bool _);
        }

        /// <summary>O2 in the soil, reduction and oxidation of electron acceptors, and production, oxidation and transport of CH4.</summary>
        private void DoTransport(double[] substrate, double[] air, double[] rootShare, double pond)
        {
            Production = Oxidation = PlantEmission = Ebullition = Diffusion = Leaching = 0;
            double before = ch4.Sum();

            // The first compartment in use: the floodwater, or the soil surface when there is none.
            int first = pond > 0.1 ? 0 : nWater;
            for (int i = 0; i < nWater; i++)
            {
                dz[i] = Math.Max(pond, 0) / 1000 / nWater;
                if (first > 0)
                {
                    Diffusion += ch4[i];    // dissolved in the floodwater that has disappeared
                    ch4[i] = 0;
                }
            }

            // Properties of the compartments. Concentrations are those in water, mol/m3.
            double[] capacity = new double[n], conductO2 = new double[n], conductCH4 = new double[n], respiration = new double[n];
            double[] toRoots = new double[n], oxidation = new double[n], saturation = new double[n], m = new double[n];
            double o2Top = o2Air * Solubility(1500, Temperature(first)), ch4Top = ch4Air * Solubility(1600, Temperature(first));
            for (int i = first; i < n; i++)
            {
                int layer = layerOf[i];
                double t = Temperature(i), a = layer < 0 ? 0 : air[layer], w = layer < 0 ? 1 : a > 0 ? soilWater.SW[layer] : physical.SAT[layer];
                double solubilityO2 = Solubility(1500, t), solubilityCH4 = Solubility(1600, t);
                // Diffusion through the air-filled pores (Millington and Quirk) and through the water (Arah and Kirk, equation 8).
                double pores = layer < 0 ? 0 : Math.Pow(a, 10.0 / 3.0) / Math.Pow(physical.SAT[layer], 2);
                conductO2[i] = o2DiffusionAir * pores / solubilityO2 + o2DiffusionWater * w;
                conductCH4[i] = ch4DiffusionAir * pores / solubilityCH4 + ch4DiffusionWater * w;
                capacity[i] = w + a / solubilityCH4;       // amount per m3 for a concentration in water of 1
                saturation[i] = ch4Saturation * Solubility(1600, t) / solubility;
                oxidation[i] = MaximumOxidation * Math.Pow(2, (t - 25) / 10);
                m[i] = ch4[i] / (capacity[i] * dz[i]);
                if (layer >= 0)
                {
                    toRoots[i] = PlantConductance * rootShare[layer] / (physical.Thickness[layer] / 1000) / secondsPerDay;
                    respiration[i] = substrate[layer] / cPerMol / (physical.Thickness[layer] / 1000) / secondsPerDay;
                }
            }
            double leach = Math.Max(0, soilWater.Drainage) / 1000 / secondsPerDay;   // m/s

            // O2: steady state, its store is small compared with the daily flow.
            double[] sink = new double[n], source = new double[n], oxygen = new double[n];
            for (int i = first; i < n; i++)
                oxygen[i] = o2[i];
            for (int iteration = 0; iteration < 500; iteration++)
            {
                for (int i = first; i < n; i++)
                    sink[i] = (respiration[i] / (kO2Respiration + oxygen[i])
                        + 2 * oxidation[i] * m[i] / (kCH4Oxidation + m[i]) / (kO2Oxidation + oxygen[i])) * dz[i];
                double[] solution = Solve(first, conductO2, sink, new double[n], leach, o2Top);
                double change = 0;
                for (int i = first; i < n; i++)
                {
                    change = Math.Max(change, Math.Abs(solution[i] - oxygen[i]));
                    oxygen[i] = 0.5 * (oxygen[i] + solution[i]);
                }
                if (change < 1e-7)
                    break;
            }

            // Electron acceptors and CH4 production in the part of the layer without O2.
            double[] anaerobic = new double[n], production = new double[n];
            int nLayers = air.Length;
            Array.Clear(Anaerobic);
            for (int i = nWater; i < n; i++)
            {
                anaerobic[i] = 1 / (1 + o2Inhibition * oxygen[i]);
                Anaerobic[layerOf[i]] += anaerobic[i] * dz[i] / (physical.Thickness[layerOf[i]] / 1000);
            }
            double[] methane = new double[nLayers];
            for (int i = 0; i < nLayers; i++)
            {
                double volume = physical.Thickness[i] / 1000 * cPerMol;   // kg C/ha per mol C/m3
                double available = substrate[i] * Anaerobic[i];
                double acceptors = Oxidised[i] / volume;
                methane[i] = available / 2;
                if (acceptors > 0)
                    methane[i] = MathUtilities.Bound(MaximumProduction * Anaerobic[i] * (1 - acceptors / CriticalElectronAcceptors) * volume, 0, available / 2);
                double reduction = available - 2 * methane[i];
                if (reduction > Oxidised[i])
                {
                    reduction = Oxidised[i];
                    methane[i] = (available - reduction) / 2;
                }
                // DNDC-Rice: at most 0.18 mmol/kg soil/h at 30 oC.
                methane[i] = Math.Min(methane[i], 0.18 * 24 * physical.BD[i] * Math.Pow(4.6, (soilTemperature.Value[i] - 30) / 10) * Anaerobic[i] * volume);
                double oxidised = ReoxidationRate * Math.Min(1, air[i] / (physical.SAT[i] - physical.LL15[i])) * Reduced[i];
                Oxidised[i] += oxidised - reduction;
                Reduced[i] += reduction - oxidised;
            }
            for (int i = nWater; i < n; i++)
                if (Anaerobic[layerOf[i]] > 0)
                    production[i] = methane[layerOf[i]] / cPerMol / (physical.Thickness[layerOf[i]] / 1000) / secondsPerDay * anaerobic[i] / Anaerobic[layerOf[i]];
            Production = methane.Sum() / cPerMol;

            // CH4: implicit daily step.
            double[] newM = null, loss = new double[n], bubbles = new double[n];
            for (int iteration = 0; iteration < 500; iteration++)
            {
                for (int i = first; i < n; i++)
                {
                    bubbles[i] = m[i] > saturation[i] ? (1 - saturation[i] / m[i]) / secondsPerDay : 0;
                    loss[i] = oxidation[i] * oxygen[i] / (kO2Oxidation + oxygen[i]) / (kCH4Oxidation + m[i]);
                    sink[i] = (toRoots[i] + bubbles[i] + loss[i] + capacity[i] / secondsPerDay) * dz[i];
                    source[i] = (toRoots[i] * ch4Top + production[i]) * dz[i] + ch4[i] / secondsPerDay;
                }
                newM = Solve(first, conductCH4, sink, source, leach, ch4Top);
                double change = 0;
                for (int i = first; i < n; i++)
                {
                    change = Math.Max(change, Math.Abs(newM[i] - m[i]));
                    m[i] = 0.5 * (m[i] + newM[i]);
                }
                if (change < 1e-7)
                    break;
            }

            // Fluxes of the last solution, mol/m2/d, with the rates used in the solution, so that the balance closes.
            for (int i = first; i < n; i++)
            {
                double roots = toRoots[i] * (newM[i] - ch4Top) * dz[i] * secondsPerDay;
                double rhizosphere = Math.Max(0, roots) * RhizosphereOxidation;
                Oxidation += loss[i] * newM[i] * dz[i] * secondsPerDay + rhizosphere;
                PlantEmission += roots - rhizosphere;
                Ebullition += bubbles[i] * newM[i] * dz[i] * secondsPerDay;
                ch4[i] = newM[i] * capacity[i] * dz[i];
                o2[i] = oxygen[i];
            }
            Diffusion += (conductCH4[first] / (0.5 * dz[first]) * (newM[first] - ch4Top) - leach * ch4Top) * secondsPerDay;
            Leaching = leach * newM[n - 1] * secondsPerDay;

            double after = ch4.Sum();
            Production *= cPerMol;
            Oxidation *= cPerMol;
            PlantEmission *= cPerMol;
            Ebullition *= cPerMol;
            Diffusion *= cPerMol;
            Leaching *= cPerMol;
            Stored = after * cPerMol;
            Emission = PlantEmission + Ebullition + Diffusion;
            CumulativeEmission += Emission;
            BalanceError += Production - Oxidation - Emission - Leaching - (after - before) * cPerMol;

            Array.Clear(Concentration);
            for (int i = nWater; i < n; i++)
                Concentration[layerOf[i]] += newM[i] * dz[i] / (physical.Thickness[layerOf[i]] / 1000);
        }

        /// <summary>Temperature of a compartment (oC); the floodwater has the temperature of the top soil layer.</summary>
        private double Temperature(int compartment) => soilTemperature.Value[Math.Max(0, layerOf[compartment])];

        /// <summary>Solubility (mol/m3 water : mol/m3 air) at a temperature, from the enthalpy of solution / gas constant (K).</summary>
        private static double Solubility(double enthalpy, double temperature)
        {
            double kelvin = temperature + 273.15;
            return solubility * kelvin / 298.15 * Math.Exp(enthalpy * (1 / kelvin - 1 / 298.15));
        }

        /// <summary>Solves diffusion, downward flow, first-order losses and sources for one gas (tridiagonal system).</summary>
        private double[] Solve(int first, double[] conduct, double[] sink, double[] source, double flow, double top)
        {
            double[] b = new double[n], c = new double[n], d = new double[n], x = new double[n];
            double above = conduct[first] / (0.5 * dz[first]);
            for (int i = first; i < n; i++)
            {
                double below = i == n - 1 ? 0 : 1 / (0.5 * dz[i] / conduct[i] + 0.5 * dz[i + 1] / conduct[i + 1]);
                b[i] = above + below + flow + sink[i];
                d[i] = source[i];
                c[i] = -below;
                double a = -(above + flow);
                if (i == first)
                    d[i] -= a * top;
                else
                {
                    double f = a / b[i - 1];
                    b[i] -= f * c[i - 1];
                    d[i] -= f * d[i - 1];
                }
                above = below;
            }
            for (int i = n - 1; i >= first; i--)
                x[i] = (d[i] - (i == n - 1 ? 0 : c[i] * x[i + 1])) / b[i];
            return x;
        }
    }
}
