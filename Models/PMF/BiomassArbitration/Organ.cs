using APSIM.Core;
using APSIM.Numerics;
using APSIM.Shared.Utilities;
using BruTile;
using Models.Core;
using Models.Interfaces;
using Models.PMF.Interfaces;
using Models.Zones;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using Zone = Models.Core.Zone;

namespace Models.PMF
{

    /// <summary>
    /// This is the basic organ class that contains biomass structures and transfers
    /// </summary>
    [Serializable]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    [ValidParent(ParentType = typeof(Plant))]

    public class Organ : Model, IOrgan, IHasDamageableBiomass, IStructureDependency
    {
        /// <summary>Structure instance supplied by APSIM.core.</summary>
        [field: NonSerialized]
        public IStructure Structure { private get; set; }


        /// <summary>Harvest the organ.</summary>
        /// <returns>The amount of biomass (live+dead) removed from the plant (g/m2).</returns>
        public double Harvest()
        {
            return RemoveBiomass();
        }

        /// <summary>
        /// Maintenance respiration.
        /// </summary>
        [JsonIgnore]
        public double MaintenanceRespiration { get { return 0; } }

        /// <summary>A list of material (biomass) that can be damaged.</summary>
        public IEnumerable<DamageableBiomass> Material
        {
            get
            {
                Biomass matLive = Live.ToBiomass;
                Biomass matDead = Dead.ToBiomass;
                yield return new DamageableBiomass($"{Parent.Name}.{Name}", matLive, true);
                yield return new DamageableBiomass($"{Parent.Name}.{Name}", matDead, false);
            }
        }

        ///1. Links
        ///--------------------------------------------------------------------------------------------------

        /// <summary>The parent plant</summary>
        [Link(Type = LinkType.Ancestor)]
        public Plant parentPlant = null;

        /// <summary>The senescence rate function</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("/d")]
        public IFunction senescenceRate = null;

        /// <summary>The detachment rate function</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("/d")]
        private IFunction detachmentRate = null;

        /// <summary>Wt in each pool when plant is initialised</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("g/plant")]
        public IFunction InitialWt = null;

        /// <summary>The proportion of biomass respired each day</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("/d")]
        private IFunction TotalCarbonDemand = null;

        ///<summary>The proportion of biomass respired each day</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("/d")]
        private Respiration respiration = null;

        /// <summary>The list of nurtients to arbitration</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        public OrganNutrientDelta Carbon = null;

        /// <summary>The list of nurtients to arbitration</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        public OrganNutrientDelta Nitrogen = null;

        [Link]
        private Clock clock = null;

        ///2. Private And Protected Fields
        /// -------------------------------------------------------------------------------------------------

        private double startLiveC { get; set; }
        private double startDeadC { get; set; }
        private double startLiveN { get; set; }
        private double startDeadN { get; set; }
        private double startLiveWt { get; set; }
        private double startDeadWt { get; set; }

        private bool removeBiomass { get; set; }
        private bool resetOrganTomorrow { get; set; }

        private double simArea { get; set; }
        private DimensionsOverZones dimensionsOverZones { get; set; }

        ///3. The Constructor
        /// -------------------------------------------------------------------------------------------------

        /// <summary>Organ constructor</summary>
        public Organ()
        {
        }

        ///4. Public Events And Enums
        /// -------------------------------------------------------------------------------------------------
        /// <summary> The organs uptake object if it has one</summary>
        ///
        ///5. Public Properties
        /// --------------------------------------------------------------------------------------------------

        /// <summary>Interface to uptakes</summary>
        public IWaterNitrogenUptake WaterNitrogenUptakeObject
        {
            get
            {
                return Structure.FindChild<IWaterNitrogenUptake>();
            }
        }

        /// <summary> The canopy object </summary>
        public IHasWaterDemand CanopyObjects
        {
            get
            {
                return Structure.FindChild<IHasWaterDemand>();
            }
        }

        /// <summary>
        /// Object that contains root specific functionality.  Only present if the organ is representing a root
        /// </summary>
        ///  [JsonIgnore]
        public RootNetwork RootNetworkObject { get; set; }

        /// <summary>The Carbon concentration of the organ</summary>
        [Description("Carbon concentration")]
        [Units("g/g")]
        public double Cconc { get; set; } = 0.4;

        /// <summary>Gets a value indicating whether the biomass is above ground or not</summary>
        [Description("Is organ above ground?")]
        public bool IsAboveGround { get; set; } = true;

