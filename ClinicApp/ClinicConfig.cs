using System;
using System.Collections.Generic;
using System.Text;

namespace Clinic
    {
    // All the numbers from the Variant Card are in this one class.
    // If a number changes, we change it here only and nothing else.
    // (const = a value that never changes; static = we use it as ClinicConfig.Something)
    // NOTE: these values are made up for development. Replace them with the real card.
    public static class ClinicConfig
    {
        // ---------- Duration of each appointment (minutes) ----------
        public const int FirstConsultationMinutes = 30;
        public const int FollowUpMinutes = 15;
        public const int EmergencyMinutes = 45;

        // ---------- Price of each appointment (EGP) ----------
        public const decimal FirstConsultationPrice = 600m;
        public const decimal FollowUpPrice = 300m;
        public const decimal EmergencyPrice = 1200m;

        // ---------- Cancellation charge (a percentage of the price) ----------
        public const int FreeCancellationHours = 24;               // 24 hours or more before: free
        public const int LateCancellationHours = 2;                // between 2 and 24 hours before: late
        public const decimal LateCancellationPercent = 0.20m;      // 20% of the price
        public const decimal VeryLateCancellationPercent = 0.50m;  // less than 2 hours, or after the start: 50%

        // ---------- Insurance ----------
        // Company A (MedCare): pays 80% of the price, but never more than 500
        public const decimal CompanyAPercent = 0.80m;
        public const decimal CompanyACap = 500m;
        // Company B (HealthPlus): pays 100% of a follow-up and 50% of a first consultation.
        // It does not pay for emergencies.
        public const decimal CompanyBFollowUpPercent = 1.00m;
        public const decimal CompanyBFirstConsultationPercent = 0.50m;

        // ---------- Clinic ----------
        public const int RoomCount = 4;
        public const int MaxAppointments = 500;   // size of the array that holds all appointments
        public const string DataFile = "clinic-data.json";
    }
}

