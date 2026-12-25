using System;
using System.Collections.Generic;
using System.Text;

namespace Clinic
{
    // A patient who comes without a booking and is seen now.
    // It inherits from Appointment directly (not ScheduledAppointment), so it has no Reschedule and no Cancel.
    public class EmergencyAppointment : Appointment
    {
        // ---------- Constructors ----------

        // New appointment
        public EmergencyAppointment(Doctor doctor, Patient patient, Room room, DateTime start)
            : base(doctor, patient, room, start)
        {
        }

        // Loaded from the file
        public EmergencyAppointment(int id, Doctor doctor, Patient patient, Room room, DateTime start,
                  AppointmentStatus status, string notes)
            : base(id, doctor, patient, room, start, status, notes)
        {
        }

        // ---------- Duration and price (the numbers are in ClinicConfig) ----------
        public override TimeSpan Duration
        {
            get { return TimeSpan.FromMinutes(ClinicConfig.EmergencyMinutes); }
        }

        public override decimal GetPrice()
        {
            return ClinicConfig.EmergencyPrice;
        }
    }
}