        /// <summary>The live biomass</summary>
        public OrganNutrientsState Live { get; private set; }

        /// <summary>The dead biomass</summary>
        public OrganNutrientsState Dead { get; private set; }

        /// <summary>Gets the total biomass</summary>
        [JsonIgnore]
        public OrganNutrientsState Total { get { return Live + Dead; } }

        /// <summary>Gets the biomass reallocated from senescing material</summary>
        [JsonIgnore]
        public OrganNutrientsState ReAllocated { get; private set; }

        /// <summary>Gets the biomass reallocated from senescing material</summary>
        [JsonIgnore]
        public OrganNutrientsState ReTranslocated { get; private set; }

        /// <summary>Gets the biomass allocated (represented actual growth)</summary>
        [JsonIgnore]
        public OrganNutrientsState Allocated { get; private set; }

        /// <summary>Gets the biomass demanded for growth (represented actual growth)</summary>
        [JsonIgnore]
        public OrganNutrientsState Demand { get; private set; }

        /// <summary>Gets the biomass senesced (transferred from live to dead material)</summary>
        [JsonIgnore]
        public OrganNutrientsState Senesced { get; private set; }

        /// <summary>Gets the biomass detached (sent to soil/surface organic matter)</summary>
        [JsonIgnore]
        public OrganNutrientsState Detached { get; private set; }

        /// <summary>Gets the biomass removed from the system (harvested, grazed, etc.)</summary>
        [JsonIgnore]
        public OrganNutrientsState LiveRemoved { get; private set; }

        /// <summary>Gets the biomass removed from the system (harvested, grazed, etc.)</summary>
        [JsonIgnore]
        public OrganNutrientsState DeadRemoved { get; private set; }

        /// <summary>Gets the biomass removed from the plant and passed to the residue (harvested, grazed, etc.)</summary>
        [JsonIgnore]
        public OrganNutrientsState LiveToResidues { get; private set; }

        /// <summary>Gets the biomass removed from the plant and passed to the residue(harvested, grazed, etc.)</summary>
        [JsonIgnore]
        public OrganNutrientsState DeadToResidues { get; private set; }

        /// <summary>The amount of carbon respired</summary>
        [JsonIgnore]
        public OrganNutrientsState Respired { get; private set; }

        /// <summary>total demand for the day</summary>
        [JsonIgnore]
        public double totalCarbonDemand { get; private set; }

        /// <summary>Rate of senescence for the day</summary>
        [JsonIgnore]
        public double SenescenceRate { get; private set; }

        /// <summary>the detachment rate for the day</summary>
        [JsonIgnore]
        public double DetachmentRate { get; private set; }

        /// <summary>Gets the maximum N concentration.</summary>
        [JsonIgnore]
        [Units("g/g")]
        public double MaxNConc { get; private set; }

        /// <summary>Gets the minimum N concentration.</summary>
        [JsonIgnore]
        [Units("g/g")]
        public double MinNConc { get; private set; }

        /// <summary>Gets the minimum N concentration.</summary>
        [JsonIgnore]
        [Units("g/g")]
        public double CritNConc { get; private set; }

        /// <summary>Gets the total (live + dead) dry matter weight (g)</summary>
        [JsonIgnore]
        [Units("g")]
        public double Wt
        {
            get
            {
                return Live != null ? Live.Wt + Dead.Wt : 0.0;
            }
        }

        /// <summary>Gets the total (live + dead) carbon weight (g)</summary>
        [JsonIgnore]
        [Units("g")]
        public double C
        {
            get
            {
                return Live != null ? Live.Carbon.Total + Dead.Carbon.Total : 0.0;
            }
        }

        /// <summary>Gets the total (live + dead) N amount (g)</summary>
        [JsonIgnore]
        [Units("g")]
        public double N
        {
            get
            {
                return Live != null ? Live.Nitrogen.Total + Dead.Nitrogen.Total : 0.0;
            }
        }
        /// <summary>Gets the total (live + dead) N concentration (g/g)</summary>
        [JsonIgnore]
        [Units("g/g")]
        public double NConc
        {
            get
            {
                return Live != null ? MathUtilities.Divide( N , Wt,0) : 0.0;
            }
        }

        /// <summary>
        /// Gets the nitrogen factor.
        /// </summary>
        public double Fn
        {
            get
            {
                return Live != null ? MathUtilities.Divide(Live.Nitrogen.Total, Live.Wt * MaxNConc, 1) : 0;
            }
        }

