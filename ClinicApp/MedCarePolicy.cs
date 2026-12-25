using System;

namespace Clinic
{
    // Company A: pays a percentage of the price, up to a cap
    public class MedCarePolicy : InsurancePolicy
    {
        public MedCarePolicy() : base("MedCare") { }

        public override decimal GetCoverage(Appointment appointment)
        {
            return Math.Min(appointment.GetPrice() * ClinicConfig.CompanyAPercent, ClinicConfig.CompanyACap);
        }
    }
}
