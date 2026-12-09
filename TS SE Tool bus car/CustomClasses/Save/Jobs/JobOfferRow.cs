using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace TS_SE_Tool.Save.Jobs
{
    /// <summary>
    /// Flat, UI-agnostic view of one market offer (truck or bus).
    /// Both the freight market (<see cref="Items.Job_offer_Data"/>) and the bus
    /// market (<see cref="Items.Line_offer_Data"/>) are projected onto this so the
    /// tabs, the probes and the log writer can share one shape.
    /// </summary>
    internal sealed class JobOfferRow
    {
        internal string Uid = "";

        /// <summary>
        /// Bus: "regular" / "tourist". Truck: the cargo id without the "cargo." prefix.
        /// </summary>
        internal string Kind = "";

        /// <summary>Owning stop ("bus_stop.city.x") or source company ("company.volatile.x.y").</summary>
        internal string Source = "";

        /// <summary>Route after the source, in order. Bus: "city.x" / "viewpoints.y".</summary>
        internal List<string> Targets = new List<string>();

        /// <summary>Per-leg road distance in km, same length as <see cref="Targets"/>.</summary>
        internal List<long> LegsKm = new List<long>();

        // long, not int: savefile scalars are arbitrary-precision (SaveNumber) and hand-edited
        // values can exceed int.
        internal long TotalKm;
        internal long TotalDrivingMinutes;
        internal long TotalFerryMinutes;

        internal long DepartureMinuteOfDay;
        internal string Vehicle = "";
        internal long Expiration;

        /// <summary>First leg's drive time (bus: source -> first stop); used for the arrival.</summary>
        internal long FirstLegMinutes;

        internal bool IsExpired;
        internal bool IsEmpty;

        /// <summary>Extra line for the list view (cargo units, job urgency, ...).</summary>
        internal string Extra = "";

        internal int StopCount { get { return Targets.Count; } }

        internal string TargetsText()
        {
            if (Targets.Count == 0) return "(empty slot)";
            return string.Join(" > ", Targets.Select(ShortName));
        }

        internal string DepartureText()
        {
            long m = ((DepartureMinuteOfDay % 1440) + 1440) % 1440;
            return string.Format("{0:00}:{1:00}", m / 60, m % 60);
        }

        internal string DurationText()
        {
            long m = Math.Max(0L, TotalDrivingMinutes + TotalFerryMinutes);
            return (m / 60) + "h " + (m % 60).ToString("00") + "m";
        }

        internal string PricePerKmText(double _reward)
        {
            if (TotalKm <= 0) return "-";
            return (_reward / TotalKm).ToString("0.00");
        }

        /// <summary>"bus_stop.city.tekirdag" -> "city.tekirdag"</summary>
        internal static string ReprOf(string _stopName)
        {
            if (string.IsNullOrEmpty(_stopName)) return "";
            return _stopName.StartsWith("bus_stop.", StringComparison.Ordinal)
                ? _stopName.Substring("bus_stop.".Length)
                : _stopName;
        }

        /// <summary>"city.tekirdag" -> "tekirdag"</summary>
        internal static string ShortName(string _repr)
        {
            if (string.IsNullOrEmpty(_repr)) return "";
            int dot = _repr.IndexOf('.');
            return dot >= 0 && dot + 1 < _repr.Length ? _repr.Substring(dot + 1) : _repr;
        }

        public override string ToString()
        {
            return Kind + " | " + Source + " | " + TargetsText();
        }
    }
}
