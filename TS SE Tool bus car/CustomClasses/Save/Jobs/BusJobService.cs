using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

using TS_SE_Tool.Save.Items;

namespace TS_SE_Tool.Save.Jobs
{
    /// <summary>Request for <see cref="BusJobService.Generate"/>.</summary>
    internal sealed class BusJobRequest
    {
        /// <summary>Owning stop, e.g. <c>bus_stop.city.tekirdag</c>.</summary>
        internal string StopName = "";

        /// <summary>"regular" (contract / line) or "tourist".</summary>
        internal string Kind = "regular";

        /// <summary>Route after the source: <c>city.x</c> and/or <c>viewpoints.y</c>.</summary>
        internal List<string> Targets = new List<string>();

        /// <summary>Optional per-leg km. 0 / missing entries are resolved from the savefile.</summary>
        internal List<int> DistancesKm = new List<int>();

        /// <summary>-1 = pick a random time of day.</summary>
        internal int DepartureMinuteOfDay = -1;

        /// <summary>Coach id shown in the market. "" = pick one already used in this savefile.</summary>
        internal string BusName = "";

        /// <summary>How long the offer stays in the market, in game minutes.</summary>
        internal int LifetimeMinutes = 100000;

        /// <summary>Used when a leg distance cannot be resolved from the savefile at all.</summary>
        internal int FallbackKm = 300;
    }

    /// <summary>Result of <see cref="BusJobService.Generate"/>.</summary>
    internal sealed class BusJobResult
    {
        internal bool Ok;
        internal string Uid = "";
        internal string Error = "";
        internal JobOfferRow Row;
        internal List<string> Warnings = new List<string>();
    }

    /// <summary>
    /// Read + generate service for the two coach markets that live in
    /// <c>bus_stop.lines_offer[]</c> -&gt; <c>line_offer_data</c>.
    ///
    /// Everything here works on a plain <see cref="SiiNunit"/>; there is no
    /// dependency on FormMain, so it can be driven headlessly by the probes.
    /// </summary>
    internal sealed class BusJobService
    {
        internal const string KindRegular = "regular";
        internal const string KindTourist = "tourist";

        /// <summary>def/def/bus_economy_data.sii - stops_per_route_max = 10 incl. source → 9 targets.</summary>
        internal const int MaxTargets = 9;

        /// <summary>def/def/bus_economy_data.sii - tourist_stop_*: a tourist run is out and back.</summary>
        internal const int TouristTargets = 2;

        /// <summary>def/def/bus_economy_data.sii - offer_additional_time_stage_m; added per leg as value * (legIndex + 1).</summary>
        internal const int AdditionalMinutesPerStage = 15;

        /// <summary>def/def/bus_economy_data.sii - tourist_offer_time_factor.</summary>
        internal const double TouristTimeFactor = 1.3;

        private readonly SiiNunit _sii;

        // from|to -> leg, primarily harvested from every offer in the savefile (both directions),
        // then topped up from the shipped city_distances.csv for pairs the profile never drove.
        private Dictionary<string, Leg> _legs;

        /// <summary>
        /// Optional shipped fallback table (lang\Default\city_distances.csv).
        /// The savefile only knows the legs this profile has already seen, so a profile
        /// that never drove to the UK cannot place those cities at all. The table fills
        /// the gaps; anything found in the loaded savefile always wins.
        /// </summary>
        internal static string ExternalLegsFilePath = null;

        private static Dictionary<string, Leg> _externalLegs;

        internal BusJobService(SiiNunit _sii)
        {
            if (_sii == null) throw new ArgumentNullException("_sii");
            this._sii = _sii;
        }

        internal SiiNunit Save { get { return _sii; } }

        // ------------------------------------------------------------------
        // base data
        // ------------------------------------------------------------------

        internal IEnumerable<Bus_stop> Stops()
        {
            foreach (string id in _sii.Economy.bus_stops)
            {
                if (string.IsNullOrEmpty(id) || id == "null") continue;

                Bus_stop stop = null;
                try { stop = _sii.SiiNitems[id] as Bus_stop; }
                catch { }

                if (stop != null) yield return stop;
            }
        }

