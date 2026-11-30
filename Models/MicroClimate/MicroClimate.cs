using System;
using System.Collections.Generic;
using System.Linq;
using APSIM.Core;
using APSIM.Numerics;
using Models.CLEM;
using Models.Core;
using Models.Interfaces;
using Models.Zones;

namespace Models
{

    /// <summary>
    /// The module MICROMET, described here, has been developed to allow the calculation of
    /// potential transpiration for multiple competing canopies that can be either layered or intermingled.
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(Simulation))]
    [ValidParent(ParentType = typeof(Zone))]
    public class MicroClimate : Model
    {
        /// <summary>The clock</summary>
        [Link]
        private IClock clock = null;

        /// <summary>The weather</summary>
        [Link]
        private IWeather weather = null;

        [Link]
        private ICalculateEo eoCalculator = null;

        /// <summary>The sun set angle (degrees)</summary>
        private const double sunSetAngle = 0.0;

        /// <summary>The sun angle for net positive radiation (degrees)</summary>
        private const double sunAngleNetPositiveRadiation = 15;

        /// <summary>List of uptakes</summary>
        private List<MicroClimateZone> microClimatesZones;

        /// <summary>This is the length of time within the day during which evaporation will take place</summary>
        private double dayLengthEvap;

        /// <summary>This is the length of time within the day during which the sun is above the horizon</summary>
        private double dayLengthLight;

        /// <summary>Gets or sets the a_interception.</summary>
        [Description("Multiplier on rainfall to calculate interception losses")]
        [Bounds(Lower = 0.0, Upper = 10.0)]
        [Units("mm/mm")]
        public double a_interception { get; set; }

        /// <summary>Gets or sets the b_interception.</summary>
        [Description("Power on rainfall to calculate interception losses")]
        [Bounds(Lower = 0.0, Upper = 5.0)]
        [Units("-")]
        public double b_interception { get; set; }

        /// <summary>Gets or sets the c_interception.</summary>
        [Description("Multiplier on LAI to calculate interception losses")]
        [Bounds(Lower = 0.0, Upper = 10.0)]
        [Units("mm")]
        public double c_interception { get; set; }

        /// <summary>Gets or sets the d_interception.</summary>
        [Description("Constant value to add to calculate interception losses")]
        [Bounds(Lower = 0.0, Upper = 20.0)]
        [Units("mm")]
        public double d_interception { get; set; }

        /// <summary>Fraction of solar radiation reaching the soil surface that results in soil heating</summary>
        [Description("Fraction of solar radiation reaching the soil surface that results in soil heating")]
        [Bounds(Lower = 0.0, Upper = 1.0)]
        [Units("MJ/MJ")]
        public double SoilHeatFluxFraction { get; set; }

        /// <summary>The minimum height difference between canopies for a new layer to be created (m).</summary>
        [Description("The minimum height difference between canopies for a new layer to be created (m)")]
        [Units("m")]
        public double MinimumHeightDiffForNewLayer { get; set; } = 0.0;

        /// <summary>Height of the tallest canopy.</summary>
        [Units("mm")]
        public double CanopyHeight => microClimatesZones.Max(m =>
                                      {
                                          if (m.Canopies.Count == 0 )
                                              return 0;
                                          else
                                              return m.Canopies.Max(c => c.Canopy.Height);
                                      });

        /// <summary>The fraction of intercepted rainfall that evaporates at night</summary>
        [Description("The fraction of intercepted rainfall that evaporates at night")]
        [Bounds(Lower = 0.0, Upper = 1.0)]
        [Units("0-1")]
        public double NightInterceptionFraction { get; set; }

        /// <summary>Height of the weather instruments</summary>
        [Description("Height of the weather instruments")]
        [Bounds(Lower = 0.0, Upper = 10.0)]
        [Units("m")]
        public double ReferenceHeight { get; set; }

        /// <summary>Shortwave radiation reaching the surface (ie above the residue layer) (MJ/m2)</summary>
        [Description("Shortwave radiation reaching the surface (ie above the residue layer) (MJ/m2)")]
        [Bounds(Lower = 0.0, Upper = 40.0)]
        [Units("MJ/m2")]
        public double[] SurfaceRS
        {
            get
            {
                double[] values = new double[microClimatesZones.Count];
                for (int i = 0; i < microClimatesZones.Count; i++)
                    values[i] = microClimatesZones[i].SurfaceRs;

                return values;
            }
        }

        /// <summary>Gets the amount of precipitation intercepted by the canopy (mm).</summary>
        [Description("Total intercepted precipitation")]
        [Units("mm")]
        public double PrecipitationInterception
        {
            get 
            { 
                if (microClimatesZones == null || microClimatesZones.Count() == 0)
                    return 0;
                else if (microClimatesZones.Count() > 1)
                    throw new Exception("This property cannot be used in a multi-zone simulation");
                return microClimatesZones[0].PrecipitationInterception; 
            }
        }

        /// <summary>Gets the amount of radiation intercepted by the canopy (MJ/m2).</summary>
        [Description("Total intercepted radiation")]
        [Units("MJ/m^2")]
        public double RadiationInterception
        {
            get 
            { 
                if (microClimatesZones == null || microClimatesZones.Count() == 0)
                    return 0;
                else if (microClimatesZones.Count() > 1)
                    throw new Exception("This property cannot be used in a multi-zone simulation");
                else
                    return microClimatesZones[0].RadiationInterception; 
            }
        }

        /// <summary>Gets the amount of radiation intercepted by the green elements of canopy (MJ/m2).</summary>
        [Units("MJ/m^2")]
        public double RadiationInterceptionOnGreen
        {
            get 
            {
                if (microClimatesZones == null || microClimatesZones.Count() == 0)
                    return 0;
                else if (microClimatesZones.Count() > 1)
                    throw new Exception("This property cannot be used in a multi-zone simulation");
                else
                    return microClimatesZones[0].RadiationInterceptionOnGreen;
            }
        }

        /// <summary>Gets the total Penman-Monteith potential evapotranspiration (MJ/m2).</summary>
        [Description("Total Penman-Monteith potential evapotranspiration")]
        [Units("MJ/m^2")]
        public double PetTotal
        {
            get 
            { 
                if (microClimatesZones == null || microClimatesZones.Count() == 0)
                    return 0;
                else if (microClimatesZones.Count() > 1)
                    throw new Exception("This property cannot be used in a multi-zone simulation");
                else
                    return PetRadiationTerm + PetAerodynamicTerm; 
            }
        }

        /// <summary>Gets the radiation term of for the Penman-Monteith PET (mm).</summary>
        [Description("Radiation term of for the Penman-Monteith PET")]
        [Units("mm")]
        public double PetRadiationTerm
        {
            get 
            {
                if (microClimatesZones == null || microClimatesZones.Count() == 0)
                    return 0;
                else if (microClimatesZones.Count() > 1)
                    throw new Exception("This property cannot be used in a multi-zone simulation");
                else
                    return microClimatesZones[0].petr;
            }
        }

        /// <summary>Gets the aerodynamic term of for the Penman-Monteith PET (mm).</summary>
        [Description("Aerodynamic term of for the Penman-Monteith PET")]
        [Units("mm")]
        public double PetAerodynamicTerm
        {
            get 
            {
                if (microClimatesZones == null || microClimatesZones.Count() == 0)
                    return 0;
                else if (microClimatesZones.Count() > 1)
                    throw new Exception("This property cannot be used in a multi-zone simulation");
                else
                    return microClimatesZones[0].peta;
            }
        }

        /// <summary>Gets the fraction of the daytime in which the leaves are dry (0-1).</summary>
        [Description("Fraction of the daytime in which the leaves are dry")]
        [Units("-")]
        public double DryLeafTimeFraction
        {
            get 
            {
                if (microClimatesZones == null || microClimatesZones.Count() == 0)
                    return 0;
                else if (microClimatesZones.Count() > 1)
                    throw new Exception("This property cannot be used in a multi-zone simulation");
                else
                    return microClimatesZones[0].DryLeafFraction;
            }
        }

        /// <summary>Gets the total net radiation, long and short waves (MJ/m2).</summary>
        [Description("Net radiation, long and short waves")]
        [Units("MJ/m^2")]
        public double NetRadiation
        {
            get { return NetShortWaveRadiation + NetLongWaveRadiation; }
        }

        /// <summary>Gets the net short wave radiation (MJ/m2).</summary>
        [Description("Net short wave radiation")]
        [Units("MJ/m^2")]
        public double NetShortWaveRadiation
        {
            get 
            { 
                if (microClimatesZones == null || microClimatesZones.Count() == 0)
                    return 0;
                else if (microClimatesZones.Count() > 1)
                    throw new Exception("This property cannot be used in a multi-zone simulation");
                else
                    return weather.Radn * (1.0 - microClimatesZones[0].Albedo); 
            }
        }

        /// <summary>Gets the net long wave radiation (MJ/m2).</summary>
        [Description("Net long wave radiation")]
        [Units("MJ/m^2")]
        public double NetLongWaveRadiation
        {
            get 
            { 
                if (microClimatesZones == null || microClimatesZones.Count() == 0)
                    return 0;
                else if (microClimatesZones.Count() > 1)
                    throw new Exception("This property cannot be used in a multi-zone simulation");
                else
                    return microClimatesZones[0].NetLongWaveRadiation;
            }
        }

        /// <summary>Gets the flux of heat into the soil (MJ/m2).</summary>
        [Description("Soil heat flux")]
        [Units("MJ/m^2")]
        public double SoilHeatFlux
        {
            get 
            { 
                if (microClimatesZones == null || microClimatesZones.Count() == 0)
                    return 0;
                else if (microClimatesZones.Count() > 1)
                    throw new Exception("This property cannot be used in a multi-zone simulation");
                else
                    return microClimatesZones[0].SoilHeatFlux; 
            }
        }

        /// <summary>Gets the total plant cover (0-1).</summary>
        [Description("Total canopy cover")]
        [Units("-")]
        public double CanopyCover
        {
            get 
            { 
                if (microClimatesZones == null || microClimatesZones.Count() == 0)
                    return 0;
                else if (microClimatesZones.Count() > 1)
                    throw new Exception("This property cannot be used in a multi-zone simulation");
                else
                    return microClimatesZones[0].CanopyCover;
            }
        }

        /// <summary>Gets the green plant cover (0-1).</summary>
        [Description("Green canopy cover")]
        [Units("-")]
        public double CanopyCoverGreen
        {
            get
            {
                if (microClimatesZones == null || microClimatesZones.Count() == 0)
                    return 0;
                else if (microClimatesZones.Count() > 1)
                    throw new Exception("This property cannot be used in a multi-zone simulation");
                else
                    return microClimatesZones[0].GreenCanopyCover;
            }
        }

        /// <summary>The number of canopy layers.</summary>
        [Description("Number of canopy layers")]
        public int NumLayers
        {
            get 
            {
                if (microClimatesZones == null || microClimatesZones.Count() == 0)
                    return 0;
                else if (microClimatesZones.Count() > 1)
                    throw new Exception("This property cannot be used in a multi-zone simulation");
                else
                    return microClimatesZones[0].DeltaZ.Length;
            }
        }

        /// <summary>Called when simulation starts.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The event data.</param>
        [EventSubscribe("StartOfSimulation")]
        private void OnStartOfSimulation(object sender, EventArgs e)
        {
            if (ReferenceHeight < 1 || ReferenceHeight > 10)
                throw new Exception($"Error in microclimate: reference height must be between 1 and 10. Actual value is {ReferenceHeight}");
            microClimatesZones = new List<MicroClimateZone>();
            foreach (Zone newZone in Node.FindChildren<Zone>(relativeTo: Parent as INodeModel, recurse: true).Where(a => a is not ZoneCLEM))
                microClimatesZones.Add(new MicroClimateZone(clock, newZone, MinimumHeightDiffForNewLayer));
            if (microClimatesZones.Count == 0)
                microClimatesZones.Add(new MicroClimateZone(clock, this.Parent as Zone, MinimumHeightDiffForNewLayer));
        }

        /// <summary>Called when the canopy energy balance needs to be calculated.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("DoEnergyArbitration")]
        private void DoEnergyArbitration(object sender, EventArgs e)
        {
            microClimatesZones.ForEach(zone => zone.DailyInitialise(weather));

            dayLengthLight = MathUtilities.DayLength(clock.Today.DayOfYear, sunSetAngle, weather.Latitude);
            dayLengthEvap = MathUtilities.DayLength(clock.Today.DayOfYear, sunAngleNetPositiveRadiation, weather.Latitude);
            // VOS - a temporary kludge to get this running for high latitudes. MicroMet is due for a clean up soon so reconsider then.
            dayLengthEvap = Math.Max(dayLengthEvap, (dayLengthLight * 2.0 / 3.0));

            string canopyType = "BroadAcre";
            foreach (MicroClimateZone ZoneMC in microClimatesZones)
            {
                ZoneMC.IncomingRs = weather.Radn;
                ZoneMC.DoCanopyCompartments();
                if ((ZoneMC.Zone.CanopyType != "BroadAcre")&&(ZoneMC.Zone.CanopyType != null))
                {
                    canopyType = ZoneMC.Zone.CanopyType;
                    ZoneMC.RadiationModel = canopyType;
                }
            }

            if (canopyType == "BroadAcre")
            {
                foreach (MicroClimateZone ZoneMC in microClimatesZones)
                {
                    CalculateLayeredShortWaveRadiation(ZoneMC, weather.Radn);
                }
            }
            else
            {
                MicroClimateZone tallest = new MicroClimateZone(new RectangularZone((microClimatesZones[0].Zone as RectangularZone).Length, 0));
                MicroClimateZone shortest = new MicroClimateZone(new RectangularZone((microClimatesZones[0].Zone as RectangularZone).Length, 0));
                if (microClimatesZones.Count == 1)
                {
                    tallest = microClimatesZones[0];
                }
                else
                {
                    if (microClimatesZones[0].DeltaZ.Sum() > microClimatesZones[1].DeltaZ.Sum())
                    {
                        tallest = microClimatesZones[0];
                        shortest = microClimatesZones[1];
                    }
                    else
                    {
                        tallest = microClimatesZones[1];
                        shortest = microClimatesZones[0];
                    }
                }

                // Any other canopy type (e.g. "") does no short-wave partitioning, as before.
                if (canopyType == "TreeRow" || canopyType == "CropRow" || canopyType == "VineRow")
                    DoReconciledRowShortWaveRadiation(tallest, shortest, canopyType);
            }

            // Light distribution is now complete so calculate remaining micromet equations
            foreach (MicroClimateZone zoneMC in microClimatesZones)
            {
                zoneMC.CalculateEnergyTerms(zoneMC.SoilWater.Salb);
                zoneMC.CalculateLongWaveRadiation(dayLengthLight, dayLengthEvap);
                zoneMC.CalculateSoilHeatRadiation(SoilHeatFluxFraction);
                zoneMC.CalculateGc(dayLengthEvap);
                zoneMC.CalculateGa(ReferenceHeight);
                zoneMC.CalculateInterception(a_interception, b_interception, c_interception, d_interception);
                zoneMC.CalculatePM(dayLengthEvap, NightInterceptionFraction);
                zoneMC.CalculateOmega();
                zoneMC.SetCanopyEnergyTerms();
                zoneMC.SoilWater.Eo = eoCalculator.Calculate(zoneMC);
                //zoneMC.SoilWater.CoverTotal = 1-MathUtilities.Divide((zoneMC.SurfaceRs),zoneMC.IncomingRs,0);
            }
        }

        /// <summary>
        /// Short-wave radiation partitioning for two-zone row systems (TreeRow, CropRow and VineRow). It replaces the
        /// former DoTreeRowCropShortWaveRadiation, DoStripCropShortWaveRadiation and DoVineStripShortWaveRadiation
        /// methods (the "legacy" methods in the comments below) and reproduces their outputs bit for bit.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Stages: (1) clear outputs and check zones, (2) TreeRow area conventions, (3) empty canopies,
        /// (4) interception kernel, (5) allocation to canopy layers and soil.
        /// </para>
        /// <para>
        /// Every kernel returns the same contract, in MJ per m2 of each zone (TreeRow tree-zone interception: per m2 of
        /// simulation area): radiation intercepted in the tall zone, reaching the tall zone's soil, and either
        /// intercepted in and reaching the soil of the short zone, or (TreeRow) incident on the short zone's canopy.
        /// The kernels keep the legacy operation order, so results are identical in every bit, not just to rounding:
        /// small rounding differences can be amplified by feedbacks in long simulations (e.g. grazing).
        /// CropRow: closed-form two-layer strip solution. VineRow: blend of a homogeneous and a compressed hedgerow,
        /// with a second geometry (Ht - Hs) for transmission. TreeRow: sequential budget over the simulation area.
        /// </para>
        /// <para>
        /// The kernels, the K and LAI inputs, the layer allocation rule, the energy balance check and the TreeRow area
        /// conventions differ by canopy type because the legacy methods differ. Unifying them changes outputs and
        /// needs scientific decisions (LAI basis, gap mixing, layer allocation, energy balance).
        /// </para>
        /// </remarks>
        /// <param name="tall">The zone containing the tallest canopy.</param>
        /// <param name="shortZone">The other zone. A zero-width placeholder when the simulation has only one zone.</param>
        /// <param name="canopyType">The zone canopy type (TreeRow, CropRow or VineRow).</param>
        private void DoReconciledRowShortWaveRadiation(MicroClimateZone tall, MicroClimateZone shortZone, string canopyType)
        {
            bool treeRow = canopyType == "TreeRow";
            bool cropRow = canopyType == "CropRow";
            bool vineRow = canopyType == "VineRow";
            if (!treeRow && !cropRow && !vineRow)
                throw new Exception($"Unknown row canopy type '{canopyType}' in microclimate.");
            double radn = weather.Radn;

            // ---- Stage 1: clear outputs and check zones ----
            foreach (MicroClimateZone zone in new[] { tall, shortZone })
                foreach (MicroClimateCanopy c in zone.Canopies)
                    if (c.Rs != null)
                        Array.Clear(c.Rs, 0, c.Rs.Length);

            RectangularZone tallRect = tall.Zone as RectangularZone;
            RectangularZone shortRect = shortZone.Zone as RectangularZone;
            if (tallRect == null || shortRect == null)
                throw new Exception("Row canopy radiation models require rectangular zones.");
            double Wt = tallRect.Width;                 // tall zone width (m)
            double Ws = shortRect.Width;                // short zone width (m); 0 for the single-zone placeholder
            double Ht = tall.DeltaZ.Sum();              // top of the tall canopy (m), from the layer structure
            double Hs = shortZone.DeltaZ.Sum();         // top of the short canopy (m)

            // ---- Stage 2: TreeRow area conventions (used by CalculateEnergyTerms and SetCanopyEnergyTerms) ----
            double tallAreaM2 = 0.0, shortAreaM2 = 0.0, simulationAreaM2 = 0.0;
            if (treeRow)
            {
                if (tallRect.Length != shortRect.Length)
                    throw new Exception("Tree row radiation interception requires the tree and alley zone lengths to be the same.");
                tallAreaM2 = tallRect.Area * 10000;     // ha to m2
                tall.AreaM2 = tallAreaM2;
                shortAreaM2 = shortRect.Area * 10000;
                shortZone.AreaM2 = shortAreaM2;
                simulationAreaM2 = tallAreaM2 + shortAreaM2;
                tall.IncomingRs = tallAreaM2 * radn;    // MJ, not MJ/m2 (legacy convention)
                shortZone.IncomingRs = shortAreaM2 * radn;
            }

            // ---- Stage 3: empty canopies: all radiation reaches the soil (TreeRow: through any alley layers) ----
            // A single zone needs no special case: it arrives with a zero-width placeholder short zone, and each
            // kernel follows the legacy algebra (finite for the tall zone in TreeRow and in VineRow with a crown
            // narrower than the zone, NaN in CropRow). The caller discards the placeholder's outputs.
            if (treeRow ? !(Ht > 0 || Hs > 0) : !(Ht > 0))
            {
                tall.SurfaceRs = radn;
                if (treeRow)
                    CalculateLayeredShortWaveRadiation(shortZone, radn);
                else
                    shortZone.SurfaceRs = radn;
                return;
            }

            // ---- Stage 4: interception kernel. Results in MJ per m2 of each zone ----
            double tallInterceptedRs;           // intercepted in the tall zone (TreeRow: per m2 of simulation)
            double tallSoilRs;                  // reaching the tall zone's soil
            double shortInterceptedRs = 0.0;    // intercepted in the short zone (CropRow, VineRow)
            double shortSoilRs = 0.0;           // reaching the short zone's soil (CropRow, VineRow)
            double shortIncidentRs = 0.0;       // incident on the short zone's canopy (TreeRow)

            if (cropRow)
            {
                // Two strips, each canopy filling its strip from the ground; the tall strip is split at the short
                // canopy's height into a top layer and a bottom layer. K from each strip's first canopy.
                double Ft = Wt / (Wt + Ws);                                  // fraction of space in the tall strip
                double Fs = Ws / (Wt + Ws);                                  // fraction of space in the short strip
                double LAIt = tall.LAItotsum.Sum();
                double LAIs = shortZone.LAItotsum.Sum();
                double Kt = tall.Canopies.Count > 0 ? tall.Canopies[0].Ktot : 0.0;
                double Ks = shortZone.Canopies.Count > 0 ? shortZone.Canopies[0].Ktot : 0.0;
                double Httop = Ht - Hs;                                      // depth of the top layer (m)
                double LAIttop = Httop / Ht * LAIt;                          // uniform leaf area density with height
                double LAItbot = LAIt - LAIttop;
                double LAIttophomo = Ft * LAIttop;                           // top layer spread over all ground
                double Ftblack = ViewFactor(Httop, Wt);
                double Fsblack = ViewFactor(Httop, Ws);
                double Tt = Ft * (Ftblack * Math.Exp(-Kt * LAIttop)
                          + Ft * (1 - Ftblack) * Math.Exp(-Kt * LAIttophomo))
                          + Fs * Ft * (1 - Fsblack) * Math.Exp(-Kt * LAIttophomo);   // to the bottom of the top layer, tall strip
                double Ts = Fs * (Fsblack + Fs * (1 - Fsblack) * Math.Exp(-Kt * LAIttophomo))
                          + Ft * Fs * ((1 - Ftblack) * Math.Exp(-Kt * LAIttophomo));  // to the bottom of the top layer, short strip
                double Intttop = 1 - Tt - Ts;
                double Inttbot = (Tt * (1 - Math.Exp(-Kt * LAItbot)));
                double Soilt = (Tt * (Math.Exp(-Kt * LAItbot)));
                double Ints = Ts * (1 - Math.Exp(-Ks * LAIs));
                double Soils = Ts * (Math.Exp(-Ks * LAIs));
                double energyBalance = Intttop + Inttbot + Soilt + Ints + Soils;
                if (Math.Abs(1 - energyBalance) > 0.001)
                    throw (new Exception("Energy Balance not maintained in strip crop light interception model"));
                tallInterceptedRs = radn * (Intttop + Inttbot) / Ft;
                tallSoilRs = radn * Soilt / Ft;
                shortInterceptedRs = radn * Ints / Fs;
                shortSoilRs = radn * Soils / Fs;
            }
            else if (vineRow)
            {
                // Hedgerow of width CWt and depth CDt; LAI rescaled from zone ground to the crown footprint and the
                // open inter-row. Interception blends a homogeneous and a compressed row, weighted by view factors
                // on the crown depth; transmission uses the height above the inter-row canopy (trunk, cordon and post
                // shading). Not energy conserving and not checked.
                double CDt = tall.Canopies[0].Canopy.Depth / 1000;                  // crown depth (m)
                double CWt = Math.Max(tall.Canopies[0].Canopy.Width, 10) / 1000;    // crown width (m), at least 10 mm
                double WaOp = Ws + Wt - CWt;                                         // open inter-row (m)
                double Ft = CWt / (Wt + Ws);                                         // crown fraction of the ground
                double Fs = WaOp / (Wt + Ws);                                        // open fraction of the ground
                double LAIt = tall.LAItotsum.Sum() * Wt / CWt;
                double LAIs = shortZone.LAItotsum.Sum() * Ws / WaOp;
                double Kt = 0;
                if (tall.Canopies.Count > 0 & LAIt > 0)
                    Kt = tall.Canopies[0].Ktot;
                double Ka = 0;
                if (shortZone.Canopies.Count > 0 & LAIs > 0)
                    Ka = shortZone.Canopies[0].Ktot;
                double Httop = Ht - Hs;
                double LAIthomo = Ft * LAIt;
                double fhomo = 1 - Math.Exp(-Kt * LAIthomo);
                double fcompr = (1 - Math.Exp(-Kt * LAIt)) * CWt / WaOp;
                double IPblackt = ViewFactor(CDt, WaOp);
                double IRblackt = ViewFactor(CDt, CWt);
                double SPt = IPblackt + (1 - IPblackt) * Math.Exp(-Kt * LAIthomo);
                double SRt = IRblackt * Math.Exp(-Kt * LAIt) + (1 - IRblackt) * Math.Exp(-Kt * LAIthomo);
                double W = 0;
                if (tall.Canopies.Count > 0 & LAIt > 0 & Kt > 0)
                    W = (SPt - SRt) / (1 - Math.Exp(-Kt * LAIt));
                double ftop = fhomo * (1 - W) + fcompr * W;
                double IPblackb = ViewFactor(Httop, WaOp);
                double IRblackb = ViewFactor(Httop, CWt);
                double SPb = IPblackb + (1 - IPblackb) * Math.Exp(-Kt * LAIthomo);
                double SRb = IRblackb * Math.Exp(-Kt * LAIt) + (1 - IRblackb) * Math.Exp(-Kt * LAIthomo);
                double Soilt = SRb * Ft;
                double Intttop = ftop;
                double Ints = SPb * (1 - Math.Exp(-Ka * LAIs)) * Fs;
                double Soils = SPb * (Math.Exp(-Ka * LAIs)) * Fs;
                Ft = (Wt) / (Wt + Ws);                                               // back to zone ground fractions
                Fs = (Ws) / (Wt + Ws);
                tallInterceptedRs = radn * Intttop / Ft;
                tallSoilRs = radn * Soilt / Ft;
                shortInterceptedRs = radn * Ints / Fs;
                shortSoilRs = radn * Soils / Fs;
            }
            else
            {
                // Sequential budget in MJ over the simulation area: crown top, crown sides (radiation entering the
                // gap that meets the crown walls, at full crown LAI), tree-zone soil (shaded by the alley crop), and
                // the remainder to the alley. The tree is the canopy with a clear trunk (Depth < Height).
                double TreeCanopyDepth = 0;
                double TreeCanopyWidth = 0;
                foreach (MicroClimateCanopy c in tall.Canopies)
                    if (c.Canopy.Depth < c.Canopy.Height)
                    {
                        if (TreeCanopyDepth > 0.0)
                            throw new Exception("Can't have two tree canopies");
                        TreeCanopyDepth = c.Canopy.Depth / 1000;
                        TreeCanopyWidth = c.Canopy.Width / 1000;
                    }
                if (shortAreaM2 > 0)
                    TreeCanopyWidth = Math.Min(TreeCanopyWidth, Wt + Ws);           // not capped for a single zone
                double TreeCanopyArea = TreeCanopyWidth * Math.Min(TreeCanopyWidth, tallRect.Length);   // one crown per zone length
                double TreeCanopyBaseHeight = Ht - TreeCanopyDepth;
                tall.SimulationAreaM2 = simulationAreaM2;
                shortZone.SimulationAreaM2 = simulationAreaM2;
                if ((Hs > TreeCanopyBaseHeight) & (tall.DeltaZ.Length > 1))
                    throw (new Exception("Height of the alley canopy must not exceed the base height of the tree canopy"));
                double SimulationWidth = Wt + Ws;
                double TreeZoneCanopyOverlap = Math.Min(TreeCanopyWidth - Wt, Ws);
                double TreeCanopyGap = Ws - TreeZoneCanopyOverlap;
                double TreeCanopyLAI = tall.LAItotsum.Sum();                         // all tree-zone canopies
                double Kt = tall.layerKtot[tall.layerKtot.Length - 1];               // K of the tree zone's top layer
                double FpassingTreeBB = 0;
                if (TreeCanopyGap > 0)
                    FpassingTreeBB = ViewFactor(TreeCanopyDepth, TreeCanopyGap);
                double FtransTree = Math.Exp(-Kt * TreeCanopyLAI);
                double FpassingCropBB = ViewFactor(Hs, Wt);
                double IncidentRadn = Math.Max(simulationAreaM2, TreeCanopyArea) * radn;
                double TreeCanopyTopRadInt = IncidentRadn * Math.Min(1, TreeCanopyArea / simulationAreaM2) * (1 - FtransTree);
                double TreeCanopySideRadInt = IncidentRadn * TreeCanopyGap / SimulationWidth * (1 - FpassingTreeBB) * (1 - FtransTree);
                double TreeCanopyRadInt = TreeCanopyTopRadInt + TreeCanopySideRadInt;   // MJ
                double RadnRemaining = IncidentRadn - TreeCanopyRadInt;
                double RowZoneUnderStorySoilRad = RadnRemaining * Wt / Math.Max(SimulationWidth, TreeCanopyWidth) * FpassingCropBB;
                RadnRemaining -= RowZoneUnderStorySoilRad;
                tallInterceptedRs = TreeCanopyRadInt / simulationAreaM2;
                tallSoilRs = RowZoneUnderStorySoilRad / tallAreaM2;
                shortIncidentRs = RadnRemaining / shortAreaM2;
            }

            // ---- Stage 5: allocation to layers and soil ----
            tall.SurfaceRs = tallSoilRs;
            if (cropRow)
            {
                // Everything to layer 0 of the first canopy in each strip.
                if (tall.Canopies.Count > 0)
                    tall.Canopies[0].Rs[0] = tallInterceptedRs;
                if (shortZone.Canopies.Count > 0 && shortZone.Canopies[0].Rs != null && shortZone.Canopies[0].Rs.Length > 0)
                    shortZone.Canopies[0].Rs[0] = shortInterceptedRs;
                shortZone.SurfaceRs = shortSoilRs;
            }
            else if (vineRow)
            {
                // Everything to the top layer, shared across canopies by LAI x K.
                AllocateToTopLayer(tall, tallInterceptedRs);
                AllocateToTopLayer(shortZone, shortInterceptedRs);
                shortZone.SurfaceRs = shortSoilRs;
            }
            else
            {
                // Tree-zone interception to layer 1, split by Ftot[1], per m2 of simulation area (SetCanopyEnergyTerms
                // multiplies by SimulationAreaM2). The alley is a layered canopy.
                for (int j = 0; j <= tall.Canopies.Count - 1; j++)
                    tall.Canopies[j].Rs[1] = tallInterceptedRs * tall.Canopies[j].Ftot[1];
                CalculateLayeredShortWaveRadiation(shortZone, shortIncidentRs);
            }

            // 2-D view factor (crossed strings): the fraction of radiation entering the top of a gap of the given
            // width that reaches the bottom of opaque walls of the given height. Same expression and operation order as
            // the legacy methods, unguarded: a zero width gives NaN, as in legacy.
            static double ViewFactor(double height, double width)
            {
                return (Math.Sqrt(Math.Pow(height, 2) + Math.Pow(width, 2)) - height) / width;
            }

            // Legacy VineRow layer loop: Rint = Rin then Rin -= Rint, so for finite input everything lands in the top
            // layer, shared across canopies by LAI x K. Non-finite input throws or propagates exactly as legacy.
            static void AllocateToTopLayer(MicroClimateZone zone, double intercepted)
            {
                double Rint = 0;
                double Rin = intercepted;
                for (int i = zone.numLayers - 1; i >= 0; i += -1)
                {
                    if (double.IsNaN(Rint))
                        throw new Exception("Bad Radiation Value in Light partitioning");
                    Rint = Rin;
                    for (int j = 0; j <= zone.Canopies.Count - 1; j++)
                        zone.Canopies[j].Rs[i] = Rint * MathUtilities.Divide(zone.Canopies[j].Ftot[i] * zone.Canopies[j].Ktot, zone.layerKtot[i], 0.0);
                    Rin -= Rint;
                }
            }
        }

        /// <summary>
        /// Calculates interception of short wave by canopy compartments
        /// </summary>
        private void CalculateLayeredShortWaveRadiation(MicroClimateZone ZoneMC, double Rin)
        {
            // Perform Top-Down Light Balance
            // ==============================
            double Rint = 0;
            for (int i = ZoneMC.numLayers - 1; i >= 0; i += -1)
            {
                if (double.IsNaN(Rint))
                    throw new Exception("Bad Radiation Value in Light partitioning");
                if (ZoneMC.LAItotsum[i] > 0)
                { }
                Rint = Rin * (1.0 - Math.Exp(-ZoneMC.layerKtot[i] * ZoneMC.LAItotsum[i]));
                for (int j = 0; j <= ZoneMC.Canopies.Count - 1; j++)
                    ZoneMC.Canopies[j].Rs[i] = Rint * MathUtilities.Divide(ZoneMC.Canopies[j].Ftot[i] * ZoneMC.Canopies[j].Ktot, ZoneMC.layerKtot[i], 0.0);
                Rin -= Rint;
            }
            ZoneMC.SurfaceRs = Rin;
        }
    }
}