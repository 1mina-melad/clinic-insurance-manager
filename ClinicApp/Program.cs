using System;
using System.Collections.Generic;
using System.IO;

namespace Clinic
{
    internal class Program
    {
        private static int passed = 0;
        private static int failed = 0;

        // Keeps the messages so the tests can count them
        private class FakeNotifier : INotifier
        {
            public List<string> Messages { get; } = new List<string>();
            public void Notify(Patient patient, string message) { Messages.Add(message); }
        }

        // A fixed "now": Monday 4 January 2027, 10:00. The tests give the same result on any day.
        private static readonly DateTime Now = new DateTime(2027, 1, 4, 10, 0, 0);

        static void Main(string[] args)
        {
            Console.WriteLine("1) Run tests   2) Open the clinic menu");
            if (Console.ReadLine() == "2")
            {
                new Menu().Run();
                return;
            }

            Run("Booking rules", TestBooking);
            Run("Emergency", TestEmergency);
            Run("Failed emergency changes nothing", TestFailedEmergency);
            Run("Reschedule and cancel", TestRescheduleAndCancel);
            Run("Notes, history and billing", TestBilling);
            Run("Validation", TestValidation);
            Run("Save and load", TestSaveAndLoad);

            Console.WriteLine();
            Console.WriteLine("Passed: " + passed + "   Failed: " + failed);
        }

        // ---------- Tests ----------

        private static void TestBooking()
        {
            Room[] rooms = MakeRooms();
            Scheduler s = new Scheduler(new FakeNotifier(), rooms, () => Now);
            Doctor a = MakeDoctor("Ahmed"), b = MakeDoctor("Mona");
            Patient p = MakePatient("Omar"), q = MakePatient("Sara");

            s.Book(new FirstConsultation(a, p, rooms[0], At(11, 0)));
            Check(s.GetAll().Length == 1, "a normal booking works");

            Throws<BookingConflictException>(() => s.Book(new FollowUp(a, q, rooms[1], At(11, 15))), "doctor double booking is refused");
            Throws<BookingConflictException>(() => s.Book(new FollowUp(b, q, rooms[0], At(11, 15))), "room double booking is refused");
            Throws<BookingConflictException>(() => s.Book(new FollowUp(a, q, rooms[1], At(9, 0))), "booking in the past is refused");
            Throws<BookingConflictException>(() => s.Book(new FollowUp(a, q, rooms[1], At(18, 0))), "booking outside the shift is refused");

            s.Book(new FollowUp(a, q, rooms[0], At(11, 30)));
            Check(s.GetAll().Length == 2, "back-to-back booking is allowed");
            Check(s.Search(0, a.Id, Now).Length == 2, "search by doctor and date");
            Check(s.Search(q.Id, 0, DateTime.MinValue).Length == 1, "search by patient");
        }

        private static void TestEmergency()
        {
            Room[] rooms = MakeRooms();
            FakeNotifier notifier = new FakeNotifier();
            Scheduler s = new Scheduler(notifier, rooms, () => Now);
            Doctor a = MakeDoctor("Ahmed"), b = MakeDoctor("Mona");
            Patient p = MakePatient("Omar"), q = MakePatient("Sara"), r = MakePatient("Ali");

            FirstConsultation first = new FirstConsultation(a, p, rooms[0], At(10, 30));
            FollowUp second = new FollowUp(a, q, rooms[1], At(11, 0));
            s.Book(first);
            s.Book(second);

            EmergencyAppointment e = s.BookEmergency(a, r);
            Check(e.Start == Now && e.Room.Number == 1, "emergency starts now in the first free room");
            Check(first.Start == At(10, 45), "first appointment is pushed after the emergency");
            Check(second.Start == At(11, 15), "second appointment is pushed after the first");
            Check(notifier.Messages.Count == 2, "both patients are told");

            Throws<BookingConflictException>(() => s.BookEmergency(a, p), "same doctor cannot take two emergencies");
            Check(s.BookEmergency(b, q).Room.Number == 2, "another doctor gets another room");
            Throws<InvalidInputException>(() => s.Cancel(e.Id), "an emergency cannot be cancelled");
        }