        /// <summary>
        /// Gets the metabolic N concentration factor.
        /// </summary>
        public double FNmetabolic
        {
            get
            {
                return (Live != null) ? Math.Min(1.0, MathUtilities.Divide(NConc - MinNConc, CritNConc - MinNConc, 0)) : 0;
            }
        }

        ///6. Public methods
        /// --------------------------------------------------------------------------------------------------

        /// <summary>Remove biomass from organ.</summary>
        /// <param name="liveToRemove">Fraction of live biomass to remove from simulation (0-1).</param>
        /// <param name="deadToRemove">Fraction of dead biomass to remove from simulation (0-1).</param>
        /// <param name="liveToResidue">Fraction of live biomass to remove and send to residue pool(0-1).</param>
        /// <param name="deadToResidue">Fraction of dead biomass to remove and send to residue pool(0-1).</param>
        /// <param name="fractionStanding">Fraction of biomass that remains standing when passed to surfaceOM (0-1).</param>
        /// <returns>The amount of biomass (live+dead) removed from the plant (g/m2).</returns>
        public virtual double RemoveBiomass(double liveToRemove = 1, double deadToRemove = 0, double liveToResidue = 0, double deadToResidue = 0, double fractionStanding = 0)
        {
            LiveRemoved = Live * liveToRemove;
            LiveToResidues = Live * liveToResidue;
            
            DeadRemoved = Dead * deadToRemove;
            DeadToResidues = Dead * deadToResidue;
            
            double fracLiveToResidue = MathUtilities.Divide(liveToResidue, (liveToResidue + liveToRemove), 0);
            double fracDeadToResidue = MathUtilities.Divide(deadToResidue, (deadToResidue + deadToRemove), 0);

            if (fracDeadToResidue + fracLiveToResidue > 0)
            {
                OrganNutrientsState totalToResidues = LiveToResidues + DeadToResidues;
                Biomass toResidues = totalToResidues.ToBiomass;
                AddSOMtoZones(toResidues.Wt, toResidues.N, fractionStanding);
            }
            if ((liveToRemove + deadToRemove + liveToResidue + deadToResidue)>0)
            {
                removeBiomass = true;
            }

            return LiveRemoved.Wt + LiveToResidues.Wt + DeadRemoved.Wt + DeadToResidues.Wt;
        }

        /// <summary>Clears this instance.</summary>
        protected virtual void Clear()
        {
            Live?.Clear();
            Dead?.Clear();
            ReAllocated?.Clear();
            ReTranslocated?.Clear();
            Allocated?.Clear();
            Demand?.Clear();
            Senesced?.Clear();
            Detached?.Clear();
            LiveRemoved?.Clear();
            DeadRemoved?.Clear();
            LiveToResidues?.Clear();
            DeadToResidues?.Clear();
            removeBiomass = false;
            resetOrganTomorrow = false;
        }

        /// <summary>Clears the transferring biomass amounts.</summary>
        private void ClearBiomassFlows()
        {
            ReAllocated?.Clear();
            ReTranslocated?.Clear();
            Allocated?.Clear();
            Demand?.Clear();
            Senesced?.Clear();
            Detached?.Clear();
            LiveRemoved?.Clear();
            DeadRemoved?.Clear();
            LiveToResidues?.Clear();
            DeadToResidues?.Clear();
        }

        /// <summary>Called when [simulation commencing].</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("StartOfFirstDay")]
        protected void OnSimulationCommencing(object sender, EventArgs e)
        {
            RootNetworkObject = Structure.FindChild<RootNetwork>();
            initialiseBiomass();
        }

        /// <summary>Called when [simulation commencing].</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("StartOfFirstDay")]
        protected void OnStartOfFirstDay(object sender, EventArgs e)
        {
            if (Live == null)
            {
                CreateBiomassObjects(new NutrientPoolsState(0, 0, 0), new NutrientPoolsState(0, 0, 0));
            }
        }
        

        /// <summary>Called when [do daily initialisation].</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("PostPhenology")]
        protected void OnPostPhenology(object sender, EventArgs e)
        {
            totalCarbonDemand = TotalCarbonDemand.Value();
        }