        internal List<string> StopNames(bool _cityStops)
        {
            string prefix = _cityStops ? "bus_stop.city." : "bus_stop.viewpoints.";
            List<string> result = new List<string>();

            foreach (string id in _sii.Economy.bus_stops)
            {
                if (string.IsNullOrEmpty(id) || id == "null") continue;
                if (!id.StartsWith(prefix, StringComparison.Ordinal)) continue;
                result.Add(id);
            }

            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        internal Bus_stop FindStop(string _stopName)
        {
            if (string.IsNullOrEmpty(_stopName)) return null;

            object item;
            if (!_sii.SiiNitems.TryGetValue(_stopName, out item)) return null;

            return item as Bus_stop;
        }

        internal Line_offer_Data FindOffer(string _uid)
        {
            if (string.IsNullOrEmpty(_uid)) return null;

            object item;
            if (!_sii.SiiNitems.TryGetValue(_uid, out item)) return null;

            return item as Line_offer_Data;
        }

        /// <summary>Coach ids that already appear in this savefile (always valid for the game).</summary>
        internal List<string> KnownBusNames()
        {
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);

            foreach (Line_offer_Data offer in AllOffers())
            {
                string name = offer.BusName;
                if (name.Length > 0 && name != "null") names.Add(name);
            }

            List<string> result = names.ToList();
            result.Sort(StringComparer.Ordinal);
            return result;
        }

        internal IEnumerable<Line_offer_Data> AllOffers()
        {
            foreach (KeyValuePair<string, dynamic> pair in _sii.SiiNitems)
            {
                Line_offer_Data offer = pair.Value as Line_offer_Data;
                if (offer != null) yield return offer;
            }
        }

        // ------------------------------------------------------------------
        // read
        // ------------------------------------------------------------------

        /// <summary>All offers of one stop, optionally filtered by kind.</summary>
        internal List<JobOfferRow> Rows(string _stopName, string _kind, bool _includeEmpty)
        {
            List<JobOfferRow> result = new List<JobOfferRow>();

            Bus_stop stop = FindStop(_stopName);
            if (stop == null) return result;

            long gameTime = GameTime();

            foreach (string uid in stop.lines_offer)
            {
                if (string.IsNullOrEmpty(uid) || uid == "null") continue;

                Line_offer_Data offer = FindOffer(uid);
                if (offer == null) continue;

                if (offer.IsEmpty && !_includeEmpty) continue;
                if (!string.IsNullOrEmpty(_kind) && offer.Kind != _kind) continue;

                result.Add(Describe(uid, offer, gameTime));
            }

            result.Sort(delegate (JobOfferRow a, JobOfferRow b)
            {
                int cmp = a.Expiration.CompareTo(b.Expiration);
                if (cmp != 0) return cmp;
                return string.CompareOrdinal(a.Uid, b.Uid);
            });

            return result;
        }

        internal JobOfferRow Describe(string _uid)
        {
            return Describe(_uid, FindOffer(_uid), GameTime());
        }

        private JobOfferRow Describe(string _uid, Line_offer_Data _offer, long _gameTime)
        {
            JobOfferRow row = new JobOfferRow();

            row.Uid = _uid;

            if (_offer == null)
            {
                row.IsEmpty = true;
                row.Kind = "?";
                return row;
            }

            row.Kind = _offer.Kind;
            row.Source = _offer.SourceName;
            row.Targets = _offer.TargetNames();
            row.DepartureMinuteOfDay = _offer.departure_time_of_day.ClampToInt64();
            row.Vehicle = _offer.BusName;
            row.Expiration = _offer.expiration_time.ClampToInt64();
            row.IsEmpty = _offer.IsEmpty;
            row.IsExpired = !row.IsEmpty && _offer.expiration_time.ClampToInt64() <= _gameTime;

            for (int i = 0; i < row.Targets.Count; i++)
            {
                long km = 0;
                if (i < _offer.targets_distances.Count) km = _offer.targets_distances[i].ClampToInt64();
                row.LegsKm.Add(km);
                row.TotalKm += km;
            }

            for (int i = 0; i < _offer.targets_times.Count; i++)
                row.TotalDrivingMinutes += _offer.targets_times[i].ClampToInt64();

            for (int i = 0; i < _offer.targets_ferry_times.Count; i++)
                row.TotalFerryMinutes += _offer.targets_ferry_times[i].ClampToInt64();

            if (_offer.targets_times.Count > 0)
                row.FirstLegMinutes = _offer.targets_times[0].ClampToInt64();

            StringBuilder extra = new StringBuilder();
            extra.Append(_offer.tight_schedule_rank.ToString()).Append('/')
                 .Append(_offer.satisfaction_decrease_rank.ToString()).Append('/')
                 .Append(_offer.low_acceleration_rank.ToString());
            row.Extra = extra.ToString();

            return row;
        }

