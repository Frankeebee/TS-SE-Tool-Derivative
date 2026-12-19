using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

using TS_SE_Tool.Save.Items;

namespace TS_SE_Tool
{
    /// <summary>
    /// 客车任务的类型：快速、公司或旅游。
    /// </summary>
    internal enum BusJobKind
    {
        None,
        QuickJob,
        CompanyJob,
        TouristJob,
        UnknownJob
    }

    /// <summary>
    /// 一个停靠区间（player_bus_job_stage）；N 个途经点产生 N+1 个区间。
    /// </summary>
    internal sealed class BusJobStage
    {
        internal int Index;

        internal string StageRef = "";
        internal string SourceCity = "--";
        internal string TargetCity = "--";

        internal string SourceKey = "";
        internal string TargetKey = "";

        internal string TargetStop = "";

        internal bool IsCompleted;
        internal bool IsCurrent;
        internal bool IsFuture;

        /// <summary>player_bus_job_stage.starting_satisfaction; -1 = not activated yet.</summary>
        internal double StartingSatisfaction = -1;

        /// <summary>player_bus_job_stage.satisfaction; -1 = not finished yet.</summary>
        internal double RecordedSatisfaction = -1;

        internal int PassengerCount;
        internal int[] Faces = new int[4];
        internal double Mean;

        internal bool Editable;
        internal bool Missing;
        internal string Note = "";

        internal string PassengerSourceText = "";

        internal List<string> PassengerRefs = new List<string>();

        internal string IndexText
        {
            get { return string.Format(CultureInfo.InvariantCulture, FormMain.GetLocalizedText("bcSatLegIndex", "Leg {0}"), Index + 1); }
        }

        internal string RouteText
        {
            get { return SourceCity + " → " + TargetCity; }
        }

        internal string StateText
        {
            get { return IsCompleted ? FormMain.GetLocalizedText("bcSatStateCompleted", "Completed") : (IsCurrent ? FormMain.GetLocalizedText("bcSatStateInProgress", "In progress") : FormMain.GetLocalizedText("bcSatStateNotStarted", "Not started")); }
        }

        internal int[] CloneFaces()
        {
            return new int[] { Faces[0], Faces[1], Faces[2], Faces[3] };
        }
    }

    internal sealed class BusStageEdit
    {
        internal int Index;
        internal int Green;
        internal int Yellow;
        internal int Orange;
        internal int Red;

        internal int Total
        {
            get { return Green + Yellow + Orange + Red; }
        }
    }

    /// <summary>
    /// Everything the satisfaction dialog needs for the current bus job: task kind, the real
    /// interval count, the position of the running interval and the per interval faces.
    /// </summary>
    internal sealed class BusSatisfactionSnapshot
    {
        internal bool HasJob;
        internal bool Supported;
        internal BusJobKind Kind = BusJobKind.None;
        internal string KindText = FormMain.GetLocalizedText("bcKindNone", "No job");
        internal string KindDetail = "";
        internal string Message = "";
        internal string JobRef = "";

        internal int StageCount;
        internal int CurrentIndex = -1;
        internal int CompletedCount;
        internal int FutureCount;

        internal int OnboardCount;
        internal double OnboardMean;

        internal List<BusJobStage> Stages = new List<BusJobStage>();

        internal int WaypointCount
        {
            get { return StageCount > 0 ? StageCount - 1 : 0; }
        }

        internal BusJobStage Find(int _index)
        {
            for (int i = 0; i < Stages.Count; i++)
                if (Stages[i].Index == _index)
                    return Stages[i];

            return null;
        }

        internal BusJobStage CurrentStage
        {
            get { return CurrentIndex >= 0 && CurrentIndex < Stages.Count ? Stages[CurrentIndex] : null; }
        }
    }

    /// <summary>
    /// 按停靠区间编辑乘客满意度；连续值按四个人脸档位量化。
    /// </summary>
    internal static class BusSatisfactionService
    {
        internal const int Green = 0;
        internal const int Yellow = 1;
        internal const int Orange = 2;
        internal const int Red = 3;

        internal static readonly double[] FaceValues = { 1.0, 2.0 / 3.0, 1.0 / 3.0, 0.0 };

        internal static string FaceName(int _face)
        {
            switch (_face)
            {
                case Green: return FormMain.GetLocalizedText("bcSatFaceGreen", "Green face");
                case Yellow: return FormMain.GetLocalizedText("bcSatFaceYellow", "Yellow face");
                case Orange: return FormMain.GetLocalizedText("bcSatFaceOrange", "Orange face");
                case Red: return FormMain.GetLocalizedText("bcSatFaceRed", "Red face");
                default: return "";
            }
        }