        /// <summary>Called when crop is ending</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="data">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("PlantSowing")]
        protected void OnPlantSowing(object sender, SowingParameters data)
        {
            if (data.Plant == parentPlant)
            {
                //initialiseBiomass();
                dimensionsOverZones = Structure.FindChild<DimensionsOverZones>(recurse:true, relativeTo:parentPlant);

                if (RootNetworkObject != null)
                    RootNetworkObject.InitailiseNetwork(Live);
                else
                    InitialiseSOMZones();
            }
        }

        /// <summary>Called when crop is harvested</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("PostHarvesting")]
        protected void OnPostHarvesting(object sender, HarvestingParameters e)
        {
            if (e.RemoveBiomass)
                Harvest();
        }

        /// <summary>
        /// set initial biomass for organ
        /// </summary>
        public void initialiseBiomass()
        {
            SetNConcs();
            Nitrogen.setConcentrationsOrProportions();
            Carbon.setConcentrationsOrProportions();

            NutrientPoolsState initC = new NutrientPoolsState(
                InitialWt.Value() * Cconc * Carbon.ConcentrationOrFraction.Structural,
                InitialWt.Value() * Cconc * Carbon.ConcentrationOrFraction.Metabolic,
                InitialWt.Value() * Cconc * Carbon.ConcentrationOrFraction.Storage);

            NutrientPoolsState initN = new NutrientPoolsState(
                InitialWt.Value() * Nitrogen.ConcentrationOrFraction.Structural,
                InitialWt.Value() * (Nitrogen.ConcentrationOrFraction.Metabolic - Nitrogen.ConcentrationOrFraction.Structural),
                InitialWt.Value() * (Nitrogen.ConcentrationOrFraction.Storage - Nitrogen.ConcentrationOrFraction.Metabolic));

            CreateBiomassObjects(initC, initN);
        }

        /// <summary>
        /// set up biomass structures for organ
        /// </summary>
        public void CreateBiomassObjects(NutrientPoolsState initC, NutrientPoolsState initN)
        {
            Live = new OrganNutrientsState(initC, initN, Cconc);
            Dead = new OrganNutrientsState(Cconc);
            ReAllocated = new OrganNutrientsState(Cconc);
            ReTranslocated = new OrganNutrientsState(Cconc);
            Allocated = new OrganNutrientsState(Cconc);
            Demand = new OrganNutrientsState(Cconc);
            Senesced = new OrganNutrientsState(Cconc);
            Detached = new OrganNutrientsState(Cconc);
            LiveRemoved = new OrganNutrientsState(Cconc);
            DeadRemoved = new OrganNutrientsState(Cconc);
            LiveToResidues = new OrganNutrientsState(Cconc);
            DeadToResidues = new OrganNutrientsState(Cconc);
            Respired = new OrganNutrientsState(Cconc);
        }

        /// <summary>Event from sequencer telling us to do our potential growth.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("DoPotentialPlantGrowth")]
        protected virtual void OnDoPotentialPlantGrowth(object sender, EventArgs e)
        {
            if (parentPlant.IsAlive)
            {
                //Set start properties used for mass balance checking
                startLiveN = Live.N;
                startDeadN = Dead.N;
                startLiveC = Live.C;
                startDeadC = Dead.C;
                startLiveWt = Live.Wt;
                startDeadWt = Dead.Wt;

                //Take away any biomass that was removed by management or phenology triggered event
                if (removeBiomass)
                {
                    Live -= LiveRemoved;
                    Live -= LiveToResidues;
                    Dead -= DeadRemoved;
                    Dead -= DeadToResidues;
                }
                removeBiomass = false;

                //Do initial calculations
                SenescenceRate = Math.Min(senescenceRate.Value(),1);
                DetachmentRate = Math.Min(detachmentRate.Value(),1);
                SetNConcs();
                Carbon.SetSuppliesAndDemands();
            }
        }



