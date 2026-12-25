using System;
using System.Collections.Generic;

namespace Clinic
{
    public class Doctor : Person
    {
        private List<WorkingShift> shifts = new List<WorkingShift>();

        public Speciality Speciality { get; }
        public IReadOnlyList<WorkingShift> Shifts { get { return shifts; } }

        public Doctor(string name, string phone, DateTime birthDate, Gender gender,
            Speciality speciality, WorkingShift firstShift, int id = 0)
            : base(name, phone, birthDate, gender, id)
        {
            Speciality = speciality;
            AddShift(firstShift);
        }

        public void AddShift(WorkingShift shift)
        {
            if (shift == null)
                throw new InvalidInputException("Shift is required");
            shifts.Add(shift);
        }

        public bool IsWorking(DateTime start, DateTime end)
        {
            foreach (WorkingShift shift in shifts)
                if (shift.Covers(start, end))
                    return true;
            return false;
        }

        public override string GetRole() { return "Doctor"; }

        public override string ToString()
        {
            return base.ToString() + $", Speciality: {Speciality}";
        }
    }
}