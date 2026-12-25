using System;
using System.Numerics;

namespace Clinic
{
    public enum AppointmentStatus { Booked, Completed, Cancelled }

    // Base class of all appointments. It is abstract, so we can only create its children
    // (FirstConsultation, FollowUp, EmergencyAppointment).
    public abstract class Appointment : IBillable, IIdentifiable
    {
        // ---------- Static ----------
        // One counter shared by all appointments, used to give each one a new id
        private static int nextId = 1;

        // ---------- Fields (private) ----------
        private Doctor doctor;
        private Patient patient;
        private Room room;
        private string notes;

        // ---------- Properties ----------
        public int Id { get; private set; } // Implemented from IIdentifiable

        public Doctor Doctor
        {
            get { return doctor; }
            private set
            {
                if (value == null) throw new InvalidInputException("Doctor is required.");
                doctor = value;
            }
        }

        public Patient Patient
        {
            get { return patient; }
            private set
            {
                if (value == null) throw new InvalidInputException("Patient is required.");
                patient = value;
            }
        }

        // protected set: the children (Reschedule in ScheduledAppointment) can change the room
        public Room Room
        {
            get { return room; }
            protected set
            {
                if (value == null) throw new InvalidInputException("Room is required.");
                room = value;
            }
        }

        // protected set: only Reschedule in ScheduledAppointment changes it
        public DateTime Start { get; protected set; }

        // Calculated, so we do not store it
        public DateTime End
        {
            get { return Start + Duration; }
        }

        // protected set: Cancel (in ScheduledAppointment) changes it
        public AppointmentStatus Status { get; protected set; }

        // private set: notes can only be changed with AddNotes
        public string Notes
        {
            get { return notes; }
            private set
            {
                if (value == null) notes = "";
                else notes = value;
            }
        }

        // ---------- Abstract members (every child must write its own) ----------
        public abstract TimeSpan Duration { get; }
        public abstract decimal GetPrice();

        // ---------- Constructors ----------

        // 1) New appointment: the id is taken from the counter and the status is Booked
        protected Appointment(Doctor doctor, Patient patient, Room room, DateTime start)
        {
            Id = nextId;
            nextId++;

            Doctor = doctor;
            Patient = patient;
            Room = room;
            Start = start;
            Status = AppointmentStatus.Booked;
            Notes = "";
        }

        // 2) Appointment loaded from the file: keep the saved id, status and notes
        protected Appointment(int id, Doctor doctor, Patient patient, Room room, DateTime start,
                              AppointmentStatus status, string notes)
        {
            if (id <= 0) throw new InvalidInputException("Appointment id must be positive.");

            Id = id;
            // so that the next new appointment does not get an id that already exists
            if (id >= nextId) nextId = id + 1;

            Doctor = doctor;
            Patient = patient;
            Room = room;
            Start = start;
            Status = status;
            Notes = notes;
        }

        // ---------- Methods ----------

        // True if the two appointments are at the same time.
        // A cancelled appointment never overlaps. If one ends exactly when the other
        // starts, it is not an overlap.
        public bool OverlapsWith(Appointment other)
        {
            if (Status == AppointmentStatus.Cancelled || other.Status == AppointmentStatus.Cancelled)
                return false;
            if (Start < other.End && other.Start < End)
                return true;
            return false;
        }

        // Adds a note after the old ones (the old notes are not deleted)
        public void AddNotes(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new InvalidInputException("Notes cannot be empty.");
            if (Status == AppointmentStatus.Cancelled)
                throw new InvalidInputException("Cannot add notes to a cancelled appointment.");

            if (Notes == "")
                Notes = text.Trim();
            else
                Notes = Notes + "\n" + text.Trim();
        }

        public void MarkAsCompleted()
        {
            if (Status != AppointmentStatus.Booked)
                throw new InvalidInputException("Only a booked appointment can be completed.");
            Status = AppointmentStatus.Completed;
        }

        // GetType().Name gives the real class name (FollowUp, FirstConsultation, ...)
        public override string ToString()
        {
            return "#" + Id + " " + GetType().Name + " " + Start.ToString("yyyy-MM-dd HH:mm") + "-" +
                   End.ToString("HH:mm") + ", Dr. " + Doctor.Name + ", patient " + Patient.Name +
                   ", " + Room + ", " + Status;
        }
    }
}