        #region load

        internal static BusSatisfactionSnapshot Load(SiiNunit _data)
        {
            return Load(_data, true);
        }

        /// <summary>
        /// Lightweight variant used for tooltips: the intervals are read, but the passenger
        /// blocks are not.
        /// </summary>
        internal static string Describe(SiiNunit _data)
        {
            BusSatisfactionSnapshot snapshot = Load(_data, false);

            string title = FormMain.GetLocalizedText("bcSatTitle", "Passenger satisfaction");

            if (!snapshot.HasJob)
                return FormMain.GetLocalizedText("bcSatNoJob", "Passenger satisfaction (no job in progress)");

            if (snapshot.StageCount <= 0)
                return title + " · " + snapshot.KindText;

            string where = snapshot.CurrentIndex >= 0
                ? string.Format(CultureInfo.InvariantCulture, FormMain.GetLocalizedText("bcSatLegOf", "Leg {0}/{1}"),
                    snapshot.CurrentIndex + 1, snapshot.StageCount)
                : string.Format(CultureInfo.InvariantCulture, FormMain.GetLocalizedText("bcSatLegTotal", "{0} legs"), snapshot.StageCount);

            return title + " · " + snapshot.KindText + " · " + where;
        }

        private static BusSatisfactionSnapshot Load(SiiNunit _data, bool _withPassengers)
        {
            BusSatisfactionSnapshot snapshot = new BusSatisfactionSnapshot();

            if (_data == null)
            {
                snapshot.Message = FormMain.GetLocalizedText("bcSatNoSave", "No save loaded.");
                return snapshot;
            }

            string jobRef = null;

            try
            {
                jobRef = _data.Player.current_bus_job;
            }
            catch
            {
                jobRef = null;
            }

            if (string.IsNullOrEmpty(jobRef) || jobRef == "null")
            {
                snapshot.Message = FormMain.GetLocalizedText("bcSatNoActiveJob", "No bus job is in progress in this save. Passenger satisfaction can only be edited while a job is running.");
                return snapshot;
            }

            List<string> jobLines = RawSiiBlock.GetLines(_data, jobRef);

            if (jobLines == null)
            {
                snapshot.Message = string.Format(CultureInfo.InvariantCulture, FormMain.GetLocalizedText("bcSatJobBlockMissing", "Bus job block not found ({0})."), jobRef);
                return snapshot;
            }

            snapshot.HasJob = true;
            snapshot.JobRef = jobRef;

            string jobType = Unquote(RawSiiBlock.GetRawValue(jobLines, "job_type"));
            string companyBus = RawSiiBlock.GetRawValue(jobLines, "company_bus");

            snapshot.Kind = DetectKind(jobType, companyBus);

            List<string> stages = RawSiiBlock.GetList(jobLines, "stages");
            int stageIdx = RawSiiBlock.GetInt(jobLines, "stage_idx", 0);

            if (stages.Count == 0)
            {
                ApplyKindText(snapshot, jobType);
                snapshot.Message = FormMain.GetLocalizedText("bcSatNoStops", "The current bus job has no stop data.");
                return snapshot;
            }

            snapshot.StageCount = stages.Count;

            if (stageIdx < 0 || stageIdx >= stages.Count)
                stageIdx = -1;

            snapshot.CurrentIndex = stageIdx;

            for (int i = 0; i < stages.Count; i++)
            {
                BusJobStage stage = new BusJobStage();
                stage.Index = i;
                stage.StageRef = stages[i];

                List<string> stageLines = RawSiiBlock.GetLines(_data, stage.StageRef);

                if (stageLines == null)
                {
                    stage.Missing = true;
                    stage.Note = FormMain.GetLocalizedText("bcSatStageBlockMissing", "Leg data block not found");
                    snapshot.Stages.Add(stage);
                    continue;
                }

                stage.SourceCity = ReadStopName(stageLines, "source_bus_stop");
                stage.TargetCity = ReadStopName(stageLines, "target_bus_stop");
                stage.SourceKey = ReadStopKey(stageLines, "source_bus_stop");
                stage.TargetKey = ReadStopKey(stageLines, "target_bus_stop");

                string targetStop = RawSiiBlock.GetRawValue(stageLines, "target_bus_stop");
                stage.TargetStop = string.IsNullOrEmpty(targetStop) ? "" : targetStop;

                double value;

                if (RawSiiBlock.TryParseFloat(RawSiiBlock.GetRawValue(stageLines, "starting_satisfaction"), out value))
                    stage.StartingSatisfaction = value;

                if (RawSiiBlock.TryParseFloat(RawSiiBlock.GetRawValue(stageLines, "satisfaction"), out value))
                    stage.RecordedSatisfaction = value;

                // starting_satisfaction=-1 表示尚未激活，satisfaction=-1 表示尚未完成。
                stage.IsCompleted = stage.RecordedSatisfaction >= 0;
                stage.IsCurrent = !stage.IsCompleted && i == snapshot.CurrentIndex;
                stage.IsFuture = !stage.IsCompleted && !stage.IsCurrent;

                if (stage.IsCompleted)
                    snapshot.CompletedCount++;
                else if (stage.IsFuture)
                    snapshot.FutureCount++;

                snapshot.Stages.Add(stage);
            }

            // A tourist job visits viewpoints; if such a target shows up on a job the save
            // still calls "regular", treat it as a tourist job as well.
            if (snapshot.Kind == BusJobKind.QuickJob || snapshot.Kind == BusJobKind.CompanyJob)
                foreach (BusJobStage stage in snapshot.Stages)
                    if (stage.TargetStop.StartsWith("bus_stop.viewpoints", StringComparison.OrdinalIgnoreCase))
                    {
                        snapshot.Kind = BusJobKind.TouristJob;
                        break;
                    }

            ApplyKindText(snapshot, jobType);

            if (_withPassengers)
                FillPassengers(_data, snapshot, jobLines);

            foreach (BusJobStage stage in snapshot.Stages)
            {
                stage.Editable = snapshot.Supported && !stage.IsFuture && stage.PassengerCount > 0;

                if (stage.Missing)
                {
                    stage.Editable = false;
                    continue;
                }

                if (!snapshot.Supported)
                    stage.Note = FormMain.GetLocalizedText("bcSatUnsupportedKind", "This job type cannot be edited yet");
                else if (stage.IsFuture)
                    stage.Note = FormMain.GetLocalizedText("bcSatNotStarted", "Not started");
                else if (stage.PassengerCount <= 0)
                    stage.Note = stage.IsCurrent ? FormMain.GetLocalizedText("bcSatNoOnboardCurrent", "No passengers on board for the current leg") : FormMain.GetLocalizedText("bcSatNoAlighting", "No passengers got off on this leg");
            }

            return snapshot;
        }