        private static void TestFailedEmergency()
        {
            Room[] rooms = MakeRooms();
            FakeNotifier notifier = new FakeNotifier();
            Scheduler s = new Scheduler(notifier, rooms, () => Now);
            Doctor shortDay = new Doctor("Hany", "01000000002", new DateTime(1975, 1, 1), Gender.Male,
                Speciality.Cardiology, new WorkingShift(DayOfWeek.Monday, TimeSpan.FromHours(9), TimeSpan.FromHours(11)));

            FirstConsultation visit = new FirstConsultation(shortDay, MakePatient("Omar"), rooms[0], At(10, 30));
            s.Book(visit);

            Throws<BookingConflictException>(() => s.BookEmergency(shortDay, MakePatient("Sara")),
                "refused when a moved visit would end after the shift");
            Check(visit.Start == At(10, 30) && s.GetAll().Length == 1 && notifier.Messages.Count == 0,
                "schedule is unchanged");
        }

        private static void TestRescheduleAndCancel()
        {
            Room[] rooms = MakeRooms();
            Scheduler s = new Scheduler(new FakeNotifier(), rooms, () => Now);
            Doctor a = MakeDoctor("Ahmed");
            Patient p = MakePatient("Omar");

            FirstConsultation late = new FirstConsultation(a, p, rooms[0], At(15, 0));
            s.Book(late);
            s.Reschedule(late.Id, At(15, 15), rooms[1]);
            Check(late.Start == At(15, 15) && late.Room == rooms[1], "reschedule may overlap its own old time");
            Check(s.Cancel(late.Id) == 120m, "2 to 24 hours before costs 20%");
            Throws<InvalidInputException>(() => s.Cancel(late.Id), "cannot cancel twice");

            s.Book(new FirstConsultation(a, p, rooms[1], At(15, 15)));
            Check(s.GetAll().Length == 2, "a cancelled slot can be booked again");

            FirstConsultation soon = new FirstConsultation(a, p, rooms[0], At(11, 0));
            s.Book(soon);
            Check(s.Cancel(soon.Id) == 300m, "less than 2 hours before costs 50%");

            FirstConsultation tomorrow = new FirstConsultation(a, p, rooms[0], At(10, 0).AddDays(1));
            s.Book(tomorrow);
            Check(s.Cancel(tomorrow.Id) == 0m, "exactly 24 hours before is free");

            Throws<NotFoundException>(() => s.Cancel(9999), "unknown id is reported");
        }

        private static void TestBilling()
        {
            Room[] rooms = MakeRooms();
            Scheduler s = new Scheduler(new FakeNotifier(), rooms, () => Now);
            BillingService billing = new BillingService();
            Doctor a = MakeDoctor("Ahmed");
            Patient medCare = MakePatient("Omar", new MedCarePolicy());
            Patient healthPlus = MakePatient("Sara", new HealthPlusPolicy());
            Patient none = MakePatient("Ali");

            Room room = rooms[0];
            Check(billing.PatientShare(new FirstConsultation(a, medCare, room, At(11, 0))) == 120m, "MedCare pays 80%");
            Check(billing.PatientShare(new EmergencyAppointment(a, medCare, room, Now)) == 700m, "MedCare stops at 500");
            Check(billing.PatientShare(new FollowUp(a, healthPlus, room, At(11, 0))) == 0m, "HealthPlus covers follow-ups");
            Check(billing.PatientShare(new FirstConsultation(a, healthPlus, room, At(11, 0))) == 300m, "HealthPlus covers half a first visit");
            Check(billing.PatientShare(new EmergencyAppointment(a, healthPlus, room, Now)) == 1200m, "HealthPlus skips emergencies");
            Check(billing.PatientShare(new FirstConsultation(a, none, room, At(11, 0))) == 600m, "no insurance pays full price");

            FirstConsultation visit = new FirstConsultation(a, medCare, room, At(12, 0));
            s.Book(visit);
            Check(billing.PatientTotal(medCare, s.GetAll()) == 0m, "a booked visit is not due yet");
            visit.MarkAsCompleted();
            visit.AddNotes("Blood pressure checked");
            visit.AddNotes("Come back in 2 weeks");
            Check(billing.PatientTotal(medCare, s.GetAll()) == 120m, "a completed visit is due");
            Check(s.History(medCare).Length == 1 && visit.Notes.Contains("\n"), "history keeps all the notes");
        }

