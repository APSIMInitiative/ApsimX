using System;
using System.Collections.Generic;
using System.Linq;
using APSIM.Core;
using APSIM.Shared.Utilities;
using Models.Core;
using Models.Soils.Nutrients;
using Models.Functions;
using Models.Soils;

namespace Models;

/// <summary>This model is responsible for applying fertiliser.</summary>
[Serializable]
[ValidParent(ParentType = typeof(Zone))]
public class Fertiliser : Model
{
    private double[] cumThickness;

    /// <summary>
    /// Store an array of double for how much has been applied to each 
    /// solute each day. Is reset at start of day.
    /// </summary>
    private double[] dailyAppliedToSolutes = null;

    /// <summary>The soil</summary>
    [Link] private readonly IPhysical physical = null;

    /// <summary>The summary</summary>
    [Link] private readonly ISummary summary = null;

    /// <summary>The optional floodwater model. Fertiliser applied at the surface of a flooded field goes into the floodwater.</summary>
    [Link(IsOptional = true)] private readonly Floodwater floodwater = null;

    /// <summary>The floodwater model (null if none).</summary>
    internal Floodwater Floodwater => floodwater;

    /// <summary>Collection of solutes</summary>
    [Link] private readonly ISolute[] solutes = null;

    /// <summary>Gets or sets the definitions.</summary>
    [Link(Type = LinkType.Child)]
    private List<FertiliserType> Definitions { get; set; }

    private readonly List<FertiliserPool> pools = [];

    /// <summary>Invoked whenever fertiliser is applied.</summary>
    public event EventHandler<FertiliserApplicationType> Fertilised;

    /// <summary>The amount of nitrogen applied.</summary>
    [Units("kg/ha")]
    public double NitrogenApplied { get; private set; } = 0;

    /// <summary>The NO3N applied.</summary>
    [Units("kgN/ha")]
    public double NO3NApplied { get {return GetDailyApplied("NO3");} }

    /// <summary>
    /// The NH4N applied.
    /// </summary>
    [Units("kgN/ha")]
    public double NH4NApplied { get {return GetDailyApplied("NH4");} }

    /// <summary>Apply fertiliser.</summary>
    /// <param name="amount">The amount.</param>
    /// <param name="type">The type.</param>
    /// <param name="depth">The upper depth (mm) to apply the fertiliser.</param>
    /// <param name="depthBottom">The lower depth (mm) to apply the fertiliser.</param>
    /// <param name="doOutput">If true, output will be written to the summary.</param>
    public void Apply(double amount, string type, double depth = 0, double depthBottom = -1, bool doOutput = true)
    {
        if (amount > 0)
        {
            FertiliserType fertiliserType = Definitions.FirstOrDefault(f => f.Name == type)
                ?? throw new ApsimXException(this, $"Cannot apply unknown fertiliser type: {type}");
            List<(ISolute solute, double fraction)> solutesToApply = [];
            AddFertiliserSoluteSpecToArray(fertiliserType.Solute1Name, fertiliserType.Solute1Fraction, solutesToApply);
            AddFertiliserSoluteSpecToArray(fertiliserType.Solute2Name, fertiliserType.Solute2Fraction, solutesToApply);
            AddFertiliserSoluteSpecToArray(fertiliserType.Solute3Name, fertiliserType.Solute3Fraction, solutesToApply);
            AddFertiliserSoluteSpecToArray(fertiliserType.Solute4Name, fertiliserType.Solute4Fraction, solutesToApply);
            AddFertiliserSoluteSpecToArray(fertiliserType.Solute5Name, fertiliserType.Solute5Fraction, solutesToApply);
            AddFertiliserSoluteSpecToArray(fertiliserType.Solute6Name, fertiliserType.Solute6Fraction, solutesToApply);

            // find fertiliser release function (child of FertiliserType)
            var releaseRate = Node.FindChild<IFunction>("Release", relativeTo: fertiliserType);
            if (releaseRate == null)
                throw new Exception($"Cannot find a release rate function for fertiliser type: {fertiliserType.Name}");

            if (releaseRate is Constant c && c.FixedValue == 1)
            {
                cumThickness ??= SoilUtilities.ToCumThickness(physical.Thickness);

                // short circuit creating a fertiliser pool - quicker.
                FertiliserPool.Apply(amount, depth, depthBottom, cumThickness, solutesToApply,
                                     summary: doOutput ? summary : null,
                                     fertiliser: this,
                                     fertiliserTypeName: type,
                                     floodwater: floodwater);
                NitrogenApplied += amount;
                IncrementDailyApplied("NH4", amount * solutesToApply.FirstOrDefault(t => t.solute.Name == "NH4").fraction);
                IncrementDailyApplied("NO3", amount * solutesToApply.FirstOrDefault(t => t.solute.Name == "NO3").fraction);
            }
            else
            {
                var newPool = new FertiliserPool(this, summary, fertiliserType, solutesToApply, physical.Thickness,
                                                amount, depth, depthBottom, doOutput);
                Node.AddChild(newPool);

                // Clone fertiliser release function (child of FertiliserType) so that the release rate function
                // can hold state that is specific to this fertiliser application

                var releaseRateModel = releaseRate as IModel;
                releaseRateModel = releaseRateModel.Clone();
                newPool.Node.AddChild(releaseRateModel as INodeModel);
                Apsim.ReconnectLinksAndEvents(releaseRateModel);
                newPool.SetReleaseFunction(releaseRate);
            }
        }
    }