        private static void FillPassengers(SiiNunit _data, BusSatisfactionSnapshot _snapshot, List<string> _jobLines)
        {
            List<string> onboard = ReadRefList(_jobLines, "passengers");
            List<string> left = ReadRefList(_jobLines, "left_passengers");

            Dictionary<string, List<string>> leftByTarget = GroupByTarget(_data, left);

            // The running interval is measured on the passengers on board: that is the value
            // the game shows and recalculates while driving.
            BusJobStage current = _snapshot.CurrentStage;

            BusJobStage onboardStats = new BusJobStage();
            FillStagePassengers(_data, onboardStats, onboard);

            _snapshot.OnboardCount = onboardStats.PassengerCount;
            _snapshot.OnboardMean = onboardStats.Mean;

            if (current != null && !current.IsCompleted)
            {
                current.PassengerRefs = onboardStats.PassengerRefs;
                current.Faces = onboardStats.Faces;
                current.PassengerCount = onboardStats.PassengerCount;
                current.Mean = onboardStats.Mean;
                current.PassengerSourceText = FormMain.GetLocalizedText("bcPassengerSourceOnboard", "Passengers on board");
            }

            // 已完成区间共用整组统计；当前区间只用在车乘客。
            if (_snapshot.Kind == BusJobKind.TouristJob)
            {
                List<string> wholeGroup = new List<string>(onboard);
                HashSet<string> seen = new HashSet<string>(onboard, StringComparer.Ordinal);

                foreach (string passengerRef in left)
                    if (seen.Add(passengerRef))
                        wholeGroup.Add(passengerRef);

                foreach (BusJobStage stage in _snapshot.Stages)
                {
                    if (stage == current || !stage.IsCompleted)
                        continue;

                    FillStagePassengers(_data, stage, wholeGroup);
                    stage.PassengerSourceText = FormMain.GetLocalizedText("bcPassengerSourceAll", "All passengers");
                }

                return;
            }

            foreach (BusJobStage stage in _snapshot.Stages)
            {
                if (stage == current)
                    continue;

                if (!stage.IsCompleted)
                {
                    // future intervals carry no passenger of their own yet, so the counters stay
                    // empty and the row is read only.
                    stage.PassengerCount = 0;
                    continue;
                }

                List<string> alighting;

                if (!leftByTarget.TryGetValue(stage.TargetStop, out alighting))
                    alighting = new List<string>();

                if (alighting.Count > 0)
                {
                    FillStagePassengers(_data, stage, alighting);
                    stage.PassengerSourceText = FormMain.GetLocalizedText("bcPassengerSourceAlighted", "Passengers who got off this leg");
                    continue;
                }

                // Nobody got off at that stop (rare outside tourist jobs): the interval score was
                // produced by the passengers riding it, so fall back to the ones on board.
                FillStagePassengers(_data, stage, onboard);
                stage.PassengerSourceText = stage.PassengerCount > 0
                    ? FormMain.GetLocalizedText("bcPassengerSourceOnboardNoAlight", "Passengers on board (nobody got off on this leg)")
                    : "";
            }
        }

