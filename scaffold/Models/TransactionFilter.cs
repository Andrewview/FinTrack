namespace FinTrack.Models;

/// <summary>Умови пошуку в списку операцій. Незаповнені умови не обмежують результат.</summary>
/// <param name="From">Початок періоду (включно).</param>
/// <param name="To">Кінець періоду (не включно).</param>
/// <param name="Search">Текст, який шукається в нотатці, назві категорії та рахунків.</param>
/// <param name="CategoryId">Лише операції цієї категорії (перекази при цьому не показуються).</param>
/// <param name="AccountId">Лише операції цього рахунку (для переказів — якщо рахунок є джерелом або отримувачем).</param>
/// <param name="MinAmount">Мінімальна сума в валюті рахунку, як вона показана в списку.</param>
/// <param name="MaxAmount">Максимальна сума в валюті рахунку.</param>
public record TransactionFilter(
    DateTime? From = null,
    DateTime? To = null,
    string? Search = null,
    int? CategoryId = null,
    int? AccountId = null,
    decimal? MinAmount = null,
    decimal? MaxAmount = null)
{
    /// <summary>Чи задано хоча б одну умову, крім періоду.</summary>
    public bool HasCriteria =>
        !string.IsNullOrWhiteSpace(Search)
        || CategoryId is not null
        || AccountId is not null
        || MinAmount is not null
        || MaxAmount is not null;
}
