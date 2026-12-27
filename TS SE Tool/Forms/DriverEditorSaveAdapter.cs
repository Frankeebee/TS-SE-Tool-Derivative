using System;
using System.Collections.Generic;
using System.Linq;
using TS_SE_Tool.Save.Items;

namespace TS_SE_Tool
{
    /// <summary>
    /// 从主工具已加载的内存存档生成编辑器快照，并把编辑器确认过的库位分配
    /// 写回内存中的 GaragesList / Driver_AI。这里不读写 game.sii，也不增删
    /// Player.drivers / Player.trucks；实际存档由主界面的保存流程写出。
    /// </summary>
    internal static class DriverEditorSaveAdapter
    {
        internal static DriverEditorDocument Create(
            SiiNunit sii,
            IEnumerable<Garages> garages,
            Dictionary<string, string> driverNames,
            Dictionary<string, string> truckBrands,
            Dictionary<string, string> cityNames = null,
            Dictionary<string, string> companyNames = null,
            Dictionary<string, string> cargoNames = null)
        {
            DriverEditorDocument document = new DriverEditorDocument();
            if (sii == null || sii.Economy == null || sii.Player == null)
                return document;

            List<Garages> sourceGarages = garages == null ? new List<Garages>() : garages.ToList();
            HashSet<string> ownedTrucks = new HashSet<string>(sii.Player.trucks ?? new List<string>(), StringComparer.Ordinal);
            int gameTime = sii.Economy.game_time.ClampToInt32();
            Dictionary<string, int> finishTimes = GetDriverFinishTimes(sii);

            foreach (string id in sii.Player.drivers ?? new List<string>())
                AddDriver(document, sii, id, DriverEditorEmployment.Hired, driverNames,
                    cityNames, companyNames, cargoNames, finishTimes, gameTime);
            foreach (string id in sii.Player.dismissed_drivers ?? new List<string>())
                AddDriver(document, sii, id, DriverEditorEmployment.Dismissed, driverNames,
                    cityNames, companyNames, cargoNames, finishTimes, gameTime);
            foreach (string id in sii.Economy.driver_pool ?? new List<string>())
                AddDriver(document, sii, id, DriverEditorEmployment.Pool, driverNames,
                    cityNames, companyNames, cargoNames, finishTimes, gameTime);

            foreach (string id in ownedTrucks)
            {
                DriverEditorTruck truck = GetTruck(document, id);
                truck.DisplayName = GetTruckName(sii, id, truckBrands);
            }

            foreach (Garages garage in sourceGarages)
            {
                if (garage == null)
                    continue;

                int status = garage.GarageStatus.ClampToInt32();
                int capacity = DriverEditorGarage.GetCapacity(status);
                if (capacity == 0)
                    continue;

                DriverEditorGarage editorGarage = new DriverEditorGarage
                {
                    Id = garage.GarageName,
                    DisplayName = String.IsNullOrEmpty(garage.GarageNameTranslated)
                        ? garage.GarageName : garage.GarageNameTranslated,
                    Status = status
                };

                for (int index = 0; index < 5; index++)
                {
                    string driverId = GetSlotId(garage.Drivers, index);
                    string truckId = GetSlotId(garage.Vehicles, index);
                    if (!ownedTrucks.Contains(truckId))
                        truckId = null;

                    DriverEditorSlot slot = new DriverEditorSlot { Number = index + 1 };
                    if (index >= capacity)
                        slot.State = DriverEditorSlotState.Locked;
                    else if (IsRealId(driverId) && IsRealId(truckId))
                        slot.State = DriverEditorSlotState.TruckAndDriver;
                    else if (IsRealId(truckId))
                        slot.State = DriverEditorSlotState.Truck;
                    else if (IsRealId(driverId))
                        slot.State = DriverEditorSlotState.Driver;
                    else
                        slot.State = DriverEditorSlotState.Empty;

                    slot.DriverName = GetDriverName(driverId, driverNames);
                    if (IsRealId(truckId))
                    {
                        DriverEditorTruck truck = GetTruck(document, truckId);
                        slot.TruckName = truck.DisplayName;
                        if (String.IsNullOrEmpty(truck.GarageId))
                        {
                            truck.GarageId = editorGarage.Id;
                            truck.LocationName = editorGarage.DisplayName;
                            truck.GarageSlot = index;
                            truck.InitialGarageId = editorGarage.Id;
                            truck.InitialGarageSlot = index;
                        }
                    }

                    DriverEditorDriver driver = document.Drivers.FirstOrDefault(x => x.Id == driverId);
                    if (driver != null && driver.Employment == DriverEditorEmployment.Hired && index < capacity)
                    {
                        driver.GarageId = editorGarage.Id;
                        driver.GarageName = editorGarage.DisplayName;
                        driver.GarageSlot = index;
                        driver.TruckId = IsRealId(truckId) ? truckId : "";
                        driver.TruckName = slot.TruckName ?? "";
                    }

                    editorGarage.Slots.Add(slot);
                }

                document.Garages.Add(editorGarage);
            }

            document.Garages.Sort((x, y) => StringComparer.CurrentCulture.Compare(x.DisplayName, y.DisplayName));
            return document;
        }