        private static void FillStagePassengers(SiiNunit _data, BusJobStage _stage, List<string> _refs)
        {
            if (_stage == null || _refs == null)
                return;

            _stage.PassengerRefs = new List<string>();
            _stage.Faces = new int[4];

            double sum = 0;
            int counted = 0;

            foreach (string passengerRef in _refs)
            {
                List<string> passengerLines = RawSiiBlock.GetLines(_data, passengerRef);

                if (passengerLines == null)
                    continue;

                double satisfaction = RawSiiBlock.GetDouble(passengerLines, "satisfaction", 0);

                _stage.PassengerRefs.Add(passengerRef);
                _stage.Faces[Classify(satisfaction)]++;

                sum += satisfaction;
                counted++;
            }

            _stage.PassengerCount = counted;
            _stage.Mean = counted > 0 ? sum / counted : 0;
        }

        private static Dictionary<string, List<string>> GroupByTarget(SiiNunit _data, List<string> _refs)
        {
            Dictionary<string, List<string>> groups =
                new Dictionary<string, List<string>>(StringComparer.Ordinal);

            foreach (string passengerRef in _refs)
            {
                List<string> passengerLines = RawSiiBlock.GetLines(_data, passengerRef);

                if (passengerLines == null)
                    continue;

                string target = RawSiiBlock.GetRawValue(passengerLines, "target_bus_stop");

                if (string.IsNullOrEmpty(target))
                    continue;

                List<string> bucket;

                if (!groups.TryGetValue(target, out bucket))
                {
                    bucket = new List<string>();
                    groups[target] = bucket;
                }

                bucket.Add(passengerRef);
            }

            return groups;
        }

        private static List<string> ReadRefList(List<string> _lines, string _field)
        {
            return RawSiiBlock.GetList(_lines, _field)
                .Where(x => !string.IsNullOrEmpty(x) && x != "null")
                .ToList();
        }

        #endregion

        #region job kind

        private static BusJobKind DetectKind(string _jobType, string _companyBus)
        {
            string type = (_jobType ?? "").Trim().ToLowerInvariant();

            if (type.Length > 0 && type != "regular")
                return type.Contains("tourist") ? BusJobKind.TouristJob : BusJobKind.UnknownJob;

            // The job itself tells which bus it uses: a real reference = the company lends the
            // bus (quick job), "null" = the player drives their own bus (company job).
            bool hasCompanyBus = !string.IsNullOrEmpty(_companyBus) && _companyBus != "null";

            return hasCompanyBus ? BusJobKind.QuickJob : BusJobKind.CompanyJob;
        }

