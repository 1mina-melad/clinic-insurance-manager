using System.Collections.Generic;

namespace Clinic
{
    // Everything the program works with, kept together
    public class ClinicData
    {
        public Room[] Rooms { get; set; }
        public List<Doctor> Doctors { get; } = new List<Doctor>();
        public List<Patient> Patients { get; } = new List<Patient>();
        public Scheduler Scheduler { get; set; }
    }
}