        private static void AddDriver(DriverEditorDocument document, SiiNunit sii, string id,
            DriverEditorEmployment employment, Dictionary<string, string> names,
            Dictionary<string, string> cityNames, Dictionary<string, string> companyNames,
            Dictionary<string, string> cargoNames, Dictionary<string, int> finishTimes, int gameTime)
        {
            if (!IsRealId(id) || !sii.SiiNitems.ContainsKey(id))
                return;
            if (!(sii.SiiNitems[id] is Driver_AI))
                return; // 只收 Driver_AI，玩家司机等其它类型跳过。
            if (document.Drivers.Any(x => x.Id == id))
                return;

            Driver_AI source = sii.SiiNitems[id];
            int state = source.state.ClampToInt32();
            DriverEditorDriver driver = new DriverEditorDriver
            {
                Id = id,
                DisplayName = GetDriverName(id, names),
                Employment = employment,
                AdrMask = source.adr.ClampToInt32(),
                Skills = new[]
                {
                    source.long_dist.ClampToInt32(), source.heavy.ClampToInt32(),
                    source.fragile.ClampToInt32(), source.urgent.ClampToInt32(),
                    source.mechanical.ClampToInt32()
                },
                State = state,
                OnDutyTimer = source.on_duty_timer.ClampToInt32()
            };
            for (int i = 0; i < driver.Skills.Length; i++)
                driver.Skills[i] = Math.Max(0, Math.Min(6, driver.Skills[i]));

            // 只有已雇佣且 state 为 2/4 的司机才有当前任务；司机池/已解雇司机的历史 job_info 不计。
            if (employment == DriverEditorEmployment.Hired && (state == 2 || state == 4))
            {
                Job_Info job = GetJob(sii, source.driver_job);
                if (job != null)
                    FillJob(driver, source, job, cityNames, companyNames, cargoNames);

                int finishTime;
                if (finishTimes.TryGetValue(id, out finishTime) && finishTime > gameTime)
                    driver.RemainingHours = (int)Math.Round((finishTime - gameTime) / 60.0,
                        MidpointRounding.AwayFromZero);
            }

            document.Drivers.Add(driver);
        }

        private static Job_Info GetJob(SiiNunit sii, string jobId)
        {
            if (!IsRealId(jobId) || !sii.SiiNitems.ContainsKey(jobId))
                return null;
            return sii.SiiNitems[jobId] as Job_Info;
        }

