using System;

namespace Clinic
{
    public class Room : IIdentifiable
    {
        private static int nextId = 1;

        public int Id { get; }
        public int Number { get; }

        public Room(int number, int id = 0)
        {
            if (number <= 0)
                throw new InvalidInputException("Room number must be positive");

            Number = number;
            Id = id > 0 ? id : nextId;
            if (Id >= nextId)
                nextId = Id + 1;
        }

        public override string ToString()
        {
            return $"Room {Number} (ID: {Id})";
        }
    }
}