        private static void TestValidation()
        {
            Throws<InvalidInputException>(() => MakePatient(""), "empty name is refused");
            Throws<InvalidInputException>(() => new Room(0), "room number 0 is refused");
            Throws<InvalidInputException>(() => new WorkingShift(DayOfWeek.Monday, TimeSpan.FromHours(12), TimeSpan.FromHours(9)),
                "shift that ends before it starts is refused");
            Throws<InvalidInputException>(() => MakePatient("Omar").Phone = "123", "short phone is refused");
        }

        private static void TestSaveAndLoad()
        {
            string path = Path.Combine(Path.GetTempPath(), "clinic-test-" + Guid.NewGuid() + ".json");
            ClinicData data = new ClinicData();
            data.Rooms = MakeRooms();
            data.Scheduler = new Scheduler(new FakeNotifier(), data.Rooms, () => Now);
            Doctor a = MakeDoctor("Ahmed");
            Patient p = MakePatient("Omar", new MedCarePolicy());
            data.Doctors.Add(a);
            data.Patients.Add(p);

            FirstConsultation visit = new FirstConsultation(a, p, data.Rooms[0], At(11, 0));
            data.Scheduler.Book(visit);
            data.Scheduler.Cancel(visit.Id);
            data.Scheduler.BookEmergency(a, p).AddNotes("Stable now");

            try
            {
                DataStore store = new DataStore(path);
                store.Save(data);
                ClinicData loaded = store.Load(new FakeNotifier(), () => Now);
                Appointment[] all = loaded.Scheduler.GetAll();

                Check(all.Length == 2 && loaded.Rooms.Length == 4, "everything is loaded");
                Check(all[0].Id == visit.Id && all[0].Status == AppointmentStatus.Cancelled, "id and status are kept");
                Check(((ScheduledAppointment)all[0]).CancellationCharge == 300m, "cancellation charge is kept");
                Check(all[1] is EmergencyAppointment && all[1].Notes == "Stable now", "type and notes are kept");
                Check(loaded.Patients[0].Insurance is MedCarePolicy, "insurance is kept");
                Check(loaded.Doctors[0].Shifts.Count == 2, "shifts are kept");
            }
            finally
            {
                File.Delete(path);
            }
        }

        // ---------- Helpers ----------

        private static DateTime At(int hour, int minute)
        {
            return Now.Date.AddHours(hour).AddMinutes(minute);
        }

        private static Room[] MakeRooms()
        {
            return new Room[] { new Room(1), new Room(2), new Room(3), new Room(4) };
        }

        // Works Monday and Tuesday, 9 to 17
        private static Doctor MakeDoctor(string name)
        {
            Doctor d = new Doctor(name, "01000000000", new DateTime(1980, 1, 1), Gender.Male, Speciality.General,
                new WorkingShift(DayOfWeek.Monday, TimeSpan.FromHours(9), TimeSpan.FromHours(17)));
            d.AddShift(new WorkingShift(DayOfWeek.Tuesday, TimeSpan.FromHours(9), TimeSpan.FromHours(17)));
            return d;
        }

        private static Patient MakePatient(string name, InsurancePolicy insurance = null)
        {
            return new Patient(name, "01111111111", new DateTime(2000, 1, 1), Gender.Female, false, false, insurance);
        }

        // One crashing test does not stop the others
        private static void Run(string title, Action test)
        {
            Console.WriteLine();
            Console.WriteLine("--- " + title + " ---");
            try
            {
                test();
            }
            catch (Exception ex)
            {
                Check(false, "crashed: " + ex.Message);
            }
        }

        private static void Check(bool condition, string name)
        {
            if (condition) passed++;
            else failed++;
            Console.WriteLine((condition ? "PASS  " : "FAIL  ") + name);
        }

        private static void Throws<T>(Action action, string name) where T : Exception
        {
            try
            {
                action();
                Check(false, name);
            }
            catch (T)
            {
                Check(true, name);
            }
        }
    }
}
