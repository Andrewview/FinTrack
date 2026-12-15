namespace FinTrack.Models;

public enum DeleteResult
{
    Success,

    /// <summary>Запис використовується операціями — видаляти не можна.</summary>
    InUse,

    /// <summary>Це останній запис, який має залишитися.</summary>
    LastItem
}
