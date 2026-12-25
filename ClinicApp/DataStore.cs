using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Clinic
{
    // Saves the clinic to a JSON file and loads it back
    public class DataStore
    {
        // Simple classes that match the layout of the file
        private class FileData
        {
            public List<RoomData> Rooms { get; set; }
            public List<DoctorData> Doctors { get; set; }
            public List<PatientData> Patients { get; set; }
            public List<AppointmentData> Appointments { get; set; }
        }

        private class RoomData
        {
            public int Id { get; set; }
            public int Number { get; set; }
        }

        private class ShiftData
        {
            public DayOfWeek Day { get; set; }
            public int StartMinutes { get; set; }
            public int EndMinutes { get; set; }
        }

        private class PersonData
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string Phone { get; set; }
            public DateTime BirthDate { get; set; }
            public Gender Gender { get; set; }
        }

        private class DoctorData : PersonData
        {
            public Speciality Speciality { get; set; }
            public List<ShiftData> Shifts { get; set; }
        }

        private class PatientData : PersonData
        {
            public bool IsDiabetic { get; set; }
            public bool IsSmoker { get; set; }
            public string Insurance { get; set; }
        }

        private class AppointmentData
        {
            public string Type { get; set; }
            public int Id { get; set; }
            public int DoctorId { get; set; }
            public int PatientId { get; set; }
            public int RoomId { get; set; }
            public DateTime Start { get; set; }
            public AppointmentStatus Status { get; set; }
            public string Notes { get; set; }
            public decimal CancellationCharge { get; set; }
        }

        private readonly string path;

        public DataStore(string path = ClinicConfig.DataFile)
        {
            this.path = path;
        }

        public bool Exists { get { return File.Exists(path); } }

        public void Save(ClinicData data)
        {
            FileData file = new FileData
            {
                Rooms = data.Rooms.Select(r => new RoomData { Id = r.Id, Number = r.Number }).ToList(),
                Doctors = data.Doctors.Select(d => new DoctorData
                {
                    Id = d.Id, Name = d.Name, Phone = d.Phone, BirthDate = d.BirthDate, Gender = d.Gender,
                    Speciality = d.Speciality,
                    Shifts = d.Shifts.Select(s => new ShiftData
                    {
                        Day = s.Day,
                        StartMinutes = (int)s.Start.TotalMinutes,
                        EndMinutes = (int)s.End.TotalMinutes
                    }).ToList()
                }).ToList(),
                Patients = data.Patients.Select(p => new PatientData
                {
                    Id = p.Id, Name = p.Name, Phone = p.Phone, BirthDate = p.BirthDate, Gender = p.Gender,
                    IsDiabetic = p.IsDiabetic, IsSmoker = p.IsSmoker,
                    Insurance = p.Insurance?.CompanyName
                }).ToList(),
                Appointments = data.Scheduler.GetAll().Select(a => new AppointmentData
                {
                    Type = a.GetType().Name,
                    Id = a.Id, DoctorId = a.Doctor.Id, PatientId = a.Patient.Id, RoomId = a.Room.Id,
                    Start = a.Start, Status = a.Status, Notes = a.Notes,
                    CancellationCharge = (a as ScheduledAppointment)?.CancellationCharge ?? 0m
                }).ToList()
            };

            JsonSerializerOptions options = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(path, JsonSerializer.Serialize(file, options));
        }

        public ClinicData Load(INotifier notifier, Func<DateTime> clock = null)
        {
            if (!Exists) throw new NotFoundException("Data file was not found: " + path);

            try
            {
                FileData file = JsonSerializer.Deserialize<FileData>(File.ReadAllText(path));
                ClinicData data = new ClinicData();

                data.Rooms = file.Rooms.Select(r => new Room(r.Number, r.Id)).ToArray();
                data.Scheduler = new Scheduler(notifier, data.Rooms, clock);

                foreach (DoctorData d in file.Doctors)
                {
                    WorkingShift[] shifts = d.Shifts.Select(s => new WorkingShift(s.Day,
                        TimeSpan.FromMinutes(s.StartMinutes), TimeSpan.FromMinutes(s.EndMinutes))).ToArray();

                    Doctor doctor = new Doctor(d.Name, d.Phone, d.BirthDate, d.Gender, d.Speciality, shifts[0], d.Id);
                    for (int i = 1; i < shifts.Length; i++)
                        doctor.AddShift(shifts[i]);
                    data.Doctors.Add(doctor);
                }

                foreach (PatientData p in file.Patients)
                {
                    data.Patients.Add(new Patient(p.Name, p.Phone, p.BirthDate, p.Gender,
                        p.IsDiabetic, p.IsSmoker, CreatePolicy(p.Insurance), p.Id));
                }

                foreach (AppointmentData a in file.Appointments)
                    data.Scheduler.LoadAppointment(CreateAppointment(a, data));

                return data;
            }
            catch (JsonException ex)
            {
                throw new InvalidInputException("Data file is damaged: " + ex.Message);
            }
        }

        public static InsurancePolicy CreatePolicy(string companyName)
        {
            if (companyName == null) return null;
            if (companyName == "MedCare") return new MedCarePolicy();
            if (companyName == "HealthPlus") return new HealthPlusPolicy();
            throw new InvalidInputException("Unknown insurance company: " + companyName);
        }

        private static Appointment CreateAppointment(AppointmentData a, ClinicData data)
        {
            Doctor doctor = data.Doctors.FirstOrDefault(d => d.Id == a.DoctorId);
            Patient patient = data.Patients.FirstOrDefault(p => p.Id == a.PatientId);
            Room room = data.Rooms.FirstOrDefault(r => r.Id == a.RoomId);

            if (a.Type == nameof(EmergencyAppointment))
                return new EmergencyAppointment(a.Id, doctor, patient, room, a.Start, a.Status, a.Notes);

            ScheduledAppointment s;
            if (a.Type == nameof(FirstConsultation))
                s = new FirstConsultation(a.Id, doctor, patient, room, a.Start, a.Status, a.Notes);
            else if (a.Type == nameof(FollowUp))
                s = new FollowUp(a.Id, doctor, patient, room, a.Start, a.Status, a.Notes);
            else
                throw new InvalidInputException("Unknown appointment type: " + a.Type);

            s.CancellationCharge = a.CancellationCharge;
            return s;
        }
    }
}
