using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using TS_SE_Tool.Save.Items;

namespace TS_SE_Tool.Save.Jobs
{
    /// <summary>
    /// ATS 调度市场的一行；来源和目标公司直接记录在 car_offer_data 块中。
    /// </summary>
    internal sealed class CarJobOfferRow
    {
        internal string Uid = "";
        internal string Source = "";
        internal string Target = "";
        internal string Job = "";
        internal string Cargo = "";
        internal string Car = "";
        internal string JobType = "";
        internal long DistanceKm;
        internal long FerryMinutes;
        internal long Expiration;
        internal long Urgency;
        internal long Units;
        internal bool PriorityCargo;
        internal bool PriorityTime;
        internal bool PriorityAppearance;
        internal bool IsEmpty;
        internal bool IsExpired;

        internal string SourceCity { get { return CarJobService.CityOf(Source); } }
        internal string TargetCity { get { return CarJobService.CityOf(Target); } }

        internal string CargoId
        {
            get { return Cargo.StartsWith("car_cargo.", StringComparison.Ordinal) ? Cargo.Substring("car_cargo.".Length) : Cargo; }
        }
    }

    /// <summary>存档报价中出现过的 cargo/job 原始 id 对。</summary>
    internal sealed class CarCargoJob
    {
        internal string Cargo = "";
        internal string Job = "";

        internal CarCargoJob() { }

        internal CarCargoJob(string _cargo, string _job)
        {
            Cargo = _cargo ?? "";
            Job = _job ?? "";
        }

        internal string CargoId
        {
            get { return Cargo.StartsWith("car_cargo.", StringComparison.Ordinal) ? Cargo.Substring("car_cargo.".Length) : Cargo; }
        }
    }

    internal sealed class CarJobRequest
    {
        /// <summary>Full company block, e.g. <c>apa_car_whs.las_vegas</c>.</summary>
        internal string Source = "";

        /// <summary>Full company block, e.g. <c>chm_che_plnt.kingman</c>.</summary>
        internal string Target = "";

        /// <summary>Full ids as written into the savefile.</summary>
        internal string Cargo = "";
        internal string Job = "";

        /// <summary>Bare vehicle id, e.g. <c>ford_f150_23_black</c>.</summary>
        internal string Car = "";

        internal long DistanceKm = 0;
        internal long ExpirationTime = 0;
        internal long Urgency = 0;
        internal long Units = 1;
        internal bool PriorityCargo = false;
        internal bool PriorityTime = false;
        internal bool PriorityAppearance = false;

        /// <summary>Allow overwriting an expired offer when no empty slot is left.</summary>
        internal bool AllowReuseExpired = false;
    }

    internal sealed class CarJobResult
    {
        internal bool Ok;
        internal string Uid = "";
        internal string Error = "";
        internal CarJobOfferRow Row;
        internal List<string> Warnings = new List<string>();
    }

    /// <summary>
    /// ATS 小车调度市场服务；优先复用空槽，允许时再复用过期槽，按原文修改字段。
    /// </summary>
    internal sealed class CarJobService
    {
        private readonly SiiNunit _sii;
        private Dictionary<string, long> _distanceCache;

        internal const long DefaultLifetimeMinutes = 100000;
        internal const long EmptyExpiration = 4294967295;
        internal const long FallbackDistanceKm = 300;

        internal CarJobService(SiiNunit _sii)
        {
            if (_sii == null) throw new ArgumentNullException("_sii");
            this._sii = _sii;
        }

        internal SiiNunit Save { get { return _sii; } }


        private IEnumerable<KeyValuePair<string, List<string>>> Blocks()
        {
            foreach (KeyValuePair<string, dynamic> pair in _sii.SiiNitems)
            {
                Unidentified raw = pair.Value as Unidentified;
                if (raw == null || raw.lines == null || raw.lines.Count == 0) continue;

                string header = raw.lines[0] == null ? "" : raw.lines[0].TrimStart();

                if (!header.StartsWith("car_offer_data :", StringComparison.Ordinal))
                    continue;

                yield return new KeyValuePair<string, List<string>>(pair.Key, raw.lines);
            }
        }

