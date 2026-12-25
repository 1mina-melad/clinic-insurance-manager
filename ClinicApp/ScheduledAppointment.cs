using System;
using System.Collections.Generic;
using System.Text;

namespace Clinic
{
    // Appointments that can be moved or cancelled (FirstConsultation and FollowUp).
    // It is abstract because it does not write Duration and GetPrice, its children do.
    // EmergencyAppointment does NOT inherit from this class, so an emergency can never be moved or cancelled.
    public abstract class ScheduledAppointment : Appointment
    {
        // ---------- Constructors (they just call the ones in Appointment) ----------
        protected ScheduledAppointment(Doctor doctor, Patient patient, Room room, DateTime start)
            : base(doctor, patient, room, start)
        {
        }

        protected ScheduledAppointment(int id, Doctor doctor, Patient patient, Room room, DateTime start,
                                       AppointmentStatus status, string notes)
            : base(id, doctor, patient, room, start, status, notes)
        {
        }

        // What the patient was charged for cancelling (0 if not cancelled)
        public decimal CancellationCharge { get; internal set; }

        // ---------- Methods ----------

        // Moves the appointment to a new time and room.
        // It does not check for clashes, the Scheduler checks BEFORE calling it.
        public void Reschedule(DateTime newStart, Room newRoom)
        {
            if (Status != AppointmentStatus.Booked)
                throw new InvalidInputException("Only a booked appointment can be rescheduled.");

            Start = newStart;
            Room = newRoom;
        }

        // Cancels the appointment and returns the cancellation charge:
        //   24 hours or more before -> free
        //   2 to 24 hours before    -> late percentage of the price
        //   less than 2 hours (or after the start time) -> very late percentage of the price
        // The numbers are in ClinicConfig (Variant Card).
        public decimal Cancel(DateTime now)
        {
            if (Status != AppointmentStatus.Booked)
                throw new InvalidInputException("Only a booked appointment can be cancelled.");

            double hoursBefore = (Start - now).TotalHours;   // negative = after the start time
            Status = AppointmentStatus.Cancelled;

            if (hoursBefore >= ClinicConfig.FreeCancellationHours)
                CancellationCharge = 0m;
            else if (hoursBefore >= ClinicConfig.LateCancellationHours)
                CancellationCharge = GetPrice() * ClinicConfig.LateCancellationPercent;
            else
                CancellationCharge = GetPrice() * ClinicConfig.VeryLateCancellationPercent;

            return CancellationCharge;
        }
    }
}