        private static void ApplyKindText(BusSatisfactionSnapshot _snapshot, string _jobType)
        {
            switch (_snapshot.Kind)
            {
                case BusJobKind.QuickJob:
                    _snapshot.KindText = FormMain.GetLocalizedText("bcKindQuickJob", "Quick job");
                    _snapshot.KindDetail = FormMain.GetLocalizedText("bcKindQuickJobDetail", "Company provides the bus");
                    _snapshot.Supported = true;
                    break;

                case BusJobKind.CompanyJob:
                    _snapshot.KindText = FormMain.GetLocalizedText("bcKindCompanyJob", "Company job");
                    _snapshot.KindDetail = FormMain.GetLocalizedText("bcKindCompanyJobDetail", "Drives your own bus");
                    _snapshot.Supported = true;
                    break;

                case BusJobKind.TouristJob:
                    _snapshot.KindText = FormMain.GetLocalizedText("bcKindTouristJob", "Tourist job");
                    _snapshot.KindDetail = FormMain.GetLocalizedText("bcKindTouristJobDetail", "Round trip to a viewpoint");
                    _snapshot.Supported = true;
                    break;

                case BusJobKind.UnknownJob:
                    _snapshot.KindText = FormMain.GetLocalizedText("bcKindUnknown", "Unrecognized job");
                    _snapshot.KindDetail = "job_type = " + (_jobType ?? "?");
                    _snapshot.Supported = false;
                    _snapshot.Message = string.Format(CultureInfo.InvariantCulture,
                        FormMain.GetLocalizedText("bcSatUnknownKindMessage",
                            "Unrecognized bus job type (job_type = {0}). Editing stays disabled to avoid corrupting the save."),
                        _jobType ?? "?");
                    break;

                default:
                    _snapshot.KindText = FormMain.GetLocalizedText("bcKindNone", "No job");
                    _snapshot.KindDetail = "";
                    _snapshot.Supported = false;
                    break;
            }
        }

        #endregion

        #region write

        internal static bool Apply(SiiNunit _data, int _stageIndex,
                                   int _green, int _yellow, int _orange, int _red, out string _error)
        {
            List<BusStageEdit> edits = new List<BusStageEdit>();

            BusStageEdit edit = new BusStageEdit();
            edit.Index = _stageIndex;
            edit.Green = _green;
            edit.Yellow = _yellow;
            edit.Orange = _orange;
            edit.Red = _red;

            edits.Add(edit);

            return Apply(_data, edits, out _error);
        }

        /// <summary>
        /// Writes every staged interval in one pass. All edits are validated before the first
        /// one is written, so a rejected interval cannot leave the save half edited.
        /// </summary>
        internal static bool Apply(SiiNunit _data, IList<BusStageEdit> _edits, out string _error)
        {
            _error = "";

            if (_data == null)
            {
                _error = FormMain.GetLocalizedText("bcSatNoSave", "No save loaded.");
                return false;
            }

            if (_edits == null || _edits.Count == 0)
            {
                _error = FormMain.GetLocalizedText("bcSatErrNoEdits", "No legs to write.");
                return false;
            }

            BusSatisfactionSnapshot snapshot = Load(_data);

            if (!snapshot.HasJob)
            {
                _error = snapshot.Message;
                return false;
            }

            if (!snapshot.Supported)
            {
                _error = snapshot.Message;
                return false;
            }

            foreach (BusStageEdit edit in _edits)
            {
                if (edit.Green < 0 || edit.Yellow < 0 || edit.Orange < 0 || edit.Red < 0)
                {
                    _error = FormMain.GetLocalizedText("bcSatErrNegativeFaces", "Face counts cannot be negative.");
                    return false;
                }

                BusJobStage stage = snapshot.Find(edit.Index);

                if (stage == null)
                {
                    _error = string.Format(CultureInfo.InvariantCulture, FormMain.GetLocalizedText("bcSatErrLegMissing", "Leg {0} not found."), edit.Index + 1);
                    return false;
                }

                if (!stage.Editable)
                {
                    _error = string.Format(CultureInfo.InvariantCulture,
                        FormMain.GetLocalizedText("bcSatErrLegNotEditable", "Leg {0} cannot be edited: {1}"),
                        edit.Index + 1, stage.Note);
                    return false;
                }

                if (edit.Total != stage.PassengerCount)
                {
                    _error = string.Format(CultureInfo.InvariantCulture,
                        FormMain.GetLocalizedText("bcSatErrFaceTotalMismatch",
                            "Leg {0}: the four faces add up to {1} passengers, but this leg has {2}. They must match."),
                        edit.Index + 1, edit.Total, stage.PassengerCount);
                    return false;
                }
            }

            foreach (BusStageEdit edit in _edits)
            {
                BusJobStage stage = snapshot.Find(edit.Index);

                if (!WriteStage(_data, stage, edit, out _error))
                    return false;
            }

            return true;
        }

