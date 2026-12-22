namespace DreamDuelArena.Server
{
    public enum InputRejection : byte
    {
        None = 0,
        BadEpoch = 1,
        OutOfRange = 2,
        UnknownButtons = 3,
        TickTooFarAhead = 4,
        TickTooOld = 5,
        SequenceNotIncreasing = 6,
        EdgeRateExceeded = 7,
    }
}
