using System;
using APSIM.Core;
using Models.Core;
using Models.Functions;
using Models.PMF;
using Models.PMF.Interfaces;

namespace Models.Forestry
{
    /// <summary>
    /// Mean tree height of an even-aged stand, as a daily state with no stand-age term.
    ///
    /// Height starts at InitialHeight and grows each day by an age-free Chapman-Richards increment towards MaximumHeight:
    ///
    /// dH/dt = Rate / 365 x Shape x H x ((MaximumHeight / H)^(1 / Shape) - 1) x GrowthModifier^ModifierExponent x Cover^CoverExponent x f(slenderness)
    ///
    /// GrowthModifier (0-1) is the plant's growth modifier, for example the product of its photosynthesis temperature, VPD, N and
    /// water factors. Cover (0-1) is green canopy cover, so open, wide-spaced stands grow taller more slowly. The slenderness factor
    /// is 1 while the height/diameter ratio (m/m) of the mean tree is below SlendernessOnset and falls linearly to 0 at
    /// SlendernessLimit. Diameter here is DBH with the breast-height taper term removed, so it measures stem form rather than how
    /// close the tree is to 1.3 m tall.
    ///
    /// Removing trees by size changes the mean height: after each removal by a sibling TreeThinning model, height is multiplied by
    /// (retained / original mean DBH)^ThinningExponent, using the stem size distribution (a StemSizeDistribution named SizeClass
    /// beside this model).
    ///
    /// Predominant height (the mean height of the largest PredominantStocking trees/ha) assumes tree heights are normally
    /// distributed about the mean with coefficient of variation HeightCV.
    /// </summary>
    [Serializable]
    [ValidParent(ParentType = typeof(IOrgan))]
    [ViewName("UserInterface.Views.PropertyView")]
    [PresenterName("UserInterface.Presenters.PropertyPresenter")]
    public class TreeHeight : Model, IStructureDependency
    {
        /// <summary>Structure instance supplied by APSIM.Core.</summary>
        [field: NonSerialized]
        public IStructure Structure { private get; set; }

        [Link(Type = LinkType.Ancestor)]
        private Plant plant = null;

        /// <summary>Height when the stand first has trees (m).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("m")]
        private IFunction InitialHeight = null;

        /// <summary>Asymptotic mean height (m).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("m")]
        private IFunction MaximumHeight = null;

        /// <summary>Chapman-Richards rate (/y).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("/y")]
        private IFunction Rate = null;

        /// <summary>Chapman-Richards shape.</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("-")]
        private IFunction Shape = null;

        /// <summary>Growth modifier (0-1).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("0-1")]
        private IFunction GrowthModifier = null;

        /// <summary>Exponent on the growth modifier.</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("-")]
        private IFunction ModifierExponent = null;

        /// <summary>Green canopy cover (0-1).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("0-1")]
        private IFunction Cover = null;

        /// <summary>Exponent on canopy cover.</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("-")]
        private IFunction CoverExponent = null;

        /// <summary>Exponent on the retained-to-original mean DBH ratio after a removal.</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("-")]
        private IFunction ThinningExponent = null;

        /// <summary>Mean tree DBH (cm).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("cm")]
        private IFunction DBH = null;

        /// <summary>Exponent of the breast-height taper term in the DBH equation, DBH x ((H - 1.3) / H)^TaperExponent.</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("-")]
        private IFunction TaperExponent = null;

        /// <summary>Height/diameter ratio (m/m) at which height growth starts to slow.</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("m/m")]
        private IFunction SlendernessOnset = null;

        /// <summary>Height/diameter ratio (m/m) at which height growth stops.</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("m/m")]
        private IFunction SlendernessLimit = null;

        /// <summary>Stocking of the trees that define predominant height (/ha).</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("/ha")]
        private IFunction PredominantStocking = null;

        /// <summary>Coefficient of variation of tree heights about the mean.</summary>
        [Link(Type = LinkType.Child, ByName = true)]
        [Units("-")]
        private IFunction HeightCV = null;

        private StemSizeDistribution sizeClass;

        /// <summary>Mean tree height (m).</summary>
        [Units("m")]
        public double Height { get; private set; }

        /// <summary>Height/diameter ratio (m/m) of the mean tree, from the most recent height update.</summary>
        [Units("m/m")]
        public double Slenderness { get; private set; }

