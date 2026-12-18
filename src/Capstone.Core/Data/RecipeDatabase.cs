using System.Text.Json;
using Capstone.Core.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SharpQuest.Contracts;

namespace Capstone.Core.Data;

public sealed class RecipeDatabase : IItemDatabase
{
    private readonly DbContextOptions<CapstoneDb> _options;

    private RecipeDatabase(string path)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Pooling = false
        }.ToString();
        _options = new DbContextOptionsBuilder<CapstoneDb>()
            .UseSqlite(connectionString)
            .Options;
    }

    public static RecipeDatabase Open(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var store = new RecipeDatabase(fullPath);
        try
        {
            using var db = store.Connect();
            db.Database.Migrate();
        }
        catch (SqliteException ex) when (File.Exists(fullPath) && IsInvalidDatabase(ex))
        {
            throw new InvalidDataException($"The file '{fullPath}' is not a valid SQLite database.", ex);
        }

        return store;
    }

    public int Count
    {
        get
        {
            using var db = Connect();
            return db.Recipes.Count();
        }
    }

    public void Add(IItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        using var db = Connect();
        if (db.Recipes.Any(row => row.Id == item.Id))
            throw new ArgumentException($"An item with Id '{item.Id}' already exists.", nameof(item));

        db.Recipes.Add(ToRow(item));
        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex) when (IsUniqueConstraint(ex))
        {
            throw new ArgumentException($"An item with Id '{item.Id}' already exists.", nameof(item), ex);
        }
    }

    public bool Remove(string id)
    {
        if (string.IsNullOrEmpty(id))
            return false;

        using var db = Connect();
        var row = db.Recipes.FirstOrDefault(recipe => recipe.Id == id);
        if (row is null)
            return false;

        db.Recipes.Remove(row);
        db.SaveChanges();
        return true;
    }

    public void Update(IItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        using var db = Connect();
        var existing = db.Recipes.FirstOrDefault(row => row.Id == item.Id)
                       ?? throw new ArgumentException($"No item with Id '{item.Id}' exists.", nameof(item));
        var updated = ToRow(item);
        updated.Position = existing.Position;
        updated.CategoryPosition = existing.CategoryPosition;
        db.Entry(existing).CurrentValues.SetValues(updated);
        db.SaveChanges();
    }

    public IItem? FindById(string id)
    {
        if (string.IsNullOrEmpty(id))
            return null;

        using var db = Connect();
        var row = db.Recipes.AsNoTracking().FirstOrDefault(recipe => recipe.Id == id);
        return row is null ? null : ToItem(row);
    }

    public IReadOnlyList<IItem> All()
    {
        using var db = Connect();
        return db.Recipes.AsNoTracking()
            .OrderBy(recipe => recipe.Position)
            .ToList()
            .Select(ToItem)
            .ToList();
    }

    public IReadOnlyList<string> Groups()
    {
        using var db = Connect();
        return db.Categories.AsNoTracking()
            .OrderBy(category => category.Position)
            .Select(category => category.Name)
            .ToList();
    }

    public void AddGroup(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A group name cannot be blank.", nameof(name));

        using var db = Connect();
        if (db.Categories.Any(category => category.Name == name))
            throw new ArgumentException($"A group named '{name}' already exists.", nameof(name));

        db.Categories.Add(new CategoryRow { Name = name });
        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex) when (IsUniqueConstraint(ex))
        {
            throw new ArgumentException($"A group named '{name}' already exists.", nameof(name), ex);
        }
    }

    public bool RemoveGroup(string name)
    {
        if (string.IsNullOrEmpty(name))
            return false;

        using var db = Connect();
        var category = db.Categories.FirstOrDefault(row => row.Name == name);
        if (category is null)
            return false;

        db.Categories.Remove(category);
        db.SaveChanges();
        return true;
    }

    public void Assign(string itemId, string group)
    {
        using var db = Connect();
        var recipe = db.Recipes.FirstOrDefault(row => row.Id == itemId)
                     ?? throw new ArgumentException($"No item with Id '{itemId}' exists.", nameof(itemId));
        var category = db.Categories.FirstOrDefault(row => row.Name == group)
                       ?? throw new ArgumentException($"No group named '{group}' exists.", nameof(group));

        recipe.CategoryPosition = category.Position;
        db.SaveChanges();
    }

    public string? GroupOf(string itemId)
    {
        using var db = Connect();
        return db.Recipes.Where(recipe => recipe.Id == itemId)
            .Select(recipe => recipe.Category == null ? null : recipe.Category.Name)
            .FirstOrDefault();
    }

    public IReadOnlyList<IItem> ItemsIn(string group)
    {
        using var db = Connect();
        return db.Recipes.AsNoTracking()
            .Where(recipe => recipe.Category != null && recipe.Category.Name == group)
            .OrderBy(recipe => recipe.Position)
            .ToList()
            .Select(ToItem)
            .ToList();
    }

    public void Dispose()
    {
    }

    private CapstoneDb Connect() => new(_options);

    private static RecipeRow ToRow(IItem item)
    {
        var dto = RecipeMapper.ToDto(item);
        return new RecipeRow
        {
            Id = item.Id,
            DisplayName = item.DisplayName,
            Kind = dto.Kind ?? "stovetop",
            Cuisine = dto.Cuisine ?? "General",
            TotalTimeMinutes = dto.TotalTimeMinutes,
            Servings = dto.Servings,
            IngredientsJson = JsonSerializer.Serialize(dto.Ingredients ?? [], RecipeMapper.JsonOptions),
            StepsJson = JsonSerializer.Serialize(dto.Steps ?? [], RecipeMapper.JsonOptions),
            Rating = dto.Rating,
            Difficulty = dto.Difficulty,
            PrepTimeMinutes = dto.PrepTimeMinutes,
            CookTimeMinutes = dto.CookTimeMinutes,
            NutritionJson = dto.Nutrition is null
                ? null
                : JsonSerializer.Serialize(dto.Nutrition, RecipeMapper.JsonOptions),
            DietTags = dto.DietTags,
            EstimatedCost = dto.EstimatedCost,
            IsFavorite = dto.IsFavorite,
            PhotoPath = dto.PhotoPath,
            SourceUrl = dto.SourceUrl,
            OvenTemperature = dto.OvenTemperature,
            HeatLevel = dto.HeatLevel,
            RequiresChilling = dto.RequiresChilling
        };
    }

    private static IItem ToItem(RecipeRow row)
    {
        var dto = new RecipeDto(
            row.Id,
            row.DisplayName,
            row.Kind,
            row.Cuisine,
            row.TotalTimeMinutes,
            row.Servings,
            JsonSerializer.Deserialize<List<IngredientLine>>(row.IngredientsJson, RecipeMapper.JsonOptions) ?? [],
            JsonSerializer.Deserialize<List<string>>(row.StepsJson, RecipeMapper.JsonOptions) ?? [],
            row.Rating,
            row.Difficulty,
            row.PrepTimeMinutes,
            row.CookTimeMinutes,
            row.NutritionJson is null
                ? null
                : JsonSerializer.Deserialize<NutritionInfo>(row.NutritionJson, RecipeMapper.JsonOptions),
            row.DietTags,
            row.EstimatedCost,
            row.IsFavorite,
            row.PhotoPath,
            row.SourceUrl,
            row.OvenTemperature,
            row.HeatLevel,
            row.RequiresChilling);
        return RecipeMapper.ToItem(dto)!;
    }

    private static bool IsInvalidDatabase(SqliteException exception) =>
        exception.SqliteErrorCode is 11 or 26;

    private static bool IsUniqueConstraint(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteErrorCode: 19 };
}