        private static void FillJob(DriverEditorDriver driver, Driver_AI source, Job_Info job,
            Dictionary<string, string> cityNames, Dictionary<string, string> companyNames,
            Dictionary<string, string> cargoNames)
        {
            driver.HasJob = true;
            if (IsRealId(job.cargo))
            {
                driver.HasCargo = true;
                string cargoKey = StripPrefix(job.cargo, "cargo.");
                driver.CargoName = Translate(cargoNames, cargoKey, Humanize(cargoKey));
            }
            driver.CargoUnits = job.units_count.ClampToInt32();
            driver.PlannedDistanceKm = job.planned_distance_km.ClampToInt32();

            string sourceCityToken = GetLastToken(job.source_company);
            if (!IsRealId(sourceCityToken))
                sourceCityToken = source.current_city.Value;
            string targetCityToken = GetLastToken(job.target_company);
            if (!IsRealId(targetCityToken))
                targetCityToken = source.hometown.Value;
            driver.SourceCity = Translate(cityNames, sourceCityToken, Humanize(sourceCityToken));
            driver.TargetCity = Translate(cityNames, targetCityToken, Humanize(targetCityToken));

            string sourceCompanyToken = GetCompanyToken(job.source_company);
            driver.SourceCompany = ResolveCompanyName(companyNames, sourceCompanyToken);
            string targetCompanyToken = GetCompanyToken(job.target_company);
            driver.TargetCompany = ResolveCompanyName(companyNames, targetCompanyToken);
        }

