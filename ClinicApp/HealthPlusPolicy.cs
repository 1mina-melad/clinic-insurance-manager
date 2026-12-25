namespace Clinic
{
    // Company B: follow-ups and first consultations only, no emergencies
    public class HealthPlusPolicy : InsurancePolicy
    {
        public HealthPlusPolicy() : base("HealthPlus") { }

        public override decimal GetCoverage(Appointment appointment)
        {
            if (appointment is FollowUp)
                return appointment.GetPrice() * ClinicConfig.CompanyBFollowUpPercent;
            if (appointment is FirstConsultation)
                return appointment.GetPrice() * ClinicConfig.CompanyBFirstConsultationPercent;
            return 0m;
        }
    }
}
