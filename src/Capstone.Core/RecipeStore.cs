using System.Collections;
using SharpQuest.Contracts;
using Capstone.Core.Models;

namespace Capstone.Core;

// In-memory storage and collection for recipes and items (The Recipe Book).

public class RecipeStore : IItemStore, IEnumerable<IItem>
{
    private readonly Lock _sync = new();
    private readonly List<IItem> _items = [];
    private readonly List<CookingHistoryEntry> _cookingHistory = [];

    public int Count
    {
        get
        {
            lock (_sync)
                return _items.Count;
        }
    }

    public event Action<IItem>? ItemAdded;

    public event Action<string>? ItemRemoved;

    public event Action<Recipe>? FavoriteToggled;

    public event Action<Recipe>? CookingLogged;

    public IItem this[int index]
    {
        get
        {
            lock (_sync)
                return _items[index];
        }
    }

    public IItem? this[string id] => FindById(id);

    public void Add(IItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        lock (_sync)
        {
            if (_items.Any(i => string.Equals(i.Id, item.Id, StringComparison.Ordinal)))
                throw new ArgumentException($"An item with Id '{item.Id}' already exists.", nameof(item));

            _items.Add(item);
        }

        ItemAdded?.Invoke(item);
    }

    public IItem? FindById(string id)
    {
        if (id is null) return null;

        lock (_sync)
            return _items.Find(i => string.Equals(i.Id, id, StringComparison.Ordinal));
    }

    public IReadOnlyList<IItem> All()
    {
        lock (_sync)
            return _items.ToList();
    }

    public bool Remove(string id)
    {
        if (id is null) return false;

        lock (_sync)
        {
            var index = _items.FindIndex(i => string.Equals(i.Id, id, StringComparison.Ordinal));
            if (index < 0) return false;

            _items.RemoveAt(index);
        }

        ItemRemoved?.Invoke(id);
        return true;
    }

    public IEnumerator<IItem> GetEnumerator() => All().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public IEnumerable<IItem> Matching(string text)
    {
        foreach (var item in All())
        {
            if (string.IsNullOrEmpty(text) || item.DisplayName.Contains(text, StringComparison.OrdinalIgnoreCase))
            {
                yield return item;
            }
        }
    }

    public IReadOnlyList<CookingHistoryEntry> CookingHistory
    {
        get
        {
            lock (_sync)
                return _cookingHistory.ToList();
        }
    }

    public IReadOnlyList<Recipe> Favorites
    {
        get
        {
            lock (_sync)
                return _items.OfType<Recipe>().Where(r => r.IsFavorite).ToList();
        }
    }

    public void ToggleFavorite(Recipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        lock (_sync)
        {
            recipe.IsFavorite = !recipe.IsFavorite;
        }
        FavoriteToggled?.Invoke(recipe);
    }

    public void LogCooking(Recipe recipe, DateTime? timestamp = null, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        lock (_sync)
        {
            _cookingHistory.Add(new CookingHistoryEntry(recipe.Id, recipe.DisplayName, timestamp ?? DateTime.Now, notes));
        }
        CookingLogged?.Invoke(recipe);
    }
}
