using System;
using System.Collections.Generic;
using System.Text;

namespace Clinic
{
    // The first visit of a patient to a doctor.
    public class FirstConsultation : ScheduledAppointment
    {
        // ---------- Constructors ----------

        // New appointment
        public FirstConsultation(Doctor doctor, Patient patient, Room room, DateTime start)
            : base(doctor, patient, room, start)
        {
        }

        // Loaded from the file
        public FirstConsultation(int id, Doctor doctor, Patient patient, Room room, DateTime start,
                  AppointmentStatus status, string notes)
            : base(id, doctor, patient, room, start, status, notes)
        {
        }

        // ---------- Duration and price (the numbers are in ClinicConfig) ----------
        public override TimeSpan Duration
        {
            get { return TimeSpan.FromMinutes(ClinicConfig.FirstConsultationMinutes); }
        }

        public override decimal GetPrice()
        {
            return ClinicConfig.FirstConsultationPrice;
        }
    }
}
