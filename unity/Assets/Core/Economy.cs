using System;
using System.Collections.Generic;
using System.Globalization;

namespace Forklift.Core
{
    /// Prices, rates, and quote math. Port of scripts/economy.gd. This is the only copy of the numbers.
    public static class Economy
    {
        public const int StartingCash = 6000;
        public const int PickupPrice = 4500;
        public const int UsedServiceTruckPrice = 75000;
        public const int NewServiceTruckPrice = 250000;
        public const int StorageRentMonth = 200;
        public const int StorageRentWeek = 50;
        public const int OpenLotPrice = 150000;
        public const int DaysPerWeek = 7;
        public const int WeeksPerMonth = 4;
        public const int DayStartMinutes = 8 * 60;
        public const int DayEndMinutes = 18 * 60;
        public const int InsolvencyDays = 30;

        public const int StartingLaborRate = 85;
        public const int StartingServiceCall = 75;
        public const int StartingTravelRate = 50;
        public const int EstablishedLaborRate = 160;
        public const int EstablishedServiceCall = 180;
        public const int EstablishedTravelRate = 120;

        public const int FieldSuppliesFee = 20;
        public const int CraneHourlyFee = 40;

        public const double PartsMultUnder25 = 1.9;
        public const double PartsMultTo250 = 1.6;
        public const double PartsMultTo1000 = 1.45;
        public const double PartsMultOver1000 = 1.3;
        public const double PartsMultMajor = 1.25;
        public const double GasPricePerGallon = 3.20;
        public const double DieselPricePerGallon = 3.80;
        public const double PickupMpg = 14.0;
        public const double ServiceTruckMpg = 8.0;
        public const double MetersPerMile = 1609.344;
        public const int StartupInsuranceMonth = 250;
        public const int StartupPhoneMonth = 80;
        public const double RateJumpFraction = 0.20;
        public const int SatisfactionLeave = 25;
        public const int HandToolsPrice = 1500;
        public const int BatteryCostLow = 4000;
        public const int BatteryCostHigh = 8000;

        public const int PartHoseCost = 60;
        public const int PartStarterCost = 250;
        public const int PartBatteryCost = 5000;
        public const int PartPmKitCost = 60;
        public const int PartSealKitCost = 80;
        public const int PartWaterPumpCost = 150;
        public const int PartSteeringHoseCost = 200;
        public const int PartTireCost = 300;
        public const int PartLpgRegulatorCost = 180;
        public const int PartContactorCost = 160;

        public const int ToolRatchetPrice = 65;
        public const int ToolImpactPrice = 240;
        public const int ToolMultimeterPrice = 150;
        public const int ToolHydGaugePrice = 400;
        public const int ToolCodeReaderPrice = 1200;
        public const int ToolJackPrice = 400;
        public const int ToolTorqueWrenchPrice = 200;
        public const int ToolGreaseGunPrice = 50;
        public const int ToolHoseCrimperPrice = 2500;
        public const int ToolChainGaugePrice = 60;
        public const int ToolLpgDetectorPrice = 100;
        public const int ToolBatteryBeamPrice = 900;
        public const int ToolDrainPanPrice = 35;
        public const int ToolBrakeGaugePrice = 85;
        public const int ToolTirePressPrice = 1800;

        public const int StartingReputation = 20;
        public const int WrongGuessReputation = 2;

        public const int PartTuneupCostLow = 2;
        public const int PartTuneupCostHigh = 15;
        public const int PartOringCost = 20;
        public const int PartAxleSealCost = 280;
        public const int PartMastChainCost = 370;
        public const int PartBrakeShoeSetCost = 970;

        public const double RepairJobShare = 0.70;
        public const double PmJobShare = 0.30;
        public const int PmIntervalShortMonths = 3;
        public const int PmIntervalLongMonths = 6;