        /// <summary>
        /// Predominant height (m): mean height of the largest PredominantStocking trees/ha. Equals mean height when the stand has
        /// no more than PredominantStocking trees/ha.
        /// </summary>
        [Units("m")]
        public double PredominantHeight
        {
            get
            {
                double sph = plant.Population * 10000;
                if (Height <= 0 || sph <= 0)
                    return 0;
                double p = PredominantStocking.Value() / sph;
                if (p >= 1)
                    return Height;
                double z = NormalQuantile(1 - p);
                double phi = Math.Exp(-0.5 * z * z) / Math.Sqrt(2 * Math.PI);
                return Height * (1 + HeightCV.Value() * phi / p);
            }
        }

        [EventSubscribe("Commencing")]
        private void OnCommencing(object sender, EventArgs e)
        {
            sizeClass = Structure.FindChild<StemSizeDistribution>("SizeClass", relativeTo: (INodeModel)Parent);
            if (sizeClass == null)
                throw new Exception($"{FullPath}: cannot find a StemSizeDistribution named SizeClass beside this model.");
            Height = 0;
            Slenderness = 0;
        }

        [EventSubscribe("EndOfDay")]
        private void OnEndOfDay(object sender, EventArgs e)
        {
            if (!plant.IsAlive || plant.Population <= 0) { Height = 0; return; }
            if (Height <= 0) { Height = InitialHeight.Value(); return; }
            double m = Math.Max(0, Math.Min(1, GrowthModifier.Value()));
            double c = Shape.Value(), hmax = MaximumHeight.Value();
            if (Height < hmax)
                Height += Rate.Value() / 365.0 * c * Height * (Math.Pow(hmax / Height, 1.0 / c) - 1)
                          * Math.Pow(m, ModifierExponent.Value())
                          * Math.Pow(Math.Max(0, Math.Min(1, Cover.Value())), CoverExponent.Value())
                          * SlendernessFactor();
        }

        /// <summary>Removing small trees raises the stand mean height.</summary>
        [EventSubscribe("Thinned")]
        private void OnThinned(object sender, EventArgs e)
        {
            if (Height > 0 && sizeClass.LastRemovalMeanDBHRatio > 0)
                Height *= Math.Pow(sizeClass.LastRemovalMeanDBHRatio, ThinningExponent.Value());
        }

        /// <summary>Height growth multiplier: 1 below SlendernessOnset, falling linearly to 0 at SlendernessLimit.</summary>
        private double SlendernessFactor()
        {
            double h = Math.Max(1.4, Height);
            double dbh = DBH.Value() / Math.Pow((h - 1.3) / h, TaperExponent.Value());
            Slenderness = dbh > 0 ? Height * 100 / dbh : 0;
            double on = SlendernessOnset.Value(), lim = SlendernessLimit.Value();
            if (Slenderness <= on || lim <= on)
                return 1;
            return Math.Max(0, Math.Min(1, (lim - Slenderness) / (lim - on)));
        }

        /// <summary>Inverse standard normal distribution function (Acklam's rational approximation, relative error below 1.2e-9).</summary>
        private static double NormalQuantile(double q)
        {
            double[] a = { -3.969683028665376e+01, 2.209460984245205e+02, -2.759285104469687e+02, 1.383577518672690e+02, -3.066479806614716e+01, 2.506628277459239e+00 };
            double[] b = { -5.447609879822406e+01, 1.615858368580409e+02, -1.556989798598866e+02, 6.680131188771972e+01, -1.328068155288572e+01 };
            double[] c = { -7.784894002430293e-03, -3.223964580411365e-01, -2.400758277161838e+00, -2.549732539343734e+00, 4.374664141464968e+00, 2.938163982698783e+00 };
            double[] d = { 7.784695709041462e-03, 3.224671290700398e-01, 2.445134137142996e+00, 3.754408661907416e+00 };
            double lo = 0.02425, r;
            if (q < lo)
            {
                r = Math.Sqrt(-2 * Math.Log(q));
                return (((((c[0] * r + c[1]) * r + c[2]) * r + c[3]) * r + c[4]) * r + c[5]) / ((((d[0] * r + d[1]) * r + d[2]) * r + d[3]) * r + 1);
            }
            if (q > 1 - lo)
            {
                r = Math.Sqrt(-2 * Math.Log(1 - q));
                return -(((((c[0] * r + c[1]) * r + c[2]) * r + c[3]) * r + c[4]) * r + c[5]) / ((((d[0] * r + d[1]) * r + d[2]) * r + d[3]) * r + 1);
            }
            double s = q - 0.5;
            r = s * s;
            return (((((a[0] * r + a[1]) * r + a[2]) * r + a[3]) * r + a[4]) * r + a[5]) * s / (((((b[0] * r + b[1]) * r + b[2]) * r + b[3]) * r + b[4]) * r + 1);
        }
    }
}
