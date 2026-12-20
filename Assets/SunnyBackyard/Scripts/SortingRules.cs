using System.Collections.Generic;
using UnityEngine;

namespace SunnyBackyard
{
    public enum TrashCategory
    {
        Recycle,
        Compost,
        Landfill
    }

    public enum MeshKind
    {
        Cylinder,
        Box,
        FlatBox,
        Sphere,
        Cone
    }

    public readonly struct TrashDefinition
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly TrashCategory Category;
        public readonly MeshKind Mesh;
        public readonly Vector3 Size;
        public readonly Color Color;
        public readonly string Rule;

        public TrashDefinition(string id, string displayName, TrashCategory category, MeshKind mesh,
            Vector3 size, Color color, string rule)
        {
            Id = id;
            DisplayName = displayName;
            Category = category;
            Mesh = mesh;
            Size = size;
            Color = color;
            Rule = rule;
        }
    }

    /// <summary>
    /// The complete, immutable starter set for Sunny Backyard. Five items per bin is deliberate:
    /// it makes AC-02 and AC-06 trivial to verify and gives every category a balanced spread.
    /// </summary>
    public static class SortingRules
    {
        public static readonly TrashDefinition[] Items =
        {
            new("can", "Clean aluminum can", TrashCategory.Recycle, MeshKind.Cylinder,
                new Vector3(0.07f, 0.13f, 0.07f), new Color(0.72f, 0.74f, 0.76f),
                "Empty, rinsed, no food residue; clean single-material metal."),
            new("glass_bottle", "Glass bottle", TrashCategory.Recycle, MeshKind.Cylinder,
                new Vector3(0.09f, 0.28f, 0.09f), new Color(0.42f, 0.72f, 0.48f),
                "Empty, intact glass; broken glass is Landfill."),
            new("newspaper", "Newspaper", TrashCategory.Recycle, MeshKind.FlatBox,
                new Vector3(0.42f, 0.012f, 0.30f), new Color(0.88f, 0.86f, 0.78f),
                "Dry, clean paper; greasy paper is not this item."),
            new("plastic_bottle", "Clean plastic bottle (cap on)", TrashCategory.Recycle, MeshKind.Cylinder,
                new Vector3(0.08f, 0.24f, 0.08f), new Color(0.36f, 0.58f, 0.92f),
                "Empty, single-material plastic; cap stays on."),
            new("cereal_box", "Dry cardboard cereal box", TrashCategory.Recycle, MeshKind.Box,
                new Vector3(0.36f, 0.22f, 0.24f), new Color(0.76f, 0.55f, 0.34f),
                "Dry, no grease; a greasy pizza box is Compost."),
            new("pizza_box", "Greasy pizza box", TrashCategory.Compost, MeshKind.Box,
                new Vector3(0.42f, 0.035f, 0.32f), new Color(0.72f, 0.48f, 0.28f),
                "Food-soiled/greasy paper; contaminates recycling."),
            new("banana_peel", "Banana peel", TrashCategory.Compost, MeshKind.FlatBox,
                new Vector3(0.28f, 0.05f, 0.12f), new Color(0.92f, 0.78f, 0.28f),
                "Food scrap."),
            new("coffee_grounds", "Coffee grounds", TrashCategory.Compost, MeshKind.Sphere,
                new Vector3(0.16f, 0.08f, 0.16f), new Color(0.30f, 0.19f, 0.12f),
                "Used coffee grounds; wet or dry is fine."),
            new("leaves", "Fallen leaves", TrashCategory.Compost, MeshKind.FlatBox,
                new Vector3(0.24f, 0.035f, 0.24f), new Color(0.36f, 0.58f, 0.26f),
                "Yard waste."),
            new("carrot_tops", "Carrot tops / vegetable scraps", TrashCategory.Compost, MeshKind.Cone,
                new Vector3(0.18f, 0.18f, 0.18f), new Color(0.42f, 0.68f, 0.28f),
                "Food scraps; wet is fine."),
            new("styrofoam_cup", "Broken styrofoam cup", TrashCategory.Landfill, MeshKind.Cylinder,
                new Vector3(0.08f, 0.12f, 0.08f), new Color(0.90f, 0.90f, 0.88f),
                "Foam is not accepted in recycle/compost; broken/safety."),
            new("chip_bag", "Chip bag", TrashCategory.Landfill, MeshKind.FlatBox,
                new Vector3(0.22f, 0.28f, 0.04f), new Color(0.82f, 0.28f, 0.32f),
                "Mixed metallized plastic; not recyclable here, even if clean."),
            new("ceramic_mug", "Broken ceramic mug", TrashCategory.Landfill, MeshKind.Cylinder,
                new Vector3(0.10f, 0.12f, 0.10f), new Color(0.92f, 0.90f, 0.84f),
                "Broken/safety; ceramic is not recyclable here."),
            new("napkin", "Greasy used napkin", TrashCategory.Landfill, MeshKind.FlatBox,
                new Vector3(0.22f, 0.02f, 0.22f), new Color(0.82f, 0.72f, 0.58f),
                "Food-soiled/oily paper; not compostable in this game."),
            new("battery", "Dead AA battery", TrashCategory.Landfill, MeshKind.Cylinder,
                new Vector3(0.06f, 0.06f, 0.14f), new Color(0.18f, 0.18f, 0.20f),
                "Hazardous/electronic; never compost/recycle.")
        };

        public static IReadOnlyList<TrashDefinition> All => Items;

        public static TrashDefinition? Find(string id)
        {
            foreach (var definition in Items)
                if (definition.Id == id) return definition;
            return null;
        }

        public static int Count(TrashCategory category)
        {
            var count = 0;
            foreach (var definition in Items)
                if (definition.Category == category) count++;
            return count;
        }

        public static bool Validate(out string error)
        {
            error = null;
            if (Items.Length != 15)
            {
                error = $"Expected 15 starter items, found {Items.Length}.";
                return false;
            }

            if (Count(TrashCategory.Recycle) != 5 ||
                Count(TrashCategory.Compost) != 5 ||
                Count(TrashCategory.Landfill) != 5)
            {
                error = "Expected 5 Recycle, 5 Compost and 5 Landfill items.";
                return false;
            }

            var seen = new HashSet<string>();
            foreach (var definition in Items)
            {
                if (!seen.Add(definition.Id))
                {
                    error = $"Duplicate item id: {definition.Id}";
                    return false;
                }
                if (string.IsNullOrWhiteSpace(definition.DisplayName) ||
                    string.IsNullOrWhiteSpace(definition.Rule))
                {
                    error = $"Item {definition.Id} is missing a display name or rule.";
                    return false;
                }
            }

            return true;
        }
    }
}