        public const int EstablishedTruckCount = 4;
        public const int EstablishedAvgInvoice = 1900;
        public const int EstablishedMonthlyRevenue = 100000;
        public const double EstablishedLaborShare = 0.50;
        public const double EstablishedGrossMarginLow = 0.40;
        public const double EstablishedGrossMarginHigh = 0.45;
        public const int EstablishedInsuranceMonth = 4000;
        public const int EstablishedVehicleCostPerTruckMonth = 1250;
        public const int EstablishedTruckPaymentLow = 1000;
        public const int EstablishedTruckPaymentHigh = 2700;
        public const double CardFeeShare = 0.01;

        public static readonly Dictionary<string, int> ToolPrices = new Dictionary<string, int>
        {
            { "hand_tools", HandToolsPrice },
            { "ratchet", ToolRatchetPrice },
            { "impact", ToolImpactPrice },
            { "multimeter", ToolMultimeterPrice },
            { "hyd_gauge", ToolHydGaugePrice },
            { "code_reader", ToolCodeReaderPrice },
            { "jack", ToolJackPrice },
            { "torque_wrench", ToolTorqueWrenchPrice },
            { "grease_gun", ToolGreaseGunPrice },
            { "hose_crimper", ToolHoseCrimperPrice },
            { "chain_gauge", ToolChainGaugePrice },
            { "lpg_detector", ToolLpgDetectorPrice },
            { "battery_beam", ToolBatteryBeamPrice },
            { "drain_pan", ToolDrainPanPrice },
            { "brake_gauge", ToolBrakeGaugePrice },
            { "tire_press", ToolTirePressPrice },
        };

        public static readonly Dictionary<string, int> CatalogPrices = new Dictionary<string, int>
        {
            { "socket_38_sae", 100 },
            { "socket_38_metric", 100 },
            { "socket_12_sae", 150 },
            { "socket_12_metric", 160 },
            { "socket_38_lot", 55 },
            { "socket_38_pair", 180 },
            { "ratchet_12", 80 },
            { "breaker_12", 50 },
            { "wrench_sae", 200 },
            { "wrench_metric", 220 },
            { "wrench_lot", 75 },
            { "wrench_set", 380 },
            { "torque_38", 100 },
            { "torque_lot", 50 },
            { "screwdriver_set", 50 },
            { "pliers_set", 120 },
            { "seal_picks", 25 },
            { "pry_set", 60 },
            { "hand_lot", 70 },
            { "clamp_meter", 140 },
            { "battery_load", 90 },
            { "hydrometer", 20 },
            { "multimeter_lot", 45 },
            { "meter_roll", 320 },
            { "lpg_lot", 45 },
            { "pressure_gauges", 80 },
            { "code_lot", 280 },
            { "jack_lot", 190 },
            { "impact_lot", 110 },
            { "brake_day", 450 },
            { "drive_38_kit", 300 },
        };

        public static readonly Dictionary<string, double> JobHours = new Dictionary<string, double>
        {
            { "pm", 1.5 },
            { "hydraulic_hose", 1.5 },
            { "cylinder_reseal", 4.0 },
            { "no_start", 1.5 },
            { "starter_alternator", 1.5 },
            { "brakes", 3.5 },
            { "mast_chain", 3.0 },
            { "cooling", 2.5 },
            { "steering", 2.5 },
            { "battery", 1.0 },
            { "tires", 1.5 },
            { "lpg", 1.5 },
        };

        public static readonly string[] RepairTypesByFrequency =
        {
            "hydraulic",
            "no_start",
            "brakes",
            "starter_alternator",
            "cooling",
            "steering",
            "battery",
            "tires",
            "mast_chain",
            "lpg_fuel",
        };

        /// Godot roundi: halves round away from zero. Math.Round without this mode is banker's rounding.
        static int Round(double value)
        {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }

        public static double PartsMultiplier(double cost, bool major)
        {
            if (major)
                return PartsMultMajor;
            if (cost < 25.0)
                return PartsMultUnder25;
            if (cost <= 250.0)
                return PartsMultTo250;
            if (cost <= 1000.0)
                return PartsMultTo1000;
            return PartsMultOver1000;
        }

        public static int SellPrice(double cost, bool major)
        {
            return Round(cost * PartsMultiplier(cost, major));
        }