        /// <summary>Does the nutrient allocations.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("DoActualPlantGrowth")]
        protected void OnDoActualPlantGrowth(object sender, EventArgs e)
        {
            if (parentPlant.IsAlive)
            {
                Demand.Set(carbon: Carbon.Demands, nitrogen: Nitrogen.Demands);
                //Calculate biomass to be lost from senescene
                if (SenescenceRate > 0)
                {
                    Senesced = Live * SenescenceRate;
                    Live -= Senesced;

                    //Catch the bits that were reallocated and add the bits that wernt into dead.
                    ReAllocated.Set(carbon:Carbon.SuppliesAllocated.ReAllocation, nitrogen:Nitrogen.SuppliesAllocated.ReAllocation);
                    Senesced -= ReAllocated;
                    Dead += Senesced;
                }

                //Retranslocate from live pools
                ReTranslocated.Set(carbon: Carbon.SuppliesAllocated.ReTranslocation, nitrogen: Nitrogen.SuppliesAllocated.ReTranslocation);
                Live -= ReTranslocated;

                //Add in todays fresh allocation
                Allocated.Set(carbon:Carbon.DemandsAllocated, nitrogen:Nitrogen.DemandsAllocated);
                Live += Allocated;

                // Do detachment
                if ((DetachmentRate > 0) && (Dead.Wt > 0))
                {
                    if (Dead.Weight.Total * (1.0 - DetachmentRate) < 0.00000001)
                        DetachmentRate = 1.0;  // remaining amount too small, detach all
                    Detached = Dead * DetachmentRate;
                    Dead -= Detached;
                    if (RootNetworkObject == null)
                        AddSOMtoZones(Detached.Wt, Detached.N);
                }

                // Remove respiration
                Respired.Set(carbon:respiration.CalculateLosses(),nitrogen:new NutrientPoolsState());
                Live -= Respired;

                if (RootNetworkObject != null)
                {
                    RootNetworkObject.PartitionBiomassThroughSoil(ReAllocated, ReTranslocated, Allocated, Senesced, Detached, LiveRemoved, DeadRemoved, LiveToResidues, DeadToResidues);
                    RootNetworkObject.GrowRootDepth();
                }
            }
        }

        /// <summary>Called towards the end of proceedings each day</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("DoUpdate")]
        protected void OnDoUpdate(object sender, EventArgs e)
        {
            if (parentPlant.IsAlive)
            {
                CheckMassBalance(startLiveN, startDeadN, "N");
                CheckMassBalance(startLiveC, startDeadC, "C");
                CheckMassBalance(startLiveWt, startDeadWt, "Wt");
            }
        }

        /// <summary>
        /// Method to check mass balances at the completion of arbitration
        /// </summary>
        /// <param name="startLive"></param>
        /// <param name="startDead"></param>
        /// <param name="element"></param>
        /// <exception cref="Exception"></exception>
        private void CheckMassBalance(double startLive, double startDead, string element)
        {
            double live = (double)(Structure.GetObject("Live." + element).Value);
            double dead = (double)(Structure.GetObject("Dead." + element).Value);
            double allocated = (double)(Structure.GetObject("Allocated." + element).Value);
            double senesced = (double)(Structure.GetObject("Senesced." + element).Value);
            double reAllocated = (double)(Structure.GetObject("ReAllocated." + element).Value);
            double reTranslocated = (double)(Structure.GetObject("ReTranslocated." + element).Value);
            double liveRemoved = (double)(Structure.GetObject("LiveRemoved." + element).Value);
            double deadRemoved = (double)(Structure.GetObject("DeadRemoved." + element).Value);
            double liveToResidues = (double)(Structure.GetObject("LiveToResidues." + element).Value);
            double deadToResidues = (double)(Structure.GetObject("DeadToResidues." + element).Value);
            double respired = (double)(Structure.GetObject("Respired." + element).Value);
            double detached = (double)(Structure.GetObject("Detached." + element).Value);

            if (AreDifferent(live,  startLive + allocated - senesced - reAllocated - reTranslocated - liveRemoved -liveToResidues - respired))
                throw new Exception(element + " mass balance violation in live biomass of " + this.Name + "on " + clock.Today.ToString());

            if (AreDifferent(dead, startDead + senesced - deadRemoved - deadToResidues - detached))
                throw new Exception(element + " mass balance violation in dead biomass of " + this.Name + "on " + clock.Today.ToString());

        }

        /// <summary>
        /// Tests if two values are diffrent beyone a tolerance to allow for floating point errors
        /// Calculates tolerence relative to the size of the values to allow for multiplication of floating point errors.
        /// </summary>
        /// <param name="V1"></param>
        /// <param name="V2"></param>
        /// <returns>true or false</returns>
        private bool AreDifferent(double V1, double V2)
        {
            //Express the difference between the two values as a positive
            double difference = Math.Abs(V1 - V2);
            //Determine the larger of the two values
            double largest = Math.Max(Math.Abs(V1), Math.Abs(V2));
            double floatingPointTolerance = 1e-11;
            //The size of errors associated with floating point variances multiplies so need to increase tolerence relative to the largest value being compared
            double largestValueTolerance = largest * floatingPointTolerance;
            //If largest = zero the tolerance will become zero so need to ensure it does not fall below the floating point tolerence 
            double tolerance = Math.Max(largestValueTolerance, floatingPointTolerance);
            return MathUtilities.IsGreaterThan(difference, 0, tolerance);
        }