        /// <summary>
        /// 把编辑器暂存的库位分配写回内存：司机分配只改 garage.drivers 槽位与
        /// hometown/current_city，卡车分配只改 garage.vehicles 槽位，不增删
        /// Player.drivers / Player.trucks 和利润记录，也不写 assigned_truck* /
        /// adopted_truck / slot_truck_* 快照。全部校验通过后才开始改动。
        /// </summary>
        internal static bool TryApplyAssignments(SiiNunit sii, List<Garages> garages,
            IEnumerable<DriverEditorAssignmentTarget> driverAssignments,
            IEnumerable<DriverEditorTruckAssignmentTarget> truckAssignments,
            out string error)
        {
            error = null;
            List<DriverEditorAssignmentTarget> driverTargets = driverAssignments == null
                ? new List<DriverEditorAssignmentTarget>() : driverAssignments.ToList();
            List<DriverEditorTruckAssignmentTarget> truckTargets = truckAssignments == null
                ? new List<DriverEditorTruckAssignmentTarget>() : truckAssignments.ToList();
            if (driverTargets.Count == 0 && truckTargets.Count == 0)
                return true;
            if (sii == null || sii.Player == null || sii.Economy == null || garages == null)
            {
                error = "The save data is not available.";
                return false;
            }
            if (DriverModGuard.DriversTabLocked)
            {
                error = "Assignment changes are disabled when the driver mod guard is active.";
                return false;
            }

            HashSet<string> hiredDrivers = new HashSet<string>(
                sii.Player.drivers ?? new List<string>(), StringComparer.Ordinal);
            HashSet<string> ownedTrucks = new HashSet<string>(
                sii.Player.trucks ?? new List<string>(), StringComparer.Ordinal);
            HashSet<string> movingDrivers = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> movingTrucks = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> driverTargetSlots = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> truckTargetSlots = new HashSet<string>(StringComparer.Ordinal);

            // 先整体校验所有目标，任一不合格直接返回，不改动任何槽位。
            foreach (DriverEditorAssignmentTarget target in driverTargets)
            {
                if (target == null || !IsRealId(target.DriverId) || !IsRealId(target.GarageId))
                {
                    error = "The driver assignment list contains an invalid target.";
                    return false;
                }
                if (!movingDrivers.Add(target.DriverId))
                {
                    error = "Driver " + target.DriverId + " appears more than once in the assignment list.";
                    return false;
                }
                if (!hiredDrivers.Contains(target.DriverId))
                {
                    error = "Driver " + target.DriverId + " is not hired.";
                    return false;
                }
                if (sii.Player.drivers.Count > 0 && target.DriverId == sii.Player.drivers[0])
                {
                    error = "The player driver cannot be reassigned.";
                    return false;
                }

                Driver_AI driver = null;
                if (sii.SiiNitems.ContainsKey(target.DriverId))
                    driver = sii.SiiNitems[target.DriverId] as Driver_AI;
                if (driver == null)
                {
                    error = "Driver " + target.DriverId + " is not an editable AI driver.";
                    return false;
                }
                if (driver.state.ClampToInt32() != 1)
                {
                    error = "Driver " + target.DriverId + " is working and cannot be reassigned.";
                    return false;
                }

                Garages garage = garages.FirstOrDefault(x => x != null && x.GarageName == target.GarageId);
                if (garage == null)
                {
                    error = "Garage " + target.GarageId + " was not found.";
                    return false;
                }
                int capacity = GetGarageCapacity(garage.GarageStatus);
                if (target.GarageSlot < 0 || target.GarageSlot >= capacity)
                {
                    error = "Garage " + target.GarageId + " slot " + (target.GarageSlot + 1)
                        + " is outside the current garage capacity.";
                    return false;
                }
                if (garage.Drivers == null)
                {
                    error = "Garage " + target.GarageId + " has no driver slot data.";
                    return false;
                }

                string slotKey = target.GarageId + "\u0001" + target.GarageSlot;
                if (!driverTargetSlots.Add(slotKey))
                {
                    error = "Two driver assignments target the same garage slot.";
                    return false;
                }
            }

            foreach (DriverEditorTruckAssignmentTarget target in truckTargets)
            {
                if (target == null || !IsRealId(target.TruckId) || !IsRealId(target.GarageId))
                {
                    error = "The truck assignment list contains an invalid target.";
                    return false;
                }
                if (!movingTrucks.Add(target.TruckId))
                {
                    error = "Truck " + target.TruckId + " appears more than once in the assignment list.";
                    return false;
                }
                if (!ownedTrucks.Contains(target.TruckId))
                {
                    error = "Truck " + target.TruckId + " is not owned by the player.";
                    return false;
                }
                if (!sii.SiiNitems.ContainsKey(target.TruckId))
                {
                    error = "Truck " + target.TruckId + " was not found in the save.";
                    return false;
                }

                Garages garage = garages.FirstOrDefault(x => x != null && x.GarageName == target.GarageId);
                if (garage == null)
                {
                    error = "Garage " + target.GarageId + " was not found.";
                    return false;
                }
                int capacity = GetGarageCapacity(garage.GarageStatus);
                if (target.GarageSlot < 0 || target.GarageSlot >= capacity)
                {
                    error = "Garage " + target.GarageId + " slot " + (target.GarageSlot + 1)
                        + " is outside the current garage capacity.";
                    return false;
                }
                if (garage.Vehicles == null)
                {
                    error = "Garage " + target.GarageId + " has no vehicle slot data.";
                    return false;
                }

                string slotKey = target.GarageId + "\u0001" + target.GarageSlot;
                if (!truckTargetSlots.Add(slotKey))
                {
                    error = "Two truck assignments target the same garage slot.";
                    return false;
                }
            }

            // 所有即将移动的司机/卡车先视为已离开原槽位；目标槽位只能空着或由本次移动腾空。
            foreach (DriverEditorAssignmentTarget target in driverTargets)
            {
                Garages garage = garages.First(x => x != null && x.GarageName == target.GarageId);
                string occupant = garage.Drivers != null && target.GarageSlot < garage.Drivers.Count
                    ? garage.Drivers[target.GarageSlot] : null;
                if (IsRealId(occupant) && !movingDrivers.Contains(occupant))
                {
                    error = "Garage " + target.GarageId + " slot " + (target.GarageSlot + 1)
                        + " is already occupied by " + occupant + ".";
                    return false;
                }
            }
            foreach (DriverEditorTruckAssignmentTarget target in truckTargets)
            {
                Garages garage = garages.First(x => x != null && x.GarageName == target.GarageId);
                string occupant = garage.Vehicles != null && target.GarageSlot < garage.Vehicles.Count
                    ? garage.Vehicles[target.GarageSlot] : null;
                if (IsRealId(occupant) && !movingTrucks.Contains(occupant))
                {
                    error = "Garage " + target.GarageId + " slot " + (target.GarageSlot + 1)
                        + " is already occupied by truck " + occupant + ".";
                    return false;
                }
            }

            // 提交：先清原槽位，再写目标槽位与司机所在城市。没有移动的车辆保持原样。
            foreach (Garages garage in garages.Where(x => x != null))
            {
                if (garage.Drivers != null)
                {
                    for (int index = 0; index < garage.Drivers.Count; index++)
                    {
                        if (IsRealId(garage.Drivers[index]) && movingDrivers.Contains(garage.Drivers[index]))
                            garage.Drivers[index] = null;
                    }
                }
                if (garage.Vehicles != null)
                {
                    for (int index = 0; index < garage.Vehicles.Count; index++)
                    {
                        if (IsRealId(garage.Vehicles[index]) && movingTrucks.Contains(garage.Vehicles[index]))
                            garage.Vehicles[index] = null;
                    }
                }
            }

            foreach (DriverEditorAssignmentTarget target in driverTargets)
            {
                Garages garage = garages.First(x => x != null && x.GarageName == target.GarageId);
                while (garage.Drivers.Count <= target.GarageSlot)
                    garage.Drivers.Add(null);
                garage.Drivers[target.GarageSlot] = target.DriverId;

                Driver_AI driver = (Driver_AI)sii.SiiNitems[target.DriverId];
                driver.hometown = garage.GarageName;
                driver.current_city = garage.GarageName;
            }
            foreach (DriverEditorTruckAssignmentTarget target in truckTargets)
            {
                Garages garage = garages.First(x => x != null && x.GarageName == target.GarageId);
                while (garage.Vehicles.Count <= target.GarageSlot)
                    garage.Vehicles.Add(null);
                garage.Vehicles[target.GarageSlot] = target.TruckId;
            }

            return true;
        }

