using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using TS_SE_Tool.Save.Items;

// TS_SE_Tool.Company is the list model; the savefile block is Save.Items.Company.
using CompanyBlock = TS_SE_Tool.Save.Items.Company;

namespace TS_SE_Tool.Save.Jobs
{
    /// <summary>
    /// Read + generate service for the truck freight market
    /// (<c>company.job_offer[]</c> -&gt; <c>job_offer_data</c>).
    /// Slot access goes through <see cref="EnsureSlot"/>, which grows <c>company.job_offer</c>
    /// before an index is written.
    /// </summary>
    internal sealed class TruckJobService
    {
        private readonly SiiNunit _sii;

        internal TruckJobService(SiiNunit _sii)
        {
            if (_sii == null) throw new ArgumentNullException("_sii");
            this._sii = _sii;
        }

        internal SiiNunit Save { get { return _sii; } }

        internal IEnumerable<string> CompanyNames()
        {
            foreach (string id in _sii.Economy.companies)
            {
                if (string.IsNullOrEmpty(id) || id == "null") continue;
                yield return id;
            }
        }

        internal CompanyBlock FindCompany(string _blockName)
        {
            if (string.IsNullOrEmpty(_blockName)) return null;

            object item;
            if (!_sii.SiiNitems.TryGetValue(_blockName, out item)) return null;

            return item as CompanyBlock;
        }

        internal Job_offer_Data FindOffer(string _uid)
        {
            if (string.IsNullOrEmpty(_uid)) return null;

            object item;
            if (!_sii.SiiNitems.TryGetValue(_uid, out item)) return null;

            return item as Job_offer_Data;
        }

        internal static bool IsEmptySlot(Job_offer_Data _offer)
        {
            if (_offer == null) return false;

            string cargo = Line_offer_Data.Unquote(_offer.cargo);
            string target = Line_offer_Data.Unquote(_offer.target.ToString());

            return cargo.Length == 0 || cargo == "null" || target.Length == 0 || target == "null";
        }

        // ------------------------------------------------------------------
        // read
        // ------------------------------------------------------------------

        internal List<JobOfferRow> Rows(string _companyName, bool _includeEmpty)
        {
            List<JobOfferRow> result = new List<JobOfferRow>();
            long gameTime = _sii.Economy.game_time.ClampToInt64();

            CompanyBlock company = FindCompany(_companyName);
            if (company == null) return result;

            foreach (string uid in company.job_offer)
            {
                if (string.IsNullOrEmpty(uid) || uid == "null") continue;

                Job_offer_Data offer = FindOffer(uid);
                if (offer == null) continue;
                if (IsEmptySlot(offer) && !_includeEmpty) continue;

                JobOfferRow row = new JobOfferRow();
                row.Uid = uid;
                row.Source = _companyName;

                string cargo = Line_offer_Data.Unquote(offer.cargo);
                row.Kind = cargo.StartsWith("cargo.", StringComparison.Ordinal)
                    ? cargo.Substring("cargo.".Length) : cargo;

                string target = Line_offer_Data.Unquote(offer.target.ToString());
                if (target.Length > 0 && target != "null") row.Targets.Add(target);

                row.LegsKm.Add(offer.shortest_distance_km.ClampToInt64());
                row.TotalKm = offer.shortest_distance_km.ClampToInt64();
                row.TotalFerryMinutes = offer.ferry_time.ClampToInt64();
                row.Vehicle = Line_offer_Data.Unquote(offer.company_truck);
                row.Expiration = offer.expiration_time == null ? 0 : offer.expiration_time.Value.ClampToInt64();
                row.IsEmpty = IsEmptySlot(offer);
                row.IsExpired = !row.IsEmpty && row.Expiration <= gameTime;
                row.Extra = "units " + offer.units_count.ClampToInt64().ToString();

                result.Add(row);
            }

            return result;
        }