        private static bool WriteStage(SiiNunit _data, BusJobStage _stage, BusStageEdit _edit, out string _error)
        {
            _error = "";

            List<KeyValuePair<string, double>> ordered = new List<KeyValuePair<string, double>>();

            foreach (string passengerRef in _stage.PassengerRefs)
            {
                List<string> passengerLines = RawSiiBlock.GetLines(_data, passengerRef);

                if (passengerLines == null)
                {
                    _error = string.Format(CultureInfo.InvariantCulture, FormMain.GetLocalizedText("bcSatErrPassengerBlockMissing", "Passenger block not found ({0})."), passengerRef);
                    return false;
                }

                ordered.Add(new KeyValuePair<string, double>(passengerRef,
                    RawSiiBlock.GetDouble(passengerLines, "satisfaction", 0)));
            }

            ordered = ordered.OrderByDescending(x => x.Value).ToList();

            int[] counts = { _edit.Green, _edit.Yellow, _edit.Orange, _edit.Red };
            int cursor = 0;
            double sum = 0;

            for (int face = 0; face < 4; face++)
            {
                for (int n = 0; n < counts[face]; n++)
                {
                    string passengerRef = ordered[cursor].Key;
                    List<string> passengerLines = RawSiiBlock.GetLines(_data, passengerRef);

                    if (!RawSiiBlock.SetRawValue(passengerLines, "satisfaction",
                            RawSiiBlock.FormatFloat(FaceValues[face])))
                    {
                        _error = string.Format(CultureInfo.InvariantCulture, FormMain.GetLocalizedText("bcSatErrWriteFailed", "Failed to write passenger satisfaction ({0})."), passengerRef);
                        return false;
                    }

                    sum += FaceValues[face];
                    cursor++;
                }
            }

            double mean = cursor > 0 ? sum / cursor : 0;

            List<string> stageLines = RawSiiBlock.GetLines(_data, _stage.StageRef);

            if (stageLines == null)
                return true;

            if (_stage.IsCompleted)
            {
                // The interval is closed: keep the recorded interval score in sync with the
                // rewritten passengers so the history does not contradict the faces.
                RawSiiBlock.SetRawValue(stageLines, "satisfaction", RawSiiBlock.FormatFloat(mean));
            }
            else
            {
                // starting_satisfaction is a float only while the interval is running;
                // "-1" (not activated) is left untouched.
                double existing;

                if (RawSiiBlock.TryParseFloat(RawSiiBlock.GetRawValue(stageLines, "starting_satisfaction"), out existing)
                    && existing >= 0)
                    RawSiiBlock.SetRawValue(stageLines, "starting_satisfaction", RawSiiBlock.FormatFloat(mean));
            }

            return true;
        }

        #endregion

        internal static int Classify(double _satisfaction)
        {
            if (_satisfaction >= 0.8333333)
                return Green;

            if (_satisfaction >= 0.5)
                return Yellow;

            if (_satisfaction >= 0.1666667)
                return Orange;

            return Red;
        }

        internal static string Unquote(string _raw)
        {
            if (string.IsNullOrEmpty(_raw))
                return "";

            return _raw.Trim().Trim('"');
        }

        /// <summary>
        /// The dictionary key of a stop, as used by the lang/<language>/cities_translate.txt files:
        ///   "bus_stop.city.a_coruna"        -> "a_coruna"          (underscores kept)
        ///   "bus_stop.viewpoints.baltrigapp" -> "viewpoints.baltrigapp"
        /// The viewpoint keys are generated from the game's photoalbum.sui entries.
        /// </summary>
        internal static string ReadStopKey(List<string> _lines, string _field)
        {
            string raw = Unquote(RawSiiBlock.GetRawValue(_lines, _field));

            if (string.IsNullOrEmpty(raw) || raw == "null")
                return "";

            if (raw.StartsWith("bus_stop.", StringComparison.Ordinal))
                raw = raw.Substring("bus_stop.".Length);

            if (raw.StartsWith("viewpoints.", StringComparison.Ordinal))
                return raw;

            if (raw.StartsWith("city.", StringComparison.Ordinal))
                raw = raw.Substring("city.".Length);

            return raw;
        }

        internal static string ReadStopName(List<string> _lines, string _field)
        {
            string raw = RawSiiBlock.GetRawValue(_lines, _field);

            if (string.IsNullOrEmpty(raw) || raw == "null")
                return "--";

            raw = raw.Trim('"');

            if (raw.StartsWith("bus_stop.", StringComparison.Ordinal))
                raw = raw.Substring("bus_stop.".Length);

            if (raw.StartsWith("city.", StringComparison.Ordinal))
                raw = raw.Substring("city.".Length);

            if (raw.StartsWith("viewpoints.", StringComparison.Ordinal))
                raw = raw.Substring("viewpoints.".Length) + FormMain.GetLocalizedText("bcSatViewpointSuffix", " (viewpoint)");

            return raw.Replace('_', ' ');
        }
    }
}
