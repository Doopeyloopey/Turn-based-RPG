namespace OOP_final_project.Core
{
    // Thrown when a save file is damaged
    internal class InvalidSaveFileException : ApplicationException
    {
        public int SlotNumber { get; }

        public InvalidSaveFileException(int slotNumber)
            : base($"Slot {slotNumber} is empty or corrupted.")
        {
            SlotNumber = slotNumber;
        }
    }
}