        private static string Raw(List<string> _lines, string _field)
        {
            return RawSiiBlock.GetRawValue(_lines, _field) ?? "";
        }

        /// <summary>Savefile text to plain value; surrounding quotes are removed only when both ends carry one.</summary>
        internal static string Plain(string _raw)
        {
            if (string.IsNullOrEmpty(_raw)) return "";

            string value = _raw.Trim();

            if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
                return value.Substring(1, value.Length - 2);

            return value;
        }

        private static string Quote(string _value)
        {
            return "\"" + (_value ?? "") + "\"";
        }

        private static long Num(string _raw, long _fallback = 0)
        {
            long value;
            return long.TryParse(_raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out value)
                ? value : _fallback;
        }

        private static bool Bool(string _raw)
        {
            return string.Equals(_raw, "true", StringComparison.OrdinalIgnoreCase);
        }

        private static string BoolText(bool _value)
        {
            return _value ? "true" : "false";
        }

        /// <summary>"apa_car_whs.las_vegas" -> "las_vegas"; the last segment is the depot city.</summary>
        internal static string CityOf(string _point)
        {
            if (string.IsNullOrEmpty(_point)) return "";

            int dot = _point.LastIndexOf('.');
            return dot >= 0 && dot + 1 < _point.Length ? _point.Substring(dot + 1) : _point;
        }

        private CarJobOfferRow Describe(string _uid, List<string> _lines, long _gameTime)
        {
            CarJobOfferRow row = new CarJobOfferRow();

            row.Uid = _uid;
            row.Source = Plain(Raw(_lines, "source"));
            row.Target = Plain(Raw(_lines, "target"));
            row.Job = Raw(_lines, "job");
            row.Cargo = Raw(_lines, "cargo");
            row.Car = Plain(Raw(_lines, "company_car"));
            row.JobType = Plain(Raw(_lines, "job_type"));
            row.DistanceKm = Num(Raw(_lines, "shortest_distance_km"));
            row.FerryMinutes = Num(Raw(_lines, "ferry_time"));
            row.Expiration = Num(Raw(_lines, "expiration_time"));
            row.Urgency = Num(Raw(_lines, "urgency"));
            row.Units = Num(Raw(_lines, "units_count"));
            row.PriorityCargo = Bool(Raw(_lines, "customer_prio_cargo_handling"));
            row.PriorityTime = Bool(Raw(_lines, "customer_prio_time"));
            row.PriorityAppearance = Bool(Raw(_lines, "customer_prio_vehicle_appearance"));

            row.IsEmpty = (row.Source.Length == 0 && row.Target.Length == 0 &&
                           (row.Job == "null" || row.Job.Length == 0) &&
                           (row.Cargo == "null" || row.Cargo.Length == 0));
            row.IsExpired = !row.IsEmpty && row.Expiration <= _gameTime;

            return row;
        }


        internal long GameTime()
        {
            try { return _sii.Economy.game_time.ClampToInt64(); }
            catch { return 0; }
        }

        internal int BlockCount()
        {
            return Blocks().Count();
        }

        internal int EmptySlotCount()
        {
            long now = GameTime();
            return Blocks().Count(p => Describe(p.Key, p.Value, now).IsEmpty);
        }

        internal int ExpiredSlotCount()
        {
            long now = GameTime();
            return Blocks().Count(p =>
            {
                CarJobOfferRow row = Describe(p.Key, p.Value, now);
                return !row.IsEmpty && row.IsExpired;
            });
        }

        internal List<CarJobOfferRow> Rows(bool _includeEmpty = false)
        {
            long now = GameTime();
            List<CarJobOfferRow> result = new List<CarJobOfferRow>();

            foreach (KeyValuePair<string, List<string>> pair in Blocks())
            {
                CarJobOfferRow row = Describe(pair.Key, pair.Value, now);
                if (row.IsEmpty && !_includeEmpty) continue;
                result.Add(row);
            }

            result.Sort(delegate (CarJobOfferRow a, CarJobOfferRow b)
            {
                if (a.IsEmpty != b.IsEmpty) return a.IsEmpty ? 1 : -1;
                int cmp = a.Expiration.CompareTo(b.Expiration);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.Uid, b.Uid);
            });

