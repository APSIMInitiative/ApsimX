using System;
using System.Collections.Generic;
using System.Linq;
using APSIM.Core;
using APSIM.Numerics;
using APSIM.Shared.Utilities;
using Models.Core;
using Models.Interfaces;
using Models.WaterModel;
using Newtonsoft.Json;

namespace Models.Soils.Nutrients
{
    /// <summary>
    /// Floodwater: the floodwater processes of flooded (ponded) rice fields in the soil nitrogen model. It is a port of the
    /// APSIM Classic Pond module (Gaydon et al., 2012. Eur. J. Agron. 39, 9-24; APSIM Classic Model/Pond/Pond.f90) together with
    /// the flooded-soil parts of the Classic SoilN, SurfaceOM and Fertiliser modules. The floodwater itself (bund height MaxPond,
    /// storage, runoff, evaporation and the puddled plough pan) is simulated by the soil water model (WaterBalance), as in the
    /// Classic SoilWat (max_pond).
    ///
    /// Floodwater chemistry: the floodwater holds urea, NH4 and NO3. Each flooded day the model calculates the floodwater
    /// temperature, the algal activity, algal growth and turnover (algal N fixation) and the one-off immobilisation of floodwater N by
    /// algae, the N lost in runoff, and in 12 two-hourly time steps urea hydrolysis, the floodwater pH and ammonia volatilisation.
    /// Urea, NH4 and NO3 move between the floodwater and the top soil layer by mass flow and by diffusion (NH4 diffusion limited by a
    /// Langmuir isotherm based on the CEC of the top soil layer, from the soil Chemical model). Surface residues decompose in the floodwater, drawing mineral N from the floodwater.
    ///
    /// Flooded soil: soil layers that are saturated while the field is flooded are anaerobic. In anaerobic layers the organic matter
    /// decomposition rates switch to their anaerobic values, the mineralisation water factor is 1 and nitrification stops (Nutrient).
    /// Surface residues decompose with a moisture factor of 0.5 while flooded (SurfaceOrganicMatter). Fertiliser applied at the soil
    /// surface while the field is flooded goes into the floodwater (Fertiliser).
    ///
    /// Nothing happens without floodwater (SoilWater MaxPond = 0, the default), so all other simulations behave exactly as before.
    /// The flooded / non-flooded state is determined every day from the simulated floodwater, so rotations of flooded rice with
    /// dryland crops are supported: a manager sets the SoilWater MaxPond (the bund height) for the rice season and sets it to zero
    /// afterwards.
    ///
    /// Differences from APSIM Classic (corrections of Classic errors; see the documentation):
    /// 1. Residue decomposition in the floodwater is active (Classic never set the number of residues, so residues did not decompose
    ///    while flooded), and the floodwater mineral N available for immobilisation is initialised.
    /// 2. When the floodwater disappears, its urea, NH4 and NO3 move into the top soil layer (Classic kept them in the pond).
    /// 3. Floodwater evaporation is taken from the potential soil evaporation before soil evaporation is calculated (Classic evaporated
    ///    both the floodwater and the soil at the potential rate).
    /// 4. Urea hydrolysis in the floodwater cannot be negative (below 5 oC).
    /// 5. Fluxes between floodwater and soil are limited to the amounts present.
    /// 6. N lost in runoff is the fraction of the floodwater (plus runoff) lost in runoff.
    /// 7. N immobilised by algae is returned (as algal residue) when the algae die or at the end of the flooded period; no
    ///    immobilisation without algae.
    /// 8. The season re-initialisation happens once when the field is flooded again after at least 5 dry days, and algae are sent to
    ///    the surface residues only once.
    /// 9. Anaerobic conditions are determined for each soil layer (saturated and flooded; Gaydon et al. 2012, Fig. 3b), on the same day.
    /// 10. Fertiliser goes into the floodwater when applied at the surface (depth 0) of a flooded field; fertiliser applied below the
    ///     surface goes into the soil (Classic used the ORYZA crop stage and lost fertiliser placed below layer 1 of a flooded field).
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(Nutrient))]
    public class Floodwater : Model, IStructureDependency
    {
        /// <summary>Structure instance supplied by APSIM.core.</summary>
        [field: NonSerialized]
        public IStructure Structure { private get; set; }

        [Link] private IWeather weather = null;
        [Link] private IPhysical physical = null;
        [Link] private Organic organic = null;
        [Link] private Chemical chemical = null;
        [Link(IsOptional = true)] private WaterBalance waterBalance = null;
        [Link(Type = LinkType.Ancestor)] private Nutrient nutrient = null;

        // Found relative to the soil at the start of the simulation (Nutrient is a scoped model, so links from inside it do not
        // see the crops and the surface organic matter of the zone).
        private ISurfaceOrganicMatter surfaceOrganicMatter;
        private List<ICanopy> canopies;

        private ISolute urea;
        private ISolute nh4;
        private ISolute no3;

        // ---- Constants (Pond_read_constants; hard-coded in APSIM Classic) ----
        /// <summary>Fraction of decomposed residue C retained in soil organic matter.</summary>
        private const double efRes = 0.4;
        /// <summary>Fraction of retained residue C that goes to the soil microbial biomass.</summary>
        private const double frResBiom = 0.9;
        /// <summary>C:N ratio of the soil microbial biomass.</summary>
        private const double mcn = 8.0;
        /// <summary>C:N ratio of the humic material formed from residues decomposing in the floodwater.</summary>
        private const double pondCN = 30.0;
        /// <summary>Phosphorus index of algal production (1 = no P limitation; Godwin and Singh 1998).</summary>
        private const double pabPIndex = 1.0;
        /// <summary>Albedo of the floodwater used for the light available to algae.</summary>
        private const double waterAlbedo = 0.1;
        /// <summary>Maximum algal biomass (kg/ha; Roger 1996).</summary>
        private const double maxPAB = 500.0;
        /// <summary>Fraction of C in algae.</summary>
        private const double algalCFraction = 0.4;
        /// <summary>C:N ratio of algae (Roger 1996).</summary>
        private const double algalCN = 8.0;
        /// <summary>Number of dry days that end a flooded season.</summary>
        private const int dryDaysToEndSeason = 5;

        // ---- Parameters ----

        /// <summary>Are algae present in the floodwater?</summary>
        [Description("Are algae present in the floodwater?")]
        public bool AlgaePresent { get; set; } = true;

        /// <summary>Maximum rate of algal growth (kg/ha/d).</summary>
        [Description("Maximum rate of algal growth (kg/ha/d)")]
        [Units("kg/ha/d")]
        public double MaxRatePAB { get; set; } = 150;

        /// <summary>Factor applied to the calculated ammonia loss (NH4 loss fact, Gaydon et al. 2012).</summary>
        [Description("Factor applied to the calculated ammonia volatilisation")]
        public double AmmoniaLossFactor { get; set; } = 0.4;

        /// <summary>A flooded soil layer is anaerobic when its water content is within this amount of saturation (mm/mm).</summary>
        [Description("A flooded soil layer is anaerobic when its water content is within this amount of saturation (mm/mm)")]
        [Units("mm/mm")]
        public double SaturationTolerance { get; set; } = 0.001;

        // ---- State ----
        private double pabMass;
        private double algalTurnover;
        private double algfix;
        private double tmpfon;
        private double yalga;
        private int kill;
        private bool immobil;
        private bool akill;
        private int pondedDays;
        private int countDry;
        private double fph = 7.0;
        private double fuhydr;
        private double pondNH3Conc;
        private bool[] anaerobic;
        private double pendingAlgaeMass;
        private double pendingAlgaeN;

        // ---- Outputs ----

        /// <summary>Is the field flooded today?</summary>
        [JsonIgnore] public bool Active { get; private set; }

        /// <summary>Floodwater depth (mm).</summary>
        [JsonIgnore] [Units("mm")] public double Depth { get; private set; }

        /// <summary>Evaporation from the floodwater (mm).</summary>
        [JsonIgnore] [Units("mm")] public double Evaporation => waterBalance?.PondEvaporation ?? 0;

        /// <summary>Number of consecutive flooded days in this flooded season.</summary>
        [JsonIgnore] public int ConsecutivePondedDays => pondedDays;

        /// <summary>Urea in the floodwater (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double Urea { get; private set; }

        /// <summary>Ammonium in the floodwater (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double NH4 { get; private set; }

        /// <summary>Nitrate in the floodwater (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double NO3 { get; private set; }

        /// <summary>Urea concentration in the floodwater (mg/L).</summary>
        [JsonIgnore] [Units("mg/L")] public double UreaConc => Conc(Urea);

        /// <summary>Ammonium concentration in the floodwater (mg/L).</summary>
        [JsonIgnore] [Units("mg/L")] public double NH4Conc => Conc(NH4);

        /// <summary>Nitrate concentration in the floodwater (mg/L).</summary>
        [JsonIgnore] [Units("mg/L")] public double NO3Conc => Conc(NO3);

        /// <summary>Total mineral N in the floodwater (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double MineralN => Urea + NH4 + NO3;

        /// <summary>Urea hydrolysed in the floodwater today (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double UreaHydrolysed { get; private set; }

        /// <summary>Potential urea hydrolysis rate in the floodwater (/2 h).</summary>
        [JsonIgnore] public double PotentialHydrolysis { get; private set; }

        /// <summary>Floodwater pH (at the end of the day).</summary>
        [JsonIgnore] public double PH => fph;

        /// <summary>Ammonia volatilised from the floodwater today (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double NH3Loss { get; private set; }

        /// <summary>Cumulative ammonia volatilised from the floodwater (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double CumulativeNH3Loss { get; private set; }

        /// <summary>Floodwater N lost in runoff today (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double RunoffN { get; private set; }

        /// <summary>Fertiliser N added to the floodwater today (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double FertiliserN { get; private set; }

        /// <summary>Urea moved from the floodwater into the soil today (mass flow + diffusion, negative upward) (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double UreaInfiltrated { get; private set; }

        /// <summary>Ammonium moved from the floodwater into the soil today (mass flow + diffusion, negative upward) (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double NH4Infiltrated { get; private set; }

        /// <summary>Nitrate moved from the floodwater into the soil today (mass flow + diffusion, negative upward) (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double NO3Infiltrated { get; private set; }

        /// <summary>Floodwater infiltration used for mass flow of solutes (water draining out of soil layer 2) (mm).</summary>
        [JsonIgnore] [Units("mm")] public double Infiltration { get; private set; }

        /// <summary>Photosynthetic algal biomass (kg/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double AlgalMass => pabMass;

        /// <summary>Algal biomass turned over into surface residues today (kg/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double AlgalTurnover => algalTurnover;

        /// <summary>Algal N added to the system today (algal turnover and algae sent to residues) (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double AlgalNFixed { get; private set; }

        /// <summary>Algal activity (0-1).</summary>
        [JsonIgnore] public double AlgalActivity { get; private set; }

        /// <summary>Algal activity yesterday (0-1).</summary>
        [JsonIgnore] public double AlgalActivityYesterday => yalga;

        /// <summary>Nitrogen index of algal activity (0-1).</summary>
        [JsonIgnore] public double Fni { get; private set; }

        /// <summary>Phosphorus index of algal activity (0-1).</summary>
        [JsonIgnore] public double Fpi { get; private set; }

        /// <summary>Temperature index of algal activity.</summary>
        [JsonIgnore] public double Fti { get; private set; }

        /// <summary>Light index of algal activity (0-1).</summary>
        [JsonIgnore] public double Ali { get; private set; }

        /// <summary>Floodwater N immobilised by algae (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double AlgalNImmobilised => algfix;

        /// <summary>Cumulative algal N released after algal death (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double AlgalNReleased => tmpfon;

        /// <summary>Number of consecutive days of declining algal activity.</summary>
        [JsonIgnore] public int AlgalKill => kill;

        /// <summary>Maximum floodwater temperature today (oC).</summary>
        [JsonIgnore] [Units("oC")] public double MaxT { get; private set; }

        /// <summary>Minimum floodwater temperature today (oC).</summary>
        [JsonIgnore] [Units("oC")] public double MinT { get; private set; }

        /// <summary>Mean floodwater temperature today (oC).</summary>
        [JsonIgnore] [Units("oC")] public double MeanT { get; private set; }

        /// <summary>Crop leaf area index used by the floodwater model (largest LAI of the crops).</summary>
        [JsonIgnore] public double LAI { get; private set; }

        /// <summary>Residue C decomposed in the floodwater today (kg/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double ResidueCDecomposed { get; private set; }

        /// <summary>Residue N decomposed in the floodwater today (kg/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double ResidueNDecomposed { get; private set; }

        /// <summary>Residue C from the floodwater added to the soil humic pool today (kg/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double ResidueHumicC { get; private set; }

        /// <summary>Residue C from the floodwater added to the soil microbial biomass today (kg/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double ResidueBiomassC { get; private set; }

        /// <summary>Residue C lost as CO2 from the floodwater today (kg/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double ResidueCO2 { get; private set; }

        /// <summary>Net N mineralised into floodwater NH4 from residues today (negative = immobilised) (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double ResidueNH4Mineralised { get; private set; }

        /// <summary>Floodwater NO3 immobilised by decomposing residues today (negative) (kg N/ha).</summary>
        [JsonIgnore] [Units("kg/ha")] public double ResidueNO3Mineralised { get; private set; }

        /// <summary>
        /// Anaerobic state of each soil layer today (1 = anaerobic: flooded and saturated; 0 = aerobic). Used in the Nutrient
        /// functions, e.g. to switch the organic matter decomposition rates to their anaerobic values.
        /// </summary>
        [JsonIgnore]
        public double[] Anaerobic { get; private set; }

        /// <summary>Aerobic state of each soil layer today (1 - Anaerobic), e.g. to stop nitrification in anaerobic layers.</summary>
        [JsonIgnore]
        public double[] Aerobic { get; private set; }

        /// <summary>Is a soil layer anaerobic today (flooded and saturated)?</summary>
        /// <param name="layer">Layer index.</param>
        public bool IsAnaerobic(int layer)
        {
            return anaerobic != null && layer >= 0 && layer < anaerobic.Length && anaerobic[layer];
        }

        /// <summary>Will fertiliser applied at these depths go into the floodwater?</summary>
        /// <param name="depthTop">Depth of the top of the application (mm).</param>
        /// <param name="depthBottom">Depth of the bottom of the application (mm; -1 = single depth).</param>
        public bool FertiliserGoesToFloodwater(double depthTop, double depthBottom)
        {
            return waterBalance != null && waterBalance.Pond > 0 && depthTop <= 0 && depthBottom <= 0;
        }

        /// <summary>Add fertiliser to the floodwater.</summary>
        /// <param name="soluteName">Solute name (Urea, NH4 or NO3).</param>
        /// <param name="amount">Amount (kg/ha).</param>
        /// <returns>True if the solute was added to the floodwater.</returns>
        public bool AddFertiliser(string soluteName, double amount)
        {
            if (soluteName.Equals("Urea", StringComparison.InvariantCultureIgnoreCase)) Urea += amount;
            else if (soluteName.Equals("NH4", StringComparison.InvariantCultureIgnoreCase)) NH4 += amount;
            else if (soluteName.Equals("NO3", StringComparison.InvariantCultureIgnoreCase)) NO3 += amount;
            else return false;
            FertiliserN += amount;
            return true;
        }

        /// <summary>Concentration in the floodwater (mg/L) of an amount (kg/ha).</summary>
        private double Conc(double kgha)
        {
            return MathUtilities.Divide(kgha * 100.0, Depth, 0.0);
        }

        [EventSubscribe("Commencing")]
        private void OnCommencing(object sender, EventArgs e)
        {
            canopies = Structure.FindAll<ICanopy>(relativeTo: nutrient.Parent as INodeModel).ToList();
            surfaceOrganicMatter = Structure.Find<ISurfaceOrganicMatter>(relativeTo: nutrient.Parent as INodeModel);
            urea = Structure.Find<ISolute>("Urea");
            nh4 = Structure.Find<ISolute>("NH4");
            no3 = Structure.Find<ISolute>("NO3");
            if (urea == null || nh4 == null || no3 == null)
                throw new Exception("The Floodwater model requires the Urea, NH4 and NO3 solutes.");
            anaerobic = new bool[physical.Thickness.Length];
            Anaerobic = new double[anaerobic.Length];
            Aerobic = Enumerable.Repeat(1.0, anaerobic.Length).ToArray();
            pabMass = algalTurnover = algfix = tmpfon = yalga = 0;
            pendingAlgaeMass = pendingAlgaeN = 0;
            kill = pondedDays = countDry = 0;
            immobil = akill = Active = false;
            Urea = NH4 = NO3 = 0;
            Depth = 0;
            fph = 7.0;
            CumulativeNH3Loss = 0;
            ZeroDaily();
        }

        [EventSubscribe("DoDailyInitialisation")]
        private void OnDoDailyInitialisation(object sender, EventArgs e)
        {
            ZeroDaily();
        }

        /// <summary>Pond_zero_daily_variables.</summary>
        private void ZeroDaily()
        {
            ResidueCDecomposed = ResidueNDecomposed = ResidueHumicC = ResidueBiomassC = ResidueCO2 = 0;
            ResidueNH4Mineralised = ResidueNO3Mineralised = 0;
            UreaInfiltrated = NH4Infiltrated = NO3Infiltrated = Infiltration = 0;
            Fni = Ali = Fti = Fpi = AlgalActivity = 0;
            UreaHydrolysed = NH3Loss = RunoffN = FertiliserN = AlgalNFixed = 0;
            algalTurnover = 0;
        }

        /// <summary>
        /// Pond_ActiveCheck: after the soil water movement, find out whether the field is flooded and which soil layers are anaerobic.
        /// Runs before the residue and soil organic matter decomposition of the same day.
        /// </summary>
        [EventSubscribe("DoSolute")]
        private void OnDoSolute(object sender, EventArgs e)
        {
            double depth = waterBalance?.Pond ?? 0;
            bool wasActive = Active;
            if (depth > 0)
            {
                Active = true;
                pondedDays++;
                countDry = 0;
                if (pondedDays == 1)
                    SeasonInit();
            }
            else
            {
                Active = false;
                countDry++;
                if (wasActive)
                    MoveFloodwaterNToSoil();
                if (countDry >= dryDaysToEndSeason && pondedDays > 0)
                {
                    // End of the flooded season: algae (and algal N not yet released) go to the surface residues.
                    SendAlgaeToResidues(pabMass);
                    ReleaseImmobilisedN();
                    pabMass = 0;
                    pondedDays = 0;
                    algalTurnover = 0;
                }
            }
            Depth = depth;

            if (Active)
            {
                double[] sw = waterBalance.SW;
                double[] sat = physical.SAT;
                for (int i = 0; i < anaerobic.Length; i++)
                    anaerobic[i] = sw[i] >= sat[i] - SaturationTolerance;
            }
            else
                Array.Fill(anaerobic, false);
            for (int i = 0; i < anaerobic.Length; i++)
            {
                Anaerobic[i] = anaerobic[i] ? 1 : 0;
                Aerobic[i] = 1 - Anaerobic[i];
            }
        }

        /// <summary>Pond_season_init: called when the field is flooded at the start of a flooded season.</summary>
        private void SeasonInit()
        {
            Fni = 0.1;
            Fpi = 0.5;
            immobil = false;
            akill = false;
            pabMass = 0.0;
            yalga = 0.1;
            algfix = 0.0;
            kill = 0;
            double foci = Math.Min(MathUtilities.Divide(organic.Carbon[0], 3.0, 0.0), 1.0);
            AlgalActivity = Math.Min(0.2, foci);
        }

        /// <summary>
        /// Residue decomposition in the floodwater (Pond_min_residues). Called by SurfaceOrganicMatter instead of the decomposition
        /// into the soil while the field is flooded. Retained residue C goes to the soil microbial biomass and humic pools of the top
        /// layer; the N needed for this comes from the residue N and the floodwater mineral N.
        /// </summary>
        /// <param name="potentialC">Potential residue C decomposition today (kg/ha).</param>
        /// <param name="potentialN">Potential residue N decomposition today (kg/ha).</param>
        /// <returns>The fraction of the potential decomposition that occurs.</returns>
        public double DecomposeResidues(double potentialC, double potentialN)
        {
            double nitTot = NO3 + NH4;
            double cBiomTot = potentialC * efRes * frResBiom;
            double cHumTot = potentialC * efRes * (1.0 - frResBiom);
            double nDemand = MathUtilities.Divide(cBiomTot, mcn, 0.0) + MathUtilities.Divide(cHumTot, pondCN, 0.0);
            double nAvail = nitTot + potentialN;
            double scale = 1.0;
            if (nDemand > nAvail)
                scale = MathUtilities.Bound(MathUtilities.Divide(nitTot, nDemand - potentialN, 0.0), 0.0, 1.0);

            ResidueCDecomposed = potentialC * scale;
            ResidueNDecomposed = potentialN * scale;
            ResidueHumicC = cHumTot * scale;
            ResidueBiomassC = cBiomTot * scale;
            ResidueCO2 = ResidueCDecomposed - ResidueHumicC - ResidueBiomassC;

            double nMin = ResidueNDecomposed - nDemand * scale;
            if (nMin > 0)
                ResidueNH4Mineralised = nMin;
            else if (nMin < 0)
            {
                ResidueNH4Mineralised = -Math.Min(NH4, Math.Abs(nMin));
                nMin -= ResidueNH4Mineralised;
                ResidueNO3Mineralised = -Math.Min(NO3, Math.Abs(nMin));
            }
            NH4 += ResidueNH4Mineralised;
            NO3 += ResidueNO3Mineralised;

            nutrient.Humic.Add(0, ResidueHumicC, MathUtilities.Divide(ResidueHumicC, pondCN, 0.0), 0);
            nutrient.Microbial.Add(0, ResidueBiomassC, MathUtilities.Divide(ResidueBiomassC, mcn, 0.0), 0);
            return scale;
        }

        /// <summary>Pond_ONprocess: the floodwater chemistry of a flooded day (after the soil organic matter decomposition).</summary>
        [EventSubscribe("DoSurfaceOrganicMatterDecomposition")]
        private void OnDoSurfaceOrganicMatterDecomposition(object sender, EventArgs e)
        {
            if (!Active)
                return;

            // Pond_get_daily_variables
            LAI = canopies.Count == 0 ? 0 : Math.Max(0, canopies.Max(c => c.LAI));
            double oc1 = organic.Carbon[0];
            double pondEvap = waterBalance.PondEvaporation;

            TemperatureBalance();
            CalculateDailyVariables(oc1);
            GrowAlgae();
            RunoffLoss();

            for (int timestep = 1; timestep <= 12; timestep++)
            {
                int k = timestep > 6 ? timestep - 6 : 7 - timestep;
                double htmfac = 0.931 + 0.114 * k - 0.0703 * k * k + 0.0053 * k * k * k;
                double ftemp = MinT + htmfac * (MaxT + 2.0 - MinT);
                HydrolyseUrea(ftemp);
                PHBalance(timestep);
                VolatiliseAmmonia(timestep, ftemp, pondEvap);
            }

            MassFlow();
            Diffusion();
        }

        /// <summary>Pond_temperature_balance (Kuwagata 2008 and Buresh, pers. comm.).</summary>
        private void TemperatureBalance()
        {
            MaxT = weather.MaxT + 5.0 * MathUtilities.Divide(8.0 - LAI, 5.0, 0.0);
            MinT = weather.MinT + 2.0;
            MeanT = (MaxT + MinT) / 2.0;
        }

        /// <summary>Pond_calculate_daily_variables: hydrolysis potential, algal activity and the immobilisation of N by algae.</summary>
        private void CalculateDailyVariables(double oc1)
        {
            PotentialHydrolysis = Math.Min(0.008 + 0.005 * oc1, 1.0);

            Fni = Math.Min(MathUtilities.Divide(NH4Conc + NO3Conc, 15.0, 0.0) + 0.10, 1.0);
            Fpi = pabPIndex;
            double frad = weather.Radn * (1.0 - waterAlbedo) * Math.Exp(-0.65 * LAI);
            Ali = 1.0 - Math.Exp(MathUtilities.Divide(-frad, 5.0, 0.0));
            if (MeanT < 30.0)
                Fti = (MeanT - 15.0) * 0.1;
            else
                Fti = 1.0 - (MeanT - 30.0) * 0.05;
            Fti = Math.Min(Fti, 1.0);

            double algact = Math.Max(Math.Min(Math.Min(Fpi, Ali), Math.Min(Fti, Fni)), 0.0);
            if (!AlgaePresent)
                algact = 0;
            AlgalActivity = algact;

            double fldni = NH4 + NO3;
            if (!akill)
            {
                if (!immobil && AlgaePresent)
                {
                    double algaln = Math.Max(fldni, algfix);
                    if (algaln >= algfix && algaln > 0.8)
                    {
                        algaln = Math.Min(algaln, 8.0);
                        Immobilise(algaln, fldni);
                    }
                    else if (kill == 1 && fldni > 0)
                        Immobilise(Math.Min(algaln, fldni), fldni);
                }
                if (yalga <= algact)
                    kill = 0;
                else
                {
                    kill++;
                    if (kill == 2)
                    {
                        akill = true;
                        ReleaseImmobilisedN();
                    }
                }
            }
            yalga = algact;
        }

        /// <summary>One-off immobilisation of floodwater N by algae.</summary>
        private void Immobilise(double algaln, double fldni)
        {
            NO3 -= MathUtilities.Divide(algaln * NO3, fldni, 0.0);
            NH4 -= MathUtilities.Divide(algaln * NH4, fldni, 0.0);
            immobil = true;
            algfix = algaln;
        }

        /// <summary>Return the N immobilised by algae to the system as algal residue.</summary>
        private void ReleaseImmobilisedN()
        {
            if (algfix > 0)
            {
                tmpfon += algfix;
                double mass = algfix * algalCN / algalCFraction;
                AddAlgalResidue(mass, algfix);
                algfix = 0;
            }
        }

        /// <summary>
        /// Algae (and algal N) to the surface residues. The residues are added after today's residue decomposition (as in APSIM
        /// Classic, where Pond published the BiomassRemoved event after SurfaceOM had decomposed its residues).
        /// </summary>
        private void AddAlgalResidue(double mass, double n)
        {
            pendingAlgaeMass += mass;
            pendingAlgaeN += n;
        }

        [EventSubscribe("DoUpdate")]
        private void OnDoUpdate(object sender, EventArgs e)
        {
            if (pendingAlgaeMass > 0 && surfaceOrganicMatter != null)
                surfaceOrganicMatter.Add(pendingAlgaeMass, pendingAlgaeN, 0, "algae", "algae");
            pendingAlgaeMass = pendingAlgaeN = 0;
        }

        /// <summary>Pond_grow_pab: algal growth; algae above the maximum biomass turn over into surface residues.</summary>
        private void GrowAlgae()
        {
            algalTurnover = 0.0;
            pabMass += MaxRatePAB * AlgalActivity;
            if (pabMass > maxPAB)
            {
                algalTurnover = pabMass - maxPAB;
                pabMass = maxPAB;
            }
            if (algalTurnover > 0.0)
                SendAlgaeToResidues(algalTurnover);
        }

        /// <summary>Pond_send_cropchopped_event: algae to surface residues (40 % C, C:N 8; Roger 1996).</summary>
        private void SendAlgaeToResidues(double amount)
        {
            if (amount > 0)
            {
                double n = amount * algalCFraction / algalCN;
                AddAlgalResidue(amount, n);
                AlgalNFixed += n;
            }
        }

        /// <summary>Pond_check_runoff_N: floodwater N lost in runoff, in proportion to the floodwater lost in runoff.</summary>
        private void RunoffLoss()
        {
            double runoff = waterBalance.Runoff;
            double lossFraction = MathUtilities.Bound(MathUtilities.Divide(runoff, Depth + runoff, 0.0), 0.0, 1.0);
            RunoffN = (NO3 + NH4 + Urea) * lossFraction;
            NO3 *= 1 - lossFraction;
            NH4 *= 1 - lossFraction;
            Urea *= 1 - lossFraction;
        }

        /// <summary>Pond_hydrolise_urea: urea hydrolysis in a 2-hour time step.</summary>
        private void HydrolyseUrea(double ftemp)
        {
            double tempfu = MathUtilities.Bound(0.04 * ftemp - 0.2, 0.0, 0.9);
            double ualgct = 0.1 * AlgalActivity;
            fuhydr = Math.Max(PotentialHydrolysis, ualgct) * tempfu * Urea;
            fuhydr = MathUtilities.Bound(fuhydr, 0.0, Urea);
            Urea -= fuhydr;
            NH4 += fuhydr;
            UreaHydrolysed += fuhydr;
        }

        /// <summary>Pond_ph_balance: floodwater pH (algal photosynthesis and urea hydrolysis).</summary>
        private void PHBalance(int timestep)
        {
            double phshift = 0.5 + 2.0 * AlgalActivity;
            if (timestep <= 6 || timestep > 8)
            {
                fph = 7.0 + phshift * Math.Sin(MathUtilities.Divide(3.1412 * timestep, 12.0, 0.0));
                if (fuhydr > 0.05)
                {
                    double fuhydrc = MathUtilities.Divide(fuhydr * 100.0, Depth, 0.0);
                    double fuhydrm = fuhydrc * 0.001 / 14.0;
                    double phfuhyd = Math.Min(10.0, -Math.Log10(fuhydrm));
                    fph += MathUtilities.Divide(Ali * (10.0 - phfuhyd), 10.0, 0.0);
                }
            }
            fph = Math.Max(fph, 7.0);
        }

        /// <summary>Pond_volatilise_ammonia: ammonia volatilisation in a 2-hour time step (Godwin, Singh, Buresh and De Datta 1990; Freney et al. 1981).</summary>
        private void VolatiliseAmmonia(int timestep, double ftemp, double pondEvap)
        {
            // hourly floodwater evaporation
            double hef = Math.Abs(0.1303 * pondEvap * Math.Sin(0.2612 * timestep) + 0.0067675);
            double tk = ftemp + 273.0;
            double nh4Conc = NH4Conc;
            if (timestep <= 6 || timestep > 9 || pondNH3Conc >= nh4Conc)
                pondNH3Conc = MathUtilities.Divide(nh4Conc, 1.0 + Math.Pow(10.0, 0.09018 + MathUtilities.Divide(2729.92, tk, 0.0) - fph), 0.0);
            double pondNH3 = pondNH3Conc * Depth * 0.01;

            double wind = 7.15 * hef;
            if (LAI > 1.0)
                wind = MathUtilities.Divide(5.75 * hef, LAI * 1.5, 0.0);

            double aloghk = 155.559 - MathUtilities.Divide(8621.06, tk, 0.0) - 25.6767 * Math.Log(tk) + 0.035388 * tk;
            double hk = Math.Exp(aloghk);
            double fnh3m = pondNH3Conc * MathUtilities.Divide(0.001, 14.0, 0.0);
            double fnh3p = Math.Max(0.0, MathUtilities.Divide(10.0 * fnh3m, hk, 0.0));

            double amlos = 0;
            if (fnh3p > 0.0)
                amlos = 0.036 * fnh3p + 0.0082 * wind + 0.000036 * fnh3p * fnh3p * wind * Depth;
            if (fnh3p <= 0.0 || pondNH3Conc <= 0.0 || amlos <= 0.0)
                amlos = 0.0;
            pondNH3 = Math.Min(pondNH3, NH4);
            amlos = Math.Min(amlos, pondNH3);
            amlos *= AmmoniaLossFactor;

            NH4 -= amlos;
            NH3Loss += amlos;
            CumulativeNH3Loss += amlos;

            if (timestep == 12)
                pondNH3Conc = 0;
        }

        /// <summary>Pond_move_solutes_down_mass_flow: floodwater solutes move into the soil with the infiltrating water (taken as the water draining out of soil layer 2).</summary>
        private void MassFlow()
        {
            double[] flux = waterBalance.Flux;
            double[] flow = waterBalance.Flow;
            int layer = flux.Length > 1 ? 1 : 0;
            Infiltration = flux[layer] - (flow != null ? flow[layer] : 0);
            double frac = MathUtilities.Bound(MathUtilities.Divide(Infiltration, Depth, 0.0), 0.0, 1.0);
            double dUrea = Urea * frac, dNH4 = NH4 * frac, dNO3 = NO3 * frac;
            Urea -= dUrea; NH4 -= dNH4; NO3 -= dNO3;
            ToSoil(dUrea, dNH4, dNO3);
        }

        /// <summary>Pond_diffusion and Pond_ammonium_isotherm: diffusion of urea, NO3 and NH4 between floodwater and the top soil layer.</summary>
        private void Diffusion()
        {
            double sat1 = physical.SAT[0];
            double soilUreaPPM = urea.ppm[0], soilNO3PPM = no3.ppm[0], soilNH4PPM = nh4.ppm[0];

            // ammonium isotherm (CERES-Rice), with the CEC of the top soil layer (Chemical; estimated from organic C, clay and sand
            // by the soil model when not given)
            double CEC = chemical.CEC != null && chemical.CEC.Length > 0 ? chemical.CEC[0] : double.NaN;
            if (double.IsNaN(CEC) || CEC <= 0)
                throw new Exception("Floodwater: the CEC of the top soil layer is needed. Give the CEC in the soil Chemical model, or the organic carbon and the clay and sand contents (Physical) from which the soil model estimates it.");
            const double A = 1.83;
            double B = 4.1 - Math.Min(4.0, 0.225 * Math.Pow(CEC, 0.65));
            double C = MathUtilities.Divide(soilNH4PPM, 14.0, 0.0) * physical.BD[0];
            if (C <= 0.1)
                C = 0.1;
            double soln = Math.Exp(B * Math.Log(C) - A);
            double diffusableNH4PPM = Math.Min(soln * 14.0, soilNH4PPM);
            double bp1 = 30.0 * (1.0 - Math.Exp(-0.065 * CEC));
            double bpNH4 = Math.Max(Math.Min(C / soln, bp1), 1.0);

            double[] delc = { UreaConc - soilUreaPPM, NO3Conc - soilNO3PPM, NH4Conc - diffusableNH4PPM };
            double[] aqdc = { 1.8, 1.8, 0.8 };
            double[] bps = { 1.0, 1.0, bpNH4 };
            const double delx = 5.0;
            const double timestepsPerDay = 1.0;
            double[] diffn = new double[3];
            for (int s = 0; s < 3; s++)
            {
                double de = MathUtilities.Divide(aqdc[s] * 1.0E-5 * Math.Sqrt(sat1) * sat1, bps[s], 0.0);
                diffn[s] = MathUtilities.Divide(delc[s], delx, 0.0) * de * 360.0 * MathUtilities.Divide(24.0, timestepsPerDay, 0.0);
            }
            diffn[0] = MathUtilities.Bound(diffn[0], -urea.kgha[0], Urea);
            diffn[1] = MathUtilities.Bound(diffn[1], -no3.kgha[0], NO3);
            diffn[2] = MathUtilities.Bound(diffn[2], -nh4.kgha[0], NH4);
            Urea -= diffn[0]; NO3 -= diffn[1]; NH4 -= diffn[2];
            ToSoil(diffn[0], diffn[2], diffn[1]);
        }

        /// <summary>Move floodwater solutes into (positive) or out of (negative) the top soil layer.</summary>
        private void ToSoil(double dUrea, double dNH4, double dNO3)
        {
            int n = physical.Thickness.Length;
            if (dUrea != 0) { var d = new double[n]; d[0] = dUrea; urea.AddKgHaDelta(SoluteSetterType.Other, d); }
            if (dNH4 != 0) { var d = new double[n]; d[0] = dNH4; nh4.AddKgHaDelta(SoluteSetterType.Other, d); }
            if (dNO3 != 0) { var d = new double[n]; d[0] = dNO3; no3.AddKgHaDelta(SoluteSetterType.Other, d); }
            UreaInfiltrated += dUrea;
            NH4Infiltrated += dNH4;
            NO3Infiltrated += dNO3;
        }

        /// <summary>When the floodwater disappears its mineral N moves into the top soil layer.</summary>
        private void MoveFloodwaterNToSoil()
        {
            if (Urea != 0 || NH4 != 0 || NO3 != 0)
                ToSoil(Urea, NH4, NO3);
            Urea = NH4 = NO3 = 0;
        }
    }
}