        public static int SellPrice(double cost)
        {
            return SellPrice(cost, false);
        }

        /// Godot pushes an error and returns 0. A throw is louder and testable.
        public static int PartCost(string partId)
        {
            switch (partId)
            {
                case "hose":
                case "mast_hose":
                case "radiator_hose":
                case "lpg_hose":
                    return PartHoseCost;
                case "oring":
                    return PartOringCost;
                case "starter":
                    return PartStarterCost;
                case "battery":
                    return PartBatteryCost;
                case "pm_kit":
                    return PartPmKitCost;
                case "seal_kit":
                    return PartSealKitCost;
                case "water_pump":
                    return PartWaterPumpCost;
                case "steering_hose":
                case "steer_hose":
                    return PartSteeringHoseCost;
                case "tire":
                case "drive_tire":
                    return PartTireCost;
                case "mast_chain":
                    return PartMastChainCost;
                case "brake_shoes":
                    return PartBrakeShoeSetCost;
                case "lpg_regulator":
                    return PartLpgRegulatorCost;
                case "contactor":
                    return PartContactorCost;
                default:
                    throw new ArgumentException("Unknown part cost: " + partId);
            }
        }

        public static int ToolPrice(string toolId)
        {
            int price;
            if (toolId != null && ToolPrices.TryGetValue(toolId, out price))
                return price;
            return 0;
        }

        public static int CatalogPrice(string itemId)
        {
            int price;
            if (itemId != null && CatalogPrices.TryGetValue(itemId, out price))
                return price;
            return ToolPrice(itemId);
        }

        public static double BilledLaborHours(double diagnosisMinutes, double repairMinutes)
        {
            double minutes = Math.Max(diagnosisMinutes, 0.0) + Math.Max(repairMinutes, 0.0);
            if (minutes <= 0.0)
                return 0.0;
            return Math.Ceiling(minutes / 15.0) * 0.25;
        }

        public static Invoice Quote(double diagMin, double repairMin, double driveMin, double craneMin, double partCost, int laborRate, int serviceCall, int travelRate, bool major, int returnVisits)
        {
            double hours = BilledLaborHours(diagMin, repairMin);
            int labor = Round(hours * laborRate);
            int travel = Round(Math.Max(driveMin, 0.0) / 60.0 * travelRate);
            int crane = Round(Math.Max(craneMin, 0.0) / 60.0 * CraneHourlyFee);
            int parts = SellPrice(partCost, major);
            int partsCost = Round(partCost);
            int calls = serviceCall * (1 + Math.Max(returnVisits, 0));
            int total = calls + labor + travel + FieldSuppliesFee + parts + crane;
            return new Invoice
            {
                LaborHours = hours,
                Labor = labor,
                Travel = travel,
                Crane = crane,
                CraneHours = Math.Max(craneMin, 0.0) / 60.0,
                Parts = parts,
                PartsCost = partsCost,
                Supplies = FieldSuppliesFee,
                ServiceCall = calls,
                Total = total,
                Profit = total - partsCost,
            };
        }

        public static Invoice Quote(double diagMin, double repairMin, double driveMin, double craneMin, double partCost, int laborRate, int serviceCall, int travelRate)
        {
            return Quote(diagMin, repairMin, driveMin, craneMin, partCost, laborRate, serviceCall, travelRate, false, 0);
        }

        public static int FuelCost(double gasGal, double dieselGal)
        {
            return Round(gasGal * GasPricePerGallon + dieselGal * DieselPricePerGallon);
        }

        public static int CardFee(int total)
        {
            return Round(total * CardFeeShare);
        }

        public static string Money(int amount)
        {
            bool negative = amount < 0;
            int abs = negative ? -amount : amount;
            string digits = abs.ToString(CultureInfo.InvariantCulture);
            string grouped = "";
            while (digits.Length > 3)
            {
                grouped = "," + digits.Substring(digits.Length - 3, 3) + grouped;
                digits = digits.Substring(0, digits.Length - 3);
            }
            grouped = digits + grouped;
            if (negative)
                return "-$" + grouped;
            return "$" + grouped;
        }
    }
}