            return result;
        }

        /// <summary>从全部报价（含空槽）收集非空、非 null 的起点和终点公司块。</summary>
        internal List<string> Points()
        {
            HashSet<string> set = new HashSet<string>(StringComparer.Ordinal);

            foreach (KeyValuePair<string, List<string>> pair in Blocks())
            {
                string source = Plain(Raw(pair.Value, "source"));
                string target = Plain(Raw(pair.Value, "target"));

                if (source.Length > 0 && source != "null") set.Add(source);
                if (target.Length > 0 && target != "null") set.Add(target);
            }

            List<string> result = set.ToList();
            result.Sort(StringComparer.Ordinal);
            return result;
        }

        internal List<CarCargoJob> CargoJobs()
        {
            Dictionary<string, CarCargoJob> unique = new Dictionary<string, CarCargoJob>(StringComparer.Ordinal);

            foreach (KeyValuePair<string, List<string>> pair in Blocks())
            {
                string cargo = Raw(pair.Value, "cargo");
                string job = Raw(pair.Value, "job");

                if (cargo.Length == 0 || cargo == "null") continue;
                if (job.Length == 0 || job == "null") continue;

                string key = cargo + "|" + job;
                if (!unique.ContainsKey(key)) unique[key] = new CarCargoJob(cargo, job);
            }

            List<CarCargoJob> result = unique.Values.ToList();
            result.Sort(delegate (CarCargoJob a, CarCargoJob b)
            {
                int cmp = string.CompareOrdinal(a.CargoId, b.CargoId);
                return cmp != 0 ? cmp : string.CompareOrdinal(a.Job, b.Job);
            });
            return result;
        }

        internal List<string> Cars()
        {
            HashSet<string> set = new HashSet<string>(StringComparer.Ordinal);

            foreach (KeyValuePair<string, List<string>> pair in Blocks())
            {
                string car = Plain(Raw(pair.Value, "company_car"));
                if (car.Length > 0 && car != "null") set.Add(car);
            }

            List<string> result = set.ToList();
            result.Sort(StringComparer.Ordinal);
            return result;
        }