        internal int SlotCount(string _companyName)
        {
            CompanyBlock company = FindCompany(_companyName);
            return company == null ? 0 : company.job_offer.Count(x => !string.IsNullOrEmpty(x) && x != "null");
        }

        internal int EmptySlotCount(string _companyName)
        {
            int n = 0;

            CompanyBlock company = FindCompany(_companyName);
            if (company == null) return 0;

            foreach (string uid in company.job_offer)
            {
                Job_offer_Data offer = FindOffer(uid);
                if (offer != null && IsEmptySlot(offer)) n++;
            }

            return n;
        }

        // ------------------------------------------------------------------
        // generate
        // ------------------------------------------------------------------

        /// <summary>
        /// Returns a slot of <paramref name="_companyName"/> that is safe to overwrite,
        /// creating and registering a new <c>job_offer_data</c> block when the company
        /// has no free slot left.
        /// </summary>
        internal string EnsureSlot(string _companyName, out bool _created)
        {
            _created = false;

            CompanyBlock company = FindCompany(_companyName);
            if (company == null) return "";

            foreach (string uid in company.job_offer)
            {
                Job_offer_Data offer = FindOffer(uid);
                if (offer != null && IsEmptySlot(offer)) return uid;
            }

            string newUid = JobUidAllocator.Next(_sii);
            Job_offer_Data created = new Job_offer_Data();

            created.target = "\"\"";
            created.cargo = "null";
            created.company_truck = "\"\"";
            created.trailer_variant = "null";
            created.trailer_definition = "null";

            _sii.SiiNitems[newUid] = created;
            company.job_offer.Add(newUid);

            _created = true;
            return newUid;
        }

        /// <summary>
        /// Writes one offer into a slot of <paramref name="_companyName"/>.
        /// Mirrors the field set written by <c>JobAdded</c> so the freight market tab
        /// keeps producing identical blocks.
        /// </summary>
        internal bool Write(string _companyName, string _uid, JobWriteValues _values)
        {
            Job_offer_Data offer = FindOffer(_uid);
            if (offer == null || _values == null) return false;

            offer.target = Line_offer_Data.Quote(_values.Target);
            offer.expiration_time = _values.ExpirationTime;
            offer.urgency = _values.Urgency;
            offer.shortest_distance_km = _values.DistanceKm;
            offer.ferry_time = _values.FerryTime;
            offer.ferry_price = _values.FerryPrice;
            offer.cargo = _values.Cargo;
            offer.company_truck = _values.CompanyTruck;
            offer.trailer_variant = _values.TrailerVariant;
            offer.trailer_definition = _values.TrailerDefinition;
            offer.units_count = _values.UnitsCount;

            return true;
        }

        /// <summary>Empties a slot without deleting the block.</summary>
        internal bool Clear(string _uid)
        {
            Job_offer_Data offer = FindOffer(_uid);
            if (offer == null) return false;

            offer.target = "\"\"";
            offer.expiration_time = 4294967295;
            offer.urgency = 4294967295;
            offer.shortest_distance_km = 0;
            offer.ferry_time = 0;
            offer.ferry_price = 0;
            offer.cargo = "null";
            offer.company_truck = "\"\"";
            offer.trailer_variant = "null";
            offer.trailer_definition = "null";
            offer.units_count = 0;

            return true;
        }
    }

    /// <summary>Value bag for <see cref="TruckJobService.Write"/>.</summary>
    internal sealed class JobWriteValues
    {
        internal string Target = "";
        internal SaveNumber ExpirationTime = 0;
        internal SaveNumber Urgency = 0;
        internal SaveNumber DistanceKm = 0;
        internal SaveNumber FerryTime = 0;
        internal SaveNumber FerryPrice = 0;
        internal string Cargo = "null";
        internal string CompanyTruck = "\"\"";
        internal string TrailerVariant = "null";
        internal string TrailerDefinition = "null";
        internal SaveNumber UnitsCount = 0;
    }
}