        internal long GameTime()
        {
            try { return _sii.Economy.game_time.ClampToInt64(); }
            catch { return 0; }
        }

        internal int CountByKind(string _kind)
        {
            int n = 0;

            foreach (Line_offer_Data offer in AllOffers())
            {
                if (offer.IsEmpty) continue;
                if (!string.IsNullOrEmpty(_kind) && offer.Kind != _kind) continue;
                n++;
            }

            return n;
        }

        // ------------------------------------------------------------------
        // leg distances (savefile offers first, shipped city_distances.csv fills the gaps)
        // ------------------------------------------------------------------

        internal struct Leg
        {
            internal long Km;
            internal long BaseMinutes;
            internal long Minutes;

            internal Leg(long _km, long _base, long _minutes)
            {
                Km = _km; BaseMinutes = _base; Minutes = _minutes;
            }
        }

        /// <summary>
        /// Builds a city-pair table from every offer already in the savefile.
        /// The game only stores per-leg values, so this is the only way to know
        /// real distances without reading the game defs.
        /// </summary>
        internal void BuildLegCache(bool _force = false)
        {
            if (_legs != null && !_force) return;

            _legs = new Dictionary<string, Leg>(StringComparer.Ordinal);
            long gameTime = GameTime();

            // --- bus offers: source -> target[0] -> target[1] ...
            foreach (Line_offer_Data offer in AllOffers())
            {
                if (offer.IsEmpty) continue;

                string previous = JobOfferRow.ReprOf(offer.SourceName);
                List<string> targets = offer.TargetNames();

                for (int i = 0; i < targets.Count; i++)
                {
                    long km = i < offer.targets_distances.Count ? offer.targets_distances[i].ClampToInt64() : 0;
                    long baseMin = i < offer.targets_base_times.Count ? offer.targets_base_times[i].ClampToInt64() : 0;
                    long min = i < offer.targets_times.Count ? offer.targets_times[i].ClampToInt64() : 0;

                    if (km > 0 && baseMin > 0)
                        AddLeg(previous, targets[i], new Leg(km, baseMin, min));

                    previous = targets[i];
                }
            }

            // --- truck offers: <company>.<city> of the owner -> <company>.<city> of the target
            foreach (KeyValuePair<string, dynamic> pair in _sii.SiiNitems)
            {
                Job_offer_Data truckOffer = pair.Value as Job_offer_Data;
                if (truckOffer == null) continue;

                string sourceCity = CityOfCompanyBlock(pair.Key);
                if (sourceCity.Length == 0) continue;

                // target is "<company>.<city>" (e.g. "brawen.lamia"); only the last segment
                // (the city) is a usable key.
                string targetBlock = Line_offer_Data.Unquote(truckOffer.target.ToString());
                int lastDot = targetBlock.LastIndexOf('.');

                if (lastDot <= 0 || lastDot + 1 >= targetBlock.Length) continue;

                string targetCity = targetBlock.Substring(lastDot + 1);

                long km = truckOffer.shortest_distance_km.ClampToInt64();
                if (km <= 0) continue;

                // A truck offer that needs a long ferry only stores the driving part
                // (Plymouth - Santander is listed as 5 km with a 1080 min crossing), so
                // those legs would create bogus shortcuts. Short crossings - Channel
                // tunnel, 35..91 min - are real road distances and stay.
                long ferry = truckOffer.ferry_time.ClampToInt64();
                if (ferry > MaxTruckFerryMinutes) continue;

                long estimate = EstimateBaseMinutes(km);

                AddLeg("city." + sourceCity, "city." + targetCity, new Leg(km, estimate, estimate + ferry));
            }

            // --- shipped fallback table (never overrides what the savefile knows)
            foreach (KeyValuePair<string, Leg> pair in ExternalLegs())
            {
                if (!_legs.ContainsKey(pair.Key))
                    _legs[pair.Key] = pair.Value;
            }
        }