        private static int GetGarageCapacity(SaveNumber status)
        {
            switch (status.ClampToInt32())
            {
                case 2:
                    return 3;
                case 3:
                    return 5;
                case 6:
                    return 1;
                default:
                    return 0;
            }
        }

        /// <summary>
        /// 司机任务完成时间：economy_event_queue 中指向该司机、param=4 的最晚事件时间，用于估算剩余小时数。
        /// </summary>
        private static Dictionary<string, int> GetDriverFinishTimes(SiiNunit sii)
        {
            Dictionary<string, int> result = new Dictionary<string, int>(StringComparer.Ordinal);
            string queueId = sii.Economy == null ? null : sii.Economy.event_queue;
            if (!IsRealId(queueId) || !sii.SiiNitems.ContainsKey(queueId))
                return result;

            Economy_event_Queue queue = sii.SiiNitems[queueId] as Economy_event_Queue;
            if (queue == null || queue.data == null)
                return result;

            foreach (string eventId in queue.data)
            {
                if (!IsRealId(eventId) || !sii.SiiNitems.ContainsKey(eventId))
                    continue;
                Economy_event economyEvent = sii.SiiNitems[eventId] as Economy_event;
                if (economyEvent == null || economyEvent.param.ClampToInt32() != 4)
                    continue;

                string unit = economyEvent.unit_link == null ? "" : economyEvent.unit_link.Trim();
                if (!IsRealId(unit))
                    continue;
                int time = economyEvent.time.ClampToInt32();
                int existing;
                if (!result.TryGetValue(unit, out existing) || time > existing)
                    result[unit] = time;
            }
            return result;
        }

        private static string StripPrefix(string value, string prefix)
        {
            if (String.IsNullOrEmpty(value))
                return "";
            return value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                ? value.Substring(prefix.Length) : value;
        }

        private static string GetLastToken(string value)
        {
            if (!IsRealId(value))
                return "";
            string[] parts = value.Trim().Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 0 ? "" : parts[parts.Length - 1];
        }