        /// <summary>
        /// Distance shown for a new offer. Priority: a distance already used by this
        /// profile for the same pair of depot cities -&gt; the bus/truck city graph
        /// (including the shipped city_distances.csv) -&gt; 300 km.
        /// The game recalculates the route itself, so this is only a market display value.
        /// </summary>
        internal long ResolveDistanceKm(string _source, string _target)
        {
            string fromCity = CityOf(_source);
            string toCity = CityOf(_target);

            if (fromCity.Length == 0 || toCity.Length == 0 || fromCity == toCity)
                return FallbackDistanceKm;

            string key = fromCity + "|" + toCity;

            if (_distanceCache == null) _distanceCache = new Dictionary<string, long>(StringComparer.Ordinal);

            long cached;
            if (_distanceCache.TryGetValue(key, out cached)) return cached;

            // most frequent distance seen for this city pair in the savefile
            Dictionary<long, int> votes = new Dictionary<long, int>();
            long gameTime = GameTime();

            foreach (KeyValuePair<string, List<string>> pair in Blocks())
            {
                CarJobOfferRow row = Describe(pair.Key, pair.Value, gameTime);
                if (row.IsEmpty || row.FerryMinutes > BusJobService.MaxTruckFerryMinutes) continue;

                if (!string.Equals(row.SourceCity, fromCity, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(row.TargetCity, toCity, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (row.DistanceKm <= 0) continue;

                int n;
                votes.TryGetValue(row.DistanceKm, out n);
                votes[row.DistanceKm] = n + 1;
            }

            long best = 0;
            int bestVotes = 0;

            foreach (KeyValuePair<long, int> vote in votes)
            {
                if (vote.Value > bestVotes || (vote.Value == bestVotes && vote.Key > best))
                {
                    best = vote.Key;
                    bestVotes = vote.Value;
                }
            }

            if (best <= 0)
            {
                try
                {
                    best = new BusJobService(_sii).ResolveDistanceKm("city." + fromCity, "city." + toCity);
                }
                catch
                {
                    best = 0;
                }
            }

            if (best <= 0) best = FallbackDistanceKm;

            _distanceCache[key] = best;
            return best;
        }


        internal string Validate(CarJobRequest _request)
        {
            if (_request == null) return FormMain.GetLocalizedText("bcJobEmptyRequest", "Empty request");
            if (string.IsNullOrEmpty(_request.Source)) return FormMain.GetLocalizedText("bcJobNoSource", "Origin missing");
            if (string.IsNullOrEmpty(_request.Target)) return FormMain.GetLocalizedText("bcJobNoTarget", "Destination missing");
            if (string.Equals(_request.Source, _request.Target, StringComparison.OrdinalIgnoreCase))
                return FormMain.GetLocalizedText("bcJobSameEnds", "Origin and destination must differ");
            if (string.IsNullOrEmpty(_request.Cargo) || _request.Cargo == "null") return FormMain.GetLocalizedText("bcJobNoCargo", "Cargo missing");
            if (string.IsNullOrEmpty(_request.Job) || _request.Job == "null") return FormMain.GetLocalizedText("bcJobNoDefinition", "Job definition missing");
            if (string.IsNullOrEmpty(_request.Car)) return FormMain.GetLocalizedText("bcJobNoCar", "Vehicle missing");
            if (_request.DistanceKm <= 0) return FormMain.GetLocalizedText("bcJobDistance", "Distance must be greater than 0");

            List<string> points = Points();
            if (!points.Contains(_request.Source, StringComparer.Ordinal))
                return string.Format(FormMain.GetLocalizedText("bcJobSourceNotInSave", "Origin is not in the current save: {0}"), _request.Source);
            if (!points.Contains(_request.Target, StringComparer.Ordinal))
                return string.Format(FormMain.GetLocalizedText("bcJobTargetNotInSave", "Destination is not in the current save: {0}"), _request.Target);
            if (!Cars().Contains(_request.Car, StringComparer.Ordinal))
                return string.Format(FormMain.GetLocalizedText("bcJobCarNotInSave", "Vehicle is not in the current save: {0}"), _request.Car);

            bool pairOk = CargoJobs().Any(p =>
                string.Equals(p.Cargo, _request.Cargo, StringComparison.Ordinal) &&
                string.Equals(p.Job, _request.Job, StringComparison.Ordinal));

            if (!pairOk)
                return string.Format(FormMain.GetLocalizedText("bcJobCargoJobNotInSave", "Cargo / job pair is not in the current save: {0} + {1}"),
                    _request.Cargo, _request.Job);

            return null;
        }

        private KeyValuePair<string, List<string>> FindSlot(
            IEnumerable<KeyValuePair<string, List<string>>> _blocks,
            long _gameTime,
            bool _allowExpired)
        {
            foreach (KeyValuePair<string, List<string>> pair in _blocks)
            {
                if (Describe(pair.Key, pair.Value, _gameTime).IsEmpty) return pair;
            }

            if (!_allowExpired) return default(KeyValuePair<string, List<string>>);

            // expired offers are still valid blocks; reusing one keeps the 1000-slot
            // array intact and is safer than inventing a new uid.
            foreach (KeyValuePair<string, List<string>> pair in _blocks)
            {
                CarJobOfferRow row = Describe(pair.Key, pair.Value, _gameTime);
                if (!row.IsEmpty && row.IsExpired) return pair;
            }

            return default(KeyValuePair<string, List<string>>);
        }

        internal CarJobResult Generate(CarJobRequest _request)
        {
            CarJobResult result = new CarJobResult();

            string error = Validate(_request);
            if (error != null)
            {
                result.Error = error;
                return result;
            }

            long gameTime = GameTime();
            List<KeyValuePair<string, List<string>>> blocks = Blocks().ToList();
            KeyValuePair<string, List<string>> slot = FindSlot(blocks, gameTime, _request.AllowReuseExpired);

            if (slot.Value == null)
            {
                result.Error = FormMain.GetLocalizedText("bcJobNoFreeSlot", "No free slot is available (the game always keeps 1000 offer blocks)");
                return result;
            }

            CarJobOfferRow previous = Describe(slot.Key, slot.Value, gameTime);
            if (!previous.IsEmpty)
                result.Warnings.Add(string.Format(FormMain.GetLocalizedText("bcJobReusedExpired", "Reused expired slot {0}"), slot.Key));

            List<string> lines = slot.Value;

            RawSiiBlock.SetRawValue(lines, "source", Quote(_request.Source));
            RawSiiBlock.SetRawValue(lines, "target", Quote(_request.Target));
            RawSiiBlock.SetRawValue(lines, "expiration_time",
                _request.ExpirationTime > gameTime ? _request.ExpirationTime.ToString(CultureInfo.InvariantCulture)
                                                    : (gameTime + DefaultLifetimeMinutes).ToString(CultureInfo.InvariantCulture));
            RawSiiBlock.SetRawValue(lines, "urgency", _request.Urgency.ToString(CultureInfo.InvariantCulture));
            RawSiiBlock.SetRawValue(lines, "job_type", Quote("delivery"));
            RawSiiBlock.SetInt(lines, "shortest_distance_km", (int)Math.Min(int.MaxValue, _request.DistanceKm));
            RawSiiBlock.SetRawValue(lines, "ferry_time", "0");
            RawSiiBlock.SetRawValue(lines, "ferry_price", "0");
            RawSiiBlock.SetRawValue(lines, "job", _request.Job);
            RawSiiBlock.SetRawValue(lines, "cargo", _request.Cargo);
            RawSiiBlock.SetRawValue(lines, "company_car", Quote(_request.Car));
            RawSiiBlock.SetInt(lines, "units_count", (int)Math.Min(int.MaxValue, Math.Max(0, _request.Units)));
            RawSiiBlock.SetRawValue(lines, "customer_prio_cargo_handling", BoolText(_request.PriorityCargo));
            RawSiiBlock.SetRawValue(lines, "customer_prio_time", BoolText(_request.PriorityTime));
            RawSiiBlock.SetRawValue(lines, "customer_prio_vehicle_appearance", BoolText(_request.PriorityAppearance));

            result.Ok = true;
            result.Uid = slot.Key;
            result.Row = Describe(slot.Key, lines, gameTime);

            return result;
        }

        /// <summary>Turns an offer back into the exact empty slot shape the game writes.</summary>
        internal bool Clear(string _uid)
        {
            List<string> lines = null;

            foreach (KeyValuePair<string, List<string>> pair in Blocks())
            {
                if (string.Equals(pair.Key, _uid, StringComparison.Ordinal))
                {
                    lines = pair.Value;
                    break;
                }
            }

            if (lines == null) return false;

            RawSiiBlock.SetRawValue(lines, "source", "\"\"");
            RawSiiBlock.SetRawValue(lines, "target", "\"\"");
            RawSiiBlock.SetRawValue(lines, "expiration_time", EmptyExpiration.ToString(CultureInfo.InvariantCulture));
            RawSiiBlock.SetRawValue(lines, "urgency", "4294967295");
            RawSiiBlock.SetRawValue(lines, "job_type", "\"delivery\"");
            RawSiiBlock.SetRawValue(lines, "shortest_distance_km", "0");
            RawSiiBlock.SetRawValue(lines, "ferry_time", "0");
            RawSiiBlock.SetRawValue(lines, "ferry_price", "0");
            RawSiiBlock.SetRawValue(lines, "job", "null");
            RawSiiBlock.SetRawValue(lines, "cargo", "null");
            RawSiiBlock.SetRawValue(lines, "company_car", "\"\"");
            RawSiiBlock.SetRawValue(lines, "units_count", "0");
            RawSiiBlock.SetRawValue(lines, "customer_prio_cargo_handling", "false");
            RawSiiBlock.SetRawValue(lines, "customer_prio_time", "false");
            RawSiiBlock.SetRawValue(lines, "customer_prio_vehicle_appearance", "false");

            return true;
        }
    }
}