        /// <summary>
        /// Truck offers with a longer crossing are excluded from the distance graph -
        /// see the comment inside <see cref="BuildLegCache"/>.
        /// </summary>
        internal const int MaxTruckFerryMinutes = 120;

        private static string DefaultExternalLegsPath()
        {
            try
            {
                return Path.Combine(Directory.GetCurrentDirectory(), "lang", "Default", "city_distances.csv");
            }
            catch
            {
                return "";
            }
        }

        /// <summary>Loads (once) the shipped "from;to;km;base" fallback table.</summary>
        private static Dictionary<string, Leg> ExternalLegs()
        {
            if (_externalLegs != null) return _externalLegs;

            _externalLegs = new Dictionary<string, Leg>(StringComparer.Ordinal);

            string path = string.IsNullOrEmpty(ExternalLegsFilePath)
                ? DefaultExternalLegsPath()
                : ExternalLegsFilePath;

            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return _externalLegs;

            try
            {
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string trimmed = line.Trim();

                    if (trimmed.Length == 0 || trimmed[0] == '#' || trimmed[0] == '[')
                        continue;

                    string[] parts = trimmed.Split(';');
                    if (parts.Length < 3) continue;

                    string a = parts[0].Trim();
                    string b = parts[1].Trim();

                    if (a.Length == 0 || b.Length == 0 || a == b) continue;

                    int km, baseMinutes;
                    if (!int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out km) || km <= 0)
                        continue;

                    if (parts.Length < 4 ||
                        !int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out baseMinutes))
                        baseMinutes = 0;

                    Leg leg = new Leg(km, baseMinutes > 0 ? baseMinutes : EstimateBaseMinutes(km), 0);

