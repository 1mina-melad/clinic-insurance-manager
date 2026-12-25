using System;

namespace Clinic
{
    public class Patient : Person
    {
        public bool IsDiabetic { get; set; }
        public bool IsSmoker { get; set; }
        public InsurancePolicy? Insurance { get; set; }   // null = no insurance

        public Patient(string name, string phone, DateTime birthDate, Gender gender,
            bool isDiabetic, bool isSmoker,
            InsurancePolicy? insurance = null, int id = 0)
            : base(name, phone, birthDate, gender, id)
        {
            IsDiabetic = isDiabetic;
            IsSmoker = isSmoker;
            Insurance = insurance;
        }

        public override string GetRole() { return "Patient"; }

        public override string ToString()
        {
            string company = Insurance == null ? "No insurance" : Insurance.CompanyName;
            return base.ToString() +
                $", Diabetic: {IsDiabetic}, Smoker: {IsSmoker}, Insurance: {company}";
        }
    }
}