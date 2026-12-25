namespace Clinic
{
    public abstract class InsurancePolicy
    {
        public string CompanyName { get; }

        protected InsurancePolicy(string companyName)
        {
            CompanyName = companyName;
        }

        // How much the company pays for this appointment
        public abstract decimal GetCoverage(Appointment appointment);
    }
}