        /// <summary>Called when plant endcrop is called</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("PlantEnding")]
        protected void OnPlantEnding(object sender, EventArgs e)
        {
            resetOrganTomorrow = true;
        }

        /// <summary>Called when Biomass removal event of tyep EndCrop occurs.</summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
        [EventSubscribe("EndCrop")]
        protected void OnEndCrop(object sender, EventArgs e)
        {
            resetOrganTomorrow = true;
        }

        /// <summary>
        /// Called at the start of the day to clear up yesterdays flags.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        [EventSubscribe("DoCatchYesterday")]
        protected void OnDoCatchYesterday(object sender, EventArgs e)
        {
            ClearBiomassFlows();
            if (resetOrganTomorrow == true)
                Reset();
            resetOrganTomorrow = false;
        }

        /// <summary>
        /// Sends all biomass to residues and zeros variables
        /// </summary>
        private void Reset()
        {
            if (Wt > 0.0)
            {
                Senesced = Detached + Live;
                Detached = Detached + Live;
                Detached = Detached + Dead;
                Live.Clear();
                Dead.Clear();
                if (RootNetworkObject == null)
                {
                    AddSOMtoZones(Wt, N);
                }

                if (RootNetworkObject != null)
                {
                    RootNetworkObject.endRoots();
                }
            }

            Clear();
            if (RootNetworkObject != null)
            {
                RootNetworkObject.PlantZone.Clear();
                RootNetworkObject.Depth = 0;
            }
        }

        /// <summary>
        /// Method to allocate detached plant biomass over zones
        /// </summary>
        /// <param name="wt"></param>
        /// <param name="n"></param>
        /// <param name="fractionStanding"></param>
        private void AddSOMtoZones(double wt, double n, double fractionStanding = 0)
        {
            int zi = 0;
            if (dimensionsOverZones == null)
            {
                Zone z = Structure.FindParent<Zone>(recurse: true);
                double area = 1.0; // default area of 1 as model does mass / m2 by default.
                if (z.GetType() == typeof(RectangularZone))
                    area = z.Area;
                ISurfaceOrganicMatter somZone = Structure.FindChild<ISurfaceOrganicMatter>(relativeTo: z);
                somZone.Add(wt/(area * Constants.ha2sm) * Constants.gPerSm2kgPerHa, 
                    n/(area * Constants.ha2sm) * Constants.gPerSm2kgPerHa, fractionStanding, parentPlant.PlantType, Name);
            }
            else
            {
                foreach (Zone z in dimensionsOverZones.Zones)
                {
                    ISurfaceOrganicMatter somZone = Structure.FindChild<ISurfaceOrganicMatter>(relativeTo: z);

                    somZone.Add((wt * dimensionsOverZones.RelativeAreaOverZone[zi] * Constants.gPerSm2kgPerHa) /(z.Area * Constants.ha2sm), 
                        (n * dimensionsOverZones.RelativeAreaOverZone[zi] * Constants.gPerSm2kgPerHa) /(z.Area * Constants.ha2sm), 0, parentPlant.PlantType, Name, fractionStanding);
                    zi += 1;
                }
            }
        }

        /// <summary>
        /// set initial biomass for organ
        /// </summary>
        private void InitialiseSOMZones()
        {
            Simulation sim = Structure.FindParent<Simulation>();
            List<Zone> zones = Structure.FindAll<Zone>(relativeTo: sim).ToList();
            foreach (Zone z in zones)
            {
                simArea += z.Area;
            }
        }

        private void SetNConcs()
        {
            MaxNConc = Nitrogen.ConcentrationOrFraction != null ? Nitrogen.ConcentrationOrFraction.Storage : 0;
            MinNConc = Nitrogen.ConcentrationOrFraction != null ? Nitrogen.ConcentrationOrFraction.Structural : 0;
            CritNConc = Nitrogen.ConcentrationOrFraction != null ? Nitrogen.ConcentrationOrFraction.Metabolic : 0;
        }
    }
}
