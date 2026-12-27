using System;
using System.Collections.Generic;
using System.Linq;

namespace TS_SE_Tool
{
    internal enum DriverEditorEmployment
    {
        Hired,
        Dismissed,
        Pool
    }

    /// <summary>
    /// 游戏内 AI 司机工作状态：由 driver_ai.state 与 job_info.cargo 推导。
    /// </summary>
    internal enum DriverEditorWorkStatus
    {
        Resting,
        OnDuty,
        HeadingBack,
        OnDutyStopped,
        HeadingBackStopped,
        Unknown
    }

    internal enum DriverEditorSlotState
    {
        Empty,
        Truck,
        Driver,
        TruckAndDriver,
        Locked
    }

    internal sealed class DriverEditorDriver
    {
        internal string Id = "";
        internal string DisplayName = "";
        internal DriverEditorEmployment Employment;
        internal int AdrMask;
        internal int[] Skills = new int[5];
        internal string GarageId;
        internal string GarageName = "";
        internal int GarageSlot = -1;
        internal string TruckId = "";
        internal string TruckName = "";
        internal int State;
        internal int OnDutyTimer;
        internal bool HasCargo;
        internal string CargoName = "";
        internal int CargoUnits;
        internal int PlannedDistanceKm;
        internal bool HasJob;
        internal string SourceCity = "";
        internal string TargetCity = "";
        internal string SourceCompany = "";
        internal string TargetCompany = "";
        internal int RemainingHours = -1;

        internal DriverEditorWorkStatus WorkStatus
        {
            get
            {
                if (Employment != DriverEditorEmployment.Hired)
                    return DriverEditorWorkStatus.Unknown;

                switch (State)
                {
                    case 1:
                        return DriverEditorWorkStatus.Resting;
                    case 2:
                        return HasCargo ? DriverEditorWorkStatus.OnDuty : DriverEditorWorkStatus.HeadingBack;
                    case 4:
                        return HasCargo ? DriverEditorWorkStatus.OnDutyStopped : DriverEditorWorkStatus.HeadingBackStopped;
                    default:
                        return DriverEditorWorkStatus.Unknown;
                }
            }
        }

        internal bool IsWorking
        {
            get
            {
                return Employment == DriverEditorEmployment.Hired && (State == 2 || State == 4);
            }
        }

        internal DriverEditorDriver Clone()
        {
            return new DriverEditorDriver
            {
                Id = Id,
                DisplayName = DisplayName,
                Employment = Employment,
                AdrMask = AdrMask,
                Skills = Skills == null ? new int[5] : (int[])Skills.Clone(),
                GarageId = GarageId,
                GarageName = GarageName,
                GarageSlot = GarageSlot,
                TruckId = TruckId,
                TruckName = TruckName,
                State = State,
                OnDutyTimer = OnDutyTimer,
                HasCargo = HasCargo,
                CargoName = CargoName,
                CargoUnits = CargoUnits,
                PlannedDistanceKm = PlannedDistanceKm,
                HasJob = HasJob,
                SourceCity = SourceCity,
                TargetCity = TargetCity,
                SourceCompany = SourceCompany,
                TargetCompany = TargetCompany,
                RemainingHours = RemainingHours
            };
        }
    }

    internal sealed class DriverEditorTruck
    {
        internal string Id = "";
        internal string DisplayName = "";
        internal string GarageId;
        internal string LocationName = "";
        internal int GarageSlot = -1;
        // 打开编辑器时的起始位置，用于判断暂存的车辆移动是否最终又回到原处。
        internal string InitialGarageId = "";
        internal int InitialGarageSlot = -1;
    }

    /// <summary>
    /// 编辑器暂存的一次库位分配；只记录司机的最终位置，旧库位的卡车不动。
    /// </summary>
    internal sealed class DriverEditorAssignmentTarget
    {
        internal string DriverId = "";
        internal string GarageId = "";
        internal int GarageSlot = -1;
    }

    /// <summary>
    /// 编辑器暂存的车辆库位移动；与司机分配分开记录，司机+卡车一起分配后
    /// 再单独移动司机时，卡车的目标库位不会丢。
    /// </summary>
    internal sealed class DriverEditorTruckAssignmentTarget
    {
        internal string TruckId = "";
        internal string GarageId = "";
        internal int GarageSlot = -1;
    }

    internal sealed class DriverEditorSlot
    {
        internal int Number;
        internal DriverEditorSlotState State;
        internal string DriverName;
        internal string TruckName;
        internal bool IsCurrentDriver;

        internal string GetStatusText(Func<string, string, string> text)
        {
            switch (State)
            {
                case DriverEditorSlotState.Locked:
                    return text("driverEditorSlotLocked", "Locked");
                case DriverEditorSlotState.Truck:
                    return text("driverEditorSlotTruck", "Truck, no driver");
                case DriverEditorSlotState.Driver:
                    return text("driverEditorSlotDriver", "Driver, no truck");
                case DriverEditorSlotState.TruckAndDriver:
                    return text("driverEditorSlotTruckAndDriver", "Truck and driver");
                default:
                    return text("driverEditorSlotEmpty", "Empty slot");
            }
        }
    }

    internal sealed class DriverEditorGarage
    {
        internal string Id = "";
        internal string DisplayName = "";
        internal int Status;
        internal List<DriverEditorSlot> Slots = new List<DriverEditorSlot>();

        internal static int GetCapacity(int status)
        {
            switch (status)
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
    }

    internal sealed class DriverEditorDocument
    {
        internal readonly List<DriverEditorDriver> Drivers = new List<DriverEditorDriver>();
        internal readonly List<DriverEditorGarage> Garages = new List<DriverEditorGarage>();
        internal readonly List<DriverEditorTruck> Trucks = new List<DriverEditorTruck>();

        internal static bool SameSkills(DriverEditorDriver left, DriverEditorDriver right)
        {
            if (left == null || right == null || left.Skills == null || right.Skills == null)
                return false;

            return left.AdrMask == right.AdrMask && left.Skills.SequenceEqual(right.Skills);
        }

        internal static string GetTruckLabel(DriverEditorTruck truck)
        {
            string location = "";
            if (!String.IsNullOrEmpty(truck.GarageId) && truck.GarageSlot >= 0)
                location = " | " + (String.IsNullOrEmpty(truck.LocationName) ? truck.GarageId : truck.LocationName)
                    + " #" + (truck.GarageSlot + 1);

            return truck.DisplayName + location;
        }
    }
}