    /// <summary>Invoked by clock at start of simulation.</summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    [EventSubscribe("StartOfSimulation")]
    private void OnStartOfSimulation(object sender, EventArgs e)
    {
        DailyReset();
    }

    /// <summary>Invoked by clock at start of each daily timestep.</summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    [EventSubscribe("DoDailyInitialisation")]
    private void OnDoDailyInitialisation(object sender, EventArgs e)
    {
        DailyReset();
    }

    /// <summary>Invoked by clock at start of each daily timestep to do all fertiliser applications for the day.</summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event data.</param>
    [EventSubscribe("DoFertiliserApplications")]
    private void OnDoFertiliserApplications(object sender, EventArgs e)
    {
        foreach (FertiliserPool pool in Children.Where(child => child is FertiliserPool)
                                                .ToArray())
        {
            var amt = pool.PerformRelease();
            NitrogenApplied += amt;
            IncrementDailyApplied("NH4", amt * pool.SoluteInfo.FirstOrDefault(t => t.name == "NH4").fraction);
            IncrementDailyApplied("NO3", amt * pool.SoluteInfo.FirstOrDefault(t => t.name == "NO3").fraction);

            // Remove pools that are empty.
            if (pool.Amount == 0)
                pool.Node.Parent.RemoveChild(pool);
        }
    }

    /// <summary>
    /// Called by pool to invoke a fertilised event.
    /// </summary>
    /// <param name="fertiliserApplicationType">Event data.</param>
    internal void InvokeNotification(FertiliserApplicationType fertiliserApplicationType)
    {
        Fertilised?.Invoke(this, fertiliserApplicationType);
    }

    /// <summary>
    /// Resets daily variables
    /// </summary>
    private void DailyReset()
    {
        NitrogenApplied = 0;
        dailyAppliedToSolutes = new double[solutes.Length];
    }

    /// <summary>
    /// Add a fertiliser solute specification to an array that will be passed to a pool.
    /// </summary>
    /// <param name="name">Name of the solute</param>
    /// <param name="fraction">Fration of solute in fertiliser type</param>
    /// <param name="solutesTuple">The array to add to.</param>
    private void AddFertiliserSoluteSpecToArray(string name, double fraction, List<(ISolute solute, double fraction)> solutesTuple)
    {
        if (!string.IsNullOrEmpty(name))
            solutesTuple.Add((solutes.FirstOrDefault(sol => sol.Name.Equals(name, StringComparison.InvariantCultureIgnoreCase)) ?? throw new Exception($"Cannot find solute: {name}"),
                              fraction));
    }

    /// <summary>
    /// Increment the daily applied value for a solute
    /// </summary>
    /// <param name="name">Name of the solute</param>
    /// <param name="value">Amount to increment it by</param>
    /// <exception cref="Exception"></exception>
    private void IncrementDailyApplied(string name, double value)
    {
        //Leave early if no amount is actually being applied
        if (value <= 0)
            return;

        //if fertiliser is applied before initialisation, initialise array
        if (dailyAppliedToSolutes == null)
            DailyReset();

        for(int i = 0; i < solutes.Length; i++)
        {
            if (solutes[i].Name.ToLower() == name.ToLower())
            {
                dailyAppliedToSolutes[i] += value;
                return;
            }
        }
        throw new Exception($"Cannot find {name} solute applied value");
    }

    /// <summary>
    /// Get the daily applied value for a solute
    /// </summary>
    /// <param name="name">Name of the solute</param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    private double GetDailyApplied(string name)
    {
        //if fertiliser is asked before initialisation
        if (dailyAppliedToSolutes == null)
            throw new Exception($"Cannot return fertiliser applied before simulation is initalised");

        for(int i = 0; i < solutes.Length; i++)
            if (solutes[i].Name.ToLower() == name.ToLower())
                return dailyAppliedToSolutes[i];
        throw new Exception($"Cannot find {name} solute applied value");
    }
}