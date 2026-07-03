namespace Circle.Core.Enums;

public enum EnvelopeType : byte
{
    SyncEnvelope = 0,
    ChatMessage = 1,
    ScheduleEvent = 2,
    WakeUpConfirmed = 3,
    WakeUpMissed = 4,
    FinanceRecord = 5,
    PaymentTask = 6,
    ReceiptQueueItem = 7,
    ShoppingListItem = 8,
    ChoreItem = 9,
    SosAlert = 10,
    CheckIn = 11,
    StoreForwardRelay = 12
}
