using System;
using System.Collections.Generic;
using System.Text;

namespace Clinic
{
    // A return visit after the first consultation.
    public class FollowUp : ScheduledAppointment
    {
        // ---------- Constructors ----------

        // New appointment
        public FollowUp(Doctor doctor, Patient patient, Room room, DateTime start)
            : base(doctor, patient, room, start)
        {
        }

        // Loaded from the file
        public FollowUp(int id, Doctor doctor, Patient patient, Room room, DateTime start,
                  AppointmentStatus status, string notes)
            : base(id, doctor, patient, room, start, status, notes)
        {
        }

        // ---------- Duration and price (the numbers are in ClinicConfig) ----------
        public override TimeSpan Duration
        {
            get { return TimeSpan.FromMinutes(ClinicConfig.FollowUpMinutes); }
        }

        public override decimal GetPrice()
        {
            return ClinicConfig.FollowUpPrice;
        }
    }
}
