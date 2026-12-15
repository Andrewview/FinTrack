using SQLite;

namespace FinTrack.Models;

/// <summary>Простий запис «ключ — значення» для налаштувань, які мають жити разом із даними (наприклад, основна валюта).</summary>
public class AppSetting
{
    [PrimaryKey, MaxLength(64)]
    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;
}