        private static string GetCompanyToken(string value)
        {
            if (!IsRealId(value))
                return "";
            string[] parts = value.Trim().Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return "";
            return parts.Length >= 2 ? parts[parts.Length - 2] : parts[0];
        }

        private static string Translate(Dictionary<string, string> dictionary, string key, string fallback)
        {
            string value;
            if (!String.IsNullOrEmpty(key) && dictionary != null
                && dictionary.TryGetValue(key, out value) && !String.IsNullOrWhiteSpace(value))
                return value;
            return fallback;
        }

        private static string ResolveCompanyName(Dictionary<string, string> dictionary, string token)
        {
            if (!IsRealId(token))
                return "";
            return Translate(dictionary, token, Humanize(token));
        }

        private static string Humanize(string token)
        {
            if (String.IsNullOrEmpty(token))
                return "";
            return String.Join(" ", token.Split(new[] { '_' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(Utilities.TextUtilities.CapitalizeWord));
        }

        private static string GetTruckName(SiiNunit sii, string id, Dictionary<string, string> brands)
        {
            if (!sii.SiiNitems.ContainsKey(id) || !(sii.SiiNitems[id] is Vehicle))
                return id;
            Vehicle vehicle = (Vehicle)sii.SiiNitems[id];
            string brandId = null;
            foreach (string accessoryId in vehicle.accessories ?? new List<string>())
            {
                if (!IsRealId(accessoryId) || !sii.SiiNitems.ContainsKey(accessoryId))
                    continue;
                Vehicle_Accessory accessory = sii.SiiNitems[accessoryId] as Vehicle_Accessory;
                if (accessory == null || accessory.accType != "basepart" || String.IsNullOrEmpty(accessory.data_path))
                    continue;
                string[] parts = accessory.data_path.Split(new[] { '"' }, StringSplitOptions.RemoveEmptyEntries)[0]
                    .Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                    brandId = parts[parts.Length - 2];
                break;
            }
            string brand = id;
            if (!String.IsNullOrEmpty(brandId))
            {
                brand = String.Join(" ", brandId.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(Utilities.TextUtilities.CapitalizeWord));
                string translated;
                if (brands != null && brands.TryGetValue(brandId, out translated) && !String.IsNullOrEmpty(translated))
                    brand = translated;
            }
            string plate = vehicle.license_plate.Value;
            if (!String.IsNullOrEmpty(plate))
            {
                int separator = plate.IndexOf('|');
                if (separator >= 0)
                    plate = plate.Substring(0, separator);
                // license_plate 里可能带有 <align>/<font>/<offset>/<img> 等 SII 标记。
                plate = System.Text.RegularExpressions.Regex.Replace(plate, "<[^>]*>", "")
                    .Replace("\"", "").Trim().TrimEnd('.');
            }
            return String.IsNullOrEmpty(plate) ? brand : brand + " [" + plate + "]";
        }

        private static DriverEditorTruck GetTruck(DriverEditorDocument document, string id)
        {
            DriverEditorTruck truck = document.Trucks.FirstOrDefault(x => x.Id == id);
            if (truck == null)
            {
                truck = new DriverEditorTruck { Id = id, DisplayName = id };
                document.Trucks.Add(truck);
            }
            return truck;
        }

        private static string GetDriverName(string id, Dictionary<string, string> names)
        {
            if (!IsRealId(id))
                return "";
            string name;
            if (!DriverModGuard.ForceRawDriverIds && names != null && names.TryGetValue(id, out name)
                && !String.IsNullOrWhiteSpace(name))
                return name.TrimStart('+');
            return id;
        }

        private static string GetSlotId(List<string> values, int index)
        {
            if (values == null || index < 0 || index >= values.Count || !IsRealId(values[index]))
                return null;
            return values[index];
        }

        private static bool IsRealId(string id)
        {
            return !String.IsNullOrWhiteSpace(id) && !String.Equals(id.Trim(), "null", StringComparison.OrdinalIgnoreCase);
        }
    }
}