                    // the file keeps one direction; road distance is symmetric
                    _externalLegs[a + "|" + b] = leg;
                    _externalLegs[b + "|" + a] = leg;
                }
            }
            catch (Exception ex)
            {
                Utilities.IO_Utilities.ErrorLogWriter("Bus jobs | city_distances.csv: " + ex.Message);
            }

            return _externalLegs;
        }

        internal static int ExternalLegCount()
        {
            return ExternalLegs().Count / 2;
        }

        internal static void ResetExternalLegs()
        {
            _externalLegs = null;
        }

        /// <summary>"company.volatile.tradeaux.rostock" -> "rostock"</summary>
        private static string CityOfCompanyBlock(string _blockName)
        {
            string[] parts = _blockName.Split('.');
            if (parts.Length < 4) return "";
            return parts[parts.Length - 1];
        }

        private void AddLeg(string _from, string _to, Leg _leg)
        {
            if (string.IsNullOrEmpty(_from) || string.IsNullOrEmpty(_to)) return;
            if (_from == _to) return;

            AddOne(_from, _to, _leg);
            AddOne(_to, _from, _leg);       // road distance is symmetric enough for a market offer
        }

        private void AddOne(string _from, string _to, Leg _leg)
        {
            string key = _from + "|" + _to;

            Leg existing;
            if (_legs.TryGetValue(key, out existing) && existing.Km > 0) return;

            _legs[key] = _leg;
        }

        internal bool TryLeg(string _from, string _to, out Leg _leg)
        {
            BuildLegCache();

            _leg = new Leg(0, 0, 0);
            if (string.IsNullOrEmpty(_from) || string.IsNullOrEmpty(_to)) return false;

            return _legs.TryGetValue(_from + "|" + _to, out _leg) && _leg.Km > 0;
        }

        /// <summary>
        /// Fallback for pairs the savefile never showed. Least-squares fit over
        /// 7541 legs of one 1.62 savefile: base minutes ≈ 0.8298 × km + 37.9
        /// (the coefficients used below).
        /// </summary>
        internal static long EstimateBaseMinutes(long _km)
        {
            if (_km <= 0) return 0;
            return (long)Math.Round(0.8298 * _km + 37.9);
        }

        // ------------------------------------------------------------------
        // city distance graph
        // ------------------------------------------------------------------

        private Dictionary<string, Dictionary<string, long>> _cityGraph;
        private readonly Dictionary<string, Dictionary<string, long>> _shortestFrom =
            new Dictionary<string, Dictionary<string, long>>(StringComparer.Ordinal);

        /// <summary>
        /// Adjacency over every stop that carries a distance (cities and viewpoints),
        /// built from the legs the savefile already contains.
        ///
        /// Viewpoints are kept as intermediate nodes on purpose: a tourist offer is a
        /// real driven path "city A -&gt; viewpoint -&gt; city B", so letting a shortest
        /// path pass through one connects city clusters that have no direct truck or
        /// bus leg between them. On the 1.62 savefile used for verification this lifted
        /// city-to-city coverage from ~92% to ~100%; both figures are a snapshot of that save.
        /// </summary>
        private void BuildCityGraph()
        {
            if (_cityGraph != null) return;

            BuildLegCache();

            _cityGraph = new Dictionary<string, Dictionary<string, long>>(StringComparer.Ordinal);

            foreach (KeyValuePair<string, Leg> pair in _legs)
            {
                int bar = pair.Key.IndexOf('|');
                if (bar <= 0) continue;

                string from = pair.Key.Substring(0, bar);
                string to = pair.Key.Substring(bar + 1);

                if (!IsGraphNode(from) || !IsGraphNode(to)) continue;
                if (pair.Value.Km <= 0) continue;

                AddEdge(from, to, pair.Value.Km);
                AddEdge(to, from, pair.Value.Km);
            }
        }

        private static bool IsGraphNode(string _repr)
        {
            return _repr.StartsWith("city.", StringComparison.Ordinal) ||
                   _repr.StartsWith("viewpoints.", StringComparison.Ordinal);
        }

        /// <summary>True when the stop has mileage from an offer in this savefile or from the shipped fallback table.</summary>
        internal bool HasMileageData(string _repr)
        {
            if (!IsGraphNode(_repr)) return false;

            BuildCityGraph();

            return _cityGraph.ContainsKey(_repr);
        }

        private void AddEdge(string _a, string _b, long _km)
        {
            Dictionary<string, long> edges;

            if (!_cityGraph.TryGetValue(_a, out edges))
            {
                edges = new Dictionary<string, long>(StringComparer.Ordinal);
                _cityGraph[_a] = edges;
            }

            long existing;
            if (edges.TryGetValue(_b, out existing) && existing <= _km) return;

            edges[_b] = _km;
        }

        private Dictionary<string, long> ShortestFrom(string _city)
        {
            Dictionary<string, long> cached;
            if (_shortestFrom.TryGetValue(_city, out cached)) return cached;

            Dictionary<string, long> result = new Dictionary<string, long>(StringComparer.Ordinal);
            result[_city] = 0;

            HashSet<string> settled = new HashSet<string>(StringComparer.Ordinal);

            while (true)
            {
                string current = null;
                long best = long.MaxValue;

                foreach (KeyValuePair<string, long> pair in result)
                {
                    if (settled.Contains(pair.Key)) continue;
                    if (pair.Value >= best) continue;
                    best = pair.Value;
                    current = pair.Key;
                }

                if (current == null) break;

                settled.Add(current);

                Dictionary<string, long> edges;
                if (!_cityGraph.TryGetValue(current, out edges)) continue;

                foreach (KeyValuePair<string, long> edge in edges)
                {
                    if (settled.Contains(edge.Key)) continue;

                    long candidate = best + edge.Value;

                    long known;
                    if (result.TryGetValue(edge.Key, out known) && known <= candidate) continue;

                    result[edge.Key] = candidate;
                }
            }

            _shortestFrom[_city] = result;
            return result;
        }

        /// <summary>
        /// Best available road distance between two route stops, in km.
        /// 0 means "unknown" - the caller decides the fallback.
        /// Order: exact leg seen in the savefile -&gt; shortest path over the stop
        /// graph -&gt; 0.
        /// </summary>
        internal long ResolveDistanceKm(string _fromRepr, string _toRepr)
        {
            if (string.IsNullOrEmpty(_fromRepr) || string.IsNullOrEmpty(_toRepr)) return 0;
            if (string.Equals(_fromRepr, _toRepr, StringComparison.Ordinal)) return 0;

            Leg leg;
            if (TryLeg(_fromRepr, _toRepr, out leg) && leg.Km > 0) return leg.Km;

            // the graph knows cities and viewpoints; anything else has no mileage at all
            if (!IsGraphNode(_fromRepr) || !IsGraphNode(_toRepr)) return 0;

            BuildCityGraph();

            Dictionary<string, long> dist = ShortestFrom(_fromRepr);

            long km;
            if (!dist.TryGetValue(_toRepr, out km)) return 0;

            return km;
        }

        // ------------------------------------------------------------------
        // generate
        // ------------------------------------------------------------------

        /// <summary>
        /// Validates a request without modifying the savefile (stops and jobs are still read from it).
        /// Returns null when the request is acceptable.
        /// </summary>
        internal string Validate(BusJobRequest _request)
        {
            if (_request == null) return "empty request";

            if (!string.Equals(_request.Kind, KindRegular, StringComparison.Ordinal) &&
                !string.Equals(_request.Kind, KindTourist, StringComparison.Ordinal))
                return "kind must be 'regular' or 'tourist'";

            string stopName = _request.StopName ?? "";
            if (!stopName.StartsWith("bus_stop.city.", StringComparison.Ordinal))
                return "source must be a city bus stop (bus_stop.city.*)";

            if (FindStop(stopName) == null)
                return "bus stop not present in this savefile: " + stopName;

            List<string> targets = _request.Targets ?? new List<string>();

            if (string.Equals(_request.Kind, KindTourist, StringComparison.Ordinal))
            {
                if (targets.Count != TouristTargets)
                    return "a tourist offer needs exactly " + TouristTargets + " targets (viewpoint + return)";

                if (!targets[0].StartsWith("viewpoints.", StringComparison.Ordinal))
                    return "first tourist target must be a viewpoint (viewpoints.*)";

                string back = JobOfferRow.ReprOf(stopName);
                if (!string.Equals(targets[1], back, StringComparison.Ordinal))
                    return "second tourist target must return to the source city (" + back + ")";
            }
            else
            {
                if (targets.Count < 1 || targets.Count > MaxTargets)
                    return "a line offer needs 1.." + MaxTargets + " targets (stops_per_route_max = 10 incl. source)";
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string t in targets)
            {
                if (string.IsNullOrEmpty(t)) return "empty target";

                if (!t.StartsWith("city.", StringComparison.Ordinal) &&
                    !t.StartsWith("viewpoints.", StringComparison.Ordinal))
                    return "target must be 'city.x' or 'viewpoints.y': " + t;

                if (!seen.Add(t)) return "duplicate target in route: " + t;
            }

            return null;
        }

        /// <summary>
        /// Writes one offer into the market of <see cref="BusJobRequest.StopName"/>.
        ///
        /// An unused slot (<c>source: null</c>, 0 targets) of the same stop is reused
        /// first - that keeps the block count stable and avoids inventing ids.
        /// Otherwise a new block is created and registered in
        /// <c>bus_stop.lines_offer[]</c>.
        /// </summary>
        internal BusJobResult Generate(BusJobRequest _request)
        {
            BusJobResult result = new BusJobResult();

            string validation = Validate(_request);
            if (validation != null)
            {
                result.Error = validation;
                return result;
            }

            Bus_stop stop = FindStop(_request.StopName);
            bool reused = false;
            string uid = "";

            foreach (string candidate in stop.lines_offer)
            {
                if (string.IsNullOrEmpty(candidate) || candidate == "null") continue;

                Line_offer_Data existing = FindOffer(candidate);
                if (existing == null || !existing.IsEmpty) continue;

                uid = candidate;
                reused = true;
                break;
            }

            Line_offer_Data offer;

            if (reused)
            {
                offer = FindOffer(uid);
                offer.UnidentifiedLines.Clear();
            }
            else
            {
                uid = JobUidAllocator.Next(_sii);
                offer = new Line_offer_Data();
                _sii.SiiNitems[uid] = offer;
                stop.lines_offer.Add(uid);
            }

            // --- route ---
            string sourceRepr = JobOfferRow.ReprOf(_request.StopName);
            List<string> targets = new List<string>(_request.Targets);

            offer.type = Line_offer_Data.Quote(_request.Kind);
            offer.source = Line_offer_Data.Quote("bus_stop." + sourceRepr);

            offer.saved_targets.Clear();
            foreach (string t in targets)
                offer.saved_targets.Add(Line_offer_Data.Quote(t));

            // --- distances / times ---
            offer.targets_distances.Clear();
            offer.targets_times.Clear();
            offer.targets_base_times.Clear();
            offer.targets_ferry_times.Clear();

            bool tourist = string.Equals(_request.Kind, KindTourist, StringComparison.Ordinal);
            double factor = tourist ? TouristTimeFactor : 1.0;

            string previous = sourceRepr;

            for (int i = 0; i < targets.Count; i++)
            {
                long km = 0;

                if (_request.DistancesKm != null && i < _request.DistancesKm.Count)
                    km = _request.DistancesKm[i];

                long baseMinutes = 0;
                long minutes = 0;

                Leg leg;
                if (TryLeg(previous, targets[i], out leg) && (km <= 0 || Math.Abs(leg.Km - km) <= Math.Max(10, leg.Km / 5)))
                {
                    if (km <= 0) km = leg.Km;
                    baseMinutes = leg.BaseMinutes;
                    minutes = leg.Minutes;
                }

                if (km <= 0)
                {
                    // no exact leg in the savefile - walk the city graph
                    long resolved = ResolveDistanceKm(previous, targets[i]);

                    if (resolved > 0)
                    {
                        km = resolved;
                        result.Warnings.Add("distance " + previous + " -> " + targets[i] +
                                            " estimated from the city graph: " + km + " km");
                    }
                }

                if (km <= 0)
                {
                    km = _request.FallbackKm > 0 ? _request.FallbackKm : 300;
                    result.Warnings.Add("distance " + previous + " -> " + targets[i] + " unknown, assumed " + km + " km");
                }

                if (baseMinutes <= 0)
                    baseMinutes = EstimateBaseMinutes(km);

                if (minutes <= 0)
                    minutes = (long)Math.Round(baseMinutes * factor) + AdditionalMinutesPerStage * (i + 1);

                offer.targets_distances.Add(km);
                offer.targets_base_times.Add(baseMinutes);
                offer.targets_times.Add(minutes);
                offer.targets_ferry_times.Add(0);

                previous = targets[i];
            }

            offer.NormalizeArrays();

            // --- presentation ---
            int departure = _request.DepartureMinuteOfDay;
            if (departure < 0 || departure >= 1440)
                departure = new Random(Environment.TickCount ^ uid.GetHashCode()).Next(0, 1440);
            offer.departure_time_of_day = departure;

            string busName = _request.BusName;
            if (string.IsNullOrEmpty(busName))
            {
                List<string> known = KnownBusNames();
                if (known.Count > 0)
                    busName = known[new Random(Environment.TickCount ^ (uid.Length * 31)).Next(known.Count)];
            }

            offer.bus_name = busName.Length == 0 ? "\"\"" : Line_offer_Data.Quote(busName);

            int lifetime = _request.LifetimeMinutes > 0 ? _request.LifetimeMinutes : 100000;
            offer.expiration_time = GameTime() + lifetime;

            offer.tight_schedule_rank = 0;
            offer.satisfaction_decrease_rank = 0;
            offer.low_acceleration_rank = 0;

            result.Ok = true;
            result.Uid = uid;
            result.Row = Describe(uid, offer, GameTime());

            if (!reused)
                result.Warnings.Add("new block created: " + uid);

            return result;
        }

        /// <summary>Removes an offer from the market (block kept as an empty slot).</summary>
        internal bool Clear(string _uid)
        {
            Line_offer_Data offer = FindOffer(_uid);
            if (offer == null) return false;

            offer.UnidentifiedLines.Clear();
            offer.type = Line_offer_Data.Quote(KindRegular);
            offer.source = "null";
            offer.saved_targets.Clear();
            offer.targets_distances.Clear();
            offer.targets_times.Clear();
            offer.targets_ferry_times.Clear();
            offer.targets_base_times.Clear();
            offer.departure_time_of_day = 0;
            offer.bus_name = "\"\"";
            offer.expiration_time = 0;
            offer.tight_schedule_rank = 0;
            offer.satisfaction_decrease_rank = 0;
            offer.low_acceleration_rank = 0;

            return true;
        }
    }
}
