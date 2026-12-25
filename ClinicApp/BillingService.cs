namespace Clinic
{
    // Works out who pays what
    public class BillingService
    {
        // What the insurance company pays (nothing for a cancelled appointment)
        public decimal InsuranceShare(Appointment a)
        {
            if (a == null) throw new InvalidInputException("Appointment is required.");
            if (a.Status == AppointmentStatus.Cancelled || a.Patient.Insurance == null) return 0m;
            return a.Patient.Insurance.GetCoverage(a);
        }

        // What the patient pays. A cancelled appointment costs only the cancellation charge.
        public decimal PatientShare(Appointment a)
        {
            if (a == null) throw new InvalidInputException("Appointment is required.");
            if (a.Status == AppointmentStatus.Cancelled)
            {
                ScheduledAppointment s = a as ScheduledAppointment;
                return s == null ? 0m : s.CancellationCharge;
            }
            return a.GetPrice() - InsuranceShare(a);
        }

        // Total owed: completed visits and cancellation charges (booked visits are not due yet)
        public decimal PatientTotal(Patient patient, Appointment[] all)
        {
            if (patient == null) throw new InvalidInputException("Patient is required.");

            decimal total = 0m;
            foreach (Appointment a in all)
            {
                if (a.Patient.Id == patient.Id && a.Status != AppointmentStatus.Booked)
                    total += PatientShare(a);
            }
            return total;
        }
    }
}
