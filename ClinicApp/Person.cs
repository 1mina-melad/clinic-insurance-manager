using System;
using System.Linq;

namespace Clinic
{
    public abstract class Person : IIdentifiable
    {
        private static int nextId = 1;

        private string name = "";
        private string phone = "";
        private DateTime birthDate;
        private Gender gender;

        public int Id { get; private set; }

        public string Name
        {
            get { return name; }
            set
            {
                if (string.IsNullOrWhiteSpace(value) || value.Contains('|'))
                    throw new InvalidInputException("Invalid name");

                name = value;
            }
        }

        public string Phone
        {
            get { return phone; }
            set
            {
                if (value == null || value.Length != 11 || !value.All(char.IsDigit))
                    throw new InvalidInputException("Phone must be 11 digits");

                phone = value;
            }
        }

        public DateTime BirthDate
        {
            get { return birthDate; }
            set
            {
                if (value > DateTime.Today)
                    throw new InvalidInputException("Invalid birth date");

                birthDate = value;
            }
        }

        public Gender Gender
        {
            get { return gender; }
            set { gender = value; }
        }

        public int Age
        {
            get
            {
                int age = DateTime.Today.Year - BirthDate.Year;

                if (BirthDate.Date > DateTime.Today.AddYears(-age))
                    age--;

                return age;
            }
        }

        protected Person(string name, string phone,
            DateTime birthDate, Gender gender, int id = 0)
        {
            Name = name;
            Phone = phone;
            BirthDate = birthDate;
            Gender = gender;

            Id = id > 0 ? id : nextId;   // 0 = new person
            if (Id >= nextId)
                nextId = Id + 1;
        }

        public abstract string GetRole();

        public override string ToString()
        {
            return $"ID: {Id}, Name: {Name}, Phone: {Phone}, Age: {Age}, Role: {GetRole()}";
        }
    }
}